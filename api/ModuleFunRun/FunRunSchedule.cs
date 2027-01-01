using Microsoft.EntityFrameworkCore;
using ValHelpApi.Config;
using ValHelpApi.ModuleEvents;

namespace ValHelpApi.ModuleFunRun;

/// <summary>
/// Keeps events going without anyone looking after them: makes the official ones, settles hosted ones 48 hours ahead,
/// 10 minutes before the start makes the seed or cancels an event nobody is in, and ends events once everyone is done.
/// </summary>
public class FunRunSchedule(ILogger<FunRunSchedule> logger, IServiceScopeFactory scopes, TimeProvider clock, IConfiguration config, IHttpClientFactory http) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        while (await timer.WaitForNextTickAsync(stop))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await Tick(scope.ServiceProvider.GetRequiredService<AppDbContext>(), clock.GetUtcNow().UtcDateTime, logger, stop,
                    seed => _ = EventsSeedMaker.SubmitToSeedGen(seed, config, http, logger));
            }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogError(e, "FunRun schedule"); }
        }
    }

    public static async Task Tick(AppDbContext db, DateTime now, ILogger logger, CancellationToken stop = default, Action<string>? seedMade = null)
    {
        var events = db.Set<FunRunEvent>();

        // Settle first: a hosted tournament may take Saturday's place.
        var due = now + FunRunRules.Notice;
        foreach (var id in await events.Where(e => !e.Cancelled && e.Tournament == null && e.StartAt <= due).Select(e => e.Id).ToListAsync(stop))
        {
            await using var tx = await db.Database.BeginTransactionAsync(stop);
            var e = await Lock(db, id);
            if (e is not { Cancelled: false, Tournament: null } || e.StartAt > due) continue;
            var count = await db.Set<FunRunEntry>().CountAsync(x => x.EventId == id && x.LeftAt == null, stop);
            e.Tournament = count >= FunRunRules.Enough;
            await db.SaveChangesAsync(stop);
            await tx.CommitAsync(stop);
            logger.LogInformation("FunRun event {Id}: {Count} in, {What}", id, count, e.Tournament == true ? "tournament" : "practice");
        }

        var hosted = await events.AsNoTracking()
            .Where(e => !e.Cancelled && e.HostId != null && e.Tournament == true && e.StartAt > now - FunRunRules.SameDay)
            .Select(e => e.StartAt).ToListAsync(stop);
        bool Taken(DateTime start) => hosted.Any(h => (h - start).Duration() <= FunRunRules.SameDay);
        foreach (var (start, run, tournament) in FunRunRules.Official(now))
        {
            var key = start.ToString("yyyy-MM-dd");
            if (tournament && Taken(start))
            {
                await events.Where(e => e.OfficialKey == key && !e.Cancelled).ExecuteUpdateAsync(s => s.SetProperty(e => e.Cancelled, true), stop);
                continue;
            }
            var end = start.AddHours(FunRunRules.Presets[("Trophy", run)].Hours);
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO funrun_events (start_at, end_at, kind, run, official_key, tournament, cancelled, created_at)
                VALUES ({start}, {end}, 'Trophy', {run}, {key}, {tournament}, false, {now})
                ON CONFLICT (official_key) DO NOTHING
                """, stop);
        }

        // An event is over once everyone in it has ended their run. Those who haven't loaded in get an hour to turn up.
        // A Boss Run has no time limit, so it also ends then if nobody came.
        var waited = now - FunRunRules.Latecomers;
        await events.Where(e => !e.Cancelled && e.StartAt <= now && e.EndAt > now
                && !e.Entries.Any(x => x.LeftAt == null && x.LoadedAt != null && x.DoneAt == null)
                && (e.StartAt <= waited || !e.Entries.Any(x => x.LeftAt == null && x.LoadedAt == null))
                && (e.Entries.Any(x => x.LeftAt == null && x.LoadedAt != null) || e.Kind == "Boss" && e.StartAt <= waited))
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.EndAt, now), stop);

        var soon = now + FunRunRules.LoadIn;
        foreach (var id in await events.Where(e => !e.Cancelled && e.Seed == null && e.StartAt <= soon && e.EndAt > now).Select(e => e.Id).ToListAsync(stop))
        {
            await using var tx = await db.Database.BeginTransactionAsync(stop);
            var e = await Lock(db, id);
            if (e is not { Cancelled: false, Seed: null } || e.StartAt > soon) continue;
            if (await db.Set<FunRunEntry>().AnyAsync(x => x.EventId == id && x.LeftAt == null, stop)) e.Seed = FunRunRules.NewSeed();
            else e.Cancelled = true;
            await db.SaveChangesAsync(stop);
            await tx.CommitAsync(stop);
            if (e.Seed != null) seedMade?.Invoke(e.Seed);
            logger.LogInformation("FunRun event {Id}: {What}", id, e.Cancelled ? "nobody in, cancelled" : "seed made");
        }
    }

    /// <summary>The event, held until the transaction ends, so joining, changing and settling can't cross.</summary>
    public static Task<FunRunEvent?> Lock(AppDbContext db, int id) =>
        db.Set<FunRunEvent>().FromSql($"SELECT * FROM funrun_events WHERE id = {id} FOR UPDATE").AsTracking().SingleOrDefaultAsync();
}
