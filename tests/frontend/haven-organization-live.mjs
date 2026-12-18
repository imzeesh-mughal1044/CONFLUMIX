// Actual persisted organization browser reads/edits, using only the labelled acceptance fixture.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
const require=createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT||'.tmp/playwright','package.json'));
const {chromium}=require('playwright');
const demo=process.env.CONFLUMIX_DEMO_DIR;
const env=Object.fromEntries(fs.readFileSync(path.join(demo,'.env'),'utf8').split(/\r?\n/).filter(s=>s&&!s.startsWith('#')&&s.includes('=')).map(s=>[s.slice(0,s.indexOf('=')).trim(),s.slice(s.indexOf('=')+1).trim()]));
const manifest=JSON.parse(fs.readFileSync(process.env.HAVEN_TEST_MANIFEST||'.tmp/haven-live-manifest.json','utf8'));
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'});
const results=[],errors=[];
try{
 const context=await browser.newContext({viewport:{width:1440,height:1000}}),page=await context.newPage();
 page.setDefaultTimeout(60000);page.setDefaultNavigationTimeout(120000);page.on('pageerror',e=>errors.push(e.message));
 await page.goto('http://localhost:3000/auth/login?next=%2Fdashboard%2Fdonations');
 await page.getByLabel('Email address').fill(env.DEMO_EMAIL);await page.getByLabel('Password',{exact:true}).fill(env.DEMO_PASSWORD);await page.getByRole('button',{name:'Sign in',exact:true}).click();await page.waitForURL('**/dashboard/donations');
 await page.getByRole('heading',{name:manifest.organizations[0].name,exact:true}).waitFor();
 await page.getByRole('heading',{name:'Organization profile complete',exact:true}).waitFor();
 if(process.argv.includes('--analytics-down')){
  await page.getByRole('alert').filter({hasText:/Recorded activity could not be analyzed|HAVEN analytics unavailable/}).waitFor();
  assert.equal(await page.locator('.haven-chart svg').count(),4);
  assert.match(await page.locator('.haven-metrics').first().innerText(),/Unavailable/);
  assert.equal(await page.getByText('No persisted operational activity yet.',{exact:false}).count(),0);
  console.log('Actual FastAPI outage: unavailable values, explicit error, four retained chart structures, no false zero state');
  await context.close();
 }else{
 await page.getByText('No persisted operational activity yet.',{exact:false}).waitFor();
 assert.equal(await page.locator('.haven-chart svg').count(),4);results.push('Real unverified completed organization Studio and empty SQL/Python charts');
 for(const width of [1440,1024,768,390]){await page.setViewportSize({width,height:900});assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);}
 results.push('Real Studio responsive at four widths');
 await page.getByRole('navigation',{name:'Organization Studio'}).getByRole('link',{name:'Organization profile',exact:true}).click();
 await page.locator('#haven-name').waitFor();assert.equal(await page.locator('#haven-name').inputValue(),manifest.organizations[0].name);
 const mission='Real browser persisted edit '+manifest.prefix;
 await page.locator('#haven-mission').fill(mission);await page.getByRole('button',{name:'Save changes',exact:true}).click();await page.getByText('Organization profile saved.',{exact:true}).waitFor();await page.reload();await page.locator('#haven-name').waitFor();
 assert.equal(await page.locator('#haven-mission').inputValue(),mission);results.push('Real profile browser edit and refresh persistence');
 assert.equal(await page.getByRole('button',{name:'Download',exact:true}).count(),1);
 for(const width of [1440,1024,768,390]){await page.setViewportSize({width,height:900});assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);}
 results.push('Private document metadata and responsive profile');
 assert.deepEqual(errors,[]);await context.close();console.log(JSON.stringify({mode:'Actual persisted organization; no API mocks',results},null,2));
 }
}finally{await browser.close();}
