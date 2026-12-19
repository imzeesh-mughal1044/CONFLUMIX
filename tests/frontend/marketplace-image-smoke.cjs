// Real public image requests and browser decoding. No sign-in or operational writes.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),{createRequire}=require('node:module');
const root=path.resolve(__dirname,'../..'),dir=path.join(root,'tmp/image-recovery');fs.mkdirSync(dir,{recursive:true});
const {chromium}=createRequire(path.join(root,'tmp/shared-testing/package.json'))('playwright');
(async()=>{const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'});const results=[];let blockedWrites=0;
try{const page=await browser.newPage({viewport:{width:1440,height:1000}});await page.route('**/api/**',r=>{if(!['GET','HEAD','OPTIONS'].includes(r.request().method())){blockedWrites++;return r.abort()}return r.continue()});
for(const route of ['/new-products','/reuse','/tasks','/donations']){await page.goto('http://localhost:3000'+route,{waitUntil:'networkidle',timeout:90000});
 if(route!=='/tasks')await page.locator('article img').first().waitFor({state:'attached',timeout:30000});
 for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});
  for(const selector of ['.public-logo img','.footer-brand img']){const logo=page.locator(selector);await logo.waitFor();await logo.scrollIntoViewIfNeeded();const decoded=await logo.evaluate(async e=>{await e.decode();return {width:e.naturalWidth,height:e.naturalHeight,src:e.currentSrc}});assert.ok(decoded.width>0&&decoded.height>0,route+' '+selector+' at '+width);assert.equal(new URL(decoded.src).pathname,'/CONFLUMIX_nav.png');results.push({route,viewport:width,kind:'logo',location:selector,...decoded})}
 }
 await page.setViewportSize({width:1440,height:1000});
 if(route!=='/tasks'){const images=page.locator('article img');const count=Math.min(5,await images.count());assert.ok(count>0,route+' needs actual card photos for this regression');
  for(let i=0;i<count;i++){const image=images.nth(i);await image.scrollIntoViewIfNeeded();const decoded=await image.evaluate(async e=>{await e.decode();return {alt:e.alt,width:e.naturalWidth,height:e.naturalHeight}});assert.ok(decoded.width>0&&decoded.height>0);results.push({route,kind:'card',...decoded})}
  await page.screenshot({path:path.join(dir,route.slice(1)+'-cards-after.png'),fullPage:true});
 }
 await page.evaluate(()=>scrollTo(0,0));await page.screenshot({path:path.join(dir,route.slice(1)+'-logo-after.png')});
}
fs.writeFileSync(path.join(dir,'browser-results.json'),JSON.stringify({boundary:'Actual public assets and catalogue images, fresh guest browser; no authenticated testing',results,blockedWrites},null,2));console.log('PASS '+results.filter(r=>r.kind==='logo').length+' responsive logo decodes and '+results.filter(r=>r.kind==='card').length+' actual catalogue card image decodes; blocked writes: '+blockedWrites);
}finally{await browser.close()}})().catch(e=>{console.error(e);process.exitCode=1});
