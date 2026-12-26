using System.Numerics;

namespace Vh.World;

/// <summary>
/// Base heights and biomes of a whole world on a regular grid, the same values as
/// <see cref="WorldGenerator.GetBiome(float, float, out float)"/> cell by cell but
/// several times faster: the noise is worked out a row at a time (its lattice only
/// changes every few cells), and what doesn't depend on the seed is kept between
/// worlds. Without rivers, which biomes don't use. For scanning many seeds.
///
/// Row-major like <see cref="WorldGrid"/>: x east by column, z north by row. Cells
/// beyond the world's edge (10500 m) are Ocean, as BiomeData has them.
/// </summary>
public sealed class BiomeGrid
{
    const float Edge = 10500f;

    public readonly int Size;
    public readonly float Step;
    /// <summary>World coordinate of each column (and row) centre.</summary>
    public readonly float[] At;
    /// <summary>GetBaseHeight, in 200 m units; -2 beyond the edge.</summary>
    public readonly float[] Base;
    /// <summary>WorldGrid.BiomeIndex.</summary>
    public readonly byte[] Biome;

    // Seed-independent: distance from the center, 100 * WorldAngle, the rift ramp, 1 = Ash Lands, 2 = Deep North, 3 = beyond the edge.
    readonly float[] _length, _wobble, _ramp;
    readonly byte[] _region;
    readonly int[] _from, _to;   // columns inside the edge, per row

    readonly NoiseRow[] _height = new NoiseRow[8];
    readonly NoiseRow _swamp, _mist, _plains, _forest;

    /// <summary><paramref name="size"/> cells a side, <paramref name="step"/> m apart, centred on the world's center.
    /// (2048, 12) is the game's minimap grid.</summary>
    public BiomeGrid(int size, float step)
    {
        Size = size;
        Step = step;
        At = new float[size];
        for (int i = 0; i < size; i++) At[i] = (i - size / 2) * step + step / 2f;
        Base = new float[size * size];
        Biome = new byte[size * size];
        _length = new float[size * size];
        _wobble = new float[size * size];
        _ramp = new float[size * size];
        _region = new byte[size * size];
        _from = new int[size];
        _to = new int[size];
        for (int i = 0; i < size; i++)
        {
            _from[i] = size;
            for (int j = 0; j < size; j++)
            {
                int k = i * size + j;
                float x = At[j], z = At[i];
                if ((float)((double)x * x + (double)z * z) > Edge * Edge)
                {
                    _region[k] = 3;
                    Base[k] = -2f;
                    Biome[k] = 8;
                    continue;
                }
                if (j < _from[i]) _from[i] = j;
                _to[i] = j + 1;
                _length[k] = DUtils.Length(x, z);
                _wobble[k] = (float)((double)WorldGenerator.WorldAngle(x, z) * 100.0);
                _ramp[k] = DUtils.SmoothStep(744f, 1000f, _length[k]);
                _region[k] = WorldGenerator.IsAshlands(x, z) ? (byte)1 : WorldGenerator.IsDeepnorth(x, z) ? (byte)2 : (byte)0;
            }
        }
        for (int i = 0; i < 8; i++) _height[i] = new NoiseRow(size);
        _swamp = new NoiseRow(size);
        _mist = new NoiseRow(size);
        _plains = new NoiseRow(size);
        _forest = new NoiseRow(size);
    }

    /// <summary>Fill the grid for a seed (world generation version 2, the only one since 2021).</summary>
    public void Fill(int seed)
    {
        UnityRandom.InitState(seed);
        float o0 = UnityRandom.Range(-10000, 10000), o1 = UnityRandom.Range(-10000, 10000), o2 = UnityRandom.Range(-10000, 10000);
        UnityRandom.Skip(3);   // offset3 and the river seeds
        float o4 = UnityRandom.Range(-10000, 10000);
        Fill(o0, o1, o2, o4);
    }

    /// <summary>Fill the grid for a world by its offsets: 0 and 1 are where its center is on the
    /// master map (<see cref="Locations.CenterScan"/>), 2 the Black Forest's and 4 the Mistlands'.</summary>
    public void Fill(float o0, float o1, float o2, float o4)
    {
        // GetBaseHeight's scales, multiplied out in its order.
        const double a = 0.0020000000949949026, b = 0.003000000026077032, c = 0.004999999888241291, d = 0.009999999776482582;
        SetHeight(0, a, 0.5, 0, 0); SetHeight(1, b, 0.5, 0, 0);
        SetHeight(2, a, 1.0, 0, 0); SetHeight(3, b, 1.0, 0, 0);
        SetHeight(4, c, 1.0, 0, 0); SetHeight(5, d, 1.0, 0, 0);
        SetHeight(6, a, 0.25, 0.12300000339746475, 0.15123000741004944);
        SetHeight(7, a, 0.25, 0.32100000977516174, 0.23100000619888306);
        void SetHeight(int i, double scale, double scale2, double addX, double addZ)
        {
            var n = _height[i];
            for (int j = 0; j < Size; j++)
            {
                n.ArgX[j] = (float)((At[j] + (100000.0 + (double)o0)) * scale * scale2 + addX);
                n.ArgZ[j] = (float)((At[j] + (100000.0 + (double)o1)) * scale * scale2 + addZ);
            }
            n.Start();
        }
        SetBiome(_swamp, o0); SetBiome(_mist, o4); SetBiome(_plains, o1); SetBiome(_forest, o2);
        void SetBiome(NoiseRow n, float offset)
        {
            for (int j = 0; j < Size; j++)
                n.ArgX[j] = n.ArgZ[j] = (float)((double)(float)((double)offset + (double)At[j]) * 0.0010000000474974513);
            n.Start();
        }

        for (int i = 0; i < Size; i++) FillRow(i);
    }

    void FillRow(int i)
    {
        int from = _from[i], to = _to[i];
        if (from >= to) return;
        foreach (var n in _height) n.Fill(i, from, to);
        _swamp.Fill(i, from, to);
        _mist.Fill(i, from, to);
        _plains.Fill(i, from, to);
        _forest.Fill(i, from, to);
        float[] n0 = _height[0].Value, n1 = _height[1].Value, n2 = _height[2].Value, n3 = _height[3].Value,
            n4 = _height[4].Value, n5 = _height[5].Value, n6 = _height[6].Value, n7 = _height[7].Value;
        float[] swamp = _swamp.Value, mist = _mist.Value, plains = _plains.Value, forest = _forest.Value;
        for (int j = from; j < to; j++)
        {
            int k = i * Size + j;
            float length = _length[k];
            // GetBaseHeight
            float h = n0[j] * n1[j];
            h = (float)((double)h + (double)n2[j] * (double)n3[j] * (double)h * 0.8999999761581421);
            h = (float)((double)h + (double)n4[j] * (double)n5[j] * 0.5 * (double)h);
            h = (float)((double)h - 0.07000000029802322);
            float v = Math.Abs(n6[j] - n7[j]);
            if (v < 0.12f)
            {
                float rift = (float)(1.0 - (double)DUtils.LerpStep(0.02f, 0.12f, v));
                rift = (float)((double)rift * (double)_ramp[k]);
                h = (float)((double)h * (1.0 - (double)rift));
            }
            if (length > 10000f)
            {
                h = DUtils.Lerp(h, -0.2f, DUtils.LerpStep(10000f, 10500f, length));
                if (length > 10490f) h = DUtils.Lerp(h, -2f, DUtils.LerpStep(10490f, 10500f, length));
            }
            else if (length < 1000f && h > 0.28f)
            {
                float t3 = (float)DUtils.Clamp01(((double)h - 0.2800000011920929) / 0.09999999403953552);
                h = DUtils.Lerp(DUtils.Lerp(0.28f, 0.38f, t3), h, DUtils.LerpStep(600f, 1000f, length));
            }
            Base[k] = h;

            // GetBiome
            byte biome;
            double wobble = _wobble[k];
            if (_region[k] == 1) biome = 6;
            else if (h <= 0.02f) biome = 8;
            else if (_region[k] == 2) biome = 7;
            else if (h > 0.4f) biome = 3;
            else if (swamp[j] > 0.6f && length > 2000f && length < 6000f && h > 0.05f && h < 0.25f) biome = 2;
            else if (mist[j] > 0.4f && length > (float)(6000.0 + wobble) && length < 10000f) biome = 9;
            else if (plains[j] > 0.4f && length > (float)(3000.0 + wobble) && length < 8000f) biome = 5;
            else if (forest[j] > 0.4f && length > (float)(600.0 + wobble) && length < 6000f) biome = 4;
            else if (length > (float)(5000.0 + wobble)) biome = 4;
            else biome = 1;
            Biome[k] = biome;
        }
    }

    /// <summary>The cell a position is in (or a border one, off the grid).</summary>
    public int CellOf(float x, float z) =>
        Math.Clamp((int)(z / Step + Size / 2), 1, Size - 2) * Size + Math.Clamp((int)(x / Step + Size / 2), 1, Size - 2);

    /// <summary>PerlinNoise.Noise along one row of a grid whose x and z arguments are
    /// separate. Between lattice rows only z changes, so the corner gradients and their
    /// x parts are kept per column.</summary>
    internal sealed class NoiseRow(int n)
    {
        public readonly float[] ArgX = new float[n], ArgZ = new float[n], Value = new float[n];
        readonly int[] _cell = new int[n];
        readonly float[] _x = new float[n], _u = new float[n];
        // Per corner: the gradient's x part, and what it multiplies z by.
        readonly float[] _x00 = new float[n], _x10 = new float[n], _x01 = new float[n], _x11 = new float[n];
        readonly float[] _z00 = new float[n], _z10 = new float[n], _z01 = new float[n], _z11 = new float[n];
        int _row;

        /// <summary>After setting the arguments.</summary>
        public void Start()
        {
            _row = -1;
            for (int j = 0; j < n; j++)
            {
                float x = Math.Abs(ArgX[j]);
                _cell[j] = (int)x & 0xFF;
                x -= (int)x;
                x = Math.Min(1f, x);
                _x[j] = x;
                _u[j] = Fade(x);
            }
        }

        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        public void Fill(int i, int from, int to)
        {
            float z = Math.Abs(ArgZ[i]);
            int row = (int)z;
            z -= row;
            z = Math.Min(1f, z);
            if (row != _row) { _row = row; Corners(row & 0xFF); }
            float z1 = z - 1f, v = Fade(z);

            int j = from, w = Vector<float>.Count;
            var vz = new Vector<float>(z);
            var vz1 = new Vector<float>(z1);
            var vv = new Vector<float>(v);
            var add = new Vector<float>(0.69f);
            var div = new Vector<float>(1.483f);
            for (; j <= to - w; j += w)
            {
                var u = new Vector<float>(_u, j);
                var a = new Vector<float>(_x00, j) + new Vector<float>(_z00, j) * vz;
                var b = new Vector<float>(_x10, j) + new Vector<float>(_z10, j) * vz;
                var c = new Vector<float>(_x01, j) + new Vector<float>(_z01, j) * vz1;
                var d = new Vector<float>(_x11, j) + new Vector<float>(_z11, j) * vz1;
                var lo = a + u * (b - a);
                var hi = c + u * (d - c);
                ((lo + vv * (hi - lo) + add) / div).CopyTo(Value, j);
            }
            for (; j < to; j++)
            {
                float a = _x00[j] + _z00[j] * z, b = _x10[j] + _z10[j] * z, c = _x01[j] + _z01[j] * z1, d = _x11[j] + _z11[j] * z1;
                float lo = a + _u[j] * (b - a), hi = c + _u[j] * (d - c);
                Value[j] = (lo + v * (hi - lo) + 0.69f) / 1.483f;
            }
        }

        void Corners(int row)
        {
            int cell = -1, aa = 0, ba = 0, ab = 0, bb = 0;
            for (int j = 0; j < n; j++)
            {
                if (_cell[j] != cell) { cell = _cell[j]; PerlinNoise.Corners(cell, row, out aa, out ba, out ab, out bb); }
                float x = _x[j], x1 = x - 1f;
                _x00[j] = GradX[aa] * x; _z00[j] = GradZ[aa];
                _x10[j] = GradX[ba] * x1; _z10[j] = GradZ[ba];
                _x01[j] = GradX[ab] * x; _z01[j] = GradZ[ab];
                _x11[j] = GradX[bb] * x1; _z11[j] = GradZ[bb];
            }
        }

        // PerlinNoise.Grad's 16 cases as (x, z) factors.
        static readonly float[] GradX = { 1, -1, 1, -1, 1, -1, 1, -1, 0, 0, 0, 0, 1, 0, -1, 0 };
        static readonly float[] GradZ = { 1, 1, -1, -1, 0, 0, 0, 0, 1, -1, 1, -1, 1, -1, 1, -1 };
    }
}
