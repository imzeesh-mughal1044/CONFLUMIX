/* Controlled renderer QA only. Intercepted fixture responses are never owner acceptance. */
const {fs,path,chromium,login}=require('./relay-resale-browser.cjs');
const root=path.resolve('.tmp/haven-intelligence'),checks=[],errors=[];
const base=JSON.parse(fs.readFileSync(path.join(root,'ISOLATED-renderer-response.json'),'utf8'));
const drill=JSON.parse(fs.readFileSync(path.join(root,'ISOLATED-renderer-drill.json'),'utf8'));
function check(name,passed){checks.push({name,passed});fs.writeFileSync(path.join(root,'browser-ISOLATED-renderer.json'),JSON.stringify({kind:'ISOLATED renderer; not genuine organization-owner acceptance',checks,errors},null,2));if(!passed)throw Error(name);}
(async()=>{const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'});try{
 const context=await browser.newContext({viewport:{width:1440,height:1000}}),page=await context.newPage();page.on('pageerror',e=>errors.push(e.message));
 await login(page,'community','/account');
 await page.route('**/api/haven/organization/me',route=>route.fulfill({json:{organization:{id:'00000000-0000-0000-0000-000000000099',completedAt:'2026-12-01T00:00:00Z',verificationStatus:'unverified',profile:{name:'ISOLATED RENDERER ORGANIZATION'}},eligible:true}}));
 let requests=0,fail=false;
 await page.route('**/api/haven/intelligence?*',async route=>{requests++;if(fail)return route.fulfill({status:503,json:{title:'ISOLATED service failure',detail:'Retry shortly; this is not zero activity.'},headers:{'Retry-After':'2'}});const q=new URL(route.request().url()).searchParams;await route.fulfill({json:q.has('entityId')?drill:base});});
 await page.goto('http://localhost:3000/dashboard/donations/analytics?section=audience',{waitUntil:'domcontentloaded',timeout:120000});
 await page.locator('.hi-page[aria-busy="false"]').waitFor({timeout:120000});check('Fixture organization renderer loaded',await page.getByRole('heading',{name:'Resource & Social Impact Intelligence',exact:true}).isVisible());
 for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});await page.screenshot({path:path.join(root,`ISOLATED-owner-${width}.png`),fullPage:true});check('Fixture no document overflow '+width,await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1));}
 for(const [tab,heading] of [['Overview','Recorded outcomes at a glance'],['Demand & Availability','Resource Demand & Availability'],['Matching Intelligence','Matching Intelligence'],['Contributions & Funding','Contributions & Funding'],['Fulfillment & Resource Flow','Fulfillment & Resource Flow'],['Geographic & Social Impact','Geographic & Social Impact'],['Reach & Engagement','Reach & Engagement']]){await page.locator('.hi-sections').getByRole('button',{name:tab,exact:true}).click();await page.locator('.hi-page').getByRole('heading',{name:heading,exact:true}).waitFor();check('Fixture section '+tab,true);}
 const before=requests;await page.locator('.hi-sections').getByRole('button',{name:'Overview',exact:true}).click();await page.getByRole('heading',{name:'Recorded outcomes at a glance',exact:true}).waitFor();check('Section navigation reuses one response',requests===before);
 await page.locator('.hi-list article button').first().click();await page.locator('.hi-page[aria-busy="false"] .hi-detail').waitFor();check('Fixture drill context',await page.locator('.hi-detail h2').innerText()==='ISOLATED RENDERER need 1');
 await page.getByRole('button',{name:'← All owned needs',exact:true}).click();await page.locator('.hi-page[aria-busy="false"]').waitFor();
 await page.getByLabel('Analytical theme',{exact:true}).selectOption('dark');check('Fixture dark theme',await page.locator('.hi-page').getAttribute('data-intelligence-theme')==='dark');await page.screenshot({path:path.join(root,'ISOLATED-owner-dark-390.png'),fullPage:true});
 await page.getByLabel('Analytical theme',{exact:true}).selectOption('light');
 await page.locator('.hi-extra-filters summary').click();await page.getByLabel('Need',{exact:true}).waitFor({state:'visible'});check('Secondary filters operable',true);
 await page.getByLabel('Need',{exact:true}).focus();check('Native selector keyboard focus',await page.getByLabel('Need',{exact:true}).evaluate(el=>el===document.activeElement));
 fail=true;await page.getByRole('button',{name:'Refresh analysis',exact:true}).click();await page.getByRole('heading',{name:'Intelligence is temporarily unavailable',exact:true}).waitFor();check('Fixture service failure distinct from zero',await page.getByRole('button',{name:'Retry analysis',exact:true}).isVisible());
 fail=false;await page.getByRole('button',{name:'Retry analysis',exact:true}).click();await page.locator('.hi-page[aria-busy="false"]').waitFor();check('Fixture retry recovers',await page.locator('.hi-page [role=alert]').count()===0);
 check('No fixture browser runtime errors',errors.length===0);await context.close();console.log(`${checks.length} isolated HAVEN renderer checks passed; not genuine owner acceptance.`);
}finally{await browser.close();}})().catch(e=>{console.error(e.message);process.exitCode=1;});
