// ISOLATED TEST FIXTURES ONLY. Not imported by any application route.
import React, { StrictMode, useState } from "react";
import { createRoot } from "react-dom/client";
import * as charts from "../../apps/web/src/components/intelligence/intelligence-charts";
import { IntelligenceControls, defaultIntelligenceFilters, InsightCards, useIntelligence, reportingDates } from "../../apps/web/src/components/intelligence/intelligence-controls";
import { EngagementObserver, DetailEngagement } from "../../apps/web/src/components/system/engagement-observer";
import { engagementAttributes, flushEngagement, qualifyEvent, engagementPolicy } from "../../apps/web/src/services/engagement-tracking";
import { ProductCard } from "../../apps/web/src/components/products/product-card";
// Baseline component is injected from the read-only HEAD source by the test runner.
import { ProductCard as BaselineProductCard } from "baseline-product";

const id = "00000000-0000-4000-8000-000000000001";
const product = { id, slug:id, title:"Isolated test product", description:"Test fixture only",price:500,category:"Test category",image:"",seller:"Test seller",stock:3,createdAt:"2026-12-24",locality:"Test city",attributes:[] };
const points=[{label:"Day 1",count:3,rollingAverage:null,previous:2},{label:"Day 2",count:6,rollingAverage:4.5,previous:3}];
const loader = (label: string) => (signal: AbortSignal) => new Promise<string>(resolve => setTimeout(() => resolve(signal.aborted ? "aborted" : label), label === "old" ? 150 : 10));
const loaders={old:loader("old"),new:loader("new")};
function App() {
  const [revision,setRevision]=useState(0),[detail,setDetail]=useState(false),[short,setShort]=useState(false);
  const [status,setStatus]=useState<charts.AnalyticalState>("available"),[filters,setFilters]=useState(defaultIntelligenceFilters);
  const [request,setRequest]=useState<"old"|"new">("old");
  const result=useIntelligence(request,loaders[request]);
  Object.assign(window,{harness:{rerender:()=>setRevision(v=>v+1),setDetail,setShort,setStatus,setRequest,flushEngagement,qualifyEvent,engagementPolicy,reportingDates}});
  const context={title:"Isolated test observations",description:"Explicitly labeled test fixtures; no production analytical data.",unit:"observations",status,onRetry:()=>setStatus("available")};
  const empty=status!=="available";
  return <><EngagementObserver/><h1>Shared intelligence — isolated component acceptance</h1>
    <p id="revision">Revision {revision}</p><p id="request-result">{result.data}</p>
    <div className="baseline-row"><div id="baseline"><BaselineProductCard product={product}/></div><div id="current"><ProductCard product={product}/></div></div>
    <article id="visible" style={{width:200,height:150}} {...engagementAttributes("product",id,"/new-products/"+id)}><a href={"/new-products/"+id}>Open visible listing</a></article>
    <div style={{height:0,overflow:"hidden"}}><article id="offscreen" style={{width:200,height:150}} {...engagementAttributes("task",id,"/tasks/"+id)}><a href={"/tasks/"+id}>Off-screen listing</a></article></div>
    {short&&<article id="short" style={{position:"fixed",top:0,left:0,width:150,height:100}} {...engagementAttributes("need",id,"/donations/needs/"+id)}>Brief appearance</article>}
    {detail&&<DetailEngagement entityType="resource" entityId={id}/>}
    <IntelligenceControls value={filters} onChange={setFilters} onRefresh={()=>setRevision(v=>v+1)}/>
    <div id="filters-value">{filters.period}:{filters.frequency}</div>
    <main className="test-charts">
      <charts.TrendChart {...context} points={empty?[]:points}/>
      <charts.ActivityHeatmap {...context} cells={empty?[]:Array.from({length:168},(_,i)=>({day:Math.floor(i/24),hour:i%24,count:i===80?4:0}))}/>
      <charts.CategoryChart {...context} pareto points={empty?[]:[{label:"Category A",count:6,cumulativePercentage:75},{label:"Category B",count:2,cumulativePercentage:100}]}/>
      <charts.CategoryChart {...context} series={[{key:"active",label:"Active"},{key:"inactive",label:"Inactive"}]} points={empty?[]:[{label:"Category A",count:6,active:4,inactive:2}]}/>
      <charts.HierarchyChart {...context} nodes={empty?[]:[{name:"Category A",value:6},{name:"Category B",value:2}]}/>
      <charts.PerformanceMatrix {...context} xLabel="Impressions" yLabel="Clicks" thresholds="Test thresholds only" points={empty?[]:[{label:"Test listing",x:100,y:3,size:2}]}/>
      <charts.Histogram {...context} bins={empty?[]:[{label:"0–10",count:2},{label:"10–20",count:4}]}/>
      <charts.ComparativeRange {...context} ranges={empty?[]:[{label:"Test cohort",count:8,minimum:1,lower:2,median:3,upper:5,maximum:8,selected:6,percentileLow:1.2,percentileHigh:7.5}]}/>
      <charts.ConversionStages {...context} data={{kind:"cohort_funnel",cohort:"Test visitors, same reporting period",unit:"visitors",stages:empty?[]:[{label:"Viewed",count:10,rate:null,dropoff:null},{label:"Acted",count:2,rate:{value:20},dropoff:8}]}}/>
      <charts.FlowChart {...context} nodes={empty?[]:[{name:"Source"},{name:"Allocation"},{name:"Destination"}]} links={empty?[]:[{source:0,target:1,value:5},{source:1,target:2,value:5}]}/>
    </main><InsightCards insights={[{id:"test",title:"More observations needed",message:"Isolated fixture methodology.",suggestion:null,ruleId:"test-only",observationCount:2,reportingPeriod:{start:"2026-12-24",endExclusive:"2026-12-25"}}]}/>
  </>;
}
window.addEventListener("click",event=>{if((event.target as Element).closest("a"))event.preventDefault();});
createRoot(document.getElementById("root")!).render(<StrictMode><App/></StrictMode>);
