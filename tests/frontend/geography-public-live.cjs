// Actual guest pages. Does not authenticate, insert records, or replace API responses.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),{createRequire}=require('node:module');
const root=path.resolve(__dirname,'../..'),dir=path.join(root,'tmp/geography-visual');fs.mkdirSync(dir,{recursive:true});
const{chromium}=createRequire(path.join(root,'tmp/shared-testing/package.json'))('playwright');
(async()=>{const previous=fs.existsSync(path.join(dir,'results.json'))?JSON.parse(fs.readFileSync(path.join(dir,'results.json'),'utf8')):null;const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=previous?.version===2?previous.results:[],errors=[];let blocked=0;
try{const page=await browser.newPage();page.setDefaultTimeout(45000);page.on('pageerror',e=>errors.push(e.message));
 await page.route('**/api/**',r=>['GET','HEAD','OPTIONS'].includes(r.request().method())?r.continue():(blocked++,r.abort()));
 for(const route of ['/','/new-products','/reuse','/tasks','/donations']){
  if(results.filter(r=>r.route===route).length===5)continue;
  await page.setViewportSize({width:1440,height:1000});
  const response=await page.goto('http://localhost:3000'+route,{waitUntil:'domcontentloaded',timeout:120000});assert.equal(response.status(),200,route);
  await page.locator('header .shared-location__trigger').first().waitFor();
  await page.waitForLoadState('networkidle');
  if(route!=='/')await page.locator('.public-category-card').first().waitFor({state:'visible',timeout:60000});
  await page.evaluate(()=>document.fonts.ready);
  for(const width of [1920,1440,1024,768,390]){
   await page.setViewportSize({width,height:1000});
   const dimensions=await page.evaluate(()=>({documentWidth:document.documentElement.scrollWidth,viewport:innerWidth,cards:[...document.querySelectorAll('.public-category-card')].filter(e=>e.getClientRects().length).map(e=>({name:e.querySelector('strong')?.textContent,width:e.getBoundingClientRect().width,height:e.getBoundingClientRect().height,overflow:e.scrollWidth>e.clientWidth+1})),locations:[...document.querySelectorAll('.shared-location__trigger')].filter(e=>e.getClientRects().length).map(e=>({width:e.getBoundingClientRect().width,height:e.getBoundingClientRect().height}))}));
   assert.ok(dimensions.documentWidth<=width+1,`${route} overflow at ${width}`);assert.ok(dimensions.cards.every(c=>!c.overflow&&c.width>=90),`${route} category sizing at ${width}`);
   await page.screenshot({path:path.join(dir,`${route==='/'?'home':route.slice(1)}-${width}.png`)});
   results.push({route,width,dimensions});fs.writeFileSync(path.join(dir,'results.json'),JSON.stringify({version:2,results,errors,blocked,authenticated:'Not exercised'},null,2));
  }
 }
 await page.setViewportSize({width:1440,height:1000});if(page.url()==='about:blank')await page.goto('http://localhost:3000/donations');await page.waitForLoadState('networkidle');await page.locator('header .shared-location__trigger').first().click();
 const dialog=page.getByRole('dialog',{name:'Choose a location'});await dialog.waitFor().catch(async e=>{await page.screenshot({path:path.join(dir,'selector-failure.png')});console.error(JSON.stringify({errors,dialogs:await page.locator('dialog').evaluateAll(nodes=>nodes.map(n=>({html:n.outerHTML,open:n.open}))) }));throw e;});
 await dialog.getByRole('button',{name:/Punjab Province/}).click();await dialog.getByRole('button',{name:'Apply location',exact:true}).click();await page.waitForURL(/locationId=/);
 const id=new URL(page.url()).searchParams.get('locationId');assert.ok(id);
 const trove=page.getByRole('link',{name:'TROVE',exact:true}).first();assert.equal(new URL(await trove.getAttribute('href'),'http://localhost').searchParams.get('locationId'),id);
 await page.screenshot({path:path.join(dir,'applied-scope-1440.png')});
 assert.deepEqual(errors,[]);assert.equal(blocked,0);console.log(`PASS ${results.length} live guest viewport checks and location Apply/navigation checks. Screenshots require visual review; authenticated acceptance not exercised.`);
}finally{await browser.close()}})().catch(e=>{console.error(e);process.exitCode=1});
