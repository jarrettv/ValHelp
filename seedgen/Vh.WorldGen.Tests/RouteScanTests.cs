using Vh.Numerics;
using Vh.World;
using Vh.World.Locations;
using Xunit;

namespace Vh.WorldGen.Tests;

/// <summary>
/// The seed finder's boss route score (<see cref="RouteScan"/>) and the shortcuts it takes, against
/// the plain worldgen they must agree with. Needs no fixtures. A class per slow part: xunit runs them side by side.
/// </summary>
public class BiomePointsTests
{
    static int Hash(string s) => StableHash.GetStableHashCode(s);

    /// <summary>One wrong cell shifts every random pick after it, so the lists must match exactly.</summary>
    [Theory]
    [InlineData("JVModsFun")]
    [InlineData("HHcLC5acQt")]   // had a Mistlands cell dipping under water on a base height that looked safe
    public void Points_are_the_full_grids(string name)
    {
        int seed = Hash(name);
        var plain = new WorldGenerator(seed, 2);
        var grid = new BiomeGrid(BiomeData.Size, 12f);
        grid.Fill(seed);
        var wg = WorldGenerator.WithoutDeepNorthStreams(seed, 2, grid);
        wg.AddDeepNorthStreams();
        Assert.Equal(plain.GetRiverPoints().Count, wg.GetRiverPoints().Count);
        var points = new BiomePoints();
        points.Start(wg, grid);
        foreach (var biome in new[] { Biome.Meadows, Biome.Swamp, Biome.Mountain, Biome.BlackForest, Biome.Plains, Biome.Mistlands, Biome.DeepNorth, Biome.AshLands })
        {
            points.Collect(biome);
            int above = 0, wrong = 0;
            for (int i = 0; i < points.Count; i++)
            {
                var p = points.Point(i);
                float x = grid.At[p.X], z = grid.At[p.Y];
                if (plain.GetBiome(x, z) != biome) wrong++;
                bool dry = plain.GetBiomeHeight(biome, x, z, out _, out _, out _, out _) >= 30f;
                bool listed = above < points.CountAbove && points.PointAbove(above) == p;
                if (listed) above++;
                if (dry != listed) wrong++;
            }
            Assert.True(points.Count > 1000, $"{biome}: {points.Count} points");
            Assert.True(wrong == 0, $"{biome}: {wrong} of {points.Count} wrong");
            Assert.Equal(points.CountAbove, above);
        }
    }
}

public class RouteScanTests
{
    static int Hash(string s) => StableHash.GetStableHashCode(s);

    [Fact]
    public void Score_adds_up_and_repeats()
    {
        var scan = new RouteScan(2);
        var a = scan.Score(Hash("r43"), -1f);
        Assert.True(a.Passed);
        Assert.InRange(a.Score, 40f, 100f);
        Assert.Equal(a.Score, a.Points.Sum(), 3);
        for (int i = 0; i < RouteScan.Parts.Length; i++) Assert.InRange(a.Points[i], 0f, RouteScan.Parts[i].Max);
        Assert.Equal(100f, RouteScan.Parts.Sum(p => p.Max));
        // Same again after another seed, so nothing carries over; and not dropped at its own score.
        scan.Score(Hash("r44"), 1000f);
        var b = scan.Score(Hash("r43"), a.Score - 5f);
        Assert.True(b.Passed);
        Assert.Equal(a.Points, b.Points);
        Assert.Equal(a.Route, b.Route);
    }

    [Fact]
    public void A_hopeless_bar_ends_after_the_terrain()
    {
        var r = new RouteScan(2).Score(Hash("r43"), 101f);
        Assert.False(r.Passed);
        Assert.Equal(0, r.Phase);
    }
}

public class RoutePlacementTests
{
    /// <summary>The bosses a route visits stand where the game's full placement (every type, all biomes) puts them.</summary>
    [Fact]
    public void Route_visits_real_altars()
    {
        int seed = StableHash.GetStableHashCode("r43");
        var r = new RouteScan(2).Score(seed, -1f);
        var (rules, alts, _) = LocationRule.LoadEmbedded();
        var wg = new WorldGenerator(seed, 2);
        var placed = new LocationPlacer(wg, BiomeData.Build(WorldGrid.Generate(wg, 0, WorldGrid.Size), seed, alts), rules).RunToEnd();
        string[] route = { "GDKing", "Bonemass", "Dragonqueen", "GoblinKing", "Mistlands_DvergrBossEntrance1", "FaderLocation" };
        string[] sites = { "Eikthyrnir", "Vendor_BlackForest", "BogWitch_Camp", "DN_Bossroom" };
        Check(route, r.Route);
        Check(sites, r.Sites);

        void Check(string[] prefabs, float[] at)
        {
            for (int i = 0; i < prefabs.Length; i++)
                if (!float.IsNaN(at[2 * i]))
                    Assert.True(placed.Any(p => p.Rule.Prefab == prefabs[i] && MathF.Abs(p.X - at[2 * i]) < 0.01f && MathF.Abs(p.Z - at[2 * i + 1]) < 0.01f),
                        $"no {prefabs[i]} at {at[2 * i]}, {at[2 * i + 1]}");
        }
    }
}

public class RouteAtlasTests
{
    [Fact]
    public void Scan_finds_just_the_seeds_on_marked_spots()
    {
        var spots = RouteAtlas.Best(RouteAtlas.Load(), 0.01);
        Assert.InRange(spots.Count(s => s), 300, 1000);
        const long start = 36L * 36 * 7 - 5, count = 100_003;
        var hits = new List<CenterScan.Hit>();
        Assert.Equal(start + count, RouteAtlas.Scan("fun", start, count, spots, int.MaxValue, hits));
        var want = new List<(long, int)>();
        for (long n = start; n < start + count; n++)
        {
            var name = new char[7];
            long r = n;
            for (int i = 6; i >= 0; i--) { name[i] = CenterScan.Alphabet[(int)(r % 36)]; r /= 36; }
            int hash = StableHash.GetStableHashCode("fun" + new string(name));
            var (x, z, _) = CenterScan.Offsets(hash);
            int sx = (int)(x + 10000) / RouteScan.AtlasStep, sz = (int)(z + 10000) / RouteScan.AtlasStep;
            if (spots[sz * RouteScan.AtlasSide + sx]) want.Add((n, hash));
        }
        Assert.NotEmpty(want);
        Assert.Equal(want, hits.Select(h => ((long)h.N, h.Hash)));
    }
}
