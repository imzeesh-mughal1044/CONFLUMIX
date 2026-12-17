import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
const require=createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT||'.tmp/playwright','package.json'));
const {chromium}=require('playwright');
const demo=process.env.CONFLUMIX_DEMO_DIR||'F:/CONFLUMIX-DEMO';
const env=Object.fromEntries(fs.readFileSync(path.join(demo,'.env'),'utf8').split(/\r?\n/).filter(x=>x&&!x.startsWith('#')&&x.includes('=')).map(x=>[x.slice(0,x.indexOf('=')).trim(),x.slice(x.indexOf('=')+1).trim()]));
const other=JSON.parse(fs.readFileSync(path.join(demo,'relay/credentials.local.json'),'utf8'));
const record=JSON.parse(fs.readFileSync('.tmp/forge-manual-acceptance.json','utf8'));
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'});
const results=[],errors=[],paymentRequests=[];
try{
 for(const [role,credentials] of [['publisher',env],['solver',other]]){
  const context=await browser.newContext({viewport:{width:1440,height:1000}});const page=await context.newPage();page.setDefaultTimeout(60000);page.setDefaultNavigationTimeout(120000);page.on('pageerror',e=>errors.push(e.message));
  const target=`/dashboard/tasks/work/${record.taskId}`;
  page.on('request',r=>{if(r.url().includes('/payment'))paymentRequests.push({event:'request',path:new URL(r.url()).pathname,time:Date.now()});});
  page.on('response',r=>{if(r.url().includes('/payment'))paymentRequests.push({event:'response',status:r.status(),path:new URL(r.url()).pathname,time:Date.now()});});
  await page.goto(`http://localhost:3000/auth/login?next=${encodeURIComponent(target)}`);
  await page.getByLabel('Email address').fill(credentials.DEMO_EMAIL);await page.getByLabel('Password',{exact:true}).fill(credentials.DEMO_PASSWORD);await page.getByRole('button',{name:'Sign in',exact:true}).click();await page.waitForURL('**'+target);
  const panel=page.locator('#payment');
  try{await panel.getByText('Agreed compensation:',{exact:false}).waitFor();}
  catch(error){fs.writeFileSync('.tmp/forge-browser-failure.txt',await page.locator('body').innerText());fs.writeFileSync('.tmp/forge-browser-requests.json',JSON.stringify(paymentRequests));await page.screenshot({path:'.tmp/forge-browser-failure.png',fullPage:true});throw error;}
  assert.match(await panel.innerText(),/100/);assert.match(await panel.innerText(),new RegExp(record.assignmentId));
  const technical=process.argv.includes('--technical'),unstarted=process.argv.includes('--unstarted');
  if(technical){await panel.getByText('Sandbox payment verified',{exact:true}).waitFor();assert.equal(await panel.getByRole('button',{name:/Pay with|Resume Safepay/}).count(),0);}
  else if(role==='publisher')assert.equal(await panel.getByRole('button',{name:unstarted?'Pay with Safepay':'Resume Safepay checkout'}).isEnabled(),true);
  else assert.equal(await panel.getByRole('button',{name:/Pay with|Resume Safepay/}).count(),0);
  if(!unstarted){await panel.locator('summary').click();await panel.getByText('Provider reference:',{exact:false}).waitFor();}
  await page.reload();await page.locator('#payment').getByText('Agreed compensation:',{exact:false}).waitFor();
  await page.setViewportSize({width:390,height:844});assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=window.innerWidth),true);
  await page.screenshot({path:`.tmp/forge-payment-${role}-mobile.png`,fullPage:true});
  results.push(`${role}: private payment amount, reference, history, refresh persistence and mobile layout`);
  if(unstarted&&role==='publisher'){
   await page.goto('http://localhost:3000'+target+'?verifyPayment=1&success=true#payment');
   await page.locator('#payment').getByText('Not started',{exact:true}).waitFor();
   assert.equal(await page.locator('#payment').getByRole('button',{name:'Pay with Safepay'}).isEnabled(),true);
   results.push('Forged success return does not create or confirm a payment; manual initiation remains available');
  }
  if(!technical&&!unstarted&&role==='publisher'){
   await page.setViewportSize({width:1440,height:1000});
   await page.goto('http://localhost:3000'+target+'?verifyPayment=1#payment');
   await page.locator('#payment').getByText('Awaiting Sandbox confirmation',{exact:true}).waitFor();
   assert.equal(new URL(page.url()).searchParams.has('verifyPayment'),false);results.push('Return marker triggers server verification; unpaid checkout remains pending');
   await page.locator('#payment').getByRole('button',{name:'Resume Safepay checkout'}).click();
   await page.waitForURL('https://sandbox.api.getsafepay.com/embedded/**');
   // Inspect hosted provider UI only. Never enter card details or submit.
   await page.waitForLoadState('domcontentloaded');await page.screenshot({path:'.tmp/forge-hosted-checkout.png',fullPage:true});
   results.push('Publisher opens existing shared Safepay hosted checkout; no card submission');
  }
  await context.close();
 }
 assert.deepEqual(errors,[]);fs.writeFileSync('.tmp/forge-payment-browser-results.json',JSON.stringify({results,errors},null,2));console.log(JSON.stringify({results,errors}));
}finally{await browser.close();}
