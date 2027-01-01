const __demoCredentialProtection=require('../local-demo-credentials.cjs');
// Authorized existing-account reads only. No fixtures, events or business writes.
const assert = require('node:assert/strict');
const {fs,path,chromium,login,accounts} = require('./relay-resale-browser.cjs');
const apiOnly=process.argv.includes('--api-only');
const reportsOnly=process.argv.includes('--reports-only');
const dashboardOnly=process.argv.includes('--dashboard-only');
const output=path.resolve(`.tmp/analytics-reliability/${apiOnly?'api':reportsOnly?'reports':dashboardOnly?'dashboard':'live'}.json`);
const results=[];
const browserObservations=[];
let diagnosticPage,diagnosticState;
async function read(token,route,expected=200){
  const started=performance.now();
  const response=await fetch(`http://localhost:5000${route}`,{
    headers:token?{Authorization:`Bearer ${token}`}:{},signal:AbortSignal.timeout(45000)
  });
  const data=await response.json().catch(()=>null);
  results.push({route,status:response.status,milliseconds:Math.round(performance.now()-started)});
  assert.equal(response.status,expected,`${route}: HTTP ${response.status}`);
  return data;
}
(async()=>{
  const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'});
  try{
    for(const model of ['professional','community']){
      const context=await browser.newContext({viewport:{width:1440,height:1000}});
      const page=await context.newPage();let token;
      diagnosticPage=page;
      page.on('pageerror',e=>browserObservations.push({runtimeError:e.message}));
      page.on('response',r=>{if(r.url().startsWith('http://localhost:5000/')&&!r.url().includes('/analytics')&&!r.url().includes('/intelligence'))browserObservations.push({path:new URL(r.url()).pathname,status:r.status()});});
      page.on('response',r=>{if(r.url().includes('/analytics')||r.url().includes('/intelligence'))browserObservations.push({path:new URL(r.url()).pathname,status:r.status()});});
      page.on('requestfailed',r=>{if(r.url().includes('/analytics')||r.url().includes('/intelligence'))browserObservations.push({path:new URL(r.url()).pathname,failure:r.failure()?.errorText});});
      page.on('request',r=>{const authorization=r.headers().authorization;if(r.url().startsWith('http://localhost:5000/')&&authorization?.startsWith('Bearer '))token=authorization.slice(7);});
      const route=model==='professional'?(reportsOnly?'/dashboard/reuse/analytics':'/dashboard/reuse'):'/dashboard/new-products';
      if(apiOnly){
        const env=__demoCredentialProtection.loadDemoEnvironment('community');
        const response=await fetch(`${env.NEXT_PUBLIC_SUPABASE_URL}/auth/v1/token?grant_type=password`,{method:'POST',headers:{apikey:env.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY,'Content-Type':'application/json'},body:JSON.stringify({email:accounts[model].DEMO_EMAIL,password:accounts[model].DEMO_PASSWORD}),signal:AbortSignal.timeout(20000)});
        assert.equal(response.status,200,'Existing approved account authentication');token=(await response.json()).access_token;
      }else await login(page,model,route);
      const panelSelector=reportsOnly?'.rr-intelligence':'.reuse-insights';
      const panel=page.locator(model==='professional'?panelSelector:'.seller-dashboard');
      // Observe actual application requests; credentials and bearer tokens stay in memory.
      for(let i=0;!token&&i<60;i++)await page.waitForTimeout(500);
      assert.ok(token,'Actual application authenticated request observed');
      if(!apiOnly&&model==='professional'){
        await panel.waitFor({timeout:90000});
        await page.waitForFunction(selector=>document.querySelector(selector)?.getAttribute('aria-busy')==='false',panelSelector,{timeout:90000});
        if(await panel.getByRole('alert').count()){
          browserObservations.push({initialUnavailable:await panel.getByRole('alert').innerText()});
          await panel.getByRole('button',{name:/Retry/}).first().click();
          await page.waitForFunction(selector=>document.querySelector(selector)?.getAttribute('aria-busy')==='false',panelSelector,{timeout:90000});
        }
        assert.equal(await panel.getByRole('alert').count(),0,'RELAY dashboard recovers through actual Retry');
        await page.reload({waitUntil:'domcontentloaded'});
        await page.waitForFunction(selector=>document.querySelector(selector)?.getAttribute('aria-busy')==='false',panelSelector,{timeout:90000});
        assert.equal(await panel.getByRole('alert').count(),0,'RELAY refresh succeeds');
      }
      if(dashboardOnly){await context.close();break;}
      if(!apiOnly&&model==='community'){
        await page.goto('http://localhost:3000/dashboard/new-products/analytics?section=audience',{waitUntil:'domcontentloaded',timeout:90000});
        await page.waitForFunction(()=>document.querySelector('.tc-page')?.getAttribute('aria-busy')==='false',{},{timeout:90000});
        assert.equal(await page.locator('.tc-page').getByRole('alert').count(),0,'TROVE audience report renders');
        await page.reload({waitUntil:'domcontentloaded'});
        await page.waitForFunction(()=>document.querySelector('.tc-page')?.getAttribute('aria-busy')==='false',{},{timeout:90000});
        assert.equal(await page.locator('.tc-page').getByRole('alert').count(),0,'TROVE refresh succeeds');
      }
      await page.goto('about:blank'); // prevent unrelated shell polling during bounded overlap
      const routes=model==='professional'
        ?['/api/seller/reuse/listings/analytics','/api/seller/reuse/listings/intelligence']
        :['/api/seller/trove/dashboard/analytics','/api/seller/trove/intelligence','/api/account/analytics'];
      for(const url of routes)await read(token,url);
      for(let round=0;round<2;round++)await Promise.all(routes.map(url=>read(token,url)));
      for(const url of routes)await read(null,url,401);
      await context.close();
    }
  }catch(error){
    if(diagnosticPage&&!diagnosticPage.isClosed())diagnosticState={url:diagnosticPage.url(),headings:await diagnosticPage.locator('h1').allTextContents(),status:await diagnosticPage.locator('[role=status]').allTextContents(),alerts:await diagnosticPage.locator('[role=alert]').allTextContents()};
    throw error;
  }finally{
    await browser.close();fs.mkdirSync(path.dirname(output),{recursive:true});
    const times=results.filter(r=>r.status===200).map(r=>r.milliseconds).sort((a,b)=>a-b);
    fs.writeFileSync(output,JSON.stringify({results,browserObservations,diagnosticState,successes:times.length,p50:times[Math.floor(times.length*.5)],p95:times[Math.min(times.length-1,Math.floor(times.length*.95))]},null,2));
  }
  console.log(JSON.stringify({passed:true,checks:results.length,output}));
})().catch(e=>{console.error(e.message);process.exitCode=1;});
