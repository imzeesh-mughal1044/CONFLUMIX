// Reproducible source audit and route inventory. Browser status is intentionally separate.
const fs=require('node:fs'),path=require('node:path'),{createRequire}=require('node:module'),{execFileSync}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),src=path.join(root,'apps/web/src'),installed=createRequire(path.join(root,'apps/web/package.json')),postcss=installed('postcss'),ts=installed('typescript'),assert=require('node:assert/strict');
function files(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(path.join(dir,e.name)):[path.join(dir,e.name)]);}
const all=files(src),occurrences=[],declared=new Set(),used=new Set();
const categories={'immutable brand asset or brand token':1,'theme-dependent semantic appearance':2,'genuine media content':3,'approved visualization color':4,'necessary third-party exception':5,'incorrect hardcoded appearance value':6};
for(const file of all.filter(f=>f.endsWith('.css')))postcss.parse(fs.readFileSync(file,'utf8')).walkDecls(d=>{
 if(d.prop.startsWith('--'))declared.add(d.prop);for(const m of d.value.matchAll(/var\((--[\w-]+)/g))used.add(m[1]);
 if(!/#(?:[\da-f]{3,8})\b|rgba?\(|hsla?\(/i.test(d.value))return;
 const classification=file.endsWith('theme-tokens.css')?(d.prop.startsWith('--brand')?'immutable brand asset or brand token':/^--(?:chart|heat)-/.test(d.prop)?'approved visualization color':'theme-dependent semantic appearance'):/url\(/.test(d.value)?'genuine media content':'incorrect hardcoded appearance value';
 occurrences.push({file:path.relative(root,file).replaceAll('\\','/'),line:d.source.start.line,property:d.prop,selector:d.parent.selector??d.parent.name,value:d.value,category:categories[classification],classification});
});
for(const file of all.filter(f=>/\.(?:tsx|ts)$/.test(f))){const source=fs.readFileSync(file,'utf8'),tree=ts.createSourceFile(file,source,ts.ScriptTarget.Latest,true);function visit(n){
 if((ts.isStringLiteral(n)||ts.isNoSubstitutionTemplateLiteral(n)||ts.isTemplateHead(n))&&(/^(?:#[\da-f]{3,8})$/i.test(n.text)||/^(?:rgb|hsl)a?\(/i.test(n.text)||/var\([^)]*#[\da-f]{3,8}/i.test(n.text))){
  const classification=file.endsWith('auth/icons.tsx')?'immutable brand asset or brand token':n.text.startsWith('var(')?'theme-dependent semantic appearance':'incorrect hardcoded appearance value';
  occurrences.push({file:path.relative(root,file).replaceAll('\\','/'),line:tree.getLineAndCharacterOfPosition(n.getStart(tree)).line+1,value:n.text,category:categories[classification],classification});
 }ts.forEachChild(n,visit);
}visit(tree);}
const undefinedCssVariables=[...used].filter(n=>!declared.has(n)).sort(),problems=occurrences.filter(o=>o.category===6);
const audit={generated:'2026-12-26',scope:'All frontend CSS and TypeScript color string/template occurrences. Binary/uploaded media is unmodified and excluded; URL fragments are not colors.',categories,occurrences,undefinedCssVariables,exceptions:[{kind:'immutable brand asset',scope:'Official CONFLUMIX PNG artwork and supplied external sign-in/provider assets',reason:'Unmodified image content; Light mastheads preserve the official teal/orange artwork.'},{kind:'approved visualization color',scope:'services/analytics/src/trove.py legacy PNG outputs',reason:'Retained for API backward compatibility; current frontend renders supplied exact bins/frequencies as semantic SVG. Older deployed analytics is explicitly unavailable for Dark plots until upgraded.'}]};
fs.writeFileSync(path.join(root,'docs/testing/DEEP_TEAL_GRAPHITE_COLOR_AUDIT.json'),JSON.stringify(audit,null,2)+'\n');
assert.equal(problems.length,0,JSON.stringify(problems));assert.deepEqual(undefinedCssVariables,[]);
const widths=[1920,1440,1280,1024,768,390,360],blocked='not run — browser bootstrap missing sandboxPolicy';
const routes=all.filter(f=>f.endsWith(`${path.sep}page.tsx`)).map(file=>{
 const relative=path.relative(path.join(src,'app'),file).replaceAll('\\','/'),route='/'+relative.replace(/\/page\.tsx$/,'').replace(/^page\.tsx$/,'').split('/').filter(part=>!part.startsWith('(')).join('/');
 const componentImports=[...fs.readFileSync(file,'utf8').matchAll(/from\s+["']([^"']*components[^"']*)["']/g)].map(m=>m[1]);
 const marketplace=/donations/.test(route)?'HAVEN':/tasks/.test(route)?'FORGE':/reuse/.test(route)?'RELAY':/new-products|seller-center|stores/.test(route)?'TROVE/shared seller':'Shared';
 return{route,source:relative,marketplace,componentImports,sharedRootProvider:'source confirmed',light:blocked,dark:blocked,system:blocked,desktop:blocked,mobile:blocked,interactiveStates:blocked,accessibility:'token/markup tests only; browser not run',functionalRegression:'component regression suites; route acceptance not run',widths:Object.fromEntries(widths.map(width=>[width,blocked])),remainingIssues:'Restore browser; authenticated routes additionally need working API/test sessions. No route-level visual acceptance is claimed.'};
}).sort((a,b)=>a.route.localeCompare(b.route));
fs.writeFileSync(path.join(root,'docs/testing/DEEP_TEAL_GRAPHITE_ROUTE_MATRIX.json'),JSON.stringify({date:'2026-12-26',widths,legend:'Source inventory is not browser verification. All unexecuted route/width cases are explicit.',routes},null,2)+'\n');
// Verify legacy layout/typography/media rules are untouched, independently of color changes.
let preserved=0;
function geometry(css){const values=[];postcss.parse(css.replace(/\r\n/g,'\n')).walkDecls(d=>{if(d.prop.startsWith('--')||/color|background|border|outline|fill|stroke|shadow|accent|filter/.test(d.prop))return;values.push([d.parent.selector??d.parent.name,d.prop,d.value,d.important]);});return values;}
for(const file of all.filter(f=>f.endsWith('.css')&&!/appearance\.css|theme-tokens\.css/.test(f))){const name=path.relative(root,file).replaceAll('\\','/');let original;try{original=execFileSync('git',['show',`HEAD:${name}`],{cwd:root,encoding:'utf8',stdio:['ignore','pipe','ignore']});}catch{continue;}assert.deepEqual(geometry(fs.readFileSync(file,'utf8')),geometry(original),`Legacy geometry, typography and responsive properties preserved: ${name}`);preserved++;}
console.log(`PASS: ${occurrences.length} classified color occurrences, zero incorrect hardcodes/undefined variables; ${preserved} legacy stylesheet geometry/typography contracts; ${routes.length} routes inventoried at seven widths with browser status explicit.`);
