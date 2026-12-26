namespace Vh.World.Locations;

/// <summary>
/// One biome's placement points (<see cref="BiomeData"/>'s AllPoints and
/// AllPointsAboveSeaLevel, in the same order), from a <see cref="BiomeGrid"/>, so a
/// location type can be placed without the rest of the world. Heights are only
/// worked out where bounds don't tell "above sea level".
/// No sectors: alt biomes' rules aren't applied.
/// </summary>
public sealed class BiomePoints : IPlacementPoints
{
    const int Size = BiomeData.Size;

    // Seed-independent: where the Ash Lands and Deep North edges flatten the land.
    readonly byte[] _gap = new byte[Size * Size];
    readonly int[] _zone = new int[Size];
    readonly bool[] _visited = new bool[Size * Size];
    readonly bool[] _river = new bool[RiverSide * RiverSide];
    const int RiverSide = 400, RiverHalf = RiverSide / 2;
    int[] _all = new int[1 << 16], _above = new int[1 << 16], _stack = new int[1 << 12];
    int _allCount, _aboveCount;
    BiomeGrid _grid = null!;
    WorldGenerator _wg = null!;
    byte _biome;

    public BiomePoints()
    {
        for (int i = 0; i < Size; i++)
        {
            float z = BiomeData.MapToWorld(i);
            _zone[i] = (int)Math.Floor((z + 32.0) / 64.0) + RiverHalf;
            for (int j = 0; j < Size; j++)
            {
                float x = BiomeData.MapToWorld(j);
                double wobble = WorldGenerator.WorldAngle(x, z) * 100.0;
                if (Math.Abs(DUtils.Length(x, z - 4000f) - (12000.0 + wobble)) < 401.0 ||
                    Math.Abs(DUtils.Length(x, z + 4000f) - (12000.0 + wobble)) < 401.0) _gap[i * Size + j] = 1;
            }
        }
    }

    public int Count => _allCount;
    public int CountAbove => _aboveCount;
    public (short X, short Y) Point(int i) => ((short)(_all[i] % Size), (short)(_all[i] / Size));
    public (short X, short Y) PointAbove(int i) => ((short)(_above[i] % Size), (short)(_above[i] / Size));

    /// <summary>Another world: its generator and its filled 2048 x 12 m grid.</summary>
    public void Start(WorldGenerator wg, BiomeGrid grid)
    {
        _wg = wg;
        _grid = grid;
        MarkRivers();
    }

    /// <summary>Note where there are rivers (again, if the generator got more).</summary>
    public void MarkRivers()
    {
        Array.Clear(_river);
        foreach (var g in _wg.GetRiverPoints().Keys)
            if (Math.Abs(g.x) < RiverHalf && Math.Abs(g.y) < RiverHalf) _river[(g.y + RiverHalf) * RiverSide + g.x + RiverHalf] = true;
    }

    /// <summary>List a biome's points.</summary>
    public void Collect(Biome biome)
    {
        _biome = WorldGrid.BiomeIndex(biome);
        _allCount = _aboveCount = 0;
        var cells = _grid.Biome;
        if (_biome != 6) BoundHeights();
        if (_biome is 6 or 7 or 8)
        {
            // One sector for the whole biome: plain grid order.
            for (int k = 0; k < cells.Length; k++) if (cells[k] == _biome) Add(k);
            return;
        }
        // BiomeData's flood fill, quirk included: the cell a sector starts from isn't listed.
        Array.Clear(_visited);
        for (int k = 0; k < cells.Length; k++)
        {
            if (cells[k] != _biome || _visited[k]) continue;
            _visited[k] = true;
            int top = 0;
            _stack[top++] = k;
            while (top > 0)
            {
                int c = _stack[--top];
                // The world's edge is Ocean, so a land cell always has all four neighbours.
                if (top + 4 > _stack.Length) Array.Resize(ref _stack, _stack.Length * 2);
                if (cells[c + 1] == _biome && !_visited[c + 1]) { _visited[c + 1] = true; Add(c + 1); _stack[top++] = c + 1; }
                if (cells[c - 1] == _biome && !_visited[c - 1]) { _visited[c - 1] = true; Add(c - 1); _stack[top++] = c - 1; }
                if (cells[c + Size] == _biome && !_visited[c + Size]) { _visited[c + Size] = true; Add(c + Size); _stack[top++] = c + Size; }
                if (cells[c - Size] == _biome && !_visited[c - Size]) { _visited[c - Size] = true; Add(c - Size); _stack[top++] = c - Size; }
            }
        }
    }

    void Add(int k)
    {
        if (_allCount == _all.Length) { Array.Resize(ref _all, _all.Length * 2); Array.Resize(ref _above, _all.Length); }
        _all[_allCount++] = k;
        if (AboveSeaLevel(k)) _above[_aboveCount++] = k;
    }

    /// <summary>
    /// Whether a cell is 30 m or higher. The exact height is slow, so it's only worked out
    /// where bounds don't settle it: base height plus relief, whose two broad noises come
    /// from a row at a time (<see cref="BoundHeights"/>) and whose finer ones are bounded.
    /// Rivers and the polar gaps only lower the land: near them only "too low" is certain.
    /// </summary>
    bool AboveSeaLevel(int k)
    {
        int i = k / Size, j = k % Size;
        if (_biome != 6)
        {
            float low = _low[k], high = _high[k];
            if (high < 0.15f) return false;
            if (low >= 0.15f && _gap[k] == 0 && !_river[_zone[i] * RiverSide + _zone[j]]) return true;
        }
        return _wg.GetBiomeHeight(ToBiome(_biome), _grid.At[j], _grid.At[i], out _, out _, out _, out _) >= 30f;
    }

    // Bounds on height (in 200 m units) of the collected biome's cells, before rivers and gaps.
    readonly float[] _low = new float[Size * Size], _high = new float[Size * Size];
    readonly BiomeGrid.NoiseRow _broad = new(Size), _broad2 = new(Size);

    /// <summary>Bound the heights of the biome's cells, a row at a time.</summary>
    void BoundHeights()
    {
        // The two broadest relief noises' scales, per biome group (WorldGenerator's height functions).
        var (scale, scale2) = _biome switch
        {
            2 => (0.03999999910593033, 0.07999999821186066),
            9 => (0.019999999552965164 * 0.699999988079071, 0.03999999910593033 * 0.699999988079071),
            _ => (0.009999999776482582, 0.019999999552965164),
        };
        double offset = 100000.0 + (_biome == 2 ? 0.0 : (double)_wg.ReliefOffset);
        for (int j = 0; j < Size; j++)
        {
            double at = (float)((double)_grid.At[j] + offset);
            _broad.ArgX[j] = _broad.ArgZ[j] = (float)(at * scale);
            _broad2.ArgX[j] = _broad2.ArgZ[j] = (float)(at * scale2);
        }
        _broad.Start();
        _broad2.Start();
        var cells = _grid.Biome;
        for (int i = 0; i < Size; i++)
        {
            int row = i * Size, from = Size, to = 0;
            for (int j = 0; j < Size; j++)
            {
                if (cells[row + j] != _biome) continue;
                if (from == Size) from = j;
                to = j + 1;
            }
            if (from >= to) continue;
            _broad.Fill(i, from, to);
            _broad2.Fill(i, from, to);
            for (int j = from; j < to; j++)
            {
                if (cells[row + j] != _biome) continue;
                float p = _broad.Value[j] * _broad2.Value[j], h = _grid.Base[row + j];
                // Then "+ q * p * 0.5", q a product of two finer noises, -0.18 to 1.2.
                float less = p > 0f ? 0.9f * p : 1.6f * p, more = p > 0f ? 1.6f * p : 0.9f * p;
                float low, high;
                switch (_biome)
                {
                    case 2:   // (no finer pair)
                        low = 0.137f + 0.03f * p - 0.003f;
                        high = 0.137f + 0.03f * p + 0.016f;
                        break;
                    case 9:
                        low = h + 0.4f * (less > 0f ? less * MathF.Sqrt(less) : less) - 0.008f;
                        high = h + 0.4f * (more > 0f ? more * MathF.Sqrt(more) : 0f) + 0.055f;
                        break;
                    case 3:
                        low = 2f * h - 0.4f + 0.2f * less - 0.02f;
                        high = 1f;
                        break;
                    default:
                        if (_biome == 7) h += 0.1f;
                        // Meadows, Plains and the Deep North flatten what's above 0.15, to a quarter at most.
                        low = h + 0.1f * less;
                        if (low > 0.15f && _biome != 4) low = 0.15f + 0.25f * (low - 0.15f);
                        low -= 0.003f;
                        high = h + 0.1f * more + 0.016f;
                        break;
                }
                _low[row + j] = low;
                _high[row + j] = high;
            }
        }
    }

    static Biome ToBiome(byte index) => index switch
    {
        1 => Biome.Meadows, 2 => Biome.Swamp, 3 => Biome.Mountain, 4 => Biome.BlackForest, 5 => Biome.Plains,
        6 => Biome.AshLands, 7 => Biome.DeepNorth, 8 => Biome.Ocean, _ => Biome.Mistlands,
    };

    // Both for types of the collected biome only.
    public (short X, short Y) RandomPointByBiomes(Biome biome) => Point(UnityRandom.Range(0, _allCount));
    public (short X, short Y) RandomPointByBiomesAboveSeaLevel(Biome biome) =>
        _aboveCount == 0 ? RandomPointByBiomes(biome) : PointAbove(UnityRandom.Range(0, _aboveCount));
    public BiomeData.Sector? SectorAt(float wx, float wz) => null;
}
