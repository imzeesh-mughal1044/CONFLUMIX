// Real deadline helper + chart rendering. Auth/API boundaries are controlled.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),installed=Module.createRequire(path.join(web,'package.json')),ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup}=installed('react-dom/server');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(m,file)=>m._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{fileName:file,compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,file);
let session=async()=>({email:'controlled@example.invalid'}),request=async()=>({ok:true}),chart={data:null,loading:true,error:'',retry(){}};
const load=Module._load;
Module._load=function(id,parent,main){
 if(id==='next/navigation')return {};
 if(id==='@/lib/auth')return {readAuthSession:()=>session()};
 if(id==='@/services/account-api')return {accountRequest:(...args)=>request(...args)};
 if(id==='./use-account-identity-guard')return {};
 if(id==='./use-account-data')return {useAccountData:()=>chart};
 if(id==='./account-history-page')return {modeName:m=>({trove:'TROVE',reuse:'RELAY',forge:'FORGE',haven:'HAVEN',account:'Account'}[m]||m)};
 return load.call(this,id,parent,main);
};
const {loadAccountPageData}=require(path.join(web,'src/components/account/use-account-data.ts'));
const {AccountAnalytics}=require(path.join(web,'src/components/account/account-analytics.tsx'));
const signal=()=>new AbortController().signal,never=()=>new Promise(()=>{}),render=()=>renderToStaticMarkup(React.createElement(AccountAnalytics));
(async()=>{
 assert.deepEqual(await loadAccountPageData('/test',signal(),100),{ok:true});
 session=never;await assert.rejects(loadAccountPageData('/test',signal(),15),/too long/);
 let aborted=false;session=async()=>({email:'controlled@example.invalid'});request=(_p,{signal})=>{signal.addEventListener('abort',()=>aborted=true);return never()};
 await assert.rejects(loadAccountPageData('/test',signal(),15),/too long/);assert.ok(aborted);
 const cancel=new AbortController();const pending=loadAccountPageData('/test',cancel.signal,100);cancel.abort();await assert.rejects(pending,{name:'AbortError'});
 request=async()=>{throw Error('Service unavailable')};await assert.rejects(loadAccountPageData('/test',signal(),100),/Service unavailable/);
 request=async()=>({recovered:true});assert.deepEqual(await loadAccountPageData('/test',signal(),100),{recovered:true});
 session=async()=>null;request=()=>assert.fail('Unauthenticated read must not fetch account data');assert.equal(await loadAccountPageData('/test',signal(),100),null);
 assert.match(render(),/Loading analytics/);
 chart={data:null,loading:false,error:'Service unavailable',retry(){}};assert.match(render(),/Analytics unavailable/);assert.match(render(),/Retry analytics/);assert.doesNotMatch(render(),/No recorded payments/);
 const response=await fetch('http://127.0.0.1:8000/v1/account/analysis',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({months:[{month:'2026-12',currency:'PKR',direction:'outgoing',amount:'25000'},{month:'2026-12',currency:'PKR',direction:'incoming',amount:'12000'}],activity:[{mode:'trove',count:3},{mode:'forge',count:1}],ratings:[]})});assert.equal(response.status,200);const data=await response.json();assert.equal(data.state,'ready');assert.equal(data.activity[0].percentage,75);
 chart={data,loading:false,error:'',retry(){}};const html=render();assert.equal((html.match(/<circle/g)||[]).length,2);assert.equal((html.match(/cx="260"/g)||[]).length,2);assert.match(html,/2026-12/);assert.doesNotMatch(html,/Loading analytics/);
 const empty=await fetch('http://127.0.0.1:8000/v1/account/analysis',{method:'POST',headers:{'Content-Type':'application/json'},body:'{}'});chart.data=await empty.json();assert.equal(chart.data.state,'empty');assert.match(render(),/No recorded payments/);assert.doesNotMatch(render(),/<circle/);
 const auth=await fetch('http://127.0.0.1:5000/api/account/analytics');assert.equal(auth.status,401);
 const dir=path.join(root,'tmp/account-analytics-review');fs.mkdirSync(dir,{recursive:true});fs.writeFileSync(path.join(dir,'analysis-controlled.json'),JSON.stringify(data,null,2));fs.writeFileSync(path.join(dir,'chart-controlled.html'),html);
 console.log('PASS deadline/session stall/request stall/cancellation/failure/retry/unauthenticated guards; loading/error/empty/single-month chart states; live Python ready+empty calculations; anonymous API 401. Controlled data, not authenticated acceptance.');
})().catch(e=>{console.error(e);process.exitCode=1});
