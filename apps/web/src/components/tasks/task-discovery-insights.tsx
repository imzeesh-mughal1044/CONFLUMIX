"use client";
import {useEffect,useState} from "react";
import {discoveryAnalytics,type DiscoveryAnalytics} from "@/services/task-discovery";

export function TaskDiscoveryInsights({query}:{query:string}) {
  const [data,setData]=useState<DiscoveryAnalytics|null>(null),[error,setError]=useState(""),[retry,setRetry]=useState(0);
  useEffect(()=>{const controller=new AbortController();queueMicrotask(()=>{setData(null);setError("");});void discoveryAnalytics(new URLSearchParams(query),controller.signal).then(setData).catch((cause:unknown)=>{if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Analytics unavailable.");});return()=>controller.abort();},[query,retry]);
  const empty=error?"Analytics unavailable":!data?"Loading analytics…":"No recorded observations";
  return <section className="task-discovery-insights" aria-label="Matching task statistics">
    <h2>Matching task statistics</h2><p>Complete filtered results, not just this page. Fixed and hourly compensation are reported separately.</p>
    {error?<div role="alert"><p>{error}</p><button className="button button--secondary" type="button" onClick={()=>setRetry(value=>value+1)}>Retry analytics</button></div>:!data?<p role="status">Loading analytics…</p>:<p>{data.sampleSize} matching tasks. Most requested skill: {data.skills[0]?.label??"No recorded skills"}.</p>}
    {data?.budgets.map(group=><div key={`${group.currency}-${group.budgetType}`}><h3>{group.currency} · {group.budgetType} · {group.count} recorded budgets</h3><dl className="task-summary-strip">{(["mean","median","minimum","maximum","range","q1","q3"] as const).map(key=><div key={key}><dt>{key}</dt><dd>{group[key].toLocaleString("en-PK",{maximumFractionDigits:2})}</dd></div>)}</dl><Bars title={`Budget distribution · ${group.currency} ${group.budgetType}`} x="Budget interval" y="Tasks" rows={group.histogram} empty={empty}/></div>)}
    {!data?.budgets.length&&<Bars title="Budget distribution" x="Recorded budget interval" y="Tasks" rows={[]} empty={empty}/>}
    <Bars title="Required skill frequency" x="Skill" y="Matching tasks" rows={data?.skills??[]} empty={empty}/>
    {!!data?.categories.length&&<details><summary>Category frequencies</summary><ul>{data.categories.map(row=><li key={row.label}>{row.label}: {row.value}</li>)}</ul></details>}
  </section>;
}
function Bars({title,x,y,rows,empty}:{title:string;x:string;y:string;rows:{label:string;value:number}[];empty:string}) {
  const max=Math.max(1,...rows.map(row=>row.value));
  return <figure style={{margin:"16px 0",padding:16,border:"1px solid var(--border)",borderRadius:10,background:"white"}}><figcaption>{title}</figcaption><svg viewBox="0 0 640 250" role="img" aria-label={title} style={{width:"100%",maxWidth:720,height:"auto"}}>
    {[0,1,2,3,4].map(i=><g key={i}><line x1="45" x2="620" y1={205-i*42} y2={205-i*42} stroke="var(--chart-grid)"/><text x="4" y={209-i*42} fontSize="10">{(max*i/4).toFixed(1)}</text></g>)}
    <text x="4" y="17" fontSize="11">{y}</text><text x="250" y="245" fontSize="11">{x}</text>
    {rows.map((row,i)=><rect key={row.label} x={50+i*560/rows.length} width={Math.max(2,500/rows.length)} y={205-row.value/max*168} height={row.value/max*168} fill="var(--chart-1)"><title>{row.label}: {row.value}</title></rect>)}
    {!rows.length&&<text x="170" y="120" fontSize="13">{empty}</text>}
  </svg><ul style={{display:"flex",gap:"8px 24px",flexWrap:"wrap",fontSize:".875rem"}}>{rows.map(row=><li key={row.label}>{row.label}: {row.value}</li>)}</ul></figure>;
}
