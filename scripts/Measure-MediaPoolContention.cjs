/* Bounded read-only overlap: four catalogue thumbnails and one reference read.
 * Public IDs only in the external selection; no object paths or credentials. */
const fs=require('node:fs'),crypto=require('node:crypto');
const [selectionPath,output]=process.argv.slice(2);if(!selectionPath||!output)throw Error('Specify external selection and report files.');
const base='http://localhost:5000';
const stats=values=>{const sorted=[...values].sort((a,b)=>a-b);return{n:values.length,medianMs:sorted[Math.floor(sorted.length/2)],p95Ms:sorted[Math.ceil(sorted.length*.95)-1],maximumMs:sorted.at(-1)}};
async function image(url){const response=await fetch(url,{headers:{'Cache-Control':'no-cache'},signal:AbortSignal.timeout(20000)});const bytes=Buffer.from(await response.arrayBuffer());return{status:response.status,bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex'),image:response.headers.get('content-type')?.startsWith('image/')===true}};
async function reference(){const start=performance.now();const response=await fetch(base+'/api/v1/locations/regions?limit=2',{signal:AbortSignal.timeout(20000)});await response.arrayBuffer();return{status:response.status,milliseconds:performance.now()-start}};
(async()=>{
 let selected;
 if(fs.existsSync(selectionPath))selected=JSON.parse(fs.readFileSync(selectionPath,'utf8')).images;
 else{
  const response=await fetch(base+'/api/trove/discovery?pageSize=12',{signal:AbortSignal.timeout(30000)});if(!response.ok)throw Error('Public selection unavailable');const body=await response.json();const urls=new Set();
  const walk=value=>{if(typeof value==='string'){try{const url=new URL(value,base);if(url.origin===base&&/^\/api\/trove\/products\/[0-9a-f-]+\/images\/[0-9a-f-]+$/i.test(url.pathname))urls.add(url.href)}catch{}}else if(value&&typeof value==='object')Object.values(value).forEach(walk)};walk(body);selected=[...urls].slice(0,4);
  if(selected.length!==4)throw Error('Four eligible public images unavailable');fs.writeFileSync(selectionPath,JSON.stringify({images:selected},null,2));
 }
 for(const value of selected)if(new URL(value).origin!==base||!/^\/api\/trove\/products\/[0-9a-f-]+\/images\/[0-9a-f-]+$/i.test(new URL(value).pathname))throw Error('Selection must contain only local public TROVE image proxies');
 const serial=[];for(let i=0;i<5;i++)serial.push(await reference());
 const warmup=await Promise.all(selected.map(image));
 const samples=[];
 for(let i=0;i<5;i++){
  const pending=selected.map(image);await new Promise(resolve=>setTimeout(resolve,50));const read=await reference();const media=await Promise.all(pending);samples.push({reference:read,media});
 }
 const failed=[...serial,...samples.map(x=>x.reference)].some(x=>x.status!==200)||[...warmup,...samples.flatMap(x=>x.media)].some(x=>x.status!==200||!x.image);
 fs.writeFileSync(output,JSON.stringify({utc:new Date().toISOString(),conditions:'Five serial reference reads, warm four image paths, then five bounded four-image/one-reference overlap samples; maximum five concurrent HTTP reads; no DB writes or pool-limit changes.',
  serial:stats(serial.map(x=>x.milliseconds)),underMediaOverlap:stats(samples.map(x=>x.reference.milliseconds)),failed,samples},null,2));
 console.log(JSON.stringify({serial:stats(serial.map(x=>x.milliseconds)),underMediaOverlap:stats(samples.map(x=>x.reference.milliseconds)),failed}));if(failed)process.exitCode=1;
})().catch(error=>{console.log(JSON.stringify({category:error.name,check:'Bounded media overlap unavailable'}));process.exitCode=1});
