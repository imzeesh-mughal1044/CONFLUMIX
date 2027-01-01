const assert=require('node:assert/strict'),fs=require('node:fs'),ts=require('../../apps/web/node_modules/typescript');
require.extensions['.ts']=(m,p)=>m._compile(ts.transpileModule(fs.readFileSync(p,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText,p);
const {nearbyHomepageSamples,loadHomepageSamples,homepageModes}=require('../../apps/web/src/services/homepage-discovery.ts');
(async()=>{
 let checks=0;
 const order=(a,b)=>Date.parse(b.createdAt)-Date.parse(a.createdAt)||(a.mode<b.mode?-1:a.mode>b.mode?1:0)||(a.id<b.id?-1:a.id>b.id?1:0);
 for(let size=0;size<40;size++){
  const full=homepageModes.flatMap(mode=>Array.from({length:size},(_,i)=>({mode,id:String(i).padStart(4,'0'),createdAt:new Date(Date.UTC(2026,11,20+i%9)).toISOString()})));
  const bounded=homepageModes.flatMap(mode=>full.filter(x=>x.mode===mode).sort(order).slice(0,5));
  for(const mode of ['all',...homepageModes]){assert.deepEqual(nearbyHomepageSamples(bounded,mode),full.filter(x=>mode==='all'||x.mode===mode).sort(order).slice(0,4));checks++;}
 }
 let active=0,max=0;const published=[];
 const failed=await loadHomepageSamples(async mode=>{active++;max=Math.max(max,active);await new Promise(r=>setTimeout(r,5));active--;if(mode==='tasks')throw Error('Fixture');return[{mode}];},(mode)=>published.push(mode),new AbortController().signal);
 assert.equal(max,2);assert.equal(published.length,3);assert.deepEqual(failed,['tasks']);checks+=3;
 const cancel=new AbortController();let delivered=0;await loadHomepageSamples(async()=>{cancel.abort();return[];},()=>delivered++,cancel.signal);assert.equal(delivered,0);checks++;
 console.log(`PASS: ${checks} homepage ordering, bounded concurrency, partial failure and cancellation assertions.`);
})().catch(()=>{console.error('Homepage sample projection failed.');process.exitCode=1;});
