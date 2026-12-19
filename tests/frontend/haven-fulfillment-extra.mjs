// Additional BE-DON-09/10 real-data public/contributor and post-cleanup empty acceptance.
import fs from 'node:fs';import path from 'node:path';import{createRequire}from'node:module';
const require=createRequire(path.resolve('.tmp/playwright/package.json'));const{chromium}=require('playwright');
const env=Object.fromEntries(fs.readFileSync('F:/CONFLUMIX-DEMO/.env','utf8').split(/\r?\n/).filter(l=>l.includes('=')&&!l.startsWith('#')).map(l=>[l.slice(0,l.indexOf('=')).trim(),l.slice(l.indexOf('=')+1).trim().replace(/^["']|["']$/g,'')]));
const empty=process.argv.includes('--empty'),creds=empty?{...env,...JSON.parse(fs.readFileSync('F:/CONFLUMIX-DEMO/relay/credentials.local.json','utf8'))}:env;
const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'}),results=[];
function check(ok,label){if(!ok)throw new Error(label);results.push(label);console.log('PASS',label);fs.writeFileSync('.tmp/haven-final/browser-extra'+(empty?'-empty':'')+'.json',JSON.stringify(results,null,2));}
try{
 const context=await browser.newContext(),page=await context.newPage(),errors=[];page.setDefaultTimeout(65000);page.on('pageerror',e=>errors.push(e.message));
 await page.route('**/api/**',route=>{const req=route.request(),p=new URL(req.url()).pathname;if(!['GET','HEAD','OPTIONS'].includes(req.method())&&!p.startsWith('/api/auth/'))throw new Error('Unexpected business write '+p);return route.continue();});
 async function capture(label){for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});await page.waitForTimeout(200);await page.evaluate(()=>scrollTo(0,document.documentElement.scrollHeight));await page.waitForTimeout(120);await page.evaluate(()=>scrollTo(0,0));await page.waitForTimeout(120);check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),label+' '+width+'px no overflow');await page.screenshot({path:'.tmp/haven-final/extra-'+label+'-'+width+'.png',fullPage:true});}}
 await page.goto('http://localhost:3000/auth/login');await page.getByLabel('Email address').fill(creds.DEMO_EMAIL);await page.getByLabel('Password',{exact:true}).fill(creds.DEMO_PASSWORD);await page.getByRole('button',{name:'Sign in',exact:true}).click();await page.waitForURL(url=>!url.pathname.startsWith('/auth/'),{timeout:20000}).catch(async()=>{if(!(await context.cookies()).some(c=>/^sb-.*-auth-token/.test(c.name)))throw new Error('Sign-in unavailable');});
 if(empty){
  await page.goto('http://localhost:3000/dashboard/donations/handovers');await page.getByRole('heading',{name:'No handovers to display'}).waitFor();check(!await page.locator('.haven-fulfillment__record').count(),'Genuine persisted empty handovers');await capture('genuine-empty-handovers');
  await page.goto('http://localhost:3000/dashboard/donations/analytics');await page.locator('.haven-impact').getByText('Definitions and data quality',{exact:true}).waitFor();check((await page.locator('.haven-impact').innerText()).includes('0'),'Genuine persisted empty analytics');await capture('genuine-empty-analytics');
 }else{
  await page.goto('http://localhost:3000/account/donations/contributions?tab=analytics');await page.locator('.haven-impact').getByText('Definitions and data quality',{exact:true}).waitFor();
  for(const tab of ['Overview','Needs and Fulfillment','Contributions','Matching','Handover','Financial Support','Recorded Impact']){await page.locator('.haven-impact__tabs').getByRole('button',{name:tab,exact:true}).click();await capture('donor-analytics-'+tab.replaceAll(' ','-'));}
  for(const [label,url]of [['public-landing','/donations'],['public-insights','/insights/donations']]){await page.goto('http://localhost:3000'+url);await page.getByRole('heading',{name:'From allocation to actual receipt'}).waitFor();await page.getByText('Completed handovers',{exact:true}).waitFor();check(!(await page.locator('body').innerText()).includes('Synthetic private test contact'),'Public totals omit private handover contact');await capture(label);}
 }
 check(!errors.length,'No browser runtime errors');await context.close();
}finally{await browser.close();}
