import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { createRequire } from "node:module";

const require = createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT ?? "apps/web", "package.json"));
const { chromium } = require("playwright");
const base = "http://localhost:3000";
const demo = process.env.CONFLUMIX_DEMO_DIR;
if (!demo) throw new Error("Set CONFLUMIX_DEMO_DIR to the approved demo directory.");
const values = Object.fromEntries(fs.readFileSync(path.join(demo, ".env"), "utf8")
  .split(/\r?\n/).filter((line) => /^[A-Z_]+=/.test(line))
  .map((line) => { const index = line.indexOf("="); return [line.slice(0, index), line.slice(index + 1)]; }));
const seller = JSON.parse(fs.readFileSync(path.join(demo, "relay/credentials.local.json"), "utf8"));
const browser = await chromium.launch({ headless: true, executablePath: "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe" });

async function check(page, route, heading) {
  await page.goto(`${base}${route}`);
  const retry = page.getByRole("button", { name: "Try again", exact: true });
  const target = page.getByRole("heading", { name: heading, exact: true }).first();
  try {
    for (let attempt = 0; attempt < 3; attempt++) {
      const result = await Promise.race([
        target.waitFor({ timeout: 30000 }).then(() => "ready", () => "timeout"),
        retry.waitFor({ timeout: 30000 }).then(() => "retry", () => "timeout"),
      ]);
      if (result === "ready") break;
      if (result === "retry" && attempt < 2) await retry.click();
    }
    await target.waitFor({ timeout: 30000 });
  }
  catch (error) { console.error(`Browser route failed: ${route}; URL: ${page.url()}; headings: ${JSON.stringify(await page.locator("h1, h2").allTextContents())}; body: ${JSON.stringify((await page.locator("body").innerText()).slice(0, 400))}`); throw error; }
  const loading = page.getByText(/^Loading (orders|your cart|reservations|reviews)/i);
  if (await loading.count()) await loading.waitFor({ state: "hidden", timeout: 30000 });
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth), true, `${route}: horizontal overflow`);
  if (process.env.BROWSER_SCREENSHOT_DIR) {
    fs.mkdirSync(process.env.BROWSER_SCREENSHOT_DIR, { recursive: true });
    await page.screenshot({ path: path.join(process.env.BROWSER_SCREENSHOT_DIR, `${route.replaceAll("/", "-")}-${await page.evaluate(() => innerWidth)}.png`), fullPage: true });
  }
}

async function login(page, email, password) {
  await page.goto(`${base}/auth/login`);
  await page.getByLabel("Email address").fill(email);
  await page.getByLabel("Password", { exact: true }).fill(password);
  await page.getByRole("button", { name: "Sign in", exact: true }).click();
  await page.waitForURL((url) => !url.pathname.startsWith("/auth/login"), { timeout: 30000 });
}

try {
  if (!process.env.BROWSER_SELLER_ONLY && !process.env.BROWSER_DASHBOARD_ONLY) {
  const buyerContext = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const buyer = await buyerContext.newPage();
  await login(buyer, values.DEMO_EMAIL, values.DEMO_PASSWORD);
  for (const route of ["/cart", "/reuse/reservations", "/account/reuse/orders"]) {
    await check(buyer, route, route === "/cart" ? "Shopping cart" : route.includes("reservations") ? "Reservations" : "Your RELAY orders");
  }
  await buyer.setViewportSize({ width: 390, height: 844 });
  for (const route of ["/cart", "/reuse/reservations", "/account/reuse/orders"]) {
    await check(buyer, route, route === "/cart" ? "Shopping cart" : route.includes("reservations") ? "Reservations" : "Your RELAY orders");
  }
  await buyerContext.close();
  }

  const sellerContext = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const sellerPage = await sellerContext.newPage();
  sellerPage.on("response", (response) => { if (response.status() >= 400 && response.url().includes("/api/")) console.error(`Seller API response: ${new URL(response.url()).pathname} ${response.status()}`); });
  await login(sellerPage, seller.DEMO_EMAIL, seller.DEMO_PASSWORD);
  for (const width of [1280, 390]) {
    await sellerPage.setViewportSize({ width, height: width === 390 ? 844 : 900 });
    if (process.env.BROWSER_DASHBOARD_ONLY) await check(sellerPage, "/dashboard/reuse", "Offers, holds and orders");
    else {
      await check(sellerPage, "/dashboard/reuse/orders", "RELAY orders");
      await check(sellerPage, "/dashboard/reuse/reservations", "Reservations");
      await check(sellerPage, "/dashboard/reuse/reviews", "Customer feedback");
    }
  }
  await sellerContext.close();
  console.log(process.env.BROWSER_DASHBOARD_ONLY
    ? "BE-RUS-06/07 browser: persisted seller dashboard indicators at desktop and mobile widths passed"
    : process.env.BROWSER_SELLER_ONLY
    ? "BE-RUS-06/07 browser: Seller Center orders, reservations and reviews at desktop and mobile widths passed"
    : "BE-RUS-06/07 browser: buyer cart, reservations and orders plus Seller Center orders, reservations and reviews at desktop and mobile widths passed");
} finally {
  await browser.close();
}
