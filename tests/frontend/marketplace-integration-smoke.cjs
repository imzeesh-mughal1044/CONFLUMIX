// Actual guest pages/public reads; no authenticated acceptance or business writes.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),{createRequire}=require('node:module');
const root=process.cwd(),dir=path.join(root,'tmp/shared-haven-integration/public');fs.mkdirSync(dir,{recursive:true});
const{chromium}=createRequire(path.join(root,'tmp/shared-testing/package.json'))('playwright');
(async()=>{const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=[],errors=[],apiFailures=[],categoryNavigation=[];let blockedWrites=0;
try{const page=await browser.newPage();page.on('pageerror',e=>errors.push(e.message));page.on('response',r=>{if(r.url().includes('/api/')&&r.status()>=500)apiFailures.push({url:new URL(r.url()).pathname,status:r.status()})});
await page.route('**/api/**',r=>['GET','HEAD','OPTIONS'].includes(r.request().method())?r.continue():(blockedWrites++,r.abort()));
const only=process.argv.find(value=>value.startsWith('--only='))?.slice(7);
for(const route of['/','/new-products','/reuse','/tasks','/donations'].filter(route=>!only||route===only)){
 console.log('Checking live landing',route);const response=await page.goto('http://localhost:3000'+route,{waitUntil:'networkidle',timeout:120000});assert.equal(response.status(),200,route);await page.locator('main h1').first().waitFor();
 if(route!=='/')await page.locator('.public-category-card').first().waitFor({timeout:65000});
 for(const width of[1920,1440,1024,768,390]){
  await page.setViewportSize({width,height:1000});await page.waitForTimeout(100);
  const metrics=await page.evaluate(()=>({overflow:document.documentElement.scrollWidth>innerWidth,articles:document.querySelectorAll('article').length,heading:document.querySelector('main h1')?.textContent}));assert.equal(metrics.overflow,false,route+' overflow '+width);
  for(const[selector,href]of[['.header-saved','/account/saved'],['.header-cart','/cart']]){const action=page.locator(selector);assert.equal(await action.isVisible(),true);assert.equal(await action.getAttribute('href'),href)}
  await page.screenshot({path:path.join(dir,(route.slice(1)||'home')+'-'+width+'.png'),fullPage:true});results.push({route,width,...metrics});
 }
 if(route!=='/'){
  const cards=page.locator('.public-category-card');assert.ok(await cards.count()>0,route+' category cards unavailable');const href=await cards.first().getAttribute('href');await cards.first().click();await page.waitForURL(url=>url.pathname+url.search===href,{timeout:60000});
  if(route==='/donations'){const category=new URL(href,'http://localhost').searchParams.get('categoryId'),select=page.locator('section[aria-label="Need filters"] select').first();await select.locator(`option[value="${category}"]`).waitFor({state:'attached',timeout:45000});assert.equal(await select.inputValue(),category)}
  categoryNavigation.push({route,href});
 }
}
assert.deepEqual(errors,[]);assert.deepEqual(apiFailures,[]);assert.equal(blockedWrites,0);
fs.writeFileSync(path.join(dir,only?only.slice(1)+'-results.json':'results.json'),JSON.stringify({boundary:'Actual public landing pages and public API reads; guest; writes intercepted; not authenticated acceptance',results,categoryNavigation,blockedWrites,errors,apiFailures},null,2));console.log('PASS '+results.length+' live landing/viewport cases and'+categoryNavigation.length+' category destinations; no API failures or page exceptions');
}finally{await browser.close()}})().catch(e=>{console.error(e);process.exitCode=1});
