// UI contract tests use explicitly mocked HAVEN responses, never hosted organization writes.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
const require=createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT||'.tmp/playwright','package.json'));
const {chromium}=require('playwright');
const demo=process.env.CONFLUMIX_DEMO_DIR;
if(!demo)throw new Error('Set CONFLUMIX_DEMO_DIR to the approved local test configuration.');
const env=Object.fromEntries(fs.readFileSync(path.join(demo,'.env'),'utf8').split(/\r?\n/).filter(s=>s&&!s.startsWith('#')&&s.includes('=')).map(s=>[s.slice(0,s.indexOf('=')).trim(),s.slice(s.indexOf('=')+1).trim()]));
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'});
const results=[],errors=[];
try {
 const context=await browser.newContext({viewport:{width:1440,height:1000}}),page=await context.newPage();
 page.setDefaultTimeout(45000);page.setDefaultNavigationTimeout(90000);page.on('pageerror',e=>errors.push(e.message));
 await page.goto('http://localhost:3000/auth/login?next=%2Fdonations');
 await page.getByLabel('Email address').fill(env.DEMO_EMAIL);await page.getByLabel('Password',{exact:true}).fill(env.DEMO_PASSWORD);
 await page.getByRole('button',{name:'Sign in',exact:true}).click();await page.waitForURL('**/donations');
 let org=null;let failure=false;let writes=0;
 const headers={'access-control-allow-origin':'http://localhost:3000','access-control-allow-headers':'authorization,content-type','access-control-allow-methods':'GET,PUT,POST,DELETE,OPTIONS'};
 const empty={state:'empty',resourceCount:0,availableResourceCount:0,activeNeedCount:0,unmatchedNeedCount:0,pendingClaimCount:0,completedHandoverCount:0,eligibleHandoverCount:0,completionRate:null,durationSampleCount:0,meanFulfilmentHours:null,medianFulfilmentHours:null,activity:[],handoverStatuses:[],contributionCategories:[],mostFrequentCategories:[],allocationGroups:[],estimatedContributionValue:null,quality:{duplicates:0},definitions:{scope:'UI mock only'}};
 await page.route('**/api/haven/organization/**',async route=>{
  const req=route.request(),url=new URL(req.url());
  if(req.method()==='OPTIONS')return route.fulfill({status:204,headers});
  if(url.pathname.endsWith('/analytics'))return route.fulfill({status:failure?503:200,headers,json:failure?{title:'Analytics service failed'}:empty});
  if(req.method()==='PUT'){
   const body=req.postDataJSON();writes++;
   if(body.profile.name.length<2)return route.fulfill({status:400,headers,json:{title:'Validation failed',errors:{name:['Enter an organization name.']}}});
   org={id:'11111111-1111-1111-1111-111111111111',profile:body.profile,version:(org?.version??0)+1,completedAt:body.complete?'2026-12-18T00:00:00Z':null,verificationStatus:'unverified',documents:[]};
   return route.fulfill({status:200,headers,json:{id:org.id,version:org.version,complete:!!org.completedAt}});
  }
  return route.fulfill({status:200,headers,json:{organization:org,eligible:!!org?.completedAt,completeness:org?{completed:org.completedAt?12:1,total:12,missing:[]}:undefined,defaults:{email:env.DEMO_EMAIL,representative:'Test representative'}}});
 });
 await page.goto('http://localhost:3000/donations/organization/register');
 await page.getByLabel('Organization name',{exact:false}).waitFor();
 await page.getByRole('button',{name:'Save draft',exact:true}).click();
 await page.getByRole('alert').getByText('Validation failed',{exact:false}).waitFor();
 assert.ok(await page.locator('#haven-name[aria-invalid=true]').count());
 await page.locator('#haven-name').fill('UI test organization');await page.getByRole('button',{name:'Save draft',exact:true}).click();
 await page.getByText('Organization profile saved.',{exact:true}).waitFor();
 results.push('Mocked draft save and field validation');
 for(const width of [1440,1024,768,390]){await page.setViewportSize({width,height:900});assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);}
 results.push('Profile responsive at 1440/1024/768/390');
 await page.locator('#haven-organizationType').selectOption('ngo');
 for(const [key,value] of Object.entries({mission:'Local support',description:'Operational organization information',phone:'+923001234567',address:'Test office',city:'Karachi',operationalArea:'Karachi',designation:'Coordinator',beneficiaryGroups:'Families'}))await page.locator('#haven-'+key).fill(value);
 await page.getByRole('button',{name:'Complete profile and open Studio'}).click();await page.waitForURL('**/dashboard/donations');
 await page.getByRole('heading',{name:'Organization profile complete',exact:true}).waitFor().catch(async e=>{fs.writeFileSync('.tmp/haven-ui-failure.txt',await page.locator('body').innerText());console.log(JSON.stringify({errors,orgComplete:!!org?.completedAt,writes,url:page.url()}));throw e;});
 await page.getByText('No persisted operational activity yet.',{exact:false}).waitFor();
 assert.equal(await page.locator('.haven-chart svg').count(),4);
 assert.match(await page.locator('.haven-metrics').nth(1).innerText(),/Insufficient data/);
 await page.reload();await page.getByRole('heading',{name:'Organization profile complete',exact:true}).waitFor();
 results.push('Mocked completion, unverified Studio access, reload and four empty chart structures');
 for(const width of [1440,1024,768,390]){await page.setViewportSize({width,height:900});assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);}
 await page.screenshot({path:'.tmp/haven-studio-mobile.png',fullPage:true});
 results.push('Studio responsive at 1440/1024/768/390');
 failure=true;await page.reload();await page.getByRole('alert').getByText('Analytics service failed',{exact:false}).waitFor();
 assert.equal(await page.locator('.haven-chart svg').count(),4);
 assert.match(await page.locator('.haven-metrics').first().innerText(),/Unavailable/);
 assert.equal(await page.getByText('No persisted operational activity yet.',{exact:false}).count(),0);
 results.push('Mocked service failure remains distinct from zero and retains chart structures');
 await page.getByRole('navigation',{name:'Organization Studio'}).getByRole('link',{name:'Organization profile',exact:true}).click();
 await page.getByRole('heading',{name:'Organization profile',exact:true}).waitFor();
 assert.equal(await page.locator('#haven-name').inputValue(),'UI test organization');
 results.push('Mocked sidebar navigation retains persisted response');
 assert.equal(writes,3);assert.deepEqual(errors,[]);
 await context.close();
 console.log(JSON.stringify({mode:'HAVEN API MOCKS — not database persistence or authorization acceptance',results},null,2));
}finally{await browser.close();}
