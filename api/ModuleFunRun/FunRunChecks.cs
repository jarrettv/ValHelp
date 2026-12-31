using System.Text.Json;

namespace ValHelpApi.ModuleFunRun;

/// <summary>
/// What a player's game needs for events: the latest FunRun, and in tournaments no mods but the allowed ones. The game
/// says both in headers and shows its own checklist from <see cref="Dto"/>. It's a check for honest players: a changed
/// game can say anything.
/// </summary>
public class FunRunChecks
{
    public const string VersionHeader = "X-FunRun-Version", ModsHeader = "X-FunRun-Mods";

    /// <summary>Mods that are fine in tournaments, by BepInEx id. They change looks, sounds or comfort, not the run.</summary>
    static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ["com.oathorse.Tuba"] = "Tuba Walk",
        ["com.oathorse.Yakkity"] = "Yakkity Fast",
        ["wearable_trophies"] = "Wearable Trophies",
        ["com.babelthuap.disablebuildmenudrag"] = "Disable Build Menu Drag",
    };

    /// <summary>Always there, so not worth listing: FunRun, and what comes with BepInEx.</summary>
    static readonly HashSet<string> Own = new(StringComparer.OrdinalIgnoreCase) { "funrun.valheim", "org.bepinex.valheim.displayinfo" };

    /// <param name="Latest">Null when it isn't known: then nobody is behind.</param>
    /// <param name="Mods">Names of the allowed mods by id.</param>
    /// <param name="Own">Ids to leave out of any list.</param>
    public record Dto(string? Latest, Dictionary<string, string> Mods, string[] Own);
    public Dto Rules { get; }

    /// <summary>The newest version is the one the site has for download, which every release updates.</summary>
    public FunRunChecks(IConfiguration config, IWebHostEnvironment env, ILogger<FunRunChecks> logger)
    {
        var latest = config["FUNRUN_VERSION"];
        var file = env.WebRootFileProvider.GetFileInfo("funrun/funrun.json");
        if (string.IsNullOrEmpty(latest) && file.Exists)
            try
            {
                using var s = file.CreateReadStream();
                latest = JsonDocument.Parse(s).RootElement.GetProperty("version").GetString();
            }
            catch (Exception e) { logger.LogError(e, "Reading funrun.json"); }
        Rules = new Dto(Number(latest) == null ? null : latest, Allowed, [.. Own]);
        logger.LogInformation("FunRun events need version {Version}", Rules.Latest ?? "(any)");
    }

    /// <summary>"0.10.0", or "0.10.0-beta" without the end.</summary>
    static Version? Number(string? v) => Version.TryParse(v?.Split('-', '+')[0], out var n) ? n : null;

    /// <summary>0.10.0 was the first with events, and the only one that doesn't say its version.</summary>
    static string Said(HttpContext ctx) => ctx.Request.Headers[VersionHeader].ToString() is { Length: > 0 } v ? v : "0.10.0";

    public bool Behind(HttpContext ctx) => Number(Rules.Latest) is { } latest && (Number(Said(ctx)) is not { } has || has < latest);

    /// <summary>0.10.0 can't show the checklist, but it can show an event's name.</summary>
    public string? OldNotice(HttpContext ctx) => ctx.Request.Headers.ContainsKey(VersionHeader) || !Behind(ctx) ? null : $"Update FunRun to {Rules.Latest}";

    public static bool ModsPass(HttpContext ctx) =>
        ctx.Request.Headers[ModsHeader].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Uri.UnescapeDataString).All(m => Allowed.ContainsKey(m) || Own.Contains(m));
}
