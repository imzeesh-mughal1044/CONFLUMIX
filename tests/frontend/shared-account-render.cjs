// Controlled React render coverage, not authenticated browser or persistence acceptance.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const {createRequire}=Module,root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),installed=createRequire(path.join(web,'package.json'));
const ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup:render}=installed('react-dom/server');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{fileName:file,compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,file);
require.extensions['.css']=()=>{};
let state='ready',params=new URLSearchParams(),section='activity';
const summary={financial:[{currency:'PKR',transactionCount:2,purchaseValue:100.25,completedSalesValue:0,agreedCompensation:50,confirmedOutgoing:100.25,recordedIncoming:0,recordedRefunds:10.10,pendingOutgoing:50,sandboxConfirmed:100.25,offlineIncoming:0}],recent:[],participation:[{mode:'trove',count:2}],reviews:{received:1,submitted:2,pending:1},roles:{publisher:false,solver:false,organization:false},sellerAccess:{hasSellerWorkspace:false,primaryMode:null},coverage:{monetaryHaven:false,solverPayouts:false}};
const rows={activity:{id:'event',mode:'trove',kind:'order_placed',title:'Controlled order',detail:'Recorded purchase',occurred_at:'2026-12-18T05:00:00Z',status:'completed',href:'/account/orders/test'},transactions:{id:'order',mode:'forge',reference:'CONTROLLED',title:'Controlled task',direction:'outgoing',kind:'task_payment',amount:50.25,currency:'PKR',payment_status:'sandbox_confirmed',status:'sandbox_confirmed',payment_method:'safepay_sandbox',business_status:'completed',occurred_at:'2026-12-18T05:00:00Z',payment_at:'2026-12-18T06:00:00Z',href:'/dashboard/tasks/work/test',refunded:0,sandbox:true,compensation_only:false},reviews:{id:'feedback',mode:'forge',title:'Controlled task',author:'Participant',rating:null,comment:null,status:'eligible',occurred_at:null,direction:'pending',href:'/dashboard/tasks/work/test',required:true}};
const originalLoad=Module._load;
Module._load=function(id,parent,main){
 if(id==='next/link')return {__esModule:true,default:({href,children,...props})=>React.createElement('a',{href,...props},children)};
 if(id==='next/navigation')return {useRouter:()=>({replace(){}}),useSearchParams:()=>params};
 if(id.includes('public-shell'))return {PublicShell:({children})=>React.createElement('div',{'data-controlled-shell':true},children)};
 if(id.includes('use-account-data'))return {useAccountData:(url)=>url.endsWith('/summary')?{data:summary,loading:false,error:'',retry(){}}:{data:state==='ready'?{items:[rows[section]],total:1,page:1,pageSize:20}:state==='empty'?{items:[],total:0,page:1,pageSize:20}:null,loading:state==='loading',error:state==='failure'?'Controlled service failure':'',retry(){}}};
 if(id==='./account-analytics')return {AccountAnalytics:()=>React.createElement('div',null,'Controlled analytics boundary')};
 if(id.startsWith('@/'))id=path.join(web,'src',id.slice(2));
 return originalLoad.call(this,id,parent,main);
};
const {AccountHistoryPage}=require(path.join(web,'src/components/account/account-history-page.tsx'));
const {AccountFinancialSummary}=require(path.join(web,'src/components/account/account-financial-summary.tsx'));
fs.mkdirSync(path.join(root,'tmp/shared-testing/render'),{recursive:true});let count=0;
for(section of ['activity','transactions','reviews'])for(state of ['ready','empty','loading','failure']){
 params=new URLSearchParams(section==='reviews'?'tab=pending':'');const html=render(React.createElement(AccountHistoryPage,{section}));
 if(state==='failure'){assert.match(html,/History unavailable/);assert.doesNotMatch(html,/No records match/)}
 if(state==='loading')assert.match(html,/Loading recorded history/);
 if(state==='empty')assert.match(html,/No records match/);
 if(state==='ready'&&section==='transactions'){assert.match(html,/50\.25/);assert.match(html,/Sandbox test transaction/);assert.match(html,/not evidence of bank deposits/)}
 if(state==='ready'&&section==='reviews'){assert.match(html,/Publisher rating required/);assert.doesNotMatch(html,/0 \/ 5/)}
 fs.writeFileSync(path.join(root,`tmp/shared-testing/render/${section}-${state}.html`),html);count++;
}
const empty=render(React.createElement(AccountFinancialSummary,{data:{...summary,financial:[]}}));assert.match(empty,/No recorded financial history/);assert.doesNotMatch(empty,/PKR/);count++;
console.log(`PASS ${count} controlled account render cases: ready/empty/loading/failure, cent precision, Sandbox and pending-feedback semantics. No authenticated acceptance claimed.`);
