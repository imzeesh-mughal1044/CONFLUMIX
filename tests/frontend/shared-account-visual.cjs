// Public live pages plus explicitly controlled account markup. No authenticated acceptance.
const {createRequire}=require('node:module'),path=require('node:path'),fs=require('node:fs'),assert=require('node:assert/strict');
const {chromium}=createRequire(path.resolve('tmp/shared-testing/package.json'))('playwright');
(async()=>{const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=[];fs.mkdirSync('tmp/shared-testing/visual',{recursive:true});try{const page=await browser.newPage();page.setDefaultTimeout(60000);
 for(const [name,route,heading] of [['trove','/new-products','TROVE'],['relay','/reuse','RELAY'],['forge','/tasks','FORGE'],['haven','/donations','Connect Available Resources'],['haven-needs','/donations/needs','Needs']]){
  const response=await page.goto('http://localhost:3000'+route,{waitUntil:'domcontentloaded',timeout:120000});assert.ok(response.status()<400,`${route}: HTTP ${response.status()}`);
  await page.evaluate(()=>document.fonts.ready);
  const body=await page.locator('body').innerText();assert.ok(!body.includes('Something Went Wrong'),`${route} application error`);assert.match(body,new RegExp(heading,'i'));
  for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),`${route} horizontal overflow at ${width}`);await page.screenshot({path:`tmp/shared-testing/visual/${name}-${width}.png`,fullPage:true});}
  results.push(`${route}: live public responsive layouts at five widths`);
 }
 const css=await page.evaluate(()=>Array.from(document.styleSheets).flatMap(s=>{try{return Array.from(s.cssRules).map(r=>r.cssText)}catch{return []}}).join('\n'));
 for(const section of ['activity','transactions','reviews'])for(const state of ['ready','empty','loading','failure']){
  const html=fs.readFileSync(`tmp/shared-testing/render/${section}-${state}.html`,'utf8');await page.setContent(`<html><head><base href="http://localhost:3000"><style>${css}</style></head><body>${html}</body></html>`);
  for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),`${section}/${state} overflow at ${width}`);await page.screenshot({path:`tmp/shared-testing/visual/controlled-${section}-${state}-${width}.png`,fullPage:true});}
 }
 results.push('Controlled activity/transactions/reviews ready, empty, loading and failure layouts at five widths; synthetic React markup, not authenticated pages');fs.writeFileSync('tmp/shared-testing/visual-results.json',JSON.stringify({results,authenticated:'Unavailable: no approved demo configuration'},null,2));console.log(results.join('\n'));
 }finally{await browser.close()}})().catch(error=>{console.error(error);process.exitCode=1});
