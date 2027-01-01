/* Isolated real-Chrome acceptance. Installs no application dependencies, writes no
   marketplace records. Requires Playwright under tmp/intelligence-testing. */
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),http=require('node:http'),{execFileSync}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),out=path.join(root,'tmp/intelligence-browser');fs.mkdirSync(out,{recursive:true});
const {chromium}=require(path.join(root,'tmp/intelligence-testing/node_modules/playwright'));
const webpack=require(path.join(web,'node_modules/next/dist/compiled/webpack/webpack')).webpack;
const events=[],requests=[],errors=[];let responseStatus=204,configEnabled=false;
const server=http.createServer((req,res)=>{
 if(req.url==='/api/intelligence/engagement/config'){res.setHeader('Content-Type','application/json');res.end(JSON.stringify({enabled:configEnabled}));return;}
 if(req.url==='/api/intelligence/engagement/events'){let text='';req.on('data',chunk=>text+=chunk);req.on('end',()=>{const body=JSON.parse(text);requests.push(body);if(responseStatus===204)events.push(...body.events);res.writeHead(responseStatus);res.end();});return;}
 if(req.url==='/bundle.js'){res.setHeader('Content-Type','text/javascript');res.end(fs.readFileSync(path.join(out,'bundle.js')));return;}
 const css=['src/app/globals.css','src/app/public.css','src/components/intelligence/intelligence.css'].map(p=>fs.readFileSync(path.join(web,p),'utf8').replace(/@import[^;]+;/g,'')).join('\n');
 res.setHeader('Content-Type','text/html');res.end('<!doctype html><html><head><meta name="viewport" content="width=device-width,initial-scale=1"><style>'+css+'\nbody{padding:20px}.test-charts{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,420px),1fr));gap:20px}.baseline-row{display:flex;gap:20px}.baseline-row>div{width:240px}@media(max-width:600px){body{padding:12px}.baseline-row>div{width:calc((100vw - 44px)/2)}}</style></head><body><div id="root"></div><script src="/bundle.js"></script></body></html>');
});
async function main(){await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));const port=server.address().port;
 // Get the baseline with a read-only Git operation. Never mutate repository state.
 fs.writeFileSync(path.join(out,'baseline-product.tsx'),execFileSync('git',['show','HEAD:apps/web/src/components/products/product-card.tsx'],{cwd:root}));
 fs.writeFileSync(path.join(out,'loader.cjs'),`const ts=require(${JSON.stringify(path.join(web,'node_modules/typescript'))});module.exports=function(s){return ts.transpileModule(s,{compilerOptions:{jsx:ts.JsxEmit.ReactJSX,module:ts.ModuleKind.ESNext,target:ts.ScriptTarget.ES2022}}).outputText;}`);
 fs.writeFileSync(path.join(out,'ignore.cjs'),'module.exports=function(){return ""}');
 fs.writeFileSync(path.join(out,'auth.ts'),'export const getAuthClient=()=>({auth:{getSession:async()=>({data:{session:null},error:null}),onAuthStateChange:()=>({data:{subscription:{unsubscribe(){}}}})}});');
 fs.writeFileSync(path.join(out,'commerce.ts'),'export const recordReuseListingView=async()=>{};');
 fs.writeFileSync(path.join(out,'next.tsx'),'import React from "react";export default function Link({children,...props}){return <a {...props}>{children}</a>}');
 fs.writeFileSync(path.join(out,'seller.tsx'),'import React from "react";export const SellerIdentity=({name})=><p>{name}</p>;');
 fs.writeFileSync(path.join(out,'save.tsx'),'import React from "react";export const SaveItemButton=()=> <button>Save Item</button>;');
 await new Promise((resolve,reject)=>webpack({mode:'development',devtool:false,context:root,entry:path.join(__dirname,'intelligence-fixture.tsx'),output:{path:out,filename:'bundle.js',publicPath:'/'},
  resolve:{extensions:['.tsx','.ts','.js'],modules:[path.join(web,'node_modules'),'node_modules'],alias:{'@/lib/auth':path.join(out,'auth.ts'),'@/services/reuse-commerce-api':path.join(out,'commerce.ts'),'@/components/public/seller-identity':path.join(out,'seller.tsx'),'@/components/account/save-item-button':path.join(out,'save.tsx'),'baseline-product':path.join(out,'baseline-product.tsx'),'next/link':path.join(out,'next.tsx'),'next/image':path.join(out,'next.tsx'),'@':path.join(web,'src')}},
  module:{rules:[{test:/\.tsx?$/,exclude:/node_modules/,use:path.join(out,'loader.cjs')},{test:/\.css$/,use:path.join(out,'ignore.cjs')}]},plugins:[new webpack.DefinePlugin({'process.env.NEXT_PUBLIC_API_BASE_URL':JSON.stringify('http://127.0.0.1:'+port)})]},(error,stats)=>error||stats.hasErrors()?reject(error||new Error(stats.toString({all:false,errors:true}))):resolve()));
 const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'});
 let checks=0;const check=(condition,message)=>{assert.ok(condition,message);checks++;};
 try{const disabledContext=await browser.newContext();const disabledPage=await disabledContext.newPage();await disabledPage.goto('http://127.0.0.1:'+port);await disabledPage.waitForTimeout(1400);check(requests.length===0,'disabled collection sends no events');check(await disabledPage.evaluate(()=>!Object.keys(localStorage).some(k=>k.startsWith('conflumix.engagement'))),'disabled collection creates no identifier');await disabledContext.close();configEnabled=true;const context=await browser.newContext({viewport:{width:1440,height:1000}}),page=await context.newPage();page.on('pageerror',error=>errors.push(error.message));
  await page.goto('http://127.0.0.1:'+port);await page.waitForSelector('.recharts-wrapper');
  await page.waitForTimeout(1400);await page.evaluate(()=>window.harness.flushEngagement());
  check(events.some(e=>e.type==='impression'&&e.entityType==='product'),'qualified impression');
  check(!events.some(e=>e.entityType==='task'),'offscreen excluded');
  const impressions=events.filter(e=>e.type==='impression').length;
  await page.evaluate(()=>window.harness.rerender());await page.waitForTimeout(1200);await page.evaluate(()=>window.harness.flushEngagement());
  check(events.filter(e=>e.type==='impression').length===impressions,'rerender deduplication');
  await page.evaluate(()=>window.harness.setShort(true));await page.waitForTimeout(400);await page.evaluate(()=>window.harness.setShort(false));await page.waitForTimeout(1000);await page.evaluate(()=>window.harness.flushEngagement());
  check(!events.some(e=>e.entityType==='need'),'short visibility excluded');
  await page.locator('#visible a').click();await page.evaluate(()=>window.harness.flushEngagement());
  check(events.some(e=>e.type==='listing_click'&&e.impressionId),'trusted click attribution');
  await page.locator('#visible a').click();await page.evaluate(()=>window.harness.flushEngagement());
  check(events.filter(e=>e.type==='listing_click').length===1,'rapid click deduplication');
  check(!events.some(e=>e.type==='detail_view'),'failed or absent detail render excluded');
  await page.evaluate(()=>window.harness.setDetail(true));await page.waitForTimeout(100);await page.evaluate(()=>window.harness.flushEngagement());
  check(events.filter(e=>e.type==='detail_view'&&e.entityType==='resource').length===1,'successful visible detail');
  await page.evaluate(()=>window.harness.setRequest('new'));await page.waitForFunction(()=>document.querySelector('#request-result').textContent==='new');await page.evaluate(()=>window.harness.setRequest('old'));await page.waitForTimeout(20);await page.evaluate(()=>window.harness.setRequest('new'));await page.waitForFunction(()=>document.querySelector('#request-result').textContent==='new');await page.waitForTimeout(300);check(await page.locator('#request-result').innerText()==='new','stale request suppression');
  await page.getByLabel('Reporting period').selectOption('custom');check(await page.getByLabel('From',{exact:true}).isVisible(),'custom date fields');
  await page.getByLabel('Group by').selectOption('weekly');check((await page.locator('#filters-value').innerText()).endsWith('weekly'),'aggregation filtering');
  const dates=await page.evaluate(()=>window.harness.reportingDates({period:'7'},new Date('2026-12-23T20:00:00Z')));check(dates.from==='2026-12-18'&&dates.to==='2026-12-24','Karachi date preset boundary');
  const invalidDate=await page.evaluate(()=>{try{window.harness.reportingDates({period:'custom',from:'2026-02-30',to:'2026-03-01'},new Date('2026-12-24'));return false}catch{return true}});check(invalidDate,'impossible custom date rejected');
  await page.getByRole('button',{name:'Clear filters'}).click();check(await page.locator('#filters-value').innerText()==='30:daily','clear filters');
  for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});await page.waitForTimeout(200);
   check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'no page overflow '+width);
   const sizes=await page.evaluate(()=>['baseline','current'].map(id=>{const e=document.querySelector('#'+id+' article'),r=e.getBoundingClientRect();return {width:r.width,height:r.height,text:e.innerText};}));
   check(JSON.stringify(sizes[0])===JSON.stringify(sizes[1]),'preserved product card '+width);
   await page.screenshot({path:path.join(out,'available-'+width+'.png'),fullPage:true});await page.screenshot({path:path.join(out,'viewport-'+width+'.png')});if(width===390||width===1440)for(const n of [0,1,7,9])await page.locator('figure').nth(n).screenshot({path:path.join(out,'chart-'+n+'-'+width+'.png')});
  }
  await page.setViewportSize({width:1440,height:1000});
  await page.locator('figure').first().locator('.recharts-line-dot').first().hover();await page.waitForTimeout(100);check((await page.locator('figure').first().locator('.recharts-tooltip-wrapper').innerText()).includes('Observed activity'),'interactive trend tooltip');
  for(const status of ['loading','zero_activity','insufficient_data','unavailable','not_applicable','invalid_source']){
   await page.evaluate(status=>window.harness.setStatus(status),status);await page.waitForTimeout(100);
   check(await page.locator('figure').count()===10,'retained chart context '+status);
   check((await page.locator('figure').first().innerText()).includes(status==='unavailable'?'does not mean zero':status==='loading'?'Loading':status==='zero_activity'?'No recorded activity':status==='insufficient_data'?'More observations':status==='not_applicable'?'does not apply':'could not be validated'),'distinct analytical state '+status);
   await page.screenshot({path:path.join(out,status+'.png'),fullPage:true});
  }
  await page.getByRole('button',{name:'Retry analysis'}).first().count();
  await page.evaluate(()=>window.harness.setStatus('unavailable'));await page.getByRole('button',{name:'Retry analysis'}).first().click();check(await page.locator('figure').first().getByText('No recorded activity').count()===0,'retry restores observations');
  const summary=page.locator('figure').first().getByText('View observations and methodology');await summary.focus();await page.keyboard.press('Enter');check(await page.locator('figure').first().locator('table').isVisible(),'keyboard methodology table');
  check(errors.length===0,'no browser exceptions: '+errors.join(';'));
  // A second page shares the first-party ledger. Actual visibility is recorded
  // separately because headless Chrome may keep both documents visible.
  const beforeTabs=events.filter(e=>e.type==='impression'&&e.entityType==='product').length;
  const second=await context.newPage();await second.goto('http://127.0.0.1:'+port);await second.waitForTimeout(1300);await second.evaluate(()=>window.harness.flushEngagement());
  check(events.filter(e=>e.type==='impression'&&e.entityType==='product').length===beforeTabs,'multiple-tab ledger');
  const actualHidden=await page.evaluate(()=>document.hidden);
  await second.close();await page.bringToFront();
  // Controlled visibility transition exercises cancellation in the actual browser
  // even when its headless tab scheduler does not expose a hidden document.
  await page.evaluate(()=>{Object.defineProperty(document,'visibilityState',{configurable:true,value:'hidden'});Object.defineProperty(document,'hidden',{configurable:true,value:true});document.dispatchEvent(new Event('visibilitychange'));window.harness.qualifyEvent('task','00000000-0000-4000-8000-000000000099','detail_view','direct');});
  await page.evaluate(()=>window.harness.flushEngagement());check(!events.some(e=>e.entityType==='task'),'hidden document does not qualify');
  await page.evaluate(()=>{delete document.visibilityState;delete document.hidden;document.dispatchEvent(new Event('visibilitychange'));});
  responseStatus=500;const beforeRetry=requests.length;
  await page.evaluate(()=>{for(let i=100;i<205;i++)window.harness.qualifyEvent('resource','00000000-0000-4000-8000-'+String(i).padStart(12,'0'),'detail_view','other');});
  for(let i=0;i<15;i++)await page.evaluate(()=>window.harness.flushEngagement());
  const retryRequests=requests.slice(beforeRetry),attempts=new Map();for(const r of retryRequests)for(const e of r.events)attempts.set(e.id,(attempts.get(e.id)||0)+1);
  check(attempts.size<=96&&attempts.size>0,'bounded event queue');check([...attempts.values()].every(n=>n<=3),'bounded retries reuse event identifiers');
  check(requests.every(r=>r.events.length<=24&&!('userId'in r)&&r.browserId),'bounded anonymous contract');
  fs.writeFileSync(path.join(out,'results.json'),JSON.stringify({checks,events:events.map(({type,entityType,impressionId})=>({type,entityType,attributed:!!impressionId})),requests:requests.length,errors,actualHiddenTabObserved:actualHidden,fixtureOnly:true},null,2));
  console.log(JSON.stringify({checks,requests:requests.length,events:events.length,screenshots:out}));
 }finally{await browser.close();}
}
main().catch(error=>{console.error(error);process.exitCode=1;}).finally(()=>server.close());
