namespace Vh.World.Locations;

/// <summary>
/// Where on the master map (<see cref="CenterScan"/>) worlds have the best terrain for a
/// boss route: <see cref="RouteScan.AtlasScore"/> of every spot, and a scan for the seeds
/// centered on the best ones. Hashing names is so cheap (over 100 million a second) that
/// a search need never look at a seed on poor terrain.
/// </summary>
public static class RouteAtlas
{
    /// <summary>The smoothed scores, shipped as a byte per spot (score * 4), row-major [z * AtlasSide + x].
    /// Rebuild after changing the score or a map-changing patch: <c>dotnet run --project seedgen -c Release -- route-atlas seedgen/Vh.WorldGen/Data/route-atlas.bin</c>.</summary>
    public static float[] Load()
    {
        using var stream = typeof(RouteAtlas).Assembly.GetManifestResourceStream("route-atlas.bin")!;
        var bytes = new byte[RouteScan.AtlasSide * RouteScan.AtlasSide];
        stream.ReadExactly(bytes);
        var scores = new float[bytes.Length];
        for (int i = 0; i < scores.Length; i++) scores[i] = bytes[i] / 4f;
        return scores;
    }

    public static byte[] Pack(float[] scores)
    {
        var smooth = Smooth(scores);
        var bytes = new byte[scores.Length];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)Math.Clamp(MathF.Round(smooth[i] * 4f), 0f, 255f);
        return bytes;
    }

    /// <summary>Marks the best spots by score, row-major [z * AtlasSide + x]: about <paramref name="share"/> of them.</summary>
    public static bool[] Best(float[] scores, double share)
    {
        var sorted = (float[])scores.Clone();
        Array.Sort(sorted);
        float cut = sorted[Math.Clamp((int)(sorted.Length * (1 - share)), 0, sorted.Length - 1)];
        var best = new bool[scores.Length];
        for (int i = 0; i < best.Length; i++) best[i] = scores[i] >= cut;
        return best;
    }

    /// <summary>Average each spot with its neighbours: a rolled score is noisy, and terrain 100 m away is much the same.</summary>
    public static float[] Smooth(float[] scores)
    {
        const int side = RouteScan.AtlasSide;
        var smooth = new float[scores.Length];
        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                float sum = 0f, weight = 0f;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (x + dx < 0 || z + dz < 0 || x + dx >= side || z + dz >= side) continue;
                        float w = dx == 0 && dz == 0 ? 2f : 1f;
                        sum += w * scores[(z + dz) * side + x + dx];
                        weight += w;
                    }
                smooth[z * side + x] = sum / weight;
            }
        return smooth;
    }

    /// <summary>
    /// Go through a prefix's seeds from number <paramref name="start"/> (numbered as
    /// <see cref="CenterScan.Scan"/>) for those centered on a marked spot, until
    /// <paramref name="most"/> are found or <paramref name="count"/> looked at.
    /// Returns the number to go on from.
    /// </summary>
    public static long Scan(string prefix, long start, long count, bool[] spots, int most, List<CenterScan.Hit> hits)
    {
        int digits = CenterScan.SeedLength - prefix.Length;
        long space = 1;
        for (int i = 0; i < digits; i++) space *= 36;
        long end = Math.Min(space, start + count);
        var name = new char[CenterScan.SeedLength];
        prefix.CopyTo(0, name, 0, prefix.Length);
        for (long row = start / 36; row * 36 < end; row++)
        {
            if (hits.Count >= most) return row * 36;
            long r = row;
            for (int i = CenterScan.SeedLength - 2; i >= prefix.Length; i--) { name[i] = CenterScan.Alphabet[(int)(r % 36)]; r /= 36; }
            // The name's hash and its first two draws, as CenterScan.Scan has them.
            uint a = 5381, b = 5381;
            for (int i = 0; i < CenterScan.SeedLength; i += 2) a = (a * 33) ^ name[i];
            for (int i = 1; i < CenterScan.SeedLength - 1; i += 2) b = (b * 33) ^ name[i];
            b *= 33;
            for (int k = 0; k < 36; k++)
            {
                uint seed = a + (b ^ CenterScan.Alphabet[k]) * 1566083941u;
                uint s1 = seed * 0x6C078965u + 1u, s2 = s1 * 0x6C078965u + 1u, s3 = s2 * 0x6C078965u + 1u;
                uint t = seed ^ (seed << 11);
                uint w = s3 ^ (s3 >> 19) ^ t ^ (t >> 8);
                uint x = w % CenterScan.OffsetSpan / RouteScan.AtlasStep;
                t = s1 ^ (s1 << 11);
                w = w ^ (w >> 19) ^ t ^ (t >> 8);
                uint z = w % CenterScan.OffsetSpan / RouteScan.AtlasStep;
                long n = row * 36 + k;
                if (spots[z * RouteScan.AtlasSide + x] && n >= start && n < end) hits.Add(new CenterScan.Hit(n, (int)seed, 0f));
            }
        }
        return end;
    }
}
