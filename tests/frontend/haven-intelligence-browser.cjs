/* Genuine existing-account resource-report QA; no event injection or business writes. */
const {fs,path,chromium,login}=require('./relay-resale-browser.cjs');
const root=path.resolve('.tmp/haven-intelligence');fs.mkdirSync(root,{recursive:true});
const checks=[],errors=[],recoveries=[];
function check(name,passed,detail){checks.push({name,passed,detail});fs.writeFileSync(path.join(root,'browser-resource.json'),JSON.stringify({checks,errors,recoveries},null,2));if(!passed)throw Error(name);}
async function oneRetry(page,model,stage){if(await page.locator('.hi-page [role=alert]').count()){recoveries.push({model,stage,initialUnavailable:true,message:(await page.locator('.hi-message').innerText()).slice(0,300)});await page.screenshot({path:path.join(root,`resource-${model}-${stage}-unavailable.png`),fullPage:true});await page.getByRole('button',{name:'Retry analysis',exact:true}).click();await page.locator('.hi-page[aria-busy="false"]').waitFor({timeout:120000});}}
(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
try{for(const model of ['professional','community']){
 const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();page.on('pageerror',e=>errors.push(e.message));
 await login(page,model,'/account');
 await page.goto('http://localhost:3000/account/donations/contributions?tab=analytics',{waitUntil:'domcontentloaded',timeout:120000});
 await page.getByRole('heading',{name:'Resource Engagement & Contributions',exact:true}).waitFor({timeout:120000});
 await page.locator('.hi-page[aria-busy="false"]').waitFor({timeout:120000});
 await oneRetry(page,model,'initial');
 check(model+' genuine report renders',await page.locator('.hi-page').isVisible()&&await page.locator('.hi-page [role=alert]').count()===0);
 for(const width of [1920,1440,1024,768,390]){
   await page.setViewportSize({width,height:1000});await page.screenshot({path:path.join(root,`resource-${model}-${width}.png`),fullPage:true});
   check(model+' no horizontal document overflow '+width,await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1));
 }
 for(const section of ['Reach & Engagement','Contributions & Funding','Overview']){
   await page.locator('.hi-sections').getByRole('button',{name:section,exact:true}).click();
   await page.locator('.hi-page').getByRole('heading',{name:section==='Overview'?'Recorded outcomes at a glance':section,exact:true}).waitFor();
   check(model+' section '+section,true);
 }
 await page.locator('.hi-sections').getByRole('button',{name:'Reach & Engagement',exact:true}).click();
 await page.locator('.hi-page').getByRole('heading',{name:'Reach & Engagement',exact:true}).waitFor();
 await page.getByLabel('Seven-day rolling average',{exact:true}).check();await page.getByLabel('Comparable previous period',{exact:true}).check();
 check(model+' labelled native checkboxes',(await page.getByLabel('Seven-day rolling average',{exact:true}).isChecked())&&(await page.getByLabel('Comparable previous period',{exact:true}).isChecked()));
 await page.getByLabel('Analytical theme',{exact:true}).selectOption('dark');
 await page.locator('.hi-page[data-intelligence-theme="dark"]').waitFor();
 check(model+' scoped dark theme',await page.locator('.hi-page').getAttribute('data-intelligence-theme')==='dark');
 await page.screenshot({path:path.join(root,`resource-${model}-dark-390.png`),fullPage:true});
 await page.getByLabel('Analytical theme',{exact:true}).selectOption('light');
 await page.getByLabel('Reporting period').selectOption('7');await page.locator('.hi-page[aria-busy="false"]').waitFor({timeout:120000});
 check(model+' period filter retained',await page.getByLabel('Reporting period').inputValue()==='7');
 if(model==='professional'){
   const first=page.locator('.hi-list article button').first();
   if(await first.count()){
     const title=await first.innerText();await first.click();await page.locator('.hi-page[aria-busy="false"] .hi-detail').waitFor({timeout:120000});
     check('Resource drill down',await page.locator('.hi-detail h2').innerText()===title);
     await page.getByRole('button',{name:'← All owned resources',exact:true}).click();await page.locator('.hi-page[aria-busy="false"]').waitFor({timeout:120000});
     check('Resource aggregate restored',await page.locator('.hi-detail').count()===0);
   }
 }
 await page.reload();await page.locator('.hi-page[aria-busy="false"]').waitFor({timeout:120000});await oneRetry(page,model,'refresh');check(model+' refresh reads persisted report source',await page.locator('.hi-page [role="alert"]').count()===0);
 await context.close();
}
check('No browser runtime errors',errors.length===0,errors);console.log(`${checks.length} genuine HAVEN resource browser checks passed.`);
}finally{await browser.close();}})().catch(e=>{console.error(e.message);process.exitCode=1;});
