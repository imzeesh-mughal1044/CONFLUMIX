/* Runtime-metadata protected routes only. Authorization must reject before
 * binding/handlers. No credentials, private data, valid IDs or provider writes. */
const fs = require('node:fs');
const [inventory, output] = process.argv.slice(2);
if (!inventory || !output) throw Error('Specify runtime inventory and external result path.');
const metadata = JSON.parse(fs.readFileSync(inventory, 'utf8'));
const results = [];
function instantiate(route) {
  return route.replace(/\{\*{0,2}([^}:?]+)(?::([^}?]+))?\??\}/g, (_, name, constraint) =>
    constraint?.includes('guid') ? '00000000-0000-0000-0000-000000000000' :
    constraint?.match(/int|long/) ? '1' : 'read-only-authorization-probe');
}
(async () => {
  const endpoints = metadata.endpoints.filter(endpoint => endpoint.authorization === 'required');
  if (!endpoints.length || endpoints.length > 550) throw Error('Review unexpected inventory/budget before probing.');
  for (const endpoint of endpoints) for (const method of endpoint.methods) {
    const start = performance.now();
    const multipart = endpoint.acceptedTypes?.includes('multipart/form-data');
    const options = {
      method, redirect: 'manual', signal: AbortSignal.timeout(15000),
      ...(multipart ? { body: new FormData() } : { headers: { 'Content-Type': 'application/json' },
        ...(!['GET', 'HEAD'].includes(method) ? { body: '{}' } : {}) }),
    };
    let response;
    let throttled = 0;
    for (let attempt = 0; attempt < 4; attempt++) {
      response = await fetch('http://localhost:5000' + instantiate(endpoint.route), { ...options, signal: AbortSignal.timeout(15000) });
      if (response.status !== 429) break;
      throttled++;
      const retry = Math.min(60, Math.max(1, Number(response.headers.get('retry-after')) || 60));
      await response.arrayBuffer();
      console.log(`Existing rate budget respected; pausing ${retry}s after ${results.length} checks.`);
      await new Promise(resolve => setTimeout(resolve, retry * 1000 + 200));
    }
    await response.arrayBuffer();
    results.push({ route: endpoint.route, method, status: response.status, milliseconds: performance.now() - start,
      passed: response.status === 401, throttled, noStore: /no-store/.test(response.headers.get('cache-control') || '') });
  }
})().catch(error => { results.push({ passed: false, category: error.name }); process.exitCode = 1; }).finally(() => {
  const failed = results.filter(result => !result.passed);
  fs.writeFileSync(output, JSON.stringify({ utc: new Date().toISOString(), metadataCount: metadata.count,
    scope: 'Anonymous rejection only; not proof of authenticated ownership or CRUD correctness.',
    tested: results.length, failures: failed.length, results }, null, 2));
  console.log(JSON.stringify({ tested: results.length, failures: failed.length }));
  if (failed.length) process.exitCode = 1;
});
