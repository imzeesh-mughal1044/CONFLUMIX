// Genuine public catalogue interaction. No authentication, business mutation or mocked data.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),{createRequire}=require('node:module');
const root=path.resolve(__dirname,'../..'),{chromium}=createRequire(path.join(root,'tmp/shared-testing/package.json'))('playwright');
(async()=>{const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=[],dir=path.join(root,'tmp/geography-selector');fs.mkdirSync(dir,{recursive:true});
try{const page=await browser.newPage();page.setDefaultTimeout(45000);const errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.goto('http://localhost:3000/donations',{waitUntil:'networkidle',timeout:120000});
 for(const width of [1920,1440,1024,768,390]){
  await page.setViewportSize({width,height:1000});
  if(width<=600)await page.locator('.menu-toggle').click();
  const trigger=page.locator('.shared-location__trigger:visible').first();await trigger.click();
  const modal=page.getByRole('dialog',{name:'Choose a location'});await modal.waitFor();
  const input=modal.getByRole('searchbox',{name:'Search locations'});await input.fill('Lahore');
  await modal.locator('.shared-location__options button').first().waitFor();
  const dimensions=await modal.evaluate(e=>({width:e.getBoundingClientRect().width,height:e.getBoundingClientRect().height,overflow:e.scrollWidth>e.clientWidth+1,documentOverflow:document.documentElement.scrollWidth>innerWidth}));
  assert.ok(dimensions.width<=width&&dimensions.width>=280);assert.equal(dimensions.overflow,false);assert.equal(dimensions.documentOverflow,false);
  await input.press('ArrowDown');assert.ok(await page.locator('.shared-location__options button').first().evaluate(e=>e===document.activeElement));
  await page.screenshot({path:path.join(dir,`search-${width}.png`)});
  await page.keyboard.press('Escape');await modal.waitFor({state:'hidden'});assert.ok(await trigger.evaluate(e=>e===document.activeElement));
  if(width<=600){await page.getByRole('dialog',{name:'Navigation menu'}).waitFor();await page.keyboard.press('Escape');}
  results.push({width,...dimensions});
 }
 assert.deepEqual(errors,[]);fs.writeFileSync(path.join(dir,'results.json'),JSON.stringify({results,errors,boundary:'Public master catalogue only; no authenticated persistence acceptance'},null,2));console.log(`PASS ${results.length} live selector search, dimensions, keyboard focus and Escape/mobile-drawer cases.`);
}finally{await browser.close()}})().catch(e=>{console.error(e);process.exitCode=1});
