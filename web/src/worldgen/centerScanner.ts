// Drives the seed finder's workers (seedFinderWorker.ts) in a search for similar
// world centers: bulk scans of the prefix's seeds, each keeping the best quick
// scores so far, then a close check of those, best first (rivers included, and the
// game's boss placement when the boss filter is on; its altars must be in the corridor).

import {
  BOSSES, SEED_ALPHABET, inCorridor, seedSpace,
  type CenterHit, type CenterMatch, type CenterSpec, type Corridor, type SeedFinderMessage, type SeedFinderRequest, centerKey,
} from './seedFinder';
import type { Candidate } from './seedScanner';

export interface CenterSettings {
  prefix: string;
  spec: CenterSpec;
  /** Also require every boss to have an altar in the corridor. */
  bosses: boolean;
  corridor: Corridor;
  workers: number;
}

/** Where a search stands, to pick it up again later. */
export interface CenterProgress {
  next: number;
  /** The best quick scores so far, highest first: a seed must beat the last to be checked. */
  best: number[];
  /** Seeds waiting for the close check, best first. */
  queue: CenterHit[];
  /** Hashes of seeds already checked: many names share a hash, and so a world. */
  checked: number[];
}

export interface CenterStats {
  /** Seeds hashed (the position in the prefix). */
  scanned: number;
  /** Of those, centered within the distance of the pin. */
  near: number;
  checked: number;
  /** Checked seeds without an altar of every boss in the corridor. */
  bossRejected: number;
  /** Per boss (BOSSES order), as in ScanStats. */
  missing: number[];
  elapsedMs: number;
}

/** A run's live figures. */
export interface CenterRates { scanRate: number; checkMs: number; checking: number; queued: number; scanDone: boolean }

export const newCenterProgress = (): CenterProgress => ({ next: 0, best: [], queue: [], checked: [] });
export const newCenterStats = (): CenterStats =>
  ({ scanned: 0, near: 0, checked: 0, bossRejected: 0, missing: BOSSES.map(() => 0), elapsedMs: 0 });

/** Names past this many are nearly all worlds seen before: there are only 2^32 (4.3 billion). */
const MAX_SCAN = SEED_ALPHABET.length ** 7;
export const centerSpace = (prefix: string) => Math.min(seedSpace(prefix), MAX_SCAN);

/** How many of the best seeds get the close check; most fail the boss filter, so more go in. */
export const KEEP = 200, KEEP_BOSSES = 400;

const FIRST_BATCH = 36 ** 4;
const BATCH_MS = 500;
const RATE_WINDOW_MS = 10_000;

type Job = { kind: 'scan'; start: number; count: number } | { kind: 'check'; hit: CenterHit };

export class CenterScanner {
  private readonly workers: Worker[] = [];
  private readonly idle = new Set<Worker>();
  private readonly jobs = new Map<number, Job>();
  private jobId = 0;
  private readonly space: number;
  private readonly keep: number;
  private next: number;
  private best: number[];
  private queue: CenterHit[];
  private readonly checked: Set<number>;
  private readonly stats: CenterStats;
  private readonly baseMs: number;
  private batch = FIRST_BATCH;
  private readonly scans: { t: number; count: number }[] = [];
  private checks = 0;
  private checkMs = 0;
  private started = 0;
  private timer: ReturnType<typeof setInterval> | undefined;
  private stopped = false;

  constructor(
    private readonly settings: CenterSettings,
    progress: CenterProgress,
    stats: CenterStats,
    private readonly on: {
      candidate(c: Candidate): void;
      stats(s: CenterStats, r: CenterRates): void;
      error(message: string): void;
      done(): void;
    },
  ) {
    this.space = centerSpace(settings.prefix);
    this.keep = settings.bosses ? KEEP_BOSSES : KEEP;
    this.next = progress.next;
    this.best = [...progress.best];
    this.queue = [...progress.queue];
    this.checked = new Set(progress.checked);
    this.stats = { ...stats, missing: [...stats.missing] };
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

  /** Stop every worker (work in progress is dropped) and say where to resume. */
  stop(): CenterProgress {
    const progress = this.progress();
    if (!this.stopped) {
      this.emit();
      this.stopped = true;
      this.workers.forEach(w => w.terminate());
      clearInterval(this.timer);
    }
    return progress;
  }

  /** Where to resume: in-flight scans are redone, in-flight checks go back on the queue. */
  progress(): CenterProgress {
    let next = this.next;
    const queue = [...this.queue];
    const checked = new Set(this.checked);
    for (const j of this.jobs.values()) {
      if (j.kind === 'scan') next = Math.min(next, j.start);
      else { queue.unshift(j.hit); checked.delete(j.hit.hash); }
    }
    return { next, best: this.best, queue: queue.sort((a, b) => b.score - a.score), checked: [...checked] };
  }

  /** What a seed must beat to be among the best. */
  private get floor() { return this.best.length < this.keep ? 0 : this.best[this.keep - 1]; }

  private dispatch(w: Worker) {
    if (this.stopped) return;
    const job = ++this.jobId;
    const scanDone = this.next >= this.space;
    // While there are seeds to scan, that comes first: what it finds decides what's worth
    // checking. Half the workers start on the best once there is a full list to pick from.
    const checking = [...this.jobs.values()].filter(j => j.kind === 'check').length;
    const mayCheck = scanDone || (this.best.length >= this.keep && checking < Math.floor(this.workers.length / 2));
    const hit = mayCheck ? this.queue.shift() : undefined;
    if (hit) {
      this.checked.add(hit.hash);
      this.jobs.set(job, { kind: 'check', hit });
      this.post(w, { type: 'compare', job, spec: this.settings.spec, name: hit.name, bosses: this.settings.bosses });
    } else if (!scanDone) {
      const start = this.next, count = Math.min(this.batch, this.space - start);
      this.next = start + count;
      this.jobs.set(job, { kind: 'scan', start, count });
      this.post(w, {
        type: 'centers', job, spec: this.settings.spec, prefix: this.settings.prefix, start, count, minScore: this.floor, keep: this.keep,
      });
    } else {
      this.idle.add(w);
      if (this.jobs.size === 0) { this.stop(); this.on.done(); }
    }
  }

  private post(w: Worker, req: SeedFinderRequest) { w.postMessage(req); }

  private received(w: Worker, m: SeedFinderMessage) {
    if (this.stopped) return;
    const job = this.jobs.get(m.job);
    this.jobs.delete(m.job);
    if (m.type === 'error') { this.fail(m.message); return; }
    if (m.type === 'centers' && job?.kind === 'scan') this.scanned(job.count, m);
    else if (m.type === 'compared' && job?.kind === 'check') this.compared(m);
    this.dispatch(w);
    for (const idle of [...this.idle]) {
      if (this.queue.length === 0) break;
      this.idle.delete(idle);
      this.dispatch(idle);
    }
  }

  private scanned(count: number, m: Extract<SeedFinderMessage, { type: 'centers' }>) {
    this.stats.near += m.near;
    this.scans.push({ t: performance.now(), count });
    this.batch = Math.round(Math.min(this.batch * 4, Math.max(FIRST_BATCH, count * BATCH_MS / Math.max(1, m.ms))));
    // Not the reference world itself, under this or another name.
    const queued = new Set([m.reference, ...this.queue.map(q => q.hash)]);
    for (const h of m.hits) {
      if (h.score <= this.floor || queued.has(h.hash) || this.checked.has(h.hash)) continue;
      queued.add(h.hash);
      this.queue.push(h);
      this.best.push(h.score);
    }
    this.best.sort((a, b) => b - a);
    this.best.length = Math.min(this.best.length, this.keep);
    this.queue = this.queue.filter(q => q.score >= this.floor).sort((a, b) => b.score - a.score);
  }

  private compared(m: Extract<SeedFinderMessage, { type: 'compared' }>) {
    this.stats.checked++;
    this.checks++;
    this.checkMs += m.ms;
    const { corridor, spec, bosses } = this.settings;
    if (bosses) {
      const missing = BOSSES.map(b => !m.altars.some(([p, x, z]) => p === b.prefab && inCorridor(corridor, x, z)));
      if (missing.some(Boolean)) {
        this.stats.bossRejected++;
        missing.forEach((miss, i) => { if (miss) this.stats.missing[i]++; });
        return;
      }
    }
    const center: CenterMatch = { key: centerKey(spec), score: m.score, distance: m.distance };
    this.on.candidate({ name: m.name, altars: m.altars, chance: 0, corridor, found: Date.now(), center });
  }

  private fail(message: string) {
    if (this.stopped) return;
    this.stop();
    this.on.error(message);
  }

  private emit() {
    const now = performance.now();
    while (this.scans.length && this.scans[0].t < now - RATE_WINDOW_MS) this.scans.shift();
    const window = Math.max(1, Math.min(RATE_WINDOW_MS, now - this.started)) / 1000;
    this.stats.scanned = this.progress().next;
    this.stats.elapsedMs = this.baseMs + now - this.started;
    this.on.stats({ ...this.stats, missing: [...this.stats.missing] }, {
      scanRate: this.scans.reduce((n, s) => n + s.count, 0) / window,
      checkMs: this.checks ? this.checkMs / this.checks : 0,
      checking: [...this.jobs.values()].filter(j => j.kind === 'check').length,
      queued: this.queue.length,
      scanDone: this.next >= this.space,
    });
  }
}
