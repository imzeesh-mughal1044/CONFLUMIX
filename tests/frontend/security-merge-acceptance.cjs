// Read-only merge acceptance. Real accounts use the approved DPAPI adapter;
// block business writes and never export sessions, headers or response bodies.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium,login}=require('./relay-resale-browser.cjs');
const root=path.resolve('.tmp/security-merge-browser');fs.mkdirSync(root,{recursive:true});
const productionOnly=process.argv.includes('--production-only');
const selectedCase=process.argv.find(a=>a.startsWith('--case='))?.slice(7);
const report={checks:[],failures:[],runtimeErrors:[],http:[],blockedDomainWrites:0};
const output=path.join(root,productionOnly?'production.json':selectedCase?'analytics-'+selectedCase+'.json':'analytics.json');
function save(){fs.writeFileSync(output,JSON.stringify(report,null,2));}
function check(value,label){assert.ok(value,label);report.checks.push(label);save();}
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 let stage='launch',currentPage;
 try{
  if(productionOnly){
   const nonces=new Set(),context=await browser.newContext(),page=await context.newPage();
   await context.addInitScript(()=>{window.__mergeCsp=[];addEventListener('securitypolicyviolation',e=>window.__mergeCsp.push(e.effectiveDirective));});
   page.on('pageerror',e=>report.runtimeErrors.push(e.name));
   for(const route of ['/auth/login','/auth/register','/auth/forgot-password']){
    stage=route;const response=await page.goto('http://127.0.0.1:3100'+route,{waitUntil:'networkidle',timeout:90000});
    const headers=response.headers(),policy=headers['content-security-policy']??'',nonce=policy.match(/'nonce-([^']+)'/)?.[1];
    const script=policy.split(';').find(s=>s.trim().startsWith('script-src '))??'';
    check(response.status()===200,route+' production HTTP200');
    check(!!nonce&&script.includes('strict-dynamic')&&!script.includes('unsafe-inline')&&!script.includes('unsafe-eval'),route+' enforced strict nonce script policy');
    check(!nonces.has(nonce),route+' fresh nonce');nonces.add(nonce);
    check(!headers['content-security-policy-report-only']&&headers['x-content-type-options']==='nosniff',route+' production security headers');
    const observed=await page.evaluate(expected=>({violations:window.__mergeCsp.length,hydrated:[...document.querySelectorAll('button,input')].some(n=>Object.keys(n).some(k=>k.startsWith('__reactProps$'))),nonced:[...document.scripts].filter(s=>!s.src&&(!s.type||s.type.includes('javascript'))&&s.textContent.trim()).every(s=>s.nonce===expected)}),nonce);
    check(observed.hydrated&&observed.nonced&&observed.violations===0,route+' hydrated with correct bootstrap nonces and no CSP violations');
   }
   await context.close();
  }else{
   for(const [role,route,selector,caseName] of [
    ['haven','/dashboard/donations/analytics?section=overview','.hi-page','organization'],
    ['community','/dashboard/tasks/publisher/analytics?section=skills','.fi-page','publisher'],
    ['professional','/dashboard/tasks/solver/analytics?section=opportunities','.fi-page','solver'],
    ['community','/account/donations/contributions?tab=analytics','.hi-page','contributor'],
   ]){
    if(selectedCase&&selectedCase!==caseName)continue;
    stage=role+' '+route;const context=await browser.newContext({viewport:{width:1440,height:1000},reducedMotion:'reduce'});
    await context.route('**/api/**',r=>['GET','HEAD','OPTIONS'].includes(r.request().method())?r.continue():(report.blockedDomainWrites++,r.fulfill({status:204})));
    await context.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
    const page=await context.newPage();currentPage=page;page.on('pageerror',e=>report.runtimeErrors.push(e.name));
    page.on('response',r=>{const p=new URL(r.url()).pathname;if(['/api/auth/me','/api/tasks/analytics/intelligence','/api/haven/intelligence'].includes(p))report.http.push({path:p,status:r.status()});});
    stage=caseName+' sign-in';await login(page,role,route);
    stage=caseName+' report-ready';await page.locator(selector+'[aria-busy="false"]').waitFor({timeout:120000});
    check(await page.locator(selector+' [role=alert]').count()===0,stage+' real analytical response renders');
    // The existing HAVEN and FORGE panels intentionally use different labels.
    const appearance=page.getByLabel(selector==='.hi-page'?'Analytical theme':'Chart appearance',{exact:true});
    await appearance.selectOption('dark');await page.reload({waitUntil:'domcontentloaded'});
    await page.locator(selector+'[aria-busy="false"]').waitFor({timeout:120000});
    check(await appearance.inputValue()==='dark',stage+' analytical theme persists after reload');
    await appearance.selectOption('light');
    for(const [width,height] of [[1440,1000],[768,1024],[375,812],[844,390]]){
     await page.setViewportSize({width,height});await page.waitForTimeout(250);
     check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),stage+' no overflow '+width+'x'+height+' reduced motion');
     await page.screenshot({path:path.join(root,role+'-'+(selector==='.fi-page'?'forge':route.includes('dashboard')?'organization':'contributor')+'-'+width+'.png')});
    }
    await context.close();
   }
  }
  check(report.runtimeErrors.length===0,'No browser runtime errors');
 }catch(error){
  report.failures.push({stage,category:error.name,message:error.message.split('\n')[0],pagePath:currentPage?new URL(currentPage.url()).pathname:null});
  if(currentPage)await currentPage.screenshot({path:path.join(root,(selectedCase||'all')+'-failure.png')}).catch(()=>{});
  process.exitCode=1;
 }finally{save();await browser.close();}
 console.log(JSON.stringify({checks:report.checks.length,failures:report.failures,runtimeErrors:report.runtimeErrors.length,blockedDomainWrites:report.blockedDomainWrites}));
})().catch(()=>{console.error('Merge browser acceptance unavailable; private diagnostics withheld');process.exitCode=1;});
