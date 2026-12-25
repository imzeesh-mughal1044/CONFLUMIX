/* Read-only live acceptance plus clearly labelled isolated response fixtures.
   Fixtures are intercepted in this closed browser context only; no production
   event, business, financial or historical data is written. */
const fs=require('node:fs'),path=require('node:path');
const {chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const root=path.resolve('.tmp/trove-intelligence');fs.mkdirSync(root,{recursive:true});
const env=Object.fromEntries(fs.readFileSync('F:/CONFLUMIX-DEMO/.env','utf8').split(/\r?\n/).filter(l=>l&&!l.startsWith('#')&&l.includes('=')).map(l=>[l.slice(0,l.indexOf('=')),l.slice(l.indexOf('=')+1).trim()]));
const buyer={...env,...JSON.parse(fs.readFileSync('F:/CONFLUMIX-DEMO/relay/credentials.local.json','utf8'))};
const conversionOnly=process.argv.includes('--conversion-only');const checks=[],errors=[];const check=(name,pass,detail)=>{checks.push({name,pass,detail});fs.writeFileSync(path.join(root,conversionOnly?'conversion-results.json':'supplement-results.json'),JSON.stringify({checks,errors},null,2));};
async function login(p,a,next){await p.goto(`http://localhost:3000/auth/login?next=${encodeURIComponent(next)}`,{timeout:120000});await p.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));});await p.locator('input[name=email]').fill(a.DEMO_EMAIL);await p.locator('input[name=password]').fill(a.DEMO_PASSWORD);await p.locator('button[type=submit]').click();await p.waitForURL(`**${next}`,{timeout:90000});}
(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});try{
 const context=await browser.newContext({viewport:{width:1440,height:1000}});const p=await context.newPage();let token='',requests=0;
 p.on('request',r=>{if(r.headers().authorization&&r.url().includes('localhost:5000'))token=r.headers().authorization;if(r.url().includes('/api/seller/trove/intelligence?'))requests++;});p.on('pageerror',e=>errors.push(e.message.slice(0,200)));
 await login(p,env,'/dashboard/new-products/analytics');await p.getByRole('button',{name:'Refresh analysis',exact:true}).waitFor({timeout:90000});await p.waitForTimeout(2500);
 const api='http://localhost:5000/api/seller/trove/intelligence';
 if(conversionOnly){
  const fixture=fs.readFileSync(path.join(root,'isolated-fixture.json'),'utf8');await p.route('**/api/seller/trove/intelligence?**',r=>r.fulfill({status:200,contentType:'application/json',body:fixture}));
  await p.goto('http://localhost:3000/dashboard/new-products/analytics?section=sales',{timeout:120000});await p.getByText('Activity-stage comparison',{exact:true}).waitFor({timeout:60000});
  const chart=p.locator('figure').filter({has:p.getByRole('heading',{name:'Independent activity stages',exact:true})});
  check('Shared activity comparison rendered',await chart.isVisible());check('No sequential funnel claim',await p.getByText('Linked visitor funnel',{exact:true}).count()===0);
  const labels=await chart.textContent()??"";check('All independent stage labels present',['Impressions','Listing clicks','Detail views','Cart lines now','Placed orders','Completed orders'].every(label=>labels.includes(label)));
  for(const width of [1920,1440,1024,768,390]){await p.setViewportSize({width,height:1000});await p.waitForTimeout(500);await chart.evaluate(n=>n.scrollIntoView({block:'center'}));check(`Shared conversion layout ${width}`,await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));await chart.screenshot({path:path.join(root,`isolated-shared-conversion-${width}.png`)});}
  check('Shared conversion runtime clean',errors.length===0,errors);return;
 }

 const response=await context.request.get(api,{headers:{Authorization:token}});check('Latest live API',response.status()===200,response.status());if(response.status()!==200)throw new Error('Read-only adapter unavailable');const data=await response.json();
 check('Latest commercial trends contract',!!data.commercialTrends?.revenue&&!!data.audience.ctrComparison);
 // Hosted audit confirms one active TROVE shop. Do not mislabel an owned
 // product as foreign or claim a second-seller acceptance test was available.
 const coverage={secondActiveTroveSeller:'Unavailable: hosted data has one active TROVE shop; no account or membership created.'};
 fs.writeFileSync(path.join(root,'coverage.json'),JSON.stringify(coverage,null,2));
 for(const query of ['?from=2026-12-31','?from=2026-12-24&to=2026-12-01','?from=2024-01-01&to=2026-12-01','?status=invalid','?productId=bad','?sellerId=other']){const r=await context.request.get(api+query,{headers:{Authorization:token}});check('Filter boundary '+query,r.status()===400,r.status());}
 const bctx=await browser.newContext();const bp=await bctx.newPage();let btoken='';bp.on('request',r=>{if(r.url().includes('localhost:5000')&&r.headers().authorization)btoken=r.headers().authorization;});await login(bp,buyer,'/new-products/browse');await bp.waitForTimeout(3000);const denied=await bctx.request.get(api,{headers:{Authorization:btoken}});check('Non-TROVE visitor rejected',denied.status()===403,denied.status());await bctx.close();
 const foreignRead=await context.request.get(api+'?productId=997dd0a1-4b1c-5ebd-b373-4f816ed6d9f1',{headers:{Authorization:btoken}});
 check('Visitor cannot read actual seller product analytics',foreignRead.status()===403,foreignRead.status());
 const nav=p.getByRole('navigation',{name:'TROVE analytics sections'});
 const before=requests;await nav.getByRole('button',{name:'Audience & Engagement',exact:true}).click();await p.waitForTimeout(400);await nav.getByRole('button',{name:'Product Performance',exact:true}).click();await p.waitForTimeout(400);check('Section changes reuse loaded response',requests===before,{before,after:requests});
 // Genuine empty scope via actual source status filter, then clear.
 const emptyWait=p.waitForResponse(r=>r.url().includes('/api/seller/trove/intelligence?')&&r.url().includes('status=archived'),{timeout:90000});await p.getByLabel(/^Product status/).selectOption('archived');const emptyResponse=await emptyWait;const emptyData=await emptyResponse.json();await p.getByText('No matching products in this scope.').waitFor({timeout:15000});check('Genuine empty scope',emptyResponse.status()===200&&emptyData.products.length===0);await p.screenshot({path:path.join(root,'live-empty.png'),fullPage:true});await p.getByRole('button',{name:'Clear filters',exact:true}).click();await p.waitForTimeout(3000);
 // Date filter controls and stale-response cancellation use actual API requests.
 await p.getByLabel(/^Reporting period/).selectOption('custom');await p.getByLabel('From',{exact:true}).fill('2026-12-01');const dateWait=p.waitForResponse(r=>r.url().includes('/api/seller/trove/intelligence?')&&r.url().includes('to=2026-12-02'),{timeout:90000});await p.getByLabel('Through',{exact:true}).fill('2026-12-02');const dated=await (await dateWait).json();check('Custom date period applied',dated.period.start.startsWith('2026-11-30T19:00')&&dated.period.endExclusive.startsWith('2026-12-02T19:00'));
 await p.getByRole('button',{name:'Clear filters',exact:true}).click();await p.waitForTimeout(2500);
 // Local network failure fixture; no fake server records.
 await p.route('**/api/seller/trove/intelligence?**',r=>r.fulfill({status:503,contentType:'application/json',body:'{"status":"unavailable"}'}));await p.getByRole('button',{name:'Refresh analysis',exact:true}).click();await p.getByRole('button',{name:'Retry intelligence',exact:true}).waitFor();check('Unavailable distinct from zero',await p.getByRole('alert').filter({hasText:'temporarily unavailable'}).isVisible());await p.screenshot({path:path.join(root,'isolated-network-error.png'),fullPage:true});await p.unroute('**/api/seller/trove/intelligence?**');await p.getByRole('button',{name:'Retry intelligence',exact:true}).click();await p.waitForTimeout(3500);
 // Actual read-only regression navigation. Never place an order or submit payment.
 for(const route of ['/dashboard/new-products/products','/dashboard/new-products/orders','/new-products/browse','/new-products/cart']){const r=await p.goto('http://localhost:3000'+route,{timeout:120000});check('Regression route '+route,r?.status()===200,r?.status());}
 // Synthetic response fixture exclusively for chart/layout acceptance, visibly labelled.
 const fixture=fs.readFileSync(path.join(root,'isolated-fixture.json'),'utf8');await p.route('**/api/seller/trove/intelligence?**',r=>r.fulfill({status:200,contentType:'application/json',body:fixture}));
 await p.goto('http://localhost:3000/dashboard/new-products/analytics?section=products',{timeout:120000});await p.getByRole('heading',{name:'Product performance',exact:true}).waitFor({timeout:60000});await p.waitForTimeout(2500);
 await p.evaluate(()=>{const b=document.createElement('p');b.textContent='ISOLATED COMPONENT FIXTURE — NOT MARKETPLACE DATA';b.style.cssText='position:fixed;top:0;left:0;z-index:2147483647;background:#fff3cd;padding:8px;font-weight:bold;pointer-events:none';document.body.append(b);});
 const names=['Audience & Engagement','Product Performance','Sales & Revenue','Inventory','Pricing Intelligence','Category & Market Insights'];
 for(const width of [1920,1440,1024,768,390]){await p.setViewportSize({width,height:1000});for(const name of names){await p.getByRole('navigation',{name:'TROVE analytics sections'}).getByRole('button',{name,exact:true}).click();await p.waitForTimeout(200);check(`Isolated ${name} overflow ${width}`,await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));const chart=p.locator('.intelligence-chart').first();await chart.evaluate(n=>n.scrollIntoView({block:'center'}));await p.waitForTimeout(300);await p.screenshot({path:path.join(root,`fixture-${name.replace(/\W/g,'_')}-${width}.png`)});}}
 await p.setViewportSize({width:1440,height:1000});await p.getByRole('navigation',{name:'TROVE analytics sections'}).getByRole('button',{name:'Product Performance',exact:true}).click();await p.getByRole('button',{name:'Isolated fixture 4 · Top performers',exact:true}).waitFor({timeout:15000});check('Four defensible fixture groups',await p.getByRole('button',{name:/Isolated fixture.*(Top performers|Hidden gems|Needs attention|Low engagement)/}).count()===4);
 const point=p.locator('.recharts-scatter-symbol').first();if(await point.count()){await point.hover();check('Matrix tooltip identifies product',await p.locator('.intelligence-point-tooltip').isVisible());}
 check('No browser runtime errors',errors.length===0,errors);
 }finally{await browser.close();if(checks.some(c=>!c.pass))process.exitCode=1;console.log(JSON.stringify({checks:checks.length,failed:checks.filter(c=>!c.pass),errors}));}})().catch(e=>{console.error(e.message);process.exitCode=1;});
