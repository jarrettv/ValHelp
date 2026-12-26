// Pictures of parts of worlds for the seed finder page, drawn by a worker of their
// own (so a running search doesn't hold them up) and kept for a while. The same
// worker scores a seed typed in by hand.

import type { RouteResult, SeedFinderMessage, SeedFinderRequest } from './seedFinder';

export interface WorldPicture {
  image: ImageData;
  /** The seed's world center on the master map. */
  position: [number, number];
}

export interface PictureSpec { name: string; x: number; z: number; halfWidth: number; size: number }

const KEEP_PICTURES = 60;
const cache = new Map<string, Promise<WorldPicture>>();
const waiting = new Map<number, { key?: string; resolve(m: SeedFinderMessage): boolean; reject(e: Error): void }>();
let worker: Worker | null = null;
let jobs = 0;

function fail(message: string) {
  worker?.terminate();
  worker = null;
  // Out of the cache now, not when the rejection lands: the page may ask again at once.
  for (const w of waiting.values()) { if (w.key) cache.delete(w.key); w.reject(new Error(message)); }
  waiting.clear();
}

function start(): Worker {
  const w = new Worker(new URL('./seedFinderWorker.ts', import.meta.url), { type: 'module' });
  w.onmessage = (e: MessageEvent<SeedFinderMessage>) => {
    const m = e.data, job = waiting.get(m.job);
    waiting.delete(m.job);
    if (!job) return;
    if (!job.resolve(m)) job.reject(new Error(m.type === 'error' ? m.message : 'Unexpected answer'));
  };
  w.onerror = e => fail(e.message || 'The world generator failed to load');
  return w;
}

/** Draw a square of a seed's world, north up (a second or so for a seed not drawn just before). */
export function worldPicture(p: PictureSpec): Promise<WorldPicture> {
  const key = JSON.stringify([p.name, p.x, p.z, p.halfWidth, p.size]);
  const kept = cache.get(key);
  if (kept) { cache.delete(key); cache.set(key, kept); return kept; }
  const made = new Promise<WorldPicture>((resolve, reject) => {
    const job = ++jobs;
    waiting.set(job, {
      key, reject,
      resolve: m => {
        if (m.type !== 'picture') return false;
        resolve({ image: new ImageData(m.pixels, p.size, p.size), position: m.position });
        return true;
      },
    });
    worker ??= start();
    worker.postMessage({ type: 'picture', job, ...p } satisfies SeedFinderRequest);
  });
  cache.set(key, made);
  made.catch(() => { if (cache.get(key) === made) cache.delete(key); });
  if (cache.size > KEEP_PICTURES) cache.delete(cache.keys().next().value!);
  return made;
}

/** A seed's full boss route score (a few seconds). */
export function scoreRoute(name: string): Promise<RouteResult> {
  return new Promise((resolve, reject) => {
    const job = ++jobs;
    waiting.set(job, {
      reject,
      resolve: m => {
        if (m.type !== 'routed' || !m.result) return false;
        resolve(m.result);
        return true;
      },
    });
    worker ??= start();
    worker.postMessage({ type: 'routeScore', job, name } satisfies SeedFinderRequest);
  });
}

/** Drop the worker, when the page closes. */
export function closePictures() { fail('closed'); }
