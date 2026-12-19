// Real navigation component and eligibility policy; controlled state, no credentials or business writes.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),installed=Module.createRequire(path.join(web,'package.json'));
const ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup:render}=installed('react-dom/server');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{fileName:file,compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,file);
require.extensions['.css']=()=>{};
const original=Module._load;
Module._load=function(id,parent,main){if(id==='next/link')return {__esModule:true,default:({href,children,...props})=>React.createElement('a',{href,...props},children)};if(id.startsWith('@/'))id=path.join(web,'src',id.slice(2));return original.call(this,id,parent,main)};
const nav=require(path.join(web,'src/services/shared-navigation.ts')),{AccountNavigation,workspaceActive}=require(path.join(web,'src/components/account/account-navigation.tsx'));
let count=0;function check(value,label){assert.ok(value,label);count++}
assert.deepEqual(nav.personalLinks.map(x=>x[0]),['Personal Dashboard','My Profile','My Activity','Orders & Transactions','Reviews & Feedback','Saved Items','Exchange Activity','Notifications','My Insights','Account Settings']);count++;
check(nav.personalLinks.every(([,href])=>!href.includes('/reuse')),'Universal links are marketplace-neutral');
for(let mask=0;mask<32;mask++){
 const links=nav.eligibleWorkspaceLinks({sellerModes:[...(mask&1?['trove']:[]),...(mask&2?['reuse']:[])],publisher:!!(mask&4),solver:!!(mask&8),organization:!!(mask&16)});
 check(links.length===mask.toString(2).replaceAll('0','').length,`Exact eligibility for role combination ${mask}`);
 const html=render(React.createElement(AccountNavigation,{pathname:'/dashboard',fragment:'',workspaces:{links,loading:false,error:false,retry(){}},onNavigate(){}}));
 check(html.includes('Personal Account')&&html.includes('Your Workspaces'),`Section hierarchy ${mask}`);
 for(const [,href]of [...nav.personalLinks,...links,...nav.accountExploreLinks])check(html.includes(`href="${href.replaceAll('&','&amp;')}"`),`Destination preserved ${href}`);
}
for(const [,href]of [...nav.personalLinks,...Object.values(nav.marketplaceLinks).flat(),...nav.eligibleWorkspaceLinks({sellerModes:['trove','reuse'],publisher:true,solver:true,organization:true})]){
 check(fs.existsSync(path.join(web,'src/app',href.split(/[?#]/)[0],'page.tsx')),`Existing route ${href}`);
}
check(nav.marketplaceLinks.RELAY.some(([,href])=>href==='/account/reuse/incoming-offers'),'Incoming offers remain in RELAY');
check(nav.navigationActive('/account/orders','/account/orders#account-insights',nav.personalLinks,'#account-insights'),'Personal insights anchor active');
check(!nav.navigationActive('/account/orders','/account/orders',nav.personalLinks,'#account-insights'),'Only one active account destination');
check(!nav.navigationActive('/dashboard/tasks/publisher','/dashboard',nav.personalLinks),'Personal dashboard not highlighted as a workspace parent');
check(!workspaceActive('/dashboard/reused','/dashboard/reuse'),'Workspace route prefixes remain isolated');
check(fs.readFileSync(path.join(web,'src/components/account/account-analytics.tsx'),'utf8').includes('id="account-insights"'),'Personal analytics anchor exists');
const failure=render(React.createElement(AccountNavigation,{pathname:'/dashboard',fragment:'',workspaces:{links:[],loading:false,error:true,retry(){}},onNavigate(){}}));
check(failure.includes('Retry workspace access')&&!failure.includes('No activated workspaces'),'Eligibility failure is not no-role state');
console.log(`PASS ${count} account-navigation role/destination/markup/anchor checks. No authenticated acceptance claimed.`);
