// The seed finder's similar-center search (CenterScan) through the WebAssembly
// build, timed on one thread as a browser worker runs it.
//
//   dotnet publish seedgen/Vh.WorldGen.Wasm -c Release
//   node seedgen/Vh.WorldGen.Wasm/center-time.mjs [ReferenceSeed]
import { existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const dotnetJs = join(here, 'bin', 'Release', 'net9.0', 'publish', 'wwwroot', '_framework', 'dotnet.js');
if (!existsSync(dotnetJs)) { console.error('publish first: dotnet publish seedgen/Vh.WorldGen.Wasm -c Release'); process.exit(2); }
const reference = process.argv[2] ?? 'JVModsFun';

const { dotnet } = await import(pathToFileURL(dotnetJs).href);
const runtime = await dotnet.create();
const ex = (await runtime.getAssemblyExports('Vh.WorldGen.Wasm.dll')).Vh.WorldGen.Wasm.Exports;
const time = f => { const t = performance.now(); const r = f(); return [performance.now() - t, r]; };

console.log(`${reference} is at ${ex.CenterPosition(reference).join(', ')} on the master map`);
console.log(`start ${time(() => ex.CenterStart(reference, 0, 0, 1500))[0].toFixed(0)} ms`);
const [selfMs, self] = time(() => ex.CenterCompare(reference));
console.log(`compare with itself: ${self[0]} in ${selfMs.toFixed(0)} ms`);
const count = 200_000_000;
for (const [distance, minScore] of [[0, 0], [50, 0], [50, 0.9], [100, 0.9]]) {
  const [ms, raw] = time(() => ex.CenterFind('fun', 0, count, distance, minScore));
  const [near, ...hits] = raw.split(';');
  console.log(`within ${distance} m, from ${minScore}: ${(count / ms / 1000).toFixed(0)} M seeds/s, ${near} near, ${hits.length} hits`);
}
console.log(`world picture, 512 px: ${time(() => ex.CenterPicture(reference, 0, 0, 10500, 512).dispose())[0].toFixed(0)} ms`);
console.log(`center picture, 256 px: ${time(() => ex.CenterPicture(reference, 0, 0, 1500, 256).dispose())[0].toFixed(0)} ms`);
process.exit(0);
