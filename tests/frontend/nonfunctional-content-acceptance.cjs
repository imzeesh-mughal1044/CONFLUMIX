/* Existing accounts; real authorized reads. Never exports tokens or response bodies. */
const fs = require('node:fs');
const path = require('node:path');
const { chromium, login, accounts } = require('./relay-resale-browser.cjs');
const [output, base = 'http://localhost:3100', roleOnly, routeOnly] = process.argv.slice(2);
if (!output || !['http://localhost:3000', 'http://localhost:3100'].includes(base)) throw Error('Specify external output and an approved local origin.');
fs.mkdirSync(output, { recursive: true });
const results = [];
const save = () => fs.writeFileSync(path.join(output, 'results.json'), JSON.stringify(results, null, 2));
const cases = [
  ['community', [
    ['/dashboard/new-products/products', '/api/seller/trove/products'],
    ['/dashboard/new-products/analytics', '/api/seller/trove/intelligence'],
    ['/account/reuse/listings/analytics', '/api/account/reuse/listings/intelligence'],
    ['/dashboard/tasks/publisher/analytics', '/api/tasks/analytics/intelligence'],
    ['/dashboard/tasks/solver/analytics', '/api/tasks/analytics/intelligence'],
    ['/account/saved', null], ['/account/notifications', null],
  ]],
  ['professional', [['/dashboard/reuse/analytics', '/api/seller/reuse/listings/intelligence']]],
  ['haven', [['/dashboard/donations/analytics', '/api/haven/intelligence'], ['/account/donations', '/api/haven/my/resources']]],
];
(async () => {
  const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
  try {
    for (const [role, configuredRoutes] of cases) {
      if (roleOnly && role !== roleOnly) continue;
      const routes = configuredRoutes.filter(([route]) => !routeOnly || route === routeOnly);
      if (!routes.length) continue;
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
      await context.route('**/api/intelligence/engagement/config', r => r.fulfill({ json: { enabled: false } }));
      await context.route('**/api/notifications/**', r => ['GET', 'OPTIONS'].includes(r.request().method()) ? r.continue() : r.fulfill({ status: 204 }));
      await context.route('**/api/seller/trove/engagement/refresh',r=>r.fulfill({status:204}));
      const page = await context.newPage();
      const reads=[],began=new WeakMap();
      page.on('request',r=>began.set(r,performance.now()));
      page.on('requestfinished',async r=>{
        const url=new URL(r.url());if(!(url.pathname.startsWith('/api/')||url.pathname.startsWith('/auth/v1/')))return;
        const started=began.get(r);if(started===undefined||reads.length>=1000)return;
        const response=await r.response();reads.push({started,method:r.method(),path:url.pathname.replace(/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/gi,'{id}'),status:response?.status(),elapsedMs:performance.now()-started});
      });
      const expected = role === 'haven' ? 'skill.learn1603@gmail.com' : accounts[role].DEMO_EMAIL;
      let identityVerified = false;
      page.on('response', async r => {
        if (new URL(r.url()).pathname.endsWith('/auth/v1/user') && r.status() === 200) {
          try { identityVerified ||= (await r.json()).email?.toLowerCase() === expected.toLowerCase(); } catch {}
        }
      });
      await login(page, role, '/account/profile', base);
      await page.locator('h1').first().waitFor();
      for (const [route, endpoint] of routes) {
        await page.waitForTimeout(20000);
        let responseStatus = null;
        const expectedRead = endpoint ? page.waitForResponse(r => new URL(r.url()).pathname === endpoint && r.request().method() === 'GET', { timeout: 90000 })
          .then(async r => { responseStatus = r.status(); await r.finished(); }) : Promise.resolve();
        // Attach a handler immediately: navigation failures must not create an unhandled timeout.
        expectedRead.catch(() => {});
        const started = performance.now();
        let stage = 'navigation';
        try {
          await page.goto(base + route, { waitUntil: 'domcontentloaded', timeout: 120000 });
          stage = 'heading';
          await page.locator('h1').first().waitFor({ timeout: 60000 });
          stage = 'authorized-response';
          await expectedRead;
          stage = 'settled-content';
          await page.waitForFunction(() => !document.querySelector('main[aria-busy="true"],.rr-intelligence[aria-busy="true"],.hi-page[aria-busy="true"],.fi-page[aria-busy="true"],.page-loading-state'), undefined, { timeout: 60000 });
          await page.waitForTimeout(1000);
          const state = await page.evaluate(() => ({
            pendingFigures: document.querySelectorAll('figure[aria-busy="true"]').length,
            figures: document.querySelectorAll('figure.intelligence-chart').length,
            unavailable: /(?:analytical service is unavailable|intelligence is temporarily unavailable|could not be analyzed|Analysis took too long)/i.test(document.querySelector('main')?.innerText || ''),
            overflow: document.documentElement.scrollWidth > innerWidth,
          }));
          const actualPath = new URL(page.url()).pathname;
          const result = { role, route, actualPath, identityVerified, responseStatus, observedReadyMs: performance.now() - started, ...state };
          result.readWaterfall=reads.filter(r=>r.started>=started).map(({started:at,...r})=>({...r,startMs:at-started}));
          if (role === 'haven' && route === '/dashboard/donations/analytics') {
            const disclosure = page.getByText('Existing operational analytics and need summaries', { exact: true });
            const legacyRead = page.waitForResponse(r => new URL(r.url()).pathname === '/api/haven/organization/analytics' && r.request().method() === 'GET', { timeout: 90000 });
            legacyRead.catch(() => {});
            await disclosure.click();
            const legacy = await legacyRead;
            await legacy.finished();
            await page.waitForFunction(() => {
              const details = [...document.querySelectorAll('details')].find(d => d.querySelector(':scope > summary')?.textContent.includes('Existing operational analytics'));
              return details?.open && details.querySelector('.haven-organization-analytics') && !/Loading authorized activity/i.test(details.innerText) && !details.querySelector('.page-loading-state');
            }, undefined, { timeout: 60000 });
            result.legacyDisclosureOpened = true;
            result.legacyOrganizationStatus = legacy.status();
            result.legacyCharts = await page.locator('.haven-organization-analytics .haven-chart').count();
            result.legacyOrganizationAlerts = await page.locator('.haven-organization-analytics [role="alert"]').count();
          }
          await page.screenshot({ path: path.join(output, `${role}-${route.replace(/[^a-z0-9]/gi, '_')}-ready.png`), fullPage: true });
          if(process.env.NF_WIDTHS==='1') {
            result.widths=[];
            for(const width of [1920,1440,1024,768,390]) {
              await page.setViewportSize({width,height:1000});await page.waitForTimeout(100);
              result.widths.push({width,overflow:await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth)});
              await page.screenshot({path:path.join(output,`${role}-${route.replace(/[^a-z0-9]/gi,'_')}-${width}.png`)});
            }
            const chart=page.locator('figure.intelligence-chart').first();
            if(await chart.count())await chart.screenshot({path:path.join(output,`${role}-${route.replace(/[^a-z0-9]/gi,'_')}-chart-mobile.png`)});
            await page.setViewportSize({width:1440,height:1000});
            const appearance=page.locator('select[aria-label="Chart appearance"]');
            if(await appearance.count()) {
              await appearance.first().selectOption('dark');await page.waitForTimeout(150);
              await page.screenshot({path:path.join(output,`${role}-${route.replace(/[^a-z0-9]/gi,'_')}-dark.png`)});
              await appearance.first().selectOption('light');
              result.analyticalThemeSwitch=true;
            }
          }
          result.passed = identityVerified && actualPath === route && (!endpoint || responseStatus === 200) && !state.pendingFigures && !state.unavailable && !state.overflow && (!result.legacyDisclosureOpened || (result.legacyOrganizationStatus === 200 && result.legacyCharts > 0 && result.legacyOrganizationAlerts === 0));
          if(result.widths?.some(x=>x.overflow))result.passed=false;
          results.push(result);
        } catch (e) {
          const actualPath = new URL(page.url()).pathname;
          results.push({ role, route, identityVerified, responseStatus, passed: false, category: e.name, stage, actualPath });
          // Never capture a filled sign-in/reset form in failure evidence.
          if (actualPath === route && await page.locator('input[type="password"]').count() === 0)
            await page.screenshot({ path: path.join(output, `${role}-${route.replace(/[^a-z0-9]/gi, '_')}-failure.png`) }).catch(() => {});
        }
        save();
      }
      await context.close();
      console.log(`Completed content acceptance: ${role}`);
    }
  } finally { await browser.close(); }
  console.log(JSON.stringify({ observations: results.length, failures: results.filter(r => !r.passed).length }));
  if (results.some(r => !r.passed)) process.exitCode = 1;
})().catch(e => { save(); console.log(JSON.stringify({ category: e.name })); process.exitCode = 1; });
