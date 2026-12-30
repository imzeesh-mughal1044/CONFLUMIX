const fs = require('node:fs');
const assert = require('node:assert/strict');
const output = process.argv[2];
if (!output) throw Error('Specify an external JSON report path.');
const results = [];
async function probe(label, url, options, accept) {
  const r = await fetch(url, { ...options, signal: AbortSignal.timeout(30000) });
  await r.arrayBuffer();
  const headers = Object.fromEntries(['cache-control', 'x-content-type-options', 'x-frame-options', 'access-control-allow-origin', 'retry-after'].map(k => [k, r.headers.get(k)]));
  const passed = accept(r.status, headers);
  results.push({ label, status: r.status, headers, passed });
  assert.ok(passed, label);
}
(async () => {
  await probe('API liveness headers', 'http://localhost:5000/health', {}, (s, h) => s === 200 && h['x-content-type-options'] === 'nosniff' && h['cache-control'].includes('no-store'));
  await probe('Database readiness', 'http://localhost:5000/health/db', {}, s => s === 200);
  await probe('Anonymous auth boundary', 'http://localhost:5000/api/auth/me', {}, (s, h) => s === 401 && h['cache-control'].includes('no-store'));
  await probe('Malformed bearer rejection', 'http://localhost:5000/api/auth/me', { headers: { Authorization: 'Bearer invalid-local-functional-probe' } }, s => s === 401);
  await probe('Unapproved CORS origin', 'http://localhost:5000/api/auth/me', { method: 'OPTIONS', headers: { Origin: 'https://unapproved.example.invalid', 'Access-Control-Request-Method': 'GET', 'Access-Control-Request-Headers': 'authorization' } }, (_, h) => !h['access-control-allow-origin']);
  await probe('Approved localhost CORS origin', 'http://localhost:5000/api/auth/me', { method: 'OPTIONS', headers: { Origin: 'http://localhost:3000', 'Access-Control-Request-Method': 'GET', 'Access-Control-Request-Headers': 'authorization' } }, (_, h) => h['access-control-allow-origin'] === 'http://localhost:3000');
  await probe('Public bounded discovery', 'http://localhost:5000/api/trove/discovery?pageSize=1', {}, s => s === 200);
  await probe('Invalid location limit rejected', 'http://localhost:5000/api/v1/locations/regions?limit=9999', {}, s => s === 400);
  await probe('Unsupported public method rejected', 'http://localhost:5000/api/trove/products', { method: 'DELETE' }, s => s === 405);
  // Signature rejection occurs before provider verification or persistence.
  await probe('Invalid webhook cannot enter processing', 'http://localhost:5000/api/payments/safepay/webhook', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-SFPY-SIGNATURE': 'invalid-local-functional-probe' }, body: '{"token":"isolated-no-write-probe"}' }, s => s === 401 || s === 503);
  await probe('Python health remains public', 'http://localhost:8000/health', {}, (s, h) => s === 200 && h['x-content-type-options'] === 'nosniff');
  await probe('Python schema requires server key', 'http://localhost:8000/openapi.json', {}, s => s === 401);
})().catch(error => { results.push({ failure: error.name }); process.exitCode = 1; }).finally(() => {
  fs.writeFileSync(output, JSON.stringify(results, null, 2));
  console.log(JSON.stringify({ checks: results.filter(r => r.label).length, failed: results.filter(r => r.passed === false || r.failure).length }));
});
