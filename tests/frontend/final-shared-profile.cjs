// Exercise the real public reader: canonical hierarchy, legacy fallback and cancellation.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const web=path.resolve(__dirname,'../../apps/web'),installed=Module.createRequire(path.join(web,'package.json')),ts=installed('typescript');
const filename=path.join(web,'src/services/account-profile.ts');
let profile={accountId:'public-user',displayName:'Public name',locality:'Legacy locality',locationId:'geo-id'},location={breadcrumb:[{name:'Pakistan'},{name:'Punjab'},{name:'Lahore'}]},failure=null,requested=0;
const original=Module._load;
Module._load=function(id,parent,main){
 if(parent?.filename===filename&&id==='./account-api')return{accountRequest:async()=>profile};
 if(parent?.filename===filename&&id==='./locations')return{locationCaption:value=>value.breadcrumb.map(x=>x.name).join(' / '),locationRequest:async()=>{requested++;if(failure)throw failure;return location}};
 return original.call(this,id,parent,main);
};
const compiled=new Module(filename,module);compiled.filename=filename;compiled.paths=Module._nodeModulePaths(path.dirname(filename));compiled._compile(ts.transpileModule(fs.readFileSync(filename,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022}}).outputText,filename);
const {getPublicUserProfile}=compiled.exports;
(async()=>{
 const result=await getPublicUserProfile('public-user');assert.equal(result.locality,'Pakistan / Punjab / Lahore');assert.equal(profile.locality,'Legacy locality');
 profile={...profile,locationId:null};assert.equal((await getPublicUserProfile('public-user')).locality,'Legacy locality');assert.equal(requested,1);
 profile={...profile,locationId:'geo-id'};failure=Error('Catalogue unavailable');assert.equal((await getPublicUserProfile('public-user')).locality,'Legacy locality');
 const controller=new AbortController();controller.abort();await assert.rejects(getPublicUserProfile('public-user',controller.signal),/Catalogue unavailable/);
 failure=null;location={breadcrumb:[]};assert.equal((await getPublicUserProfile('public-user')).locality,'Legacy locality');
 console.log('PASS 7 public-profile hierarchy/legacy/failure/cancellation assertions; controlled public data only.');
})().catch(error=>{console.error(error);process.exitCode=1;}).finally(()=>{Module._load=original;});
