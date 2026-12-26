namespace Vh.World.Locations;

/// <summary>
/// The seed finder's "similar world center" search: seeds whose terrain around
/// spawn looks like a reference seed's around a pinned position.
///
/// All seeds share one <b>master map</b>. <c>GetBaseHeight</c> reads fixed noise
/// at (x + offset0, z + offset1), so a seed only chooses where on that noise its
/// world center sits: a whole metre in -10000..9999 on each axis
/// (<see cref="Offsets"/>). Two seeds with centers a few metres apart there have
/// the same coasts, mountains and lakes, moved by those metres. That leaves
/// offset2 (where Black Forest replaces Meadows), offset3 (small relief) and the
/// river seeds to differ.
///
/// So no terrain is needed to find them. In three stages:
/// <list type="bullet">
/// <item><see cref="Scan"/> hashes names in bulk and draws the first two offsets
/// (a few ns a seed), keeping seeds centered within a distance of the pin;</item>
/// <item>those get <see cref="QuickScore"/>: biome and base height on a grid (tens of µs);</item>
/// <item>the best get <see cref="FineScore"/>: a finer grid of real heights,
/// with the seed's rivers and streams (about a second, for the river network).</item>
/// </list>
/// Both scores are 1 for the reference against itself. One instance per thread.
/// </summary>
public sealed class CenterScan
{
    /// <summary>Characters after the prefix, as the page counts seeds (seedFinder.ts's SEED_ALPHABET).</summary>
    public const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    public const int SeedLength = 10;

    /// <summary>The offsets a seed draws, <c>Range(-10000, 10000)</c>.</summary>
    public const int OffsetMin = -10000, OffsetSpan = 20000;

    const float WaterLevel = 30f, HeightScale = 200f;
    /// <summary>A height difference (m) that scores nothing.</summary>
    const float HeightTolerance = 25f;
    const float BiomeShare = 0.6f;

    readonly int _version;
    readonly int _targetX, _targetZ;
    readonly Samples _quick, _fine;

    /// <summary>Compare with the terrain within <paramref name="radius"/> of (<paramref name="pinX"/>,
    /// <paramref name="pinZ"/>) in <paramref name="seed"/>'s world; (0, 0) is its own center.</summary>
    public CenterScan(int seed, int worldGenVersion, float pinX, float pinZ, float radius)
    {
        _version = worldGenVersion;
        var (x, z, _) = Offsets(seed);
        _targetX = x + (int)MathF.Round(pinX);
        _targetZ = z + (int)MathF.Round(pinZ);
        _quick = new Samples(radius, 10);
        _fine = new Samples(radius, 20);
        var wg = new WorldGenerator(seed, worldGenVersion);
        for (int i = 0; i < _quick.Count; i++)
            _quick.Kind[i] = QuickSample(wg, _quick.X[i] + pinX, _quick.Z[i] + pinZ, out _quick.Height[i]);
        for (int i = 0; i < _fine.Count; i++)
            _fine.Kind[i] = FineSample(wg, _fine.X[i] + pinX, _fine.Z[i] + pinZ, out _fine.Height[i]);
    }

    /// <summary>Where a seed's world center sits on the master map (its offset0 and offset1),
    /// and its Black Forest offset, as WorldGenerator draws them.</summary>
    public static (int X, int Z, int Forest) Offsets(int seed)
    {
        UnityRandom.InitState(seed);
        int x = UnityRandom.Range(-10000, 10000), z = UnityRandom.Range(-10000, 10000);
        return (x, z, UnityRandom.Range(-10000, 10000));
    }

    /// <summary>How far (m) a seed's center is from the pin on the master map.</summary>
    public double Distance(int seed)
    {
        var (x, z, _) = Offsets(seed);
        return Math.Sqrt(Sq(x - _targetX) + Sq(z - _targetZ));
    }
    static double Sq(double v) => v * v;

    /// <summary>Similarity 0-1 from biomes and base heights, without rivers;
    /// gives up (returning 0) once <paramref name="atLeast"/> is out of reach.</summary>
    public float QuickScore(int seed, float atLeast = 0f)
    {
        var wg = WorldGenerator.BiomesOnly(seed, _version);
        var s = _quick;
        // What the score can still lose before it can't reach atLeast.
        float spare = (1f - atLeast) * s.TotalWeight + 1e-3f, lost = 0f;
        for (int i = 0; i < s.Count; i++)
        {
            byte kind = QuickSample(wg, s.X[i], s.Z[i], out float h);
            lost += s.Loss(i, kind, h);
            if (lost > spare) return 0f;
        }
        return 1f - lost / s.TotalWeight;
    }

    /// <summary>Similarity 0-1 from the heights the game makes, rivers and streams included.</summary>
    public float FineScore(int seed)
    {
        var wg = new WorldGenerator(seed, _version);
        var s = _fine;
        float lost = 0f;
        for (int i = 0; i < s.Count; i++)
        {
            byte kind = FineSample(wg, s.X[i], s.Z[i], out float h);
            lost += s.Loss(i, kind, h);
        }
        return 1f - lost / s.TotalWeight;
    }

    static byte QuickSample(WorldGenerator wg, float x, float z, out float height)
    {
        var b = wg.GetBiome(x, z, out float baseHeight);
        height = baseHeight * HeightScale;
        return Kind(b, height);
    }

    static byte FineSample(WorldGenerator wg, float x, float z, out float height)
    {
        var b = wg.GetBiome(x, z);
        height = wg.GetBiomeHeight(b, x, z, out _, out _, out _, out _);
        return Kind(b, height);
    }

    /// <summary>What a spot is to the comparison: its biome, or water (0) whatever the biome.</summary>
    static byte Kind(Biome b, float height) => height < WaterLevel ? (byte)0 : WorldGrid.BiomeIndex(b);

    /// <summary>A match <see cref="Scan"/> found: the seed's number within the prefix, its hash and quick score.
    /// (A class, not a struct: lists of value types are slow in the WebAssembly build.)</summary>
    public sealed record Hit(double N, int Hash, float Score);

    /// <summary>
    /// Look through <paramref name="count"/> seeds of a prefix (the prefix, then n in
    /// base 36, zero-padded to 10 characters) from number <paramref name="start"/>, for
    /// centers within <paramref name="maxDistance"/> m of the pin that score at least
    /// <paramref name="minScore"/>. Returns how many were within the distance.
    /// </summary>
    public int Scan(string prefix, long start, long count, int maxDistance, float minScore, List<Hit> hits)
    {
        int digits = SeedLength - prefix.Length;
        long space = 1;
        for (int i = 0; i < digits; i++) space *= 36;
        long end = Math.Min(space, start + count);
        // Seeds are taken 36 at a time: names that differ in the last character only,
        // so all but the last step of the hash is shared.
        var name = new char[SeedLength];
        prefix.CopyTo(0, name, 0, prefix.Length);
        var last = new uint[36];
        uint nearX = (uint)(_targetX - maxDistance - OffsetMin), nearZ = (uint)(_targetZ - maxDistance - OffsetMin);
        uint span = (uint)(2 * maxDistance);
        long maxSq = (long)maxDistance * maxDistance;
        int near = 0;
        for (long row = start / 36; row * 36 < end; row++)
        {
            long r = row;
            for (int i = SeedLength - 2; i >= prefix.Length; i--) { name[i] = Alphabet[(int)(r % 36)]; r /= 36; }
            // StableHash: even characters go into one half, odd ones (the last too) into the other.
            uint a = 5381, b = 5381;
            for (int i = 0; i < SeedLength; i += 2) a = (a * 33) ^ name[i];
            for (int i = 1; i < SeedLength - 1; i += 2) b = (b * 33) ^ name[i];
            b *= 33;
            for (int k = 0; k < 36; k++)
            {
                uint seed = a + (b ^ Alphabet[k]) * 1566083941u;
                // UnityRandom.InitState and its first draws, unrolled.
                uint s1 = seed * 0x6C078965u + 1u, s2 = s1 * 0x6C078965u + 1u, s3 = s2 * 0x6C078965u + 1u;
                uint t = seed ^ (seed << 11);
                uint w = s3 ^ (s3 >> 19) ^ t ^ (t >> 8);
                uint dx = w % OffsetSpan - nearX;
                if (dx > span) continue;
                t = s1 ^ (s1 << 11);
                w = w ^ (w >> 19) ^ t ^ (t >> 8);
                uint dz = w % OffsetSpan - nearZ;
                if (dz > span) continue;
                long ox = (long)dx - maxDistance, oz = (long)dz - maxDistance;
                long n = row * 36 + k;
                if (ox * ox + oz * oz > maxSq || n < start || n >= end) continue;
                near++;
                float score = QuickScore((int)seed, minScore);
                if (score >= minScore && score > 0f) hits.Add(new Hit(n, (int)seed, score));
            }
        }
        return near;
    }

    /// <summary>The comparison's sample points, a square grid within the radius, with what the
    /// reference has there. They're in a scattered order, so a poor match shows early.</summary>
    sealed class Samples
    {
        public readonly int Count;
        public readonly float[] X, Z, Weight, Height;
        public readonly byte[] Kind;
        public readonly float TotalWeight;

        public Samples(float radius, int perRadius)
        {
            int side = 2 * perRadius, n = 0;
            float step = radius / perRadius;
            X = new float[side * side];
            Z = new float[side * side];
            Weight = new float[side * side];
            // A stride coprime with the cell count visits every cell once, spread out.
            int cells = side * side, stride = (int)(cells * 0.618) | 1;
            while (Gcd(stride, cells) != 1) stride += 2;
            for (int c = 0, i = 0; c < cells; c++, i = (i + stride) % cells)
            {
                float x = (i % side - perRadius + 0.5f) * step, z = (i / side - perRadius + 0.5f) * step;
                float d = MathF.Sqrt(x * x + z * z) / radius;
                if (d > 1f) continue;
                X[n] = x;
                Z[n] = z;
                // Spawn counts double the rim.
                Weight[n] = 1f - 0.5f * d * d;
                TotalWeight += Weight[n++];
            }
            Count = n;
            Height = new float[n];
            Kind = new byte[n];
        }

        /// <summary>What sample <paramref name="i"/> costs the score: most of its weight for a
        /// different biome (or water for land), the rest by height difference.</summary>
        public float Loss(int i, byte kind, float height) => Weight[i] *
            ((kind == Kind[i] ? 0f : BiomeShare) + (1f - BiomeShare) * Math.Min(1f, Math.Abs(height - Height[i]) / HeightTolerance));

        static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
    }
}
