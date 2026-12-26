/// <reference lib="webworker" />
// The seed finder's worker (several run at once, driven by seedScanner.ts): the
// boss pass of seedgen's BossScan through the WebAssembly worldgen. 'screen' is
// the quick biome estimate for a batch of seeds (tens of ms each), 'exact' the
// game's boss placement for one seed (~10 s), with the traders' camps.
// For similar world centers (centerScanner.ts; seedgen's CenterScan): 'centers'
// goes through seeds in bulk (~100 million a second), 'compare' checks one closely
// (~1 s), and 'picture' draws a world center for the page (worldPictures.ts).
// For the best boss routes (routeScanner.ts; seedgen's RouteScan): 'route' finds and
// scores a chunk's most promising seed, 'routeScore' scores one given.

import { loadWorldgenExports } from './wasmRuntime';
import {
  BOSSES, ROUTE_PARTS, ROUTE_PHASES, centerKey, seedName,
  type Altar, type CenterSpec, type RouteResult, type SeedFinderMessage, type SeedFinderRequest,
} from './seedFinder';

declare const self: DedicatedWorkerGlobalScope;

interface Exports {
  SeedHash(seedName: string): number;
  ScanBosses(): string;
  ScanScreen(seedName: string, halfWidthCenter: number, halfWidthEdge: number, halfWidthPolar: number): number[];
  ScanExact(seedName: string): string;
  CenterStart(seedName: string, pinX: number, pinZ: number, radius: number): void;
  CenterFind(prefix: string, start: number, count: number, maxDistance: number, minScore: number): string;
  CenterCompare(seedName: string): number[];
  CenterPosition(seedName: string): number[];
  RouteParts(): string;
  RouteHunt(prefix: string, start: number, count: number, atLeast: number): string;
  RouteScore(seedName: string): string;
  CenterPicture(seedName: string, x: number, z: number, halfWidth: number, size: number): { slice(): Uint8Array; dispose(): void };
}

let checked: Promise<Exports> | null = null;

/** The runtime, after checking it reports bosses and route parts in the order the page expects. */
function exports(): Promise<Exports> {
  checked ??= loadWorldgenExports<Exports>().then(ex => {
    const theirs = ex.ScanBosses(), ours = BOSSES.map(b => b.prefab).join(',');
    if (theirs !== ours) throw new Error(`worldgen boss list differs (${theirs}): rebuild with scripts/build_worldgen_wasm.sh`);
    const parts = `${ROUTE_PARTS.map(p => `${p.key}:${p.max}`).join(',')};${ROUTE_PHASES.join(',')}`;
    if (ex.RouteParts() !== parts) throw new Error(`worldgen route score differs (${ex.RouteParts()}): rebuild with scripts/build_worldgen_wasm.sh`);
    return ex;
  });
  return checked;
}

/** What the runtime's CenterScan compares with now. */
let centerNow = '';
function compareWith(ex: Exports, spec: CenterSpec) {
  const key = centerKey(spec);
  if (key === centerNow) return;
  ex.CenterStart(spec.seed, spec.x, spec.z, spec.radius);
  centerNow = key;
}

function exactAltars(ex: Exports, name: string): Altar[] {
  const raw = ex.ScanExact(name);
  return raw ? raw.split(';').map(s => { const [p, x, z] = s.split(','); return [p, +x, +z]; }) : [];
}

function post(msg: SeedFinderMessage) { self.postMessage(msg); }

async function run(req: SeedFinderRequest) {
  const ex = await exports();
  if (req.type === 'centers' || req.type === 'compare') compareWith(ex, req.spec);   // not timed: once per worker
  const t = performance.now();
  if (req.type === 'screen') {
    const results = req.names.map(name => ({ name, chance: Array.from(ex.ScanScreen(name, req.corridor.center, req.corridor.edge, req.corridor.polar)) }));
    post({ type: 'screened', job: req.job, results, ms: performance.now() - t });
  } else if (req.type === 'exact') {
    const altars = exactAltars(ex, req.name);
    post({ type: 'exact', job: req.job, name: req.name, altars, ms: performance.now() - t });
  } else if (req.type === 'centers') {
    const [near, ...rows] = ex.CenterFind(req.prefix, req.start, req.count, req.spec.distance, req.minScore).split(';');
    const ms = performance.now() - t;
    const hits = rows.map(r => r.split(',').map(Number)).sort((a, b) => b[2] - a[2]).slice(0, req.keep)
      .map(([n, hash, score]) => ({ name: seedName(req.prefix, n), hash, score }));
    post({ type: 'centers', job: req.job, near: +near, reference: ex.SeedHash(req.spec.seed), hits, ms });
  } else if (req.type === 'compare') {
    const [score, distance] = ex.CenterCompare(req.name);
    const altars = req.bosses ? exactAltars(ex, req.name) : [];
    post({ type: 'compared', job: req.job, name: req.name, score, distance, altars, ms: performance.now() - t });
  } else if (req.type === 'route' || req.type === 'routeScore') {
    const raw = req.type === 'route' ? ex.RouteHunt(req.prefix, req.start, req.count, req.minScore) : ex.RouteScore(req.name);
    const { n = 0, near = 0, ...result } = raw ? JSON.parse(raw) as RouteResult & { n: number; near: number } : {};
    const name = req.type === 'route' ? seedName(req.prefix, n) : req.name;
    post({ type: 'routed', job: req.job, name, near, result: raw ? result as RouteResult : null, ms: performance.now() - t });
  } else {
    const view = ex.CenterPicture(req.name, req.x, req.z, req.halfWidth, req.size);
    const pixels = new Uint8ClampedArray(view.slice().buffer);
    view.dispose();
    const [x, z] = ex.CenterPosition(req.name);
    self.postMessage({ type: 'picture', job: req.job, pixels, position: [x, z] } satisfies SeedFinderMessage, [pixels.buffer]);
  }
}

self.onmessage = (e: MessageEvent<SeedFinderRequest>) => {
  run(e.data).catch(err => post({ type: 'error', job: e.data.job, message: err instanceof Error ? err.message : String(err) }));
};
