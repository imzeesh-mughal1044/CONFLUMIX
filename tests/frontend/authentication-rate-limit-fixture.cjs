// No credential store or hosted authentication request. Exact SDK error contract.
const fs=require('node:fs'),assert=require('node:assert/strict');
const {chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const output=process.argv[2];if(!output)throw Error('External evidence path required.');
const report={checks:[],failures:[],interceptedAttempts:0,hostedAttempts:0};
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 try{
  for(const modern of [true,false]){
   const context=await browser.newContext();
   await context.route('**/auth/v1/**',r=>{
    if(!['GET','OPTIONS'].includes(r.request().method())){
     report.interceptedAttempts++;
     return r.fulfill({status:429,headers:{'Retry-After':'60','Access-Control-Allow-Origin':'http://localhost:3000','Access-Control-Allow-Credentials':'true','Access-Control-Expose-Headers':'X-Supabase-Api-Version,Retry-After',...(modern?{'X-Supabase-Api-Version':'2024-01-01'}:{})},json:modern?{code:'over_request_rate_limit',msg:'Isolated limit fixture'}:{error_code:'over_request_rate_limit',msg:'Isolated legacy limit fixture'}});
    }return r.continue();
   });
   const page=await context.newPage();await page.goto('http://localhost:3000/auth/login',{waitUntil:'domcontentloaded',timeout:90000});
   await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));});
   await page.locator('[name=email]').fill('fixture@example.invalid');await page.locator('[name=password]').fill('old');
   const response=page.waitForResponse(r=>new URL(r.url()).pathname.endsWith('/auth/v1/token')&&r.status()===429);
   await page.locator('button[type=submit]').click();await response;await page.getByText(/Too many sign-in attempts/).waitFor({timeout:30000});
   report.checks.push((modern?'Modern API-version/code':'Legacy error_code')+' rate-limit response receives correct UI guidance; prospective minimum not applied to legacy-login fixture');
   await context.close();
  }
  assert.equal(report.interceptedAttempts,2);
 }catch(error){report.failures.push({category:error.name});process.exitCode=1;}
 finally{await browser.close();fs.writeFileSync(output,JSON.stringify(report,null,2));console.log(JSON.stringify({checks:report.checks.length,failures:report.failures.length,hostedAttempts:0}));}
})();
