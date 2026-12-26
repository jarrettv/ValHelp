using Vh.World;

namespace Vh.Rendering;

/// <summary>A small picture of part of a world, straight from the generator: the seed
/// finder's reference map and its side-by-side world centers. Not the web map's style;
/// biome colors with hill shading, and water by depth.</summary>
public static class CenterImage
{
    const float WaterLevel = 30f;

    /// <summary>RGBA, <paramref name="size"/> pixels square, north at the top, covering
    /// <paramref name="halfWidth"/> m either side of (<paramref name="cx"/>, <paramref name="cz"/>).
    /// Transparent beyond the world's edge.</summary>
    public static byte[] Render(WorldGenerator wg, float cx, float cz, float halfWidth, int size)
    {
        var px = new byte[size * size * 4];
        float step = 2 * halfWidth / size;
        var north = new float[size];   // the row above, for shading
        for (int i = 0; i < size; i++)
        {
            float z = cz + halfWidth - (i + 0.5f) * step;
            float west = 0f;
            for (int j = 0; j < size; j++)
            {
                float x = cx - halfWidth + (j + 0.5f) * step;
                int k = (i * size + j) * 4;
                if (x * x + z * z > 10500f * 10500f) { west = north[j] = 0f; continue; }
                var b = wg.GetBiome(x, z);
                float h = wg.GetBiomeHeight(b, x, z, out _, out _, out _, out _);
                float r, g, bl;
                if (h < WaterLevel)
                {
                    float d = Math.Min(1f, (WaterLevel - h) / 40f);
                    (r, g, bl) = (74 - 44 * d, 120 - 58 * d, 150 - 48 * d);
                }
                else
                {
                    (r, g, bl) = Color(b);
                    // Lit from the north-west; slopes are per metre, so the look doesn't change with zoom.
                    float slope = i > 0 && j > 0 ? ((h - north[j]) + (h - west)) / step : 0f;
                    float light = Math.Clamp(1f + slope * 0.6f, 0.65f, 1.3f);
                    r *= light; g *= light; bl *= light;
                }
                north[j] = west = h;
                px[k] = (byte)Math.Min(255f, r);
                px[k + 1] = (byte)Math.Min(255f, g);
                px[k + 2] = (byte)Math.Min(255f, bl);
                px[k + 3] = 255;
            }
        }
        return px;
    }

    static (float, float, float) Color(Biome b) => b switch
    {
        Biome.Meadows => (146, 167, 92),
        Biome.BlackForest => (76, 94, 52),
        Biome.Swamp => (133, 94, 72),
        Biome.Mountain => (222, 226, 232),
        Biome.Plains => (222, 178, 96),
        Biome.Mistlands => (84, 74, 98),
        Biome.AshLands => (134, 48, 40),
        Biome.DeepNorth => (196, 214, 234),
        _ => (170, 160, 130),
    };
}
