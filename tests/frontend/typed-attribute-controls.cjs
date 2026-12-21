// Controlled component/serialization assertions. Not authenticated persistence evidence.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),Module=require('node:module');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),installed=Module.createRequire(path.join(web,'package.json'));
const ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup:render}=installed('react-dom/server');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{fileName:file,compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,file);
require.extensions['.css']=()=>{};const originalLoad=Module._load;Module._load=function(id,parent,main){if(id.startsWith('@/'))id=path.join(web,'src',id.slice(2));return originalLoad.call(this,id,parent,main)};
const {attributePayload,attributeCaption,attributeInputValue,attributeSpec,importedAttributeValue}=require(path.join(web,'src/services/attribute-contract.ts'));
const {DynamicAttributeField}=require(path.join(web,'src/components/system/dynamic-attribute-fields.tsx'));
const {localAttributeDateTime,utcAttributeDateTime}=require(path.join(web,'src/lib/attribute-date-time.ts'));
let checks=0;function check(fn){fn();checks++}
const numeric={id:'count',label:'Precise decimal',type:'decimal'};
check(()=>assert.equal(attributePayload(numeric,'999999999999.1234567890123456'),'999999999999.1234567890123456'));
check(()=>assert.throws(()=>attributePayload(numeric,'NaN')));
check(()=>assert.throws(()=>attributePayload(numeric,'1e300')));
check(()=>assert.equal(attributeInputValue({type:'boolean'},false),false));
check(()=>assert.equal(attributeCaption(false),'false'));
check(()=>assert.equal(attributeInputValue({type:'measurement'},'16 GB'),null));
check(()=>assert.deepEqual(attributePayload({type:'measurement',label:'Mass'},{value:'0.000000000000001',unit:'kg'}),{value:'0.000000000000001',unit:'kg'}));
check(()=>assert.throws(()=>attributePayload({type:'measurement',label:'Mass'},{value:'',unit:'kg'})));
check(()=>assert.equal(localAttributeDateTime(utcAttributeDateTime('2026-12-21T15:45')),'2026-12-21T15:45'));
check(()=>assert.equal(utcAttributeDateTime(''),''));
check(()=>assert.equal(attributeSpec({id:'x',label:'Unknown contract',dataType:'text',isRequired:false,allowedValues:null,unit:null,validation:{typed:{version:99,type:'measurement'}}}).readOnly,true));
const cases=[
 [{id:'boolean',label:'Working',type:'boolean'},false,/value="false" selected=""/],
 [{id:'range',label:'Required length range',type:'range',units:['cm','m']},{min:'1',max:'20',unit:'cm'},/Minimum/],
 [{id:'dimensions',label:'Package dimensions',type:'dimensions',units:['cm']},{length:'10',width:'20',height:'30',unit:'cm'},/Height/],
 [{id:'multi',label:'Features',type:'multi',options:['Wi-Fi','Bluetooth']},['Wi-Fi'],/checked=""/],
 [{id:'datetime',label:'Availability time',type:'datetime'},'2026-12-21T10:00:00Z',/datetime-local/],
];
for(const[definition,value,expected]of cases){const html=render(React.createElement(DynamicAttributeField,{definition,value,onChange(){}}));check(()=>assert.match(html,expected));check(()=>assert.match(html,/aria-describedby=/));}
const legacy=render(React.createElement(DynamicAttributeField,{definition:{id:'ram',label:'RAM',type:'measurement',units:['GB']},value:null,legacy:'16GB originally entered',onChange(){}}));
check(()=>assert.match(legacy,/16GB originally entered/));check(()=>assert.match(legacy,/Enter structured value/));
const mass={id:'mass',label:'Mass',dataType:'text',unit:null,isRequired:false,allowedValues:null,validation:{typed:{version:1,type:'measurement',units:['kg']}}};
check(()=>assert.deepEqual(importedAttributeValue(mass,'{"value":999999999999.1234567890123456,"unit":"kg"}'),{value:'999999999999.1234567890123456',unit:'kg'}));
check(()=>assert.throws(()=>importedAttributeValue(mass,'12 kg')));
check(()=>assert.throws(()=>attributePayload({type:'measurement',label:'Mass'},{value:'0x10',unit:'kg'})));
check(()=>assert.equal(importedAttributeValue({...mass,validation:{typed:{version:1,type:'boolean'}}},'No'),false));
const {authoringCategories,authoringAttributes,categoryAncestry,resolveAuthoringCategory}=require(path.join(web,'src/services/trove-authoring-categories.ts'));
const field={id:'field-parent',key:'material',label:'Material',dataType:'text',unit:null,isRequired:false,allowedValues:null,validation:null,sortOrder:0,source:'standard'};
const config={taxonomy:[{id:'parent',parentId:null,name:'Existing parent',attributes:[field],children:[],slug:'parent',sortOrder:0}],configuration:{categoryIds:['parent'],customCategories:[{id:'custom',parentCategoryId:'parent',parentCustomCategoryId:null,name:'Actual custom subcategory',sortOrder:0},{id:'nested',parentCategoryId:null,parentCustomCategoryId:'custom',name:'Actual nested category',sortOrder:1}],customAttributes:[{...field,id:'private-field',categoryId:null,customCategoryId:'custom',source:undefined}],attributeIds:[],version:1,completedAt:null}};
check(()=>assert.deepEqual(authoringAttributes(config,'nested').map(field=>field.id),['field-parent','private-field']));
check(()=>assert.equal(resolveAuthoringCategory(config,'Existing parent','Actual nested category','nested').id,'nested'));
check(()=>assert.deepEqual(categoryAncestry(authoringCategories(config),'nested').map(node=>node.id),['nested','custom','parent']));
check(()=>assert.throws(()=>categoryAncestry([{id:'cycle',parentId:'cycle',name:'Cycle',custom:true,attributes:[]}],'cycle')));
console.log(`PASS ${checks} controlled attribute component/precision/date/legacy serialization checks; no authenticated or database writes.`);
