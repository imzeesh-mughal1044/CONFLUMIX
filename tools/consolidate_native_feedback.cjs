// Surgical AST-position edits preserve authored layouts and local business handlers.
const fs=require('node:fs'),path=require('node:path'),ts=require('../apps/web/node_modules/typescript');
const root=path.resolve('apps/web/src'),manifest=[];
function files(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(path.join(dir,e.name)):/\.tsx?$/.test(e.name)?[path.join(dir,e.name)]:[])}
for(const file of files(root)){
 if(file.endsWith('feedback-provider.tsx'))continue;
 const source=fs.readFileSync(file,'utf8'),ast=ts.createSourceFile(file,source,ts.ScriptTarget.Latest,true,file.endsWith('.tsx')?ts.ScriptKind.TSX:ts.ScriptKind.TS),edits=[],methods=new Set(),functions=new Map();
 function visit(node){
  if(ts.isCallExpression(node)&&ts.isPropertyAccessExpression(node.expression)&&node.expression.expression.getText(ast)==='window'&&['confirm','prompt','alert'].includes(node.expression.name.text)){
   const kind=node.expression.name.text,name={confirm:'confirmAction',prompt:'promptAction',alert:'showMessage'}[kind];
   let fn=node.parent;while(fn&&!ts.isFunctionLike(fn))fn=fn.parent;
   if(!fn)throw Error('Native feedback outside function: '+file);
   if(fn.parent&&ts.isCallExpression(fn.parent)&&fn.parent.expression.getText(ast)==='useEffect')throw Error('Effect feedback requires manual review: '+file);
   methods.add(name);edits.push({start:node.expression.getStart(ast),end:node.expression.end,text:name});
   if(!ts.isAwaitExpression(node.parent))edits.push({start:node.getStart(ast),end:node.getStart(ast),text:'await '});
   if(!fn.modifiers?.some(m=>m.kind===ts.SyntaxKind.AsyncKeyword)){
    const at=fn.getStart(ast);functions.set(at,fn.name?.getText(ast)??'inline handler');
   }
  }
  ts.forEachChild(node,visit);
 }
 visit(ast);if(!edits.length)continue;
 for(const at of functions.keys())edits.push({start:at,end:at,text:'async '});
 let output=source;for(const edit of edits.sort((a,b)=>b.start-a.start||b.end-a.end))output=output.slice(0,edit.start)+edit.text+output.slice(edit.end);
 const first=output.split(/\r?\n/)[0],at=/^["']use client["'];?$/.test(first.trim())?output.indexOf('\n')+1:0;
 output=output.slice(0,at)+'import {'+[...methods].join(',')+'} from "@/components/system/feedback-provider";\n'+output.slice(at);
 const backup=path.join('tmp/native-feedback-baseline',path.relative(process.cwd(),file));fs.mkdirSync(path.dirname(backup),{recursive:true});if(!fs.existsSync(backup))fs.writeFileSync(backup,source);
 fs.writeFileSync(file,output);manifest.push({file:path.relative(process.cwd(),file).replaceAll('\\','/'),methods:[...methods],newAsyncFunctions:[...functions.values()]});
}
fs.writeFileSync('docs/testing/SHARED_FEEDBACK_INTEGRATION_20261221.json',JSON.stringify(manifest,null,2));console.log(JSON.stringify(manifest,null,2));
