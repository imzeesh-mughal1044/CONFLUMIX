/* Synthetic data only. Existing server key consumed privately, never exported. */
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const output=process.argv[2];if(!output)throw Error('Specify external evidence path.');
const config=JSON.parse(fs.readFileSync(path.join(process.env.APPDATA,'Microsoft/UserSecrets/358379f0-303c-4c1f-93b2-43f9d9d8cb9e/secrets.json'),'utf8'));
const key=config['Analytics:ApiKey'];if(typeof key!=='string'||key.length<32)throw Error('Approved local analytics key unavailable.');
const report={utc:new Date().toISOString(),checks:[],observations:[],failures:[]};
const check=(value,label)=>{assert.ok(value,label);report.checks.push(label)};
const a=crypto.randomUUID(),b=crypto.randomUUID(),stamp=crypto.randomUUID();
async function read(scope,price=100,authorized=true){
 const started=performance.now();const response=await fetch('http://localhost:8000/v1/trove/browse-analysis',{method:'POST',redirect:'manual',signal:AbortSignal.timeout(15000),
  headers:{'Content-Type':'application/json',...(authorized?{'X-Conflumix-Analytics-Key':key}:{}),'X-Conflumix-Analytics-Scope':scope},
  body:JSON.stringify({records:[{id:'synthetic-only',price,category:'Fixture',available:true}],filters:{fixture:stamp}})});
 const body=await response.json();const state=response.headers.get('x-conflumix-computation-cache');
 report.observations.push({status:response.status,cache:state,elapsedMs:performance.now()-started});
 return{response,body,state};
}
(async()=>{
 const cold=await read(a);check(cold.response.status===200&&!cold.state,'Live authorized cold computation');
 const warm=await read(a);check(warm.state==='hit','Live same-account warm cache hit');check(JSON.stringify(cold.body)===JSON.stringify(warm.body),'Live cold/warm exact output equivalence');
 const foreign=await read(b);check(foreign.response.status===200&&!foreign.state,'Identical input from a second scope cannot hit the first scope');
 const changed=await read(a,200);check(!changed.state&&changed.body.statistics.meanPrice===200,'Changed source input invalidates by digest');
 const denied=await read(a,100,false);check(denied.response.status===401&&!denied.state,'Missing service key is denied before warm-cache lookup');
 await new Promise(resolve=>setTimeout(resolve,31000));
 const after=await read(a);check(after.response.status===200&&!after.state,'No live hit after30-second TTL (expiry or earlier eviction)');
})().catch(error=>{report.failures.push({category:error.name,check:error instanceof assert.AssertionError?error.message.split('\n')[0]:'Live cache verification unavailable'});process.exitCode=1}).finally(()=>{
 fs.writeFileSync(output,JSON.stringify(report,null,2));console.log(JSON.stringify({checks:report.checks.length,failures:report.failures.length}));
});
