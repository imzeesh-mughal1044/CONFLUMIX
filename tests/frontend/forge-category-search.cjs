// Controlled component/event checks plus read-only live category inventory.
const assert = require('node:assert/strict'), fs = require('node:fs'), path = require('node:path'), Module = require('node:module');
const web = path.resolve(__dirname, '../../apps/web'), installed = Module.createRequire(path.join(web, 'package.json'));
const ts = installed('typescript'), React = installed('react'), {renderToStaticMarkup} = installed('react-dom/server');
const originalLoad = Module._load;
Module._load = function(id, parent, main) {
  if (id.startsWith('@/')) return originalLoad.call(this, path.join(web, 'src', id.slice(2)), parent, main);
  return originalLoad.call(this, id, parent, main);
};
for (const ext of ['.ts', '.tsx']) require.extensions[ext] = (module, file) => module._compile(ts.transpileModule(fs.readFileSync(file, 'utf8'), {compilerOptions: {module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022, jsx: ts.JsxEmit.ReactJSX}}).outputText, file);
const {matchesForgeReference,forgeCategoryGroups,forgeCategoryChildren,forgeCategoryParentId} = require(path.join(web, 'src/lib/forge-category-search.ts'));
const {TaskCategoryPicker,CategoryDropdown} = require(path.join(web, 'src/components/tasks/task-category-picker.tsx'));
const {taskAuthoringCategories} = require(path.join(web, 'src/data/task-authoring.ts'));
function nodes(element) {
  if (!element || typeof element !== 'object') return [];
  return [element, ...React.Children.toArray(element.props?.children).flatMap(nodes)];
}
async function run() {
  const response = await fetch('http://localhost:5000/api/tasks/categories');
  assert.equal(response.status, 200);
  const options = await response.json(); assert.ok(Array.isArray(options));
  assert.equal(new Set(options.map(v=>v.id)).size, options.length);
  assert.equal(new Set(options.map(v=>v.slug)).size, options.length);
  for (const category of taskAuthoringCategories) assert.ok(options.some(v=>v.slug===category.id), `Missing approved category ${category.id}`);
  const software = options.find(v=>v.slug==='software-development'); assert.ok(software);
  for (const query of ['Software Development', ' SOFTWARE DEVELOPMENT ', 'soft dev', 'software   development', 'Software & Development', 'development software']) assert.ok(matchesForgeReference(software, query, options), query);
  assert.ok(options.filter(v=>matchesForgeReference(v, 'Data Analytics', options)).some(v=>v.slug==='data-cleaning'));
  assert.equal(options.filter(v=>matchesForgeReference(v, '', options)).length, options.length);
  assert.equal(options.filter(v=>matchesForgeReference(v, 'zzzz-no-category', options)).length, 0);
  assert.equal(matchesForgeReference({id:'cpp',slug:'cpp',name:'C++'},'C#',[]),false);
  assert.equal(matchesForgeReference({id:'csharp',slug:'csharp',name:'C#'},'C++',[]),false);
  const fixture = {id:'fixture',slug:'approved-extra',name:'Backend supplied choice',parentId:software.parentId};
  assert.ok(matchesForgeReference(fixture,'supplied',[...options,fixture]));
  const groups=forgeCategoryGroups(options), children=groups.flatMap(group=>forgeCategoryChildren(options,group.id));
  assert.equal(groups.length,6); assert.equal(children.length,40);
  const standalone=options.filter(option=>!option.parentId&&!groups.includes(option)); assert.equal(standalone.length,4);
  assert.deepEqual(children.map(v=>v.slug).sort(),taskAuthoringCategories.map(v=>v.id).sort());
  const softwareGroup=forgeCategoryParentId(options,software.slug), anotherGroup=groups.find(v=>v.id!==softwareGroup).id;
  for(const option of children) assert.equal(forgeCategoryParentId(options,option.slug),option.parentId);
  let selected='', search='', retries=0, selectedGroup='';
  const props={options,value:'software-development',groupId:softwareGroup,onGroupChange:v=>selectedGroup=v,search:'',onSearch:v=>search=v,onChange:v=>selected=v,loading:false,error:'',onRetry:()=>retries++};
  const savedRef=React.useRef, savedState=React.useState;
  React.useRef=()=>({current:{focus(){}}}); React.useState=()=>['',()=>{}];
  function expand(element) {
    if(!element||typeof element!=='object')return element;
    if(typeof element.type==='function')return expand(element.type(element.props));
    return React.cloneElement(element,{},...React.Children.toArray(element.props?.children).map(expand));
  }
  try {
    const render=(overrides={})=>expand(TaskCategoryPicker({...props,...overrides}));
    let all=nodes(render()), selects=all.filter(v=>v.type==='select');
    assert.equal(selects.length,2); assert.equal(selects[0].props.value,softwareGroup); assert.equal(selects[1].props.value,software.slug);
    assert.equal(nodes(selects[0]).filter(v=>v.type==='option').length,7);
    assert.equal(nodes(selects[1]).filter(v=>v.type==='option').length,13);
    assert.equal(selects[1].props.disabled,false);
    selects[1].props.onChange({target:{value:software.slug}}); assert.equal(selected,software.slug);
    selects[0].props.onChange({target:{value:anotherGroup}}); assert.equal(selectedGroup,anotherGroup);
    assert.equal(all.filter(v=>v.type==='input').length,0); // One visible native dropdown per label.
    assert.ok(nodes(render({groupId:'',value:''})).filter(v=>v.type==='select')[1].props.disabled);
    const other=nodes(render({groupId:anotherGroup,value:''})).filter(v=>v.type==='select')[1];
    assert.ok(!nodes(other).some(v=>v.type==='option'&&v.props.value===software.slug));
    assert.ok(renderToStaticMarkup(render({loading:true})).includes('Loading task categories'));
    assert.ok(nodes(render({loading:true})).filter(v=>v.type==='select').every(v=>v.props.disabled));
    const errorTree=render({error:'API unavailable'}); assert.ok(renderToStaticMarkup(errorTree).includes('role="alert"'));
    nodes(errorTree).find(v=>v.type==='button').props.onClick();assert.equal(retries,1);
    assert.ok(renderToStaticMarkup(render({options:[],value:'',groupId:''})).includes('No category groups'));
    assert.ok(renderToStaticMarkup(render({value:standalone[0].slug,groupId:''})).includes(standalone[0].name));
    assert.equal(nodes(render({search:''})).filter(v=>v.type==='select')[1].props.value,software.slug);
    for(const group of groups){
      const tree=expand(CategoryDropdown({id:'test',label:'Category',options:groups,references:options,value:group.id,query:group.name.toUpperCase(),onQuery:()=>{},onChange:()=>{},disabled:false,placeholder:'Choose'}));
      assert.ok(nodes(tree).some(v=>v.type==='option'&&v.props.value===group.id));
    }
  }finally{React.useRef=savedRef;React.useState=savedState;}
  // Exercise the actual persisted-to-editor adapter without exporting application internals.
  const file=path.join(web,'src/components/tasks/task-authoring-form.tsx');
  const source=fs.readFileSync(file,'utf8')+'\nexport { initialFromPersisted };';
  const loader=new Module(file,module); loader.filename=file; loader.paths=Module._nodeModulePaths(path.dirname(file));
  const prior=Module._load;
  Module._load=function(id,parent,main){
    if(id==='next/link')return ()=>null;
    if(id==='next/navigation')return {useRouter:()=>({replace(){},push(){}}),useSearchParams:()=>({get:()=>null})};
    if(id.startsWith('@/')||id==='./task-card') {
      if(id==='@/lib/forge-skills')return require(path.join(web,'src/lib/forge-skills.ts'));
      if(id==='@/data/task-authoring')return {taskAuthoringCategories};
      if(id==='@/lib/forge-category-search')return {forgeCategoryParentId,matchesForgeReference,forgeCategoryGroups,forgeCategoryChildren};
      return {};
    }
    return prior.call(this,id,parent,main);
  };
  try {
    loader._compile(ts.transpileModule(source,{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,file);
    for(const category of [...options,fixture]) {
      const fields={'field-0':'Existing software type','field-1':'C#'};
      const restored=loader.exports.initialFromPersisted({title:'Saved task',description:'Saved description',categorySlug:category.slug,categoryName:category.name,skills:[],customSkills:['Publisher Custom Skill'],requirements:[],experienceLevel:'expert',deadline:'2027-01-01T00:00:00Z',duration:'1–3 days',budgetType:'fixed',budgetAmount:2000.25,categoryFields:fields});
      assert.equal(restored.categoryId,category.slug); assert.deepEqual(restored.categoryFields,fields); assert.deepEqual(restored.skills,['Publisher Custom Skill']);
    }
    // Invoke actual form callbacks with controlled React hooks; no auth or HTTP writes.
    const hooks={useState:React.useState,useRef:React.useRef,useEffect:React.useEffect,useMemo:React.useMemo};
    let hookStates=[],index=0,dialogs=0;
    React.useState=(initial)=>{const i=index++;if(!(i in hookStates))hookStates[i]=initial;return [hookStates[i],value=>{hookStates[i]=typeof value==='function'?value(hookStates[i]):value;}];};
    React.useRef=()=>({current:{showModal:()=>dialogs++,close(){}}});React.useEffect=()=>{};React.useMemo=fn=>fn();
    try{
      const make=(fields={})=>{
        hookStates=[];hookStates[0]={fullName:'Fixture',email:'fixture@example.invalid'};
        hookStates[1]=loader.exports.initialFromPersisted({title:'Saved task',description:'Saved',categorySlug:software.slug,skills:[],requirements:[],experienceLevel:'expert',deadline:'2027-01-01T00:00:00Z',duration:'1?3 days',budgetType:'fixed',budgetAmount:2000.25,categoryFields:fields});
        hookStates[3]=null;hookStates[5]=options;hookStates[6]=[];hookStates[8]=false;hookStates[17]=true;
      };
      const form=()=>{index=0;return loader.exports.TaskAuthoringForm({mode:'create'});};
      make();let picker=nodes(form()).find(v=>v.type===TaskCategoryPicker);
      assert.equal(picker.props.groupId,softwareGroup);assert.equal(picker.props.value,software.slug);
      picker.props.onGroupChange(anotherGroup);assert.equal(hookStates[1].categoryId,'');assert.equal(hookStates[1].categoryGroupId,anotherGroup);
      make({'field-0':'Preserve me'});picker=nodes(form()).find(v=>v.type===TaskCategoryPicker);picker.props.onGroupChange(anotherGroup);
      assert.equal(hookStates[1].categoryId,software.slug);assert.equal(hookStates[1].categoryFields['field-0'],'Preserve me');assert.equal(dialogs,1);
      let cancelled=form();const keep=nodes(cancelled).find(v=>v.type==='button'&&v.props.children==='Keep current category');keep.props.onClick();assert.equal(hookStates[1].categoryId,software.slug);assert.equal(hookStates[1].categoryFields['field-0'],'Preserve me');
      nodes(form()).find(v=>v.type===TaskCategoryPicker).props.onGroupChange(anotherGroup);
      let tree=form();const confirm=nodes(tree).find(v=>v.type==='button'&&v.props.children==='Change and clear details');assert.ok(confirm);
      confirm.props.onClick();assert.equal(hookStates[1].categoryId,'');assert.equal(hookStates[1].categoryGroupId,anotherGroup);assert.deepEqual(hookStates[1].categoryFields,{});
      // Solver grouping retains selections across different groups and preserves old standalone IDs.
      const profileFile=path.join(web,'src/components/tasks/forge-profile-page.tsx'),profileModule=new Module(profileFile,module);profileModule.filename=profileFile;profileModule.paths=loader.paths;
      profileModule._compile(ts.transpileModule(fs.readFileSync(profileFile,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,profileFile);
      hookStates=[{hasPhoto:false,email:'fixture@example.invalid'}, {}, options, [], [software.id,standalone[0].id], [], '',null,'',false,'',''];
      index=0;tree=profileModule.exports.ForgeProfilePage({role:'solver'});
      const legendNames=nodes(tree).filter(v=>v.type==='legend').map(v=>v.props.children);
      for(const group of groups)assert.ok(legendNames.includes(group.name));
      const target=forgeCategoryChildren(options,anotherGroup)[0];
      const label=nodes(tree).find(v=>v.type==='label'&&React.Children.toArray(v.props.children).includes(target.name));
      nodes(label).find(v=>v.type==='input').props.onChange({target:{checked:true}});
      assert.ok(hookStates[4].includes(software.id)&&hookStates[4].includes(target.id)&&hookStates[4].includes(standalone[0].id));
      hookStates[6]='no-matches';index=0;tree=profileModule.exports.ForgeProfilePage({role:'solver'});
      assert.ok(hookStates[4].includes(software.id)&&hookStates[4].includes(target.id));
    }finally{Object.assign(React,hooks);}
  }finally{Module._load=prior;}
  console.log(`PASS: ${options.length} live records = six groups + 40 children + four standalone; all authored field definitions mapped; dependent dropdowns/group reset/confirmation/Solver multi-selection; name/group/case/partial/whitespace matching, clear, controlled selection, single native dropdown per field, loading/empty/error/retry, and ${options.length+1} edit restorations. Controlled events; native OS popup and authenticated UI acceptance remain separate.`);
}
run().catch(error=>{console.error(error);process.exitCode=1;});
