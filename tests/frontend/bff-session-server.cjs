const assert=require('node:assert/strict');
const {performance}=require('node:perf_hooks');
const {createBffLaboratory}=require('../prototypes/bff-session-server.cjs');
const a='11111111-1111-4111-8111-111111111111',b='22222222-2222-4222-8222-222222222222';
let now=Date.now(),checks=0,providerUnavailable=false,refreshExpired=false,refreshes=0,uploads=0,localLogouts=0,forwarded;
const check=(value,message)=>{assert.ok(value,message);checks++;};
function createProvider(){let session=null;return{auth:{
 signInWithPassword:async input=>{session={user:{id:input.email==='b@fixture.invalid'?b:a},access_token:'fixture-server-only',expires_at:Math.floor(now/1000)+3600};return{data:{session}};},
 getSession:async()=>({data:{session:session?{...session,expires_at:refreshExpired?0:session.expires_at}:null}}),
 getUser:async()=>{if(providerUnavailable)throw Error('Private fixture detail must not escape');return{data:{user:session?.user||null}};},
 refreshSession:async()=>{refreshes++;await new Promise(r=>setTimeout(r,5));refreshExpired=false;return{data:{session}};},
 signOut:async options=>{assert.equal(options.scope,'local');localLogouts++;session=null;return{error:null};},
 signInWithOAuth:async input=>{check(input.provider==='google'&&input.options.skipBrowserRedirect,'Google uses supported server PKCE workflow');return{data:{url:'https://provider.fixture.invalid/auth/v1/authorize?provider=google&code_challenge=fixture-public-challenge'}};},
 exchangeCodeForSession:async code=>{if(code!=='fixture-approved-code')return{error:{}};session={user:{id:a},access_token:'fixture-server-only',expires_at:Math.floor(now/1000)+3600};return{data:{session}};}
},storage:{from:bucket=>({upload:async(path,data,options)=>{uploads++;check(bucket==='product-media'&&path.startsWith(a+'/')&&options.upsert===false,'Owner Storage SDK upload keeps RLS and non-overwrite behavior');return{data:{path}};}})}};}
const lab=createBffLaboratory({createProvider,apiOrigin:'https://api.fixture.invalid',providerOrigin:'https://provider.fixture.invalid',clock:()=>now,
 transport:async(url,options)=>{forwarded={url:String(url),options};if(url.pathname.endsWith('/redirect'))return new Response(null,{status:302,headers:{location:'https://untrusted.invalid'}});return new Response(url.pathname.endsWith('/image')?Buffer.from([1,2,3]):'{}',{headers:{'content-type':url.pathname.endsWith('/image')?'image/png':'application/json','set-cookie':'never-forward','x-private':'hidden'}});}});
(async()=>{
 const origin=await lab.listen();let jar='',other='';
 async function request(path,method='GET',body,headers={},cookie=jar){
  const response=await fetch(origin+path,{method,headers:{origin, ...(cookie?{cookie}:{}),...(body?{'content-type':'application/json'}:{}),...headers},body:body===undefined?undefined:typeof body==='string'||Buffer.isBuffer(body)?body:JSON.stringify(body),redirect:'manual'});
  return response;
 }
 try{
  check((await request('/session')).status===401,'Cookie-less request rejected');
  check((await request('/session/login','POST',{email:'a@fixture.invalid',password:'existing-short'},{origin:'https://attacker.invalid'})).status===403,'Exact-origin CSRF rejection before sign-in');
  check((await request('/session/login','POST',{}, {'sec-fetch-site':'cross-site'})).status===403,'Fetch metadata rejection');
  let r=await request('/session/login','POST',{email:'a@fixture.invalid',password:'existing-short'});
  const set=r.headers.get('set-cookie');jar=set.split(';')[0];
  check(r.status===200&&set.includes('HttpOnly')&&set.includes('SameSite=Lax')&&!set.includes('Max-Age'),'Server-managed isolated session cookie; localhost HTTP exception');
  check(!(await r.text()).includes('fixture-server-only'),'No access/refresh token in login response');
  r=await request('/session');check((await r.json()).userId===a,'Verified identity round trip');
  r=await request('/bff/api/auth/me','GET',undefined,{authorization:'Bearer attacker','x-secret':'caller'});
  check(r.status===200&&forwarded.url==='https://api.fixture.invalid/api/auth/me','Fixed API origin');
  check(forwarded.options.headers.get('authorization')==='Bearer fixture-server-only'&&!forwarded.options.headers.has('cookie')&&!forwarded.options.headers.has('x-secret'),'Only verified server bearer forwarded');
  check(!r.headers.has('set-cookie')&&!r.headers.has('x-private')&&r.headers.get('cache-control').includes('no-store'),'Private upstream headers and cache excluded');
  r=await request('/bff/api/private/image');check(Buffer.from(await r.arrayBuffer()).equals(Buffer.from([1,2,3]))&&r.headers.get('content-type')==='image/png','Private media bytes preserved with same authorization');
  r=await request('/bff/api/upload','POST','--fixture\r\nprivate file\r\n--fixture--',{'content-type':'multipart/form-data; boundary=fixture'});
  check(r.status===200&&forwarded.options.body.toString().includes('private file')&&forwarded.options.headers.get('content-type').includes('boundary=fixture'),'Multipart body and boundary preserved without privileged upload');
  check((await request('/bff/api/redirect')).status===502,'Bearer-bearing downstream redirects denied');
  check((await request('/bff/api/%2f%2fattacker')).status===404,'Encoded path separators denied');
  check((await request('/bff/api/write','POST','x'.repeat(8*1024*1024+1))).status===413,'Bounded API mutation body');
  refreshExpired=true;const results=await Promise.all([request('/session'),request('/session'),request('/session')]);
  check(results.every(x=>x.status===200)&&refreshes===1,'Concurrent tabs have one provider refresh owner');
  r=await request('/storage/upload?bucket=product-media&path='+a+'/33333333-3333-4333-8333-333333333333.png','POST',Buffer.from([1,2,3]),{'content-type':'image/png'});
  check(r.status===201&&uploads===1,'Private upload adapter uses normal owner Storage client');
  check((await request('/storage/upload?bucket=product-media&path='+b+'/33333333-3333-4333-8333-333333333333.png','POST','fixture',{'content-type':'image/png'})).status===400,'Foreign object prefix denied');
  check((await request('/storage/upload?bucket=seller-shop-media&path='+a+'/33333333-3333-4333-8333-333333333333.png','POST','fixture',{'content-type':'image/png'})).status===400,'Public shop bucket waits for approved quarantine/release');
  r=await request('/session/login','POST',{email:'b@fixture.invalid',password:'unchanged'});other=r.headers.get('set-cookie').split(';')[0];
  check((await request('/session','GET',undefined,{},jar)).status===401,'Account switch invalidates prior pilot cookie only');jar=other;
  check((await (await request('/session')).json()).userId===b&&localLogouts===1,'New account identity replaces old pilot; local-scope logout');
  providerUnavailable=true;r=await request('/session');check(r.status===503&&!(await r.text()).includes('Private fixture'),'Provider outage fails closed with generic body');providerUnavailable=false;
  r=await request('/session/logout','POST');check(r.status===204&&r.headers.get('set-cookie').includes('Max-Age=0')&&localLogouts===2,'Local logout clears pilot cookie and revokes only pilot refresh session');
  check((await request('/session')).status===401,'Logged-out pilot cannot forward');jar='';
  r=await request('/session/oauth','POST');jar=r.headers.get('set-cookie').split(';')[0];check(r.status===200&&(await r.json()).url.startsWith('https://provider.fixture.invalid/auth/v1/authorize'),'Google authorization destination allowlist');
  check((await request('/oauth/callback?code=wrong')).status===401,'PKCE exchange failure does not establish identity');
  r=await request('/oauth/callback?code=fixture-approved-code');check(r.status===303&&r.headers.get('location')==='/session','OAuth callback has fixed internal redirect');
  const rotated=r.headers.get('set-cookie').split(';')[0];check(rotated!==jar,'Pilot cookie rotated after OAuth');jar=rotated;
  now+=31*60*1000;check((await request('/session')).status===401,'Pilot absolute expiry enforced');
  const timings=[];r=await request('/session/login','POST',{email:'a@fixture.invalid',password:'unchanged'});jar=r.headers.get('set-cookie').split(';')[0];
  for(let i=0;i<20;i++){const start=performance.now();check((await request('/bff/api/auth/me')).status===200,'Bounded forwarding latency fixture');timings.push(performance.now()-start);}
  timings.sort((x,y)=>x-y);console.log(JSON.stringify({assertions:checks,fixtureForwarding:{n:20,medianMs:timings[9],p95Ms:timings[18]},scope:'Isolated HTTP server + fake provider/transport. No live OAuth, Storage write, real factor or account change.'}));
 }finally{await lab.close();}
})().catch(()=>{console.error('FAIL: isolated BFF server compatibility assertion; details withheld.');process.exitCode=1;});
