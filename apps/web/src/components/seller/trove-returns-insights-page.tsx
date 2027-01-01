"use client";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import { useEffect,useMemo,useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { getTroveReturnAnalysis,listSellerTroveReturns,type ReturnAnalysis,type TroveReturn } from "@/services/trove-commerce-api";

const reasons=["wrong_size","compatibility_problem","description_mismatch","wrong_product","damaged_product","quality_issue","missing_feature","changed_mind","other"];
const label=(value:string)=>value.replaceAll("_"," ");

export function TroveReturnsInsightsPage(){
  const [data,setData]=useState<ReturnAnalysis|null>(null),[returns,setReturns]=useState<TroveReturn[]>([]);
  const [reason,setReason]=useState(""),[from,setFrom]=useState(""),[to,setTo]=useState("");
  const [loading,setLoading]=useState(true),[error,setError]=useState("");
  useEffect(()=>{let active=true;queueMicrotask(()=>setLoading(true));
    void Promise.all([getTroveReturnAnalysis({reason,from,to}),listSellerTroveReturns()]).then(([analysis,records])=>{
      if(active){setData(analysis);setReturns(records.items);setError("")}})
      .catch(cause=>{if(active)setError(cause instanceof Error?cause.message:"Return analysis is unavailable.")})
      .finally(()=>{if(active)setLoading(false)});return()=>{active=false}},[reason,from,to]);
  const categories=useMemo(()=>[...new Set(data?.categoryReason.map(item=>item.category)??[])], [data]);
  const heatReasons=useMemo(()=>[...new Set(data?.categoryReason.map(item=>item.reason)??[])], [data]);
  const maxHeat=Math.max(1,...(data?.categoryReason.map(item=>item.count)??[]));
  const trend=data?.monthlyTrend??[],maxTrend=Math.max(1,...trend.map(item=>item.count));
  const line=trend.map((item,index)=>`${trend.length===1?50:index/(trend.length-1)*100},${100-item.count/maxTrend*85}`).join(" ");
  return <PublicShell><main className="page-container returns-page"><header className="returns-header"><div><p className="section-kicker">TROVE Seller Center</p>
    <h1>Returns &amp; insights</h1><p>Descriptive evidence from persisted requests for your store.</p></div>
    <Link className="button button--secondary" href="/dashboard/new-products/reviews">Manage requests</Link></header>
    <section className="returns-panel post-purchase-filters" aria-label="Analysis filters"><label>Reason<ThemeSelect value={reason} onChange={event=>setReason(event.target.value)}>
      <option value="">All reasons</option>{reasons.map(value=><option key={value} value={value}>{label(value)}</option>)}</ThemeSelect></label>
      <label>From<input type="date" value={from} max={to||undefined} onChange={event=>setFrom(event.target.value)}/></label>
      <label>To<input type="date" value={to} min={from||undefined} onChange={event=>setTo(event.target.value)}/></label></section>
    {loading&&<p role="status">Calculating return insights…</p>}
    {error&&<p className="trove-commerce__error" role="alert">{error} No zero-activity conclusion is drawn.</p>}
    {!loading&&!error&&data&&<><section className="returns-metrics" aria-label="Return measures">
      <article><span>Recorded requests</span><strong>{data.requestCount}</strong></article>
      <article><span>Completed physical returns</span><strong>{data.returnedOrderCount}</strong></article>
      <article><span>Completed-order cohort</span><strong>{data.completedOrderCount}</strong></article>
      <article><span>Completed return rate</span><strong>{data.returnRate===null?"Unavailable":`${data.returnRate.toFixed(1)}%`}</strong></article>
    </section><p className="insight-note">A request or approval does not count as a completed return. Rate denominator: distinct completed orders in the selected date period. Multiple reasons from one order count separately in frequency, but once in the return rate.</p>
      <section className="returns-panel"><p className="section-kicker">Reason frequency</p><h2>Recorded reasons and cumulative share</h2>
        <div className="return-pareto" role="img" aria-label={data.requestCount?"Return reasons by frequency with cumulative percentage":"Return-reason chart with no observations"}>
          {data.pareto.length?data.pareto.map(item=><div key={item.reason}><span>{label(item.reason)}</span><div><i style={{width:`${item.percentage}%`}}/></div>
            <strong>{item.count}</strong><small>{item.cumulativePercentage.toFixed(1)}% cumulative</small></div>):<p>No recorded return reasons in this filter.</p>}</div>
        <p>{data.mostFrequentReason?`Most frequent: ${label(data.mostFrequentReason)}.`:"Most frequent reason unavailable."}</p></section>
      <section className="returns-panel"><p className="section-kicker">Category pattern</p><h2>Category × reason frequency</h2>
        {categories.length?<div className="return-heatmap"><table><thead><tr><th>Category</th>{heatReasons.map(value=><th key={value}>{label(value)}</th>)}</tr></thead><tbody>
          {categories.map(category=><tr key={category}><th>{category}</th>{heatReasons.map(value=>{const count=data.categoryReason.find(item=>item.category===category&&item.reason===value)?.count??0;
            return <td key={value} style={{backgroundColor:`var(--heat-${1+Math.min(4,Math.floor(count/maxHeat*4))})`}}><span className="heatmap-value">{count}</span></td>})}</tr>)}</tbody></table></div>:<p>No category and reason observations. The chart will populate after supported requests are recorded.</p>}
        <p className="insight-note">Cell values are request counts. Colour intensity is relative to the largest observed cell.</p></section>
      <section className="returns-panel"><p className="section-kicker">Time evidence</p><h2>Monthly request activity</h2>
        <div className="return-line" role="img" aria-label={trend.length?"Monthly return request counts":"Monthly return chart with no observations"}>
          {trend.length?<><svg viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden="true"><polyline points={line} fill="none" stroke="currentColor" strokeWidth="2" vectorEffect="non-scaling-stroke"/></svg>
            <div>{trend.map(item=><span key={item.period}>{item.period}: {item.count}</span>)}</div></>:<p>No monthly observations.</p>}</div></section>
      <section className="returns-panel"><p className="section-kicker">Category rates</p><h2>Completed returns by category</h2>
        {data.categoryRates.length?<div className="post-purchase-list">{data.categoryRates.map(item=><article key={item.category}><strong>{item.category}</strong>
          <span>{item.returnedOrders} completed returns / {item.completedOrders} completed orders · {item.returnRate===null?"Unavailable":`${item.returnRate.toFixed(1)}%`}</span></article>)}</div>:<p>No completed-order category cohort is available.</p>}</section>
      <section className="returns-panel"><p className="section-kicker">Recent requests</p><h2>Latest persisted records</h2>
        <div className="post-purchase-list">{returns.length?returns.map(item=><article key={item.id}><div><strong>{item.title}</strong>
          <small>{label(item.reasonCode)} · {item.status}</small></div><Link href={`/dashboard/new-products/orders/${item.orderId}`}>View order</Link></article>):<p>No requests recorded.</p>}</div>
        <p className="insight-note">Showing at most the latest 100 seller-scoped requests; analytical totals use up to 20,000 rows per source.</p></section>
    </>}
  </main></PublicShell>;
}
