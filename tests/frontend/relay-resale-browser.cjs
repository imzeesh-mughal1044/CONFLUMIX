const fs=require('node:fs'),path=require('node:path');const {chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const root=path.resolve('.tmp/relay-intelligence');
const {readDemoCredential,loadDemoEnvironment}=require('../local-demo-credentials.cjs');
const env=loadDemoEnvironment('community');
const accounts={community:env,professional:loadDemoEnvironment('professional')};
function readHavenCredentials(){
 return readDemoCredential('haven');
}
async function login(page,model,next,base="http://localhost:3000"){
 const credential=model==='haven'?readHavenCredentials():accounts[model];if(!credential)throw new Error('Unknown approved test-account role.');
 try{
  page.setDefaultTimeout(120000);await page.goto(`${base}/auth/login?next=${encodeURIComponent(next)}`,{timeout:120000});
  await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));},undefined,{timeout:120000});
  await page.locator('input[name=email]').fill(credential.DEMO_EMAIL);await page.locator('input[name=password]').fill(credential.DEMO_PASSWORD);
  await page.locator('button[type=submit]').click();await page.waitForURL(`**${next}`,{timeout:120000,waitUntil:"domcontentloaded"});
 }catch{throw new Error('Approved existing-account sign-in incomplete; private input and provider diagnostics withheld.');}
}

module.exports={fs,path,chromium,root,accounts,login,readHavenCredentials};
if(require.main===module)(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});try{for(const model of ['professional','community']){const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();await login(page,model,model==='professional'?'/dashboard/reuse/analytics':'/account/reuse/listings');await page.getByRole('heading',{name:model==='professional'?'RELAY seller analytics':'My Listings',exact:true}).waitFor({timeout:180000});await page.waitForTimeout(3000);for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});await page.screenshot({path:path.join(root,`baseline-${model}-${width}.png`),fullPage:true});}await context.close();}console.log('10 baseline screenshots captured');}finally{await browser.close();}})().catch(e=>{console.error(e.message);process.exitCode=1;});
