const fs=require('node:fs'),assert=require('node:assert/strict');
const {chromium,login,accounts}=require('./relay-resale-browser.cjs');
const output=process.argv[2];if(!output)throw Error('External evidence path required.');
const result={identityVerified:false,reads:[],failures:[],domainWritesBlocked:0};
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 try{
  const context=await browser.newContext();const page=await context.newPage();
  await context.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
  await context.route('**/api/**',r=>{
   const p=new URL(r.request().url()).pathname;
   if(!['GET','HEAD','OPTIONS'].includes(r.request().method())&&!p.startsWith('/api/auth/')){result.domainWritesBlocked++;return r.fulfill({status:204});}
   return r.continue();
  });
  page.on('response',async r=>{if(new URL(r.url()).pathname.endsWith('/auth/v1/user')&&r.status()===200)try{result.identityVerified||=(await r.json()).email?.toLowerCase()===accounts.community.DEMO_EMAIL.toLowerCase()}catch{}});
  await login(page,'community','/account/profile');
  const paths=['/api/haven/contributions/financial','/api/haven/contributions/sponsorships','/api/haven/contributions/claims'];
  const pending=paths.map(path=>page.waitForResponse(r=>new URL(r.url()).pathname===path&&r.request().method()==='GET',{timeout:90000}).then(async r=>{await r.finished();result.reads.push({path,status:r.status(),privateNoStore:(r.headers()['cache-control']||'').includes('no-store')});return r.status();}));
  for(const p of pending)p.catch(()=>{});
  await page.goto('http://localhost:3000/account/donations/contributions?tab=history',{waitUntil:'domcontentloaded',timeout:90000});
  await page.getByRole('heading',{name:'Contribution history',exact:true}).waitFor({timeout:60000});
  const statuses=await Promise.all(pending);assert.ok(result.identityVerified&&statuses.every(s=>s===200));
  assert.ok(result.reads.every(r=>r.privateNoStore));
  result.passed=true;await context.close();
 }catch(error){result.failures.push({category:error.name});result.passed=false;process.exitCode=1;}
 finally{await browser.close();fs.writeFileSync(output,JSON.stringify(result,null,2));console.log(JSON.stringify({passed:result.passed,authorizedReads:result.reads.length,failures:result.failures.length}));}
})();
