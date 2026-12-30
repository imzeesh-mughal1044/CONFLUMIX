// Studio presentation regression checks; no authentication, API calls or database writes.
const assert=require("node:assert/strict"),path=require("node:path"),fs=require("node:fs"),Module=require("node:module");
const {createRequire}=Module,root=path.resolve(__dirname,"../.."),web=path.join(root,"apps/web"),installed=createRequire(path.join(web,"package.json"));
const ts=installed("typescript"),React=installed("react"),{renderToStaticMarkup}=installed("react-dom/server"),postcss=installed("postcss");
for(const ext of [".ts",".tsx"])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,"utf8"),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:file}).outputText,file);
require.extensions[".css"]=()=>{};
const original=Module._load;let filesState=0;
Module._load=function(id,parent,isMain){
 if(id==="next/navigation")return {usePathname:()=>"/dashboard/tasks/posted",useSearchParams:()=>new URLSearchParams(),useRouter:()=>({replace(){},push(){}})};
 if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};
 if(id==="@/components/public/public-shell")return {PublicShell:({children})=>React.createElement(React.Fragment,null,children)};
 if(id==="@/lib/auth")return {};
 if(id==="@/services/task-execution-api")return {};
 if(id==="react"&&parent.filename.endsWith("task-execution-files.tsx"))return {...React,useState:initial=>React.useState(filesState++===0?[{id:"file",name:"Result.pdf",byteSize:1024,canSubmit:true,canRemove:false}]:filesState===3?false:initial)};
 if(id.startsWith("@/"))return original.call(this,path.join(web,"src",id.slice(2)),parent,isMain);
 return original.call(this,id,parent,isMain);
};
let PostedTasksPage,MyProposalsPage,TaskExecutionFiles;
try{
 ({PostedTasksPage}=require(path.join(web,"src/components/tasks/posted-tasks-page.tsx")));
 ({MyProposalsPage}=require(path.join(web,"src/components/tasks/my-proposals-page.tsx")));
 ({TaskExecutionFiles}=require(path.join(web,"src/components/tasks/task-execution-files.tsx")));
}finally{Module._load=original;}
const render=(type,props={})=>renderToStaticMarkup(React.createElement(type,props));
const publisher=render(PostedTasksPage),solver=render(MyProposalsPage);
assert.ok(publisher.includes('<h1>Manage Tasks</h1>')&&publisher.includes('>Publisher Studio</p>'));
assert.ok(solver.includes('<h1>My Proposals</h1>')&&solver.includes('>Solver Studio</p>'));
for(const html of [publisher,solver])assert.ok(!html.includes('task-dashboard-nav')&&!html.includes('Personal dashboard'));
for(const file of ["posted-tasks-page","my-proposals-page","proposal-review-page","task-workroom-page"]){const source=fs.readFileSync(path.join(web,`src/components/tasks/${file}.tsx`),"utf8");assert.ok(!source.includes("TaskDashboardNav"),file);}
filesState=0;const controls=render(TaskExecutionFiles,{taskId:"fixture",editable:true,onSelection(){}});
assert.ok(controls.includes('class="execution-files__selection"')&&controls.includes('type="checkbox"')&&controls.includes('Include with deliverable'));
assert.ok(controls.includes('class="execution-files__upload"')&&controls.includes('type="file"')&&controls.includes('accept="image/png,image/jpeg,image/webp,application/pdf"'));
assert.ok(controls.includes('Download Result.pdf'));
const css=postcss.parse(fs.readFileSync(path.join(web,"src/app/forge.css"),"utf8"));
let checkbox=false,file=false,touch=false,formRule=false;
css.walkRules(rule=>{const declarations=Object.fromEntries((rule.nodes??[]).filter(x=>x.type==="decl").map(x=>[x.prop,x.value]));
 if(rule.selector.includes('.submission-form input')){assert.ok(!rule.selector.split(',').map(s=>s.trim()).includes('.submission-form input'));formRule=true;}
 if(rule.selector==='.execution-files input[type="checkbox"]'){assert.equal(declarations.width,"18px");assert.equal(declarations['min-height'],"18px");checkbox=true;}
 if(rule.selector==='.execution-files input[type="file"]'){assert.equal(declarations['min-width'],"0");assert.equal(declarations['max-width'],"100%");assert.equal(declarations['min-height'],"0");file=true;}
 if(rule.selector==='.execution-files__selection'){assert.equal(declarations.display,"inline-flex");assert.equal(declarations['min-height'],"44px");touch=true;}
});assert.ok(checkbox&&file&&touch&&formRule);
const shell=fs.readFileSync(path.join(web,"src/components/public/public-shell.tsx"),"utf8");
// PublicShell now serves both existing platform logos unoptimized in every mode.
// Keep checking both direct image declarations rather than the obsolete conditional.
assert.equal((shell.match(/<Image unoptimized src="\/CONFLUMIX_nav\.png"/g)||[]).length,2);
const {getImageProps}=installed("next/image");const image=getImageProps({src:"/CONFLUMIX_nav.png",alt:"CONFLUMIX",width:990,height:185,unoptimized:true}).props;
assert.equal(image.src,"/CONFLUMIX_nav.png");assert.equal(image.srcSet,undefined);
console.log("PASS: Studio headings, four redundant-row removals, preserved file controls/download markup, scoped checkbox/upload CSS and actual Next Image direct-logo props. Markup/CSS checks, not signed-in browser viewport acceptance.");
