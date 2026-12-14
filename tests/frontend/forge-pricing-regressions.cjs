// Audit regression: UI validation and decimal presentation; no API/database writes.
const assert=require("node:assert/strict"),path=require("node:path"),fs=require("node:fs"),Module=require("node:module");
const root=path.resolve(__dirname,"../.."),web=path.join(root,"apps/web"),installed=Module.createRequire(path.join(web,"package.json")),ts=installed("typescript"),React=installed("react"),{renderToStaticMarkup}=installed("react-dom/server");
for(const ext of [".ts",".tsx"])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,"utf8"),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:file}).outputText,file);
const pricing=require(path.join(web,"src/lib/forge-pricing.ts"));let assertions=0;
const check=(value,expected)=>{assert.equal(value,expected);assertions++;};
for(const value of ["0.01","2000","2000.25","999999999999.99","0001.50",".5"])check(pricing.validForgeAmount(value),true);
for(const value of ["","abc","NaN","Infinity","0","-1","1.001","9999999999999",".001","0x10","1,000",null,undefined])check(pricing.validForgeAmount(value),false);
for(const [value,valid] of [["500",false],["2499",false],["2500",true],["3000",true],["3500",true],["4000",true],["4001",false]])check(pricing.finalPricingError("range",2500,4000,value)===null,valid);
for(const value of ["-1","0","3000.001","invalid",""])check(pricing.finalPricingError("range",2500,4000,value)===null,false);
check(pricing.finalPricingError("offered",null,null,"")===null,true);
check(pricing.finalPricingError("offered",null,null,"2000.25")===null,true);
check(pricing.finalPricingError("legacy",null,null,"")===null,false);
check(pricing.proposalPricingError("range",2000,"2500","3500","4000")===null,true);
check(pricing.proposalPricingError("range",2000,"4000","3500","2500")===null,false);
check(pricing.proposalPricingError("range",2000,"2500","4001","4000")===null,false);
check(pricing.proposalPricingError("range",2000,"2500","2499","4000")===null,false);
check(pricing.proposalPricingError("range",2000,"2500","2500","2500")===null,true);
check(pricing.proposalPricingError("range",2000,"2500.001","3500","4000")===null,false);
check(pricing.proposalPricingError("offered",2000.25,"invalid","invalid","invalid")===null,true);
check(pricing.proposalPricingError("offered",undefined,"","","")===null,false);
check(pricing.forgeMoney.format(2000.25).includes("2,000.25"),true);
check(pricing.forgeMoney.format(2000).includes("2,000.00"),false);
const original=Module._load;Module._load=function(id,parent,isMain){if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};if(id.startsWith("@/"))return original.call(this,path.join(web,"src",id.slice(2)),parent,isMain);return original.call(this,id,parent,isMain);};
let TaskCard;try{({TaskCard}=require(path.join(web,"src/components/tasks/task-card.tsx")));}finally{Module._load=original;}
const html=renderToStaticMarkup(React.createElement(TaskCard,{task:{id:"fixture",title:"Decimal offer",description:"A test fixture",category:"Design",skills:[],budget:2000.25,budgetType:"fixed",currency:"PKR",status:"open",deadline:"2026-12-31",arrangement:"Remote",duration:"One day",locality:"Not recorded"}}));
check(html.includes("2,000.25"),true);
console.log(`PASS: ${assertions} frontend price boundary/precision/optional-offer/range-order and rendered decimal-currency assertions. Backend decimal binding remains separately verified.`);
