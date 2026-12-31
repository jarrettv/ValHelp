using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using ValHelpApi.Config;
using ValHelpApi.ModuleCharacters;
using ValHelpApi.ModuleTrack;

namespace ValHelpApi.ModuleFunRun;

/// <summary>
/// Events for the FunRun mod. The game signs in with a code (CharDevices) and sends its token; the site's own login
/// works too. Looking at public events needs neither. Every change answers with the whole menu again, so the game never
/// has to work out what changed.
///
///   GET    home                 who you are, and every event you can see
///   PUT    me                   your player name
///   POST   events               host one
///   PUT    events/{id}          change it, until someone else joins
///   DELETE events/{id}          cancel it, until someone else joins
///   POST   events/{id}/join     I'm In
///   DELETE events/{id}/join     drop out
///   POST   join                 I'm In, with a private event's code
///   POST   events/{id}/progress you've loaded in, or what you have so far; answers with the standings
///   GET    events/{id}          the standings
///   GET    check                the latest version and the mods allowed in tournaments (FunRunChecks)
///   GET    leaderboard          everyone's best tournament result for a run
///   GET    watch, events/{id}/watch and /paths: for the site, see FunRunWatch
/// </summary>
public static class FunRunEndpoints
{
    const string CodePolicy = "funrun-code";

    internal static void AddRateLimit(IServiceCollection services) => services.Configure<RateLimiterOptions>(o =>
        o.AddPolicy(CodePolicy, ctx => RateLimitPartition.GetFixedWindowLimiter(
            // Guessing codes: counted per account, whose token this is.
            ctx.Request.Headers.Authorization.ToString() is { Length: > 0 } token ? CharDevices.HashToken(token) : ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) })));

    internal static void Map(WebApplication app)
    {
        var api = app.MapGroup("api/funrun");
        api.MapGet("home", async (HttpContext ctx, AppDbContext db, TimeProvider clock) => await GetHome(ctx, db, await Me(ctx, db), Now(clock)));
        api.MapPut("me", PutMe);
        api.MapPost("events", PostEvent);
        api.MapPut("events/{id:int}", PutEvent);
        api.MapDelete("events/{id:int}", DeleteEvent);
        api.MapPost("events/{id:int}/join", Join);
        api.MapDelete("events/{id:int}/join", Leave);
        api.MapPost("join", JoinByCode).RequireRateLimiting(CodePolicy);
        api.MapPost("events/{id:int}/progress", PostProgress);
        api.MapGet("events/{id:int}", GetEvent);
        api.MapGet("leaderboard", GetLeaderboard);
        api.MapGet("check", (FunRunChecks checks) => checks.Rules);
        api.MapGet("watch", FunRunWatch.GetList);
        api.MapGet("events/{id:int}/watch", FunRunWatch.GetWatch);
        api.MapGet("events/{id:int}/paths", FunRunWatch.GetPaths);
        api.MapGet("events/{id:int}/paths/all", FunRunWatch.GetPathsAll);
        api.MapGet("avatar/{hash}.png", GetAvatar);
    }

    internal static DateTime Now(TimeProvider clock) => clock.GetUtcNow().UtcDateTime;

    /// <summary>The signed-in user's id: the game's token, or the site's cookie.</summary>
    internal static async Task<int?> Me(HttpContext ctx, AppDbContext db)
    {
        if (ctx.Request.Headers.Authorization.Count > 0) return (await CharDevices.Authenticate(ctx, db))?.UserId;
        return int.TryParse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    }

    /// <summary>Why not, as a word the game has its own text for.</summary>
    public record Problem(string Error);
    static IResult No(string error, int status = StatusCodes.Status409Conflict) => Results.Json(new Problem(error), statusCode: status);
    static IResult SignIn => No("signIn", StatusCodes.Status401Unauthorized);
    internal static IResult Gone => No("gone", StatusCodes.Status404NotFound);

    static FunRunChecks Checks(HttpContext ctx) => ctx.RequestServices.GetRequiredService<FunRunChecks>();
    /// <summary>Too old for events. 0.10.0 doesn't know the word, but its own for "rules" asks whether FunRun is up to date.</summary>
    static IResult Behind(HttpContext ctx) => No(ctx.Request.Headers.ContainsKey(FunRunChecks.VersionHeader) ? "version" : "rules");

    // ---- what the menu shows

    public record PlayerDto(int Id, string Name, string? Avatar);
    public record InDto(int Id, string Name, string? Avatar, bool Loaded, int Score);
    /// <param name="Tournament">Null: not settled; it becomes one with enough people in 48 hours ahead.</param>
    /// <param name="Players">In the order they signed up; best first once it has started.</param>
    /// <param name="Seed">Only for people who are in, from 10 minutes before the start, and with the latest version unless they've already loaded in.</param>
    public record EventDto(int Id, string? Name, string Kind, string Run, FunRunRules.Custom? Rules, DateTime StartAt, DateTime EndAt,
        PlayerDto? Host, bool Private, string? Code, bool? Tournament, bool In, bool Done, InDto[] Players, string? Seed, int DeathCost, int LogoutCost);
    /// <param name="Check">What a player's game needs, for its checklist.</param>
    public record HomeDto(DateTime Now, PlayerDto? Me, EventDto[] Events, FunRunChecks.Dto Check);

    static string? Png(string avatarUrl) =>
        avatarUrl.StartsWith("/api/avatar/") && avatarUrl.EndsWith(".webp") ? "/api/funrun/avatar/" + avatarUrl["/api/avatar/".Length..^".webp".Length] + ".png" : null;

    internal static async Task<Dictionary<int, PlayerDto>> People(AppDbContext db, IEnumerable<int> ids)
    {
        var wanted = ids.Distinct().ToArray();
        var names = await db.Set<FunRunPlayer>().AsNoTracking().Where(p => wanted.Contains(p.UserId)).ToDictionaryAsync(p => p.UserId, p => p.Name);
        var users = await db.Users.AsNoTracking().Where(u => wanted.Contains(u.Id)).Select(u => new { u.Id, u.Username, u.AvatarUrl }).ToListAsync();
        return users.ToDictionary(u => u.Id, u => new PlayerDto(u.Id, names.GetValueOrDefault(u.Id) ?? FunRunRules.FirstName(u.Username), Png(u.AvatarUrl)));
    }

    internal static bool IsIn(FunRunEvent e, int? me) => me != null && e.Entries.Any(x => x.UserId == me && x.LeftAt == null);
    internal static bool CanSee(FunRunEvent e, int? me) => e.Code == null || me != null && (e.HostId == me || e.Entries.Any(x => x.UserId == me));

    internal static readonly Comparer<FunRunEntry> BestFirst = Comparer<FunRunEntry>.Create((a, b) =>
        FunRunRules.Compare((a.Score, a.LastAt), (b.Score, b.LastAt)) is var c && c != 0 ? c : a.UserId.CompareTo(b.UserId));

    static EventDto Dto(FunRunEvent e, int? me, Dictionary<int, PlayerDto> people, DateTime now, bool behind = false)
    {
        var mine = IsIn(e, me);
        var cost = FunRunRules.CostOf(e);
        return new EventDto(e.Id, e.Name, e.Kind, e.Run, FunRunRules.ReadCustom(e.Rules), e.StartAt, e.EndAt,
            e.HostId is { } h ? people.GetValueOrDefault(h) : null, e.Code != null, mine || me != null && e.HostId == me ? e.Code : null,
            e.Tournament, mine, mine && e.Entries.Single(x => x.UserId == me).DoneAt != null,
            [.. (now < e.StartAt ? e.Entries.OrderBy(x => x.JoinedAt) : e.Entries.Order(BestFirst))
                .Where(x => x.LeftAt == null && people.ContainsKey(x.UserId))
                .Select(x => { var p = people[x.UserId]; return new InDto(p.Id, p.Name, p.Avatar, x.LoadedAt != null, x.Score); })],
            mine && now >= e.StartAt - FunRunRules.LoadIn && (!behind || e.Entries.Single(x => x.UserId == me).LoadedAt != null) ? e.Seed : null, cost.death, cost.logout);
    }

    static async Task<IResult> GetHome(HttpContext ctx, AppDbContext db, int? me, DateTime now)
    {
        var checks = Checks(ctx);
        var (behind, notice) = (checks.Behind(ctx), checks.OldNotice(ctx));
        var events = await db.Set<FunRunEvent>().AsNoTracking().Include(e => e.Entries)
            .Where(e => !e.Cancelled && e.EndAt > now)
            .Where(e => e.Code == null || me != null && (e.HostId == me || e.Entries.Any(x => x.UserId == me)))
            .OrderBy(e => e.StartAt).ThenBy(e => e.Id).ToListAsync();
        var people = await People(db, events.SelectMany(e => e.Entries.Select(x => x.UserId).Concat(e.HostId is { } h ? [h] : [])).Concat(me is { } m ? [m] : []));
        return Results.Ok(new HomeDto(now, me is { } id ? people.GetValueOrDefault(id) : null, 
            [.. events.Select(e => { var dto = Dto(e, me, people, now, behind); return notice == null ? dto : dto with { Name = notice }; })], checks.Rules));
    }

    // ---- the player's own name

    public record MeReq(string? Name);

    static async Task<IResult> PutMe(MeReq req, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        if (await Me(ctx, db) is not { } me) return SignIn;
        if (FunRunRules.Tidy(req.Name, 2, 16) is not { } name) return No("name", StatusCodes.Status400BadRequest);
        await db.Database.ExecuteSqlAsync($"INSERT INTO funrun_players (user_id, name) VALUES ({me}, {name}) ON CONFLICT (user_id) DO UPDATE SET name = {name}");
        return await GetHome(ctx, db, me, Now(clock));
    }

    // ---- hosting

    public record EventReq(string? Name, string Kind, string Run, FunRunRules.Custom? Rules, DateTime StartAt, bool Private);

    /// <summary>Puts a request's run, rules and time on an event, or says why not.</summary>
    static string? Fill(FunRunEvent e, EventReq req, DateTime now)
    {
        var start = req.StartAt.Kind == DateTimeKind.Utc ? req.StartAt : req.StartAt.ToUniversalTime();
        if (!FunRunRules.StartFits(start, now)) return "time";
        if (FunRunRules.Hours(req.Kind, req.Run, req.Rules) is not { } hours) return "rules";
        string? name = null;
        if (!string.IsNullOrWhiteSpace(req.Name) && (name = FunRunRules.Tidy(req.Name, 1, 20)) == null) return "eventName";
        e.Name = name;
        e.Kind = req.Kind;
        e.Run = req.Run;
        e.Rules = req.Rules == null ? null : FunRunRules.Write(req.Rules);
        e.StartAt = start;
        e.EndAt = start.AddHours(hours);
        e.Code = req.Private ? e.Code ?? FunRunRules.NewCode() : null;
        e.Tournament = FunRunRules.FirstTournament(req.Run, req.Private, start, now);
        return null;
    }

    static async Task<IResult> PostEvent(EventReq req, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        if (await Me(ctx, db) is not { } me) return SignIn;
        if (Checks(ctx).Behind(ctx)) return Behind(ctx);
        var now = Now(clock);
        var e = new FunRunEvent { HostId = me, CreatedAt = now };
        if (Fill(e, req, now) is { } error) return No(error, StatusCodes.Status400BadRequest);
        if (await db.Set<FunRunEvent>().CountAsync(x => x.HostId == me && !x.Cancelled && x.StartAt > now) >= FunRunRules.MaxHosted) return No("tooMany");
        e.Entries.Add(new FunRunEntry { UserId = me, JoinedAt = now }); // hosting counts as I'm In
        db.Add(e);
        await db.SaveChangesAsync();
        return await GetHome(ctx, db, me, now);
    }

    static Task<IResult> PutEvent(int id, EventReq req, HttpContext ctx, AppDbContext db, TimeProvider clock) =>
        AsHost(id, ctx, db, clock, (e, now) => Fill(e, req, now));

    static Task<IResult> DeleteEvent(int id, HttpContext ctx, AppDbContext db, TimeProvider clock) =>
        AsHost(id, ctx, db, clock, (e, _) => { e.Cancelled = true; return null; });

    /// <summary>The host changing their event, which locks once someone else is in.</summary>
    static async Task<IResult> AsHost(int id, HttpContext ctx, AppDbContext db, TimeProvider clock, Func<FunRunEvent, DateTime, string?> change)
    {
        if (await Me(ctx, db) is not { } me) return SignIn;
        var now = Now(clock);
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var e = await FunRunSchedule.Lock(db, id);
            if (e is not { Cancelled: false } || e.HostId != me) return Gone;
            if (now >= e.StartAt - FunRunRules.LoadIn || await db.Set<FunRunEntry>().AnyAsync(x => x.EventId == id && x.UserId != me && x.LeftAt == null)) return No("locked");
            if (change(e, now) is { } error) return No(error, StatusCodes.Status400BadRequest);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        return await GetHome(ctx, db, me, now);
    }

    // ---- signing up

    public record CodeReq(string? Code);

    static async Task<IResult> Join(int id, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        if (await Me(ctx, db) is not { } me) return SignIn;
        var e = await db.Set<FunRunEvent>().AsNoTracking().Include(x => x.Entries).SingleOrDefaultAsync(x => x.Id == id);
        return e == null || !CanSee(e, me) ? Gone : await SignUp(ctx, db, id, me, Now(clock));
    }

    static async Task<IResult> JoinByCode(CodeReq req, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        if (await Me(ctx, db) is not { } me) return SignIn;
        var code = FunRunRules.TidyCode(req.Code);
        var now = Now(clock);
        var id = await db.Set<FunRunEvent>().Where(x => x.Code == code && !x.Cancelled && x.EndAt > now).Select(x => (int?)x.Id).SingleOrDefaultAsync();
        return id == null ? No("code", StatusCodes.Status404NotFound) : await SignUp(ctx, db, id.Value, me, now);
    }

    static async Task<IResult> SignUp(HttpContext ctx, AppDbContext db, int id, int me, DateTime now)
    {
        if (Checks(ctx).Behind(ctx)) return Behind(ctx);
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var e = await FunRunSchedule.Lock(db, id);
            if (e is not { Cancelled: false }) return Gone;
            if (now >= e.StartAt) return No("started");
            if (e.Tournament == true && !FunRunChecks.ModsPass(ctx)) return No("mods");
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO funrun_entries (event_id, user_id, joined_at) VALUES ({id}, {me}, {now})
                ON CONFLICT (event_id, user_id) DO UPDATE SET left_at = NULL, joined_at = {now} WHERE funrun_entries.left_at IS NOT NULL
                """);
            await tx.CommitAsync();
        }
        return await GetHome(ctx, db, me, now);
    }

    static async Task<IResult> Leave(int id, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        if (await Me(ctx, db) is not { } me) return SignIn;
        var now = Now(clock);
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var e = await FunRunSchedule.Lock(db, id);
            if (e is not { Cancelled: false }) return Gone;
            if (now >= e.StartAt) return No("started");
            await db.Set<FunRunEntry>().Where(x => x.EventId == id && x.UserId == me && x.LeftAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.LeftAt, now).SetProperty(x => x.LoadedAt, (DateTime?)null));
            await tx.CommitAsync();
        }
        return await GetHome(ctx, db, me, now);
    }

    // ---- playing

    /// <param name="Path">The points of their path since the last one the server has (<see cref="FunRunWatch.Read"/>).</param>
    public record ProgressReq(FunRunLog? Log, bool Done, byte[]? Path = null);
    public record BestDto(int Score, double LastAt);
    /// <param name="Best">Their best tournament result for this run before this event.</param>
    public record StandingDto(int Id, string Name, string? Avatar, bool Loaded, bool Done, int Score, int Count, double LastAt,
        int Deaths, int Logouts, Dictionary<string, double> Got, BestDto? Best);
    /// <param name="PathT">In answer to progress: when the last point of your path is that has arrived, or -1.</param>
    public record StandingsDto(DateTime Now, EventDto Event, StandingDto[] Players, float? PathT = null);

    static async Task<IResult> PostProgress(int id, ProgressReq req, HttpContext ctx, AppDbContext db, TimeProvider clock)
    {
        if (await Me(ctx, db) is not { } me) return SignIn;
        var now = Now(clock);
        FunRunEvent? e;
        List<FunRunWatch.Point> added;
        float pathT;
        PathStore.ScorePoint? score = null;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            e = await db.Set<FunRunEvent>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
            var entry = await db.Set<FunRunEntry>().FromSql($"SELECT * FROM funrun_entries WHERE event_id = {id} AND user_id = {me} FOR UPDATE").AsTracking().SingleOrDefaultAsync();
            if (e is not { Cancelled: false } || entry is not { LeftAt: null }) return Gone;
            if (now < e.StartAt - FunRunRules.LoadIn) return No("early");
            if (now > e.EndAt + FunRunRules.Late) return No("over");
            if (e.Tournament == true && !FunRunChecks.ModsPass(ctx)) return No("mods");
            entry.LoadedAt ??= now;
            if (now >= e.StartAt)
            {
                var had = entry.Score;
                if (req.Log != null && entry.DoneAt == null) FunRunRules.Merge(e, entry, req.Log, now);
                if (req.Done) entry.DoneAt ??= now;
                if (entry.Score != had) score = FunRunWatch.Scores(e, FunRunLog.Read(entry.Log)).LastOrDefault();
            }
            (added, pathT) = await FunRunWatch.Add(db, e, me, req.Path, now);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        FunRunWatch.Tell(e, me, added, score);
        return await GetStandings(db, id, me, now, pathT);
    }

    static async Task<IResult> GetEvent(int id, HttpContext ctx, AppDbContext db, TimeProvider clock) =>
        await GetStandings(db, id, await Me(ctx, db), Now(clock));

    static async Task<IResult> GetStandings(AppDbContext db, int id, int? me, DateTime now, float? pathT = null)
    {
        var e = await db.Set<FunRunEvent>().AsNoTracking().Include(x => x.Entries).SingleOrDefaultAsync(x => x.Id == id);
        if (e is not { Cancelled: false } || !CanSee(e, me)) return Gone;
        var entries = e.Entries.Where(x => x.LeftAt == null).Order(BestFirst).ToList();
        var people = await People(db, entries.Select(x => x.UserId).Concat(e.HostId is { } h ? [h] : []));
        var best = e.Tournament == true ? await Bests(db, e.Kind, e.Run, now, entries.Select(x => x.UserId).ToArray(), e.StartAt) : [];
        var rows = entries.Where(x => people.ContainsKey(x.UserId)).Select(x =>
        {
            var p = people[x.UserId];
            var log = FunRunLog.Read(x.Log);
            return new StandingDto(p.Id, p.Name, p.Avatar, x.LoadedAt != null, x.DoneAt != null, x.Score, x.Count, x.LastAt,
                log.Deaths.Count, log.Logouts.Count, log.Got, best.TryGetValue(x.UserId, out var b) ? new BestDto(b.Score, b.LastAt) : null);
        }).ToList();
        return Results.Ok(new StandingsDto(now, Dto(e, me, people, now), [.. rows], pathT));
    }

    // ---- the leaderboard

    record Best(int UserId, int Score, double LastAt, DateTime At);

    /// <summary>Everyone's best result in a run's finished tournaments (in a Boss Run, once they're done themselves), optionally only before a time and for some players.</summary>
    static async Task<Dictionary<int, Best>> Bests(AppDbContext db, string kind, string run, DateTime now, int[]? users = null, DateTime? before = null)
    {
        var rows = await (
            from e in db.Set<FunRunEvent>()
            from x in e.Entries
            where e.Kind == kind && e.Run == run && e.Tournament == true && !e.Cancelled && (e.EndAt <= now || e.Kind == "Boss" && x.DoneAt != null)
                && x.LeftAt == null && x.LoadedAt != null && x.Count > 0
                && (users == null || users.Contains(x.UserId)) && (before == null || e.StartAt < before)
            select new Best(x.UserId, x.Score, x.LastAt, e.StartAt)).AsNoTracking().ToListAsync();
        return rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key,
            g => g.Aggregate((a, b) => FunRunRules.Compare((b.Score, b.LastAt), (a.Score, a.LastAt)) < 0 ? b : a));
    }

    public record LeaderDto(PlayerDto Player, int Score, double LastAt, DateTime At);

    static async Task<IResult> GetLeaderboard(string kind, string run, AppDbContext db, TimeProvider clock)
    {
        if (!FunRunRules.Presets.ContainsKey((kind, run))) return Gone;
        var bests = await Bests(db, kind, run, Now(clock));
        var people = await People(db, bests.Keys);
        return Results.Ok(bests.Values.Where(b => people.ContainsKey(b.UserId))
            .Order(Comparer<Best>.Create((a, b) => FunRunRules.Compare((a.Score, a.LastAt), (b.Score, b.LastAt))))
            .Take(100).Select(b => new LeaderDto(people[b.UserId], b.Score, b.LastAt, b.At)));
    }

    // ---- pictures: the game can't read webp

    static async Task<IResult> GetAvatar(string hash, HttpContext ctx, AppDbContext db)
    {
        var data = await db.Avatars.AsNoTracking().Where(a => a.Hash == hash).Select(a => a.Data).FirstOrDefaultAsync();
        if (data == null) return Results.NotFound();
        using var image = SKBitmap.Decode(data);
        if (image == null) return Results.NotFound();
        using var small = image.Resize(new SKImageInfo(128, 128), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var png = small.Encode(SKEncodedImageFormat.Png, 100);
        ctx.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return Results.File(png.ToArray(), "image/png");
    }
}
