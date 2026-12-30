const assert=require('node:assert/strict'),fs=require('node:fs');
const {chromium,login}=require('./relay-resale-browser.cjs');
const {readDemoCredential,loadDemoEnvironment}=require('../local-demo-credentials.cjs');
const {createClient}=require('../../apps/web/node_modules/@supabase/supabase-js');
const output=process.argv[2],base='http://localhost:3000';if(!output)throw Error('External evidence path required.');
const report={checks:[],failures:[],google:{genuineProviderCallback:false},switches:[],privateMedia:{},scope:'Existing accounts, reads and local logout only. No cookie/token extraction, genuine password/factor/record changes or Google account-linking.'};
const check=(value,label)=>{assert.ok(value,label);report.checks.push(label);fs.writeFileSync(output,JSON.stringify(report,null,2));};
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 const clients=[];let stage='anonymous';
 try{
  const context=await browser.newContext();const page=await context.newPage();page.setDefaultTimeout(60000);
  await context.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
  await context.route('**/api/notifications/**',r=>['GET','OPTIONS'].includes(r.request().method())?r.continue():r.fulfill({status:204}));
  await context.route('**/api/seller/trove/engagement/refresh',r=>r.fulfill({status:204}));
  check((await fetch('http://localhost:5000/api/account/profile')).status===401,'Anonymous profile read rejected by actual API');
  check((await fetch('http://localhost:5000/api/account/profile',{headers:{Authorization:'Bearer invalid-fixture-only'}})).status===401,'Malformed bearer rejected by actual API');
  for(const suffix of ['', '?error=access_denied&next=https%3A%2F%2Funapproved.invalid']){
   const response=await context.request.get(base+'/auth/callback'+suffix,{maxRedirects:0});
   const location=new URL(response.headers().location,base);
   check([302,303,307].includes(response.status())&&location.origin===base&&location.pathname==='/auth/login','Missing/denied OAuth callback fails safely without an external redirect');
  }
  stage='google-initiation';let initiated=false;
  await context.route('**/auth/v1/authorize?*',r=>{
   const u=new URL(r.request().url()),redirect=new URL(u.searchParams.get('redirect_to'));
   report.google={initiationVerified:u.searchParams.get('provider')==='google',pkcePresent:!!u.searchParams.get('code_challenge'),callbackOriginCorrect:redirect.origin===base&&redirect.pathname==='/auth/callback',genuineProviderCallback:false};initiated=true;
   return r.fulfill({contentType:'text/html',body:'<!doctype html><title>Isolated OAuth initiation boundary</title>'});
  });
  await page.goto(base+'/auth/login?next=%2Faccount%2Fprofile');
  await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));});
  await page.getByRole('button',{name:/Google/i}).click();
  for(let i=0;i<100&&!initiated;i++)await page.waitForTimeout(100);
  check(initiated&&report.google.initiationVerified&&report.google.pkcePresent&&report.google.callbackOriginCorrect,'Google initiation uses provider Google, PKCE and the existing bounded callback; provider navigation intercepted');
  let previousId=null,privateDocument=null,ownerImage=null,ownerStorage=null;
  for(const [role,route] of [['haven','/dashboard/donations'],['community','/account/profile'],['professional','/dashboard/reuse']]){
   stage=role+'-normal-login';const expected=readDemoCredential(role);
   const identityRead=page.waitForResponse(r=>new URL(r.url()).pathname==='/api/auth/me'&&r.status()===200,{timeout:90000});identityRead.catch(()=>{});
   const organizationRead=role==='haven'?page.waitForResponse(r=>new URL(r.url()).pathname==='/api/haven/organization/me'&&r.status()===200,{timeout:90000}):null;organizationRead?.catch(()=>{});
   await login(page,role,route,base);await page.locator('h1').first().waitFor();
   const identityResponse=await identityRead;check(identityResponse.status()===200,role+' normal application identity read authorized');
   const identity=await identityResponse.json();check(identity.email.toLowerCase()===expected.DEMO_EMAIL.toLowerCase(),role+' authenticated identity matches approved DPAPI credential');
   const id=identity.accountId??identity.id;check(!!id&&(!previousId||id!==previousId),'Account switching changes the verified identity');previousId=id;
   check((identityResponse.headers()['cache-control']||'').includes('no-store'),role+' identity response is private/no-store');
   if(role==='haven'){
    const r=await organizationRead;check(r.status()===200,'HAVEN owner organization read authorized');const data=await r.json();check(data.eligible===true&&!!data.organization,'Genuine HAVEN organization ownership/eligibility verified');
    report.havenOwnershipVerified=true;
   }
   if(role==='community'){
    await page.goto(base+'/account/donations/contributions');await page.locator('h1').first().waitFor();check(new URL(page.url()).pathname==='/account/donations/contributions','Shared HAVEN contributor workspace accessible');
    
    const productRead=page.waitForResponse(r=>new URL(r.url()).pathname.replace(/\/$/,'')==='/api/seller/trove/products'&&r.status()===200,{timeout:90000});productRead.catch(()=>{});await page.goto(base+'/dashboard/new-products/products');const products=await productRead;check(products.status()===200,'TROVE owner product read authorized');const rows=await products.json();ownerImage=rows.flatMap(x=>x.media??[]).find(x=>x.mimeType?.startsWith('image/'))??null;
   }
   
   stage=role+'-current-logout';await page.goto(base+'/account/settings');await page.locator('#session button').click();await page.waitForURL(u=>u.pathname==='/auth/login');
   await page.goto(base+'/account/profile');await page.waitForURL(u=>u.pathname==='/auth/login');check(true,role+' current-session logout clears access to the protected profile page');
   report.switches.push({role,identityVerified:true,localLogout:true});
   if(role==='community'&&ownerImage){
    const env=loadDemoEnvironment(),credential=readDemoCredential('community');ownerStorage=createClient(env.SUPABASE_URL,env.SUPABASE_PUBLISHABLE_KEY,{auth:{persistSession:false,autoRefreshToken:false}});clients.push(ownerStorage);
    check(!(await ownerStorage.auth.signInWithPassword({email:credential.DEMO_EMAIL,password:credential.DEMO_PASSWORD})).error,'Owner Storage client signs in normally without extracting browser credentials');
    const raw=await fetch(env.SUPABASE_URL+'/storage/v1/object/public/product-media/'+ownerImage.objectPath.split('/').map(encodeURIComponent).join('/'));await raw.arrayBuffer();check([400,401,403,404].includes(raw.status),'Private product image bucket denies anonymous public-object access');
    const signed=await ownerStorage.storage.from('product-media').createSignedUrl(ownerImage.objectPath,1);check(!signed.error&&!!signed.data?.signedUrl,'Owner can authorize a short-lived private image read');
    const valid=await fetch(signed.data.signedUrl,{headers:{'Cache-Control':'no-cache'}});await valid.arrayBuffer();check(valid.status===200,'Authorized private image bytes readable');
    await page.waitForTimeout(4000);const expired=await fetch(signed.data.signedUrl,{headers:{'Cache-Control':'no-cache'}});await expired.arrayBuffer();report.privateMedia.expiredReadStatus=expired.status;check([400,401,403].includes(expired.status),'Expired private image capability rejected');
   }
   if(role==='professional'&&ownerImage){const env=loadDemoEnvironment(),foreign=createClient(env.SUPABASE_URL,env.SUPABASE_PUBLISHABLE_KEY,{auth:{persistSession:false,autoRefreshToken:false}});clients.push(foreign);check(!(await foreign.auth.signInWithPassword({email:expected.DEMO_EMAIL,password:expected.DEMO_PASSWORD})).error,'Foreign Storage client signs in normally');const denied=await foreign.storage.from('product-media').createSignedUrl(ownerImage.objectPath,5);check(!denied.data?.signedUrl,'Foreign account cannot authorize the owner private image');}
  }
  stage='rate-limit-ui-fixture';await context.route('**/auth/v1/token?*',r=>r.fulfill({status:429,headers:{'Retry-After':'60','X-Supabase-Api-Version':'2024-01-01','Access-Control-Allow-Origin':base,'Access-Control-Allow-Credentials':'true','Access-Control-Expose-Headers':'X-Supabase-Api-Version,Retry-After'},json:{code:'over_request_rate_limit',msg:'Isolated rate-limit fixture'}}));
  await page.goto(base+'/auth/login');await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));});await page.locator('[name=email]').fill('fixture@example.invalid');await page.locator('[name=password]').fill('Fixture-only-invalid-login');await page.locator('button[type=submit]').click();await page.getByText(/Too many sign-in attempts/).waitFor();check(true,'Hosted rate-limit error category receives safe UI guidance without exhausting hosted limits');
  report.privateMedia.ownerImageAvailable=!!ownerImage;report.privateMedia.organizationDocumentAvailable=!!privateDocument;
  await context.close();
 }catch(error){report.failures.push({stage,category:error.name,check:error instanceof assert.AssertionError?error.message.split('\n')[0]:'Acceptance unavailable; private diagnostics withheld'});process.exitCode=1;}
 finally{for(const c of clients)await c.auth.signOut({scope:'local'}).catch(()=>{});await browser.close();fs.writeFileSync(output,JSON.stringify(report,null,2));console.log(JSON.stringify({checks:report.checks.length,failures:report.failures.length,switches:report.switches.length}));}
})();
