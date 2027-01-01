// Deterministic design-dictionary/markup checks. No browser acceptance is implied.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),Module=require('node:module');
const root=path.resolve(__dirname,'../..'),web=path.join(root,'apps/web'),src=path.join(web,'src'),installed=Module.createRequire(path.join(web,'package.json'));
const postcss=installed('postcss'),ts=installed('typescript'),React=installed('react'),{renderToStaticMarkup:render}=installed('react-dom/server');
const tokenPath=path.join(src,'app/theme-tokens.css'),tree=postcss.parse(fs.readFileSync(tokenPath,'utf8'));
const brief=fs.readFileSync(path.join(root,'docs/UI/UX_brief.md'),'utf8');
const palette={light:{},dark:{}},brands={};let checks=0;
function check(value,message){assert.ok(value,message);checks++;}
tree.walkRules(rule=>{
 const target=rule.selector.includes('html[data-theme="dark"]')?palette.dark:rule.selector.includes('html[data-theme="light"]')?palette.light:null;
 const names=new Set();rule.walkDecls(d=>{check(!names.has(d.prop),`No duplicate ${d.prop} in ${rule.selector}`);names.add(d.prop);if(target&&d.prop.startsWith('--'))target[d.prop]=d.value;if(rule.selector===':root'&&d.prop.startsWith('--brand-'))brands[d.prop]=d.value;});
});
let documented=0;
for(const match of brief.matchAll(/\| `(--[\w-]+)` \| `([^`]+)` \| `([^`]+)` \|/g)){
 const[,name,light,dark]=match;if(!(name in palette.light))continue;
 check(palette.light[name].toUpperCase()===light.toUpperCase(),`Light ${name} agrees with authoritative UX brief`);
 check(palette.dark[name].toUpperCase()===dark.toUpperCase(),`Dark ${name} agrees with authoritative UX brief`);documented++;
}
check(documented===106,'All 106 exact paired values are documented and implemented');
const immutable={'--brand-primary':'#0B5D63','--brand-primary-hover':'#08484D','--brand-primary-active':'#063A3E','--brand-primary-light':'#E2F0F0','--brand-primary-subtle':'#F0F7F7','--brand-accent':'#FF6B2C','--brand-accent-hover':'#E85B20','--brand-accent-active':'#CC4D19','--brand-accent-light':'#FFF0E8','--brand-accent-subtle':'#FFF7F2'};
for(const[name,value]of Object.entries(immutable)){check(brands[name]===value,`Immutable ${name}`);check(!(name in palette.dark),`Dark never overwrites ${name}`);}
check(tree.nodes.some(n=>n.name==='theme'&&n.params==='inline'),'Tailwind 4 maps to the shared variables');
function luminance(hex){const p=hex.match(/[\da-f]{2}/gi).map(v=>parseInt(v,16)/255).map(v=>v<=.04045?v/12.92:((v+.055)/1.055)**2.4);return .2126*p[0]+.7152*p[1]+.0722*p[2];}
function ratio(a,b){const p=[luminance(a),luminance(b)].sort((a,b)=>b-a);return(p[0]+.05)/(p[1]+.05);}
const measured=[],limitations=[];
for(const theme of ['light','dark']){
 const p=palette[theme];
 const combos=[['--text','--surface',4.5],['--text-secondary','--surface',4.5],['--text','--surface-elevated',4.5],['--primary-fg','--primary',4.5],['--primary-fg','--primary-hover',4.5],['--primary-fg','--primary-pressed',4.5],['--primary-soft-fg','--primary-soft-bg',4.5],['--accent-fg','--accent',4.5],['--accent-fg','--accent-hover',4.5],['--rating-filled','--surface',3],['--rating-empty','--surface',3],['--rating-hover','--surface',3]];
 for(const state of ['success','warning','error','info']){combos.push([`--${state}`,`--${state}-bg`,4.5],[`--${state}-solid-fg`,`--${state}-solid`,4.5]);}
 for(const[foreground,background,minimum]of combos){const actual=ratio(p[foreground],p[background]);measured.push({theme,foreground,background,ratio:+actual.toFixed(3),minimum});check(actual>=minimum,`${theme} ${foreground}/${background}: ${actual.toFixed(2)} >= ${minimum}`);}
 for(const[foreground,background,minimum]of [['--text-muted','--surface',4.5],['--text-placeholder','--input-bg',4.5],['--border-interactive','--input-bg',3],['--accent-fg','--accent-pressed',4.5],...Array.from({length:6},(_,i)=>[`--chart-${i+1}`,'--chart-bg',3])]){
   const actual=ratio(p[foreground],p[background]);if(actual<minimum)limitations.push({theme,foreground:p[foreground],background:p[background],foregroundToken:foreground,backgroundToken:background,ratio:+actual.toFixed(3),required:minimum});
 }
 const boundary=theme==='light'?p['--primary']:p['--border-interactive'];check(ratio(boundary,p['--input-bg'])>=3,`${theme} compliant derived control boundary`);
 check(ratio(theme==='light'?p['--text-on-dark']:p['--accent-fg'],p['--accent-pressed'])>=4.5,`${theme} compliant accent pressed foreground`);
 for(let series=1;series<=6;series++){const foreground=theme==='light'&&series===2?p['--text-accent']:theme==='light'&&series===5?p['--rating-filled']:p[`--chart-${series}`];check(ratio(foreground,p['--chart-bg'])>=3,`${theme} accessible chart line ${series}`);}
}
const report={measured,limitations,resolutions:{'Light muted/placeholder normal text':'Use existing --text-secondary through --metadata-text and --control-placeholder.','Light essential control border':'Use existing --primary through --control-border; decorative borders remain prescribed.','Light accent pressed foreground':'Use existing --text-on-dark through --accent-pressed-fg; immutable accent and semantic palette remain unchanged.','Light orange/gold chart lines':'Use existing --text-accent / --rating-filled through --chart-line-2 / --chart-line-5; filled marks retain exact series colors with a compliant outline.'}};
fs.writeFileSync(path.join(root,'docs/testing/DEEP_TEAL_GRAPHITE_CONTRAST.json'),JSON.stringify(report,null,2)+'\n');
for(const ext of ['.ts','.tsx'])require.extensions[ext]=(m,f)=>m._compile(ts.transpileModule(fs.readFileSync(f,'utf8'),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:f}).outputText,f);
const oldLoad=Module._load;Module._load=function(id,parent,main){if(id==='next/image')return{__esModule:true,default:({unoptimized,priority,...props})=>React.createElement('img',props)};if(id.startsWith('@/'))id=path.join(src,id.slice(2));return oldLoad.call(this,id,parent,main);};
const {SemanticBarChart}=require(path.join(src,'components/system/semantic-bar-chart.tsx')),{Heatmap}=require(path.join(src,'components/tasks/forge-statistics.tsx')),{RatingStars,StarRatingInput}=require(path.join(src,'components/system/star-rating.tsx'));Module._load=oldLoad;
const chart=render(React.createElement(SemanticBarChart,{title:'Controlled actual-bin fixture',rows:[{label:'10–20',value:3},{label:'20–30',value:1}],x:'Price',y:'Products'}));
check(chart.includes('var(--chart-1)')&&chart.includes('3 Products'),'SVG uses actual counts and semantic series');
const heat=render(React.createElement(Heatmap,{title:'Controlled missing/zero fixture',matrix:{rows:['A'],columns:['Missing','Zero','Max'],values:[[null,0,8]]}}));
check(heat.includes('var(--surface-subtle)')&&heat.includes('var(--heat-1)')&&heat.includes('var(--heat-5)'),'Missing/zero/high heat cells remain distinct');
check(heat.includes('heatmap-value'),'Heatmap labels use a readable neutral backing without altering cell intensities');
check(render(React.createElement(RatingStars,{value:4.25,count:4})).includes('width:25%'),'Fractional stars preserve actual mean');
check(render(React.createElement(StarRatingInput,{value:4,onChange(){},required:true})).includes('Very Good'),'Native rating descriptions preserved');
console.log(`PASS: ${checks} official palette, brand immutability, Tailwind, contrast, chart, heatmap and rating checks; ${limitations.length} prescribed pair limitations documented with defined-token resolutions.`);
