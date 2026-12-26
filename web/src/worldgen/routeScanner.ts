// Drives the seed finder's workers (seedFinderWorker.ts) in a search for the best
// boss routes: each job takes a chunk of the prefix's seeds, of which the worldgen
// (seedgen's RouteAtlas and RouteScan) picks the most promising by terrain and
// scores it phase by phase, giving up once the minimum score is out of reach.

import { ROUTE_PHASES, seedSpace, type RouteResult, type SeedFinderMessage, type SeedFinderRequest } from './seedFinder';
import type { Candidate } from './seedScanner';

export interface RouteSettings { prefix: string; minScore: number; workers: number }

/** Where a search stands: the next chunk's first seed, and chunks begun but not finished. */
export interface RouteProgress { next: number; pending: number[] }

export interface RouteStats {
  /** Seeds hashed. */
  scanned: number;
  /** Of those, on the atlas's best terrain. */
  near: number;
  /** Seeds scored, however far they got. */
  scored: number;
  /** Per phase (ROUTE_PHASES order): scored seeds dropped there. */
  dropped: number[];
  elapsedMs: number;
}

/** A run's live figures: seeds scored per second, and worker time for each. */
export interface RouteRates { scoreRate: number; scoreMs: number }

export const newRouteProgress = (): RouteProgress => ({ next: 0, pending: [] });
export const newRouteStats = (): RouteStats => ({ scanned: 0, near: 0, scored: 0, dropped: ROUTE_PHASES.map(() => 0), elapsedMs: 0 });

/** Seeds per job: about 20 are on good terrain. */
const CHUNK = 4096;
const RATE_WINDOW_MS = 30_000;

export class RouteScanner {
  private readonly workers: Worker[] = [];
  private readonly jobs = new Map<number, number>();
  private jobId = 0;
  private readonly space: number;
  private next: number;
  private readonly pending: number[];
  private readonly stats: RouteStats;
  private readonly baseMs: number;
  private readonly events: number[] = [];
  private done = 0;
  private doneMs = 0;
  private started = 0;
  private timer: ReturnType<typeof setInterval> | undefined;
  private stopped = false;

  constructor(
    private readonly settings: RouteSettings,
    progress: RouteProgress,
    stats: RouteStats,
    private readonly on: {
      candidate(c: Candidate): void;
      stats(s: RouteStats, r: RouteRates): void;
      error(message: string): void;
      done(): void;
    },
  ) {
    this.space = seedSpace(settings.prefix);
    this.next = progress.next;
    this.pending = [...progress.pending];
    this.stats = { ...stats, dropped: ROUTE_PHASES.map((_, i) => stats.dropped[i] ?? 0) };
    this.baseMs = stats.elapsedMs;
  }

  start() {
    this.started = performance.now();
    for (let i = 0; i < this.settings.workers; i++) {
      const w = new Worker(new URL('./seedFinderWorker.ts', import.meta.url), { type: 'module' });
      w.onmessage = (e: MessageEvent<SeedFinderMessage>) => this.received(w, e.data);
      w.onerror = e => this.fail(e.message || 'Worker failed (is /worldgen/ built? scripts/build_worldgen_wasm.sh)');
      this.workers.push(w);
      this.dispatch(w);
    }
    this.timer = setInterval(() => this.emit(), 500);
    this.emit();
  }

  /** Stop every worker; chunks in progress are done again on resuming. */
  stop() {
    if (this.stopped) return;
    this.emit();
    this.stopped = true;
    this.workers.forEach(w => w.terminate());
    clearInterval(this.timer);
  }

  progress(): RouteProgress { return { next: this.next, pending: [...this.jobs.values(), ...this.pending] }; }

  private dispatch(w: Worker) {
    if (this.stopped) return;
    let start = this.pending.shift();
    if (start === undefined) {
      if (this.next >= this.space) {
        if (this.jobs.size === 0) { this.stop(); this.on.done(); }
        return;
      }
      start = this.next;
      this.next = Math.min(this.space, start + CHUNK);
    }
    const job = ++this.jobId;
    this.jobs.set(job, start);
    w.postMessage({
      type: 'route', job, prefix: this.settings.prefix, start, count: this.count(start), minScore: this.settings.minScore,
    } satisfies SeedFinderRequest);
  }

  private count(start: number) { return Math.min(CHUNK, this.space - start); }

  private received(w: Worker, m: SeedFinderMessage) {
    if (this.stopped) return;
    const start = this.jobs.get(m.job);
    this.jobs.delete(m.job);
    if (m.type === 'error') { this.fail(m.message); return; }
    if (m.type === 'routed' && start !== undefined) {
      this.stats.scanned += this.count(start);
      if (m.result) this.scored(m.name, m.result, m.near, m.ms);
    }
    this.dispatch(w);
  }

  private scored(name: string, result: RouteResult, near: number, ms: number) {
    this.stats.near += near;
    this.stats.scored++;
    this.events.push(performance.now());
    this.done++;
    this.doneMs += ms;
    if (result.phase < ROUTE_PHASES.length) this.stats.dropped[result.phase]++;
    else this.on.candidate(routeCandidate(name, result));
  }

  private fail(message: string) {
    if (this.stopped) return;
    this.stop();
    this.on.error(message);
  }

  private emit() {
    const now = performance.now();
    while (this.events.length && this.events[0] < now - RATE_WINDOW_MS) this.events.shift();
    this.stats.elapsedMs = this.baseMs + now - this.started;
    this.on.stats({ ...this.stats, dropped: [...this.stats.dropped] }, {
      scoreRate: this.events.length / (Math.max(1000, Math.min(RATE_WINDOW_MS, now - this.started)) / 1000),
      scoreMs: this.done ? this.doneMs / this.done : 0,
    });
  }
}

export const routeCandidate = (name: string, route: RouteResult): Candidate =>
  ({ name, altars: [], chance: 0, corridor: { center: 0, edge: 0, polar: 0 }, found: Date.now(), route });
