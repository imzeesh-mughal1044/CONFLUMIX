/* Real read-only UI acceptance. No synthetic events are submitted by this runner. */
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('../../tmp/intelligence-testing/node_modules/playwright');
const dir = path.resolve('.tmp/intelligence-persistence');
const selectedSurface=process.argv.find(a=>a.startsWith('--surface='))?.split('=')[1];
const selectedIdentity=process.argv.find(a=>a.startsWith('--identity='))?.split('=')[1];
const resume=process.argv.includes('--authenticated')||!!selectedSurface;
const evidence = resume?JSON.parse(fs.readFileSync(path.join(dir,'browser-results.json'),'utf8')):{ startedAt: new Date().toISOString(), surfaces: [], checks: [], errors: [] };
const privateData = resume?JSON.parse(fs.readFileSync(path.join(dir,'browser.private.json'),'utf8')):{ batches: [], tokens: {}, entities: [] };
const env = Object.fromEntries(fs.readFileSync('F:/CONFLUMIX-DEMO/.env','utf8').split(/\r?\n/).filter(l=>l && !l.startsWith('#') && l.includes('=')).map(l=>[l.slice(0,l.indexOf('=')),l.slice(l.indexOf('=')+1).trim()]));
const accounts = { owner: env, visitor: {...env, ...JSON.parse(fs.readFileSync('F:/CONFLUMIX-DEMO/relay/credentials.local.json','utf8'))} };
const routes = [['TROVE','/new-products/browse'],['RELAY Professional','/reuse/browse'],['RELAY Community','/reuse/community'],['FORGE','/tasks/browse'],['HAVEN needs','/donations/needs'],['HAVEN resources','/donations/resources']];
function persist(){fs.mkdirSync(dir,{recursive:true});fs.writeFileSync(path.join(dir,'browser.private.json'),JSON.stringify(privateData));fs.writeFileSync(path.join(dir,'browser-results.json'),JSON.stringify(evidence,null,2));}
function check(name,pass,detail){evidence.checks.push({name,pass,detail});persist();}
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 try {
  for (const identity of (selectedIdentity?[selectedIdentity]:resume?['owner','visitor']:['anonymous','owner','visitor'])) {
   const context=await browser.newContext({viewport:{width:1440,height:1000}});
   const page=await context.newPage();
   page.on('request',r=>{if(r.url().endsWith('/api/intelligence/engagement/events')) { const body=r.postDataJSON();privateData.batches.push({identity,body}); const h=r.headers();if(h.authorization)privateData.tokens[identity]=h.authorization;persist(); }});
   page.on('response',r=>{if(r.url().endsWith('/api/intelligence/engagement/events')) {check(`${identity} browser ingestion`,r.status()===204,r.status());}});
   page.on('pageerror',e=>{evidence.errors.push({identity,message:e.message.slice(0,180)});persist();});
   if(identity!=='anonymous'){
    await page.goto('http://localhost:3000/auth/login?next=%2Fnew-products%2Fbrowse',{timeout:120000,waitUntil:'domcontentloaded'});
    // SSR form controls can be visible before React attaches submit handlers.
    await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));},{timeout:45000});
    await page.locator('input[name=email]').fill(accounts[identity].DEMO_EMAIL);
    await page.locator('input[name=password]').fill(accounts[identity].DEMO_PASSWORD);
    await page.locator('button[type=submit]').click();
    await page.waitForURL('**/new-products/browse',{timeout:90000});
    check(`${identity} genuine UI login`,true);
   }
   for(const [name,route] of routes){
    if(selectedSurface&&name.replace(/\W/g,'_')!==selectedSurface)continue;
    try {
     await page.goto(`http://localhost:3000${route}`,{timeout:120000,waitUntil:'domcontentloaded'});
     const card=page.locator('[data-intelligence-entity]').first();
     try {await card.waitFor({state:'visible',timeout:15000});}
     catch(e){const retry=page.getByRole('button',{name:'Retry',exact:true});if(!await retry.count())throw e;await retry.click();await card.waitFor({state:'visible',timeout:45000});check(`${identity} ${name} transient error retry recovered`,true);}
     await card.scrollIntoViewIfNeeded();await page.waitForTimeout(3800);
     const entity=await card.evaluate(n=>({type:n.dataset.intelligenceEntity,id:n.dataset.intelligenceId,href:n.dataset.intelligenceHref}));
     privateData.entities.push({identity,name,...entity});
     const stable=page.locator(`[data-intelligence-entity][data-intelligence-id="${entity.id}"]`).first();
     const title=stable.locator('h3 a');
     const link=await title.count()?title.first():stable.locator(`a[href="${entity.href}"]`).first();
     // Actual trusted browser activation; no dispatchEvent or instrumentation API.
     if(await stable.evaluate(n=>n.tagName==='A')) await stable.click({timeout:10000}); else await link.click({timeout:10000});
     await page.locator('[data-intelligence-detail]').waitFor({state:'attached',timeout:45000});
     await page.waitForTimeout(3500);
     const deadline=Date.now()+40000;
     while(Date.now()<deadline){
      const observed=privateData.batches.filter(x=>x.identity===identity).flatMap(x=>x.body.events).filter(x=>x.entityId===entity.id);
      if(['impression','listing_click','detail_view'].every(t=>observed.some(e=>e.type===t)))break;
      await page.waitForTimeout(300);
     }
     // Await completion of keepalive ingestion before the deliberate hard refresh.
     await page.waitForTimeout(10000);
     const before=privateData.batches.filter(x=>x.identity===identity).flatMap(x=>x.body.events).filter(x=>x.entityId===entity.id);
     const surface={identity,name,path:route,detailPath:entity.href,entityType:entity.type,entityId:entity.id,events:[...new Set(before.map(x=>x.type))],overflow:await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth)};
     evidence.surfaces.push(surface);check(`${identity} ${name} card and detail`,['impression','listing_click','detail_view'].every(x=>surface.events.includes(x)),surface.events);
     await page.reload({waitUntil:'domcontentloaded'});await page.waitForTimeout(3000);
     const after=privateData.batches.filter(x=>x.identity===identity).flatMap(x=>x.body.events).filter(x=>x.entityId===entity.id&&x.type==='detail_view');
     check(`${identity} ${name} refresh dedup`,after.length===1,after.length);
     if(identity==='anonymous')await page.screenshot({path:path.join(dir,`${entity.type}-${name.replace(/\W/g,'_')}.png`),fullPage:true});
    } catch(e){await page.screenshot({path:path.join(dir,`failed-${identity}-${name.replace(/\W/g,'_')}.png`)});check(`${identity} ${name} acceptance`,false,e.message);}
   }
   await context.close();
  }
 } finally {await browser.close();evidence.finishedAt=new Date().toISOString();persist();}
 console.log(JSON.stringify({surfaces:evidence.surfaces.length,checks:evidence.checks.length,failed:evidence.checks.filter(x=>!x.pass),errors:evidence.errors}));
})().catch(e=>{persist();console.error(e.message);process.exitCode=1;});
