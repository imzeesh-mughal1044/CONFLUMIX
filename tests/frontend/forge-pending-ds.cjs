const assert=require("node:assert/strict"),path=require("node:path"),fs=require("node:fs"),Module=require("node:module");
const root=path.resolve(__dirname,"../.."),web=path.join(root,"apps/web"),installed=Module.createRequire(path.join(web,"package.json")),ts=installed("typescript"),React=installed("react"),{renderToStaticMarkup}=installed("react-dom/server");
require.extensions[".css"]=(module)=>{module.exports={};};
for(const ext of [".ts",".tsx"])require.extensions[ext]=(module,file)=>module._compile(ts.transpileModule(fs.readFileSync(file,"utf8"),{compilerOptions:{module:ts.ModuleKind.CommonJS,target:ts.ScriptTarget.ES2022,jsx:ts.JsxEmit.ReactJSX},fileName:file}).outputText,file);
const original=Module._load;Module._load=function(id,parent,isMain){if(id==="next/link")return {__esModule:true,default:({href,children,...props})=>React.createElement("a",{href,...props},children)};if(id.startsWith("@/"))return original.call(this,path.join(web,"src",id.slice(2)),parent,isMain);return original.call(this,id,parent,isMain);};
const {ProposalAnalyticsContent}=require(path.join(web,"src/components/tasks/proposal-analytics-content.tsx"));
const {SkillAvailabilityAnalysis}=require(path.join(web,"src/components/insights/task-marketplace-analytics.tsx"));
const {readProposalAnalytics}=require(path.join(web,"src/services/proposal-analytics-contract.ts"));
Module._load=original;
let checks=0;const check=(condition)=>{assert.ok(condition);checks++;};
const row={label:"Proposal 1",proposalId:"p1",currency:"PKR",budgetType:"fixed",status:"pending_confirmation",pricingMode:"range",confirmationStatus:"pending",offered:2000.25,requested:2500.75,minimum:2200.25,preferred:2500.75,maximum:3000.99,negotiated:2600.5,agreed:null};
const data={totalSubmitted:1,decidedCount:0,acceptanceRate:null,rejectionRate:null,pendingPercentage:100,statuses:[{label:"pending_confirmation",value:1}],activity:[],compensationGroups:[],compensationComparison:[row]};
check(readProposalAnalytics(data)===data);
const render=(props)=>renderToStaticMarkup(React.createElement(ProposalAnalyticsContent,{data:null,loading:false,error:"",taskId:"task",onRetry:()=>{},...props}));
const html=render({data});
for(const label of ["Individual proposal compensation comparison","PKR / fixed","2,000.25","2,500.75","3,000.99","2,600.5","offer decision pending","Not recorded","Assigned agreed","Recorded requested","<title>","tabindex=\"0\"","overflow-x:auto"])check(html.includes(label));
check(!render({data,taskId:undefined}).includes("Individual proposal compensation comparison"));
const agreed=render({data:{...data,compensationComparison:[row,{...row,proposalId:"p2",label:"Proposal 2",status:"accepted",confirmationStatus:"accepted",agreed:2700.55}]}});
check(agreed.includes("2,700.55"));check(agreed.includes("Proposal 2"));check(agreed.includes("offer decision accepted"));
for(const [props,message] of [[{loading:true},"Loading analytics"],[{error:"Service failure"},"Analytics unavailable"],[{data:{...data,totalSubmitted:0,compensationComparison:[]}},"No submitted proposals"]]){const html=render(props);check(html.includes("Proposal compensation comparison"));check(html.includes(message));check(!html.includes("2,600.5"));}
for(const bad of ["2500.75",-1,Infinity]){assert.throws(()=>readProposalAnalytics({...data,compensationComparison:[{...row,agreed:bad}]}));checks++;}
const skillData={skillAvailabilityState:"available",skills:[{key:"ref:a",label:"SQL",value:3,percentage:75,profiles:2,demandToProfileRatio:1.5},{key:"custom:c++",label:"c++ (custom)",value:0,percentage:0,profiles:1,demandToProfileRatio:0},{key:"ref:b",label:"Other",value:1,profiles:0,demandToProfileRatio:null}]};
const skills=renderToStaticMarkup(React.createElement(SkillAvailabilityAnalysis,{data:skillData,loading:false,error:""}));
for(const text of ["Recorded skill demand versus declared profiles","Task/profile ratio","c++ (custom)","1.50","0.00","Unavailable","current snapshot","willingness to work","Distinct tasks / distinct solver profiles"])check(skills.includes(text));
const failed=renderToStaticMarkup(React.createElement(SkillAvailabilityAnalysis,{data:null,loading:false,error:"Unavailable"}));
check(failed.includes("Skill analytics unavailable"));check(!failed.includes("dataset is not available"));
console.log(`PASS: ${checks} pending-DS render/contract/privacy-of-placement assertions. Controlled markup, not authenticated browser verification.`);
