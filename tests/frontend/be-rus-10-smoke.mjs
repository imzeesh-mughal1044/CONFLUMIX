import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { createRequire } from "node:module";

const require = createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT ?? "apps/web", "package.json"));
const { chromium } = require("playwright");
const demo = process.env.CONFLUMIX_DEMO_DIR;
if (!demo) throw new Error("Set CONFLUMIX_DEMO_DIR to the approved demo directory.");
const values = Object.fromEntries(fs.readFileSync(path.join(demo, ".env"), "utf8")
  .split(/\r?\n/).filter(line => /^[A-Z_]+=/.test(line)).map(line => {
    const split = line.indexOf("="); return [line.slice(0, split), line.slice(split + 1)];
  }));

const browser = await chromium.launch({ headless: true, executablePath: "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe" });
try {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await context.newPage();
  await page.goto("http://localhost:3000/auth/login?next=%2Faccount%2Freuse%2Flistings%2Fnew");
  await page.getByLabel("Email address").fill(values.DEMO_EMAIL);
  await page.getByLabel("Password", { exact: true }).fill(values.DEMO_PASSWORD);
  await page.getByRole("button", { name: "Sign in", exact: true }).click();
  await page.getByRole("heading", { name: "Post an Item", exact: true }).waitFor({ timeout: 45000 });
  assert.ok((await page.locator("#category option").count()) > 1);
  await page.locator("#category").selectOption({ label: "Laptops" });
  await page.getByRole("heading", { name: "Category-specific attributes" }).waitFor();
  assert.ok((await page.locator("[id^='attribute-']").count()) > 0);
  assert.equal(await page.getByLabel("WhatsApp number (optional)").count(), 1);
  assert.equal(await page.getByText("Cash on Delivery").count(), 0);

  const routes = [
    ["/reuse", "Give Products Another Life."],
    ["/reuse/community", "Explore Community"],
    ["/account/reuse/listings/new", "Post an Item"],
    ["/account/reuse/listings", "My Listings"],
  ];
  for (const [url, heading] of routes) {
    await page.goto(`http://localhost:3000${url}`);
    await page.getByRole("heading", { name: heading, exact: true }).first().waitFor({ timeout: 30000 }).catch(async error => {
      const headings = await page.locator("h1").allTextContents();
      throw new Error(`${url}: ${page.url()} headings=${JSON.stringify(headings)}`, { cause: error });
    });
    for (const width of [1920, 1440, 1024, 768, 390]) {
      await page.setViewportSize({ width, height: 900 });
      assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth), true, `${url} overflow at ${width}`);
    }
    console.log(`BE-RUS-10 responsive ${url}: 1920, 1440, 1024, 768, 390 passed`);
  }
  await context.close();
} finally {
  await browser.close();
}
