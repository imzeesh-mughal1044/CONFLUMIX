// Public reference reads only. Run serially after other benchmark workloads stop.
const fs = require('node:fs');
const Module = require('node:module');
const path = require('node:path');
const ts = require('../apps/web/node_modules/typescript');
const { performance } = require('node:perf_hooks');
const filename = path.resolve('apps/web/src/lib/public-location-cache.ts');
const loaded = new Module(filename, module); loaded.filename = filename;
loaded._compile(ts.transpileModule(fs.readFileSync(filename, 'utf8'), { compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 } }).outputText, filename);
const { PublicLocationCache } = loaded.exports;
const output = process.argv[2];
if (!output) throw Error('Specify an external output JSON path.');
function summary(values) {
  const sorted = [...values].sort((a, b) => a - b);
  return { n: sorted.length, min: sorted[0], median: sorted.length % 2 ? sorted[(sorted.length - 1) / 2] : (sorted[sorted.length / 2 - 1] + sorted[sorted.length / 2]) / 2, p95: sorted[Math.ceil(sorted.length * .95) - 1], max: sorted.at(-1) };
}
(async () => {
  let networkReads = 0;
  async function fetchReference() {
    networkReads++;
    const r = await fetch('http://localhost:5000/api/v1/locations/regions?limit=30', { signal: AbortSignal.timeout(30000) });
    if (!r.ok) throw Error(`Reference read returned HTTP ${r.status}`);
    return r.json();
  }
  const baseline = [];
  for (let i = 0; i < 5; i++) { const start = performance.now(); await fetchReference(); baseline.push(performance.now() - start); }
  const beforeReads = networkReads;
  const cache = new PublicLocationCache();
  const start = performance.now(); await cache.read('public-regions', fetchReference); const coldMs = performance.now() - start;
  const warm = [];
  for (let i = 0; i < 5; i++) { const start = performance.now(); await cache.read('public-regions', fetchReference); warm.push(performance.now() - start); }
  const result = { measuredUtc: new Date().toISOString(), methodology: 'Five serial uncached public reference reads, one cache fill, five warm in-memory reads. Not a page-load or backend-query improvement claim.',
    baseline: summary(baseline), baselineNetworkReads: beforeReads, cacheFillMs: coldMs, warm: summary(warm), cachedPhaseNetworkReads: networkReads - beforeReads };
  fs.writeFileSync(output, JSON.stringify(result, null, 2)); console.log(JSON.stringify(result));
})().catch(e => { console.error(e.message); process.exitCode = 1; });
