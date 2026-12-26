using Vh.Numerics;
using Vh.World;
using Vh.World.Locations;
using Xunit;

namespace Vh.WorldGen.Tests;

/// <summary>The seed finder's similar-center search (<see cref="CenterScan"/>). Needs no fixtures.</summary>
public class CenterScanTests
{
    const string Reference = "JVModsFun";
    static int Hash(string s) => StableHash.GetStableHashCode(s);

    [Theory]
    [InlineData("JVModsFun", 1000)]
    [InlineData("fun0000000", 1500)]
    [InlineData("HHcLC5acQt", 3000)]
    public void Reference_matches_itself_perfectly(string name, float radius)
    {
        var scan = new CenterScan(Hash(name), 2, 0, 0, radius);
        Assert.Equal(0, scan.Distance(Hash(name)));
        Assert.Equal(1f, scan.QuickScore(Hash(name), 1f));
        Assert.Equal(1f, scan.FineScore(Hash(name)));
    }

    [Fact]
    public void Unrelated_seeds_score_low()
    {
        var scan = new CenterScan(Hash(Reference), 2, 0, 0, 1500);
        var scores = Enumerable.Range(0, 200).Select(i => scan.QuickScore(Hash($"other{i}"))).ToList();
        Assert.InRange(scores.Average(), 0.1, 0.65);
        Assert.True(scores.Max() < 0.9, $"best unrelated {scores.Max()}");
    }

    /// <summary>The unrolled hash and draws in Scan agree with StableHash and WorldGenerator's
    /// own order of draws: it finds just the seeds a plain loop over the names does.</summary>
    [Theory]
    [InlineData("fun", 36L * 36 * 36 * 5 - 17, 0, 0)]
    [InlineData("ab12", 1234567L, 400, -250)]
    [InlineData("Z", 987654321012L, 0, 0)]
    public void Scan_finds_what_a_plain_search_does(string prefix, long start, float pinX, float pinZ)
    {
        const int count = 200_003, distance = 700;
        var scan = new CenterScan(Hash(Reference), 2, pinX, pinZ, 800);
        var hits = new List<CenterScan.Hit>();
        int near = scan.Scan(prefix, start, count, distance, 0.3f, hits);

        var want = new List<(double, int, float)>();
        int wantNear = 0;
        for (long n = start; n < start + count; n++)
        {
            int hash = Hash(SeedName(prefix, n));
            if (scan.Distance(hash) > distance) continue;
            wantNear++;
            float score = scan.QuickScore(hash);
            if (score >= 0.3f) want.Add((n, hash, score));
        }
        Assert.True(wantNear > 100, $"only {wantNear} near");
        Assert.Equal(wantNear, near);
        Assert.Equal(want, hits.Select(h => (h.N, h.Hash, h.Score)));
    }

    /// <summary>The premise of the search: seeds centered close together on the master map have
    /// close to the same terrain, and the score says so.</summary>
    [Fact]
    public void Close_centers_score_high()
    {
        var scan = new CenterScan(Hash(Reference), 2, 0, 0, 1500);
        var hits = new List<CenterScan.Hit>();
        scan.Scan("fun", 0, 300_000_000, 40, 0.5f, hits);
        Assert.NotEmpty(hits);
        Assert.True(hits.Max(h => h.Score) > 0.85f, $"best {hits.Max(h => h.Score)} of {hits.Count}");
    }

    static string SeedName(string prefix, long n)
    {
        var digits = new char[CenterScan.SeedLength - prefix.Length];
        for (int i = digits.Length - 1; i >= 0; i--) { digits[i] = CenterScan.Alphabet[(int)(n % 36)]; n /= 36; }
        return prefix + new string(digits);
    }
}
