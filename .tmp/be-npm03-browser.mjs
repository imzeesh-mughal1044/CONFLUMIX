import { chromium } from "./browser-tools/node_modules/playwright-core/index.mjs";
console.log("CREDENTIALS_REQUIRED");
if (process.stdin.isTTY) process.stdin.setRawMode(true);
process.stdin.resume();
const credentials = await new Promise((resolve) => {
  let buffer = "";
  const onData = (chunk) => {
    buffer += chunk.toString("utf8");
    if (buffer.includes("\u001e")) {
      process.stdin.off("data", onData);
      if (process.stdin.isTTY) process.stdin.setRawMode(false);
      process.stdin.pause();
      resolve(buffer.split("\u001e", 1)[0].split("\u001f").slice(0, 2));
    }
  };
  process.stdin.on("data", onData);
});
const [accountEmail, accountPassword] = credentials;
if (!accountEmail || !accountPassword) throw new Error("Credentials were not provided to the browser process.");

const base = "http://localhost:3000";
const chrome = "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe";
const profile = "F:\\CONFLUMIX\\.tmp\\be-npm03-chrome-profile";
const context = await chromium.launchPersistentContext(profile, {
  headless: false,
  executablePath: chrome,
  viewport: { width: 1440, height: 920 },
  args: ["--start-maximized"],
});
const pages = context.pages();
const page = pages[0] ?? await context.newPage();

page.on("response", async (response) => {
  if (response.url().includes(".supabase.co/auth/v1/")) {
    console.log(`AUTH_RESPONSE ${response.request().method()} ${response.status()} ${new URL(response.url()).pathname}`);
    return;
  }
  if (!response.url().includes("/api/seller/trove/products")) return;
  let body = "";
  try { body = (await response.text()).slice(0, 2000); } catch {}
  console.log(`PRODUCT_RESPONSE ${response.request().method()} ${response.status()} ${response.url()} ${body}`);
});
page.on("pageerror", (error) => console.log(`PAGE_ERROR ${error.message}`));
page.on("console", (message) => {
  if (message.type() === "error") console.log(`BROWSER_CONSOLE_ERROR ${message.text()}`);
});

await page.goto(`${base}/new-products/sell/new`, { waitUntil: "domcontentloaded" });
if (page.url().includes("/auth/login")) {
  console.log("AUTH_REQUIRED: signing in through the CONFLUMIX email/password form.");
  await page.waitForTimeout(3000);
  await page.getByLabel("Email address").fill(accountEmail);
  await page.getByLabel("Password", { exact: true }).fill(accountPassword);
  await page.getByRole("button", { name: /^sign in$/i }).click();
  await page.waitForURL((url) => !url.pathname.startsWith("/auth/login"), { timeout: 45_000 }).catch(() => {});
  if (page.url().includes("/auth/login")) {
    const visibleError = await page.locator('.status--error').allTextContents();
    throw new Error(`Sign-in did not complete.${visibleError.length ? ` ${visibleError.join(" ").trim()}` : ""}`);
  }
}

const deadline = Date.now() + 10 * 60_000;
while (Date.now() < deadline) {
  if (!page.url().startsWith(base)) {
    await page.waitForTimeout(1000);
    continue;
  }
  if (!page.url().includes("/new-products/sell/new")) {
    await page.goto(`${base}/new-products/sell/new`, { waitUntil: "domcontentloaded" });
  }
  if (await page.locator("#category").isVisible().catch(() => false)) break;
  await page.waitForTimeout(1000);
}
if (!await page.locator("#category").isVisible().catch(() => false)) {
  throw new Error(`Authentication or seller form did not become ready. Current URL: ${page.url()}`);
}

console.log("AUTHENTICATED_FORM_READY");
await page.locator("#title").fill(`CONFLUMIX Workflow Test Product ${Date.now()}`);
const categories = await page.locator("#category option:not([value='']):not([disabled])").allTextContents();
if (!categories.length) throw new Error("No enabled TROVE category is available.");
await page.locator("#category").selectOption({ label: categories[0].trim() });
await page.waitForTimeout(500);
const subcategories = await page.locator("#subcategory option:not([value='']):not([disabled])").allTextContents();
if (subcategories.length) await page.locator("#subcategory").selectOption({ label: subcategories[0].trim() });
await page.locator("#description").fill("A realistic non-sensitive test listing created to verify the authenticated TROVE draft, media, quality, and publication workflow end to end.");
await page.locator("#sku").fill(`BE-NPM-03-${Date.now()}`);
await page.locator("#price").fill("2499");
await page.locator("#quantity").fill("5");
await page.locator("#delivery").fill("Local delivery is normally completed within three to five working days after order confirmation.");
await page.locator("#cancellation").fill("Cancellation is accepted before dispatch. Contact the seller promptly with the order reference.");
await page.locator("#returns").fill("Returns are accepted within seven days for an incorrect or damaged item, subject to inspection.");

const attributeInputs = page.locator("input[id^='attribute-']");
for (let index = 0; index < await attributeInputs.count(); index++) {
  const input = attributeInputs.nth(index);
  if (await input.getAttribute("aria-invalid") === "true") await input.fill("1");
}

await page.locator("input[type='file']").setInputFiles([
  "F:\\CONFLUMIX\\apps\\web\\public\\products\\headphones.jpg",
  "F:\\CONFLUMIX\\apps\\web\\public\\products\\tech.jpg",
]);
await page.getByRole("button", { name: /save draft/i }).click();
await page.getByText(/draft saved successfully/i).waitFor({ timeout: 120_000 });
console.log(`DRAFT_SAVED ${page.url()}`);

const preview = page.getByRole("button", { name: /preview listing/i });
await preview.click();
await page.getByRole("dialog").waitFor();
console.log("PREVIEW_OPENED");
await page.getByRole("button", { name: /close listing preview/i }).click();

await page.getByRole("button", { name: /^publish listing$/i }).click();
await page.waitForURL(/\/new-products\/sell\/[0-9a-f-]+\/quality/, { timeout: 120_000 });
console.log(`QUALITY_PAGE ${page.url()}`);
const publish = page.getByRole("button", { name: /^publish listing$/i });
await publish.waitFor({ state: "visible", timeout: 120_000 });
if (await publish.isDisabled()) {
  const errors = await page.locator(".quality-errors, .quality-summary").allInnerTexts();
  throw new Error(`Quality check blocked publication: ${errors.join(" | ")}`);
}
await publish.click();
await page.getByText(/listing published successfully/i).waitFor({ timeout: 120_000 });
console.log(`PUBLISHED ${page.url()}`);
await page.reload({ waitUntil: "networkidle" });
console.log(`REFRESH_VERIFIED ${page.url()}`);
await page.waitForTimeout(3000);
await context.close();
