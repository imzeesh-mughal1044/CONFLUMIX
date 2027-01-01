// Read-only integrated browser acceptance. Reuses the approved DPAPI adapter.
// No storageState, cookies, tokens, response bodies or filled login captures.
const fs = require('node:fs');
const path = require('node:path');
const { chromium, login } = require('./relay-resale-browser.cjs');
const { readDemoCredential } = require('../local-demo-credentials.cjs');
const [output, origin = 'http://localhost:3100'] = process.argv.slice(2);
if (!output || !['http://localhost:3000', 'http://localhost:3100'].includes(origin)) throw Error('Specify an output directory and approved local origin.');
fs.mkdirSync(output, { recursive: true });
const report = { pages: [], security: [], blockedBusinessWrites: 0, runtimeErrorCategories: [] };
const requiredReads = {
  '/new-products/browse': ['/api/trove/discovery'],
  '/reuse/browse': ['/api/reuse/discovery'],
  '/account/profile': ['/api/account/profile'],
  '/dashboard/new-products/products': ['/api/seller/trove/products'],
  '/account/reuse/listings/analytics': ['/api/account/reuse/listings/intelligence'],
  '/dashboard/tasks/publisher/analytics': ['/api/tasks/analytics/intelligence'],
  '/dashboard/tasks/solver/analytics': ['/api/tasks/analytics/intelligence'],
  '/dashboard/reuse/analytics': ['/api/seller/reuse/listings/intelligence'],
  '/dashboard/donations': ['/api/haven/organization/needs', '/api/haven/matching'],
  '/dashboard/donations/analytics': ['/api/haven/intelligence'],
};
const save = () => fs.writeFileSync(path.join(output, 'results.json'), JSON.stringify(report, null, 2));
(async () => {
  const browser = await chromium.launch({ ...(process.env.CONFLUMIX_CHROME_PATH ? { executablePath: process.env.CONFLUMIX_CHROME_PATH } : { channel: 'chrome' }), headless: true });
  try {
    const cases = [
      [null, ['/', '/new-products/browse', '/reuse/browse', '/tasks', '/donations']],
      ['community', ['/account/profile', '/dashboard/new-products/products', '/account/reuse/listings/analytics', '/dashboard/tasks/publisher/analytics']],
      ['professional', ['/dashboard/reuse/analytics', '/dashboard/tasks/solver/analytics']],
      ['haven', ['/dashboard/donations', '/dashboard/donations/analytics']],
    ];
    for (const [role, routes] of cases) {
      const expectedEmail = role ? readDemoCredential(role).DEMO_EMAIL.toLowerCase() : null;
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, reducedMotion: 'reduce' });
      // Record every prevented write. GETs and provider sign-in remain genuine.
      await context.route('**/api/**', r => {
        if (['GET', 'HEAD', 'OPTIONS'].includes(r.request().method())) return r.continue();
        report.blockedBusinessWrites++;
        return r.fulfill({ status: 204 });
      });
      const page = await context.newPage();
      let activeRow;
      page.on('pageerror', e => { if (report.runtimeErrorCategories.length < 50) report.runtimeErrorCategories.push(e.name); });
      let identityVerified = !role;
      page.on('response', async response => {
        const pathname = new URL(response.url()).pathname;
        if (activeRow && pathname.startsWith('/api/') && activeRow.apiReads.length < 64 && response.request().method() === 'GET') {
          activeRow.apiReads.push({ path: pathname.replace(/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/gi, '{id}'), status: response.status() });
        }
        if (role && new URL(response.url()).pathname === '/api/auth/me' && response.status() === 200) {
          try { identityVerified ||= (await response.json()).email?.toLowerCase() === expectedEmail; } catch { /* missing identity evidence remains false */ }
        }
      });
      page.on('requestfailed', request => {
        if (activeRow && new URL(request.url()).pathname.startsWith('/api/')) activeRow.failedReadCount++;
      });
      let signedIn = !role;
      if (role) {
        try { await login(page, role, routes[0], origin); signedIn = true; }
        catch (e) { report.pages.push({ role, route: routes[0], passed: false, stage: 'sign-in', category: e.name }); save(); }
      }
      if (signedIn) for (const route of routes) {
        const row = { role, route, widths: [], apiReads: [], failedReadCount: 0 };
        activeRow = row;
        const started = performance.now();
        try {
          const reads = (requiredReads[route] || []).map(endpoint => page.waitForResponse(response => new URL(response.url()).pathname === endpoint && response.request().method() === 'GET', { timeout: 60000 }).then(async response => { await response.finished(); return response.status(); }));
          reads.forEach(promise => promise.catch(() => {}));
          const response = await page.goto(origin + route, { waitUntil: 'domcontentloaded', timeout: 90000 });
          await page.locator('h1').first().waitFor({ timeout: 45000 });
          row.requiredReadStatuses = await Promise.all(reads);
          await page.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
          await page.waitForFunction(() => !document.querySelector('main[aria-busy="true"],section[aria-busy="true"],.hi-page[aria-busy="true"],.fi-page[aria-busy="true"],.rr-intelligence[aria-busy="true"],.page-loading-state,.skeleton-grid'), undefined, { timeout: 60000 });
          row.readyMs = Math.round(performance.now() - started);
          row.status = response.status(); row.actualRoute = new URL(page.url()).pathname; row.identityVerified = identityVerified;
          const headers = response.headers();
          row.csp = Boolean(headers['content-security-policy']);
          row.nosniff = headers['x-content-type-options'] === 'nosniff';
          row.serviceFailure = await page.evaluate(() => Boolean(document.querySelector('.async-state--error')) || /Catalogue insights unavailable|Products could not be loaded|Reuse listings could not be loaded|analytical service is unavailable|intelligence is temporarily unavailable/i.test(document.querySelector('main')?.innerText || document.body.innerText));
          const safeCapture = await page.locator('input[type="password"]').count() === 0;
          for (const width of [1920, 1440, 1024, 768, 390]) {
            await page.setViewportSize({ width, height: 1000 });
            await page.waitForTimeout(150);
            row.widths.push({ width, overflow: await page.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1) });
            if (safeCapture && [1440, 768, 390].includes(width)) await page.screenshot({ path: path.join(output, `${role || 'public'}-${route.replace(/[^a-z0-9]/gi, '_')}-${width}.png`) });
          }
          row.passed = row.status === 200 && row.actualRoute === route && row.identityVerified && !row.serviceFailure && row.requiredReadStatuses.every(status => status === 200) && !row.widths.some(x => x.overflow) && !row.apiReads.some(x => x.status >= 500);
        } catch (e) { row.passed = false; row.category = e.name; }
        report.pages.push(row); save();
      }
      await context.close();
    }
    const context = await browser.newContext(); const page = await context.newPage();
    for (const route of ['/auth/login', '/auth/register', '/auth/forgot-password']) {
      try {
        const response = await page.goto(origin + route, { waitUntil: 'networkidle', timeout: 60000 });
        const headers = response.headers(), csp = headers['content-security-policy'] || '';
        const scripts = csp.split(';').find(x => x.trim().startsWith('script-src ')) || '';
        report.security.push({ route, passed: response.status() === 200 && scripts.includes("'nonce-") && scripts.includes('strict-dynamic') && !scripts.includes('unsafe-eval') && !scripts.includes('unsafe-inline') && headers['x-content-type-options'] === 'nosniff' });
      } catch (e) { report.security.push({ route, passed: false, category: e.name }); }
      save();
    }
    await context.close();
  } finally { await browser.close(); }
  save();
  console.log(JSON.stringify({ pages: report.pages.length, failedPages: report.pages.filter(x => !x.passed).map(x => ({ role: x.role, route: x.route, category: x.category })), security: report.security, blockedBusinessWrites: report.blockedBusinessWrites, runtimeErrorCategories: report.runtimeErrorCategories }));
  if (report.pages.some(x => !x.passed) || report.security.some(x => !x.passed) || report.runtimeErrorCategories.length) process.exitCode = 1;
})().catch(e => { save(); console.log(JSON.stringify({ category: e.name })); process.exitCode = 1; });
