using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using ValHelpApi.Config;
using ValHelpApi.ModuleAdmin;
using ValHelpApi.ModuleFunRun;
using Xunit;

namespace ValHelpApi.Tests;

public class Site : WebApplicationFactory<Program>
{
    public class TestClock : TimeProvider
    {
        public DateTime Now;
        public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
    }

    public readonly TestClock Clock = new();
    static readonly string Db = Environment.GetEnvironmentVariable("FUNRUN_TEST_DB")
        ?? "Host=127.0.0.1;Port=55432;Database=funrun_tests;Username=postgres";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:valhelp", Db);
        builder.UseSetting("FUNRUN_VERSION", "0.11.0");
        builder.UseSetting("DISCORD_OAUTH_CLIENT_ID", "x");
        builder.UseSetting("DISCORD_OAUTH_CLIENT_SECRET", "x");
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<IHostedService>(); // the tests run the schedule themselves
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(Clock);
        });
    }

    bool _made;

    /// <summary>A database with nothing in it: made once, then emptied for each test.</summary>
    public async Task Reset()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Database.GetDbConnection().Database != "funrun_tests") throw new InvalidOperationException("Not the test database");
        if (_made)
        {
            await db.Database.ExecuteSqlRawAsync("TRUNCATE users, char_devices, char_device_links, funrun_events, funrun_entries, funrun_paths, funrun_players CASCADE");
            return;
        }
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
        // Our own tables come from the script that production gets.
        await db.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS funrun_paths, funrun_entries, funrun_events, funrun_players");
        await db.Database.ExecuteSqlRawAsync((await File.ReadAllTextAsync(Path.Combine(Root(), "api", "Migrations", "FunRun.sql"))).Replace("{", "{{").Replace("}", "}}"));
        _made = true;
    }

    static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(d.FullName, "api", "Migrations"))) d = d.Parent!;
        return d.FullName;
    }

    public async Task Tick(DateTime? at = null)
    {
        if (at != null) Clock.Now = at.Value;
        using var scope = Services.CreateScope();
        await FunRunSchedule.Tick(scope.ServiceProvider.GetRequiredService<AppDbContext>(), Clock.Now, NullLogger.Instance);
    }
}

/// <summary>A signed-in player, by the same code flow the game uses.</summary>
public class Player(HttpClient http, int id)
{
    public int Id => id;
    /// <summary>What this player's game says about itself.</summary>
    public string? Version = "0.11.0";
    public string Mods = "";

    public static async Task<Player> New(Site site, string name)
    {
        int id;
        using (var scope = site.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = new User { Username = name, Email = name + "@example.com", DiscordId = name, AvatarUrl = "/api/avatar/abc.webp", IsActive = true };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            id = user.Id;
        }
        var http = site.CreateClient();
        var link = await (await http.PostAsJsonAsync("/api/char/device/start", new { name = "FunRun" })).Content.ReadFromJsonAsync<JsonElement>();
        using (var scope = site.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.ExecuteSqlAsync(
                $"UPDATE char_device_links SET user_id = {id}, approved_at = now() WHERE user_code = {link.GetProperty("userCode").GetString()}");
        var token = await (await http.PostAsJsonAsync("/api/char/device/token", new { deviceCode = link.GetProperty("deviceCode").GetString() })).Content.ReadFromJsonAsync<JsonElement>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.GetProperty("token").GetString());
        return new Player(http, id);
    }

    public async Task<(HttpStatusCode code, JsonElement body)> Send(string method, string path, object? body = null)
    {
        var ask = new HttpRequestMessage(new HttpMethod(method), "/api/funrun/" + path) { Content = body == null ? null : JsonContent.Create(body) };
        if (Version != null) ask.Headers.Add(FunRunChecks.VersionHeader, Version);
        ask.Headers.Add(FunRunChecks.ModsHeader, Mods);
        var r = await http.SendAsync(ask);
        var text = await r.Content.ReadAsStringAsync();
        return (r.StatusCode, text.StartsWith('{') || text.StartsWith('[') ? JsonDocument.Parse(text).RootElement : default);
    }

    public async Task<JsonElement> Ok(string method, string path, object? body = null)
    {
        var (code, json) = await Send(method, path, body);
        Assert.True(code == HttpStatusCode.OK, $"{method} {path}: {code} {json}");
        return json;
    }

    public async Task Fails(string error, string method, string path, object? body = null)
    {
        var (code, json) = await Send(method, path, body);
        Assert.NotEqual(HttpStatusCode.OK, code);
        Assert.Equal(error, json.GetProperty("error").GetString());
    }

    public async Task<JsonElement[]> Events() => [.. (await Ok("GET", "home")).GetProperty("events").EnumerateArray()];
    public async Task<JsonElement?> Event(int id) => (await Events()).Cast<JsonElement?>().FirstOrDefault(e => e!.Value.GetProperty("id").GetInt32() == id);

    public async Task<int> Host(DateTime start, string run = "Rush 4h", bool secret = false, object? rules = null, string? name = null, string kind = "Trophy")
    {
        var home = await Ok("POST", "events", new { name, kind, run, rules, startAt = start, @private = secret });
        return home.GetProperty("events").EnumerateArray().Where(e => e.GetProperty("host") is { ValueKind: JsonValueKind.Object } h && h.GetProperty("id").GetInt32() == id)
            .Max(e => e.GetProperty("id").GetInt32());
    }
}

public class FunRunTests : IClassFixture<Site>, IAsyncLifetime
{
    // A Sunday, so Wednesday is the 6th and Saturday the 9th.
    static readonly DateTime Sunday = new(2027, 1, 3, 12, 0, 0, DateTimeKind.Utc);
    static readonly DateTime Wed = new(2027, 1, 6, 20, 0, 0, DateTimeKind.Utc), Sat = new(2027, 1, 9, 20, 0, 0, DateTimeKind.Utc);
    readonly Site _site;
    Player _a = null!, _b = null!, _c = null!;

    public FunRunTests(Site site) => _site = site;

    public async Task InitializeAsync()
    {
        _site.Clock.Now = Sunday;
        await _site.Reset();
        _a = await Player.New(_site, "Alva");
        _b = await Player.New(_site, "Kettil");
        _c = await Player.New(_site, "Runa");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    static bool? Tournament(JsonElement e) => e.GetProperty("tournament").ValueKind == JsonValueKind.Null ? null : e.GetProperty("tournament").GetBoolean();
    static string? Text(JsonElement e, string name) => e.GetProperty(name).GetString();
    static object Custom(string? combat = "Hard", int hours = 4, string toggle = "nomap") => new
    {
        hours, modifiers = new Dictionary<string, string?> { ["Combat"] = combat, ["DeathPenalty"] = "Hard" }, toggles = new[] { toggle },
        drops = "Fair", cheatDeath = false, immortal = false, closeInvasions = false, markers = "Normal", boats = 1.5, processing = 0.5,
    };
    async Task<int> Official(DateTime start)
    {
        await _site.Tick();
        return (await _a.Events()).Single(e => e.GetProperty("startAt").GetDateTime() == start).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Official_events_are_made_once_and_need_no_sign_in_to_see()
    {
        await _site.Tick();
        await _site.Tick();
        var home = await _site.CreateClient().GetFromJsonAsync<JsonElement>("/api/funrun/home");
        Assert.Equal(JsonValueKind.Null, home.GetProperty("me").ValueKind);
        var events = home.GetProperty("events").EnumerateArray().ToArray();
        Assert.Equal([Wed, Sat, Wed.AddDays(7), Sat.AddDays(7)], events.Select(e => e.GetProperty("startAt").GetDateTime()));
        Assert.Equal([false, true, false, true], events.Select(Tournament));
        Assert.Equal(["Quick 3h", "Rush 4h", "Quick 3h", "Rush 4h"], events.Select(e => Text(e, "run")));
    }

    [Fact]
    public async Task Changes_need_a_sign_in()
    {
        var id = await Official(Wed);
        var anyone = _site.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.PostAsync($"/api/funrun/events/{id}/join", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.PutAsJsonAsync("/api/funrun/me", new { name = "jv" })).StatusCode);
        anyone.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "made-up");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anyone.PostAsync($"/api/funrun/events/{id}/join", null)).StatusCode);
    }

    [Fact]
    public async Task Player_name_is_2_to_16_characters_without_formatting()
    {
        Assert.Equal("Alva", Text((await _a.Ok("GET", "home")).GetProperty("me"), "name"));
        Assert.Equal("jv", Text((await _a.Ok("PUT", "me", new { name = "  jv " })).GetProperty("me"), "name"));
        foreach (var bad in new[] { "j", "12345678901234567", "<b>jv", "a\nb", "" }) await _a.Fails("name", "PUT", "me", new { name = bad });
        Assert.Equal("jv", Text((await _a.Ok("GET", "home")).GetProperty("me"), "name"));
    }

    [Fact]
    public async Task Two_in_48_hours_ahead_makes_a_tournament_for_good()
    {
        var start = Sunday.AddDays(3);
        var two = await _a.Host(start);
        var one = await _a.Host(start.AddHours(1));
        await _b.Ok("POST", $"events/{two}/join");
        Assert.Null(Tournament((await _a.Event(two))!.Value));
        await _site.Tick(start - TimeSpan.FromHours(48) - TimeSpan.FromSeconds(1));
        Assert.Null(Tournament((await _a.Event(two))!.Value));
        await _site.Tick(start - TimeSpan.FromHours(47));
        Assert.True(Tournament((await _a.Event(two))!.Value));
        Assert.False(Tournament((await _a.Event(one))!.Value));
        // Neither dropping out nor joining later changes it.
        await _b.Ok("DELETE", $"events/{two}/join");
        await _b.Ok("POST", $"events/{one}/join");
        await _site.Tick();
        Assert.True(Tournament((await _a.Event(two))!.Value));
        Assert.False(Tournament((await _a.Event(one))!.Value));
    }

    [Fact]
    public async Task Short_notice_private_and_custom_events_are_practice()
    {
        var far = Sunday.AddDays(5);
        foreach (var id in new[] { await _a.Host(Sunday.AddHours(47)), await _a.Host(far, secret: true), await _a.Host(far, "Custom", rules: Custom()) })
            Assert.False(Tournament((await _a.Event(id))!.Value));
    }

    [Fact]
    public async Task The_host_can_change_or_cancel_until_someone_else_joins()
    {
        var start = Sunday.AddDays(4);
        var id = await _a.Host(start);
        object to = new { name = "Val-Con", kind = "Boss", run = "Quick", startAt = start.AddHours(2), @private = false };
        await _b.Fails("gone", "PUT", $"events/{id}", to);
        await _a.Ok("PUT", $"events/{id}", to);
        var e = (await _a.Event(id))!.Value;
        Assert.Equal(("Val-Con", "Quick", start.AddHours(2 + 48)), (Text(e, "name"), Text(e, "run"), e.GetProperty("endAt").GetDateTime()));
        await _b.Ok("POST", $"events/{id}/join");
        await _a.Fails("locked", "PUT", $"events/{id}", to);
        await _a.Fails("locked", "DELETE", $"events/{id}");
        await _b.Ok("DELETE", $"events/{id}/join");
        await _a.Ok("DELETE", $"events/{id}");
        Assert.Null(await _a.Event(id));
        await _b.Fails("gone", "POST", $"events/{id}/join");
    }

    [Fact]
    public async Task More_fun_reaches_everyone_and_old_rules_go_without()
    {
        object Rules(bool moreFun) => new
        {
            hours = 4, modifiers = new Dictionary<string, string>(), toggles = Array.Empty<string>(), drops = "Fair",
            cheatDeath = false, immortal = false, closeInvasions = false, markers = "Normal", boats = 1, processing = 1, moreFun,
        };
        var id = await _a.Host(Sunday.AddDays(4), "Custom", rules: Rules(true));
        Assert.True((await _b.Event(id))!.Value.GetProperty("rules").GetProperty("moreFun").GetBoolean());
        var old = await _a.Host(Sunday.AddDays(5), "Custom", rules: Custom()); // from a version without it
        Assert.False((await _b.Event(old))!.Value.GetProperty("rules").GetProperty("moreFun").GetBoolean());
    }

    [Fact]
    public async Task Bad_events_are_refused()
    {
        var start = Sunday.AddDays(4);
        async Task No(string error, object body) => await _a.Fails(error, "POST", "events", body);
        await No("time", new { kind = "Trophy", run = "Rush 4h", startAt = Sunday.AddMinutes(5), @private = false });
        await No("time", new { kind = "Trophy", run = "Rush 4h", startAt = Sunday.AddDays(61), @private = false });
        await No("rules", new { kind = "Trophy", run = "Casual Hunt", startAt = start, @private = false });
        await No("rules", new { kind = "Boss", run = "Rush 4h", startAt = start, @private = false });
        await No("rules", new { kind = "Trophy", run = "Custom", startAt = start, @private = false });
        await No("rules", new { kind = "Boss", run = "Custom", rules = Custom(hours: 4), startAt = start, @private = false }); // no time limit
        await No("rules", new { kind = "Trophy", run = "Rush 4h", rules = Custom(), startAt = start, @private = false });
        await No("rules", new { kind = "Trophy", run = "Custom", rules = Custom(hours: 9), startAt = start, @private = false });
        await No("rules", new { kind = "Trophy", run = "Custom", rules = Custom(toggle: "devcommands 1"), startAt = start, @private = false });
        await No("rules", new { kind = "Trophy", run = "Custom", rules = Custom(combat: null), startAt = start, @private = false });
        await No("eventName", new { name = "A name well over twenty", kind = "Trophy", run = "Rush 4h", startAt = start, @private = false });
        for (var i = 0; i < 3; i++) await _a.Host(start.AddHours(i));
        await No("tooMany", new { kind = "Trophy", run = "Rush 4h", startAt = start, @private = false });
    }

    [Fact]
    public async Task Private_events_show_only_with_the_code_and_stay_listed()
    {
        var id = await _a.Host(Sunday.AddDays(2), secret: true);
        var code = Text((await _a.Event(id))!.Value, "code")!;
        Assert.Matches("^[A-HJKMNP-Z2-9]{6}$", code);
        Assert.Null(await _b.Event(id));
        await _b.Fails("gone", "POST", $"events/{id}/join");
        await _b.Fails("gone", "GET", $"events/{id}");
        await _b.Fails("code", "POST", "join", new { code = "ABCDEF" });
        await _b.Ok("POST", "join", new { code = $" {code.ToLower()[..3]}-{code.ToLower()[3..]} " });
        Assert.Equal(code, Text((await _b.Event(id))!.Value, "code"));
        await _b.Ok("DELETE", $"events/{id}/join");
        var left = (await _b.Event(id))!.Value;
        Assert.False(left.GetProperty("in").GetBoolean());
        await _b.Ok("POST", $"events/{id}/join"); // no code needed again
        Assert.Null(await _c.Event(id));
    }

    [Fact]
    public async Task Guessing_codes_is_limited()
    {
        for (var i = 0; i < 10; i++) await _c.Fails("code", "POST", "join", new { code = "AAAAA" + i });
        Assert.Equal(HttpStatusCode.TooManyRequests, (await _c.Send("POST", "join", new { code = "AAAAAA" })).code);
        await _b.Fails("code", "POST", "join", new { code = "AAAAAA" }); // someone else still can
    }

    [Fact]
    public async Task The_seed_comes_10_minutes_before_and_only_for_those_in()
    {
        var id = await Official(Wed);
        await _a.Ok("POST", $"events/{id}/join");
        await _site.Tick(Wed.AddMinutes(-10).AddSeconds(-1));
        Assert.Null(Text((await _a.Event(id))!.Value, "seed"));
        await _a.Fails("early", "POST", $"events/{id}/progress", new { });
        await _site.Tick(Wed.AddMinutes(-10));
        Assert.Equal(10, Text((await _a.Event(id))!.Value, "seed")!.Length);
        Assert.Null(Text((await _b.Event(id))!.Value, "seed"));
        Assert.Equal(JsonValueKind.Null, (await _b.Ok("GET", $"events/{id}")).GetProperty("event").GetProperty("seed").ValueKind);
        await _b.Ok("POST", $"events/{id}/join"); // still time
        _site.Clock.Now = Wed;
        await _c.Fails("started", "POST", $"events/{id}/join");
        await _b.Fails("started", "DELETE", $"events/{id}/join");
    }

    [Fact]
    public async Task An_event_nobody_is_in_is_cancelled()
    {
        var id = await Official(Wed);
        await _a.Ok("POST", $"events/{id}/join");
        await _a.Ok("DELETE", $"events/{id}/join");
        await _site.Tick(Wed.AddMinutes(-10));
        Assert.Null(await _a.Event(id));
        await _site.Tick();
        Assert.DoesNotContain(await _a.Events(), e => e.GetProperty("startAt").GetDateTime() == Wed);
    }

    [Fact]
    public async Task A_hosted_tournament_takes_saturdays_place()
    {
        var official = await Official(Sat);
        var practice = await _a.Host(Sat.AddHours(-3), secret: true);
        var con = await _a.Host(Sat.AddHours(-2), name: "Val-Con");
        await _b.Ok("POST", $"events/{con}/join");
        await _b.Ok("POST", "join", new { code = Text((await _a.Event(practice))!.Value, "code") });
        await _site.Tick(Sat.AddDays(-3));
        Assert.NotNull(await _a.Event(official)); // not settled yet
        await _site.Tick(Sat.AddDays(-2));
        Assert.Null(await _a.Event(official));
        Assert.True(Tournament((await _a.Event(con))!.Value));
        Assert.Contains(await _a.Events(), e => e.GetProperty("startAt").GetDateTime() == Sat.AddDays(7)); // next week's is untouched
    }

    [Fact]
    public async Task Results_are_scored_here_merged_and_ranked()
    {
        var id = await Official(Sat);
        foreach (var p in new[] { _a, _b, _c }) await p.Ok("POST", $"events/{id}/join");
        await _site.Tick(Sat.AddMinutes(-9));
        await _a.Ok("POST", $"events/{id}/progress", new { });
        Assert.True((await _b.Ok("GET", $"events/{id}")).GetProperty("players").EnumerateArray().Single(p => p.GetProperty("id").GetInt32() == _a.Id).GetProperty("loaded").GetBoolean());

        _site.Clock.Now = Sat.AddMinutes(30);
        async Task<JsonElement[]> Report(Player p, Dictionary<string, double> got, double[]? deaths = null, bool done = false) =>
            [.. (await p.Ok("POST", $"events/{id}/progress", new { log = new { got, deaths = deaths ?? [], logouts = new[] { 5.0 } }, done })).GetProperty("players").EnumerateArray()];
        int Score(JsonElement[] rows, Player p) => rows.Single(r => r.GetProperty("id").GetInt32() == p.Id).GetProperty("score").GetInt32();

        // Boar, deer and neck are 10 each and the Meadows set adds 20; Rush: a death costs 10, a logout 5.
        var rows = await Report(_a, new() { ["TrophyBoar"] = 60, ["TrophyDeer"] = 90, ["TrophyNeck"] = 120 }, [200]);
        Assert.Equal(50 - 10 - 5, Score(rows, _a));
        // A late, shorter report takes nothing back; made-up, future and unknown things don't count.
        rows = await Report(_a, new() { ["TrophyBoar"] = 900, ["TrophyMadeUp"] = 1, ["TrophyFader"] = 9000, ["TrophyWolf"] = -5 });
        Assert.Equal(35, Score(rows, _a));
        Assert.Equal(60, rows[0].GetProperty("got").GetProperty("TrophyBoar").GetDouble());
        // The main menu has the leader first, with the score.
        var live = (await _c.Event(id))!.Value.GetProperty("players").EnumerateArray().ToArray();
        Assert.Equal((_a.Id, 35), (live[0].GetProperty("id").GetInt32(), live[0].GetProperty("score").GetInt32()));
        // Same score, but sooner.
        rows = await Report(_b, new() { ["TrophyGhost"] = 30, ["TrophyLeech"] = 40 });
        Assert.Equal(35, Score(rows, _b));
        Assert.Equal([_b.Id, _a.Id, _c.Id], rows.Select(r => r.GetProperty("id").GetInt32()));
        // Done is done.
        await Report(_b, [], done: true);
        rows = await Report(_b, new() { ["TrophyWolf"] = 100 });
        Assert.Equal(35, Score(rows, _b));

        _site.Clock.Now = Sat.AddHours(4).AddMinutes(16);
        await _a.Fails("over", "POST", $"events/{id}/progress", new { });
    }

    static string Path(params (float t, short x, short z, byte kind)[] points) =>
        Convert.ToBase64String(FunRunWatch.Write([.. points.Select(p => new FunRunWatch.Point(p.t, p.x, p.z, p.kind))]));

    [Fact]
    public async Task Paths_are_kept_once_and_can_be_watched()
    {
        var id = await Official(Sat);
        foreach (var p in new[] { _a, _b }) await p.Ok("POST", $"events/{id}/join");
        await _site.Tick(Sat.AddMinutes(-9));

        // Before the start: no seed and no paths for people watching.
        Assert.Equal("", Text(await _c.Ok("GET", $"events/{id}/watch"), "seed"));
        await _c.Fails("gone", "GET", $"events/{id}/paths/all");

        _site.Clock.Now = Sat.AddMinutes(10);
        async Task<float> Report(string? path, object? log = null) =>
            (await _a.Ok("POST", $"events/{id}/progress", new { log, path })).GetProperty("pathT").GetSingle();
        async Task<JsonElement[]> Points() => [.. (await _c.Ok("GET", $"events/{id}/paths/all")).GetProperty("paths").GetProperty(_a.Id.ToString()).EnumerateArray()];

        Assert.Equal(-1, await Report(null));
        Assert.Equal(20, await Report(Path((10, 1, 2, 0), (20, 30, -40, 1))));
        Assert.Equal(20, await Report(Path((10, 1, 2, 0), (20, 30, -40, 1)))); // the answer got lost: sent again
        // The rest counts; one from the future, one out of order and an unknown kind don't.
        Assert.Equal(300, await Report(Path((20, 30, -40, 1), (300, 500, 600, 2), (299, 1, 1, 0), (301, 1, 1, 9), (9000, 1, 1, 0)), new { got = new Dictionary<string, double> { ["TrophyBoar"] = 300 }, deaths = new[] { 100.0 }, logouts = Array.Empty<double>() }));
        var points = await Points();
        Assert.Equal([10, 20, 300], points.Select(p => p.GetProperty("t").GetInt32()));
        Assert.Equal((500, 600, true), (points[2].GetProperty("x").GetInt32(), points[2].GetProperty("z").GetInt32(), points[2].GetProperty("j").GetBoolean()));

        var watch = await _c.Ok("GET", $"events/{id}/watch");
        Assert.NotEqual("", Text(watch, "seed"));
        var logs = watch.GetProperty("players").EnumerateArray().Single(p => p.GetProperty("userId").GetInt32() == _a.Id).GetProperty("logs").EnumerateArray().ToArray();
        Assert.Equal(["PenaltyDeath", "TrophyBoar"], logs.Select(l => Text(l, "code")));
        Assert.Equal([30, 500], logs.Select(l => l.GetProperty("x").GetInt32()));
        Assert.Contains((await _c.Ok("GET", "watch")).GetProperty("data").EnumerateArray(), e => e.GetProperty("id").GetInt32() == id);
        // Only players send.
        Assert.NotEqual(HttpStatusCode.OK, (await _c.Send("POST", $"events/{id}/progress", new { path = Path((400, 1, 1, 0)) })).code);
    }

    [Fact]
    public async Task Watching_live_gets_everything_so_far_and_then_each_new_piece()
    {
        var id = await Official(Sat);
        foreach (var p in new[] { _a, _b }) await p.Ok("POST", $"events/{id}/join");
        await _site.Tick(Sat.AddMinutes(-9));
        _site.Clock.Now = Sat.AddMinutes(10);
        await _a.Ok("POST", $"events/{id}/progress", new { path = Path((10, 1, 2, 0)) });

        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var stream = new StreamReader(await _site.CreateClient().GetStreamAsync($"/api/funrun/events/{id}/paths", stop.Token));
        async Task<JsonElement> Next(string type)
        {
            while (await stream.ReadLineAsync(stop.Token) is { } line)
                if (line.StartsWith("data: ") && JsonDocument.Parse(line[6..]).RootElement is var d && (type == "init" ? d.TryGetProperty("paths", out _) : d.TryGetProperty("type", out var t) && t.GetString() == type)) return d;
            throw new InvalidOperationException("The stream ended");
        }
        Assert.Equal(1, (await Next("init")).GetProperty("paths").GetProperty(_a.Id.ToString()).GetArrayLength());
        await _b.Ok("POST", $"events/{id}/progress", new { path = Path((50, 7, 8, 0)) });
        var piece = await Next("path");
        Assert.Equal((_b.Id.ToString(), 7), (Text(piece, "playerId"), piece.GetProperty("data")[0].GetProperty("x").GetInt32()));
        await _a.Ok("POST", $"events/{id}/progress", new { log = new { got = new Dictionary<string, double> { ["TrophyBoar"] = 60 }, deaths = Array.Empty<double>(), logouts = Array.Empty<double>() } });
        Assert.Equal(10, (await Next("score")).GetProperty("data")[0].GetProperty("score").GetInt32());
    }

    [Fact]
    public async Task Events_need_the_latest_version()
    {
        var id = await Official(Wed);
        _a.Version = "0.10.9";
        await _a.Fails("version", "POST", $"events/{id}/join");
        await _a.Fails("version", "POST", "events", new { kind = "Trophy", run = "Rush 4h", startAt = Sat, @private = true });
        _a.Version = null; // 0.10.0: told in words it has
        await _a.Fails("rules", "POST", $"events/{id}/join");
        Assert.Equal("Update FunRun to 0.11.0", Text((await _a.Event(id))!.Value, "name"));
        Assert.Equal("0.11.0", Text((await _a.Ok("GET", "home")).GetProperty("check"), "latest"));
        foreach (var v in new[] { "0.11.0", "0.12.0-beta" })
        {
            _a.Version = v;
            await _a.Ok("POST", $"events/{id}/join");
            Assert.Null(Text((await _a.Event(id))!.Value, "name"));
        }

        // Signed up, then a release came: no seed until they update, but once loaded in they can always go back.
        await _site.Tick(Wed.AddMinutes(-9));
        _a.Version = "0.10.9";
        Assert.Null(Text((await _a.Event(id))!.Value, "seed"));
        _a.Version = "0.11.0";
        Assert.NotNull(Text((await _a.Event(id))!.Value, "seed"));
        await _a.Ok("POST", $"events/{id}/progress", new { });
        _a.Version = "0.10.9";
        Assert.NotNull(Text((await _a.Event(id))!.Value, "seed"));
    }

    [Fact]
    public async Task Automatic_events_are_named_after_their_runs()
    {
        var (practice, tournament) = (await Official(Wed), await Official(Sat));
        var rows = (await _a.Ok("GET", "watch")).GetProperty("data").EnumerateArray().ToDictionary(e => e.GetProperty("id").GetInt32(), e => Text(e, "name"));
        Assert.Equal("Quicky Practice", rows[practice]);
        Assert.Equal("Rush Tournament", rows[tournament]);
    }

    [Fact]
    public async Task Only_tournaments_refuse_mods()
    {
        var practice = await Official(Wed);
        var tournament = await Official(Sat);
        _a.Mods = "funrun.valheim,some%20cheat";
        await _a.Ok("POST", $"events/{practice}/join");
        await _a.Fails("mods", "POST", $"events/{tournament}/join");
        _a.Mods = "funrun.valheim,com.oathorse.tuba,wearable_trophies,com.babelthuap.disablebuildmenudrag";
        await _a.Ok("POST", $"events/{tournament}/join");
        await _site.Tick(Sat.AddMinutes(-9));
        _a.Mods = "some%20cheat";
        await _a.Fails("mods", "POST", $"events/{tournament}/progress", new { });
        _a.Mods = "";
        await _a.Ok("POST", $"events/{tournament}/progress", new { });
    }

    [Fact]
    public async Task Private_events_are_watched_only_by_those_in_them()
    {
        var id = await _a.Host(Sat, secret: true);
        await _site.Tick();
        await _c.Fails("gone", "GET", $"events/{id}/watch");
        await _c.Fails("gone", "GET", $"events/{id}/paths/all");
        Assert.DoesNotContain((await _c.Ok("GET", "watch")).GetProperty("data").EnumerateArray(), e => e.GetProperty("id").GetInt32() == id);
        Assert.Equal(id, (await _a.Ok("GET", $"events/{id}/watch")).GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task The_leaderboard_is_each_players_best_finished_tournament()
    {
        async Task Play(DateTime start, params (Player who, string trophy)[] results)
        {
            var id = await Official(start);
            foreach (var (who, _) in results) await who.Ok("POST", $"events/{id}/join");
            await _site.Tick(start.AddMinutes(-10));
            _site.Clock.Now = start.AddHours(1);
            foreach (var (who, trophy) in results) await who.Ok("POST", $"events/{id}/progress", new { log = new { got = new Dictionary<string, double> { [trophy] = 100 } } });
        }
        async Task<(int, int)[]> Board(string run = "Rush 4h") => [.. (await _a.Ok("GET", $"leaderboard?kind=Trophy&run={run}")).EnumerateArray()
            .Select(r => (r.GetProperty("player").GetProperty("id").GetInt32(), r.GetProperty("score").GetInt32()))];

        await Play(Wed, (_a, "TrophyFader"));
        await Play(Sat, (_a, "TrophyWolf"), (_b, "TrophyBoar"));
        Assert.Empty(await Board()); // still running
        await _site.Tick(Sat.AddHours(4));
        Assert.Equal([(_a.Id, 30), (_b.Id, 10)], await Board());
        await Play(Sat.AddDays(7), (_a, "TrophyBoar"), (_b, "TrophyHare"));
        var id = (await _a.Events()).First(e => e.GetProperty("in").GetBoolean()).GetProperty("id").GetInt32();
        var me = (await _a.Ok("GET", $"events/{id}")).GetProperty("players").EnumerateArray().Single(p => p.GetProperty("id").GetInt32() == _a.Id);
        Assert.Equal(30, me.GetProperty("best").GetProperty("score").GetInt32()); // the one to beat
        await _site.Tick(Sat.AddDays(7).AddHours(4));
        Assert.Equal([(_b.Id, 40), (_a.Id, 30)], await Board());
        Assert.Empty(await Board("Quick 3h")); // Wednesday is practice
        await _a.Fails("gone", "GET", "leaderboard?kind=Trophy&run=Custom");
    }

    static object Killed(bool done, params string[] bosses) =>
        new { log = new { got = bosses.Select((b, i) => (b, t: 600.0 * (i + 1))).ToDictionary(x => x.b, x => x.t) }, done };

    [Fact]
    public async Task A_boss_run_ends_when_everyone_is_done()
    {
        var start = Sunday.AddDays(3);
        var id = await _a.Host(start, "Quick", kind: "Boss");
        foreach (var p in new[] { _b, _c }) await p.Ok("POST", $"events/{id}/join");
        await _site.Tick(start.AddHours(-47));
        await _site.Tick(start.AddMinutes(-9));
        foreach (var p in new[] { _a, _b }) await p.Ok("POST", $"events/{id}/progress", new { }); // Runa never loads in
        async Task<int[]> Board() => [.. (await _a.Ok("GET", "leaderboard?kind=Boss&run=Quick")).EnumerateArray().Select(r => r.GetProperty("player").GetProperty("id").GetInt32())];
        async Task<DateTime> End() => (await _a.Ok("GET", $"events/{id}")).GetProperty("event").GetProperty("endAt").GetDateTime();

        await _site.Tick(start.AddHours(30)); // far past any limit
        await _a.Ok("POST", $"events/{id}/progress", Killed(true, "eikthyr", "elder"));
        Assert.Equal([_a.Id], await Board()); // counts at once, with the other still playing
        await _site.Tick();
        Assert.Equal(start.AddHours(48), await End());
        await _b.Ok("POST", $"events/{id}/progress", Killed(false, "eikthyr"));
        await _site.Tick(start.AddHours(31));
        await _b.Ok("POST", $"events/{id}/progress", Killed(true, "eikthyr"));
        Assert.NotNull(await _a.Event(id));
        await _site.Tick();
        Assert.Equal(start.AddHours(31), await End());
        Assert.Null(await _a.Event(id));
        Assert.Equal([_a.Id, _b.Id], await Board());
        var watch = await _a.Ok("GET", $"events/{id}/watch");
        Assert.True(watch.GetProperty("noLimit").GetBoolean());
        Assert.Equal(start.AddSeconds(1200 + 60), watch.GetProperty("playedTo").GetDateTime());
    }

    [Fact]
    public async Task A_boss_run_waits_an_hour_for_latecomers_and_two_days_for_the_missing()
    {
        var start = Sunday.AddHours(3);
        var id = await _a.Host(start, "Immortal", kind: "Boss");
        await _b.Ok("POST", $"events/{id}/join");
        await _site.Tick(start.AddMinutes(-9));
        _site.Clock.Now = start.AddMinutes(5);
        await _a.Ok("POST", $"events/{id}/progress", Killed(true));
        await _site.Tick(start.AddMinutes(59));
        await _b.Ok("POST", $"events/{id}/progress", Killed(false)); // late, but in
        await _site.Tick(start.AddHours(47));
        Assert.NotNull(await _a.Event(id));
        await _site.Tick(start.AddHours(48));
        Assert.Null(await _a.Event(id));
    }

    [Fact]
    public async Task Any_event_ends_as_soon_as_everyone_in_it_is_done()
    {
        var id = await Official(Sat);
        foreach (var p in new[] { _a, _b }) await p.Ok("POST", $"events/{id}/join");
        await _site.Tick(Sat.AddMinutes(-9));
        foreach (var p in new[] { _a, _b }) await p.Ok("POST", $"events/{id}/progress", new { });
        object Got(string trophy, bool done) => new { log = new { got = new Dictionary<string, double> { [trophy] = 100 } }, done };
        async Task<int> Ranked() => (await _a.Ok("GET", "leaderboard?kind=Trophy&run=Rush%204h")).GetArrayLength();

        await _site.Tick(Sat.AddMinutes(20));
        await _a.Ok("POST", $"events/{id}/progress", Got("TrophyWolf", true));
        await _site.Tick();
        Assert.NotNull(await _a.Event(id)); // the other is still playing
        Assert.Equal(0, await Ranked());
        await _b.Ok("POST", $"events/{id}/progress", Got("TrophyBoar", true));
        await _site.Tick();
        Assert.Null(await _a.Event(id));
        Assert.Equal(Sat.AddMinutes(20), (await _a.Ok("GET", $"events/{id}")).GetProperty("event").GetProperty("endAt").GetDateTime());
        Assert.Equal(2, await Ranked());
        var row = (await _a.Ok("GET", "watch")).GetProperty("data").EnumerateArray().Single(e => e.GetProperty("id").GetInt32() == id);
        Assert.Equal(4, row.GetProperty("hours").GetDouble()); // still the time limit it had
    }

    [Fact]
    public async Task An_event_waits_an_hour_for_someone_who_has_not_loaded_in()
    {
        var id = await Official(Sat);
        foreach (var p in new[] { _a, _b }) await p.Ok("POST", $"events/{id}/join");
        await _site.Tick(Sat.AddMinutes(-9));
        await _site.Tick(Sat.AddMinutes(5));
        await _a.Ok("POST", $"events/{id}/progress", new { done = true });
        await _site.Tick(Sat.AddMinutes(59));
        Assert.NotNull(await _b.Event(id));
        await _site.Tick(Sat.AddMinutes(60));
        Assert.Null(await _b.Event(id));
    }

    [Fact]
    public async Task Joining_at_once_makes_one_entry()
    {
        var id = await Official(Wed);
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _a.Ok("POST", $"events/{id}/join")));
        Assert.Single((await _a.Event(id))!.Value.GetProperty("players").EnumerateArray());
    }
}
