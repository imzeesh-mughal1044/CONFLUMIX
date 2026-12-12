"use client";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthSession } from "@/lib/auth";
import { getTaskFeedback, type FeedbackTab, type TaskFeedbackPage } from "@/services/task-feedback-api";
import { ForgeFeedbackContent } from "./forge-feedback-content";

const tabs: Record<FeedbackTab,string> = { received: "Reviews Received", submitted: "Reviews Submitted", pending: "Pending Review Requests" };
export function ReviewsPage({basePath="/account/reviews"}:{basePath?:string}={}) {
  const router=useRouter(), params=useSearchParams();
  const requested=params.get("tab"),tab:FeedbackTab=requested==="submitted"||requested==="pending"?requested:"received";
  const requestedPage=Number(params.get("page")||1),page=Number.isInteger(requestedPage)&&requestedPage>=1&&requestedPage<=10000?requestedPage:1;
  const [ready,setReady]=useState(false),[data,setData]=useState<TaskFeedbackPage|null>(null),[loading,setLoading]=useState(true),[error,setError]=useState("");
  const requestSequence=useRef(0);
  useEffect(()=>{let active=true;void readAuthSession().then(session=>{if(!active)return;if(!session){router.replace(`/auth/login?next=${encodeURIComponent(basePath)}`);return;}setReady(true);});return()=>{active=false;};},[router,basePath]);
  const load=useCallback(async(signal?:AbortSignal)=>{const sequence=++requestSequence.current;const current=()=>!signal?.aborted&&sequence===requestSequence.current;setLoading(true);setError("");setData(null);try{const result=await getTaskFeedback(tab,page,signal);if(current())setData(result);}catch(cause){if(current())setError(cause instanceof Error?cause.message:"Feedback could not be loaded.");}finally{if(current())setLoading(false);}},[tab,page]);
  useEffect(()=>{if(!ready)return;const controller=new AbortController();queueMicrotask(()=>{if(!controller.signal.aborted)void load(controller.signal);});const refresh=()=>void load(controller.signal);window.addEventListener("focus",refresh);return()=>{controller.abort();requestSequence.current++;window.removeEventListener("focus",refresh);};},[ready,load]);
  const navigate=(section:FeedbackTab,nextPage=1)=>router.replace(`${basePath}?tab=${section}&page=${nextPage}`,{scroll:false});
  if(!ready)return <PublicShell><div className="route-loading" role="status">Loading reviews...</div></PublicShell>;
  return <PublicShell><main className="account-reviews-page"><div className="page-container">
    <header className="account-records-hero"><div><p className="section-kicker">Shared account</p><h1>Reviews &amp; Feedback</h1><p>View feedback associated with your completed FORGE assignments.</p></div><Link className="button button--secondary" href="/account/orders">View Orders &amp; Transactions</Link></header>
    <section className="reviews-boundary"><strong>FORGE task feedback</strong><p>Valid completed-task FORGE feedback is published immediately. Reviews from other marketplaces are not available here yet.</p></section>
    <nav className="account-records-tabs" aria-label="Review sections">{(Object.entries(tabs) as [FeedbackTab,string][]).map(([id,label])=><button key={id} type="button" aria-current={tab===id?"page":undefined} onClick={()=>navigate(id)}>{label}<span>{data?data.counts[id]:"-"}</span></button>)}</nav>
    <button className="button button--secondary" type="button" disabled={loading} onClick={()=>void load()}>Refresh feedback</button>
    <ForgeFeedbackContent data={data} tab={tab} loading={loading} error={error} onRetry={()=>void load()}/>
    {data&&data.total>data.pageSize&&<nav className="account-records-tabs" aria-label="Feedback pages"><button type="button" disabled={loading||page<=1} onClick={()=>navigate(tab,page-1)}>Previous</button><span>Page {page} of {Math.ceil(data.total/data.pageSize)}</span><button type="button" disabled={loading||page*data.pageSize>=data.total} onClick={()=>navigate(tab,page+1)}>Next</button></nav>}
  </div></main></PublicShell>;
}
