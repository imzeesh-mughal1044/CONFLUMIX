// Read-only authenticated RELAY layout acceptance. Uses the existing approved
// local test-account helper; never writes marketplace records or engagement.
const assert = require('node:assert/strict');
const os = require('node:os');
const { fs, path, chromium, login } = require('./relay-resale-browser.cjs');
const output = path.join(os.tmpdir(), 'conflumix-relay-layout');
const community = process.argv.includes('--community');
const capturePrefix = community ? 'verified-community' : 'verified';
const allSections = ['audience', 'pricing', 'negotiations', 'duration', 'performance', 'geography', 'sales', 'reuse', 'reports'];
const allTitles = ['Audience & Engagement', 'Price Intelligence', 'Negotiations', 'Resale Duration', 'Performance Matrix', 'Category & Region', 'Sales & Inventory', 'Reuse Insights', 'Professional Reports'];
const sections = allSections.filter(section => !community || !['negotiations', 'sales', 'reports'].includes(section));
const titles = sections.map(section => community && section === 'audience' ? 'Listing Engagement' : allTitles[allSections.indexOf(section)]);
fs.mkdirSync(output, { recursive: true });

(async () => {
  const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
  const results = [], errors = [], requests = [];
  try {
    const page = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
    page.on('pageerror', error => errors.push(error.message));
    page.on('request', request => {
      const url = new URL(request.url());
      if (url.port === '5000') requests.push({ method: request.method(), path: url.pathname });
    });
    await login(page, community ? 'community' : 'professional', community ? '/account/reuse/listings/analytics' : '/dashboard/reuse/analytics');
    await page.locator('.rr-intelligence[aria-busy=false]').waitFor();
    for (let attempt = 0; attempt < 2 && await page.locator('.rr-notice.is-error').count(); attempt++) {
      console.log('Retrying the live report after an upstream failure.');
      await page.locator('.rr-notice.is-error button').click();
      await page.locator('.rr-intelligence[aria-busy=false]').waitFor();
    }
    assert.equal(await page.locator('.rr-notice.is-error').count(), 0, 'Live report is unavailable; visual acceptance cannot replace it with fixtures.');
    console.log('Live report available.');
    assert.equal(await page.locator('.rr-navigation button').count(), sections.length);
    console.log('Reporting label font:', await page.locator('.intelligence-filters label').first().evaluate(e => getComputedStyle(e).fontFamily));
    for (const width of [1440, 1024, 390]) {
      await page.setViewportSize({ width, height: 1000 });
      for (const [index, section] of sections.entries()) {
        const before = requests.filter(r => r.path.endsWith('/intelligence')).length;
        const started = Date.now();
        if (width > 600) await page.locator('.rr-navigation button').nth(index).click();
        else await page.locator('.rr-section-picker select').selectOption(section);
        await page.waitForFunction(title => document.querySelector('.rr-navigation [aria-current=page]')?.textContent === title, titles[index]);
        const milliseconds = Date.now() - started;
        assert.equal(new URL(page.url()).searchParams.get('section'), section);
        assert.equal(requests.filter(r => r.path.endsWith('/intelligence')).length, before, 'Changing section must reuse the current report.');
        assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false, `${section}/${width} page overflow`);
        if (section === 'reports') {
          await page.locator('.reuse-insights[aria-busy=false]').waitFor();
          assert.equal(await page.locator('.reuse-insights__state.is-error').count(), 0);
        }
        const figure = page.locator('.rr-intelligence .intelligence-chart,.rr-intelligence .reuse-insights__chart').first();
        if (await figure.count()) {
          await figure.scrollIntoViewIfNeeded();
          await page.screenshot({ path: path.join(output, `${capturePrefix}-chart-${section}-${width}.png`) });
        }
        const oversized = await page.locator('.rr-intelligence .intelligence-chart').evaluateAll(figures => figures.filter(f => !f.textContent.includes('Recorded activity comparison')).flatMap(f => [...f.querySelectorAll('.recharts-bar-rectangle path')].map(p => p.getBoundingClientRect().width)).filter(width => width > 49));
        assert.deepEqual(oversized, [], `${section}/${width} sparse bars exceed 48px`);
        results.push({ section, width, milliseconds, overflow: false, reportReused: true });
      }
      const summary = page.locator('.rr-method>summary');
      await summary.click();
      assert.ok(await page.locator('.rr-method__definitions dt').count() > 0);
      await summary.scrollIntoViewIfNeeded();
      await page.screenshot({ path: path.join(output, `${capturePrefix}-method-${width}.png`) });
      await summary.focus(); await page.keyboard.press('Enter');
      assert.equal(await page.locator('.rr-method').getAttribute('open'), null);
      console.log(`${sections.length} sections and methodology passed at ${width}px.`);
    }
    // Checkbox interaction stays local to the displayed trend.
    await page.locator('.rr-section-picker select').selectOption('audience');
    const rolling = page.getByRole('checkbox', { name: 'Seven-day rolling average', exact: true });
    await rolling.check(); assert.equal(await rolling.isChecked(), true); await rolling.uncheck();
    if (!community) {
    await page.goto('http://localhost:3000/dashboard/reuse#reuse-shop-configuration');
    const edit = page.getByRole('button', { name: 'Edit shop details', exact: true });
    await edit.waitFor();
    for (const width of [1440, 1024, 390]) {
      await page.setViewportSize({ width, height: 1000 });
      await edit.scrollIntoViewIfNeeded();
      assert.equal(await page.locator('details#reuse-shop-configuration').count(), 0);
      await page.screenshot({ path: path.join(output, `${capturePrefix}-settings-${width}.png`) });
      await edit.click();
      const dialog = page.locator('dialog[open]'); await dialog.waitFor();
      assert.equal(await dialog.getByLabel('Shop name', { exact: true }).isVisible(), true);
      assert.equal(await dialog.evaluate(d => d.scrollWidth > d.clientWidth), false);
      await page.screenshot({ path: path.join(output, `${capturePrefix}-editor-${width}.png`) });
      // The browser's modal focus trap must keep Tab/Shift+Tab inside the editor.
      await dialog.getByRole('button', { name: 'Close', exact: true }).focus();
      await page.keyboard.press('Shift+Tab');
      // Chromium can briefly focus browser chrome (represented by body) while
      // cycling a native dialog; background page controls must stay inert.
      assert.equal(await dialog.evaluate(d => d.contains(document.activeElement) || document.activeElement === document.body), true);
      await page.keyboard.press('Tab');
      assert.equal(await dialog.evaluate(d => d.contains(document.activeElement)), true);
      await page.keyboard.press('Escape');
      assert.equal(await page.locator('dialog[open]').count(), 0);
      assert.equal(await edit.evaluate(e => e === document.activeElement), true);
    }
    }
    assert.deepEqual(errors, []);
    assert.deepEqual(requests.filter(r => !['GET', 'OPTIONS'].includes(r.method)), [], 'No business writes are allowed in this acceptance.');
    fs.writeFileSync(path.join(output, community ? 'verified-community.json' : 'verified.json'), JSON.stringify({ results, errors, requests }, null, 2));
    console.log(JSON.stringify({ passed: results.length, output, errors, maxTabMilliseconds: Math.max(...results.map(r => r.milliseconds)) }));
  } finally { await browser.close(); }
})().catch(error => { console.error(error.stack); process.exitCode = 1; });
