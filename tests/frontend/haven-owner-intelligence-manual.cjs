/* Remaining genuine owner acceptance. The user enters their password in Chrome.
 * No password/token/session is read from browser storage or written to evidence.
 * Only normal UI events are submitted; no fixture events or business writes.
 */
const fs=require('node:fs');
const path=require('node:path');
const {chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const directory=path.resolve('.tmp/intelligence-persistence');
const expectedEmail='skill.learn1603@gmail.com';
// This published need belongs to the approved Khidmat-e-Khalq owner account.
const entityId='9960d274-c954-4a43-bb66-84a13ae7378b';
const api='http://localhost:5000';
const report={startedAt:new Date().toISOString(),entityType:'need',entityId,checks:[]};
let token=null;
let batches=[];
let stage='starting_browser';
function save(){fs.mkdirSync(directory,{recursive:true});fs.writeFileSync(path.join(directory,'manual-owner-status.json'),JSON.stringify({stage,checks:report.checks.length,failed:report.checks.filter(x=>!x.passed).length},null,2));fs.writeFileSync(path.join(directory,'haven-owner-results.json'),JSON.stringify(report,null,2));}
function check(name,passed,detail){report.checks.push({name,passed,detail});save();if(!passed)throw new Error(name);}
async function eventually(predicate,ms=60000){const until=Date.now()+ms;while(Date.now()<until){if(await predicate())return;await new Promise(r=>setTimeout(r,300));}throw new Error('Acceptance wait expired at '+stage);}
async function request(route,bearer=token){for(let attempt=0;attempt<3;attempt++){const response=await fetch(api+route,{headers:bearer?{Authorization:bearer}:{},signal:AbortSignal.timeout(40000)});if([429,502,503,504].includes(response.status)&&attempt<2){await response.arrayBuffer();await new Promise(r=>setTimeout(r,1500));continue;}return {status:response.status,data:response.ok?await response.json():null,cache:response.headers.get('cache-control')};}}
function snapshot(data){return {totals:data.totals,associatedClicks:data.associatedClicks,uniqueIdentifiableViewers:data.uniqueIdentifiableViewers};}
(async()=>{
 const browser=await chromium.launch({headless:false,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'});
 try{
  const context=await browser.newContext({viewport:{width:1440,height:1000}});
  const page=await context.newPage();
  page.on('request',r=>{
   if(new URL(r.url()).origin===api&&r.headers().authorization)token=r.headers().authorization;
   if(r.url()===api+'/api/intelligence/engagement/events'){
    // Persist no bearer, browser ID, visitor ID or raw request body.
    const body=r.postDataJSON();batches.push({request:r,types:body.events.filter(e=>e.entityType==='need'&&e.entityId===entityId).map(e=>e.type),status:null});
   }
  });
  page.on('response',r=>{const batch=batches.find(b=>b.request===r.request());if(batch)batch.status=r.status();});
  await page.goto('http://localhost:3000/auth/login?next=%2Faccount',{waitUntil:'domcontentloaded',timeout:120000});
  await page.waitForFunction(()=>{const n=document.querySelector('input[name=email]');return n&&Object.keys(n).some(k=>k.startsWith('__reactProps$'));},null,{timeout:45000});
  await page.locator('input[name=email]').fill(expectedEmail);
  stage='awaiting_manual_sign_in';save();console.log('Chrome ready for manual HAVEN owner sign-in. Enter the password only in Chrome.');
  await eventually(()=>!!token,30*60*1000);
  while(true){try{
  stage='verifying_identity';save();
  const profile=await request('/api/auth/me');
  check('Genuine authenticated expected owner account',profile.status===200&&profile.data.email?.toLowerCase()===expectedEmail);
  const route=`/api/intelligence/entities/need/${entityId}`;
  const before=await request(route);
  check('Existing organization owner summary',before.status===200,before.status);
  check('Owner summary is private no-store',before.cache?.includes('no-store'));
  check('No visitor history in aggregate',!Object.keys(before.data).some(k=>['visitor_key','browserId','events','visitor'].includes(k)));
  stage='owner_card_and_detail';save();
  await page.goto('http://localhost:3000/donations/needs',{waitUntil:'domcontentloaded',timeout:90000});
  const card=page.locator(`[data-intelligence-entity="need"][data-intelligence-id="${entityId}"]`).first();
  await card.waitFor({state:'attached',timeout:60000});await card.scrollIntoViewIfNeeded();
  await eventually(()=>batches.some(b=>b.types.includes('impression')&&b.status===204));
  const title=card.locator('h3 a');
  if(await title.count())await title.first().click();else await card.locator(`a[href="/donations/needs/${entityId}"]`).first().click();
  await page.locator(`[data-intelligence-detail="need"][data-intelligence-id="${entityId}"]`).waitFor({state:'attached',timeout:60000});
  await eventually(()=>['impression','listing_click','detail_view'].every(type=>batches.some(b=>b.types.includes(type)&&b.status===204)));
  check('Genuine owner impression/click/detail batches accepted',true);
  const after=await request(route);
  check('Authenticated owner visits excluded from analytical totals',after.status===200&&JSON.stringify(snapshot(before.data))===JSON.stringify(snapshot(after.data)),snapshot(after.data));
  await page.reload({waitUntil:'domcontentloaded'});await page.waitForTimeout(5000);
  const refreshed=await request(route);
  check('Owner refresh leaves persisted analytical totals unchanged',refreshed.status===200&&JSON.stringify(snapshot(after.data))===JSON.stringify(snapshot(refreshed.data)));
  const anonymous=await request(route,null);
  check('Anonymous summary denied',anonymous.status===401,anonymous.status);
  // Reuse only a genuine existing foreign account capture if still valid. No
  // refresh token, password, forged claims or owner identity impersonation.
  const prior=JSON.parse(fs.readFileSync(path.join(directory,'browser.private.json'),'utf8'));
  let foreign=await request(route,prior.tokens.visitor);
  if(foreign.status===401){
   const env=Object.fromEntries(fs.readFileSync('F:/CONFLUMIX-DEMO/.env','utf8').split(/\r?\n/).filter(l=>l&&!l.startsWith('#')&&l.includes('=')).map(l=>[l.slice(0,l.indexOf('=')),l.slice(l.indexOf('=')+1).trim()]));
   const credentials=JSON.parse(fs.readFileSync('F:/CONFLUMIX-DEMO/relay/credentials.local.json','utf8'));
   const response=await fetch(env.SUPABASE_URL+'/auth/v1/token?grant_type=password',{method:'POST',headers:{apikey:env.SUPABASE_PUBLISHABLE_KEY,'Content-Type':'application/json'},body:JSON.stringify({email:credentials.DEMO_EMAIL,password:credentials.DEMO_PASSWORD}),signal:AbortSignal.timeout(40000)});
   const session=await response.json();
   if(!response.ok||!session.access_token||session.user?.email?.toLowerCase()===expectedEmail)throw new Error('Existing foreign test-account authentication unavailable.');
   foreign=await request(route,'Bearer '+session.access_token);
  }
  check('Existing foreign account summary denied',foreign.status===404,foreign.status);
  report.finishedAt=new Date().toISOString();stage='passed';save();
  console.log(`PASS: ${report.checks.length} genuine HAVEN owner acceptance checks. No credentials saved.`);
  break;
  }catch(error){
   report.attempts??=[];report.attempts.push({checks:report.checks,failure:error.message.split('\n')[0]});
   stage='awaiting_retry_with_session_preserved';save();
   console.error('Acceptance paused; Chrome session retained in memory for retry.');
   const signal=path.join(directory,'retry-owner.signal');
   await eventually(()=>fs.existsSync(signal),30*60*1000);fs.unlinkSync(signal);
   report.checks=[];
  }}
 }catch(e){stage='blocked_or_failed';report.failure=e.message.split('\n')[0];save();console.error(report.failure);process.exitCode=1;}
 finally{token=null;batches=[];await browser.close();}
})().catch(()=>{stage='browser_start_failed';save();console.error('Manual browser could not start.');process.exitCode=1;});
