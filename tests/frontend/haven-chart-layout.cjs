const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
require.extensions['.css']=()=>{};
const web=path.resolve(__dirname,'../../apps/web'),installed=Module.createRequire(path.join(web,'package.json')),ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup:render}=installed('react-dom/server');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(m,file)=>m._compile(ts.transpileModule(fs.readFileSync(file,'utf8'),{fileName:file,compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX}}).outputText,file);
const load=Module._load;Module._load=function(id,parent,main){if(id==='@/services/haven-organization')return{};return load.call(this,id,parent,main)};
const{HavenChart}=require(path.join(web,'src/components/donations/organization-analytics.tsx'));
const chart=kind=>render(React.createElement(HavenChart,{title:'Compatible quantities',rows:[{label:'Education',values:[2,10,8]}],series:['Donation','Unmet demand','Potential stock'],unit:'items',kind,message:'No observations'}));
const rectangles=html=>[...html.matchAll(/<rect\b([^>]+)>/g)].map(m=>Object.fromEntries([...m[1].matchAll(/(x|y|width|height)="([^"]+)"/g)].map(a=>[a[1],Number(a[2])])));
const bars=rectangles(chart('bar'));assert.equal(bars.length,3);assert.equal(new Set(bars.map(r=>r.x)).size,3);for(const r of bars){assert.ok(r.y>=47-1e-8);assert.ok(Math.abs(r.y+r.height-215)<1e-8)}
const stacked=rectangles(chart('stacked'));assert.equal(new Set(stacked.map(r=>r.x)).size,1);assert.ok(Math.abs(Math.min(...stacked.map(r=>r.y))-47)<1e-8);
assert.equal((chart('line').match(/<circle/g)||[]).length,3);assert.match(chart('bar'),/tabindex="0" role="region"/);
for(const message of ['Loading analysis','Analytics unavailable','No observations']){const html=render(React.createElement(HavenChart,{title:'Empty',rows:[],series:['Records'],unit:'items',message}));assert.match(html,/<svg/);assert.ok(html.includes(message));assert.equal(rectangles(html).length,0)}
console.log('PASS HAVEN grouped bars stay in plot, stacked geometry stays distinct, single-observation line markers, keyboard table regions and loading/error/empty chart frames.');
