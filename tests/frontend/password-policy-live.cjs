/* UI boundary fixtures block all signup/password writes before the network.
 * Existing-account checks use normal approved sign-in and local-scope logout.
 * Never exports sessions, cookies, tokens, passwords, or browser profiles.
 */
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium, login } = require('./relay-resale-browser.cjs');
const output = process.argv[2], base = process.argv[3] || "http://localhost:3000";
if (!output) throw Error('Specify the approved external artifact directory.');
fs.mkdirSync(output, { recursive: true });
const result = { checks: [], failures: [], providerPasswordPolicyVerified: false, stage: 'registration' };
const check = (value, label) => { assert.ok(value, label); result.checks.push(label); };
async function settled(page) {
  await page.waitForFunction(() => {
    const e = document.querySelector('input[name=password]');
    return e && Object.keys(e).some(k => k.startsWith('__reactProps$'));
  }, undefined, { timeout: 90000 });
}
(async () => {
  const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
  try {
    const context = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
    let blockedSignup = 0;
    await context.route('**/auth/v1/signup*', route => {
      blockedSignup++;
      return route.fulfill({ status: 400, json: { code: 'validation_failed', msg: 'Isolated UI fixture: no account was created.' } });
    });
    const page = await context.newPage();
    await page.goto(base+'/auth/register', { waitUntil: 'domcontentloaded', timeout: 120000 });
    await settled(page);
    await page.locator('[name=fullName]').fill('Isolated password fixture');
    await page.locator('[name=email]').fill('boundary@example.invalid');
    await page.locator('[name=consent]').check();
    const password = page.locator('[name=password]');
    const confirmation = page.locator('[name=confirmPassword]');
    const submit = page.locator('button[type=submit]');
    await password.fill('1234567'); await confirmation.fill('1234567'); await submit.click();
    await page.waitForFunction(() => document.querySelector('[name=password]').getAttribute('aria-invalid') === 'true');
    check(blockedSignup === 0, 'Seven characters are rejected before provider submission');
    await password.fill('12345678'); await confirmation.fill('12345678');
    await Promise.all([page.waitForResponse(r => r.url().includes('/auth/v1/signup') && r.status() === 400), submit.click()]);
    check(blockedSignup === 1, 'Exactly eight characters reach the deliberately blocked signup boundary');
    await password.fill('12345678'); await confirmation.fill('different'); await submit.click();
    await page.waitForFunction(() => document.querySelector('[name=confirmPassword]').getAttribute('aria-invalid') === 'true');
    check(blockedSignup === 1, 'Confirmation mismatch never submits');
    await password.fill('😀😀😀😀'); await confirmation.fill('😀😀😀😀'); await submit.click();
    await page.waitForFunction(() => document.querySelector('[name=password]').getAttribute('aria-invalid') === 'true');
    check(blockedSignup === 1, 'Four emoji are not mistaken for eight characters');
    await password.fill('x'.repeat(73)); await confirmation.fill('x'.repeat(73)); await submit.click();
    check(blockedSignup === 1, 'Over-provider-limit password never submits or truncates');
    await page.getByRole('button', { name: 'Show password', exact: true }).click();
    check(await password.getAttribute('type') === 'text', 'Show password works');
    await page.getByRole('button', { name: 'Hide password', exact: true }).click();
    check(await password.getAttribute('type') === 'password', 'Hide password works');
    check(await password.getAttribute('autocomplete') === 'new-password', 'Password-manager autocomplete is preserved');
    await password.fill(''); await confirmation.fill('');
    for (const width of [1920, 1440, 1024, 768, 390]) {
      await page.setViewportSize({ width, height: 1000 });
      check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `Registration has no horizontal overflow at ${width}px`);
      await page.screenshot({ path: path.join(output, `registration-${width}.png`), fullPage: true });
    }
    await context.close();

    const first = await browser.newContext(), second = await browser.newContext();
    // Exclude prospective engagement and notification mutations from navigation.
    for (const context of [first, second]) {
      await context.route('**/api/intelligence/engagement/config', r => r.fulfill({ json: { enabled: false } }));
      await context.route('**/api/notifications/**', r => ['GET', 'OPTIONS'].includes(r.request().method()) ? r.continue() : r.fulfill({ status: 204 }));
    }
    const one = await first.newPage(), two = await second.newPage();
    result.stage='first-existing-account-login';
    await login(one, 'community', '/account/settings', base);
    result.stage='first-account-settings';
    await one.locator('#session button').waitFor({ timeout: 90000 });
    result.stage='second-existing-account-login';
    await login(two, 'community', '/account/profile', base);
    check(!two.url().includes('/auth/login'), 'Second existing-account session signs in normally');
    result.stage='current-session-logout';
    await one.locator('#session button').click();
    await one.waitForURL(url => url.pathname === '/auth/login', { timeout: 90000 });
    check(true, 'Current-session logout returns to sign-in');
    result.stage='other-session-preserved';
    await two.reload({ waitUntil: 'domcontentloaded' });
    await two.getByRole('heading', { name: /profile/i }).first().waitFor({ timeout: 90000 });
    check(!two.url().includes('/auth/login'), 'Local logout preserves the other approved session');
    // Verify voluntary/reset form validation without changing a genuine password.
    let blockedUpdates = 0;
    await second.route('**/auth/security', route => route.request().method() === 'POST'
      ? (blockedUpdates++, route.fulfill({ status: 400, json: { code: 'validation_failed', msg: 'Isolated UI fixture: no password was changed.' } }))
      : route.continue());
    result.stage='reset-ui-boundaries';
    await two.goto(base+'/auth/reset-password', { waitUntil: 'domcontentloaded' });
    await two.locator('[name=password]').waitFor({ timeout: 90000 });
    await two.locator('[name=password]').fill('1234567'); await two.locator('[name=confirmPassword]').fill('1234567');
    await two.locator('button[type=submit]').click();
    await two.waitForFunction(() => document.querySelector('[name=password]').getAttribute('aria-invalid') === 'true');
    check(blockedUpdates === 0, 'Reset/change rejects seven characters before provider submission');
    await two.locator('[name=password]').fill('12345678'); await two.locator('[name=confirmPassword]').fill('12345678');
    await Promise.all([two.waitForResponse(r => r.url().includes('/auth/security') && r.request().method() === 'POST' && r.status() === 400), two.locator('button[type=submit]').click()]);
    check(blockedUpdates === 1, 'Reset/change accepts eight at the deliberately blocked update boundary');
    await first.close(); await second.close();
  } catch (error) {
    result.failures.push({ category: error.name, timeout: /timeout/i.test(error.message) });
    process.exitCode = 1;
  } finally {
    await browser.close();
    fs.writeFileSync(path.join(output, 'results.json'), JSON.stringify(result, null, 2));
    console.log(JSON.stringify({ checks: result.checks.length, failures: result.failures.length, realSignupWrites: 0, realPasswordUpdates: 0 }));
  }
})();
