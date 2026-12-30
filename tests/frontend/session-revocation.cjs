const assert=require('node:assert/strict'),{performance}=require('node:perf_hooks');
const {revocationGuard}=require('../prototypes/session-revocation.cjs');
const user='11111111-1111-4111-8111-111111111111',one='22222222-2222-4222-8222-222222222222',two='33333333-3333-4333-8333-333333333333';
(async()=>{
 let now=1000,calls=0,unavailable=false;const revoked=new Set(),timings=[];
 const guard=revocationGuard(async(subject,id)=>{calls++;if(unavailable)throw Error('Provider unavailable');return{active:subject===user&&!revoked.has(id),validUntil:2000};},{now:()=>now,timeoutMs:50});
 const claims={sub:user,session_id:one,exp:1900};let checks=0;
 const expect=async(c,status,memo)=>{assert.equal((await guard(c,memo)).status,status);checks++;};
 const memo=new Map();await Promise.all([expect(claims,200,memo),expect(claims,200,memo)]);assert.equal(calls,1);checks++;
 revoked.add(one);await expect(claims,401);await expect({...claims,session_id:two},200);
 await expect({...claims,session_id:undefined},401);await expect({...claims,sub:'invalid'},401);await expect({...claims,exp:999},401);
 unavailable=true;await expect({...claims,session_id:two},503);unavailable=false;now=2001;await expect({...claims,exp:2100,session_id:two},401);
 const deadline=revocationGuard(()=>new Promise(()=>{}),{now:()=>1000,timeoutMs:10});assert.equal((await deadline(claims)).status,503);checks++;
 now=1000;for(let i=0;i<50;i++){const start=performance.now();await expect({...claims,session_id:two},200);timings.push(performance.now()-start);}
 timings.sort((a,b)=>a-b);console.log(JSON.stringify({assertions:checks,isolatedDecisionLatency:{n:50,medianMs:timings[24],p95Ms:timings[47]},scope:'No live revocation, global activation, database grant or migration. Other-device preservation is verified against separate fixture session identifiers.'}));
})().catch(()=>{console.error('Session revocation fixture failed.');process.exitCode=1;});
