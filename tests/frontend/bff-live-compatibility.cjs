const assert=require('node:assert/strict');
const fs=require('node:fs');
const {chromium,accounts,readHavenCredentials}=require('./relay-resale-browser.cjs');
const {createBffLaboratory}=require('../prototypes/bff-session-server.cjs');
const {bffProviderConfiguration}=require('../prototypes/bff-provider.cjs');
const output=process.argv[2];if(!output||!output.startsWith('F:/CONFLUMIX-DEMO/NON-FUNCTIONAL-VERIFICATION/'))throw Error('Approved external evidence path required.');
(async()=>{
 const upstreamSamples=[];
 const lab=createBffLaboratory({...bffProviderConfiguration(),apiOrigin:'http://localhost:5000',transport:async(url,options)=>{
   const started=performance.now();const response=await fetch(url,options);upstreamSamples.push(performance.now()-started);return response;
 }});
 const origin=await lab.listen(),browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true}),results=[];
 try{
  for(const role of ['community','professional','haven']){
   const context=await browser.newContext();
   let stage='sign-in';
   try{
    const credential=role==='haven'?readHavenCredentials():accounts[role];
    const login=await context.request.post(origin+'/session/login',{headers:{origin},data:{email:credential.DEMO_EMAIL,password:credential.DEMO_PASSWORD},timeout:60000});
    assert.equal(login.status(),200);
    stage='verified-session';
    const page=await context.newPage();await page.goto(origin+'/session');
    const identity=JSON.parse(await page.locator('body').innerText());assert.ok(identity.userId);
    assert.equal(await page.evaluate(()=>document.cookie),''); // Do not extract cookie/session values.
    const peer=await context.newPage();await peer.goto(origin+'/session');
    const statuses=await Promise.all([page.evaluate(async()=>(await fetch('/session')).status),peer.evaluate(async()=>(await fetch('/session')).status)]);
    assert.ok(statuses.every(s=>s===200));
    const path=role==='haven'?'/api/haven/organization/me':'/api/account/profile';
    stage='authorized-api-read';
    const response=await context.request.get(origin+'/bff'+path,{timeout:60000});assert.equal(response.status(),200);
    let sellerStatusRead=false,configurationMatchesFull=false;
    if(role!=='haven') {
      const mode=role==='professional'?'reuse':'trove',statusPath=origin+'/bff/api/seller/'+mode+'/categories/status';
      const summary=await context.request.get(statusPath,{timeout:60000});assert.equal(summary.status(),200);
      const full=await context.request.get(origin+'/bff/api/seller/'+mode+'/categories',{timeout:60000});assert.equal(full.status(),200);
      const left=(await summary.json()).configuration,right=(await full.json()).configuration;
      assert.deepEqual(left,{version:right.version,completedAt:right.completedAt});sellerStatusRead=true;configurationMatchesFull=true;
      assert.equal((await context.request.get(statusPath+'?owner=untrusted')).status(),400);
      if(role==='professional')assert.equal((await context.request.get(origin+'/bff/api/seller/trove/categories/status')).status(),403);
    } else assert.equal((await context.request.get(origin+'/bff/api/seller/trove/categories/status')).status(),403);
    let organizationOwned=false,privateDocumentRead=false;
    if(role==='haven'){
      const body=await response.json();assert.ok(body.organization);organizationOwned=true;
      const document=body.organization.documents?.[0];
      if(document){const file=await context.request.get(origin+'/bff/api/haven/organization/documents/'+document.id,{timeout:60000});assert.equal(file.status(),200);assert.ok((await file.body()).length>0);assert.ok(file.headers()['cache-control'].includes('no-store'));privateDocumentRead=true;}
    }
    const paired=[];
    if(role==='community')for(let i=0;i<5;i++) {
      const started=performance.now(),r=await context.request.get(origin+'/bff'+path,{timeout:60000});assert.equal(r.status(),200);
      paired.push({gatewayRoundTripMs:performance.now()-started,upstreamHeadersMs:upstreamSamples.at(-1)});
    }
    stage='provider-refresh';
    // Normal provider refresh, not token expiry tampering, through server memory.
    const pilot=[...lab.sessions.values()].find(s=>!s.closed&&!s.oauth);assert.ok(pilot);
    const privateSchemaProbe=await pilot.client.schema('app').from('app_user').select('id',{head:true}).limit(0);
    assert.ok(privateSchemaProbe.error); // No row body requested or exported.
    const refreshed=await pilot.client.auth.refreshSession();assert.ok(!refreshed.error&&refreshed.data.session); // No token extraction/output.
    assert.equal((await context.request.get(origin+'/session')).status(),200);
    stage='current-pilot-logout';
    assert.equal((await context.request.post(origin+'/session/logout',{headers:{origin}})).status(),204);
    assert.equal((await context.request.get(origin+'/session')).status(),401);
    results.push({role,passed:true,normalPasswordSignIn:true,httpOnlyJavascriptIsolation:true,concurrentTabs:true,apiRead:true,organizationOwned,privateDocumentRead,protectedBusinessDataApiDenied:true,sellerStatusRead,configurationMatchesFull,providerRefresh:true,currentPilotLogout:true,pairedReadTiming:paired});
   }catch{results.push({role,passed:false,stage,category:'Live compatibility check failed; no provider details retained'});}
   finally{await context.close();}
   fs.writeFileSync(output,JSON.stringify({utc:new Date().toISOString(),results,scope:'Separate pilot sessions only. No real factor/password changes, Storage writes, legacy-cookie reads/changes or Google provider initiation.'},null,2));
  }
 }finally{await browser.close();await lab.close();}
 console.log(JSON.stringify({roles:results.length,passed:results.filter(x=>x.passed).length}));if(results.some(x=>!x.passed))process.exitCode=1;
})().catch(()=>{console.error('Live BFF compatibility unavailable; private diagnostics withheld.');process.exitCode=1;});
