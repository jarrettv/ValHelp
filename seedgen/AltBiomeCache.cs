using System.Collections.Concurrent;
using System.IO.Compression;
using Vh.World;
using Vh.World.Locations;

namespace SeedGen;

/// <summary>
/// A seed's biome variants (<c>oracle.altbiomes.json</c> / <c>.u8.gz</c>). The game
/// doesn't save them with the world: it assigns them again on every load, from the
/// rules of the build that's running. So unlike the locations in the seed's db they
/// must follow the current rules. Each seed dir is stamped with the rules it has in
/// <c>alt.ver</c>; variants from other rules are recomputed (a few seconds, no server
/// boot) the first time one is asked for.
/// </summary>
public static class AltBiomeCache
{
    /// <summary>Bump when AltBiomeExport's output changes. New game rules need no bump:
    /// their game version (Data/locations.json) is part of the stamp.</summary>
    const int Format = 1;

    const string Sectors = "oracle.altbiomes.json", Grid = "oracle.altbiomes.u8.gz";
    public static readonly HashSet<string> Files = [Sectors, Grid];

    static readonly Lazy<string> s_stamp = new(() => $"{Format}:{LocationRule.LoadEmbedded().GameVersion}");
    static readonly ConcurrentDictionary<string, object> s_locks = new();

    /// <summary>After a server job: the game itself just wrote them.</summary>
    public static void MarkCurrent(string dir)
    {
        if (Files.All(f => File.Exists(Path.Combine(dir, f))))
            File.WriteAllText(Path.Combine(dir, "alt.ver"), s_stamp.Value);
    }

    static bool IsCurrent(string dir)
    {
        var ver = Path.Combine(dir, "alt.ver");
        return File.Exists(ver) && File.ReadAllText(ver) == s_stamp.Value;
    }

    public static void EnsureCurrent(string dir, int seedHash, int worldGen)
    {
        // Only finished seeds; a missing one is a 404 as before.
        if (IsCurrent(dir) || !File.Exists(Path.Combine(dir, "bvec"))) return;
        lock (s_locks.GetOrAdd(dir, _ => new object()))
        {
            if (IsCurrent(dir)) return;
            var (_, rules, _) = LocationRule.LoadEmbedded();
            var biomes = BiomeData.Build(WorldGrid.GenerateParallel(seedHash, worldGen), seedHash, rules);
            using var gz = new MemoryStream();
            using (var z = new GZipStream(gz, CompressionLevel.Optimal, leaveOpen: true)) z.Write(AltBiomeExport.Grid(biomes));
            Replace(Path.Combine(dir, Grid), gz.ToArray());
            Replace(Path.Combine(dir, Sectors), System.Text.Encoding.UTF8.GetBytes(AltBiomeExport.Json(biomes)));
            MarkCurrent(dir);
        }
    }

    // Write-then-move so a concurrent reader never sees a half-written file.
    static void Replace(string path, byte[] bytes)
    {
        File.WriteAllBytes(path + ".tmp", bytes);
        File.Move(path + ".tmp", path, overwrite: true);
    }
}
