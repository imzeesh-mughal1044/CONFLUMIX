/* Existing identities only; no signup/reset/payment/marketplace mutation. */
const fs = require('node:fs');
const path = require('node:path');
const { chromium, login, accounts } = require('./relay-resale-browser.cjs');
const output = process.argv[2];
if (!output) throw Error('Specify an approved external evidence directory.');
fs.mkdirSync(output, { recursive: true });
const results = [];
(async () => {
  const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
  try {
    for (const [role, routes] of [
      ['community', ['/dashboard/new-products', '/account/reuse/listings', '/dashboard/tasks/publisher', '/dashboard/tasks/solver', '/account/saved', '/account/notifications']],
      ['professional', ['/dashboard/reuse', '/dashboard/reuse/analytics']],
      ['haven', ['/dashboard/donations', '/account/donations']],
    ]) {
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
      const page = await context.newPage();
      await context.route('**/api/intelligence/engagement/config', r => r.fulfill({ json: { enabled: false } }));
      await context.route('**/api/notifications/**', r => ['GET','OPTIONS'].includes(r.request().method()) ? r.continue() : r.fulfill({ status: 204 }));
      let identityVerified = false;
      const expected = role === 'haven' ? 'skill.learn1603@gmail.com' : accounts[role].DEMO_EMAIL;
      page.on('response', async response => {
        if (new URL(response.url()).pathname.endsWith('/auth/v1/user') && response.status() === 200) {
          try { identityVerified ||= (await response.json()).email?.toLowerCase() === expected.toLowerCase(); } catch { /* unavailable identity is never a pass */ }
        }
      });
      try {
        await login(page, role, routes[0]);
        for (const [index, route] of routes.entries()) {
          try {
          if (index) await page.goto('http://localhost:3000' + route, { waitUntil: 'domcontentloaded', timeout: 120000 });
          await page.locator('h1').first().waitFor({ timeout: 90000 });
          await page.locator('.page-loading-state').waitFor({ state: 'hidden', timeout: 90000 });
          await page.waitForTimeout(2500);
          const actual = new URL(page.url()).pathname;
          const widths = [];
          if (index === 0) for (const width of [1920,1440,1024,768,390]) {
            await page.setViewportSize({ width, height: 1000 });
            widths.push({ width, overflow: await page.evaluate(() => document.documentElement.scrollWidth > innerWidth) });
            await page.screenshot({ path: path.join(output, `${role}-${width}.png`), fullPage: true });
          }
          results.push({ role, route, actual, identityVerified, matched: actual === route, widths });
          } catch (error) {
            results.push({ role, route, passed: false, category: error.name, path: new URL(page.url()).pathname, identityVerified });
            await page.screenshot({ path: path.join(output, `${role}-${index}-failure.png`), fullPage: true }).catch(() => {});
          }
          fs.writeFileSync(path.join(output, 'results.json'), JSON.stringify(results, null, 2));
        }
      } catch (error) { results.push({ role, passed: false, category: error.name, path: new URL(page.url()).pathname, identityVerified }); }
      await context.close();
      fs.writeFileSync(path.join(output, 'results.json'), JSON.stringify(results, null, 2));
      console.log(`Read-only account acceptance recorded: ${role}`);
    }
  } finally { await browser.close(); }
  const failures = results.filter(r => r.passed === false || r.matched === false || !r.identityVerified || r.widths?.some(x => x.overflow));
  console.log(JSON.stringify({ observations: results.length, failures: failures.length }));
  if (failures.length) process.exitCode = 1;
})().catch(error => { console.log(JSON.stringify({ category: error.name })); process.exitCode = 1; });
