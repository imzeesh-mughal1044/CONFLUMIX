/* Actual Next route core with synthetic provider/transport. No genuine identity
 * mutation or token/cookie export. Fixtures inspect synthetic Set-Cookie only. */
const assert=require('node:assert/strict'),fs=require('node:fs'),ts=require('../../apps/web/node_modules/typescript');
require.extensions['.ts']=(m,f)=>m._compile(ts.transpileModule(fs.readFileSync(f,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText,f);
const {createBffPilot,PILOT_BASE}=require('../../apps/web/src/lib/bff/pilot-boundary.ts');
const A='11111111-1111-4111-8111-111111111111',B='22222222-2222-4222-8222-222222222222';
let checks=0,now=Date.now(),expire=false,refreshes=0,providerFailure=false,refreshFailure=false,identityMismatch=false,apiStatus=200,forwarded,logoutScope,leak=false,redirect=false,oversize=false;
let oauthRedirect='',registrations=0,recoveries=0,mfaVerifies=0;
const check=(value,name)=>{assert.ok(value,name);checks++;};
function createProvider(){let session=null;return{auth:{
 getSession:async()=>({data:{session:session?{...session,expires_at:expire?0:Math.floor(now/1000)+3600}:null}}),
 getUser:async()=>{if(providerFailure)throw Error('private provider detail');return{data:{user:identityMismatch?{id:'foreign'}:session?.user??null}};},
 signInWithPassword:async({email})=>{session={user:{id:email.startsWith('b@')?B:A},access_token:'fixture-only-'+(email.startsWith('b@')?'b':'a'),expires_at:Math.floor(now/1000)+3600};return{data:{session}};},
 signUp:async()=>{registrations++;return{data:{session:null,user:{id:A}}};},
 refreshSession:async()=>{refreshes++;await new Promise(r=>setTimeout(r,5));if(refreshFailure)return{data:{session:null},error:{}};expire=false;return{data:{session}};},
 signOut:async o=>{logoutScope=o.scope;session=null;return{error:null};},
 signInWithOAuth:async input=>{oauthRedirect=input.options.redirectTo;return{data:{url:'https://provider.fixture.invalid/auth/v1/authorize?code_challenge=public-fixture'}};},
 exchangeCodeForSession:async code=>{if(code!=='approved-code')return{error:{}};session={user:{id:A},access_token:'fixture-only-access',expires_at:Math.floor(now/1000)+3600};return{data:{session}};},
 resetPasswordForEmail:async()=>{recoveries++;return{error:null};},
 mfa:{challenge:async()=>({data:{id:'synthetic-challenge'}}),verify:async()=>{mfaVerifies++;return{data:{access_token:'never-return',refresh_token:'never-return'}};}}
}};}
const origin='http://127.0.0.1:3108';
const base={enabled:true,origin,apiOrigin:'https://api.fixture.invalid',providerOrigin:'https://provider.fixture.invalid',createProvider,
 clock:()=>now,allowIdentityMutations:true,allowUploads:true,fetcher:async(url,options)=>{
  forwarded={url:String(url),options};if(redirect)return new Response(null,{status:302,headers:{location:'https://attacker.invalid'}});
  return new Response(oversize?'x'.repeat(8*1024*1024+1):JSON.stringify(leak?{access_token:'never-return'}:{owner:options.headers.get('authorization').endsWith('-b')?B:A,value:1}),{status:apiStatus,headers:{'content-type':'application/json','set-cookie':'upstream-must-not-pass','x-private':'hidden','retry-after':'2','cache-control':'public,max-age=999'}});
 }};
const pilot=createBffPilot(base);let jar='',csrf='';
const keepAlive=setInterval(()=>{},1000);
async function send(path,method='GET',body,headers={},cookie=jar){
 const req=new Request(origin+PILOT_BASE+path,{method,headers:{...(cookie?{cookie}:{}),...(method!=='GET'&&method!=='HEAD'?{origin,'x-conflumix-csrf':csrf}:{}),...(body!==undefined?{'content-type':'application/json'}:{}),...headers},...(body!==undefined?{body:typeof body==='string'?body:JSON.stringify(body)}:{})});
 return pilot.handle(req);
}
function saveCookie(response){const set=response.headers.getSetCookie().find(s=>s.startsWith('conflumix-bff08='));if(set)jar=set.split(';')[0];return set;}
async function bootstrap(){let r=await send('/session');saveCookie(r);csrf=(await r.json()).csrf;return r;}
async function login(email='a@fixture.invalid'){const r=await send('/auth/login','POST',{email,password:'existing'});saveCookie(r);csrf=(await r.json()).csrf;return r;}
(async()=>{
 try{
 check((await createBffPilot({...base,enabled:false}).handle(new Request(origin+PILOT_BASE+'/session'))).status===404,'Default off');
 assert.throws(()=>createBffPilot({...base,production:true}),/origin/);checks++;
 assert.throws(()=>createBffPilot({...base,apiOrigin:'https://user:password@api.fixture.invalid'}),/origin/);checks++;
 await bootstrap();check(jar.length<100&&csrf.length===64,'Opaque bounded cookie, separate CSRF nonce');
 let r=await send('/auth/login','POST',{}, {origin:'https://attacker.invalid'});check(r.status===403,'Origin rejects before provider');
 r=await send('/auth/login','POST',{}, {origin:'null'});check(r.status===403,'Null Origin rejected');
 r=await send('/auth/login','POST',{}, {origin:''});check(r.status===403,'Missing mutation Origin rejected');
 r=await send('/auth/login','POST',{}, {'sec-fetch-site':'cross-site'});check(r.status===403,'Cross-site metadata rejected');
 r=await send('/auth/login','POST',{}, {referer:'https://attacker.invalid/'});check(r.status===403,'Foreign Referer rejected');
 r=await send('/auth/login','POST',{}, {referer:'invalid'});check(r.status===403,'Malformed Referer rejected');
 for(const token of ['', 'wrong'])check((await send('/auth/login','POST',{}, {'x-conflumix-csrf':token})).status===403,'Missing/invalid CSRF rejected');
 check((await send('/session','GET',undefined,{host:'attacker.invalid'})).status===403,'Host spoof rejected');
 const anonymousJar=jar;r=await login();const set=r.headers.get('set-cookie');
 check(r.status===200&&set.includes('HttpOnly')&&set.includes('SameSite=Lax')&&set.includes('Path=/')&&!set.includes('Domain=')&&!set.includes('Secure'),'Loopback-only HTTP cookie attributes');
 check(jar!==anonymousJar,'Login rotates opaque session');
 check(!(await (await send('/session')).text()).includes('fixture-only-access'),'Identity never returns provider token');
 r=await send('/api/auth/me','GET',undefined,{authorization:'Bearer caller','x-user-id':B,'x-role':'admin','x-forwarded-host':'attacker.invalid'});
 check(r.status===200&&forwarded.url==='https://api.fixture.invalid/api/auth/me','Exact upstream route');
 check(forwarded.options.headers.get('authorization')==='Bearer fixture-only-a'&&[...forwarded.options.headers.keys()].sort().join(',')==='accept,authorization','Caller auth/cookies/identity headers stripped');
 check(r.headers.get('cache-control')==='private, no-store'&&!r.headers.has('set-cookie')&&!r.headers.has('x-private'),'No shared cache or upstream cookie/header leak');
 check((await send('/api/admin/users')).status===404,'Unmapped privileged route rejected');
 check((await send('/api/auth/me','POST',{})).status===405,'Unapproved method rejected');
 check((await send('/api/payments','POST',{})).status===404,'Payment initiation not proxied');
 for(const path of ['/api/auth/me?url=https://attacker.invalid','/api/auth/me?role=a&role=b','/api/auth/me?role='+'x'.repeat(257),'/api/%2f%2fattacker.invalid','/api/https://attacker.invalid'])
  check([400,404].includes((await send(path)).status),'SSRF/path/query input rejected');
 for(const code of [401,403,429,503]){apiStatus=code;r=await send('/api/auth/me');check(r.status===code&&r.headers.get('retry-after')==='2','API status/Retry-After preserved');}apiStatus=200;
 redirect=true;check((await send('/api/auth/me')).status===502,'API redirects never followed');redirect=false;
 leak=true;check((await send('/api/auth/me')).status===502,'Token-bearing upstream JSON rejected');leak=false;
 oversize=true;check((await send('/api/auth/me')).status===413,'Response cap enforced');oversize=false;
 check((await send('/auth/login','POST','x'.repeat(8193))).status===413,'Auth request cap enforced');
 providerFailure=true;r=await send('/api/auth/me');check(r.status===503&&!(await r.text()).includes('private provider detail'),'Sanitized provider outage');providerFailure=false;
 identityMismatch=true;check((await send('/api/auth/me')).status===401,'Verified subject/session mismatch denied');identityMismatch=false;
 expire=true;refreshFailure=true;check((await send('/api/auth/me')).status===401,'Expired session cannot survive failed refresh');refreshFailure=false;
 expire=true;const before=refreshes;
 const replies=await Promise.all(Array.from({length:4},()=>send('/api/auth/me')));
 check(replies.every(x=>x.status===200)&&refreshes-before===1,'Concurrent tabs serialize one required refresh');
 const aJar=jar,aCsrf=csrf;await login('b@fixture.invalid');
 check((await send('/session','GET',undefined,{},aJar)).status===200,'Detached cookie can only bootstrap anonymous state');
 check(!(await (await send('/session','GET',undefined,{},aJar)).json()).authenticated,'Old identity cannot be reused after switch');
 check((await (await send('/session')).json()).userId===B&&csrf!==aCsrf,'Account switch rotates CSRF and identity');
 r=await send('/auth/logout','POST');check(r.status===204&&logoutScope==='local'&&r.headers.get('set-cookie').includes('Max-Age=0'),'Current-session logout clears same-path cookie, local provider scope');
 check((await send('/api/auth/me')).status===401,'Logged-out session cannot proxy');jar='';await bootstrap();
 await login();const independentJar=jar,independentCsrf=csrf;jar='';await bootstrap();await login();
 await send('/auth/logout','POST');check((await send('/api/auth/me','GET',undefined,{},independentJar)).status===200,'Current logout preserves independent second device');jar=independentJar;csrf=independentCsrf;
 // Google PKCE flow has its own short-lived cookie and one-use flow binding.
 r=await send('/auth/oauth','POST');const flowCookie=r.headers.get('set-cookie').split(';')[0],state=new URL(oauthRedirect).searchParams.get('flow');
 check((await r.json()).url.startsWith('https://provider.fixture.invalid/auth/v1/authorize'),'Google initiation allowlisted');
 check((await send('/auth/callback?code=approved-code&flow=wrong','GET',undefined,{},jar+'; '+flowCookie)).status===400,'OAuth state mismatch rejected');
 r=await send('/auth/callback?code=approved-code&flow='+state,'GET',undefined,{},jar+'; '+flowCookie);
 check(r.status===303&&r.headers.get('location')===PILOT_BASE+'/session'&&r.headers.getSetCookie().length===2,'One-use callback fixed redirect and cookie rotation/clearing');saveCookie(r);csrf=(await (await send('/session')).json()).csrf;
 check((await send('/auth/callback?code=approved-code&flow='+state,'GET',undefined,{},flowCookie)).status===400,'Callback replay rejected');
 r=await send('/auth/mfa/challenge','POST',{factorId:A});check((await r.json()).challengeId==='synthetic-challenge','Optional MFA challenge strips SDK response');
 const old=jar;r=await send('/auth/mfa/verify','POST',{factorId:A,challengeId:'synthetic-challenge',code:'123456'});saveCookie(r);csrf=(await r.json()).csrf;
 check(mfaVerifies===1&&old!==jar&&(await send('/auth/refresh','POST')).status===200,'MFA privilege rotation keeps returned CSRF aligned');
 r=await send('/auth/recovery','POST',{email:'fixture@example.invalid'});check(r.status===202&&recoveries===1,'Recovery initiation intercepted only; no reset endpoint');
 check((await send('/auth/register','POST',{email:'fixture@example.invalid',password:'seven77'})).status===400,'Registration explicit minimum8');
 r=await send('/auth/register','POST',{email:'fixture@example.invalid',password:'eight888'});saveCookie(r);csrf=(await r.json()).csrf;check(r.status===200&&registrations===1,'Registration supported provider flow without invented authentication');
 await login();
 r=await send('/api/haven/my/resources/'+A+'/images','POST','multipart fixture',{'content-type':'multipart/form-data; boundary=fixture'});
 check(r.status===200&&forwarded.options.headers.get('content-type').startsWith('multipart/form-data'),'Bounded multipart envelope reaches existing API authorization');
 const timings=[];for(let i=0;i<50;i++){const start=performance.now();check((await send('/api/auth/me')).status===200,'Fixture timing valid response');timings.push(performance.now()-start);}timings.sort((a,b)=>a-b);
 now+=1800001;check((await send('/api/auth/me')).status===401,'Absolute expiry enforced');
 jar='';await bootstrap();for(let i=0;i<20;i++)await send('/auth/login','POST',{});
 r=await send('/auth/login','POST',{});check(r.status===429&&r.headers.get('retry-after')==='60','Bounded login attempts return429/Retry-After');
 const cancelled=new AbortController();cancelled.abort();
 r=await pilot.handle(new Request(origin+PILOT_BASE+'/session',{signal:cancelled.signal}));check(r.status===503&&!r.headers.has('set-cookie'),'Cancelled bootstrap cannot publish a cookie');
 const secure=createBffPilot({...base,origin:'https://pilot.fixture.invalid',production:true});
 r=await secure.handle(new Request('https://pilot.fixture.invalid'+PILOT_BASE+'/session'));const secureCookie=r.headers.get('set-cookie');
 check(secureCookie.startsWith('__Host-')&&secureCookie.includes('Secure')&&secureCookie.includes('HttpOnly')&&!secureCookie.includes('Domain='),'Production HTTPS __Host cookie policy');secure.discard();
 const slow=createBffPilot({...base,timeoutMs:20,createProvider:()=>({auth:{signInWithPassword:()=>new Promise(()=>{})}})});
 let sr=await slow.handle(new Request(origin+PILOT_BASE+'/session'));let sc=sr.headers.get('set-cookie').split(';')[0],st=(await sr.json()).csrf;
 sr=await slow.handle(new Request(origin+PILOT_BASE+'/auth/login',{method:'POST',headers:{origin,cookie:sc,'x-conflumix-csrf':st,'content-type':'application/json'},body:JSON.stringify({email:'a@fixture.invalid',password:'existing'})}));
 check(sr.status===503,'Deadline bounds uncooperative provider without publishing session');slow.discard();
 const result={assertions:checks,fixtureLatency:{samples:50,medianMs:(timings[24]+timings[25])/2,p95Ms:timings[47]},scope:'Actual Next BFF core; synthetic provider, uploads, recovery, registration, MFA and transport only. No genuine mutation or production latency claim.'};
 if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(result,null,2));console.log(JSON.stringify(result));
 }finally{pilot.discard();clearInterval(keepAlive);}
})().catch(error=>{console.error('BFF fixture failed:',error.message);process.exitCode=1;});
