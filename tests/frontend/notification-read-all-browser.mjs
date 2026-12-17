import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
const require=createRequire(path.resolve(process.env.PLAYWRIGHT_PACKAGE_ROOT,'package.json'));
const {chromium}=require('playwright');
const env=Object.fromEntries(fs.readFileSync(path.join(process.env.CONFLUMIX_DEMO_DIR,'.env'),'utf8').split(/\r?\n/).filter(x=>x&&!x.startsWith('#')&&x.includes('=')).map(x=>[x.slice(0,x.indexOf('=')).trim(),x.slice(x.indexOf('=')+1).trim()]));
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe'});
const results=[];
try{
 const context=await browser.newContext({viewport:{width:1440,height:1000}});
 const page=await context.newPage();page.setDefaultTimeout(60000);page.setDefaultNavigationTimeout(120000);
 const errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.goto('http://localhost:3000/auth/login?next=%2Faccount%2Fnotifications');
 await page.getByLabel('Email address').fill(env.DEMO_EMAIL);await page.getByLabel('Password',{exact:true}).fill(env.DEMO_PASSWORD);await page.getByRole('button',{name:'Sign in',exact:true}).click();await page.waitForURL('**/account/notifications');
 await page.locator('.notification-list article').first().waitFor();
 // Remaining concurrent arrivals are FORGE; HAVEN contains only already-read rows.
 await page.locator('.notification-filters').getByRole('button',{name:'HAVEN',exact:true}).click();
 await page.waitForFunction(()=>document.querySelector('.notification-list article')&&!document.querySelector('.notification-list article.is-unread'));
 assert.equal(await page.getByRole('button',{name:'Mark All as Read',exact:true}).isEnabled(),true);
 const second=await context.newPage();second.setDefaultTimeout(60000);await second.goto('http://localhost:3000/reuse/community');await second.locator('.header-notifications').waitFor();
 // Open another tab's bell: it observes unseen independently, and remains unread.
 await second.locator('.header-notifications').click();await second.locator('.header-notification-item.is-unread').first().waitFor();
 await page.bringToFront();
 const response=page.waitForResponse(r=>r.url().includes('/api/notifications/read-all')&&r.request().method()==='POST');
 await page.getByRole('button',{name:'Mark All as Read',exact:true}).click();const saved=await response;assert.equal(saved.status(),200);assert.equal(saved.request().postData(),null);assert.equal((await saved.json()).updated,2);
 await page.waitForFunction(()=>document.querySelector('.notification-heading span')?.textContent==='0 unread');
 await second.bringToFront();await second.waitForFunction(()=>!document.querySelector('.header-notification-item.is-unread'));assert.equal(await second.locator('.header-notifications span').count(),0);
 results.push('Filtered read-only HAVEN page marked 2 unread FORGE arrivals globally; second-tab open bell synchronized read styling and badge');
 await page.bringToFront();await page.locator('.notification-filters').getByRole('button',{name:'All',exact:true}).click();await page.locator('.notification-list article').first().waitFor();
 await page.getByRole('button',{name:'Next',exact:true}).click();await page.waitForFunction(()=>document.querySelector('.notification-pagination')?.textContent.includes('Page 2')&&!document.querySelector('.notification-list article.is-unread'));
 await page.reload();await page.locator('.notification-list article').first().waitFor();assert.equal(await page.locator('.notification-list article.is-unread').count(),0);
 results.push('Read state persisted across pagination and full refresh; history retained');
 // Stop here until the controller inserts a fresh technical fixture. It must remain
 // unread/unseen after the completed bulk action and enable the bell's global action.
 fs.writeFileSync('.tmp/read-all-browser-ready','ready');console.log('READY_FOR_BELL_FIXTURE');
 for(let i=0;i<120&&!fs.existsSync('.tmp/read-all-browser-arrived');i++)await page.waitForTimeout(1000);
 assert.ok(fs.existsSync('.tmp/read-all-browser-arrived'));
 await page.evaluate(()=>window.dispatchEvent(new Event('focus')));await page.waitForFunction(()=>document.querySelector('.notification-heading span')?.textContent==='1 unread');
 await page.locator('.header-notifications').click();await page.getByRole('button',{name:/Read-all acceptance browser-later/}).waitFor();
 const bulk=page.waitForResponse(r=>r.url().includes('/api/notifications/read-all')&&r.request().method()==='POST');
 await page.locator('.header-notification-menu').getByRole('button',{name:'Mark All as Read',exact:true}).click();assert.equal((await (await bulk).json()).updated,1);
 await page.waitForFunction(()=>!document.querySelector('.header-notification-item.is-unread')&&document.querySelector('.notification-heading span')?.textContent==='0 unread');
 await second.bringToFront();await second.waitForFunction(()=>!document.querySelector('.header-notification-item.is-unread'));
 results.push('Genuinely later arrival remained unread; bell global action persisted and synchronized with history and other tab');
 assert.deepEqual(errors,[]);fs.writeFileSync('.tmp/read-all-browser-results.json',JSON.stringify({results,errors},null,2));console.log(JSON.stringify({results,errors}));
}finally{await browser.close();}
