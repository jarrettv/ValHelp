using System.Text.Json;

namespace ValHelpApi.ModuleFunRun;

// Events for the FunRun mod. Tables: Migrations/FunRun.sql. Trophy Hunt's events (ModuleEvents) are separate.

/// <summary>A run with a start time and other people in it.</summary>
public class FunRunEvent
{
    public int Id { get; set; }
    /// <summary>Given by the host; null shows as "Kettil's Event", or the weekday for official ones.</summary>
    public string? Name { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    /// <summary>"Trophy" or "Boss".</summary>
    public string Kind { get; set; } = "";
    /// <summary>The mod's preset id, e.g. "Rush 4h", or "Custom".</summary>
    public string Run { get; set; } = "";
    /// <summary>A custom run's rules (<see cref="FunRunRules.Custom"/> as JSON); null for presets.</summary>
    public string? Rules { get; set; }
    /// <summary>Null for the official Wednesday and Saturday events.</summary>
    public int? HostId { get; set; }
    /// <summary>One per official slot, e.g. "2027-01-06", so it's only ever made once.</summary>
    public string? OfficialKey { get; set; }
    /// <summary>The join code. Only private events have one.</summary>
    public string? Code { get; set; }
    /// <summary>Made 10 minutes before the start.</summary>
    public string? Seed { get; set; }
    /// <summary>Counts for the leaderboard. Null until a hosted event is settled, 48 hours ahead.</summary>
    public bool? Tournament { get; set; }
    public bool Cancelled { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<FunRunEntry> Entries { get; set; } = [];
}

/// <summary>A player in an event, and how it went.</summary>
public class FunRunEntry
{
    public int EventId { get; set; }
    public int UserId { get; set; }
    public DateTime JoinedAt { get; set; }
    /// <summary>They dropped out. Kept, so a private event stays on their list.</summary>
    public DateTime? LeftAt { get; set; }
    public DateTime? LoadedAt { get; set; }
    /// <summary>They're done before the time is up: gave up, got everything, or died in an Immortal run.</summary>
    public DateTime? DoneAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    /// <summary><see cref="FunRunLog"/> as JSON.</summary>
    public string Log { get; set; } = "{}";
    public int Score { get; set; }
    /// <summary>Trophies, or bosses.</summary>
    public int Count { get; set; }
    /// <summary>Seconds into the event of the last trophy or boss: the earlier wins a tie.</summary>
    public double LastAt { get; set; }
}

/// <summary>What happened to a player, all in seconds since the start.</summary>
public class FunRunLog
{
    /// <summary>Trophies by prefab name, or bosses by the mod's key.</summary>
    public Dictionary<string, double> Got { get; set; } = [];
    public List<double> Deaths { get; set; } = [];
    public List<double> Logouts { get; set; } = [];

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static FunRunLog Read(string json) => JsonSerializer.Deserialize<FunRunLog>(json, Json) ?? new();
    public string Write() => JsonSerializer.Serialize(this, Json);
}

/// <summary>Where a player went, 9 bytes a point (<see cref="FunRunWatch.Read"/>). Apart from the entry, so the menu never loads it.</summary>
public class FunRunPath
{
    public int EventId { get; set; }
    public int UserId { get; set; }
    public byte[] Points { get; set; } = [];
    /// <summary>When the last point is, in seconds since the start.</summary>
    public float LastT { get; set; }
}

/// <summary>The name other players see. Until it's changed, the account's own.</summary>
public class FunRunPlayer
{
    public int UserId { get; set; }
    public string Name { get; set; } = "";
}
