using System.Diagnostics;

namespace Vh.World.Locations;

/// <summary>
/// The seed finder's boss route score, 0-100: how good a world is for playing the
/// bosses in order on one trip south (or south-east, the way the land tends to run).
/// Short legs from boss to boss count, over connected land, and so does what each
/// boss needs being close by (<see cref="Parts"/>).
///
/// The point is to give up early. Work is split into phases, cheapest first, and a
/// type of location is either known (placed exactly as the game would) or not yet.
/// Unknown ones are <b>rolled</b>: put at random where the coarse biome map allows,
/// a number of times, and scored each time. If hardly any roll reaches the score
/// asked for, the seed is dropped. So the estimate starts as "what could this
/// terrain give" and turns into the real score as phases replace rolls with facts:
/// <list type="number">
/// <item>terrain only: a coarse biome map, no rivers (about 3 ms);</item>
/// <item>the full biome grid, rivers, and what the Swamp has;</item>
/// <item>then the bosses of the other biomes, one biome at a time;</item>
/// <item>the slow small things (dragon eggs, Fuling villages, Morkhallas, what's in the Queen's mines).</item>
/// </list>
/// Each biome's locations are placed on their own (types of one biome rarely affect
/// another's: only where two share a 64 m zone). One instance per thread.
/// </summary>
public sealed class RouteScan
{
    // ── What the score is made of ────────────────────────────────────────────

    /// <summary>A part of the score, its most points, and what earns them.</summary>
    public sealed record Part(string Key, string Label, float Max);

    public const int Eikthyr = 0, Elder = 1, Haldor = 2, Bonemass = 3, BogWitch = 4, Crypts = 5, Surtlings = 6, Moder = 7, Eggs = 8,
        Yagluth = 9, Camps = 10, Queen = 11, Dungeons = 12, Fader = 13, Fortress = 14, North = 15;

    public static readonly Part[] Parts =
    {
        new("eikthyr", "Eikthyr close to spawn", 3),
        new("elder", "The Elder close, over land", 9),
        new("haldor", "Haldor near the Elder", 7),
        new("bonemass", "Bonemass close to the Elder, over land", 9),
        new("bogwitch", "Bog Witch near Bonemass", 4),
        new("crypts", "3 sunken crypts by Bonemass", 5),
        new("surtlings", "Surtling spawners by Bonemass", 3),
        new("moder", "Moder close to Bonemass, over land", 9),
        new("eggs", "3 dragon eggs by Moder", 3),
        new("yagluth", "Yagluth close to Moder, over land", 9),
        new("camps", "Fuling villages by Yagluth (totems, barley, flax)", 4),
        new("queen", "The Queen close to Yagluth, over land", 9),
        new("dungeons", "Infested Mines by the Queen, with black cores and seal fragments", 8),
        new("fader", "Fader a short sail from the Queen", 8),
        new("fortress", "Charred Fortresses by Fader", 4),
        new("north", "Kall not far into the Deep North, with Morkhallas nearby", 6),
    };

    /// <summary>1 at <paramref name="near"/> m or closer, 0 at <paramref name="far"/>.</summary>
    static float Close(float d, float near, float far) => Math.Clamp((far - d) / (far - near), 0f, 1f);

    // Each boss leg: its part, and the distances that earn all and nothing of it.
    static readonly (int Part, float Near, float Far)[] Legs =
    {
        (Elder, 1100, 4000), (Bonemass, 600, 3500), (Moder, 500, 3000), (Yagluth, 500, 3500), (Queen, 700, 3500), (Fader, 1800, 5500),
    };
    /// <summary>What a leg keeps when its ends aren't on the same land, and what water on the straight line costs.</summary>
    const float Unconnected = 0.5f, WaterCost = 0.35f;

    /// <summary>Whether a spot lies on a way south: anything from south-west-by-south to south-east.</summary>
    static bool OnTheWay(float x, float z) => z < 300f && x > 0.6f * z - 700f && x < -1.7f * z + 700f;

    // ── The locations it looks at ────────────────────────────────────────────

    // Bosses and traders: few, so positions matter, known or rolled.
    const int SEikthyr = 0, SElder = 1, SBonemass = 2, SModer = 3, SYagluth = 4, SQueen = 5, SFader = 6, SBog = 7, SHaldor = 8, SKall = 9, Few = 10;
    // Many of a kind: only how many are near matters; until known, by the share of their biome that's near.
    const int NCrypt = 0, NFire = 1, NNest = 2, NCamp = 3, NMine = 4, NFortress = 5, NMork = 6, Many = 7;

    static readonly string[] FewPrefabs =
    {
        "Eikthyrnir", "GDKing", "Bonemass", "Dragonqueen", "GoblinKing", "Mistlands_DvergrBossEntrance1", "FaderLocation",
        "BogWitch_Camp", "Vendor_BlackForest", "DN_Bossroom",
    };
    static readonly string[][] ManyPrefabs =
    {
        new[] { "SunkenCrypt4" }, new[] { "FireHole" }, new[] { "DrakeNest01" }, new[] { "GoblinCamp2" },
        new[] { "Mistlands_DvergrTownEntrance1", "Mistlands_DvergrTownEntrance2" }, new[] { "CharredFortress" }, new[] { "MorkBorg" },
    };
    /// <summary>How many of them a world typically has (fewer than asked for, where room runs out).</summary>
    static readonly float[] ManyTypical = { 175, 60, 200, 185, 240, 20, 40 };
    static readonly byte[] ManyBiome = { 2, 2, 3, 5, 9, 6, 7 };

    /// <summary>The placement phases: a biome, and the types to place there. Types the game
    /// places later can't change earlier ones, so each list stops at the last the score needs.</summary>
    static readonly (Biome Biome, string[] Prefabs)[] Placements =
    {
        (Biome.Swamp, new[] { "Bonemass", "SunkenCrypt4", "BogWitch_Camp", "Grave1", "SwampRuin1", "SwampRuin2", "FireHole" }),
        (Biome.BlackForest, new[] { "GDKing", "Vendor_BlackForest" }),
        (Biome.Mountain, new[] { "Dragonqueen" }),
        (Biome.Plains, new[] { "GoblinKing" }),
        (Biome.Mistlands, new[] { "Mistlands_DvergrTownEntrance1", "Mistlands_DvergrTownEntrance2", "Mistlands_DvergrBossEntrance1" }),
        (Biome.Meadows, new[] { "StartTemple", "Eikthyrnir" }),
        (Biome.DeepNorth, new[] { "DN_Bossroom" }),
        (Biome.AshLands, new[] { "FaderLocation", "PlaceofMystery1", "PlaceofMystery2", "PlaceofMystery3", "CharredFortress" }),
    };
    /// <summary>The last phase's: plentiful types that are slow to place, so their number nearby is only
    /// estimated before. Earlier types of their biome come along, since they can take their zones.</summary>
    static readonly (Biome Biome, string[] Prefabs)[] Details =
    {
        (Biome.Mountain, new[] { "Dragonqueen", "AncientUpgradeStation", "Hildir_cave", "StoneTowerRuins04", "StoneTowerRuins05", "DrakeNest01" }),
        (Biome.Plains, new[] { "GoblinKing", "Hildir_plainsfortress", "Ruin3", "GoblinCamp2" }),
        (Biome.DeepNorth, new[] { "DN_Bossroom", "TheHole01", "NorthVillage", "MorkBorg" }),
    };

    /// <summary>Phases, in order, for reports: how far a seed got.</summary>
    public static readonly string[] Phases =
        { "Terrain", "Swamp", "Black Forest", "Mountain", "Plains", "Mistlands", "Meadows", "Deep North", "Ash Lands", "Details" };

    sealed class Spots
    {
        public float[] X = new float[16], Z = new float[16];
        public int Count;
        public bool Known;
        public void Add(float x, float z)
        {
            if (Count == X.Length) { Array.Resize(ref X, Count * 2); Array.Resize(ref Z, Count * 2); }
            X[Count] = x;
            Z[Count++] = z;
        }
        public void Clear() { Count = 0; Known = false; }
    }

    // ── Working state ────────────────────────────────────────────────────────

    const int CoarseSize = 224;
    const float CoarseStep = 96f;

    readonly int _version;
    readonly BiomeGrid _coarse = new(CoarseSize, CoarseStep), _fine = new(BiomeData.Size, 12f);
    readonly BiomePoints _points = new();
    readonly LocationRule[] _fewRules;
    readonly LocationRule[][] _placements, _details;
    readonly Spots[] _few = new Spots[Few], _many = new Spots[Many];
    readonly int[][] _pools = new int[Few][];
    readonly int[] _poolCount = new int[Few];
    readonly float[] _rate = new float[Many];
    // Cells of a kind's biome south-west of each corner, for quick counts of a square.
    readonly int[][] _sums = new int[Many][];
    readonly int[] _land = new int[CoarseSize * CoarseSize], _queue = new int[CoarseSize * CoarseSize];
    readonly float[] _cellLength = new float[CoarseSize * CoarseSize];
    readonly List<PlacedLocation> _mines = new();
    WorldGenerator _wg = null!;
    uint _rng;
    float? _mineContents;

    /// <summary>Time in each phase (<see cref="Phases"/>) and seeds that ended there, over this instance's life.</summary>
    public readonly double[] PhaseMs = new double[Phases.Length];
    public readonly int[] PhaseExits = new int[Phases.Length];

    /// <summary>Rolls per estimate, and the share of them allowed to beat the score asked for before a seed is dropped.</summary>
    public int Rolls = 32;
    public float Patience = 0.06f;

    public RouteScan(int worldGenVersion)
    {
        _version = worldGenVersion;
        var (rules, _, _) = LocationRule.LoadEmbedded();
        LocationRule Rule(string prefab) => rules.First(r => r.Prefab == prefab && r.Enable);
        _fewRules = FewPrefabs.Select(Rule).ToArray();
        // In the game's order: the placer keeps it.
        LocationRule[] InOrder(string[] prefabs) => rules.Where(r => r.Enable && Array.IndexOf(prefabs, r.Prefab) >= 0).ToArray();
        _placements = Placements.Select(p => InOrder(p.Prefabs)).ToArray();
        _details = Details.Select(p => InOrder(p.Prefabs)).ToArray();
        for (int i = 0; i < Few; i++) { _few[i] = new Spots(); _pools[i] = new int[CoarseSize * CoarseSize]; }
        for (int i = 0; i < Many; i++) { _many[i] = new Spots(); _sums[i] = new int[(CoarseSize + 1) * (CoarseSize + 1)]; }
        for (int i = 0; i < CoarseSize; i++)
            for (int j = 0; j < CoarseSize; j++)
                _cellLength[i * CoarseSize + j] = DUtils.Length(_coarse.At[j], _coarse.At[i]);
    }

    /// <summary>A scored world. <see cref="Route"/>: spawn's successors in order, Elder to Fader, as x, z pairs
    /// (NaN where the world has none on the way).</summary>
    public sealed class Result
    {
        /// <summary>0-100: exact if <see cref="Phase"/> is past the last one, else the estimate it was dropped at.</summary>
        public float Score;
        /// <summary>Points per part, in <see cref="Parts"/> order.</summary>
        public float[] Points = new float[Parts.Length];
        /// <summary>The phase it was dropped in; <see cref="Phases"/>.Length if it got through.</summary>
        public int Phase;
        /// <summary>The estimate after each phase.</summary>
        public readonly float[] Estimates = new float[Phases.Length];
        public float[] Route = Array.Empty<float>();
        /// <summary>The Eikthyr altar, Haldor, Bog Witch and Kall that go with the route, as x, z pairs (NaN: none).</summary>
        public float[] Sites = Array.Empty<float>();
        /// <summary>Black cores and seal fragments in the mines by the Queen.</summary>
        public int BlackCores, Fragments;
        public bool Passed => Phase == Phases.Length;
    }

    /// <summary>Score a world, giving up once <paramref name="atLeast"/> is out of reach.</summary>
    public Result Score(int seed, float atLeast)
    {
        var result = new Result();
        long t = Stopwatch.GetTimestamp();
        bool Dropped(int phase)
        {
            result.Score = result.Estimates[phase] = Estimate();
            long now = Stopwatch.GetTimestamp();
            PhaseMs[phase] += (now - t) * 1000.0 / Stopwatch.Frequency;
            t = now;
            result.Phase = phase;
            if (result.Score >= atLeast) return false;
            PhaseExits[phase]++;
            return true;
        }

        Terrain(seed);
        if (Dropped(0)) return result;

        _fine.Fill(seed);
        _wg = WorldGenerator.WithoutDeepNorthStreams(seed, _version, _fine);
        _points.Start(_wg, _fine);
        for (int i = 0; i < _placements.Length; i++)
        {
            var biome = Placements[i].Biome;
            if (biome == Biome.DeepNorth) { _wg.AddDeepNorthStreams(); _points.MarkRivers(); }
            _points.Collect(biome);
            Place(_placements[i]);
            if (Dropped(i + 1)) return result;
        }
        for (int i = 0; i < _details.Length; i++)
        {
            _points.Collect(Details[i].Biome);
            Place(_details[i]);
        }
        var route = new float[2 * Legs.Length];
        Evaluate(null, route);
        MineContents(route, result);
        // Only the mines by that Queen were counted, so the route stays with her.
        if (!float.IsNaN(route[2 * 4]))
        {
            _few[SQueen].Count = 0;
            _few[SQueen].Add(route[2 * 4], route[2 * 4 + 1]);
        }
        if (Dropped(Phases.Length - 1)) return result;
        result.Score = Evaluate(result.Points, route);
        result.Route = route;
        result.Sites = new float[8];
        SetSite(result.Sites, 0, SEikthyr, 0f, 0f);
        SetSite(result.Sites, 1, SHaldor, route[0], route[1]);
        SetSite(result.Sites, 2, SBog, route[2], route[3]);
        // The north score's Kall: the one it counts is the best, which is nearly always the closest.
        SetSite(result.Sites, 3, SKall, 0f, 0f);
        result.Phase = Phases.Length;
        return result;
    }

    /// <summary>What a world's terrain gives on average, over <paramref name="rolls"/> rolls (0-100): a few ms,
    /// and steadier than one estimate, for picking the best of many seeds to <see cref="Score"/>.</summary>
    public float TerrainScore(int seed, int rolls)
    {
        Terrain(seed);
        return MeanOfRolls(rolls);
    }

    float MeanOfRolls(int rolls)
    {
        float sum = 0f;
        for (int i = 0; i < rolls; i++)
        {
            for (int f = 0; f < Few; f++) Roll(f);
            sum += Evaluate(null, null);
        }
        return sum / rolls;
    }

    // ── The atlas: the master map, scored once ───────────────────────────────

    /// <summary>The atlas has a spot every 100 m of the master map, on both axes.</summary>
    public const int AtlasSide = 200, AtlasStep = 100;

    /// <summary>
    /// The terrain score of worlds centered at one spot of the master map, averaged over
    /// a few draws of what else varies (where Black Forest and Mistlands go). Coasts,
    /// mountains, swamps and plains come with the spot, so this only has to be worked
    /// out once: <see cref="RouteAtlas"/> ships it.
    /// </summary>
    public float AtlasScore(int spotX, int spotZ, int draws, int rolls)
    {
        Reset((uint)(spotZ * AtlasSide + spotX + 1) * 7919u);
        float sum = 0f;
        for (int i = 0; i < draws; i++)
        {
            _coarse.Fill(CenterScan.OffsetMin + (spotX + 0.5f) * AtlasStep, CenterScan.OffsetMin + (spotZ + 0.5f) * AtlasStep,
                (int)(Next() % 20000) - 10000, (int)(Next() % 20000) - 10000);
            ReadTerrain();
            sum += MeanOfRolls(rolls);
        }
        return sum / draws;
    }

    void Reset(uint seed)
    {
        foreach (var s in _few) s.Clear();
        foreach (var s in _many) s.Clear();
        _mineContents = null;
        _rng = seed * 2654435761u | 1u;
    }

    void SetSite(float[] sites, int at, int f, float x, float z)
    {
        var s = _few[f];
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < s.Count; i++)
        {
            float d = Distance(s.X[i], s.Z[i], x, z);
            if (d < bestD) { bestD = d; best = i; }   // (never for a NaN x)
        }
        sites[2 * at] = best < 0 ? float.NaN : s.X[best];
        sites[2 * at + 1] = best < 0 ? float.NaN : s.Z[best];
    }

    // ── Phase 0: the terrain ─────────────────────────────────────────────────

    void Terrain(int seed)
    {
        Reset((uint)seed);
        _coarse.Fill(seed);
        ReadTerrain();
    }

    void ReadTerrain()
    {
        FillLand();
        FillSums();
        FillPools();
    }

    /// <summary>Number the connected lands (8-way): shallows count as land, and rivers aren't on this map,
    /// so "connected" is what a player can walk, bar the odd narrow swim.</summary>
    void FillLand()
    {
        Array.Clear(_land);
        var h = _coarse.Base;
        int land = 0;
        for (int start = 0; start < h.Length; start++)
        {
            if (h[start] < Shore || _land[start] != 0) continue;
            int head = 0, tail = 0;
            _queue[tail++] = start;
            _land[start] = ++land;
            while (head < tail)
            {
                int c = _queue[head++];
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int n = c + dz * CoarseSize + dx;
                        if (h[n] >= Shore && _land[n] == 0) { _land[n] = land; _queue[tail++] = n; }
                    }
            }
        }
    }
    const float Shore = 0.13f;   // 26 m: 4 m under water

    void FillSums()
    {
        for (int m = 0; m < Many; m++)
        {
            var sum = _sums[m];
            byte biome = ManyBiome[m];
            for (int i = 0; i < CoarseSize; i++)
            {
                int row = 0;
                for (int j = 0; j < CoarseSize; j++)
                {
                    int k = i * CoarseSize + j;
                    if (_coarse.Biome[k] == biome && Dry(k)) row++;
                    sum[(i + 1) * (CoarseSize + 1) + j + 1] = sum[i * (CoarseSize + 1) + j + 1] + row;
                }
            }
            _rate[m] = ManyTypical[m] / Math.Max(1, sum[^1]);
        }
    }

    /// <summary>Above water, near enough: the swamp, Ash Lands and Deep North have their own ground, higher than the base.</summary>
    bool Dry(int k) => _coarse.Biome[k] is 2 or 6 or 7 || _coarse.Base[k] > 0.14f;

    /// <summary>Where each boss and trader could go: cells of its biome, not at its edge, within its distances.</summary>
    void FillPools()
    {
        for (int f = 0; f < Few; f++)
        {
            var r = _fewRules[f];
            byte biome = WorldGrid.BiomeIndex(r.Biome);
            // Moder's altar is at 150 m or higher, Kall's at 80 m.
            float minBase = f == SModer ? 0.55f : -1f;
            float min = Math.Max(r.MinDistance, r.MinDistanceFromCenter), max = r.MaxDistance > 0f ? r.MaxDistance : 10000f;
            var pool = _pools[f];
            int n = 0;
            var cells = _coarse.Biome;
            for (int k = CoarseSize + 1; k < cells.Length - CoarseSize - 1; k++)
            {
                if (cells[k] != biome || cells[k - 1] != biome || cells[k + 1] != biome ||
                    cells[k - CoarseSize] != biome || cells[k + CoarseSize] != biome) continue;
                if (_cellLength[k] < min || _cellLength[k] > max || _coarse.Base[k] < minBase || !Dry(k)) continue;
                pool[n++] = k;
            }
            _poolCount[f] = n;
        }
    }

    uint Next()
    {
        _rng ^= _rng << 13;
        _rng ^= _rng >> 17;
        _rng ^= _rng << 5;
        return _rng;
    }

    /// <summary>Put a type at random spots of its pool, as many as the game would, as far apart as it asks.</summary>
    void Roll(int f)
    {
        var s = _few[f];
        s.Count = 0;
        var r = _fewRules[f];
        int n = _poolCount[f];
        if (n == 0) return;
        float apart = r.MinDistanceFromSimilar * r.MinDistanceFromSimilar;
        for (int tries = r.Quantity * 6; tries > 0 && s.Count < r.Quantity; tries--)
        {
            int k = _pools[f][(int)(((ulong)Next() * (uint)n) >> 32)];
            float x = _coarse.At[k % CoarseSize], z = _coarse.At[k / CoarseSize];
            bool free = true;
            for (int i = 0; i < s.Count && free; i++)
                free = (s.X[i] - x) * (s.X[i] - x) + (s.Z[i] - z) * (s.Z[i] - z) >= apart;
            if (free) s.Add(x, z);
        }
    }

    // ── Later phases: the game's own placement ───────────────────────────────

    void Place(LocationRule[] rules)
    {
        // A world without the biome (never seen) has nothing to pick points from.
        var placed = _points.Count > 0 ? new LocationPlacer(_wg, _points, rules).RunToEnd() : Array.Empty<PlacedLocation>();
        foreach (var r in rules)
        {
            for (int f = 0; f < Few; f++) if (FewPrefabs[f] == r.Prefab) { _few[f].Clear(); _few[f].Known = true; }
            for (int m = 0; m < Many; m++) if (Array.IndexOf(ManyPrefabs[m], r.Prefab) >= 0) { _many[m].Clear(); _many[m].Known = true; }
        }
        if (rules[0].Biome == Biome.Mistlands) _mines.Clear();
        for (int i = 0; i < placed.Count; i++)
        {
            var p = placed[i];
            for (int f = 0; f < Few; f++) if (FewPrefabs[f] == p.Rule.Prefab) _few[f].Add(p.X, p.Z);
            for (int m = 0; m < Many; m++) if (Array.IndexOf(ManyPrefabs[m], p.Rule.Prefab) >= 0) _many[m].Add(p.X, p.Z);
            if (rules[0].Biome == Biome.Mistlands && p.Rule.Prefab != FewPrefabs[SQueen]) _mines.Add(p);
        }
    }

    /// <summary>What the black cores and seal fragments in the mines by the chosen Queen are worth, 0-1:
    /// 9 fragments open her door, and 10 cores set up the Mistlands' stations.</summary>
    void MineContents(float[] route, Result result)
    {
        float qx = route[2 * 4], qz = route[2 * 4 + 1];
        if (float.IsNaN(qx)) { _mineContents = 0f; return; }
        var pois = new List<PoiLocation>();
        foreach (var p in _mines)
            if (Distance(p.X, p.Z, qx, qz) < MineRange) LocationFinder.AddPlaced(pois, p, _wg.GetSeed(), _wg);
        foreach (var p in pois)
        {
            result.BlackCores += CountOf(p, "Black Core x");
            result.Fragments += CountOf(p, "Sealbreaker Fragment x");
        }
        static int CountOf(PoiLocation p, string item)
        {
            foreach (var i in p.Items ?? Array.Empty<string>())
                if (i.StartsWith(item, StringComparison.Ordinal)) return int.Parse(i.AsSpan(item.Length));
            return 0;
        }
        _mineContents = 0.5f * Math.Min(1f, result.BlackCores / 10f) + 0.5f * Math.Min(1f, result.Fragments / 9f);
    }
    const float MineRange = 1000f;

    // ── The score ────────────────────────────────────────────────────────────

    readonly float[] _rolled = new float[256];

    /// <summary>The score all but <see cref="Patience"/> of the rolls stay under (the score itself, once all is known).</summary>
    float Estimate()
    {
        bool known = true;
        for (int f = 0; f < Few; f++) known &= _few[f].Known;
        if (known) return Evaluate(null, null);
        int n = Math.Min(Rolls, _rolled.Length);
        for (int i = 0; i < n; i++)
        {
            for (int f = 0; f < Few; f++) if (!_few[f].Known) Roll(f);
            _rolled[i] = Evaluate(null, null);
        }
        Array.Sort(_rolled, 0, n);
        return _rolled[n - 1 - (int)(n * Patience)];
    }

    static float Distance(float x, float z, float x2, float z2) => MathF.Sqrt((x - x2) * (x - x2) + (z - z2) * (z - z2));

    static int CoarseIndex(float v) => Math.Clamp((int)(v / CoarseStep + CoarseSize / 2), 1, CoarseSize - 2);

    /// <summary>How many of a kind are within a distance: counted, or expected from how much of their biome is.</summary>
    float Near(int m, float x, float z, float range)
    {
        var s = _many[m];
        if (s.Known)
        {
            int n = 0;
            float r2 = range * range;
            for (int i = 0; i < s.Count; i++)
                if ((s.X[i] - x) * (s.X[i] - x) + (s.Z[i] - z) * (s.Z[i] - z) < r2) n++;
            return n;
        }
        // A square of about the circle's area.
        int reach = (int)MathF.Round(range * 0.886f / CoarseStep);
        int cx = CoarseIndex(x), cz = CoarseIndex(z);
        int x0 = Math.Max(0, cx - reach), x1 = Math.Min(CoarseSize, cx + reach + 1), z0 = Math.Max(0, cz - reach), z1 = Math.Min(CoarseSize, cz + reach + 1);
        var sum = _sums[m];
        const int side = CoarseSize + 1;
        return _rate[m] * (sum[z1 * side + x1] - sum[z0 * side + x1] - sum[z1 * side + x0] + sum[z0 * side + x0]);
    }

    float Nearest(int f, float x, float z)
    {
        var s = _few[f];
        float best = 1e9f;
        for (int i = 0; i < s.Count; i++) best = Math.Min(best, Distance(s.X[i], s.Z[i], x, z));
        return best;
    }

    /// <summary>The land a spot is on: its cell's, or a neighbour's if that's water.</summary>
    int LandAt(float x, float z)
    {
        int k = CoarseIndex(z) * CoarseSize + CoarseIndex(x);
        if (_land[k] != 0) return _land[k];
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (_land[k + dz * CoarseSize + dx] != 0) return _land[k + dz * CoarseSize + dx];
        return -1;
    }

    /// <summary>A leg between two bosses, 0-1: by distance, less for water in between.</summary>
    float Leg(int leg, float x, float z, float x2, float z2)
    {
        float d = Distance(x, z, x2, z2);
        float value = Close(d, Legs[leg].Near, Legs[leg].Far);
        if (value == 0f || Legs[leg].Part == Fader) return value;   // there's always a sail to the Ash Lands
        int steps = Math.Max(1, (int)(d / CoarseStep)), wet = 0;
        for (int i = 1; i < steps; i++)
        {
            float t = (float)i / steps;
            int k = CoarseIndex(z + (z2 - z) * t) * CoarseSize + CoarseIndex(x + (x2 - x) * t);
            if (_land[k] == 0) wet++;
        }
        int a = LandAt(x, z), b = LandAt(x2, z2);
        return value * (a == b && a > 0 ? 1f : Unconnected) * (1f - WaterCost * wet / steps);
    }

    /// <summary>What a boss's surroundings add, in points; also noted per part if asked.</summary>
    float Around(int leg, float x, float z, float[]? points)
    {
        float Give(int part, float share)
        {
            float p = Parts[part].Max * share;
            if (points != null) points[part] = p;
            return p;
        }
        switch (leg)
        {
            case 0: return Give(Haldor, Close(Nearest(SHaldor, x, z), 400, 2000));
            case 1:
                return Give(BogWitch, Close(Nearest(SBog, x, z), 400, 2000)) + Give(Crypts, Math.Min(1f, Near(NCrypt, x, z, 600) / 3f)) +
                       Give(Surtlings, Math.Min(1f, Near(NFire, x, z, 600) / 2f));
            case 2: return Give(Eggs, Math.Min(1f, Near(NNest, x, z, 700) / 3f));
            case 3: return Give(Camps, Math.Min(1f, Near(NCamp, x, z, 800) / 2f));
            case 4:
                float mines = Math.Min(1f, Near(NMine, x, z, MineRange) / 4f);
                return Give(Dungeons, _mineContents is { } c ? 0.5f * mines + 0.5f * c : mines);
            default: return Give(Fortress, Math.Min(1f, Near(NFortress, x, z, 1500) / 2f));
        }
    }

    // The best route so far to each altar of the boss just reached, and which altars it took.
    const int MaxAltars = 32;
    readonly float[] _best = new float[MaxAltars], _bestNext = new float[MaxAltars];
    readonly float[] _fromX = new float[MaxAltars], _fromZ = new float[MaxAltars];
    readonly int[] _back = new int[Legs.Length * MaxAltars], _altar = new int[Legs.Length * MaxAltars];

    /// <summary>
    /// The score with everything where it is now, by the best choice of altars: boss by
    /// boss, the best way to each of its altars from any of the one before. A boss
    /// with none on the way is skipped (and scores nothing).
    /// </summary>
    float Evaluate(float[]? points, float[]? route)
    {
        int from = 1;
        _best[0] = 0f;
        _fromX[0] = _fromZ[0] = 0f;
        for (int leg = 0; leg < Legs.Length; leg++)
        {
            var s = _few[SElder + leg];
            float max = Parts[Legs[leg].Part].Max;
            int n = 0;
            for (int i = 0; i < s.Count && n < MaxAltars; i++)
            {
                float x = s.X[i], z = s.Z[i];
                if (!OnTheWay(x, z)) continue;
                float best = -1f;
                int back = 0;
                for (int j = 0; j < from; j++)
                {
                    float v = _best[j] + max * Leg(leg, _fromX[j], _fromZ[j], x, z);
                    if (v > best) { best = v; back = j; }
                }
                _bestNext[n] = best + Around(leg, x, z, null);
                _back[leg * MaxAltars + n] = back;
                _altar[leg * MaxAltars + n] = i;
                n++;
            }
            if (n == 0) { _back[leg * MaxAltars] = -1; continue; }
            for (int i = 0; i < n; i++)
            {
                _best[i] = _bestNext[i];
                int a = _altar[leg * MaxAltars + i];
                _fromX[i] = s.X[a];
                _fromZ[i] = s.Z[a];
            }
            from = n;
        }
        int end = 0;
        for (int i = 1; i < from; i++) if (_best[i] > _best[end]) end = i;

        float eikthyr = Parts[Eikthyr].Max * Close(Nearest(SEikthyr, 0, 0), 150, 900);
        float north = 0f;
        var kall = _few[SKall];
        for (int i = 0; i < kall.Count; i++)
            north = Math.Max(north, 0.5f * Close(Distance(kall.X[i], kall.Z[i], 0, 0), 8300, 10300) +
                                    0.5f * Math.Min(1f, Near(NMork, kall.X[i], kall.Z[i], 1200) / 2f));
        north *= Parts[North].Max;
        float score = _best[end] + eikthyr + north;
        if (points == null && route == null) return score;

        points ??= new float[Parts.Length];
        if (route != null) Array.Fill(route, float.NaN);
        points[Eikthyr] = eikthyr;
        points[North] = north;
        // Walk the route back, then along it for its points.
        var at = new int[Legs.Length];
        for (int leg = Legs.Length - 1, i = end; leg >= 0; leg--)
        {
            if (_back[leg * MaxAltars] < 0) { at[leg] = -1; continue; }
            at[leg] = _altar[leg * MaxAltars + i];
            i = _back[leg * MaxAltars + i];
        }
        float px = 0f, pz = 0f;
        for (int leg = 0; leg < Legs.Length; leg++)
        {
            if (at[leg] < 0) continue;
            float x = _few[SElder + leg].X[at[leg]], z = _few[SElder + leg].Z[at[leg]];
            points[Legs[leg].Part] = Parts[Legs[leg].Part].Max * Leg(leg, px, pz, x, z);
            Around(leg, x, z, points);
            if (route != null) { route[2 * leg] = x; route[2 * leg + 1] = z; }
            (px, pz) = (x, z);
        }
        return score;
    }
}
