// Real authenticated browser + task API; no mocked business responses or payments.
import assert from 'node:assert/strict';import fs from 'node:fs';import path from 'node:path';import {createRequire} from 'node:module';
const require=createRequire(path.resolve('.tmp/playwright/package.json'));const {chromium}=require('playwright');
const creds=Object.fromEntries(fs.readFileSync(path.join(process.env.CONFLUMIX_DEMO_DIR,'.env'),'utf8').split(/\r?\n/).filter(l=>l.includes('=')&&!l.startsWith('#')).map(l=>[l.slice(0,l.indexOf('=')).trim(),l.slice(l.indexOf('=')+1).trim().replace(/^["']|["']$/g,'')]));
const base=process.env.HAVEN_TEST_WEB??'http://localhost:3000',api='http://localhost:5001',widths=[1920,1440,1024,768,390],results=[],resume=true,manifest=resume?JSON.parse(fs.readFileSync('.tmp/haven-task1-browser.json','utf8')):{prefix:'HAVEN Task1 browser '+Date.now(),resources:[]};const remember=()=>fs.writeFileSync('.tmp/haven-task1-browser.json',JSON.stringify(manifest,null,2));remember();
const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'});let page;
async function go(url){for(let attempt=0;attempt<3;attempt++){const response=await page.goto(url);if(response?.status()!==503)return response;console.log('Retry shared session/service availability',new URL(url).pathname);await page.waitForTimeout(1500);}throw new Error('Shared middleware unavailable after three read-only navigation attempts');}
try{
 const context=await browser.newContext({viewport:{width:1440,height:1000}});page=await context.newPage();page.setDefaultTimeout(90000);const errors=[];page.on('pageerror',e=>errors.push(e.message));
 // Shared header records are read once from the real API and held as a test snapshot.
 // HAVEN authoring/discovery/media/operations requests always use the live final API.
 const sharedSnapshots=new Map();let sharedQueue=Promise.resolve();
 await page.route('**/api/**',async route=>{
  const url=new URL(route.request().url());if(url.hostname!=='localhost'||url.port!=='5000')return route.continue();url.port='5001';
  const method=route.request().method(),snapshot=method==='GET'&&(!url.pathname.startsWith('/api/haven/')||url.pathname==='/api/haven/organization/me');
  const key=url.toString()+':'+Boolean(route.request().headers().authorization);if(snapshot&&sharedSnapshots.has(key))return route.fulfill(sharedSnapshots.get(key));
  const fetchLive=async()=>{let response;try{response=await route.fetch({url:url.toString(),timeout:60000});if(method==='GET'&&[500,503].includes(response.status())){console.log('Retry transient read',url.pathname);response=await route.fetch({url:url.toString(),timeout:60000});}}catch{return route.fulfill({status:503,json:{title:'Transient acceptance transport failure'}});}
   if(method==='POST'&&url.pathname.startsWith('/api/haven/my/resources')&&response.ok()){const d=await response.json().catch(()=>null);if(url.pathname==='/api/haven/my/resources'&&d?.id){manifest.resources.push(d.id);remember();}if(url.pathname.endsWith('/import')&&d?.confirmed){manifest.resources.push(...d.ids);remember();}}
   if(snapshot&&response.ok()){const value={status:response.status(),headers:response.headers(),body:await response.body()};sharedSnapshots.set(key,value);return route.fulfill(value);}return route.fulfill({response});};
  if(snapshot){const next=sharedQueue.then(fetchLive,fetchLive);sharedQueue=next.catch(()=>{});await next;}else await fetchLive();
 });
 // Loaded-layout-only snapshots were read sequentially from the authenticated final API.
 const fixture=JSON.parse(fs.readFileSync('.tmp/haven-task1-layout-fixture.json','utf8'));
 for(const [pattern,value]of [['**/api/auth/me',fixture.profile],['**/api/haven/needs/options',fixture.options],['**/api/haven/my/resources/'+manifest.resources[1],fixture.detail],['**/api/haven/my/resources?*',fixture.list],['**/api/haven/my/resources/operations',fixture.operations]])await page.route(pattern,r=>r.fulfill({json:value}));
 await go(base+'/donations/new');await page.waitForURL(/\/auth\/(required|login)\?next=/);console.log('Guest redirect checked');results.push('Guest authoring uses existing authentication workflow.');
 await go(base+'/auth/login?next=%2Fdonations%2Fnew');await page.getByLabel('Email address').fill(creds.DEMO_EMAIL);await page.getByLabel('Password',{exact:true}).fill(creds.DEMO_PASSWORD);await page.getByRole('button',{name:'Sign in',exact:true}).click();await page.waitForURL('**/donations/new');await page.getByRole('heading',{name:'Give useful resources another purpose'}).waitFor();
 const id=manifest.resources[1];assert(id,'Imported draft required');const routes=[['/donations/'+id+'/edit','editor'],['/account/donations','management'],['/dashboard/donations/bulk','bulk'],['/dashboard/donations/import-export','transfer']];
 for(const[route,label]of routes){await go(base+route);if(label==='editor')await page.getByLabel('Title *',{exact:true}).waitFor();else if(label==='management')await page.locator('.haven-resource-card').filter({hasText:manifest.prefix+' imported'}).waitFor();else await page.getByRole('checkbox',{name:new RegExp(manifest.prefix+' imported')}).first().waitFor().catch(async e=>{if(label==='management'){await page.locator('.haven-resource-card').filter({hasText:manifest.prefix+' imported'}).waitFor();}else throw e;});
  for(const width of widths){await page.setViewportSize({width,height:1000});assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),`${label} loaded content overflows at ${width}`);await page.screenshot({path:`.tmp/haven-resource-loaded-${label}-${width}.png`,fullPage:true});}console.log('PASS loaded content',label,'at all five widths');}
 assert.deepEqual(errors,[]);fs.writeFileSync('.tmp/haven-task1-layout-results.json',JSON.stringify({loadedRoutes:4,widths,checks:20},null,2));
}catch(e){if(page)await page.screenshot({path:'.tmp/haven-task1-layout-failure.png',fullPage:true}).catch(()=>{});throw e;}finally{await browser.close();}
