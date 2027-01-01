using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ValHelpApi.ModuleFunRun;

/// <summary>The rules of events, apart from the database so they're easy to read and test.</summary>
public static partial class FunRunRules
{
    /// <summary>When a hosted event becomes a tournament or practice, for good.</summary>
    public static readonly TimeSpan Notice = TimeSpan.FromHours(48);
    /// <summary>People in, host included, that make a tournament.</summary>
    public const int Enough = 2;
    /// <summary>The seed is made, Load In opens, and an event nobody is in is cancelled.</summary>
    public static readonly TimeSpan LoadIn = TimeSpan.FromMinutes(10);
    /// <summary>How long after the end a slow connection can still hand in its results.</summary>
    public static readonly TimeSpan Late = TimeSpan.FromMinutes(15);
    /// <summary>A hosted tournament this close to Saturday's official one takes its place.</summary>
    public static readonly TimeSpan SameDay = TimeSpan.FromHours(12);

    /// <summary>Boss Runs have no time limit. Their event ends when everyone who loaded in is done, or after this many hours.</summary>
    public const int BossOpenHours = 48;
    /// <summary>How long an event waits for someone who said they're in but hasn't loaded in, once everyone else is done.</summary>
    public static readonly TimeSpan Latecomers = TimeSpan.FromHours(1);

    public static readonly TimeSpan OfficialUtc = TimeSpan.FromHours(20);
    public const int MaxHosted = 3, MaxDaysAhead = 60;
    static readonly TimeSpan MinAhead = TimeSpan.FromMinutes(15);

    /// <summary>A preset that can be an event: how long it lasts at most and its world's Death Penalty.</summary>
    public record Preset(int Hours, string DeathPenalty);

    // Casual Hunt and Casual Rush never end, so they aren't here.
    public static readonly Dictionary<(string kind, string run), Preset> Presets = new()
    {
        [("Trophy", "Hunt 4h")] = new(4, "Default"),
        [("Trophy", "Rush 4h")] = new(4, "Easy"),
        [("Trophy", "Quick 3h")] = new(3, "VeryEasy"),
        [("Boss", "Classic")] = new(BossOpenHours, "Default"),
        [("Boss", "Quick")] = new(BossOpenHours, "Easy"),
        [("Boss", "Immortal")] = new(BossOpenHours, "Hardcore"),
        [("Boss", "Relaxed")] = new(BossOpenHours, "VeryEasy"),
    };

    // The mod's DeathPenalties: what a death and a logout cost a Trophy Run.
    static readonly Dictionary<string, (int death, int logout)> Costs = new()
    {
        ["Hardcore"] = (-99, -99), ["Hard"] = (-30, -10), ["Default"] = (-20, -10),
        ["Easy"] = (-10, -5), ["VeryEasy"] = (-5, 0), ["Casual"] = (0, 0),
    };

    /// <summary>A custom run's rules, as the mod's New Run screen has them.</summary>
    public record Custom(int Hours, Dictionary<string, string> Modifiers, string[] Toggles, string Drops,
        bool CheatDeath, bool Immortal, bool CloseInvasions, string Markers, float Boats, float Processing, bool MoreFun = false);

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static Custom? ReadCustom(string? json) => json == null ? null : JsonSerializer.Deserialize<Custom>(json, Json);
    public static string Write(Custom c) => JsonSerializer.Serialize(c, Json);

    static readonly string[] Sliders = ["Combat", "DeathPenalty", "Resources", "Raids", "Portals"];

    /// <summary>These rules end up in other players' worlds, so only what the screen can set gets through.</summary>
    public static bool IsValid(string kind, Custom? c) =>
        c is { Modifiers: not null, Toggles: not null, Drops: not null, Markers: not null } &&
        (kind == "Boss" ? c.Hours == 0 : c.Hours is >= 2 and <= 5) &&
        c.Modifiers.All(m => Sliders.Contains(m.Key) && m.Value != null && Word().IsMatch(m.Value)) &&
        c.Toggles.Length <= 8 && c.Toggles.All(t => t != null && Word().IsMatch(t)) &&
        c.Drops is "Vanilla" or "Fair" or "Fixed" or "Hundred" && c.Markers is "Normal" or "Audible" or "Fast" &&
        c.Boats is >= 1 and <= 2 && c.Processing is >= 0.1f and <= 1;

    [GeneratedRegex("^[A-Za-z]{1,24}$")]
    private static partial Regex Word();

    /// <summary>How long the event lasts at most, or null if it can't be an event.</summary>
    public static int? Hours(string kind, string run, Custom? custom) =>
        run == "Custom" ? kind is "Trophy" or "Boss" && IsValid(kind, custom) ? kind == "Boss" ? BossOpenHours : custom!.Hours : null
        : custom == null && Presets.TryGetValue((kind, run), out var p) ? p.Hours : null;

    public static (int death, int logout) CostOf(FunRunEvent e)
    {
        if (e.Kind != "Trophy") return (0, 0);
        var level = e.Run == "Custom" ? ReadCustom(e.Rules)?.Modifiers.GetValueOrDefault("DeathPenalty") ?? "Default"
            : Presets.GetValueOrDefault((e.Kind, e.Run))?.DeathPenalty ?? "Default";
        return Costs.GetValueOrDefault(level, Costs["Default"]);
    }

    /// <summary>What a new or changed hosted event is: practice from the start, or not settled yet (null).</summary>
    public static bool? FirstTournament(string run, bool isPrivate, DateTime start, DateTime now) =>
        run == "Custom" || isPrivate || start - now < Notice ? false : null;

    public static bool StartFits(DateTime start, DateTime now) =>
        start >= now + MinAhead && start <= now.AddDays(MaxDaysAhead);

    /// <summary>The next official slots, two Wednesdays and two Saturdays, soonest first.</summary>
    public static (DateTime start, string run, bool tournament)[] Official(DateTime now)
    {
        var slots = new List<(DateTime, string, bool)>();
        for (var day = now.Date; slots.Count < 4; day = day.AddDays(1))
        {
            var start = day + OfficialUtc;
            if (start - LoadIn <= now) continue;
            if (day.DayOfWeek == DayOfWeek.Wednesday && slots.Count(s => !s.Item3) < 2) slots.Add((start, "Quick 3h", false));
            if (day.DayOfWeek == DayOfWeek.Saturday && slots.Count(s => s.Item3) < 2) slots.Add((start, "Rush 4h", true));
        }
        return [.. slots];
    }

    // No 0/O or 1/I/L: people read these out to each other.
    const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    static string Random(int n) => RandomNumberGenerator.GetString(Alphabet, n);
    public static string NewCode() => Random(6);
    public static string NewSeed() => Random(10);
    public static string TidyCode(string? code) => new((code ?? "").ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).Take(16).ToArray());

    /// <summary>A text players see, tidied, or null if it doesn't fit. Angle brackets would be formatting in the game.</summary>
    public static string? Tidy(string? text, int min, int max)
    {
        var t = (text ?? "").Trim();
        return t.Length < min || t.Length > max || t.Any(c => char.IsControl(c) || c is '<' or '>') ? null : t;
    }

    /// <summary>The player name an account starts with: its own name, made to fit.</summary>
    public static string FirstName(string username)
    {
        var t = new string(username.Where(c => !char.IsControl(c) && c is not ('<' or '>')).ToArray()).Trim();
        if (t.Length > 16) t = t[..16].Trim();
        return t.Length < 2 ? (t + " Viking").Trim() : t;
    }

    /// <summary>
    /// Adds what the game reports to what's already known. Nothing is ever taken back and a trophy keeps its first time,
    /// so a repeated or late report does no harm. Times outside what has been played so far are dropped.
    /// </summary>
    public static void Merge(FunRunEvent e, FunRunEntry entry, FunRunLog report, DateTime now)
    {
        var log = FunRunLog.Read(entry.Log);
        var limit = Math.Min((e.EndAt - e.StartAt).TotalSeconds, (now - e.StartAt).TotalSeconds + 30);
        bool Fits(double t) => t >= 0 && t <= limit;
        foreach (var (what, t) in report.Got ?? [])
            if (Fits(t) && (e.Kind == "Boss" ? FunRunScores.Bosses.Contains(what) : FunRunScores.Trophies.ContainsKey(what)))
                log.Got.TryAdd(what, t);
        List<double> More(List<double> had, List<double>? told) =>
            told?.Where(Fits).Take(500).ToList() is { } t && t.Count > had.Count ? t : had;
        log.Deaths = More(log.Deaths, report.Deaths);
        log.Logouts = More(log.Logouts, report.Logouts);

        entry.Log = log.Write();
        entry.Count = log.Got.Count;
        entry.LastAt = log.Got.Count == 0 ? 0 : log.Got.Values.Max();
        entry.Score = e.Kind == "Boss" ? log.Got.Count
            : FunRunScores.Score(log.Got.Keys, log.Deaths.Count, log.Logouts.Count, CostOf(e));
        entry.UpdatedAt = now;
    }

    /// <summary>Best first: the score (bosses, in a Boss Run), then whoever got there sooner.</summary>
    public static int Compare((int score, double lastAt) a, (int score, double lastAt) b) =>
        a.score != b.score ? b.score.CompareTo(a.score) : a.lastAt.CompareTo(b.lastAt);
}
