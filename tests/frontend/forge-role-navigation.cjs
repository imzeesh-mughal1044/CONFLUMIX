// Controlled backend responses and React markup/lifecycle checks. No credentials or database writes.
const assert=require("node:assert/strict"),path=require("node:path"),fs=require("node:fs"),Module=require("node:module");
const {createRequire}=Module,root=path.resolve(__dirname,"../.."),web=path.join(root,"apps/web"),installed=createRequire(path.join(web,"package.json"));
const ts=installed("typescript"),React=installed("react"),{renderToStaticMarkup}=installed("react-dom/server");
for(const extension of [".ts",".tsx"])require.extensions[extension]=(module,filename)=>module._compile(ts.transpileModule(fs.readFileSync(filename,"utf8"),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:filename}).outputText,filename);
const originalLoad=Module._load;
let requestImpl=()=>{throw Error("Unexpected request")};
Module._load=function(id,parent,isMain){
 if(id==="@/lib/auth")return {};
 if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};
 if(id.startsWith("@/"))return originalLoad.call(this,path.join(web,"src",id.slice(2)),parent,isMain);
 if(id==="./task-api"&&parent.filename.endsWith("forge-profile-api.ts"))return {taskRequest:(...args)=>requestImpl(...args)};
 return originalLoad.call(this,id,parent,isMain);
};
const service=require(path.join(web,"src/services/forge-profile-api.ts"));
const policy=require(path.join(web,"src/services/forge-navigation-policy.ts"));
const stateModule=require(path.join(web,"src/components/tasks/forge-navigation-state.tsx"));
const {ForgeLandingActions}=require(path.join(web,"src/components/tasks/forge-landing-actions.tsx"));
Module._load=originalLoad;
const role={introduction:"Professional introduction",whatsapp:"+923001234567",category_ids:["category"],skill_ids:["skill"],custom_categories:[],custom_skills:[],portfolio_links:[],professional_links:[]};
const profile=(publisher,solver)=>({accountId:"fixture-account",email:"fixture@example.invalid",fullName:"Participant",phone:"+923001234567",city:"Lahore",hasPhoto:true,roles:{...(publisher?{publisher:role}:{}),...(solver?{solver:role}:{})}});
const expected=[[[false,false],["Browse Tasks","Post a Task"]],[[true,false],["Browse Tasks","Publisher Studio"]],[[false,true],["Solver Studio","Post a Task"]],[[true,true],["Solver Studio","Publisher Studio"]]];
for(const [[publisher,solver],labels] of expected){
 const state=policy.forgeProfileNavigation(profile(publisher,solver));assert.deepEqual(policy.forgeLandingLinks(state).map(x=>x[0]),labels);
 assert.deepEqual(policy.forgeStudioLinks(state).map(x=>x[0]),[...(publisher?["Publisher Studio"]:[]),...(solver?["Solver Studio"]:[])]);
 const render=publisherOnly=>renderToStaticMarkup(React.createElement(stateModule.ForgeNavigationContext.Provider,{value:{state,retry:()=>{}}},React.createElement(ForgeLandingActions,{publisherOnly})));
 const html=render(false);assert.equal((html.match(/<a /g)||[]).length,2);assert.deepEqual([...html.matchAll(/>(Browse Tasks|Post a Task|Publisher Studio|Solver Studio)<\/a>/g)].map(match=>match[1]),labels);
 assert.ok(!html.includes('/dashboard/tasks/posted')&&!html.includes('/dashboard/tasks/proposals'));
 const secondary=render(true);assert.equal((secondary.match(/<a /g)||[]).length,1);assert.ok(secondary.includes(publisher?"Publisher Studio":"Post a Task"));
}
for(const missing of ["fullName","phone","city","hasPhoto"]){const p=profile(true,true);p[missing]=missing==="hasPhoto"?false:" ";assert.deepEqual(policy.forgeLandingLinks(policy.forgeProfileNavigation(p)).map(x=>x[0]),["Browse Tasks","Post a Task"]);}
const partial=profile(true,true);partial.roles.solver={...role,skill_ids:[],custom_skills:[]};assert.equal(policy.forgeProfileNavigation(partial).solver,false);
for(const status of ["loading","error"]){assert.deepEqual(policy.forgeLandingLinks({status}),[]);assert.deepEqual(policy.forgeStudioLinks({status}),[]);const html=renderToStaticMarkup(React.createElement(stateModule.ForgeNavigationContext.Provider,{value:{state:{status},retry:()=>{}}},React.createElement(ForgeLandingActions)));assert.ok(!html.includes('<a '));assert.ok(html.includes(status==="loading"?"Loading":"Retry actions"));}
assert.ok(policy.forgeNavigationIsActive("/dashboard/tasks/posted/id/proposals","/dashboard/tasks/publisher"));
assert.ok(policy.forgeNavigationIsActive("/dashboard/tasks/proposals","/dashboard/tasks/solver"));
assert.ok(!policy.forgeNavigationIsActive("/dashboard/tasks/proposals-other","/dashboard/tasks/solver"));
console.log("PASS: four persisted role combinations, incomplete shared/solver fields, two landing actions, one contextual CTA, loading/error states and Studio active-path boundaries.");

// Exercise the real hook with a small effect scheduler and controllable API promises.
const slots=[],effects=[];let cursor=0,pendingEffects=[];
const fakeReact={...React,useState(initial){const i=cursor++;if(!slots[i])slots[i]={value:typeof initial==="function"?initial():initial};return [slots[i].value,value=>{slots[i].value=typeof value==="function"?value(slots[i].value):value;}];},useEffect(effect,deps){const i=cursor++;const old=effects[i];if(!old||deps.some((v,j)=>!Object.is(v,old.deps[j]))){old?.cleanup?.();effects[i]={deps};pendingEffects.push(()=>{effects[i].cleanup=effect();});}}};
const hookPath=path.join(web,"src/components/tasks/forge-navigation-state.tsx");delete require.cache[require.resolve(hookPath)];
Module._load=function(id,parent,isMain){if(id==="react"&&parent.filename===hookPath)return fakeReact;if(id.startsWith("@/"))return originalLoad.call(this,path.join(web,"src",id.slice(2)),parent,isMain);return originalLoad.call(this,id,parent,isMain);};
let useHook;try{useHook=require(hookPath).useForgeNavigationState;}finally{Module._load=originalLoad;}
const previousWindow=global.window;global.window=new EventTarget();
let requests=[];requestImpl=(url,init)=>new Promise((resolve,reject)=>requests.push({url,signal:init.signal,resolve,reject}));
const sessionA={email:"a@example.invalid",fullName:"Account A"},sessionB={email:"b@example.invalid",fullName:"Account B"};
const renderHook=(session,ready=true,enabled=true)=>{cursor=0;const value=useHook(session,ready,enabled);for(const effect of pendingEffects.splice(0))effect();return value;};
const tick=()=>new Promise(resolve=>setImmediate(resolve));
async function lifecycle(){
 try{
  assert.equal(renderHook(null,false).state.status,"loading");await tick();assert.equal(requests.length,0);
  assert.deepEqual(renderHook(null).state,{status:"ready",publisher:false,solver:false});await tick();assert.equal(requests.length,0);
  assert.equal(renderHook(sessionA).state.status,"loading");await tick();assert.equal(requests.length,1);requests[0].resolve(profile(true,false));await tick();assert.equal(renderHook(sessionA).state.publisher,true);
  global.window.dispatchEvent(new Event(service.forgeProfileChanged));assert.equal(renderHook(sessionA).state.status,"loading");requests[1].resolve(profile(true,true));await tick();assert.equal(renderHook(sessionA).state.solver,true);
  global.window.dispatchEvent(new Event("focus"));const stale=requests[2];assert.equal(renderHook(sessionB).state.status,"loading");await tick();assert.ok(stale.signal.aborted);stale.resolve(profile(true,true));requests[3].resolve(profile(false,true));await tick();assert.deepEqual(renderHook(sessionB).state,{status:"ready",publisher:false,solver:true});
  assert.deepEqual(renderHook(null).state,{status:"ready",publisher:false,solver:false});assert.equal(renderHook({...sessionB}).state.status,"loading");await tick();requests.at(-1).reject(Error("Service unavailable"));await tick();const relogin=slots[0].value.session;assert.equal(renderHook(relogin).state.status,"error");
  const errorState=renderHook(relogin);errorState.retry();assert.equal(renderHook(relogin).state.status,"error");await tick();assert.equal(renderHook(relogin).state.status,"loading");requests.at(-1).resolve(profile(false,false));await tick();assert.deepEqual(renderHook(relogin).state,{status:"ready",publisher:false,solver:false});
  const before=requests.length;renderHook(sessionA,true,false);await tick();assert.equal(requests.length,before);
  // Save invalidates only after a successful backend response, never optimistically.
  let changes=0;global.window.addEventListener(service.forgeProfileChanged,()=>changes++);requestImpl=async()=>({complete:true});await service.saveForgeProfile("publisher",{});assert.equal(changes,1);requestImpl=async()=>{throw Error("Rejected");};await assert.rejects(service.saveForgeProfile("solver",{}));assert.equal(changes,1);
  console.log("PASS: guest/no-fetch, backend loading, onboarding refresh, focus refresh, account switch with stale-response cancellation, logout/relogin, errors/retry, non-FORGE isolation and successful-save-only invalidation. Controlled lifecycle tests, not authenticated browser acceptance.");
 }finally{for(const effect of effects)effect?.cleanup?.();global.window=previousWindow;}
}
lifecycle().catch(error=>{console.error(error);process.exitCode=1;});
