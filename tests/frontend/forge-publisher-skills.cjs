const assert=require('node:assert/strict'),path=require('node:path'),fs=require('node:fs'),Module=require('node:module');
const web=path.resolve(__dirname,'../../apps/web'),installed=Module.createRequire(path.join(web,'package.json'));
const ts=installed('typescript'),React=installed('react');
const load=Module._load;Module._load=function(id,parent,main){return load.call(this,id.startsWith('@/')?path.join(web,'src',id.slice(2)):id,parent,main);};
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(m,f)=>m._compile(ts.transpileModule(fs.readFileSync(f,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,f);
const {TaskSkillEntry}=require(path.join(web,'src/components/tasks/task-skill-entry.tsx'));
const {normalizeForgeSkill,partitionForgeSkills,forgeSkillSuggestions}=require(path.join(web,'src/lib/forge-skills.ts'));
function nodes(e){return !e||typeof e!=='object'?[]:[e,...React.Children.toArray(e.props?.children).flatMap(nodes)];}
(async()=>{
 const [categories,skills]=await Promise.all(['categories','skills'].map(async p=>{const r=await fetch('http://localhost:5000/api/tasks/'+p);assert.equal(r.status,200);return r.json();}));
 assert.equal(normalizeForgeSkill('  Data\t  Craft  '),'data craft');assert.notEqual(normalizeForgeSkill('C#'),normalizeForgeSkill('C++'));
 for(const category of categories){const suggestions=forgeSkillSuggestions(category.slug,categories,skills);for(const skill of suggestions)assert.ok(skill.groupName);}
 assert.deepEqual(forgeSkillSuggestions('software-development',categories,skills),[]);
 assert.ok(forgeSkillSuggestions('research',categories,skills).some(s=>s.name==='Research'));
 let state=['',''],index=0,value=[],suggestions=[],prevented=0;const old=React.useState;
 React.useState=init=>{const i=index++;if(!(i in state))state[i]=init;return[state[i],next=>state[i]=next];};
 const render=()=>{index=0;return TaskSkillEntry({value,onChange:v=>value=v,suggestions});};
 const input=()=>nodes(render()).find(v=>v.type==='input');
 const add=()=>nodes(render()).find(v=>v.type==='button'&&v.props.children==='Add Skill').props.onClick();
 const type=text=>input().props.onChange({target:{value:text}});
 try{
  assert.equal(input().props['aria-invalid'],false);assert.ok(!render().props.className.includes('has-error'));
  type('   ');add();assert.deepEqual(value,[]);assert.equal(input().props['aria-invalid'],true);
  type('  Data\tCraft  ');input().props.onKeyDown({key:'Enter',nativeEvent:{isComposing:false},preventDefault:()=>prevented++});assert.deepEqual(value,['Data Craft']);assert.equal(prevented,1);assert.equal(input().props.value,'');
  type('DATA CRAFT');add();assert.equal(value.length,1);
  type('C#');add();type('C++');add();assert.equal(value.length,3);
  suggestions=[skills[0]];const saved=[...value];render();assert.deepEqual(value,saved);
  const suggestion=nodes(render()).find(v=>v.type==='button'&&v.props.children===skills[0].name);suggestion.props.onClick();assert.equal(value.length,4);
  assert.ok(nodes(render()).find(v=>v.type==='button'&&v.props.children===skills[0].name).props.disabled);
  nodes(render()).find(v=>v.type==='button'&&v.props['aria-label']==='Remove C#').props.onClick();assert.ok(!value.includes('C#')&&value.includes('C++'));
  const partition=partitionForgeSkills([' DATA  CLEANING ','Unlisted Tool','C++'],skills);assert.equal(partition.skillIds.length,1);assert.deepEqual(partition.customSkills,['Unlisted Tool','C++']);
  type('Composing');input().props.onKeyDown({key:'Enter',nativeEvent:{isComposing:true},preventDefault:()=>assert.fail('IME interrupted')});assert.ok(!value.includes('Composing'));
  value=Array.from({length:12},(_,i)=>'Skill '+i);type('Thirteenth');add();assert.equal(value.length,12);
 }finally{React.useState=old;}
 console.log('PASS: Publisher free text/Add/Enter/IME, trim/case/space dedupe, C#/C++, chips/removal, optional verified suggestions, category-change preservation, reference/custom partition, 12-skill bound and pristine validation. Live reference reads; no Solver or task writes.');
})().catch(e=>{console.error(e);process.exitCode=1;});
