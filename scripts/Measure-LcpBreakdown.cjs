/* Public production-only laboratory. No route interception (it disables HTTP cache).
 * No credentials, headers, bodies, cookies, raw trace arguments or signed URLs saved. */
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { chromium } = require('../tmp/intelligence-testing/node_modules/playwright');
const options = Object.fromEntries(process.argv.slice(2).map(x => { const [k, ...v] = x.replace(/^--/, '').split('='); return [k, v.join('=')]; }));
const base = options.base || 'http://localhost:3100';
if (base !== 'http://localhost:3100' || !options.output) throw Error('Specify the isolated local production origin and external output.');
const samples = Number(options.samples || 5), settleMs = Number(options['settle-ms'] || 6000);
if (!Number.isInteger(samples) || samples < 1 || samples > 10 || settleMs < 3000 || settleMs > 20000) throw Error('Bound sample count/settling time.');
const routes = (options.routes || '/,/new-products/browse,/reuse/browse').split(',');
if (routes.some(x => !['/', '/new-products/browse', '/reuse/browse', '/tasks', '/donations'].includes(x))) throw Error('Public allowlist only.');
fs.mkdirSync(options.output, { recursive: true });
const report = { utc: new Date().toISOString(), conditions: { base, samples, settleMs, viewport: [1440, 1000], deviceScaleFactor: 1,
  browserCache: 'Fresh context for each cold sample; same-context normal navigation for warm. Playwright routing is deliberately NOT enabled.',
  authority: 'Public persisted API data; browser engagement/config/view writes suppressed in-memory only. No source/provider configuration change.',
  limitations: 'Local lab; no throttling; server/image cache state recorded, not reset. Fixed settling window may miss later paints. React-handler observation is a hydration proxy, not full hydration duration.' }, observations: [], failures: [] };
const save = () => fs.writeFileSync(path.join(options.output, 'measurements.json'), JSON.stringify(report, null, 2));
function safeUrl(value) {
  try {
    const url = new URL(value, base);
    if (url.protocol === 'data:') return { origin: 'embedded', path: 'data-image', bytes: value.length };
    const result = { origin: url.origin, path: url.pathname };
    if (url.pathname === '/_next/image') {
      const source = new URL(url.searchParams.get('url') || '', base);
      result.imageSource = source.pathname;
      result.width = url.searchParams.get('w'); result.quality = url.searchParams.get('q');
    }
    return result;
  } catch { return { path: 'unavailable' }; }
}
async function setup(context) {
  await context.addInitScript(() => {
    const originalFetch = window.fetch.bind(window);
    window.__nfLcp = { candidates: [], shifts: [], longTasks: [], eventDurations: [], csp: [], reactHandlerObservedAt: null, suppressedWrites: 0 };
    addEventListener('securitypolicyviolation',e=>window.__nfLcp.csp.push(e.effectiveDirective));
    try{new PerformanceObserver(list=>{for(const e of list.getEntries())if(e.interactionId)window.__nfLcp.eventDurations.push(e.duration);}).observe({type:'event',buffered:true,durationThreshold:16});}catch{}
    window.fetch = (input, init) => {
      const url = new URL(typeof input === 'string' || input instanceof URL ? input : input.url, location.origin);
      const method = (init?.method || (input instanceof Request ? input.method : 'GET')).toUpperCase();
      const local = ['localhost', '127.0.0.1'].includes(url.hostname);
      if (local && url.pathname === '/api/intelligence/engagement/config') return Promise.resolve(Response.json({ enabled: false }));
      if (local && method !== 'GET' && method !== 'OPTIONS' &&
          (/^\/api\/reuse\/listings\/[^/]+\/view$/.test(url.pathname) || url.pathname.startsWith('/api/notifications/') || url.pathname === '/api/intelligence/engagement/events')) {
        window.__nfLcp.suppressedWrites++; return Promise.resolve(new Response(null, { status: 204 }));
      }
      return originalFetch(input, init);
    };
    const selector = element => element ? element.tagName.toLowerCase() + [...element.classList].slice(0, 4).map(x => '.' + x).join('') : null;
    new PerformanceObserver(list => {
      for (const e of list.getEntries()) {
        const image = e.element instanceof HTMLImageElement ? e.element : null;
        window.__nfLcp.candidates.push({ startTime: e.startTime, renderTime: e.renderTime, loadTime: e.loadTime, size: e.size,
          selector: selector(e.element), url: e.url, image: image ? { loading: image.loading, fetchPriority: image.fetchPriority,
            currentSrc: image.currentSrc, width: image.width, height: image.height, naturalWidth: image.naturalWidth, complete: image.complete } : null });
      }
    }).observe({ type: 'largest-contentful-paint', buffered: true });
    new PerformanceObserver(list => { for (const e of list.getEntries()) if (!e.hadRecentInput) window.__nfLcp.shifts.push(e.value); }).observe({ type: 'layout-shift', buffered: true });
    new PerformanceObserver(list => { for (const e of list.getEntries()) window.__nfLcp.longTasks.push({ start: e.startTime, duration: e.duration }); }).observe({ type: 'longtask', buffered: true });
    let frames = 0;
    const hydrated = () => {
      const control = document.querySelector('form input,button');
      if (control && Object.keys(control).some(k => k.startsWith('__reactProps$'))) window.__nfLcp.reactHandlerObservedAt = performance.now();
      else if (frames++ < 1200) requestAnimationFrame(hydrated);
    };
    requestAnimationFrame(hydrated);
  });
}
async function collect(page, route, sample, state) {
  const client = await page.context().newCDPSession(page);
  await client.send('Performance.enable'); await client.send('Network.enable');
  const network = new Map(), errors = [];
  client.on('Network.requestWillBeSent', e => network.set(e.requestId, { url: e.request.url, type: e.type, start: e.timestamp, initiator: e.initiator.type, priority: e.request.initialPriority }));
  client.on('Network.responseReceived', e => { const n = network.get(e.requestId); if (n) Object.assign(n, { status: e.response.status, timing: e.response.timing,
    mimeType: e.response.mimeType, cached: e.response.fromDiskCache || e.response.fromServiceWorker || n.cached,
    optimizerCache: e.response.headers['x-nextjs-cache'] || e.response.headers['X-Nextjs-Cache'] || null }); });
  client.on('Network.requestServedFromCache', e => { const n = network.get(e.requestId); if (n) n.cached = true; });
  client.on('Network.loadingFinished', e => { const n = network.get(e.requestId); if (n) Object.assign(n, { end: e.timestamp, bytes: e.encodedDataLength }); });
  page.on('pageerror', () => errors.push('Browser runtime error; message omitted'));
  const trace = sample === 0 && state === 'cold';
  if (trace) await client.send('Tracing.start', { categories: 'devtools.timeline,blink.user_timing,loading', transferMode: 'ReturnAsStream' });
  const begin = performance.now();
  const response = await page.goto(base + route, { waitUntil: 'load', timeout: 90000 });
  await page.waitForTimeout(settleMs);
  const data = await page.evaluate(() => {
    const nav = performance.getEntriesByType('navigation')[0], entries = performance.getEntriesByType('resource');
    const final = window.__nfLcp.candidates.at(-1);
    const resource = final?.url ? entries.find(e => e.name === final.url) : null;
    return { fcp:performance.getEntriesByType('paint').find(e=>e.name==='first-contentful-paint')?.startTime??null,
      loading:!!document.querySelector('main[aria-busy="true"],.page-loading-state')||[...document.querySelectorAll('[role="status"]')].some(e=>/Loading published marketplace records/.test(e.textContent)),
      navigation: { responseStart: nav.responseStart, requestStart: nav.requestStart, domInteractive: nav.domInteractive, domContentLoaded: nav.domContentLoadedEventEnd, load: nav.loadEventEnd },
      ...window.__nfLcp, lcpResource: resource ? { start: resource.startTime, requestStart: resource.requestStart, responseStart: resource.responseStart, end: resource.responseEnd,
        duration: resource.duration, transferBytes: resource.transferSize, decodedBytes: resource.decodedBodySize } : null,
      resources: entries.map(e => ({ name: e.name, start: e.startTime, end: e.responseEnd, duration: e.duration, type: e.initiatorType, renderBlockingStatus: e.renderBlockingStatus,
        transferBytes: e.transferSize, decodedBytes: e.decodedBodySize })),
      contentLinks: [...document.querySelectorAll('article h2 a,article h3 a')].map(a => new URL(a.href).pathname).sort(),
      images: [...document.images].filter(e => { const r=e.getBoundingClientRect();return r.top<innerHeight && r.bottom>0; }).map(e => ({ source:e.currentSrc,loading:e.loading,priority:e.fetchPriority,complete:e.complete })),
      overflow: document.documentElement.scrollWidth > innerWidth };
  });
  const metrics = Object.fromEntries((await client.send('Performance.getMetrics')).metrics.map(m => [m.name, m.value]));
  if (trace) {
    const complete = new Promise(resolve => client.once('Tracing.tracingComplete', resolve));
    await client.send('Tracing.end'); const { stream } = await complete;
    let chunks = [], bytes = 0;
    while (true) { const part = await client.send('IO.read', { handle: stream, size: 65536 }); bytes += Buffer.byteLength(part.data); if (bytes > 32 * 1024 * 1024) throw Error('Trace bound exceeded');chunks.push(part.data);if (part.eof) break; }
    await client.send('IO.close', { handle: stream });
    const events = JSON.parse(chunks.join('')).traceEvents.filter(e => typeof e.dur === 'number' && e.dur >= 1000).map(e => ({ name:e.name,phase:e.ph,startUs:e.ts,durationUs:e.dur,category:e.cat }));
    fs.writeFileSync(path.join(options.output, `trace-${route.replace(/[^a-z0-9]/gi,'_')}.json`), JSON.stringify({ redacted:true,events },null,2));
    chunks = null;
  }
  const last = data.candidates.at(-1), r = data.lcpResource;
  const breakdown = last ? { ttfb: data.navigation.responseStart,
    discoveryDelay: r ? Math.max(0, r.start - data.navigation.responseStart) : null,
    resourceDuration: r?.duration ?? null, renderDelay: r ? Math.max(0,last.startTime-r.end) : last.image ? null : Math.max(0,last.startTime-data.navigation.responseStart),
    unavailableReason: !r && last.image ? 'Embedded image: inspect the supplying API request; no separate resource timing.' : null } : null;
  const observed = { route,sample,state,http:response.status(),elapsed:performance.now()-begin,lcp:last?.startTime ?? null,breakdown,
    cls:data.shifts.reduce((a,b)=>a+b,0),fcp:data.fcp,longTasks:data.longTasks,
    fixedWindowBlockingProxyMs:data.longTasks.reduce((a,t)=>a+Math.max(0,t.duration-50),0),
    reactHandlerObservedAt:data.reactHandlerObservedAt,navigation:data.navigation,
    scriptSeconds:metrics.ScriptDuration,taskSeconds:metrics.TaskDuration,layoutSeconds:metrics.LayoutDuration,styleSeconds:metrics.RecalcStyleDuration,heapBytes:metrics.JSHeapUsedSize,
    candidates:data.candidates.map(x=>({...x,url:safeUrl(x.url || ''),image:x.image?{...x.image,currentSrc:safeUrl(x.image.currentSrc)}:null})),
    resources:data.resources.map(x=>({...x,name:safeUrl(x.name)})),images:data.images.map(x=>({...x,source:safeUrl(x.source)})),
    network:[...network.values()].map(({url,timing,...n})=>({...n,url:safeUrl(url),dnsMs:timing?timing.dnsEnd-timing.dnsStart:null,connectionMs:timing?timing.connectEnd-timing.connectStart:null,
      waitingMs:timing?timing.receiveHeadersStart-timing.sendEnd:null})),runtimeErrors:errors.length,overflow:data.overflow,
    contentFingerprint:crypto.createHash('sha256').update(JSON.stringify(data.contentLinks)).digest('hex'),contentLinks:data.contentLinks.length,
    contentReady:data.contentLinks.length>0&&!data.loading,cspDirectives:[...new Set(data.csp)] };
  if(!observed.contentReady)report.failures.push({route,sample,state,category:'Primary content incomplete in fixed observation window; early LCP is not a successful full-content result.'});
  report.observations.push(observed);save();
  if (sample===0 && state==='cold') await page.screenshot({path:path.join(options.output,`baseline-${route.replace(/[^a-z0-9]/gi,'_')}.png`)});
  const toggle=page.locator('button[aria-label="Open search"]');
  if(await toggle.count()){
    await toggle.click();await page.waitForTimeout(100);
    observed.interaction=await page.evaluate(()=>({maxEventDurationMs:Math.max(0,...window.__nfLcp.eventDurations),scope:'Single header-search-toggle laboratory interaction; not field INP. Sub-16ms events may be absent.'}));
    save();
  }
  await client.detach(); page.removeAllListeners('pageerror');
  console.log(JSON.stringify({ route,sample,state,lcp:observed.lcp,element:last?.selector,breakdown,errors:errors.length }));
}
(async()=>{
  const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
  try {
    for (const route of routes) for (let sample=0;sample<samples;sample++) {
      const context=await browser.newContext({viewport:{width:1440,height:1000},deviceScaleFactor:1});await setup(context);const page=await context.newPage();
      try { await collect(page,route,sample,'cold');await collect(page,route,sample,'warm'); }
      catch(error){report.failures.push({route,sample,category:error.name});save();}
      finally{await context.close();}
    }
  } finally{await browser.close();}
  save(); if(report.failures.length)process.exitCode=1;
})().catch(error=>{report.failures.push({category:error.name});save();console.log('Bounded LCP trace failed; sanitized evidence saved.');process.exitCode=1;});
