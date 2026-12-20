"use client";

import Link from "next/link";
import { useCallback, useEffect, useRef, useState } from "react";
import { taskRequest } from "@/services/task-api";
import { taskWorkroomEvent } from "@/services/task-execution-api";
import { forgeMoney } from "@/lib/forge-pricing";

type Attempt={id:string;state:string;tracker:string|null;startedAt:string;verifiedAt:string|null;failureCode:string|null};
type Snapshot={assignmentId:string;taskTitle:string;publisherName:string;solverName:string;
  agreedCompensation:number|null;eligible:boolean;canPay:boolean;canResume:boolean;canVerify:boolean;providerConfigured:boolean;
  payment:null|{id:string;state:string;amountMinor:number;createdAt:string;updatedAt:string;attempts:Attempt[]}};
const labels:Record<string,string>={not_started:"Not started",pending_sandbox:"Awaiting Sandbox confirmation",
  sandbox_confirmed:"Sandbox payment verified",sandbox_failed:"Session failed",sandbox_cancelled:"Session cancelled",
  sandbox_expired:"Session expired",reconciliation_required:"Reconciliation required"};

export function TaskPaymentPanel({taskId,contributorRole}:{taskId:string;contributorRole?:"publisher"|"solver"}){
 const [data,setData]=useState<Snapshot|null>(null),[error,setError]=useState(""),[busy,setBusy]=useState(false);
 const inFlight=useRef(false),refreshing=useRef<number|null>(null),generation=useRef({value:0});
 const refresh=useCallback(async()=>{
  if(refreshing.current!==null)return;
  const current=++generation.current.value;
  refreshing.current=current;
  try{const value=await taskRequest<Snapshot>(`/api/tasks/${taskId}/payment`);if(current===generation.current.value){setData(value);setError("");}}
  catch(e){if(current===generation.current.value)setError(e instanceof Error?e.message:"Payment status unavailable.");}
  finally{if(refreshing.current===current)refreshing.current=null;}
 },[taskId]);
 useEffect(()=>{
  const sequence=generation.current;
  const load=()=>{if(!document.hidden)void refresh();};queueMicrotask(()=>void refresh());
  const timer=setInterval(load,25000);window.addEventListener("focus",load);window.addEventListener(taskWorkroomEvent,load);
  return()=>{sequence.value++;refreshing.current=null;clearInterval(timer);window.removeEventListener("focus",load);window.removeEventListener(taskWorkroomEvent,load);};
 },[refresh]);
 const act=useCallback(async(operation:"verify"|"checkout")=>{
  if(inFlight.current)return;inFlight.current=true;setBusy(true);setError("");
  try{
   const result=await taskRequest<Snapshot|{checkoutUrl:string}>(`/api/tasks/${taskId}/payment/${operation}`,{method:"POST"});
   if("checkoutUrl" in result){
    const url=new URL(result.checkoutUrl);
    if(url.origin!=="https://sandbox.api.getsafepay.com"||url.pathname!=="/embedded/")throw new Error("Checkout address could not be verified.");
    window.location.assign(url.href);
   }else setData(result);
  }catch(e){setError(e instanceof Error?e.message:"The payment action failed. Refresh status before retrying.");}
  finally{inFlight.current=false;setBusy(false);}
 },[taskId]);
 useEffect(()=>{
  if(new URLSearchParams(window.location.search).get("verifyPayment")==="1"){
   const url=new URL(window.location.href);url.searchParams.delete("verifyPayment");window.history.replaceState(null,"",url);
   queueMicrotask(()=>void act("verify"));
  }
 },[act]);
 const payment=data?.payment;
 return <section className="workroom-panel" id="payment" aria-labelledby="forge-payment-title" aria-busy={busy}>
  <p className="section-kicker">Safepay Sandbox</p><h2 id="forge-payment-title">Task payment</h2>
  {!data&&!error&&<p role="status">Loading payment status…</p>}
  {error&&<p className="field-error" role="alert">{error}</p>}
  {data&&<>
   <p><strong>{data.taskTitle}</strong></p><p>Publisher: {data.publisherName} · Solver: {data.solverName}</p>
   <p>Assignment reference: <span className="forge-payment-reference">{data.assignmentId}</span></p>
   <p>Agreed compensation: <strong>{data.agreedCompensation===null?"Not recorded":forgeMoney.format(data.agreedCompensation)}</strong></p>
   <p role="status">{labels[payment?.state??"not_started"]??"Payment status unavailable"}</p>
   {!data.eligible&&<p>Payment becomes available after the publisher accepts the submitted deliverable.</p>}
   {!data.providerConfigured&&<p>Safepay Sandbox is temporarily unavailable.</p>}
   {payment?.state==="reconciliation_required"&&<p>The previous attempt may still settle. Contact the platform team if checking status does not resolve it.</p>}
   <div className="task-hero__actions">
    {(data.canPay||data.canResume)&&<button type="button" className="button button--primary" disabled={busy} onClick={()=>void act("checkout")}>{busy?"Please wait…":data.canResume?"Resume Safepay checkout":"Pay with Safepay"}</button>}
    {data.canVerify&&<button type="button" className="button button--secondary" disabled={busy} onClick={()=>void act("verify")}>Check payment status</button>}
   </div>
   {payment&&<>
    <p>Payment reference: <span className="forge-payment-reference">{payment.id}</span><br/>Updated: <time dateTime={payment.updatedAt}>{new Date(payment.updatedAt).toLocaleString()}</time></p>
    <details><summary>Payment attempt history ({payment.attempts.length})</summary>{payment.attempts.map(attempt=><article key={attempt.id}>
     <p><strong>{attempt.state.replaceAll("_"," ")}</strong> · <time dateTime={attempt.startedAt}>{new Date(attempt.startedAt).toLocaleString()}</time></p>
     <p className="forge-payment-reference">Attempt: {attempt.id}{attempt.tracker&&<><br/>Provider reference: {attempt.tracker}</>}</p>
     {attempt.verifiedAt&&<p>Verified: {new Date(attempt.verifiedAt).toLocaleString()}</p>}
     {attempt.failureCode&&<p>Review reason: {attempt.failureCode.replaceAll("_"," ")}</p>}
    </article>)}</details>
   </>}
   {data.eligible&&contributorRole&&<p><Link className="button button--secondary" href={`/dashboard/tasks/${contributorRole}/haven?tab=financial&assignmentId=${data.assignmentId}`}>Optional HAVEN contribution</Link> · Separate voluntary support; task compensation remains unchanged.</p>}
   <p>Task completion and payment are separate. A verified Sandbox payment is a test transaction; it does not represent a payout to the solver.</p>
  </>}
  <button type="button" className="button button--secondary" disabled={busy} onClick={()=>void refresh()}>Refresh payment status</button>
 </section>;
}
