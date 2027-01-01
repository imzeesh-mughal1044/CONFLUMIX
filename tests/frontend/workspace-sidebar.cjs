// Read-only sidebar acceptance. Existing approved accounts are loaded by the helper;
// never save cookies, storage state, request headers, passwords or signed media URLs.
const assert=require('node:assert/strict');
const {fs,path,chromium,login}=require('./relay-resale-browser.cjs');
const output=path.resolve(process.env.CONFLUMIX_WORKSPACE_EVIDENCE||'.tmp/theme-restoration/workspaces');fs.mkdirSync(output,{recursive:true});
const cases={community:[['trove','/dashboard/new-products'],['publisher','/dashboard/tasks/publisher'],['community','/account/reuse/listings']],professional:[['relay','/dashboard/reuse'],['solver','/dashboard/tasks/solver'],['resource','/account/donations'],['contributor','/account/donations/contributions']]};
const only=process.argv.find(x=>x.startsWith('--only='))?.slice(7);
cases.haven=[['organization','/dashboard/donations']];
const results=[],errors=[];
async function inspect(page,name){
 await page.locator('.workspace-identity__name').first().waitFor({timeout:90000});
 await page.waitForFunction(()=>{const n=document.querySelector('.workspace-identity__name');return n&&!/^(Your workspace|Your store|Your organization)$/.test(n.textContent.trim())},undefined,{timeout:75000});
 const identity=await page.locator('.workspace-identity__name').first().textContent();
 await page.waitForFunction(()=>[...document.querySelectorAll('.workspace-identity img')].every(i=>i.complete),undefined,{timeout:45000});
 await page.waitForTimeout(250);
 const sidebar=page.locator('.seller-sidebar');const hasSidebar=await sidebar.count()>0;
 const container=hasSidebar?sidebar:page.locator('.workspace-management-nav').first();
 await container.waitFor();
 const links=await container.locator('a').evaluateAll(es=>es.map(e=>({label:e.textContent.trim(),href:e.getAttribute('href'),icon:e.querySelector('svg')?.innerHTML})));
 assert(links.length>0,'Workspace navigation must be visible');
 assert(links.every(x=>x.icon),'Every management link needs an icon');
 assert.equal(new Set(links.map(x=>x.icon)).size,links.length,'Unrelated links must not repeat glyphs');
 for(const colorScheme of ['light','dark']){
  await page.emulateMedia({colorScheme});
  for(const width of [1920,1440,1024,768,390]){
   await page.setViewportSize({width,height:1000});await page.waitForTimeout(150);
   const toggle=page.locator('.seller-nav-toggle');
   if(hasSidebar&&await toggle.isVisible()&&await toggle.getAttribute('aria-expanded')!=='true')await toggle.click();
   const metrics=await container.evaluate(e=>{const s=getComputedStyle(e),a=e.querySelector('a[aria-current=page]')||e.querySelector('a'),v=getComputedStyle(a);return {background:s.backgroundColor,text:v.color,focus:v.outlineColor,selected:getComputedStyle(e).getPropertyValue('--workspace-nav-selected').trim(),overflow:document.documentElement.scrollWidth>innerWidth,broken:[...document.querySelectorAll('.workspace-identity img')].some(i=>!i.complete||!i.naturalWidth),sidebarOverflow:e.scrollWidth>e.clientWidth,scrollable:['auto','scroll'].includes(s.overflowX),identityImage:!!document.querySelector('.workspace-identity img')};});
   if(hasSidebar)assert.equal(metrics.background,'rgb(255, 255, 255)',`${name}/${width}/${colorScheme} original white sidebar`);
   assert.equal(await container.evaluate(e=>getComputedStyle(e).getPropertyValue('--workspace-nav-text').trim()),'#355457','Original TROVE navigation text under either OS preference');
   const palette=await container.evaluate(e=>{const h=e.querySelector('h2'),a=e.querySelector('a.is-active');return {section:h?getComputedStyle(h).color:null,active:a?getComputedStyle(a).backgroundColor:null,indicator:a?getComputedStyle(a).boxShadow:null};});
   if(palette.section)assert.equal(palette.section,'rgb(106, 126, 128)','Original muted section heading');
   if(palette.active){assert.equal(palette.active,'rgb(226, 240, 240)','Original pale teal active state');assert(palette.indicator.includes('rgb(11, 93, 99)'),'Original teal active indicator');}
   Object.assign(metrics,palette);
   assert(!metrics.overflow,`${name}/${width} document overflow`);assert(!metrics.sidebarOverflow||(!hasSidebar&&metrics.scrollable),`${name}/${width} unintended nav overflow`);assert(!metrics.broken,`${name}/${width} broken identity image`);
   const minimumContrast=await container.locator('a').evaluateAll(es=>{
    const rgb=s=>(s.match(/[\d.]+/g)||[]).map(Number);
    const luminance=xs=>xs.slice(0,3).map(v=>{v/=255;return v<=.04045?v/12.92:((v+.055)/1.055)**2.4}).reduce((n,v,i)=>n+v*[.2126,.7152,.0722][i],0);
    return Math.min(...es.map(e=>{let bg=[255,255,255];for(let p=e;p;p=p.parentElement){const c=rgb(getComputedStyle(p).backgroundColor);if(c.length===3||c[3]===1){bg=c;break;}}const a=luminance(rgb(getComputedStyle(e).color)),b=luminance(bg);return (Math.max(a,b)+.05)/(Math.min(a,b)+.05);}));
   });assert(minimumContrast>=4.5,`${name}/${width}/${colorScheme} navigation text contrast ${minimumContrast}`);metrics.minimumContrast=minimumContrast;
   await page.screenshot({path:path.join(output,`${name}-${colorScheme}-${width}.png`)});
   if(hasSidebar){await sidebar.evaluate(e=>e.scrollTop=e.scrollHeight);await page.screenshot({path:path.join(output,`${name}-${colorScheme}-${width}-bottom.png`)});await sidebar.evaluate(e=>e.scrollTop=0);}
   const first=container.locator('a').first();await page.keyboard.press('Tab');await first.focus();
   const focused=await first.evaluate(e=>{const s=getComputedStyle(e),c=document.createElement('canvas').getContext('2d');c.fillStyle=s.outlineColor;const actual=c.fillStyle;c.fillStyle=s.getPropertyValue('--workspace-nav-focus').trim();return {style:s.outlineStyle,actual,expected:c.fillStyle};});assert.notEqual(focused.style,'none','Keyboard focus needs a visible outline');assert.equal(focused.actual,focused.expected,'Management keyboard focus must use the shared teal token');
   if(hasSidebar&&width<=1100){await page.keyboard.press('Shift+Tab');assert(await sidebar.evaluate(e=>e.contains(document.activeElement)),'Focus remains inside drawer');await page.keyboard.press('Escape');assert.equal(await toggle.getAttribute('aria-expanded'),'false');await toggle.focus();await page.keyboard.press('Enter');assert.equal(await toggle.getAttribute('aria-expanded'),'true');}
   results.push({name,identity,width,colorScheme,links:links.map(({label,href})=>({label,href})),...metrics});
  }
 }
 // Exercise one existing management destination and browser Back, without writes.
 if(hasSidebar){await page.setViewportSize({width:1440,height:1000});await page.emulateMedia({colorScheme:'light'});const href=links.find(x=>x.href!==new URL(page.url()).pathname&&!x.href.includes('?')&&!x.href.includes('#'))?.href;if(href){await page.locator('.seller-sidebar a').filter({hasText:links.find(x=>x.href===href).label}).first().click();await page.waitForURL(u=>u.pathname===href,{timeout:90000});await page.goBack({waitUntil:'domcontentloaded'});}}
}
(async()=>{const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});try{
 for(const [account,all]of Object.entries(cases)){const selected=all.filter(([name])=>!only||name===only);if(!selected.length)continue;
 const context=await browser.newContext({viewport:{width:1440,height:1000}});
 await context.route('**/api/intelligence/engagement/config',r=>r.fulfill({json:{enabled:false}}));
 const page=await context.newPage();page.on('pageerror',e=>errors.push(e.message));
 try{await login(page,account,selected[0][1]);for(const [name,url]of selected){try{if(new URL(page.url()).pathname!==url)await page.goto(`http://localhost:3000${url}`,{waitUntil:'domcontentloaded',timeout:90000});await inspect(page,name);console.log(name+' passed');}catch(e){results.push({name,error:e.message.split('\n')[0]});console.log(name+' unavailable/failed: '+e.message.split('\n')[0]);}}}catch(e){results.push({account,error:e.message.split('\n')[0]});}await context.close();}
 }finally{fs.writeFileSync(path.join(output,only?`results-${only}.json`:'results.json'),JSON.stringify({results,errors},null,2));await browser.close();}
 if(results.some(x=>x.error)||errors.length)process.exitCode=1;
})().catch(e=>{console.error(e.message);process.exitCode=1;});
