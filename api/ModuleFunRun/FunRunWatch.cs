using System.Buffers.Binary;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ValHelpApi.Config;
using ValHelpApi.ModuleEvents;
using ValHelpApi.ModuleTrack;

namespace ValHelpApi.ModuleFunRun;

/// <summary>
/// Events for people watching on the site: the same shapes the site's event pages and live map already read, so they
/// draw FunRun's events too. Players' paths arrive with their progress and go straight on to whoever is watching.
///
///   GET watch                       coming, live and recent events
///   GET events/{id}/watch           one of them: who's in, and what they have
///   GET events/{id}/paths           live: everyone's path so far, then each new piece (server-sent events)
///   GET events/{id}/paths/all       everyone's path, once
///
/// The seed and the paths stay hidden until the event starts. After that nobody can join, so they give nothing away
/// that a player couldn't already look up in their own world.
/// </summary>
public static class FunRunWatch
{
    /// <summary>Only passes new pieces on; the database has the rest. Its own, so the old tracker's open endpoints can't reach it.</summary>
    static readonly PathStore Live = new();
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static string Key(int id) => id.ToString();

    // ---- paths, as the mod has them: 9 bytes a point (seconds as a float, x, z, how they got there)

    const int PointBytes = 9, MaxPoints = 60_000;
    public const int MaxSent = 5_000;
    const byte Jump = 2, Respawn = 3;

    public readonly record struct Point(float T, short X, short Z, byte Kind);

    public static List<Point> Read(byte[] data)
    {
        var points = new List<Point>(data.Length / PointBytes);
        for (var i = 0; i + PointBytes <= data.Length; i += PointBytes)
        {
            var p = data.AsSpan(i, PointBytes);
            points.Add(new Point(BinaryPrimitives.ReadSingleLittleEndian(p), BinaryPrimitives.ReadInt16LittleEndian(p[4..]), BinaryPrimitives.ReadInt16LittleEndian(p[6..]), p[8]));
        }
        return points;
    }

    public static byte[] Write(IReadOnlyList<Point> points)
    {
        var data = new byte[points.Count * PointBytes];
        for (var i = 0; i < points.Count; i++)
        {
            var p = data.AsSpan(i * PointBytes, PointBytes);
            BinaryPrimitives.WriteSingleLittleEndian(p, points[i].T);
            BinaryPrimitives.WriteInt16LittleEndian(p[4..], points[i].X);
            BinaryPrimitives.WriteInt16LittleEndian(p[6..], points[i].Z);
            p[8] = points[i].Kind;
        }
        return data;
    }

    /// <summary>
    /// Adds the points that come after what's already here, so sending something twice does no harm. Points out of order
    /// or from the future are dropped. The caller holds the player's entry, so two reports can't cross.
    /// </summary>
    public static async Task<(List<Point> added, float last)> Add(AppDbContext db, FunRunEvent e, int user, byte[]? sent, DateTime now)
    {
        var had = await db.Set<FunRunPath>().AsNoTracking().Where(p => p.EventId == e.Id && p.UserId == user)
            .Select(p => new { p.LastT, Count = p.Points.Length / PointBytes }).SingleOrDefaultAsync();
        var last = had?.LastT ?? -1f;
        var limit = Math.Min((e.EndAt - e.StartAt).TotalSeconds, (now - e.StartAt).TotalSeconds + 30);
        var added = new List<Point>();
        if (sent is { Length: > 0 and <= MaxSent * PointBytes } && now >= e.StartAt)
            foreach (var p in Read(sent))
                if (p.T > last && p.T <= limit && p.Kind <= Respawn && (had?.Count ?? 0) + added.Count < MaxPoints) { added.Add(p); last = p.T; }
        if (added.Count > 0)
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO funrun_paths (event_id, user_id, points, last_t) VALUES ({e.Id}, {user}, {Write(added)}, {last})
                ON CONFLICT (event_id, user_id) DO UPDATE SET points = funrun_paths.points || excluded.points, last_t = excluded.last_t
                """);
        return (added, last);
    }

    static PathStore.PathPoint[] ForMap(IEnumerable<Point> points) => [.. points.Select(p => new PathStore.PathPoint((int)p.T, p.X, p.Z, p.Kind >= Jump))];

    /// <summary>Tells everyone watching what a report added.</summary>
    public static void Tell(FunRunEvent e, int user, List<Point> added, PathStore.ScorePoint? score)
    {
        if (added.Count > 0) Live.Publish(Key(e.Id), new PathStore.PathEvent("path", user.ToString(), ForMap(added)));
        if (score != null) Live.Publish(Key(e.Id), new PathStore.PathEvent("score", user.ToString(), new[] { score }));
    }

    /// <summary>A player's score after everything that changed it, in order.</summary>
    public static List<PathStore.ScorePoint> Scores(FunRunEvent e, FunRunLog log)
    {
        var cost = FunRunRules.CostOf(e);
        var got = new HashSet<string>();
        int deaths = 0, logouts = 0;
        var scores = new List<PathStore.ScorePoint>();
        foreach (var (t, what) in log.Got.Select(g => (t: g.Value, what: g.Key)).Concat(log.Deaths.Select(t => (t, "death"))).Concat(log.Logouts.Select(t => (t, "logout"))).OrderBy(x => x.t))
        {
            if (what == "death") deaths++;
            else if (what == "logout") logouts++;
            else got.Add(what);
            var score = e.Kind == "Boss" ? got.Count : FunRunScores.Score(got, deaths, logouts, cost);
            if (score != (scores.Count > 0 ? scores[^1].Score : 0)) scores.Add(new PathStore.ScorePoint((int)t, score));
        }
        return scores;
    }

    record Paths(Dictionary<string, PathStore.PathPoint[]> paths, Dictionary<string, List<PathStore.ScorePoint>> scores, Dictionary<string, float> last);

    static async Task<Paths> Everyone(AppDbContext db, FunRunEvent e)
    {
        var rows = await db.Set<FunRunPath>().AsNoTracking().Where(p => p.EventId == e.Id).ToListAsync();
        return new Paths(rows.ToDictionary(r => r.UserId.ToString(), r => ForMap(Read(r.Points))),
            e.Entries.Where(x => x.LeftAt == null).ToDictionary(x => x.UserId.ToString(), x => Scores(e, FunRunLog.Read(x.Log))),
            rows.ToDictionary(r => r.UserId.ToString(), r => r.LastT));
    }

    /// <summary>The event if this person may watch it and it has started.</summary>
    static async Task<FunRunEvent?> Started(int id, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        var me = await FunRunEndpoints.Me(ctx, db);
        var e = await db.Set<FunRunEvent>().AsNoTracking().Include(x => x.Entries).SingleOrDefaultAsync(x => x.Id == id);
        return e is { Cancelled: false } && FunRunEndpoints.CanSee(e, me) && FunRunEndpoints.Now(clock) >= e.StartAt ? e : null;
    }

    public static async Task<IResult> GetPathsAll(int id, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        if (await Started(id, ctx, db, clock) is not { } e) return FunRunEndpoints.Gone;
        var all = await Everyone(db, e);
        return Results.Ok(new { all.paths, all.scores });
    }

    public static async Task GetPaths(int id, HttpContext ctx, IServiceScopeFactory scopes, TimeProvider clock)
    {
        // Watching can last hours: the database is let go once everything so far has been read.
        var (_, _, _, viewers, reader, writer) = Live.Subscribe(Key(id));
        try
        {
            Paths all;
            using (var scope = scopes.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (await Started(id, ctx, db, clock) is not { } e) { ctx.Response.StatusCode = StatusCodes.Status404NotFound; return; }
                all = await Everyone(db, e);
            }
            var stop = ctx.RequestAborted;
            ctx.Response.ContentType = "text/event-stream";
            ctx.Response.Headers.CacheControl = "no-cache";
            async Task Send(string name, object what)
            {
                await ctx.Response.WriteAsync($"event: {name}\ndata: {JsonSerializer.Serialize(what, Json)}\n\n", stop);
                await ctx.Response.Body.FlushAsync(stop);
            }
            await Send("init", new { all.paths, all.scores, viewers });
            await foreach (var news in reader.ReadAllAsync(stop))
            {
                // Something that arrived while the database was being read is in both.
                if (news.Type == "path" && all.last.TryGetValue(news.PlayerId, out var last))
                {
                    var fresh = ((PathStore.PathPoint[])news.Data).Where(p => p.T > (int)last).ToArray();
                    if (fresh.Length > 0) await Send("update", new { news.Type, news.PlayerId, Data = fresh });
                }
                else await Send("update", new { news.Type, news.PlayerId, news.Data });
            }
        }
        catch (OperationCanceledException) { } // they closed the page
        finally { Live.Unsubscribe(Key(id), writer); }
    }

    // ---- the pages

    public record RowPlayer(int Id, string Name, string AvatarUrl, int Score);
    public record Row(int Id, string Name, DateTime StartAt, DateTime EndAt, EventStatus Status, RowPlayer[] Players, string Mode, double Hours, string CreatedBy, bool IsPrivate, int OwnerId, bool NoLimit);
    public record Log(string Code, DateTime At, int X, int Y, int Z);
    public record WatchPlayer(int UserId, string DiscordId, string Name, string AvatarUrl, string Stream, int Status, int Score, bool Loaded, bool Done, Log[] Logs);
    /// <param name="NoLimit">A Boss Run: the end is when it closed, or will at the latest.</param>
    /// <param name="PlayedTo">When the last thing in it happened, so its replay doesn't run on to the end with nobody playing.</param>
    public record Watch(int Id, string Name, string Kind, string Run, DateTime StartAt, DateTime EndAt, EventStatus Status, string Mode, string Seed,
        bool? Tournament, bool IsPrivate, int OwnerId, bool In, bool NoLimit, DateTime PlayedTo, WatchPlayer[] Players);

    const string Mode = "FunRun";

    static EventStatus StatusOf(FunRunEvent e, DateTime now) => now < e.StartAt ? EventStatus.New : now < e.EndAt ? EventStatus.Live : EventStatus.Over;

    static string Title(FunRunEvent e, Dictionary<int, (string name, string avatar)> people) =>
        e.Name ?? (e.HostId is { } h ? $"{people.GetValueOrDefault(h).name}'s Event" : e.Tournament == true ? "Rush Tournament" : "Quicky Practice");

    static async Task<Dictionary<int, (string name, string avatar)>> People(AppDbContext db, IEnumerable<FunRunEvent> events)
    {
        var ids = events.SelectMany(e => e.Entries.Select(x => x.UserId).Concat(e.HostId is { } h ? [h] : [])).Distinct().ToArray();
        var names = await FunRunEndpoints.People(db, ids);
        var avatars = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.AvatarUrl);
        return names.ToDictionary(n => n.Key, n => (n.Value.Name, avatars[n.Key]));
    }

    public static async Task<IResult> GetList(HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        var me = await FunRunEndpoints.Me(ctx, db);
        var now = FunRunEndpoints.Now(clock);
        var seen = db.Set<FunRunEvent>().AsNoTracking().Include(e => e.Entries)
            .Where(e => !e.Cancelled && (e.Code == null || me != null && (e.HostId == me || e.Entries.Any(x => x.UserId == me))));
        var events = await seen.Where(e => e.EndAt > now).OrderBy(e => e.StartAt).ToListAsync();
        events.AddRange(await seen.Where(e => e.EndAt <= now && e.Entries.Any(x => x.LeftAt == null && x.LoadedAt != null)).OrderByDescending(e => e.StartAt).Take(50).ToListAsync());
        var people = await People(db, events);
        var rows = events.Select(e => new Row(e.Id, Title(e, people), e.StartAt, e.EndAt, StatusOf(e, now),
            [.. e.Entries.Where(x => x.LeftAt == null && people.ContainsKey(x.UserId)).Order(FunRunEndpoints.BestFirst)
                .Select(x => new RowPlayer(x.UserId, people[x.UserId].name, people[x.UserId].avatar, x.Score))],
            Mode, FunRunRules.Hours(e.Kind, e.Run, FunRunRules.ReadCustom(e.Rules)) ?? (e.EndAt - e.StartAt).TotalHours, e.HostId is { } h ? people.GetValueOrDefault(h).name ?? "" : "FunRun", e.Code != null, e.HostId ?? 0, e.Kind == "Boss")).ToArray();
        return Results.Ok(new { data = rows, total = rows.Length });
    }

    public static async Task<IResult> GetWatch(int id, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        var me = await FunRunEndpoints.Me(ctx, db);
        var now = FunRunEndpoints.Now(clock);
        var e = await db.Set<FunRunEvent>().AsNoTracking().Include(x => x.Entries).SingleOrDefaultAsync(x => x.Id == id);
        if (e is not { Cancelled: false } || !FunRunEndpoints.CanSee(e, me)) return FunRunEndpoints.Gone;
        var people = await People(db, [e]);
        var started = now >= e.StartAt;
        var paths = started ? await db.Set<FunRunPath>().AsNoTracking().Where(p => p.EventId == id).ToDictionaryAsync(p => p.UserId, p => Read(p.Points)) : [];
        return Results.Ok(new Watch(e.Id, Title(e, people), e.Kind, e.Run, e.StartAt, e.EndAt, StatusOf(e, now), Mode, started ? e.Seed ?? "" : "",
            e.Tournament, e.Code != null, e.HostId ?? 0, FunRunEndpoints.IsIn(e, me), e.Kind == "Boss", PlayedTo(e, paths.Values),
            [.. e.Entries.Where(x => x.LeftAt == null && people.ContainsKey(x.UserId)).Order(FunRunEndpoints.BestFirst).Select(x =>
                new WatchPlayer(x.UserId, "", people[x.UserId].name, people[x.UserId].avatar, "", 0, x.Score, x.LoadedAt != null, x.DoneAt != null,
                    Logs(e, FunRunLog.Read(x.Log), paths.GetValueOrDefault(x.UserId) ?? [])))]));
    }

    static DateTime PlayedTo(FunRunEvent e, IEnumerable<List<Point>> paths)
    {
        if (e.Kind != "Boss") return e.EndAt;
        var last = paths.Where(p => p.Count > 0).Select(p => (double)p[^1].T).Concat(e.Entries.Select(x => x.LastAt)).DefaultIfEmpty(0).Max();
        var to = e.StartAt.AddSeconds(last + 60);
        return to < e.EndAt ? to : e.EndAt;
    }

    /// <summary>What the site shows for a boss: its trophy, or for Kall, who has none, his picture.</summary>
    static readonly Dictionary<string, string> BossIcons = new()
    {
        ["eikthyr"] = "TrophyEikthyr", ["elder"] = "TrophyTheElder", ["bonemass"] = "TrophyBonemass", ["moder"] = "TrophyDragonQueen",
        ["yagluth"] = "TrophyGoblinKing", ["queen"] = "TrophySeekerQueen", ["fader"] = "TrophyFader", ["kall"] = "Bestiary_FrozenKing",
    };

    static Log[] Logs(FunRunEvent e, FunRunLog log, List<Point> path)
    {
        Log At(string code, double t)
        {
            var (x, z) = Where(path, t);
            return new Log(code, e.StartAt.AddSeconds(t), x, 0, z);
        }
        return [.. log.Got.Select(g => At(e.Kind == "Boss" ? BossIcons[g.Key] : g.Key, g.Value))
            .Concat(e.Kind == "Boss" ? [] : FunRunScores.Bonuses(log.Got).Select(b => At(b.code, b.t)))
            .Concat(log.Deaths.Select(t => At("PenaltyDeath", t))).Concat(log.Logouts.Select(t => At("PenaltyLogout", t)))
            .OrderBy(l => l.At)];
    }

    /// <summary>The last spot at or before a time. The mod marks one at every trophy, boss and death. 0,0 is "don't know".</summary>
    static (int x, int z) Where(List<Point> path, double t)
    {
        int lo = 0, hi = path.Count - 1, at = -1;
        while (lo <= hi)
        {
            var mid = (lo + hi) / 2;
            if (path[mid].T <= t + .05) { at = mid; lo = mid + 1; } else hi = mid - 1;
        }
        return at < 0 ? (0, 0) : (path[at].X, path[at].Z);
    }
}
