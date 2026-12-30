// Bounded regression for pooled reader lifetime. No authentication or writes.
const fs = require('node:fs');
const output = process.argv[2];
if (!output) throw Error('Specify an external result path.');
(async () => {
  const samples = [];
  for (let i = 0; i < 5; i++) {
    const started = performance.now();
    const response = await fetch('http://localhost:5000/api/analytics/trove/browse', { signal: AbortSignal.timeout(45000) });
    const body = await response.json();
    samples.push({ status: response.status, elapsedMs: performance.now() - started, jsonObject: body !== null && typeof body === 'object' });
  }
  const result = { measuredUtc: new Date().toISOString(), samples, passed: samples.every(s => s.status === 200 && s.jsonObject) };
  fs.writeFileSync(output, JSON.stringify(result, null, 2));
  console.log(JSON.stringify({ samples: samples.length, passed: result.passed, statuses: samples.map(s => s.status) }));
  if (!result.passed) process.exitCode = 1;
})().catch(error => { console.log(JSON.stringify({ passed: false, category: error.name })); process.exitCode = 1; });
