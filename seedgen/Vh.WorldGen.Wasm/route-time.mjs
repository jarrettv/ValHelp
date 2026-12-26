// The seed finder's boss route search (RouteScan, RouteAtlas) through the WebAssembly
// build, on one thread as a browser worker runs it.
//
//   dotnet publish seedgen/Vh.WorldGen.Wasm -c Release
//   node seedgen/Vh.WorldGen.Wasm/route-time.mjs [minScore] [seconds] [seedToScore]
import { existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const dotnetJs = join(here, 'bin', 'Release', 'net9.0', 'publish', 'wwwroot', '_framework', 'dotnet.js');
if (!existsSync(dotnetJs)) { console.error('publish first: dotnet publish seedgen/Vh.WorldGen.Wasm -c Release'); process.exit(2); }
const minScore = +(process.argv[2] ?? 60), seconds = +(process.argv[3] ?? 40), seed = process.argv[4] ?? 'r43';

const { dotnet } = await import(pathToFileURL(dotnetJs).href);
const runtime = await dotnet.create();
const ex = (await runtime.getAssemblyExports('Vh.WorldGen.Wasm.dll')).Vh.WorldGen.Wasm.Exports;
const phases = ex.RouteParts().split(';')[1].split(',');

let t = performance.now();
console.log(`${seed}: ${ex.RouteScore(seed)}\n  in full: ${((performance.now() - t) / 1000).toFixed(1)} s`);
t = performance.now();
const dropped = phases.map(() => 0), found = [];
let scored = 0;
for (let start = 0; performance.now() - t < seconds * 1000; start += 4096) {
  const raw = ex.RouteHunt('fun', start, 4096, minScore);
  if (!raw) continue;
  const r = JSON.parse(raw);
  scored++;
  if (r.phase < phases.length) dropped[r.phase]++; else found.push(`${r.n}: ${r.score}`);
}
console.log(`from ${minScore}: ${scored} scored, ${((performance.now() - t) / scored).toFixed(0)} ms each; dropped at ` +
  phases.map((p, i) => `${p} ${dropped[i]}`).join(', ') + `; found ${found.join(', ') || 'none'}`);
process.exit(0);
