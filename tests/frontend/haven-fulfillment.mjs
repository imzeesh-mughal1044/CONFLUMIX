// Actual authentication and bounded persisted acceptance records. No browser business writes.
// Empty/error/loading responses are explicit visual fixtures, never database evidence.
import fs from 'node:fs';import path from 'node:path';import{createRequire}from'node:module';
const require=createRequire(path.resolve('.tmp/playwright/package.json'));const{chromium}=require('playwright');
const env=Object.fromEntries(fs.readFileSync('F:/CONFLUMIX-DEMO/.env','utf8').split(/\r?\n/).filter(l=>l.includes('=')&&!l.startsWith('#')).map(l=>[l.slice(0,l.indexOf('=')).trim(),l.slice(l.indexOf('=')+1).trim().replace(/^["']|["']$/g,'')]));
const other={...env,...JSON.parse(fs.readFileSync('F:/CONFLUMIX-DEMO/relay/credentials.local.json','utf8'))};
const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=[],widths=[1920,1440,1024,768,390];let writes=0;const blockedWrites=[];
function check(ok,label){if(!ok)throw new Error(label);results.push(label);console.log('PASS',label);fs.writeFileSync('.tmp/haven-final/browser-results.json',JSON.stringify(results,null,2));}
try{for(const[role,creds]of[['organization',other],['donor',env]]){
 const context=await browser.newContext(),page=await context.newPage(),errors=[];page.setDefaultTimeout(65000);page.on('pageerror',e=>errors.push(e.message));let state='real',latest;
 page.on('response',async response=>{if(state==='real'&&response.url().includes('/api/haven/fulfillment/')&&response.url().includes('/analytics')&&response.ok())try{latest=await response.json();}catch{}});
 await page.route('**/api/**',async route=>{const req=route.request(),p=new URL(req.url()).pathname;
  if(!['GET','HEAD','OPTIONS'].includes(req.method())&&!p.startsWith('/api/auth/')){writes++;blockedWrites.push({method:req.method(),path:p});console.log("BLOCKED_WRITE",req.method(),p);fs.writeFileSync(".tmp/haven-final/browser-blocked-writes.json",JSON.stringify(blockedWrites,null,2));return route.abort();}
  if(state!=='real'&&p.includes('/api/haven/fulfillment/')){
   if(state==='error')return route.fulfill({status:503,json:{title:'Controlled visual service failure'}});
   if(state==='loading')await new Promise(resolve=>setTimeout(resolve,8000));
   if(p.endsWith('/handovers'))return route.fulfill({json:{actorId:role,items:[]}});
   if(p.endsWith('/analytics')&&latest)return route.fulfill({json:{...latest,state:'empty',kpis:Object.fromEntries(Object.keys(latest.kpis).map(k=>[k,0])),quantities:[],receiptQuantities:[],needProgress:[],charts:Object.fromEntries(Object.keys(latest.charts).map(k=>[k,[]])),matching:{fresh:true,eligible:0,converted:0,percentage:null},receiptDurationHours:{mean:null,median:null,standardDeviation:null,q1:null,q3:null,sampleCount:0}}});
  }return route.continue();
 });
 async function go(url){for(let i=0;i<3;i++){const response=await page.goto('http://localhost:3000'+url);if(response?.status()!==503)return;await page.waitForTimeout(1200);}throw new Error('Shared middleware unavailable after three safe attempts');}
 async function capture(label){for(const width of widths){await page.setViewportSize({width,height:1000});await page.waitForTimeout(150);if(label.startsWith('actual-analytics'))await page.locator('.haven-impact').getByText('Definitions and data quality',{exact:true}).waitFor();check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),`${role} ${label} ${width}px no horizontal overflow`);if(!await page.getByRole('dialog').count()){await page.evaluate(()=>window.scrollTo(0,document.documentElement.scrollHeight));await page.waitForTimeout(120);await page.evaluate(()=>window.scrollTo(0,0));await page.waitForTimeout(120);}await page.screenshot({path:`.tmp/haven-final/${role}-${label}-${width}.png`,fullPage:true});}}
 await go('/auth/login?next='+encodeURIComponent(role==='organization'?'/dashboard/donations/handovers':'/account/donations/contributions?tab=handovers'));
 await page.getByLabel('Email address').fill(creds.DEMO_EMAIL);await page.getByLabel('Password',{exact:true}).fill(creds.DEMO_PASSWORD);await page.getByRole('button',{name:'Sign in',exact:true}).click();
 await page.waitForURL(url=>!url.pathname.startsWith('/auth/'),{timeout:20000}).catch(async()=>{if(!(await context.cookies()).some(c=>/^sb-.*-auth-token/.test(c.name)))throw new Error('Actual sign-in unavailable');});
 const home=role==='organization'?'/dashboard/donations/handovers':'/account/donations/contributions?tab=handovers';await go(home);
 for(let attempt=0;attempt<3;attempt++){await page.waitForTimeout(1500);if(await page.getByRole('button',{name:'Retry handovers',exact:true}).count()){await page.getByRole('button',{name:'Retry handovers',exact:true}).click();continue;}if(await page.locator('.haven-fulfillment__record').count())break;await page.locator('.haven-fulfillment__record').first().waitFor();break;}
 await page.locator('.haven-fulfillment__record').first().waitFor();check((await page.locator('.haven-fulfillment').innerText()).includes('HAVEN final bounded'),'Actual '+role+' bounded persisted allocation rendered');await capture('actual-handovers');
 const ready=page.locator('.haven-fulfillment__record').filter({has:page.getByRole('button',{name:'Reschedule handover',exact:true})}).first();
 await ready.getByRole('button',{name:'Reschedule handover',exact:true}).click();await page.getByRole('dialog').waitFor();await capture('actual-scheduling-dialog');await page.keyboard.press('Escape');
 if(role==='organization'){
  await ready.getByRole('button',{name:'Confirm actual receipt',exact:true}).click();const dialog=page.getByRole('dialog');await dialog.waitFor();check(!await dialog.getByRole('checkbox').isChecked(),'Receipt confirmation is explicitly unchecked');await capture('actual-receipt-dialog');await page.keyboard.press('Escape');
  check(await page.locator('#organization-navigation a[aria-current=page]').getAttribute('href')==='/dashboard/donations/handovers','Studio highlights Handover and Delivery');
  await go('/dashboard/donations/analytics');await page.getByRole('heading',{name:'Recorded fulfillment and support'}).waitFor();await page.locator('.haven-impact').getByText('Definitions and data quality',{exact:true}).waitFor();
  for(const tab of['Overview','Needs and Fulfillment','Contributions','Matching','Handover','Financial Support','Recorded Impact']){await page.locator('.haven-impact__tabs').getByRole('button',{name:tab,exact:true}).click();await capture('actual-analytics-'+tab.replaceAll(' ','-'));}
  check(latest?.kpis?.confirmedFinancialMinor===0,'Actual physical fixtures do not become financial support');
 }else{
  for(const[scope,url]of[['trove','/dashboard/new-products/haven?tab=handovers'],['professional-relay','/dashboard/reuse/haven?tab=handovers'],['community-relay','/account/reuse/listings/haven?tab=handovers']]){await go(url);await page.getByRole('heading',{name:'Handover and Delivery',exact:true}).waitFor();await page.waitForTimeout(1200);await capture('actual-'+scope);check(!await page.locator('#organization-navigation').count(),scope+' contributor stays outside Organization Studio');}
  await go('/dashboard/tasks/publisher/haven?tab=analytics');await page.getByRole('heading',{name:'HAVEN Contributions',exact:true}).waitFor();check(!await page.getByRole('link',{name:'Handover and Delivery',exact:true}).count(),'FORGE financial workspace has no physical handover tab');await capture('actual-forge-preservation');
 }
 state='empty';await go(home);await page.getByRole('heading',{name:'No handovers to display'}).waitFor();await capture('controlled-empty');
 state='error';await page.getByRole('button',{name:'Refresh handovers',exact:true}).click();await page.getByRole('heading',{name:'Handover records unavailable'}).waitFor();await capture('controlled-error');
 state='loading';await page.getByRole('button',{name:'Retry handovers',exact:true}).click();await page.getByText('Loading authorized handovers…',{exact:true}).waitFor();await capture('controlled-loading');
 check(!errors.length,role+' no browser runtime errors');await context.close();
}check(blockedWrites.every(r=>r.method==='POST'&&r.path==='/api/seller/trove/engagement/refresh'),'Only existing automatic TROVE engagement refresh attempted; blocked before transmission');check(writes===blockedWrites.length,'All non-auth browser writes blocked; no payment or contribution mutation sent');}finally{await browser.close();}
