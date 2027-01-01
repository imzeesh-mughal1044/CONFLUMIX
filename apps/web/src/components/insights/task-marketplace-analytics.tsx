"use client";
import {useLocationId} from "@/services/geographic-navigation";
import {ThemeSelect} from "@/components/system/theme-select";
import {useCallback,useEffect,useRef,useState} from "react";
import {PublicShell} from "@/components/public/public-shell";
import {InsightNav} from "./insight-ui";
import {Chart} from "@/components/tasks/posted-tasks-page";
import {BoxPlot,Heatmap,StatisticsList,XYPlot} from "@/components/tasks/forge-statistics";
import {ForgeGroupedBarChart} from "@/components/tasks/forge-grouped-bar-chart";
import {getMarketplaceAnalytics,type MarketplaceAnalytics} from "@/services/task-analytics-api";
import {discoveryReferences,type DiscoveryReferences} from "@/services/task-discovery";

type Filters={range:string;start:string;end:string;category:string;skill:string;status:string;locality:string};
const initial:Filters={range:"90",start:"",end:"",category:"",skill:"",status:"",locality:""};
function query(filters:Filters){
  const now=new Date(),start=new Date();
  if(filters.range==="year")start.setUTCMonth(0,1);else start.setUTCDate(start.getUTCDate()-(Number(filters.range)-1));
  const params=new URLSearchParams({from:filters.range==="custom"?filters.start:start.toISOString().slice(0,10),to:filters.range==="custom"?filters.end:now.toISOString().slice(0,10)});
  for(const name of ["category","skill","status","locality"] as const)if(filters[name])params.set(name,filters[name]);return params;
}
export function TaskMarketplaceAnalytics(){
  const locationId=useLocationId();
  const [filters,setFilters]=useState(initial),[data,setData]=useState<MarketplaceAnalytics|null>(null),[error,setError]=useState(""),[loading,setLoading]=useState(true);
  const [references,setReferences]=useState<DiscoveryReferences>({categories:[],skills:[],localities:[]});
  const sequence=useRef(0),appliedFilters=useRef(initial);
  const load=useCallback(async(value:Filters,signal?:AbortSignal)=>{appliedFilters.current=value;const request=++sequence.current;setLoading(true);setError("");try{const result=await getMarketplaceAnalytics(new URLSearchParams([...query(value),...(locationId?[["locationId",locationId] as [string,string]]:[])]));if(request===sequence.current&&!signal?.aborted)setData(result);}catch(cause){if(request===sequence.current&&!signal?.aborted){setData(null);setError(cause instanceof Error?cause.message:"Analytics unavailable.");}}finally{if(request===sequence.current&&!signal?.aborted)setLoading(false);}},[locationId]);
  useEffect(()=>{const controller=new AbortController();queueMicrotask(()=>{if(!controller.signal.aborted)void load(appliedFilters.current,controller.signal);});void discoveryReferences().then(value=>{if(!controller.signal.aborted)setReferences(value);}).catch(()=>undefined);return()=>controller.abort();},[load]);
  const summary=data?.publisherSummary;
  return <PublicShell><div className="insights-page detail-insights forge-analysis"><div className="page-container"><InsightNav active="tasks"/>
    <header className="insights-hero"><p className="section-kicker">FORGE descriptive analytics</p><h1>Task Marketplace Insights</h1><p>Recorded task budgets, requested skills, proposal activity and lifecycle outcomes. No solver ranking or automated selection.</p></header>
    <form className="insights-filters" onSubmit={event=>{event.preventDefault();if(filters.range==="custom"&&(!filters.start||!filters.end||filters.start>filters.end)){setError("Choose a valid start and end date.");return;}void load(filters);}}>
      <label>Publication date range (UTC)<ThemeSelect value={filters.range} onChange={e=>setFilters({...filters,range:e.target.value})}>{[["7","Last 7 days"],["30","Last 30 days"],["90","Last 90 days"],["year","This year"],["custom","Custom range"]].map(([value,label])=><option key={value} value={value}>{label}</option>)}</ThemeSelect></label>
      {filters.range==="custom"&&<><label>Start date<input type="date" value={filters.start} onChange={e=>setFilters({...filters,start:e.target.value})}/></label><label>End date<input type="date" value={filters.end} onChange={e=>setFilters({...filters,end:e.target.value})}/></label></>}
      {([['category','Category',references.categories],['skill','Skill',references.skills],['locality','Locality',references.localities]] as const).map(([name,label,options])=><label key={name}>{label}<ThemeSelect value={filters[name]} onChange={e=>setFilters({...filters,[name]:e.target.value})}><option value="">All</option>{options.map(option=><option key={option.id} value={option.slug}>{option.name}</option>)}</ThemeSelect></label>)}
      <label>Status<ThemeSelect value={filters.status} onChange={e=>setFilters({...filters,status:e.target.value})}><option value="">All public lifecycle states</option>{["published","receiving_proposals","under_review","solver_selected","in_progress","submitted","revision","completed","closed","expired"].map(status=><option key={status} value={status}>{status.replaceAll("_"," ")}</option>)}</ThemeSelect></label>
      <button className="button button--primary" disabled={loading}>Apply filters</button><button className="button button--secondary" type="button" disabled={loading} onClick={()=>{setFilters(initial);void load(initial);}}>Reset</button>
    </form>
    {loading&&<p role="status">Loading recorded analytics…</p>}{error&&<p className="field-error" role="alert">{error} Sign in if your session has ended.</p>}
    <section className="insights-panel"><h2>Marketplace overview</h2>{data?<><p>{data.cohortSize} eligible published tasks; {data.dataQuality.validDurationCount} valid completed durations; {data.dataQuality.missingBudgets} missing/invalid budgets.</p><StatisticsList statistics={summary?.metrics??{}}/></>:<p>{loading?"Loading metrics…":"Metrics unavailable. No zero values have been substituted."}</p>}</section>
    <div className="detail-chart-grid">
      <Chart title="Tasks by category" x="Task category" y="Tasks" rows={data?.categories??[]}/>
      <Chart title="Task status distribution" x="Lifecycle status" y="Tasks" kind="donut" rows={summary?.statuses??[]}/>
      <Chart title="Requested skills" x="Skill" y="Distinct tasks" rows={data?.skills??[]}/>
      <Chart title="Publication and completion activity" x="UTC week" y="Tasks" kind="line" rows={(summary?.activity??[]).map(row=>({label:row.label,value:row.published,second:row.completed}))}/>
      <Chart title="Proposal submission activity" x="UTC week" y="Submitted proposals" kind="line" rows={data?.proposalActivity??[]}/>
      <Chart title="Proposals per task" x="Proposal-count interval" y="Tasks" rows={summary?.proposalHistogram??[]}/>
      <Chart title="Completion duration" x="Publication to completion (days)" y="Completed tasks" rows={data?.completionHistogram??[]}/>
      <BoxPlot title="Completion duration distribution" units="Publication to completion (days)" box={data?.completionBox}/>
    </div>
    {data&&<section className="insights-panel"><h2>Proposal and completion statistics</h2><h3>Proposals per task</h3><StatisticsList statistics={data.proposalStatistics}/><h3>Publication-to-completion duration (days)</h3><StatisticsList statistics={data.completionStatistics}/></section>}
    <section><h2>Task budget analysis</h2>{data?.budgets.length?data.budgets.map(group=><section className="insights-panel" key={group.label}><h3>{group.label}</h3><StatisticsList statistics={group.statistics}/><div className="detail-chart-grid">
      <Chart title="Budget distribution" x={group.label} y="Tasks" rows={group.histogram}/><XYPlot title="Budget density estimate" x={group.label} y="Density" points={group.kde} line/>
      <XYPlot title="Budget and proposal activity" x={group.label} y="Proposals per task" points={group.scatter}/><BoxPlot title="Budget spread" units={group.label} box={group.box}/>
      {group.categories.map(category=><BoxPlot key={category.label} title={`${category.label}: budget distribution`} units={group.label} box={category.box}/>)}</div></section>):<div className="detail-chart-grid"><Chart title="Budget distribution" x="Comparable budget" y="Tasks" rows={[]}/><XYPlot title="Budget and proposal activity" x="Comparable budget" y="Proposals" points={[]}/><BoxPlot title="Category budget distribution" units="Comparable budget"/></div>}</section>
    <div className="detail-chart-grid"><Heatmap title="Required skills by category" matrix={data?.skillHeatmap??{rows:[],columns:[],values:[]}}/><Heatmap title="Category and lifecycle outcomes" matrix={data?.categoryOutcomes??{rows:[],columns:[],values:[]}}/>
      {data?.categoryDurations.map(category=><BoxPlot key={category.label} title={`${category.label}: completion durations`} units="Days" box={category.box}/>)}</div>
    <SkillAvailabilityAnalysis data={data} loading={loading} error={error}/>
    <section><h2>Advanced EDA</h2><p>Correlations require at least three comparable pairs and do not establish causation. Completed-duration matrices exclude unfinished tasks. IQR outliers are retained.</p>{data?.correlations.length?data.correlations.map(matrix=><section key={matrix.label}><Heatmap title={`Correlation: ${matrix.label}`} matrix={{rows:matrix.variables,columns:matrix.variables,values:matrix.matrix}}/><Heatmap title={`Paired sample counts: ${matrix.label}`} matrix={{rows:matrix.variables,columns:matrix.variables,values:matrix.pairCounts}}/></section>):<Heatmap title="Numerical correlation" matrix={{rows:["Budget","Proposals","Duration"],columns:["Budget","Proposals","Duration"],values:[[null,null,null],[null,null,null],[null,null,null]]}}/>}</section>
    <section><h2>Multivariate patterns</h2>{(data?.multivariate??[]).map(table=><Heatmap key={table.title} title={table.title} matrix={table.matrix}/>)}{!data?.multivariate?.length&&<p>Insufficient records, or the combination exceeds 10,000 cells; refine the publication filters.</p>}</section>
    <section className="insights-method"><h2>Definitions and limitations</h2>{data?Object.entries(data.definitions).map(([key,value])=><p key={key}><strong>{key}: </strong>{value}</p>):<p>Charts retain their axes while loading or unavailable. No fixture records or simulated outcomes are used.</p>}</section>
  </div></div></PublicShell>;
}

export function SkillAvailabilityAnalysis({data,loading,error}:{data:MarketplaceAnalytics|null;loading:boolean;error:string}) {
  return <section className="insights-panel"><h2>Recorded skill demand and availability</h2><p>{data?.skillAvailabilityState==="available"?"Counts are distinct eligible solver profiles declaring each skill across the platform. Task demand follows the selected publication filters; profile declarations are a current snapshot, not filtered historical workforce capacity. Declared skills do not establish current availability, verified competence or willingness to work. Custom declarations remain separate from reference skills.":"Profile counts are unavailable until the analytical request succeeds; missing data is not a zero count."}</p><ForgeGroupedBarChart title="Recorded skill demand versus declared profiles" units="Distinct tasks / distinct solver profiles" series={[{key:"tasks",label:"Published tasks in selected scope",color:"var(--chart-1)"},{key:"profiles",label:"Eligible declared-skill profiles (current)",color:"var(--chart-2)"}]} rows={(data?.skills??[]).map(row=>({key:row.key??row.label,label:row.label,values:{tasks:row.value,profiles:row.profiles}}))} emptyMessage={loading?"Loading recorded skill counts...":error?"Skill analytics unavailable.":"No requested or declared skills in this scope."}/><div className="forge-matrix"><table><thead><tr><th>Skill</th><th>Tasks</th><th>Demand %</th><th>Profiles</th><th>Task/profile ratio</th></tr></thead><tbody>{data?.skills.map(row=><tr key={row.key??row.label}><th scope="row">{row.label}</th><td>{row.value}</td><td>{row.percentage?.toFixed(2)??"Unavailable"}</td><td>{row.profiles??"Unavailable"}</td><td>{row.demandToProfileRatio?.toFixed(2)??"Unavailable"}</td></tr>)}</tbody></table></div></section>;
}
