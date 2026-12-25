/* Approved accounts, real browser, read-only commercial acceptance. No payment,
   cart/save mutation, fabricated events, account creation or production fixtures. */
const fs=require('node:fs'),path=require('node:path');
const {chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const root=path.resolve('.tmp/trove-intelligence');fs.mkdirSync(root,{recursive:true});
const env=Object.fromEntries(fs.readFileSync('F:/CONFLUMIX-DEMO/.env','utf8').split(/\r?\n/).filter(l=>l&&!l.startsWith('#')&&l.includes('=')).map(l=>[l.slice(0,l.indexOf('=')),l.slice(l.indexOf('=')+1).trim()]));
const accounts={owner:env,visitor:{...env,...JSON.parse(fs.readFileSync('F:/CONFLUMIX-DEMO/relay/credentials.local.json','utf8'))}};
const baseline=process.argv.includes('--baseline');const checks=[],errors=[];
const check=(name,pass,detail)=>{checks.push({name,pass,detail});fs.writeFileSync(path.join(root,baseline?'baseline.json':'live-results.json'),JSON.stringify({checks,errors},null,2));};
async function login(page,identity,next){await page.goto(`http://localhost:3000/auth/login?next=${encodeURIComponent(next)}`,{timeout:120000});await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));});await page.locator('input[name=email]').fill(accounts[identity].DEMO_EMAIL);await page.locator('input[name=password]').fill(accounts[identity].DEMO_PASSWORD);await page.locator('button[type=submit]').click();await page.waitForURL(`**${next}`,{timeout:90000});}
(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});try{
 const owner=await browser.newContext({viewport:{width:1440,height:1000}});const page=await owner.newPage();let token='';
 page.on('request',r=>{if(r.url().includes('/api/seller/')&&r.headers().authorization)token=r.headers().authorization;});page.on('pageerror',e=>errors.push(e.message.slice(0,250)));
 await login(page,'owner','/dashboard/new-products/products');await page.getByRole('heading',{name:'Manage TROVE Listings',exact:false}).first().waitFor({timeout:60000}).catch(()=>{});await page.waitForTimeout(5000);
 if(baseline){for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});await page.screenshot({path:path.join(root,`baseline-products-${width}.png`),fullPage:true});check(`Baseline ${width}`,true);}return;}
 let response;
 async function go(url){const waiting=page.waitForResponse(r=>r.url().includes('/api/seller/trove/intelligence?')&&r.request().method()==='GET',{timeout:90000});await page.goto(`http://localhost:3000${url}`,{timeout:120000});response=await waiting;await page.waitForTimeout(1500);check('Commercial response',response.status()===200,response.status());return response.status()===200?response.json():null;}
 let data=await go('/dashboard/new-products/analytics?section=audience');if(!data)throw new Error('Commercial API unavailable');
 fs.writeFileSync(path.join(root,'aggregate.private.json'),JSON.stringify(data));
 check('Dedicated audience heading',await page.getByRole('heading',{name:'Audience & Engagement',exact:true}).isVisible());
 check('Private response',response.headers()['cache-control']==='private,no-store');
 check('No raw visitor/customer fields',!/(visitor_key|"visitor"|buyer_contact|address_snapshot|access_token)/.test(JSON.stringify(data)));
 check('Compatible product totals',['impression','listing_click','detail_view'].every(k=>data.products.reduce((s,p)=>s+p.engagement.totals[k],0)===data.audience.totals[k]));
 const selected=data.products.find(p=>p.status==='published'&&p.mediaId)||data.products[0];if(!selected)throw new Error('No authorized product');
 fs.writeFileSync(path.join(root,'manual-product.json'),JSON.stringify({id:selected.id,title:selected.title,url:`/new-products/${selected.id}`}));
 // Genuine visitor card exposure/click/detail. No injected event requests.
 const visitor=await browser.newContext({viewport:{width:1440,height:1000}});const vp=await visitor.newPage();
 await login(vp,'visitor','/new-products/browse');const card=vp.locator(`[data-intelligence-id="${selected.id}"]`).first();
 if(await card.count()){await card.scrollIntoViewIfNeeded();await vp.waitForTimeout(3500);await card.locator(`a[href="/new-products/${selected.id}"]`).first().click();await vp.locator('[data-intelligence-detail]').waitFor({state:'attached',timeout:45000});await vp.waitForTimeout(12000);check('Genuine visitor browse/click/detail',true);}else{await vp.goto(`http://localhost:3000/new-products/${selected.id}`,{timeout:90000});await vp.locator('[data-intelligence-detail]').waitFor({state:'attached',timeout:45000});await vp.waitForTimeout(10000);check('Genuine direct visitor detail',true);}
 await vp.reload();await vp.waitForTimeout(4000);await visitor.close();
 data=await go(`/dashboard/new-products/analytics?section=audience&productId=${selected.id}`);check('Owned drill-down',data?.products.length===1&&data.products[0].id===selected.id);const before=data?.audience.totals;
 await page.goto(`http://localhost:3000/new-products/${selected.id}`,{timeout:90000});await page.locator('[data-intelligence-detail]').waitFor({state:'attached',timeout:45000});await page.waitForTimeout(10000);
 data=await go(`/dashboard/new-products/analytics?section=audience&productId=${selected.id}`);check('Owner self-view excluded',JSON.stringify(before)===JSON.stringify(data?.audience.totals));
 const request=await browser.newContext();const api='http://localhost:5000/api/seller/trove/intelligence';
 for(const [suffix,status] of [['',401]]){const r=await request.request.get(api+suffix);check('Anonymous rejected',r.status()===status,r.status());}
 const bad=await request.request.get(api+'?frequency=bad',{headers:{Authorization:token}});check('Invalid filters rejected',bad.status()===400,bad.status());
 const unknown=await request.request.get(api+'?productId=00000000-0000-4000-8000-000000000001',{headers:{Authorization:token}});check('Foreign/unknown product rejected',unknown.status()===404,unknown.status());
 const py=await request.request.post('http://127.0.0.1:8000/v1/trove/commercial-intelligence',{data:{}});check('Python requires server key',py.status()===401,py.status());await request.close();
 await go('/dashboard/new-products/analytics?section=audience');
 for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});await page.waitForTimeout(400);check(`No page overflow ${width}`,await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));await page.screenshot({path:path.join(root,`audience-${width}.png`),fullPage:true});}
 await page.setViewportSize({width:1440,height:1000});
 for(const section of ['products','sales','inventory','pricing','categories']){await page.getByRole('navigation',{name:'TROVE analytics sections'}).getByRole('button',{name:section==='products'?'Product Performance':section==='sales'?'Sales & Revenue':section==='inventory'?'Inventory':section==='pricing'?'Pricing Intelligence':'Category & Market Insights',exact:true}).click();await page.waitForTimeout(600);check(`${section} no overflow`,await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));await page.screenshot({path:path.join(root,`${section}-1440.png`),fullPage:true});}
 check('No runtime browser errors',errors.length===0,errors);
 }finally{await browser.close();if(checks.some(c=>!c.pass))process.exitCode=1;console.log(JSON.stringify({checks:checks.length,failed:checks.filter(c=>!c.pass),errors}));}})().catch(e=>{console.error(e.message);process.exitCode=1;});
