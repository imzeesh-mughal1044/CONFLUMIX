// Real Next route + existing Supabase accounts. No logout/recovery/factor/upload/
// registration/payment calls; no browser cookie/token reads or artifact traces.
const fs=require('node:fs'),{performance}=require('node:perf_hooks');
const {chromium}=require('../../tmp/intelligence-testing/node_modules/playwright');
const {createClient}=require('../../apps/web/node_modules/@supabase/supabase-js');
const {loadDemoEnvironment}=require('../local-demo-credentials.cjs');
const origin='http://127.0.0.1:3108',prefix='/api/bff-pilot',api='http://localhost:5000';
const report={checks:[],measurements:{},scope:'Actual Next route and approved normal provider sign-ins; genuine GET-only compatibility. No logout/session invalidation, registration/recovery/MFA/upload/payment mutation. No cookies/tokens exported.'};
const output=process.argv[2]||'.tmp/config08-live.json';
const mediaOnly=process.argv.includes('--media-only');
const sizesOnly=process.argv.includes('--sizes-only');
function check(name,value,status){report.checks.push({name,passed:Boolean(value),...(status===undefined?{}:{status})});fs.writeFileSync(output,JSON.stringify(report,null,2));}
async function get(page,path){return page.evaluate(async({prefix,path})=>{
 const start=performance.now(),r=await fetch(prefix+path,{cache:'no-store'}),raw=await r.arrayBuffer();let data=null;
 try{if((r.headers.get('content-type')||'').includes('json'))data=JSON.parse(new TextDecoder().decode(raw));}catch{}
 return{status:r.status,data,size:raw.byteLength,elapsedMs:performance.now()-start,private:r.headers.get('cache-control')?.includes('no-store')};
},{prefix,path});}
async function signIn(page,env){return page.evaluate(async({prefix,email,password})=>{
 const seed=await(await fetch(prefix+'/session',{cache:'no-store'})).json();
 const r=await fetch(prefix+'/auth/login',{method:'POST',headers:{'content-type':'application/json','x-conflumix-csrf':seed.csrf},body:JSON.stringify({email,password}),cache:'no-store'});
 const body=await r.json();return{status:r.status,authenticated:body.authenticated,noTokens:!('access_token'in body)&&!('refresh_token'in body)};
},{prefix,email:env.DEMO_EMAIL,password:env.DEMO_PASSWORD});}
function stats(values){const sorted=[...values].sort((a,b)=>a-b),n=sorted.length;return{samples:n,medianMs:n%2?sorted[Math.floor(n/2)]:(sorted[n/2-1]+sorted[n/2])/2,p95Ms:sorted[Math.ceil(n*.95)-1]};}
(async()=>{
 const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
 const contexts=[];const state={};
 try{
  check('Normal application pilot remains404',(await fetch('http://localhost:3000'+prefix+'/session')).status===404);
  for(const role of sizesOnly?['community']:['community','professional','haven']){
   const env=loadDemoEnvironment(role),context=await browser.newContext();contexts.push(context);
   const page=await context.newPage();await page.goto(origin+prefix+'/session',{timeout:120000});
   const login=await signIn(page,env);check(role+' real Next login',login.status===200&&login.authenticated&&login.noTokens,login.status);
   if(login.status!==200)throw Error('Pilot login rejected');
   const direct=createClient(env.NEXT_PUBLIC_SUPABASE_URL||env.SUPABASE_URL,env.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY||env.SUPABASE_PUBLISHABLE_KEY,{auth:{persistSession:false,autoRefreshToken:false,detectSessionInUrl:false}});
   const signed=await direct.auth.signInWithPassword({email:env.DEMO_EMAIL,password:env.DEMO_PASSWORD});
   if(signed.error||!signed.data.session)throw Error('Approved baseline authentication unavailable');
   const token=signed.data.session.access_token,subject=signed.data.user.id;
   const identity=await get(page,'/api/auth/me');check(role+' API expected identity',identity.status===200&&identity.data.authUserId===subject&&identity.data.email.toLowerCase()===env.DEMO_EMAIL.toLowerCase());
   check(role+' HttpOnly cookie inaccessible to JavaScript',await page.evaluate(()=>!document.cookie.includes('conflumix-bff08')));
   check(role+' no browser token persistence',await page.evaluate(()=>![...Object.keys(localStorage),...Object.keys(sessionStorage)].some(k=>/sb-.*auth|access.token|refresh.token|bff/i.test(k))));
   const second=await context.newPage();await second.goto(origin+prefix+'/session');const identity2=await get(second,'/api/auth/me');check(role+' independent tab shares correct pilot identity',identity2.status===200&&identity2.data.authUserId===subject);
   const reads=role==='community'?[
    ['TROVE seller','/api/seller/trove/intelligence'],['Community RELAY','/api/account/reuse/listings/intelligence'],['FORGE publisher','/api/tasks/analytics/intelligence?role=publisher'],['HAVEN contributor','/api/haven/intelligence?role=resource'],['Shared buyer profile','/api/account/profile']
   ]:role==='professional'?[
    ['Professional RELAY','/api/seller/reuse/listings/intelligence'],['FORGE solver','/api/tasks/analytics/intelligence?role=solver']
   ]:[['HAVEN organization','/api/haven/organization/me'],['HAVEN owner intelligence','/api/haven/intelligence?role=organization'],['HAVEN owner needs','/api/haven/organization/needs']];
   for(const [label,path]of mediaOnly||sizesOnly?[]:reads){const r=await get(page,path);check(label+' through actual Next BFF',r.status===200&&r.private,r.status);}
   state[role]={context,page,token,subject,env};
  }
  if(sizesOnly){
   const c=state.community;
   for(const path of ['/api/auth/me','/api/account/profile']){
    const direct=await fetch(api+path,{headers:{authorization:'Bearer '+c.token},cache:'no-store'}),bytes=await direct.arrayBuffer(),via=await get(c.page,path);
    check(path+' exact request/response sizes',direct.status===200&&via.status===200&&bytes.byteLength===via.size);
    report.measurements[path]={requestBodyBytes:0,directResponseBodyBytes:bytes.byteLength,bffResponseBodyBytes:via.size,wireHeaderAndTLSBytes:'not measured'};
   }
   fs.writeFileSync(output,JSON.stringify(report,null,2));console.log(JSON.stringify({checks:report.checks.length,passed:report.checks.filter(x=>x.passed).length,measurements:report.measurements}));return;
  }
  const c=state.community,p=state.professional,h=state.haven;
  const both=await Promise.all([get(c.page,'/api/auth/me'),get(p.page,'/api/auth/me')]);check('Concurrent account cache isolation',both[0].data.authUserId===c.subject&&both[1].data.authUserId===p.subject&&both.every(r=>r.private));
  // Existing private published image: proxy via fixed approved API mapping only.
  const products=await(await fetch(api+'/api/trove/products')).json();const image=products.find(x=>x.imageUrl)?.imageUrl;
  if(image){const media=await get(c.page,image);check('Binary media through bounded BFF',media.status===200&&media.size>0,media.status);}else check('Persisted media candidate',false);
  const organization=await get(h.page,'/api/haven/organization/me'),document=organization.data?.organization?.documents?.[0];
  check('Existing owner-authorized private document metadata',organization.status===200&&Boolean(document));
  if(document){
   const path='/api/haven/organization/documents/'+document.id;
   const owner=await get(h.page,path),foreign=await get(c.page,path);
   check('Genuine HAVEN private document via BFF',owner.status===200&&owner.size>0&&owner.private,owner.status);
   check('Foreign account denied existing private document via BFF',foreign.status===404,foreign.status);
  }
  const matching=await get(h.page,'/api/haven/matching?role=organization');check('HAVEN matching observed without refresh',matching.status===200,matching.status);
  for(const [label,path]of mediaOnly?[]:[['normal identity','/api/auth/me'],['own profile','/api/account/profile']]){
   const normal=[],bff=[],bytes=[];
   for(let i=0;i<20;i++){
    const start=performance.now(),r=await fetch(api+path,{headers:{authorization:'Bearer '+c.token},cache:'no-store'}),raw=await r.arrayBuffer();
    check(label+' baseline timing status',r.status===200,r.status);normal.push(performance.now()-start);
    const via=await get(c.page,path);check(label+' BFF timing status',via.status===200,via.status);bff.push(via.elapsedMs);bytes.push({direct:raw.byteLength,bff:via.size});
   }
   report.measurements[label]={direct:stats(normal),bff:stats(bff),responseSizesMatch:bytes.every(x=>x.direct===x.bff),extraHops:'Browser→Next→API replaces browser→API; one fresh provider getUser on every BFF read; no BFF database pool.'};
  }
  const switched=await signIn(c.page,p.env),after=await get(c.page,'/api/auth/me');check('Real account switching without provider logout',switched.status===200&&after.data.authUserId===p.subject);
  const still=await fetch(api+'/api/auth/me',{headers:{authorization:'Bearer '+c.token}});check('Prior independent genuine session remains usable',still.status===200);
  report.noGenuineLogout=true;fs.writeFileSync(output,JSON.stringify(report,null,2));
  console.log(JSON.stringify({checks:report.checks.length,passed:report.checks.filter(x=>x.passed).length,failures:report.checks.filter(x=>!x.passed),measurements:report.measurements}));
 }finally{for(const c of contexts)await c.close();await browser.close();}
})().catch(()=>{console.error('Real Next acceptance incomplete; private diagnostics withheld.');process.exitCode=1;});
