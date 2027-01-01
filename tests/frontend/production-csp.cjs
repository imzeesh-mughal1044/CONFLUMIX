const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const{chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const output=process.argv[2];if(!output)throw Error('Specify external evidence directory.');fs.mkdirSync(output,{recursive:true});
const result={pages:[],failures:[]};const nonces=new Set();
(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
try{for(const route of ['/','/new-products/browse','/reuse/browse','/tasks/browse','/donations','/auth/login','/auth/register']){
 const context=await browser.newContext({viewport:{width:1440,height:1000}});await context.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
 await context.addInitScript(()=>{window.__cspViolations=[];addEventListener('securitypolicyviolation',event=>window.__cspViolations.push({directive:event.effectiveDirective,disposition:event.disposition}));});
 const page=await context.newPage();const runtime=[];page.on('pageerror',error=>runtime.push(error.name));
 try{const response=await page.goto('http://localhost:3100'+route,{waitUntil:'load',timeout:120000});await page.waitForTimeout(2000);
 const headers=response.headers(),policy=headers['content-security-policy']??'',nonce=policy.match(/'nonce-([^']+)'/)?.[1];
 const script=policy.split(';').map(x=>x.trim()).find(x=>x.startsWith('script-src '))??'';
 assert.equal(response.status(),200);assert(nonce&&script.includes('strict-dynamic')&&!script.includes('unsafe-inline')&&!script.includes('unsafe-eval'));
 assert(!nonces.has(nonce),'Nonce reused between responses');nonces.add(nonce);
 const repeated=await context.request.get('http://localhost:3100'+route,{headers:{'x-nonce':'caller-supplied-fixed-value'}});
 const repeatedNonce=repeated.headers()['content-security-policy']?.match(/'nonce-([^']+)'/)?.[1];
 assert(repeatedNonce&&repeatedNonce!==nonce&&repeatedNonce!=='caller-supplied-fixed-value','Fresh server nonce replaces supplied nonce');
 assert(!headers['content-security-policy-report-only']);assert(headers['cache-control']?.includes('no-store'));
 const observed=await page.evaluate(expected=>({violations:window.__cspViolations,hydrated:[...document.querySelectorAll('button,a,input')].some(node=>Object.keys(node).some(k=>k.startsWith('__reactProps$'))),inlineScripts:[...document.scripts].filter(s=>!s.src&&(!s.type||s.type.includes('javascript'))&&s.textContent.trim()).map(s=>({hasCorrectNonce:s.nonce===expected})),overflow:document.documentElement.scrollWidth>innerWidth}),nonce);
 assert(observed.hydrated,'Page did not hydrate');assert.equal(observed.violations.length,0,'CSP violations');assert(observed.inlineScripts.every(s=>s.hasCorrectNonce),'Inline bootstrap missing nonce');assert.equal(runtime.length,0,'Runtime error');
 if(['/','/new-products/browse','/reuse/browse'].includes(route)){
  await page.locator('article h2 a,article h3 a').first().waitFor({timeout:60000});
  result.responsive??=[];
  for(const width of [1440,768,390]){
   await page.setViewportSize({width,height:1000});await page.waitForTimeout(300);
   const overflow=await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth);
   assert.equal(overflow,false,'Responsive public content overflow');
   if(route==='/reuse/browse'){
    const legible=await page.evaluate(()=>{
     const count=document.querySelector('.reuse-toolbar>p:not(.reuse-browse__summary)');
     const label=document.querySelector('.reuse-toolbar>label');
     if(!count||!label?.firstChild)return false;
     const text=document.createRange();text.selectNode(label.firstChild);
     const tops=[...text.getClientRects()].filter(x=>x.width>0).map(x=>x.top);
     return count.getBoundingClientRect().height<=2*parseFloat(getComputedStyle(count).lineHeight)&&tops.length>0&&Math.max(...tops)-Math.min(...tops)<parseFloat(getComputedStyle(label).fontSize)/4;
    });
    assert(legible,'Listing count and sort label must remain readable without character columns at '+width+'px');
   }
   await page.screenshot({path:path.join(output,route.replace(/\W/g,'_')+'-'+width+'-viewport.png')});
   result.responsive.push({route,width,overflow});
  }
  await page.setViewportSize({width:1440,height:1000});
  if(route==='/reuse/browse'){
   const priorities=await page.locator('.reuse-card__image img').evaluateAll(images=>images.map(x=>({loading:x.loading,priority:x.fetchPriority})));
   assert(priorities.length>2&&priorities.slice(0,2).every(x=>x.loading==='eager'&&x.priority==='high')&&priorities.slice(2).every(x=>x.loading==='lazy'),'Bounded above-fold image priority');
   result.relayImagePriorityVerified=true;
  }
 }
 await page.screenshot({path:path.join(output,route.replace(/\W/g,'_')+'-1440.png'),fullPage:true});
 if(route==='/'){
  await page.locator('a[href="/new-products"]:visible').first().click();await page.waitForURL('**/new-products',{timeout:30000});await page.waitForTimeout(1500);
  assert.equal((await page.evaluate(()=>window.__cspViolations)).length,0,'Client navigation CSP');assert.equal(runtime.length,0,'Client navigation runtime');
  result.clientNavigationVerified=true;
 }
 result.pages.push({route,status:response.status(),...observed,runtimeErrors:runtime.length});
 }catch(error){result.failures.push({route,category:error.name,check:error instanceof assert.AssertionError?error.message.split('\n')[0]:'navigation'});}
 await context.close();fs.writeFileSync(path.join(output,'results.json'),JSON.stringify(result,null,2));
}}finally{await browser.close();}console.log(JSON.stringify({pages:result.pages.length,failures:result.failures}));if(result.failures.length)process.exitCode=1;
})().catch(error=>{console.log(JSON.stringify({category:error.name}));process.exitCode=1});
