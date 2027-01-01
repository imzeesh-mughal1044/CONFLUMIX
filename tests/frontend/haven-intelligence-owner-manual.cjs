/* Existing owner signs in manually. Session/bearer remain memory-only. GET-only QA. */
const {fs,path,chromium}=require('./relay-resale-browser.cjs');
const root=path.resolve('.tmp/haven-intelligence');fs.mkdirSync(root,{recursive:true});
const report={stage:'opening',checks:[],errors:[]};let token=null;
function save(){fs.writeFileSync(path.join(root,'browser-owner.json'),JSON.stringify(report,null,2));}
function check(name,passed,detail){report.checks.push({name,passed,detail});save();if(!passed)throw Error(name);}
(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:false});
try{const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();page.setDefaultTimeout(120000);
 page.on('pageerror',e=>{report.errors.push(e.message);save();});
 page.on('request',request=>{if(request.url().startsWith('http://localhost:5000/')&&request.headers().authorization)token=request.headers().authorization;});
 await page.goto('http://localhost:3000/auth/login?next=%2Fdashboard%2Fdonations%2Fanalytics%3Fsection%3Daudience',{waitUntil:'domcontentloaded'});
 await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));});
 await page.locator('input[name=email]').fill('skill.learn1603@gmail.com');report.stage='awaiting_manual_owner_sign_in';save();
 console.log('HAVEN owner sign-in window ready. Enter the password only in Chrome.');
 await page.waitForURL(url=>url.pathname==='/dashboard/donations/analytics',{timeout:2*60*60*1000});
 async function verifyOwner(){
 await page.goto("http://localhost:3000/dashboard/donations/analytics?section=audience",{waitUntil:"domcontentloaded"});
 await page.locator('.hi-page[aria-busy="false"]').waitFor({timeout:180000});
 check('Organization owner report has no service error',await page.locator('.hi-page [role=alert]').count()===0);
 const identity=await fetch('http://localhost:5000/api/auth/me',{headers:{Authorization:token}});
 check('Actual existing owner identity',identity.status===200&&(await identity.json()).email.toLowerCase()==='skill.learn1603@gmail.com');
 check('Dedicated reach sidebar',await page.locator('#organization-navigation').getByRole('link',{name:'Reach & Engagement',exact:true}).count()===1);
 for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});await page.screenshot({path:path.join(root,`owner-reach-${width}.png`),fullPage:true});check('Owner layout no document overflow '+width,await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1));}
 const tabs=['Overview','Reach & Engagement','Demand & Availability','Matching Intelligence','Contributions & Funding','Fulfillment & Resource Flow','Geographic & Social Impact'];
 for(const tab of tabs){await page.locator('.hi-sections').getByRole('button',{name:tab,exact:true}).click();const heading=page.locator('.hi-page').getByRole('heading',{name:tab==='Overview'?'Recorded outcomes at a glance':tab==='Demand & Availability'?'Resource Demand & Availability':tab,exact:true});await heading.waitFor();check('Organization section '+tab,await heading.isVisible());}
 await page.getByLabel('Analytical theme',{exact:true}).selectOption('dark');await page.screenshot({path:path.join(root,'owner-geography-dark-390.png'),fullPage:true});check('Owner dark theme',await page.locator('.hi-page').getAttribute('data-intelligence-theme')==='dark');
 await page.getByLabel('Analytical theme',{exact:true}).selectOption('light');await page.locator('.hi-sections').getByRole('button',{name:'Overview',exact:true}).click();
 const record=page.locator('.hi-list article button').first();
 if(await record.count()){const title=await record.innerText();await record.click();await page.locator('.hi-page[aria-busy="false"] .hi-detail').waitFor();check('Existing owned need drill',await page.locator('.hi-detail h2').innerText()===title);report.needTitle=title;report.needId=new URL(page.url()).searchParams.get('entityId');save();await page.getByRole('button',{name:'← All owned needs',exact:true}).click();await page.locator('.hi-page[aria-busy="false"]').waitFor();check('Return to owned aggregate',await page.locator('.hi-detail').count()===0);}
 await page.reload();await page.locator('.hi-page[aria-busy="false"]').waitFor();check('Owner report refresh',await page.locator('.hi-page [role=alert]').count()===0);
 check('No owner browser runtime errors',report.errors.length===0);report.stage='passed';save();console.log(`${report.checks.length} genuine HAVEN organization-owner browser checks passed.`);
 }
 while(true){try{await verifyOwner();break;}catch(error){report.attempts??=[];report.attempts.push({checks:report.checks,failure:error.message});report.stage="paused_with_session_preserved";save();console.error("Owner QA paused; signed-in session remains open for a test correction.");const deadline=Date.now()+30*60*1000;while(!fs.existsSync(path.join(root,"retry-owner.signal"))){if(Date.now()>deadline)throw error;await new Promise(resolve=>setTimeout(resolve,500));}fs.unlinkSync(path.join(root,"retry-owner.signal"));report.checks=[];}}
}catch(e){report.stage='failed_or_unavailable';report.failure=e.message;save();throw e;}finally{token=null;await browser.close();}})().catch(e=>{console.error(e.message);process.exitCode=1;});

