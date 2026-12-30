const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const ts=require('../../apps/web/node_modules/typescript'),web=path.resolve('apps/web');
require.extensions['.ts']=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText,file);
const {withRequestDeadline}=require(path.join(web,'src/lib/request-deadline.ts'));
let mode='ready',calls=0;const original=Module._load;
Module._load=function(id,parent,main){
 if(id==='@/lib/auth')return {getAuthClient:()=>({auth:{getSession:()=>mode==='session'?new Promise(()=>{}):Promise.resolve({data:{session:{access_token:'isolated-test'}}})}})};
 if(id==='@/lib/request-deadline')return {withRequestDeadline:(fn,signal,_timeout,message)=>withRequestDeadline(fn,signal,20,message)};
 if(id==='@/lib/analytics-fetch')return {fetchAnalytics:async(_url,init)=>{calls++;if(mode==='network')return new Promise((_resolve,reject)=>init.signal.addEventListener('abort',()=>reject(init.signal.reason),{once:true}));return {ok:true,json:()=>mode==='body'?new Promise(()=>{}):Promise.resolve({isolated:true})};}};
 return original.call(this,id,parent,main);
};
process.env.NEXT_PUBLIC_API_BASE_URL='http://isolated.invalid';
const relay=require(path.join(web,'src/services/reuse-seller-analytics.ts'));
const trove=require(path.join(web,'src/services/seller-dashboard-analytics.ts'));
(async()=>{let checks=0;
 for(const [name,read] of [['RELAY',()=>relay.getReuseDashboardAnalytics()],['TROVE',()=>trove.getSellerDashboardAnalytics()]]){
  for(const stalled of ['session','network','body']){mode=stalled;calls=0;await assert.rejects(read(),new RegExp(`${name} analytics took too long`));if(stalled==='session')assert.equal(calls,0);checks++;}
  mode='ready';assert.equal((await read()).isolated,true);checks++;
 }
 console.log(`PASS: ${checks} TROVE/RELAY whole-load deadline and successful recovery checks; no network.`);
})().catch(e=>{console.error(e.message);process.exitCode=1});
