/* Genuine owner login/read acceptance; all factor/password writes are fixtures.
 * No real factor is enrolled, removed, challenged or exported. */
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const http=require('node:http');
const {chromium,login,accounts}=require('./relay-resale-browser.cjs');
const output=process.argv[2],base=process.argv[3]||'http://localhost:3000';
if(!output)throw Error('Specify external evidence directory.');fs.mkdirSync(output,{recursive:true});
const result={checks:[],failures:[],providerWritesBlocked:0,securityActionsIntercepted:0};
const check=(value,label)=>{assert.ok(value,label);result.checks.push(label)};
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 try{
  const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();let protectWrites=false,identityVerified=false,otpFailure='incorrect';
  await context.addInitScript(()=>{window.__securityCsp=[];addEventListener('securitypolicyviolation',event=>window.__securityCsp.push(event.effectiveDirective));});
  await context.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
  await context.route('**/api/notifications/**',r=>['GET','OPTIONS'].includes(r.request().method())?r.continue():r.fulfill({status:204}));
  await context.route('**/auth/v1/**',r=>{
   if(protectWrites&&!['GET','OPTIONS'].includes(r.request().method())){
    result.providerWritesBlocked++;
    const pathname=new URL(r.request().url()).pathname;
    if(pathname.endsWith('/challenge'))return r.fulfill({json:{id:'fixture-challenge',type:'totp',expires_at:Math.floor(Date.now()/1000)+60}});
    if(pathname.endsWith('/verify'))return r.fulfill({status:400,json:{code:otpFailure==='expired'?'mfa_challenge_expired':'mfa_verification_failed',msg:'Isolated '+otpFailure+' verification-code fixture; no provider mutation.'}});
    return r.fulfill({status:400,json:{code:'fixture_blocked',msg:'Isolated verification; no provider mutation.'}})
   }
   return r.continue();
  });
  page.on('response',async response=>{if(new URL(response.url()).pathname.endsWith('/auth/v1/user')&&response.status()===200){try{identityVerified||=(await response.json()).email?.toLowerCase()===accounts.community.DEMO_EMAIL.toLowerCase()}catch{}}});
  await login(page,'community','/account/settings',base);protectWrites=true;
  await page.getByRole('heading',{name:'Account Settings',exact:true}).waitFor();check(identityVerified,'Genuine configured identity verified before account-security testing');
  const disclosure=page.locator('.account-security-disclosure');await disclosure.locator(':scope > summary').click();
  const panel=page.locator('.settings-security-controls');await panel.getByText('Password or provider sign-in session',{exact:true}).waitFor({timeout:60000});
  check(await panel.getByText('No authenticator is currently recorded for this account.',{exact:true}).isVisible(),'Actual read-only provider factor state rendered');
  for(const width of [1920,1440,1024,768,390]){
   await page.setViewportSize({width,height:1000});check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'Security controls have no overflow at '+width+'px');
   await page.screenshot({path:path.join(output,'security-'+width+'.png'),fullPage:true});
  }
  await context.route('**/auth/security',async route=>{
   result.securityActionsIntercepted++;const action=route.request().postDataJSON().action;
   if(action==='enroll-totp')return route.fulfill({json:{ok:true,enrollment:{id:'00000000-0000-4000-8000-000000000001',type:'totp',totp:{secret:'FIXTUREONLYNOTAREALKEY',qr_code:'data:image/svg+xml,%3Csvg%20xmlns="http://www.w3.org/2000/svg"%20width="180"%20height="180"%3E%3C/svg%3E',uri:'otpauth://fixture-only'}}}});
   return route.fulfill({status:400,json:{error:'Isolated security fixture: no provider setting changed.'}});
  });
  const password=panel.locator('[name=newPassword]'),confirmation=panel.locator('[name=confirmPassword]');
  await password.fill('1234567');await confirmation.fill('1234567');await panel.getByRole('button',{name:'Change password',exact:true}).click();
  check(result.securityActionsIntercepted===0&&await password.getAttribute('aria-invalid')==='true','Seven characters fail before a security request');
  check(await password.evaluate(input=>document.activeElement===input),'Invalid password receives keyboard focus');
  await password.fill('Eight8!x');await confirmation.fill('Eight8!x');await panel.getByRole('button',{name:'Change password',exact:true}).click();
  await panel.getByRole('alert').filter({hasText:'Isolated security fixture'}).waitFor();check(result.securityActionsIntercepted===1,'Eight-character change reaches intercepted server boundary');
  check(await password.getAttribute('autocomplete')==='new-password','Password-manager compatibility preserved');
  await password.fill('');await confirmation.fill('');
  await panel.getByRole('button',{name:'Set up an authenticator',exact:true}).click();await panel.getByRole('heading',{name:'Complete authenticator setup',exact:true}).waitFor();
  check(await panel.getByRole('img',{name:'Scan to add your CONFLUMIX authenticator'}).isVisible(),'Fixture enrollment QR rendered without a real factor');
  for(const [reason,code] of [['incorrect','000000'],['expired','111111'],['reused','222222']]){
   otpFailure=reason;const before=result.providerWritesBlocked;
   await panel.locator('[name=code]').fill(code);await panel.getByRole('button',{name:'Verify authenticator',exact:true}).click();
   await panel.getByRole('alert').filter({hasText:'could not be verified'}).waitFor();
   check(result.providerWritesBlocked>=before+2,'Isolated '+reason+' TOTP challenge/verify rejection is explained without a real factor');
   check(await panel.getByText('Password or provider sign-in session',{exact:true}).isVisible(),'Rejected '+reason+' fixture does not elevate displayed assurance');
  }
  await disclosure.locator(':scope > summary').click();await disclosure.locator(':scope > summary').click();await panel.getByRole('heading',{name:'Authenticator apps',exact:true}).waitFor();
  check(await panel.getByRole('heading',{name:'Complete authenticator setup',exact:true}).count()===0,'Closing the workspace discards the in-memory fixture setup');
  // APIRequestContext requests intentionally bypass the browser fixtures, but
  // carry invalid actions/passwords that must reject BEFORE any provider write.
  const csrf=await context.request.post(base+'/auth/security',{headers:{Origin:'https://unapproved.invalid'},data:{action:'unsupported-fixture-action'}});
  check(csrf.status()===403,'Actual server rejects cross-origin mutation');
  const short=await context.request.post(base+'/auth/security',{headers:{Origin:base},data:{action:'change-password',password:'short',confirmPassword:'short'}});
  check(short.status()===400,'Actual server rejects a short new password before provider mutation');
  check((await page.evaluate(()=>window.__securityCsp)).length===0,'Security interface and fixture QR have no CSP violations');
  const fixture=http.createServer((_request,response)=>{response.writeHead(200,{'Content-Type':'text/html'});response.end('<!doctype html><title>Isolated framing fixture</title><iframe src="'+base+'/account/settings" title="Framing acceptance"></iframe>')});
  try{
   await new Promise(resolve=>fixture.listen(0,'127.0.0.1',resolve));const framed=await context.newPage();let blocked=false;
   framed.on('console',message=>{if(/frame-ancestors|X-Frame-Options|refused.*frame/i.test(message.text()))blocked=true});
   await framed.goto('http://localhost:'+fixture.address().port,{waitUntil:'load',timeout:60000});await framed.waitForTimeout(1500);
   check(blocked,'Authenticated account settings cannot be framed from another origin');await framed.close();
  }finally{await new Promise(resolve=>fixture.close(resolve))}
  const admin=await context.request.get(base+'/admin',{maxRedirects:0});
  check((admin.headers()['content-security-policy']??'').includes("frame-ancestors 'none'"),'Administrative route response also denies framing');
  await context.close();
 }finally{await browser.close()}
})().catch(error=>{result.failures.push({category:error.name,check:error instanceof assert.AssertionError?error.message.split('\n')[0]:'Browser verification unavailable'});process.exitCode=1}).finally(()=>{
 fs.writeFileSync(path.join(output,'results.json'),JSON.stringify(result,null,2));console.log(JSON.stringify({checks:result.checks.length,failures:result.failures.length,providerWritesBlocked:result.providerWritesBlocked}));
});
