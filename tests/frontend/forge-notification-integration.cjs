// Controlled shared-consumer regression. No real sessions, HTTP or stored history.
const assert=require("node:assert/strict"),path=require("node:path"),fs=require("node:fs"),Module=require("node:module");
const root=path.resolve(__dirname,"../.."),web=path.join(root,"apps/web"),installed=Module.createRequire(path.join(web,"package.json")),ts=installed("typescript"),React=installed("react"),{renderToStaticMarkup}=installed("react-dom/server");
for(const ext of [".ts",".tsx"])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,"utf8"),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:file}).outputText,file);
const handlers=new Map(),timers=new Map();let timerId=0,checks=0,calls=0,pending=[];
global.document={hidden:false,addEventListener:(name,fn)=>handlers.set(name,fn),removeEventListener:(name)=>handlers.delete(name)};
global.window={dispatchEvent:()=>{},setInterval:(fn)=>{timers.set(++timerId,fn);return timerId;},clearInterval:(id)=>timers.delete(id),addEventListener:(name,fn)=>handlers.set(name,fn),removeEventListener:(name)=>handlers.delete(name)};
const original=Module._load;let store;
Module._load=function(id,parent,isMain){
 if(id==="@/services/trove-commerce-api")return {getPersistedUnreadCount:()=>{calls++;return new Promise(resolve=>pending.push(resolve));},listPersistedNotifications:async()=>({items:[]})};
 return original.call(this,id,parent,isMain);
};
try{store=require(path.join(web,"src/services/notifications.ts"));}finally{Module._load=original;}
const check=(value)=>{assert.ok(value);checks++;};
const tick=()=>new Promise(resolve=>setImmediate(resolve));
(async()=>{
 const a=store.subscribeNotifications(()=>{}),b=store.subscribeNotifications(()=>{});
 check(timers.size===1);check(calls===0);
 store.setNotificationAccount("publisher@example.invalid");check(calls===1);
 void store.refreshNotifications();check(calls===1);
 store.setNotificationAccount("solver@example.invalid");check(store.notificationSnapshot().count===null);
 pending.shift()({unreadCount:77,unseenCount:77});await tick();check(store.notificationSnapshot().count===null);check(calls===2);
 pending.shift()({unreadCount:3,unseenCount:3});await tick();check(store.notificationSnapshot().count===3);
 document.hidden=true;await store.refreshNotifications();check(calls===2);
 document.hidden=false;const readRefresh=store.refreshNotifications();pending.shift()({unreadCount:0,unseenCount:0});await readRefresh;check(store.notificationSnapshot().count===0);
 store.setNotificationAccount(null);check(store.notificationSnapshot().count===null);check(store.notificationSnapshot().account===null);
 a();check(timers.size===1);b();check(timers.size===0);check(!handlers.has("focus"));

 const items=[{id:"fixture",title:"FORGE deliverable submitted",body:"Recorded workroom update",mode:"forge",readAt:null,href:"/dashboard/tasks/work/fixture"},{id:"unsafe",title:"Unsafe link",body:"Text only",mode:"forge",readAt:null,href:"javascript:alert(1)"}];
 const useState=React.useState;let state=0;
 React.useState=(initial)=>useState([true,"",false,0][state++]??initial);
 Module._load=function(id,parent,isMain){
  if(id==="next/navigation")return {useRouter:()=>({push(){}})};
  if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};
  if(id==="@/services/notifications")return {useNotificationSnapshot:()=>({account:"fixture",count:3,unseenCount:3,items:items.map(item=>({...item,createdAt:new Date().toISOString()})),error:null}),refreshNotifications:async()=>{}};
  if(id==="@/services/trove-commerce-api")return {listPersistedNotifications:async()=>({items}),markPersistedNotificationRead:async()=>{}};
  if(id.startsWith("@/"))return original.call(this,path.join(web,"src",id.slice(2)),parent,isMain);
  return original.call(this,id,parent,isMain);
 };
 try {
  const {NotificationBell}=require(path.join(web,"src/components/account/notification-bell.tsx"));
  const html=renderToStaticMarkup(React.createElement(NotificationBell,{expectedAccount:"fixture"}));
  for(const text of ["3 unseen notifications","Recent notifications","FORGE deliverable submitted","/account/notifications"])check(html.includes(text));
  check(!html.includes('href="javascript:'));
  const {safeNotificationHref}=require(path.join(web,"src/components/account/notification-bell.tsx"));
  check(safeNotificationHref(items[0].href)===items[0].href);check(safeNotificationHref(items[1].href)===null);
 }finally{Module._load=original;React.useState=useState;}
 console.log(`PASS: ${checks} shared notification store/bell assertions: one poller, no overlap, hidden pause, account-generation isolation, logout reset, unread refresh, persisted-item markup and contextual link safety. Controlled fixtures, not authenticated API/browser acceptance.`);
})().catch(error=>{console.error(error);process.exitCode=1;});
