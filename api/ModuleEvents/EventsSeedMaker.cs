using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using ValHelpApi.Config;

namespace ValHelpApi.ModuleEvents;

public class EventsSeedMaker : BackgroundService
{
    private readonly ILogger<EventsSeedMaker> _logger;
    private readonly IServiceScopeFactory _serviceProvider;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeSpan _updateInterval = TimeSpan.FromSeconds(60); // Adjust the interval as needed
    private readonly ConcurrentDictionary<int, DateTime> _scheduledEvents = new();

    public EventsSeedMaker(ILogger<EventsSeedMaker> logger, IServiceScopeFactory serviceProvider,
        IConfiguration config, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _config = config;
        _httpClientFactory = httpClientFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(3000, stoppingToken);

        _logger.LogInformation($"{nameof(EventsSeedMaker)} is now making seeds");

        // this loop allows us to be accurate down to the second
        _ = Task.Run(() => SchedulerLoop(stoppingToken), stoppingToken);

        // this loop gets the events that need random seeds from the database
        while (!stoppingToken.IsCancellationRequested)
        {
            await GetEventSeeds();
            await Task.Delay(_updateInterval, stoppingToken);
        }

        _logger.LogInformation($"{nameof(EventsSeedMaker)} is stopping");
    }

    private async Task GetEventSeeds()
    {
        _logger.LogDebug("UpdateEventSeeds");
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var soon = DateTime.UtcNow.AddMinutes(10);
        var eventsNeedingRandomSeed = await db.Events
          .AsNoTracking()
          .Where(h => h.Status == EventStatus.New || h.Status == EventStatus.Live)
          .Where(h => h.Seed == "(random)")
          .Where(h => soon > h.StartAt)
          .Select(x => new { x.Id, x.StartAt })
          .ToListAsync();

        foreach (var ev in eventsNeedingRandomSeed)
        {
            var eventSeedTime = ev.StartAt.AddMinutes(-5); // 5 minutes before the event starts
                                                           // add or update with the latest time
            _ = _scheduledEvents.AddOrUpdate(ev.Id, eventSeedTime, (key, oldValue) => eventSeedTime);
            _logger.LogDebug("Event {eventId} needs a random seed at {time}", ev.Id, eventSeedTime);
        }
    }

    private async Task SchedulerLoop(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var eventsToProcess = _scheduledEvents
              .Where(kvp => kvp.Value <= now)
              .Select(kvp => kvp.Key)
              .ToList();

            foreach (var eventId in eventsToProcess)
            {
                _scheduledEvents.TryRemove(eventId, out _);
                await OnSeedSchedule(eventId, stoppingToken);
            }

            await Task.Delay(1000, stoppingToken); // Check every second
        }
    }

    private async Task OnSeedSchedule(int eventId, CancellationToken stoppingToken)
    {
        _logger.LogDebug("OnSeedSchedule for event {eventId}", eventId);
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cache = scope.ServiceProvider.GetRequiredService<HybridCache>();

        var hunt = await db.Events
          .Where(h => h.Id == eventId)
          .Where(h => h.Status == EventStatus.New || h.Status == EventStatus.Live)
          .Where(h => h.Seed == "(random)")
          .SingleOrDefaultAsync(stoppingToken);

        if (hunt == null)
        {
            _logger.LogWarning("Event {eventId} must have changed", eventId);
            return;
        }

        var abbr = hunt.Mode switch
        {
            "TrophyHunt" => "hunt",
            "TrophySaga" => "saga",
            "TrophyRush" => "rush",
            "TrophyTrailblazer" => "trbz",
            _ => "run"
        };

        // if (abbr == "saga")
        // {
        //   var random = new Random();
        //   var index = random.Next(1, 6); // Random index between 1 and 5
        //   hunt.Seed = $"{RandomString(index)}{abbr}{RandomString(6 - index)}";
        // }
        // else
        // {
        // }

        hunt.Seed = $"{abbr}{RandomString(6)}";
        hunt.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(stoppingToken);
        await cache.RemoveAsync($"event-{eventId}");

        _logger.LogInformation("Event {eventId}: seed={seed}, submitting to seedgen", eventId, hunt.Seed);
        _ = SubmitToSeedGen(hunt.Seed, _config, _httpClientFactory, _logger);
    }

    /// <summary>Has the map for a seed drawn ahead of time, so it's there when people open it.</summary>
    internal static async Task SubmitToSeedGen(string seed, IConfiguration config, IHttpClientFactory http, ILogger logger)
    {
        var seedGenUrl = config["SeedGenUrl"];
        if (string.IsNullOrEmpty(seedGenUrl)) return;

        try
        {
            var client = http.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            var resp = await client.PostAsJsonAsync($"{seedGenUrl}/api/seedgen/submit", new { seed });
            logger.LogInformation("Seedgen submit {seed}: {status}", seed, resp.StatusCode);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Seedgen submit failed for {seed} — will generate on demand", seed);
        }
    }

    private static string RandomString(int length)
    {
        // TODO: prevent bad words
        const string chars = "ABCDEFGHJKLMNPQRTUVWXYZ23456789";
        var random = new Random();
        return new string(Enumerable.Repeat(chars, length)
          .Select(s => s[random.Next(s.Length)]).ToArray());
    }
}
