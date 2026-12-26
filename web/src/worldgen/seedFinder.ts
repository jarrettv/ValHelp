// The seed finder (page /seeds, SeedFinder.tsx): what the page,
// its scanner (seedScanner.ts) and the worker (seedFinderWorker.ts) share.
// The boss pass itself is seedgen's BossScan (seedgen/Vh.WorldGen/Locations/BossScan.cs).

/** Characters after the prefix, as in fun0000000 … funZZZZZZZ. */
export const SEED_ALPHABET = '0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ';
/** Valheim's longest seed. */
export const SEED_LENGTH = 10;

/** How many seeds a prefix spans. */
export const seedSpace = (prefix: string) => SEED_ALPHABET.length ** (SEED_LENGTH - prefix.length);

/** The n-th seed for a prefix: the prefix, then n in base 36, zero-padded to 10 characters. */
export function seedName(prefix: string, n: number): string {
  const digits = new Array<string>(SEED_LENGTH - prefix.length);
  for (let i = digits.length - 1; i >= 0; i--) {
    digits[i] = SEED_ALPHABET[n % SEED_ALPHABET.length];
    n = Math.floor(n / SEED_ALPHABET.length);
  }
  return prefix + digits.join('');
}

/** The boss locations, in BossScan.Prefabs order (the worker checks it matches). */
export const BOSSES = [
  { prefab: 'Eikthyrnir', label: 'Eikthyr', color: '#a3d977' },
  { prefab: 'GDKing', label: 'The Elder', color: '#3a8f3e' },
  { prefab: 'Bonemass', label: 'Bonemass', color: '#a0703c' },
  { prefab: 'Dragonqueen', label: 'Moder', color: '#8fd3ff' },
  { prefab: 'GoblinKing', label: 'Yagluth', color: '#f0c75e' },
  { prefab: 'Mistlands_DvergrBossEntrance1', label: 'The Queen', color: '#9b5fd6' },
  { prefab: 'FaderLocation', label: 'Fader', color: '#ff6b4a' },
  { prefab: 'DN_Bossroom', label: 'Fimbulbringer', color: '#2ab5a5' },
] as const;

/** Traders the second pass looks for, each near an altar (inside the corridor) of a boss; `icon` is their map icon in /img/Poi. */
export const TRADERS = [
  { prefab: 'Vendor_BlackForest', label: 'Haldor', color: '#e0a060', icon: 'haldor', boss: 'GDKing' },
  { prefab: 'BogWitch_Camp', label: 'Bog Witch', color: '#d070c0', icon: 'bogwitch', boss: 'Bonemass' },
] as const;

/**
 * The search area: a band along the north-south axis (x = 0) through spawn,
 * pole to pole, half-width `center` metres at spawn widening linearly to `edge`
 * 10 km north or south; in the Deep North and Ash Lands it is `polar` instead
 * (BossScan's Corridor).
 */
export interface Corridor { center: number; edge: number; polar: number }
export const CORRIDOR_EDGE_DISTANCE = 10000;

/** The game's wobble on the Deep North and Ash Lands edges (WorldGenerator.WorldAngle * 100). */
export const polarWobble = (x: number, z: number) => 100 * Math.sin(Math.atan2(x, z) * 20);
/** WorldGenerator.IsDeepnorth / IsAshlands. */
export const isDeepNorth = (x: number, z: number) => Math.hypot(x, z + 4000) > 12000 + polarWobble(x, z);
export const isAshLands = (x: number, z: number) => Math.hypot(x, z - 4000) > 12000 + polarWobble(x, z);

/** Half-width of the linear band (outside the polar regions) at z. */
export const corridorHalfWidth = (c: Corridor, z: number) =>
  c.center + (c.edge - c.center) * Math.min(Math.abs(z), CORRIDOR_EDGE_DISTANCE) / CORRIDOR_EDGE_DISTANCE;

/** Half-width of the corridor at a point: the polar width in the Deep North and Ash Lands. */
export const corridorHalfWidthAt = (c: Corridor, x: number, z: number) =>
  isDeepNorth(x, z) || isAshLands(x, z) ? c.polar : corridorHalfWidth(c, z);

export const inCorridor = (c: Corridor, x: number, z: number) => Math.abs(x) <= corridorHalfWidthAt(c, x, z);

/** A placed boss altar or trader camp: prefab and world position (x east, z north). */
export type Altar = [prefab: string, x: number, z: number];

/** Per boss (BOSSES order): how far off the axis its most central altar inside the
 *  corridor is, as a fraction of the corridor's half-width there (0 = on the axis);
 *  null where it has none inside. */
export function bossOffsets(c: Corridor, altars: Altar[]): (number | null)[] {
  return BOSSES.map(b => {
    let best: number | null = null;
    for (const [prefab, x, z] of altars) {
      if (prefab !== b.prefab || !inCorridor(c, x, z)) continue;
      const f = Math.abs(x) / corridorHalfWidthAt(c, x, z);
      if (best === null || f < best) best = f;
    }
    return best;
  });
}

/** The closest trader camp to an altar of its boss inside the corridor. */
export interface TraderPair { distance: number; boss: [x: number, z: number]; trader: [x: number, z: number] }

/** Per trader (TRADERS order): its camp closest to one of its boss's altars inside the
 *  corridor, or null if the seed has no such pair. */
export function traderPairs(c: Corridor, altars: Altar[]): (TraderPair | null)[] {
  return TRADERS.map(t => {
    let best: TraderPair | null = null;
    for (const [bp, bx, bz] of altars) {
      if (bp !== t.boss || !inCorridor(c, bx, bz)) continue;
      for (const [tp, tx, tz] of altars) {
        if (tp !== t.prefab) continue;
        const distance = Math.hypot(tx - bx, tz - bz);
        if (!best || distance < best.distance) best = { distance, boss: [bx, bz], trader: [tx, tz] };
      }
    }
    return best;
  });
}

// ── Similar world centers ────────────────────────────────────────────────────
// Every seed reads its terrain from one noise field, the "master map"; a seed only
// picks where on it its world center sits (seedgen's CenterScan explains it).

/** What to compare world centers with: the terrain within `radius` m of the pin (x east,
 *  z north, in the reference seed's world; 0, 0 is its own center). */
export interface CenterSpec {
  seed: string; x: number; z: number; radius: number;
  /** How far (m) from the pin a seed's world center may sit on the master map. */
  distance: number;
}

/** Scores with the same key were compared with the same terrain. */
export const centerKey = (c: CenterSpec) => JSON.stringify([c.seed, c.x, c.z, c.radius]);

/** World centers sit at whole metres in this range on each axis of the master map. */
export const MASTER_MIN = -10000, MASTER_MAX = 9999;

/** Moves a pin to the nearest spot where a world center can be, for a reference seed centered at `at`. */
export const clampPin = (at: [number, number], x: number, z: number): [number, number] => [
  Math.min(MASTER_MAX - at[0], Math.max(MASTER_MIN - at[0], Math.round(x))),
  Math.min(MASTER_MAX - at[1], Math.max(MASTER_MIN - at[1], Math.round(z))),
];

/** How a candidate's world center compares. */
export interface CenterMatch {
  /** centerKey of what it was compared with. */
  key: string;
  /** Similarity 0-1, rivers included. */
  score: number;
  /** How far (m) its center is from the pin on the master map. */
  distance: number;
}

/** A similarity as a percentage; only a perfect one shows as 100%. */
export const percent = (score: number) => (score >= 1 ? '100%' : `${(Math.floor(score * 1000) / 10).toFixed(1)}%`);

/** A seed the bulk scan found: its hash (same hash, same world) and quick score. */
export interface CenterHit { name: string; hash: number; score: number }

// ── Best boss routes ─────────────────────────────────────────────────────────

/** What the route score is made of, in RouteScan.Parts order (the worker checks keys and points match). */
export const ROUTE_PARTS = [
  { key: 'eikthyr', max: 3, short: 'Eikthyr', label: 'Eikthyr by spawn', color: '#a3d977' },
  { key: 'elder', max: 9, short: 'Elder', label: 'Elder close, over land', color: '#3a8f3e' },
  { key: 'haldor', max: 7, short: 'Haldor', label: 'Haldor near the Elder', color: '#e0a060' },
  { key: 'bonemass', max: 9, short: 'Bonemass', label: 'Bonemass close, over land', color: '#a0703c' },
  { key: 'bogwitch', max: 4, short: 'Bog Witch', label: 'Bog Witch near Bonemass', color: '#d070c0' },
  { key: 'crypts', max: 5, short: 'crypts', label: '3 sunken crypts', color: '#a0703c' },
  { key: 'surtlings', max: 3, short: 'surtlings', label: 'Surtling spawners', color: '#a0703c' },
  { key: 'moder', max: 9, short: 'Moder', label: 'Moder close, over land', color: '#8fd3ff' },
  { key: 'eggs', max: 3, short: 'eggs', label: '3 dragon eggs', color: '#8fd3ff' },
  { key: 'yagluth', max: 9, short: 'Yagluth', label: 'Yagluth close, over land', color: '#f0c75e' },
  { key: 'camps', max: 4, short: 'Fulings', label: 'Fuling villages (totems, barley, flax)', color: '#f0c75e' },
  { key: 'queen', max: 9, short: 'Queen', label: 'Queen close, over land', color: '#9b5fd6' },
  { key: 'dungeons', max: 8, short: 'mines', label: 'Infested Mines: cores, fragments', color: '#9b5fd6' },
  { key: 'fader', max: 8, short: 'Fader', label: 'Fader, a short sail', color: '#ff6b4a' },
  { key: 'fortress', max: 4, short: 'fortresses', label: 'Charred Fortresses', color: '#ff6b4a' },
  { key: 'north', max: 6, short: 'Kall', label: 'Kall and Morkhallas', color: '#2ab5a5' },
] as const;

/** RouteScan.Phases, in the order it goes through them. */
export const ROUTE_PHASES = [
  'Terrain', 'Swamp', 'Black Forest', 'Mountain', 'Plains', 'Mistlands', 'Meadows', 'Deep North', 'Ash Lands', 'Details',
] as const;

/** What RouteResult.route, then .sites, are the positions of. */
export const ROUTE_STOPS: readonly { label: string; color: string; boss: boolean; icon?: string }[] = [
  { label: 'The Elder', color: '#3a8f3e', boss: true },
  { label: 'Bonemass', color: '#a0703c', boss: true },
  { label: 'Moder', color: '#8fd3ff', boss: true },
  { label: 'Yagluth', color: '#f0c75e', boss: true },
  { label: 'The Queen', color: '#9b5fd6', boss: true },
  { label: 'Fader', color: '#ff6b4a', boss: true },
  { label: 'Eikthyr', color: '#a3d977', boss: false },
  { label: 'Haldor', color: '#e0a060', boss: false, icon: 'haldor' },
  { label: 'Bog Witch', color: '#d070c0', boss: false, icon: 'bogwitch' },
  { label: 'Kall', color: '#2ab5a5', boss: false },
];

/** A seed's route score (seedgen's RouteScan). */
export interface RouteResult {
  /** 0-100; if it was dropped, the estimate that wasn't enough. */
  score: number;
  /** The phase (ROUTE_PHASES index) it was dropped in; ROUTE_PHASES.length if it got through. */
  phase: number;
  /** Per part (ROUTE_PARTS order). */
  points: number[];
  /** x, z pairs (null: none), as ROUTE_STOPS lists them: bosses, then the rest. */
  route: (number | null)[];
  sites: (number | null)[];
  /** In the Infested Mines by the Queen. */
  cores: number;
  fragments: number;
}

/** How long the route is, spawn to Fader (m), along the bosses it has. */
export function routeLength(r: RouteResult): number {
  let x = 0, z = 0, length = 0;
  for (let i = 0; i < r.route.length; i += 2) {
    const [x2, z2] = [r.route[i], r.route[i + 1]];
    if (x2 === null || z2 === null) continue;
    length += Math.hypot(x2 - x, z2 - z);
    [x, z] = [x2, z2];
  }
  return length;
}

// ── Messages between the page's scanners and seedFinderWorker.ts ──────────────────

export type SeedFinderRequest =
  | { type: 'screen'; job: number; names: string[]; corridor: Corridor }
  | { type: 'exact'; job: number; name: string }
  /** Seeds start..start+count of the prefix: those that score at least minScore, the best `keep` of them. */
  | { type: 'centers'; job: number; spec: CenterSpec; prefix: string; start: number; count: number; minScore: number; keep: number }
  /** One seed's similarity, and its altars and camps if `bosses`. */
  | { type: 'compare'; job: number; spec: CenterSpec; name: string; bosses: boolean }
  /** Of seeds start..start+count of the prefix, score the most promising, giving up under minScore. */
  | { type: 'route'; job: number; prefix: string; start: number; count: number; minScore: number }
  /** One seed's full route score. */
  | { type: 'routeScore'; job: number; name: string }
  /** A picture of part of a seed's world. */
  | { type: 'picture'; job: number; name: string; x: number; z: number; halfWidth: number; size: number };

export type SeedFinderMessage =
  /** Each seed's estimated chance per boss (BOSSES order) of an altar in the corridor. */
  | { type: 'screened'; job: number; results: { name: string; chance: number[] }[]; ms: number }
  /** Every boss altar and trader camp the game places for the seed. */
  | { type: 'exact'; job: number; name: string; altars: Altar[]; ms: number }
  /** `near`: seeds within the distance, whatever they scored. `reference`: the reference seed's hash. */
  | { type: 'centers'; job: number; near: number; reference: number; hits: CenterHit[]; ms: number }
  | { type: 'compared'; job: number; name: string; score: number; distance: number; altars: Altar[]; ms: number }
  /** `near`: seeds on good terrain, of which `name` was scored; no result if there were none. */
  | { type: 'routed'; job: number; name: string; near: number; result: RouteResult | null; ms: number }
  /** `position`: the seed's world center on the master map. */
  | { type: 'picture'; job: number; pixels: Uint8ClampedArray; position: [number, number] }
  | { type: 'error'; job: number; message: string };
