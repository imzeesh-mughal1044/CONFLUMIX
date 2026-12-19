// Real service functions with controlled auth/fetch; never contacts business endpoints.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const web=path.resolve('apps/web'),ts=Module.createRequire(path.join(web,'package.json'))('typescript');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(m,f)=>m._compile(ts.transpileModule(fs.readFileSync(f,'utf8'),{fileName:f,compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText,f);
const {withRequestDeadline}=require(path.join(web,'src/lib/request-deadline.ts'));let mode='ready',calls=0,aborted=false;
process.env.NEXT_PUBLIC_API_BASE_URL='http://controlled.invalid';const original=Module._load;
Module._load=function(id,parent,main){if(id==='@/lib/auth')return {getAuthClient:()=>({auth:{getSession:()=>mode==='session-stall'?new Promise(()=>{}):Promise.resolve({data:{session:{access_token:'controlled'}}})}})};if(id==='@/lib/request-deadline')return {withRequestDeadline:(fn,signal,timeout)=>withRequestDeadline(fn,signal,timeout===0?0:30)};if(id.startsWith('@/'))id=path.join(web,'src',id.slice(2));return original.call(this,id,parent,main)};
global.fetch=async(_url,init)=>{calls++;if(mode==='slow-write')await new Promise(r=>setTimeout(r,55));if(mode==='network-stall')return new Promise(()=>{init.signal.addEventListener('abort',()=>{aborted=true})});if(mode==='body-stall')return new Response(new ReadableStream({start(){}}),{headers:{'Content-Type':'application/json'}});return new Response(JSON.stringify(mode==='failure'?{title:'Analytics service unavailable'}:{state:'ready',activeNeedCount:1,needSummary:{total:1},items:[]}),{status:mode==='failure'?503:200,headers:{'Content-Type':'application/json'}})};
const org=require(path.join(web,'src/services/haven-organization.ts')),needs=require(path.join(web,'src/services/haven-needs.ts')),matching=require(path.join(web,'src/services/haven-matching.ts'));
(async()=>{let count=0;assert.equal(await withRequestDeadline(async()=>7,undefined,30),7);count++;
const cancelled=new AbortController();cancelled.abort();let ran=false;await assert.rejects(withRequestDeadline(async()=>{ran=true},cancelled.signal,30),e=>e.name==='AbortError');assert.equal(ran,false);count++;
for(const read of [()=>org.getHavenDashboard(),()=>needs.getNeeds('',true),()=>matching.matchingAnalysis()]){
 mode='session-stall';calls=0;await assert.rejects(read(),/too long to load/);assert.equal(calls,0);count++;
 mode='network-stall';aborted=false;await assert.rejects(read(),/too long to load/);assert.equal(aborted,true);count++;
 mode='body-stall';await assert.rejects(read(),/too long to load/);count++;
 mode='failure';await assert.rejects(read(),e=>e.status===503&&/Analytics service unavailable/.test(e.message));count++;
 mode='ready';const data=await read();assert.ok(data);count++;
}
mode='slow-write';calls=0;await matching.decideOpportunity('controlled','declined','controlled');assert.equal(calls,1);count++;
const controller=new AbortController();mode='network-stall';const pending=org.getHavenDashboard(controller.signal);setTimeout(()=>controller.abort(),5);await assert.rejects(pending,e=>e.name==='AbortError');count++;
console.log('PASS '+count+' HAVEN request groups: stalled session/network deadlines, cancellation,503 versus zero and successful recovery across organization/needs/matching services.');
})().catch(e=>{console.error(e);process.exitCode=1});
