/* Bounded, read-only laboratory measurements. Never exports browser sessions. */
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const { performance } = require('node:perf_hooks');
const { chromium } = require('../tmp/intelligence-testing/node_modules/playwright');

const args = Object.fromEntries(process.argv.slice(2).map(a => {
  const [key, ...value] = a.replace(/^--/, '').split('=');
  return [key, value.length ? value.join('=') : true];
}));
const base = args.base || 'http://localhost:3000';
const output = args.output;
if (!output) throw new Error('Specify --output=<external verification directory>.');
fs.mkdirSync(output, { recursive: true });
const report = {
  measuredUtc: new Date().toISOString(), base,
  environment: { node: process.version, platform: process.platform, cpus: os.cpus().length, memoryGiB: +(os.totalmem() / 2 ** 30).toFixed(1) },
  methodology: 'Serial navigation; fresh context for cold browser cache, same context reload for warm. LCP/CLS are lab observations, not field CWV. No business writes. No credentials, headers or response bodies saved.',
  pages: [], api: [], failures: [],
};
const save = () => fs.writeFileSync(path.join(output, 'measurements.json'), JSON.stringify(report, null, 2));
function stats(values) {
  if (!values.length) return null;
  const a = [...values].sort((x, y) => x - y);
  return { n: a.length, min: a[0], median: a.length % 2 ? a[(a.length - 1) / 2] : (a[a.length / 2 - 1] + a[a.length / 2]) / 2, p95: a[Math.ceil(a.length * .95) - 1], max: a.at(-1) };
}
async function prepare(context) {
  // Browsing must not manufacture prospective engagement or notification reads.
  await context.route('**/api/intelligence/engagement/config', r => r.fulfill({ json: { enabled: false } }));
  await context.route('**/api/reuse/listings/*/view', r => r.fulfill({ status: 204 }));
  await context.route('**/api/notifications/**', r => ['GET', 'OPTIONS'].includes(r.request().method()) ? r.continue() : r.fulfill({ status: 204 }));
  await context.addInitScript(() => {
    window.__lab = { lcp: null, cls: 0, longTasks: 0, longTaskBlockingMs: 0 };
    for (const [type, accept] of [
      ['largest-contentful-paint', e => { window.__lab.lcp = e.startTime; }],
      ['layout-shift', e => { if (!e.hadRecentInput) window.__lab.cls += e.value; }],
      ['longtask', e => { window.__lab.longTasks++; window.__lab.longTaskBlockingMs += Math.max(0, e.duration - 50); }],
    ]) {
      try { new PerformanceObserver(list => list.getEntries().forEach(accept)).observe({ type, buffered: true }); } catch { /* unsupported browser metric stays unavailable */ }
    }
  });
}
async function measure(page, route, role, pass) {
  const responses = [], jsErrors = [];
  const response = r => { if (new URL(r.url()).pathname.startsWith('/api/')) responses.push({ path: new URL(r.url()).pathname, status: r.status() }); };
  const error = () => jsErrors.push('Browser runtime error (details excluded to avoid private content).');
  page.on('response', response); page.on('pageerror', error);
  const started = performance.now();
  const cdp = await page.context().newCDPSession(page);
  await cdp.send('Performance.enable');
  await cdp.send('Network.enable');
  const network = new Map();
  cdp.on('Network.responseReceived', event => network.set(event.requestId, { type: event.type, encodedBytes: 0, status: event.response.status }));
  cdp.on('Network.loadingFinished', event => { const item = network.get(event.requestId); if (item) item.encodedBytes = event.encodedDataLength; });
  const beforeMetrics = Object.fromEntries((await cdp.send('Performance.getMetrics')).metrics.map(item => [item.name,item.value]));
  try {
    const navigation = await page.goto(base + route, { waitUntil: 'load', timeout: 120000 });
    await page.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => {});
    let usableMs = null;
    try {
      await page.waitForFunction(() => document.querySelector('h1') && !document.querySelector('.page-loading-state') && document.querySelector('main a[href],main button:not(:disabled),main input:not(:disabled)'), undefined, {timeout:30000});
      usableMs = await page.evaluate(() => performance.now());
    } catch { /* Missing primary content is recorded, never converted to zero. */ }
    await page.evaluate(() => { window.__keyPaint = null; document.addEventListener('keydown', () => { const start=performance.now(); requestAnimationFrame(()=>requestAnimationFrame(()=>{window.__keyPaint=performance.now()-start;})); }, {once:true}); });
    await page.keyboard.press('Shift');
    await page.waitForFunction(()=>window.__keyPaint!==null,undefined,{timeout:3000}).catch(()=>{});
    const keyToTwoFramesMs = await page.evaluate(()=>window.__keyPaint);
    const metrics = Object.fromEntries((await cdp.send('Performance.getMetrics')).metrics.map(item => [item.name,item.value]));
    const entry = await page.evaluate(() => {
      const n = performance.getEntriesByType('navigation')[0];
      const resources = performance.getEntriesByType('resource');
      return {
        ttfbMs: n.responseStart - n.requestStart, navigationMs: n.loadEventEnd,
        fcpMs: performance.getEntriesByName('first-contentful-paint')[0]?.startTime ?? null,
        ...window.__lab, requestCount: resources.length + 1,
        transferBytesObserved: resources.reduce((s, r) => s + r.transferSize, n.transferSize),
        jsBytesObserved: resources.filter(r => r.initiatorType === 'script').reduce((s, r) => s + r.transferSize, 0),
        imageBytesObserved: resources.filter(r => r.initiatorType === 'img').reduce((s, r) => s + r.transferSize, 0),
        overflow: document.documentElement.scrollWidth > innerWidth,
        contentState: /\bLoading(?:…|\.\.\.)/.test(document.body.innerText) ? 'loading-visible' : 'inspect-screenshot',
      };
    });
    const transfers=[...network.values()];
    report.pages.push({ role, route, actualPathname: new URL(page.url()).pathname, pass, status: navigation?.status(), totalObservedMs: performance.now() - started, ...entry,
      usabilityObservedMs: usableMs, usabilityDefinition:'Upper-bound observation after load/network idle: h1, primary main control and no page-level skeleton; not a user study.',
      keyToTwoFramesMs, interactionDefinition:'Synthetic Shift key to two animation frames; laboratory responsiveness proxy, not field INP.',
      rendererHeapBytes:metrics.JSHeapUsedSize, rendererTaskCpuSeconds:metrics.TaskDuration-beforeMetrics.TaskDuration,
      cdpRequests:transfers.length, cdpJavaScriptBytes:transfers.filter(item=>item.type==='Script').reduce((sum,item)=>sum+item.encodedBytes,0),
      cdpImageBytes:transfers.filter(item=>item.type==='Image').reduce((sum,item)=>sum+item.encodedBytes,0),
      responses, runtimeErrorCount: jsErrors.length });
    if (pass === 'cold-browser-cache') {
      for (const width of [1920, 1440, 1024, 768, 390]) {
        await page.setViewportSize({ width, height: 1000 });
        await page.screenshot({ path: path.join(output, `${role}-${route.replace(/[^a-z0-9]/gi, '_') || 'home'}-${width}.png`), fullPage: true });
      }
      await page.setViewportSize({ width: 1440, height: 1000 });
    }
  } catch (e) {
    report.failures.push({ role, route, pass, category: e.name, timeout: /timeout/i.test(e.message) });
  } finally { await cdp.detach(); page.off('response', response); page.off('pageerror', error); save(); }
}
async function main() {
  if (!args['api-only']) {
    const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
    try {
      if (!args['auth-only']) {
        const routes = args.routes ? args.routes.split(',') : ['/', '/new-products/browse', '/reuse/browse', '/tasks', '/donations', '/donations/resources', '/search', '/auth/register', '/auth/login'];
        for (const route of routes) {
          const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
          await prepare(context); const page = await context.newPage();
          for (const pass of ['cold-browser-cache', 'warm-browser-cache']) await measure(page, route, 'anonymous', pass);
          await context.close(); console.log(`Measured public ${route}`);
        }
      }
      if (args.auth || args['auth-only']) {
        // Existing approved credential readers consume secrets privately in memory.
        const { login } = require('../tests/frontend/relay-resale-browser.cjs');
        for (const [role, routes] of [
          ['community', ['/account/profile', '/dashboard/new-products', '/dashboard/new-products/analytics', '/account/reuse/listings/analytics', '/dashboard/tasks/publisher/analytics', '/dashboard/tasks/solver/analytics']],
          ['professional', ['/dashboard/reuse', '/dashboard/reuse/analytics']],
          ['haven', ['/dashboard/donations', '/dashboard/donations/analytics']],
        ]) {
          if (args.role && args.role !== role) continue;
          const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
          await prepare(context); const page = await context.newPage();
          try {
            await login(page, role, routes[0], base);
            for (const route of (args['auth-routes'] && args.role ? args['auth-routes'].split(',') : routes)) {
              for (const pass of ['cold-browser-cache', 'warm-browser-cache']) {
                if (args['interval-ms']) await new Promise(resolve=>setTimeout(resolve,Math.min(60000,Number(args['interval-ms']))));
                await measure(page, route, role, pass);
              }
            }
          } catch (e) {
            report.failures.push({ role, phase: 'sign-in', category: e.name, timeout: /timeout/i.test(e.message), pathname: new URL(page.url()).pathname });
            await page.screenshot({ path: path.join(output, `${role}-sign-in-failure.png`), fullPage: true }).catch(() => {});
            save();
          }
          await context.close(); console.log(`Measured existing ${role} account`);
        }
      }
    } finally { await browser.close(); }
  }
  for (const route of ['/health', '/health/db', '/api/trove/products', '/api/reuse/listings', '/api/auth/me']) {
    const samples = [];
    for (let i = 0; i < 5; i++) {
      const start = performance.now();
      try {
        const r = await fetch('http://localhost:5000' + route, { signal: AbortSignal.timeout(45000) });
        await r.arrayBuffer(); samples.push({ ms: performance.now() - start, status: r.status });
      } catch (e) { samples.push({ error: e.name, ms: performance.now() - start }); }
    }
    report.api.push({ route, samples, latency: stats(samples.filter(s => !s.error).map(s => s.ms)) }); save();
  }
  console.log(JSON.stringify({ pages: report.pages.length, failures: report.failures.length, apiGroups: report.api.length }));
}
main().catch(e => { report.failures.push({ phase: 'harness', category: e.name }); save(); console.error('Measurement harness failed; sanitized report saved.'); process.exitCode = 1; });
