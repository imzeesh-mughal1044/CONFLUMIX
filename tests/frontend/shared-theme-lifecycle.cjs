// Controlled component/service integration; no live accounts or database mutations.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),installed=Module.createRequire(path.join(web,'package.json'));
const ts=installed('typescript'),React=installed('react');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(m,f)=>m._compile(ts.transpileModule(fs.readFileSync(f,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:f}).outputText,f);
let slots=[],cursor=0,effects=[],cleanups=[],requests=[],authCallback,session={user:{id:'account-a'}},dark=false;
const channels=[];global.BroadcastChannel=class {constructor(name){this.name=name;channels.push(this);}postMessage(value){this.last=value;}close(){this.closed=true;}};
const media=new EventTarget();Object.defineProperty(media,'matches',{get:()=>dark});
global.document={documentElement:{dataset:{}},cookie:''};global.window=new EventTarget();global.matchMedia=()=>media;global.location={protocol:'https:'};
const fakeReact={...React,
 useState(initial){const i=cursor++;slots[i]??={value:initial};return[slots[i].value,value=>{slots[i].value=typeof value==='function'?value(slots[i].value):value;}];},
 useRef(initial){const i=cursor++;return slots[i]??(slots[i]={current:initial});},
 useCallback(fn){const i=cursor++;return (slots[i]??={value:fn}).value;},
 useEffect(fn,deps){const i=cursor++,old=slots[i];if(!old||deps.some((value,j)=>!Object.is(value,old.deps[j]))){old?.cleanup?.();slots[i]={deps};effects.push(()=>{slots[i].cleanup=fn();return slots[i].cleanup;});}},
};
const client={auth:{
 getSession:async()=>({data:{session}}),
 onAuthStateChange:cb=>{authCallback=cb;return{data:{subscription:{unsubscribe(){authCallback=null;}}}};}
}};
const providerPath=path.join(web,'src/components/system/theme-provider.tsx'),serverPath=path.join(web,'src/lib/server-theme.ts');
const oldLoad=Module._load;
let serverSession=null,fetchImpl,guestCookie;
Module._load=function(id,parent,isMain){
 if(id==='next/image')return{__esModule:true,default:()=>null};
 if(id==='react'&&parent.filename===providerPath)return fakeReact;
 if(id==='@/lib/auth')return{authConfigured:true,getAuthClient:()=>client};
 if(id==='@/services/account-api')return{announceAccountChange(){},accountRequest:(url,init={})=>new Promise((resolve,reject)=>requests.push({url,init,resolve,reject}))};
 if(id==='server-only')return{};
 if(id==='next/headers'&&parent.filename===serverPath)return{cookies:async()=>({get:()=>guestCookie?{value:guestCookie}:undefined})};
 if(id==='./supabase/server'&&parent.filename===serverPath)return{createSupabaseServerClient:async()=>({auth:{getSession:async()=>({data:{session:serverSession}})}})};
 if(id==='./supabase/config'&&parent.filename===serverPath)return{supabaseConfigured:true};
 if(id.startsWith('@/'))return oldLoad.call(this,path.join(web,'src',id.slice(2)),parent,isMain);
 return oldLoad.call(this,id,parent,isMain);
};
const {ThemeProvider}=require(providerPath),{readServerTheme}=require(serverPath);Module._load=oldLoad;
const render=()=>{cursor=0;const tree=ThemeProvider({initialPreference:'dark',initialAccountId:'account-a',children:null});for(const effect of effects.splice(0)){const cleanup=effect();if(cleanup)cleanups.push(cleanup);}return tree.props.value;};
const tick=()=>new Promise(resolve=>setImmediate(resolve));
const mode=()=>document.documentElement.dataset.theme;
async function main(){
 render();assert.equal(mode(),'dark');
 authCallback();await tick();requests.at(-1).resolve({themePreference:'dark'});await tick();assert.equal(render().preference,'dark');
 const save=render().save('system');assert.equal(mode(),'light');assert.equal(JSON.parse(requests.at(-1).init.body).themePreference,'system');
 // Focus refresh must not overwrite an optimistic in-flight save.
 const duringSave=requests.length;window.dispatchEvent(new Event('focus'));await tick();assert.equal(requests.length,duringSave);
 requests.at(-1).resolve({themePreference:'system'});await save;render();assert.equal(channels[0].last,'appearance');dark=true;media.dispatchEvent(new Event('change'));assert.equal(mode(),'dark');
 dark=false;media.dispatchEvent(new Event('change'));assert.equal(mode(),'light');
 const failed=render().save('dark');assert.equal(mode(),'dark');requests.at(-1).reject(Error('Migration approval required'));await assert.rejects(failed);assert.equal(render().preference,'system');assert.equal(mode(),'light');
 const unavailable=render().save('dark');requests.at(-1).reject(Object.assign(Error('Missing migration'),{status:503}));await assert.rejects(unavailable,/Theme applied for this session/);assert.equal(render().preference,'dark');
 const unsavedRequests=requests.length;window.dispatchEvent(new Event('focus'));await tick();assert.equal(requests.length,unsavedRequests);assert.equal(mode(),'dark');
 const retry=render().save('system');requests.at(-1).resolve({themePreference:'system'});await retry;render();
 window.dispatchEvent(new Event('focus'));await tick();const stale=requests.at(-1);
 session={user:{id:'account-b'}};authCallback();await tick();assert.equal(mode(),'light');
 const next=requests.at(-1);assert.notEqual(stale,next);next.resolve({themePreference:'light'});stale.resolve({themePreference:'dark'});await tick();assert.equal(render().preference,'light');
 window.dispatchEvent(new Event('focus'));await tick();const beforeLogout=requests.at(-1);session=null;authCallback();await tick();beforeLogout.resolve({themePreference:'dark'});await tick();assert.equal(render().preference,'light');assert.equal(mode(),'light');
 const guestRequests=requests.length;await render().save('dark');assert.equal(requests.length,guestRequests);assert.equal(mode(),'dark');assert.ok(document.cookie.includes('conflumix-guest-appearance=dark'));assert.ok(document.cookie.includes('SameSite=Lax; Secure'));
 session={user:{id:'account-a'}};authCallback();await tick();assert.equal(mode(),'light');requests.at(-1).resolve({themePreference:'system'});await tick();assert.equal(render().preference,'system');
 session=null;authCallback();await tick();assert.equal(render().preference,'dark');
 document.cookie='conflumix-guest-appearance=light';channels[0].onmessage();await tick();assert.equal(render().preference,'light');
 dark=true;media.dispatchEvent(new Event('change'));assert.equal(mode(),'light');
 console.log('PASS: immediate theme changes, persisted payload, OS changes, save rollback, focus/save race, stale account response isolation, logout and relogin.');

 const originalFetch=global.fetch,originalBase=process.env.NEXT_PUBLIC_API_BASE_URL;
 process.env.NEXT_PUBLIC_API_BASE_URL='https://api.example.invalid';global.fetch=(...args)=>fetchImpl(...args);
 try{
  let reads=0;fetchImpl=async(url,init)=>{reads++;assert.equal(init.cache,'no-store');assert.equal(init.headers.Authorization,'Bearer fixture-access-token');return{ok:true,json:async()=>({themePreference:'dark'})};};
  assert.deepEqual(await readServerTheme(),{preference:'light',accountId:null});assert.equal(reads,0);
  guestCookie='system';assert.deepEqual(await readServerTheme(),{preference:'system',accountId:null});assert.equal(reads,0);
  serverSession={user:{id:'account-a'},access_token:'fixture-access-token'};assert.deepEqual(await readServerTheme(),{preference:'dark',accountId:'account-a'});
  fetchImpl=async()=>({ok:false});assert.deepEqual(await readServerTheme(),{preference:'light',accountId:'account-a'});
  fetchImpl=async()=>{throw Error('Unavailable');};assert.deepEqual(await readServerTheme(),{preference:'light',accountId:null});
  console.log('PASS: server-rendered account preference, guest default, uncached authenticated backend request and service-failure fallback.');
 }finally{global.fetch=originalFetch;if(originalBase===undefined)delete process.env.NEXT_PUBLIC_API_BASE_URL;else process.env.NEXT_PUBLIC_API_BASE_URL=originalBase;}
}
main().catch(error=>{console.error(error);process.exitCode=1;}).finally(()=>{for(const cleanup of cleanups)cleanup();delete global.document;delete global.window;delete global.matchMedia;delete global.location;});
