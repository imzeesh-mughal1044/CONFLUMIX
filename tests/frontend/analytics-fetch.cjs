const assert=require('node:assert/strict'),fs=require('node:fs');
const ts=require('../../apps/web/node_modules/typescript');
const code=ts.transpileModule(fs.readFileSync('apps/web/src/lib/analytics-fetch.ts','utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText;
let checks=0;
function harness(answers){let calls=0;const exports={};new Function('exports','fetch','setTimeout','clearTimeout',code)(exports,async(_url,init)=>{assert.equal(init.method,'GET');assert.equal(init.cache,'no-store');const answer=answers[calls++];if(answer instanceof Error)throw answer;return answer;},(fn,ms)=>setTimeout(fn,Math.min(ms,2)),clearTimeout);return {read:exports.fetchAnalytics,calls:()=>calls};}
(async()=>{
 for(const status of [400,401,403,404,429]){const h=harness([new Response('{}',{status})]);assert.equal((await h.read('/report')).status,status);assert.equal(h.calls(),1);checks++;}
 const recover=harness([new Response('{}',{status:503,headers:{'Retry-After':'2'}}),new TypeError('offline'),new Response('{"actual":1}')]);assert.equal((await (await recover.read('/report')).json()).actual,1);assert.equal(recover.calls(),3);checks++;
 const unavailable=harness(Array.from({length:3},()=>new Response('{}',{status:503})));assert.equal((await unavailable.read('/report')).status,503);assert.equal(unavailable.calls(),3);checks++;
 const long=harness([new Response('{}',{status:503,headers:{'Retry-After':'60'}})]);assert.equal((await long.read('/report')).status,503);assert.equal(long.calls(),1);checks++;
 const write=harness([]);await assert.rejects(()=>write.read('/report',{method:'POST',body:'{}'}),/GET requests only/);assert.equal(write.calls(),0);checks++;
 const aborted=new AbortController();aborted.abort();const stop=harness([]);await assert.rejects(()=>stop.read('/report',{signal:aborted.signal}),{name:'AbortError'});assert.equal(stop.calls(),0);checks++;
 const later=new AbortController(),waiting=harness([new Response('{}',{status:503})]);const pending=waiting.read('/report',{signal:later.signal});queueMicrotask(()=>later.abort());await assert.rejects(()=>pending,{name:'AbortError'});assert.equal(waiting.calls(),1);checks++;
 console.log(`PASS: ${checks} bounded read recovery, status, write-exclusion and cancellation checks.`);
})().catch(e=>{console.error(e.message);process.exitCode=1;});
