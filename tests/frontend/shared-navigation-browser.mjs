import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
const require=createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT,'package.json'));
const {chromium}=require('playwright');
const demo=process.env.CONFLUMIX_DEMO_DIR;
const env=Object.fromEntries(fs.readFileSync(path.join(demo,'.env'),'utf8').split(/\r?\n/).filter(x=>x&&!x.startsWith('#')&&x.includes('=')).map(x=>[x.slice(0,x.indexOf('=')).trim(),x.slice(x.indexOf('=')+1).trim()]));
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'});
const results=[];const errors=[];
try {
 const context=await browser.newContext({viewport:{width:1440,height:1000}});
 const page=await context.newPage();page.setDefaultNavigationTimeout(120000);page.setDefaultTimeout(60000);page.on('pageerror',e=>errors.push(e.message));
 await page.goto('http://localhost:3000/reuse/community');
 await page.getByRole('heading',{name:'Explore Community',exact:true}).waitFor({timeout:60000});
 assert.ok(await page.getByRole('link',{name:'My Listings',exact:true}).count());
 await page.goto('http://localhost:3000/auth/login?next=%2Freuse%2Fcommunity');
 await page.getByLabel('Email address').fill(env.DEMO_EMAIL);
 await page.getByLabel('Password',{exact:true}).fill(env.DEMO_PASSWORD);
 await page.getByRole('button',{name:'Sign in',exact:true}).click();
 await page.waitForURL(url=>!url.pathname.startsWith('/auth/login'),{timeout:60000});
 const bell=page.locator('.header-notifications');await bell.waitFor();
 await page.waitForFunction(()=>document.querySelector('.header-notifications span'));
 await bell.click();await page.locator('.header-notification-item').first().waitFor();
 await page.waitForFunction(()=>!document.querySelector('.header-notifications span'),{timeout:30000});
 assert.ok(await page.locator('.header-notification-item.is-unread').count());
 await bell.click();await bell.click();await page.waitForTimeout(1200);assert.equal(await bell.locator('span').count(),0);
 await bell.click();
 const second=await context.newPage();await second.goto('http://localhost:3000/tasks');await second.locator('.header-notifications').waitFor();
 await page.reload();await page.locator('.header-notifications').waitFor();assert.equal(await page.locator('.header-notifications span').count(),0);
 results.push('Persisted opening/reopening/refresh and marketplace switching retain unseen=0 with unread rows.');
 fs.writeFileSync('.tmp/shared-browser-ready.json',JSON.stringify({ready:true}));
 console.log('READY_FOR_NEW_NOTIFICATION');
 for(let n=0;n<120&&!fs.existsSync('.tmp/shared-browser-arrived');n++)await page.waitForTimeout(1000);
 assert.ok(fs.existsSync('.tmp/shared-browser-arrived'),'new notification signal');
 await page.bringToFront();await page.evaluate(()=>window.dispatchEvent(new Event('focus')));
 await page.waitForFunction(()=>document.querySelector('.header-notifications span')?.textContent==='1',{timeout:40000});
 await second.bringToFront();await second.evaluate(()=>window.dispatchEvent(new Event('focus')));
 await second.waitForFunction(()=>document.querySelector('.header-notifications span')?.textContent==='1',{timeout:40000});
 // A failed acknowledgement must retain the real server badge and show retry.
 await page.bringToFront();await page.route('**/api/notifications/seen',route=>route.fulfill({status:503,contentType:'application/json',body:JSON.stringify({error:'Controlled acknowledgement failure'})}));
 await page.locator('.header-notifications').click();await page.locator('.header-notification-menu [role=alert]').waitFor();
 assert.equal(await page.locator('.header-notifications span').textContent(),'1');
 await page.unroute('**/api/notifications/seen');await page.locator('.header-notification-menu').getByRole('button',{name:'Retry',exact:true}).click();
 await page.waitForFunction(()=>!document.querySelector('.header-notifications span'),{timeout:30000});
 await second.bringToFront();await second.waitForFunction(()=>!document.querySelector('.header-notifications span'),{timeout:30000});
 await page.bringToFront();await page.getByRole('button',{name:/Shared integration browser arrival/}).click();
 await page.waitForURL('**/account/notifications');await page.locator('.notification-list article').first().waitFor();
 assert.ok(await page.getByRole('heading',{name:'Shared integration browser arrival',exact:true}).count());
 results.push('New arrival, failed acknowledgement/retry, cross-tab invalidation, individual read and history retention passed.');
 for(const width of [1920,1440,1024,768,390]) {
  await page.setViewportSize({width,height:1000});
  for(const route of ['/new-products','/reuse/community','/tasks','/donations']) {
   await page.goto('http://localhost:3000'+route,{waitUntil:'domcontentloaded'});
   await page.locator('.header-notifications').waitFor({timeout:60000});
   await page.waitForTimeout(800);
   const metrics=await page.evaluate(()=>({width:innerWidth,scroll:document.documentElement.scrollWidth,bell:document.querySelector('.header-notifications').getBoundingClientRect().width,nav:document.querySelectorAll('.marketplace-context-nav a').length}));
   assert.ok(metrics.scroll<=width+1,JSON.stringify({route,...metrics}));assert.ok(metrics.bell>=40);assert.ok(metrics.nav>=4);
   results.push(`${width}px ${route}: no document overflow, bell and contextual navigation available`);console.log(`PASS ${width}px ${route}`);
  }
  await page.locator('.header-notifications').click();
  const rect=await page.locator('.header-notification-menu').boundingBox();assert.ok(rect.x>=0&&rect.x+rect.width<=width+1);
  await page.keyboard.press('Escape');assert.equal(await page.locator('.header-notification-menu').count(),0);
  await page.screenshot({path:`.tmp/shared-nav-${width}.png`,fullPage:false});
 }
 assert.equal(errors.length,0,JSON.stringify(errors));
 fs.writeFileSync('.tmp/shared-browser-results.json',JSON.stringify({results,errors},null,2));
 console.log(JSON.stringify({passed:results.length,errors}));
} finally {await browser.close();}
