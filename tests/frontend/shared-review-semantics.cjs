// Real review page/card and authored CSS, controlled read responses. Not authenticated acceptance.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),installed=Module.createRequire(path.join(web,'package.json'));
const ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup:render}=installed('react-dom/server');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(m,file)=>m._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{fileName:file,compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,file);
require.extensions['.css']=()=>{};
let params=new URLSearchParams(),items=[];
const original=Module._load;
Module._load=function(id,parent,main){
 if(id==='next/link')return {__esModule:true,default:({children,...p})=>React.createElement('a',p,children)};
 if(id==='next/navigation')return {useRouter:()=>({replace(){}}),useSearchParams:()=>params};
 if(id.includes('public-shell'))return {PublicShell:({children})=>React.createElement('div',null,children)};
 if(id.includes('use-account-data'))return {useAccountData:()=>({data:{items,total:items.length,page:1,pageSize:20},loading:false,error:'',retry(){}})};
 if(id==='./account-analytics')return {AccountAnalytics:()=>null};
 if(id.startsWith('@/'))id=path.join(web,'src',id.slice(2));
 return original.call(this,id,parent,main);
};
const {AccountHistoryPage}=require(path.join(web,'src/components/account/account-history-page.tsx'));
const {AccountReviewCard,reviewHeading}=require(path.join(web,'src/components/account/account-review-card.tsx'));
const long='Document community learning resources and prepare clear accessibility instructions for the local learning centre';
const forge=(role,direction)=>({id:role+direction,mode:'forge',title:long,author:'Legacy value must not replace explicit metadata',author_role:role,recipient_role:role==='publisher'?'solver':'publisher',author_name:role==='publisher'?'Ayesha Publisher':'Bilal Solver',recipient_name:role==='publisher'?'Bilal Solver':'Ayesha Publisher',rating:direction==='pending'?null:4,comment:direction==='pending'?null:'Clear communication.\nDetailed documentation made the assignment easy to review.',status:direction==='pending'?'eligible':'published',occurred_at:'2026-12-18T10:00:00Z',direction,href:'/dashboard/tasks/work/existing-task',required:direction==='pending'&&role==='publisher'});
const commerce=(mode,direction)=>({...forge('buyer',direction),id:mode+direction,mode,title:'Purchased workstation with accessories and a detailed original specification',author_role:'buyer',recipient_role:'seller',author_name:direction==='received'?null:'Authorized Buyer',recipient_name:mode==='trove'?'TROVE Order Store':'RELAY Professional Store',href:mode==='trove'?'/account/orders/existing-order':'/dashboard/reuse/orders/existing-order',required:false});
const dir=path.join(root,'tmp/shared-review-semantics');fs.mkdirSync(dir,{recursive:true});
const css=['src/app/globals.css','src/app/public.css','src/components/account/shared-account-layout.css'].map(f=>fs.readFileSync(path.join(web,f),'utf8').replace(/@import[^;]+;/g,'')).join('\n');
(async()=>{const {chromium}=Module.createRequire(path.join(root,'tmp/shared-testing/package.json'))('playwright');const browser=await chromium.launch({headless:true,executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'});let cases=0;const results=[];
 try{const page=await browser.newPage();
 for(const tab of ['submitted','received','pending'])for(const mode of ['','forge','trove','reuse']){
  params=new URLSearchParams({tab,...(mode?{mode}:{})});items=[forge('publisher',tab),forge('solver',tab),commerce('trove',tab),commerce('reuse',tab)].filter(r=>!mode||r.mode===mode);
  const html=render(React.createElement(AccountHistoryPage,{section:'reviews'}));
  assert.doesNotMatch(html,/Participant feedback|>Participant<|Legacy value/);
  assert.equal(html.includes('Manage TROVE feedback and returns'),mode===''||mode==='trove');
  await page.setContent('<!DOCTYPE html><html><head><meta charset="utf-8"><style>'+css+'</style></head><body>'+html+'</body></html>');
  const cards=page.locator('.account-review-card');assert.equal(await cards.count(),items.length);
  for(let i=0;i<items.length;i++){const r=items[i],card=cards.nth(i),received=tab==='received';
   assert.equal(await card.locator('h2').innerText(),reviewHeading(r));
   assert.match(await card.locator('.account-review-context').innerText(),new RegExp(r.mode==='forge'?'Document community':'Purchased workstation'));
   assert.equal(await card.locator('a').getAttribute('href'),r.href);
   assert.match(await card.locator('.account-review-person').innerText(),new RegExp(received?'Reviewer':'Recipient'));
   if(r.mode==='forge'){const role=received?r.author_role:r.recipient_role;assert.match(await card.locator('h2').innerText(),new RegExp((tab==='pending'?'Review Pending for':received?'Review Received from':'Review Given to')+' '+(role==='publisher'?'Publisher':'Solver')));assert.match(await card.locator('.account-review-person').innerText(),new RegExp(received?r.author_name:r.recipient_name));}
   else{assert.match(await card.locator('h2').innerText(),/Product Review/);assert.doesNotMatch(await card.innerText(),/Publisher|Solver/);if(received)assert.match(await card.locator('.account-review-person').innerText(),/Name unavailable/);}
   assert.equal(await card.locator('[role="img"]').count(),tab==='pending'?0:1);
   if(tab!=='pending'){assert.equal(await card.getByRole('img',{name:'4 out of 5 stars'}).count(),1);assert.match(await card.innerText(),/4 \/ 5/);assert.match(await card.locator('blockquote').innerText(),/Clear communication/);}
   else{assert.equal(await card.locator('blockquote').count(),0);assert.match(await card.innerText(),/Eligible since/);}
   assert.equal(await card.locator('time').count(),1);
  }
  for(const width of [1920,1440,1024,768,390]){await page.setViewportSize({width,height:1000});const metrics=await page.evaluate(()=>({overflow:document.documentElement.scrollWidth>innerWidth,clipped:[...document.querySelectorAll('.account-review-card h2,.account-review-card p,.account-review-card blockquote,.account-review-card strong')].filter(e=>e.scrollWidth>e.clientWidth+1).map(e=>e.className||e.tagName)}));assert.equal(metrics.overflow,false,`${tab}/${mode}/${width}`);assert.deepEqual(metrics.clipped,[],`${tab}/${mode}/${width}`);await page.screenshot({path:path.join(dir,`${tab}-${mode||'all'}-${width}.png`),fullPage:true});results.push({tab,mode:mode||'all',width,...metrics});cases++;}
 }
 const unknown={...forge('publisher','received'),title:null,author_name:null,author_role:null,comment:null,rating:null};const missing=render(React.createElement(AccountReviewCard,{review:unknown,marketplace:'FORGE',dateLabel:'Date unavailable'}));assert.match(missing,/Task title unavailable/);assert.match(missing,/Name unavailable/);assert.match(missing,/Assignment role unavailable/);assert.doesNotMatch(missing,/Legacy value|<blockquote/);
 fs.writeFileSync(path.join(dir,'results.json'),JSON.stringify({boundary:'Controlled populated read responses; no authenticated persistence acceptance',cases,results},null,2));console.log(`PASS ${cases} populated review page layouts; all four FORGE relationships, commerce privacy, pending eligibility presentation, contextual links and missing-data fallbacks.`);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
