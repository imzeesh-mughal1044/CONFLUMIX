import assert from "node:assert/strict";
import path from "node:path";
import { createRequire } from "node:module";

const require = createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT ?? "apps/web", "package.json"));
const { chromium } = require("playwright");
const listingId = process.env.BE_RUS_10_LISTING_ID;
if (!/^[0-9a-f-]{36}$/i.test(listingId ?? "")) throw new Error("Set a bounded test listing ID.");

const browser = await chromium.launch({ headless: true, executablePath: "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe" });
try {
  const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
  await page.goto(`http://localhost:3000/reuse/${listingId}`, { waitUntil: "domcontentloaded", timeout: 60000 });
  await page.getByRole("heading", { level: 1, name: "BE-RUS-10 bounded community acceptance item" }).waitFor({ timeout: 30000 });
  await page.getByRole("button", { name: "Show image 2 of 2" }).click();
  const video = page.locator(".reuse-gallery__main video");
  await video.waitFor();
  await video.evaluate(async element => { await element.play(); });
  await page.waitForFunction(() => document.querySelector(".reuse-gallery__main video")?.currentTime > 0, null, { timeout: 15000 });
  assert.equal(await video.evaluate(element => element.error), null);
  console.log("BE-RUS-10 public listing video playback passed");
} finally {
  await browser.close();
}
