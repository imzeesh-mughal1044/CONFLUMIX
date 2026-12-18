// Controlled policy, markup and async account-isolation checks. No hosted writes.
const assert=require('node:assert/strict'),path=require('node:path'),fs=require('node:fs'),Module=require('node:module');
const web=path.resolve('apps/web'),installed=Module.createRequire(path.join(web,'package.json')),ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup}=installed('react-dom/server');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:file}).outputText,file);
require.extensions['.css']=()=>{};const original=Module._load;let requests=[];
const api={havenProfileChanged:'profile-changed',getHavenOrganization:signal=>new Promise((resolve,reject)=>requests.push({signal,resolve,reject}))};
Module._load=function(id,parent,main){if(id==='@/services/haven-organization')return api;if(id==='@/lib/auth')return {};if(id==='next/link')return {__esModule:true,default:({href,children,...props})=>React.createElement('a',{href,...props},children)};if(id.startsWith('@/'))return original.call(this,path.join(web,'src',id.slice(2)),parent,main);return original.call(this,id,parent,main);};
const policy=require(path.join(web,'src/services/haven-navigation-policy.ts')),nav=require(path.join(web,'src/components/donations/haven-navigation-state.tsx')),{HavenEntryAction}=require(path.join(web,'src/components/donations/haven-entry-action.tsx'));
const org=(eligible,completed=false,status='unverified')=>({eligible,organization:{completedAt:completed?'2026-12-18':null,verificationStatus:status}});
for(const [state,label,href] of [
 [{status:'guest'},'Register Organization','/auth/login?next=%2Fdonations%2Forganization%2Fregister'],
 [{status:'ready',profile:{organization:null}},'Register Organization','/donations/organization/register'],
 [{status:'ready',profile:org(false)},'Complete Organization Profile','/dashboard/donations/profile'],
 [{status:'ready',profile:org(true,true)},'Organization Studio','/dashboard/donations'],
 [{status:'ready',profile:org(false,true)},'Review Organization Access','/dashboard/donations/profile'],
 [{status:'ready',profile:org(false,false,'suspended')},'Review Organization Access','/dashboard/donations/profile']
]){assert.deepEqual(policy.havenEntry(state),{label,href});const html=renderToStaticMarkup(React.createElement(nav.HavenNavigationContext.Provider,{value:{state,account:'a',retry(){}}},React.createElement(HavenEntryAction)));assert.ok(html.includes(label));assert.ok(html.includes('href="'+href.replaceAll('&','&amp;')+'"'));}
for(const status of ['loading','error']){assert.equal(policy.havenEntry({status}),null);const html=renderToStaticMarkup(React.createElement(nav.HavenNavigationContext.Provider,{value:{state:{status},retry(){}}},React.createElement(HavenEntryAction)));assert.ok(!html.includes('<a '));assert.ok(html.includes(status==='loading'?'Checking organization':'Retry organization access'));}
const hookPath=path.join(web,'src/components/donations/haven-navigation-state.tsx');delete require.cache[require.resolve(hookPath)];const slots=[],effects=[];let cursor=0,pending=[];
const fakeReact={...React,useState(initial){const i=cursor++;if(!slots[i])slots[i]={value:initial};return [slots[i].value,v=>slots[i].value=typeof v==='function'?v(slots[i].value):v];},useEffect(effect,deps){const i=cursor++,old=effects[i];if(!old||deps.some((v,j)=>!Object.is(v,old.deps[j]))){old?.cleanup?.();effects[i]={deps};pending.push(()=>effects[i].cleanup=effect());}}};
const load=Module._load;Module._load=function(id,parent,main){if(id==='react'&&parent.filename===hookPath)return fakeReact;return load.call(this,id,parent,main);};const useHook=require(hookPath).useHavenNavigationState;Module._load=original;
global.window=new EventTarget();const tick=()=>new Promise(r=>setImmediate(r)),a={email:'a@example.invalid'},b={email:'b@example.invalid'};function render(session,ready=true){cursor=0;const result=useHook(session,ready);for(const effect of pending.splice(0))effect();return result;}
(async()=>{try{
 assert.equal(render(null,false).state.status,'loading');assert.equal(render(null).state.status,'guest');await tick();assert.equal(requests.length,0);
 render(a);await tick();requests[0].resolve(org(true,true));await tick();assert.equal(render(a).state.profile.eligible,true);
 window.dispatchEvent(new Event('profile-changed'));assert.equal(render(a).state.status,'ready');requests[1].resolve(org(false));await tick();assert.equal(render(a).state.profile.eligible,false);
 window.dispatchEvent(new Event('focus'));const stale=requests[2];assert.equal(render(b).state.status,'loading');await tick();assert.ok(stale.signal.aborted);stale.resolve(org(true,true));requests[3].resolve({organization:null});await tick();assert.equal(render(b).state.profile.organization,null);
 assert.equal(render(null).state.status,'guest');const re={...a};render(re);await tick();requests.at(-1).reject(Error('Unavailable'));await tick();assert.equal(render(re).state.status,'error');render(re).retry();render(re);await tick();requests.at(-1).resolve(org(false,true,'suspended'));await tick();assert.equal(render(re).state.profile.eligible,false);
 console.log('PASS HAVEN: guest/no-profile/incomplete/eligible/restricted/loading/error actions; no guest fetch; successful-save refresh; focus refresh; stale request abort; account switch; logout/relogin; retry.');
}finally{for(const effect of effects)effect?.cleanup?.();delete global.window;}})().catch(e=>{console.error(e);process.exitCode=1;});
