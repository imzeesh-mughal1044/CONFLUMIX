const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const ts = require('../../apps/web/node_modules/typescript');
const root = path.resolve(__dirname, '../../apps/web/src');
function load(file, extra={}) {
 const module={exports:{}};
 const js=ts.transpileModule(fs.readFileSync(path.join(root,file),'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText;
 vm.runInNewContext(js,{module,exports:module.exports,require:extra.require||require,console,Set,Promise,JSON,Error,queueMicrotask,...extra});return module.exports;
}
const nav=load('services/shared-navigation.ts');
for(const [name,expected] of [['/dashboard/seller-center/reuse/categories','RELAY'],['/account/reuse/listings/new','RELAY'],['/dashboard/tasks/work/id','FORGE'],['/stores/id','TROVE'],['/reused',null]])assert.equal(nav.marketplaceForPath(name),expected);
for(const links of [...Object.values(nav.marketplaceLinks),nav.personalLinks])for(const [,href] of links){const pathname=href.split(/[?#]/)[0];assert.ok(fs.existsSync(path.join(root,'app',pathname,'page.tsx')),href);}
assert.ok(!nav.navigationActive('/account/reuse/listings/new','/account/reuse/listings',nav.marketplaceLinks.RELAY));
assert.ok(nav.navigationActive('/account/reuse/listings/id/edit','/account/reuse/listings',nav.marketplaceLinks.RELAY));
const window=new EventTarget();window.setInterval=()=>1;window.clearInterval=()=>{};
const document=new EventTarget();document.hidden=false;
let counts=[],lists=[],broadcasts=0;
class BroadcastChannel { constructor(){this.onmessage=null;} postMessage(){broadcasts++;} close(){} }
const api={getPersistedUnreadCount:()=>new Promise((resolve,reject)=>counts.push({resolve,reject})),listPersistedNotifications:()=>new Promise((resolve,reject)=>lists.push({resolve,reject}))};
const store=load('services/notifications.ts',{window,document,Event,BroadcastChannel,require:id=>id==='react'?{useSyncExternalStore:()=>{}}:api});
const tick=()=>new Promise(resolve=>setImmediate(resolve));
const resolve=(i,n,items=[])=>{counts[i].resolve({unreadCount:n,unseenCount:n});lists[i].resolve({items});};
(async()=>{
 const unsubscribe=store.subscribeNotifications(()=>{});
 store.setNotificationAccount('a@example.invalid');assert.equal(counts.length,1);
 store.setNotificationAccount('b@example.invalid');assert.equal(store.notificationSnapshot().count,null);
 resolve(0,9,[{id:'private-a'}]);await tick();assert.equal(counts.length,2);assert.equal(store.notificationSnapshot().items.length,0);
 resolve(1,2,[{id:'b'}]);await tick();assert.equal(store.notificationSnapshot().unseenCount,2);
 const update=store.notificationStateChanged();assert.equal(broadcasts,1);counts[2].reject(Error('offline'));lists[2].resolve({items:[]});await update;
 assert.equal(store.notificationSnapshot().unseenCount,2);assert.equal(store.notificationSnapshot().error,'offline');
 document.hidden=true;await store.refreshNotifications();assert.equal(counts.length,3);
 document.hidden=false;const first=store.refreshNotifications();const second=store.refreshNotifications();assert.equal(counts.length,4);resolve(3,0);await tick();assert.equal(counts.length,5);resolve(4,0);await Promise.all([first,second]);assert.equal(store.notificationSnapshot().unseenCount,0);
 store.setNotificationAccount(null);assert.equal(store.notificationSnapshot().items.length,0);assert.equal(store.notificationSnapshot().count,null);
 unsubscribe();console.log('PASS navigation destinations, segment boundaries, account isolation, stale response rejection, coalesced refresh, failed refresh preservation, hidden tab pause, broadcast invalidation and logout clearing');
})().catch(error=>{console.error(error);process.exitCode=1;});
