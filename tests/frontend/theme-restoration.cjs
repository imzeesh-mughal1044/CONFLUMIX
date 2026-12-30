// Read-only UI acceptance. No marketplace mutations or session exports.
const assert=require('node:assert/strict');
const {fs,path,chromium,login}=require('./relay-resale-browser.cjs');
const publicOnly=process.argv.includes('--public-only');
const group=process.argv.find(x=>x.startsWith('--group='))?.slice(8);
const output=path.resolve('.tmp/theme-restoration/'+(group|| (publicOnly?'public':'site')));fs.mkdirSync(output,{recursive:true});
const results=[],errors=[];
async function capture(page,name){
 await page.waitForFunction(()=>!(/\bLoading\b/i.test(document.body.innerText)),undefined,{timeout:60000}).catch(()=>{});
 for(const colorScheme of ['light','dark']){
  await page.emulateMedia({colorScheme});
  for(const width of [1920,1440,1024,768,390]){
   await page.setViewportSize({width,height:1000});await page.waitForTimeout(150);
   const metrics=await page.evaluate(()=>({overflow:document.documentElement.scrollWidth>innerWidth,body:getComputedStyle(document.body).backgroundColor,heading:document.querySelector('h1')?.textContent,forms:document.querySelectorAll('input,select,textarea').length,tables:document.querySelectorAll('table').length,cards:document.querySelectorAll('article').length,footer:!!document.querySelector('footer'),loading:/\bLoading\b/i.test(document.body.innerText)}));
   results.push({name,width,colorScheme,...metrics});
   await page.screenshot({path:path.join(output,`${name}-${colorScheme}-${width}.png`),fullPage:true});
  }
 }
 fs.writeFileSync(path.join(output,'results.json'),JSON.stringify({results,errors},null,2));
}
async function theme(page,url,selector,label){
 await page.goto('http://localhost:3000'+url,{waitUntil:'domcontentloaded'});
 const panel=page.locator(selector).first(),control=page.getByRole('combobox',{name:label,exact:true});
 await control.waitFor({timeout:90000});
 for(const value of ['light','dark','auto']){
  await page.waitForFunction(label=>[...document.querySelectorAll('select')].some(e=>e.getAttribute('aria-label')===label&&Object.keys(e).some(k=>k.startsWith('__reactProps$')&&typeof e[k].onChange==='function')),label);
  await control.selectOption(value);await page.emulateMedia({colorScheme:'dark'});
  const expected=value==='light'?'#ffffff':'#1c3031';
  await page.waitForFunction(({selector,value})=>{const p=document.querySelector(selector);return p&&(p.dataset.theme||p.dataset.intelligenceTheme)===value;},{selector,value});
  assert.equal(await panel.evaluate(e=>getComputedStyle(e).getPropertyValue('--surface').trim()),expected,`${url}: ${value} analytical surface`);
  const sidebar=page.locator('.seller-sidebar');if(await sidebar.count())assert.equal(await sidebar.evaluate(e=>getComputedStyle(e).backgroundColor),'rgb(255, 255, 255)');
  await page.reload({waitUntil:'domcontentloaded'});await control.waitFor();
  await page.waitForFunction(({selector,value})=>{const p=document.querySelector(selector);return p&&(p.dataset.theme||p.dataset.intelligenceTheme)===value;},{selector,value});
  results.push({name:url,theme:value,refreshPersistence:true});
  console.log(label+' '+value+' switching and refresh passed');
 }
 await capture(page,url.includes('tasks')?'forge-analytics':'haven-analytics');
}
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 try{
  const context=await browser.newContext({viewport:{width:1440,height:1000}});
  // Inspect notification presentation without persisting seen/read transitions.
  await context.route('**/api/notifications/**',r=>r.request().method()==='GET'?r.continue():r.fulfill({status:204}));
  await context.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
  await context.route('**/api/reuse/listings/*/view',r=>r.fulfill({status:204}));
  const page=await context.newPage();
  page.on('pageerror',e=>errors.push(e.message));
  page.on('console',m=>{if(m.type()==='error'&&/hydration|hydrated|server rendered html/i.test(m.text()))errors.push({page:new URL(page.url()).pathname,message:m.text().split('\n')[0].slice(0,250)});});
  page.setDefaultTimeout(90000);
  const publicPages=[['home','/'],['trove-public','/new-products'],['relay-public','/reuse'],['forge-public','/tasks'],['haven-public','/donations'],['trove-browse','/new-products/browse'],['relay-browse','/reuse/browse'],['resources-public','/donations/resources'],['login-form','/auth/login']];
  const selected=group?.startsWith('public')?publicPages.slice((Number(group.slice(-1))-1)*3,Number(group.slice(-1))*3):group?[]:publicPages;
  for(const [name,url]of selected){
   await page.goto('http://localhost:3000'+url,{waitUntil:'domcontentloaded',timeout:90000});await page.waitForTimeout(800);await capture(page,name);console.log(name+' captured');
   if(name==='trove-browse'||name==='relay-browse'){
    const prefix=name==='trove-browse'?'/new-products/':'/reuse/';
    const href=await page.locator(`a[href^="${prefix}"]`).evaluateAll((es,p)=>es.map(e=>e.getAttribute('href')).find(h=>new RegExp('^'+p+'[0-9a-f-]{36}$').test(h)),prefix);
    if(href){await page.goto('http://localhost:3000'+href,{waitUntil:'domcontentloaded'});await capture(page,name+'-detail');}
   }
  }
  if(publicOnly||group?.startsWith('public')){await context.close();return;}
  await login(page,'community',group==='analytics'?'/dashboard/tasks/publisher/analytics':'/account/profile');
  if(group!=='analytics'){
   await page.waitForTimeout(700);await capture(page,'account-profile');
   await page.goto('http://localhost:3000/account/notifications',{waitUntil:'domcontentloaded'});await capture(page,'notifications');
   await page.setViewportSize({width:390,height:1000});await page.getByRole('button',{name:'Open navigation',exact:true}).click();
   await page.getByRole('dialog',{name:'Navigation menu'}).waitFor();await page.screenshot({path:path.join(output,'mobile-navigation-open.png')});await page.keyboard.press('Escape');
   assert.equal(await page.getByRole('dialog',{name:'Navigation menu'}).count(),0);
   await page.setViewportSize({width:1440,height:1000});await page.getByLabel('User account menu',{exact:true}).click();await page.screenshot({path:path.join(output,'account-dropdown.png')});await page.keyboard.press('Escape');
   results.push({name:'mobile-dialog-and-account-dropdown',passed:true});
   if(group==='account'){await context.close();return;}
  }
  await theme(page,'/dashboard/tasks/publisher/analytics','.fi-page','Chart appearance');
  await page.getByRole('combobox',{name:'Chart appearance',exact:true}).selectOption('dark');
  await page.goto('http://localhost:3000/new-products',{waitUntil:'domcontentloaded'});await page.goto('http://localhost:3000/dashboard/tasks/publisher/analytics',{waitUntil:'domcontentloaded'});
  await page.waitForFunction(()=>document.querySelector('.fi-page')?.dataset.theme==='dark');results.push({name:'cross-marketplace-theme-persistence',passed:true});
  await context.close();
  const haven=await browser.newContext();
  await haven.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
  const hp=await haven.newPage();hp.on('pageerror',e=>errors.push(e.message));
  hp.on('console',m=>{if(m.type()==='error'&&/hydration|hydrated|server rendered html/i.test(m.text()))errors.push({page:new URL(hp.url()).pathname,message:m.text().split('\n')[0].slice(0,250)});});
  await login(hp,'haven','/dashboard/donations/analytics');await theme(hp,'/dashboard/donations/analytics','.hi-page','Analytical theme');await haven.close();
 }catch(e){results.push({error:e.message.split('\n')[0],actual:e.actual,expected:e.expected});process.exitCode=1;}
 finally{fs.writeFileSync(path.join(output,'results.json'),JSON.stringify({results,errors},null,2));await browser.close();if(errors.length||results.some(r=>r.error))process.exitCode=1;}
 if(errors.length)process.exitCode=1;
 console.log(JSON.stringify({checks:results.length,errors:errors.length,failed:results.filter(r=>r.error).length,overflow:results.filter(r=>r.overflow).length}));
})();
