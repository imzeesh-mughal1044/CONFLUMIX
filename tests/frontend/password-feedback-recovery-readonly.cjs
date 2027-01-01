const fs=require('node:fs'),assert=require('node:assert/strict');
const {chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const output=process.argv[2];if(!output)throw Error('External evidence path required.');
const report={checks:[],failures:[],hostedEmailOrPasswordWrites:0};
const check=(ok,label)=>{assert.ok(ok,label);report.checks.push(label)};
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 try{
  const context=await browser.newContext();let blocked=0;
  await context.route('**/auth/v1/**',r=>['GET','OPTIONS'].includes(r.request().method())?r.continue():(blocked++,r.fulfill({status:400,json:{error_code:'fixture_only',msg:'Isolated boundary; no email/account mutation'}})));
  const page=await context.newPage();await page.goto('http://localhost:3000/auth/register',{waitUntil:'domcontentloaded',timeout:90000});
  const password=page.locator('[name=password]');await page.waitForFunction(()=>{const n=document.querySelector('input[name=password]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));});
  await password.fill('password123');await page.getByText(/Easy-to-guess pattern/).waitFor();check(true,'Live registration shows non-numeric local strength guidance');
  await password.fill('unrelated words make a long unique phrase');await page.getByText(/Long passphrase/).waitFor();check(true,'Passphrase feedback updates without a provider request');
  check((await password.getAttribute('aria-describedby'))?.includes('guidance'),'Strength feedback is linked to the password input');
  check((await page.getByText(/Long passphrase/).getAttribute('aria-live'))==='polite','Strength feedback is politely announced');
  await password.fill('');await page.goto('http://localhost:3000/auth/forgot-password');
  const email=page.locator('[name=email]');await email.waitFor();check(await email.getAttribute('autocomplete')==='email','Recovery initiation preserves email password-manager completion');
  check(await page.locator('input[type=password]').count()===0,'Recovery request is email-only; password policy belongs to reset completion');
  await email.fill('not-an-email');await page.locator('button[type=submit]').click();
  await page.waitForFunction(()=>document.querySelector('[name=email]')?.getAttribute('aria-invalid')==='true');check(blocked===0,'Invalid recovery email receives accessible local error without sending email');
  await context.close();
 }catch(error){report.failures.push({category:error.name,check:error instanceof assert.AssertionError?error.message.split('\n')[0]:'UI fixture unavailable'});process.exitCode=1;}
 finally{await browser.close();fs.writeFileSync(output,JSON.stringify(report,null,2));console.log(JSON.stringify({checks:report.checks.length,failures:report.failures.length,hostedWrites:0}));}
})();
