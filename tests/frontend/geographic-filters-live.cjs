// Genuine guest pages and responses only. This does not prove authenticated authoring.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),{createRequire}=require('node:module');
const root=path.resolve(__dirname,'../..'),dir=path.join(root,'tmp/geographic-filters-visual');fs.mkdirSync(dir,{recursive:true});
const {chromium}=createRequire(path.join(root,'tmp/shared-testing/package.json'))('playwright');
(async()=>{const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=[],errors=[],failures=[];
try{const page=await browser.newPage();page.setDefaultTimeout(60000);page.on('pageerror',error=>errors.push(error.message));
await page.route('**/api/**',route=>['GET','HEAD','OPTIONS'].includes(route.request().method())?route.continue():route.abort());
page.on('response',response=>{if(response.url().includes('/api/')&&response.status()>=500)failures.push({url:response.url(),status:response.status()});});
for(const route of ['/new-products/browse','/reuse/browse','/tasks/browse','/donations/needs','/donations/resources']){
 await page.setViewportSize({width:1440,height:1000});const response=await page.goto('http://localhost:3000'+route,{waitUntil:'networkidle',timeout:120000});assert.equal(response.status(),200,route);
 await page.locator('main .shared-location__trigger').first().waitFor();await page.evaluate(()=>document.fonts.ready);
 // networkidle alone can precede delayed hydration/effects in the development build.
 // Reject skeleton/loading-only screenshots as evidence of populated layout.
 await page.waitForFunction(()=>!document.querySelector('main [aria-busy="true"]')&&![...document.querySelectorAll('main [role="status"],main .browse-analytics-summary')].some(element=>/Loading|Calculating catalogue/.test(element.textContent||'')),{},{timeout:120000});
 if(route==='/donations/needs')await page.locator('.haven-management-results').waitFor();
 if(route==='/donations/resources')await page.locator('.haven-donor-results').waitFor();
 for(const width of [1920,1440,1024,768,390]){
  await page.setViewportSize({width,height:1000});
  const dimensions=await page.evaluate(()=>({documentWidth:document.documentElement.scrollWidth,viewport:innerWidth,controls:[...document.querySelectorAll('main .shared-location__trigger, main select[data-shared-control]')].filter(element=>element.getClientRects().length).map(element=>({tag:element.tagName,width:element.getBoundingClientRect().width,height:element.getBoundingClientRect().height,overflow:element.scrollWidth>element.clientWidth+2})),alerts:[...document.querySelectorAll('main [role="alert"]')].map(element=>element.textContent)}));
  assert.ok(dimensions.documentWidth<=width+1,JSON.stringify({route,width,dimensions}));assert.ok(dimensions.controls.every(control=>control.width>=90&&control.height>=40&&!control.overflow),JSON.stringify({route,width,dimensions}));
  await page.screenshot({path:path.join(dir,`${route.slice(1).replaceAll('/','-')}-${width}.png`),fullPage:true});results.push({route,width,dimensions});
  fs.writeFileSync(path.join(dir,'results.json'),JSON.stringify({kind:'live public filters; not authenticated acceptance',results,errors,failures},null,2));
 }
}
assert.deepEqual(errors,[]);assert.deepEqual(failures,[]);console.log(`PASS ${results.length} live geographic filter viewport checks with genuine public responses.`);
}finally{await browser.close()}})().catch(error=>{console.error(error);process.exitCode=1});
