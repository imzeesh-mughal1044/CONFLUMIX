import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { createRequire } from "node:module";

const require = createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT ?? "apps/web", "package.json"));
const { chromium } = require("playwright");
const base = "http://localhost:3000";
const demo = process.env.CONFLUMIX_DEMO_DIR;
if (!demo) throw new Error("Set CONFLUMIX_DEMO_DIR to the approved demo directory.");
const values = Object.fromEntries(fs.readFileSync(path.join(demo, ".env"), "utf8").split(/\r?\n/).filter(line => /^[A-Z_]+=/.test(line)).map(line => { const index = line.indexOf("="); return [line.slice(0, index), line.slice(index + 1)]; }));

const browser = await chromium.launch({ headless: true, executablePath: "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe" });
try {
  const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const page = await context.newPage();
  await page.goto(`${base}/reuse/start-selling`);
  await page.getByRole("heading", { name: "How would you like to sell?" }).waitFor();
  assert.equal(await page.getByRole("link", { name: "Sell a personal item" }).count(), 1);
  assert.equal(await page.getByRole("link", { name: "Sell through a shop" }).count(), 1);
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth), true);
  await page.goto(`${base}/auth/login?next=%2Faccount%2Freuse%2Flistings%2Fnew`);
  await page.getByLabel("Email address").fill(values.DEMO_EMAIL);
  await page.getByLabel("Password", { exact: true }).fill(values.DEMO_PASSWORD);
  await page.getByRole("button", { name: "Sign in", exact: true }).click();
  await page.getByRole("heading", { name: "Create Reuse Listing" }).waitFor({ timeout: 30000 });
  assert.equal(await page.getByText("Personal RELAY listing").count() > 0, true);
  assert.equal(await page.locator("#category option").count() > 1, true);
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth), true);
  if (process.env.BE_RUS_05_SCREENSHOT_DIR) await page.screenshot({ path: path.join(process.env.BE_RUS_05_SCREENSHOT_DIR, "personal-desktop.png"), fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.reload();
  await page.getByRole("heading", { name: "Create Reuse Listing" }).waitFor();
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth), true);
  if (process.env.BE_RUS_05_SCREENSHOT_DIR) await page.screenshot({ path: path.join(process.env.BE_RUS_05_SCREENSHOT_DIR, "personal-mobile.png"), fullPage: true });
  await page.goto(`${base}/account/reuse/listings`);
  await page.getByRole("heading", { name: "My Listings" }).waitFor();
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth), true);
  const discovery = await fetch("http://localhost:5000/api/reuse/discovery?pageSize=1").then(response => response.json());
  assert.equal(discovery.items.length > 0, true);
  await page.goto(`${base}/reuse/${discovery.items[0].id}/offer`);
  await page.getByRole("heading", { name: "Make an offer" }).waitFor();
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth), true);
  await context.close();
  console.log("BE-RUS-05 browser: selling entry, personal form, management, offer form, desktop and mobile passed");
} finally {
  await browser.close();
}
