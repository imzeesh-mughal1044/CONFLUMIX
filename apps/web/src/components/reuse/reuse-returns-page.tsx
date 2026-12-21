"use client";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import {useCallback,useEffect,useState} from "react";
import {PublicShell} from "@/components/public/public-shell";
import {completeReuseReturn,decideReuseReturn,getReuseReturn,receiveReuseReturn,
  recordReuseOfflineRefund,requestReuseReturn,setReuseReturnCourier,type ReuseReturn} from "@/services/reuse-commerce-api";

const reasons=[
  ["damaged_product","Damaged item"],["description_mismatch","Description mismatch"],
  ["quality_issue","Quality issue"],["wrong_product","Wrong item"],
  ["compatibility_problem","Compatibility issue"],["missing_feature","Missing feature"],
  ["changed_mind","Changed my mind"],["other","Other"]] as const;
const date=(value:string)=>new Intl.DateTimeFormat("en-PK",{dateStyle:"medium",timeStyle:"short",timeZone:"Asia/Karachi"}).format(new Date(value));
export function ReuseReturnsPage({orderId,seller=false}:{orderId:string;seller?:boolean}){
  const [data,setData]=useState<ReuseReturn|null>(null),[loading,setLoading]=useState(true);
  const [busy,setBusy]=useState(false),[error,setError]=useState(""),[notice,setNotice]=useState("");
  const [reason,setReason]=useState("damaged_product"),[explanation,setExplanation]=useState("");
  const [decision,setDecision]=useState<"approved"|"rejected">("approved"),[decisionReason,setDecisionReason]=useState("");
  const [instructions,setInstructions]=useState(""),[courier,setCourier]=useState(""),[tracking,setTracking]=useState("");
  const [disposition,setDisposition]=useState<"restockable"|"damaged">("damaged"),[assessment,setAssessment]=useState("");
  const [conditionConfirmed,setConditionConfirmed]=useState(false),[refundMethod,setRefundMethod]=useState("");
  const [refundReference,setRefundReference]=useState("");
  const base=seller?"/dashboard/reuse/orders":"/account/reuse/orders";
  const load=useCallback(async()=>{try{setData(await getReuseReturn(orderId,seller));setError("");}
    catch(cause){setError(cause instanceof Error?cause.message:"Return details are unavailable.");}
    finally{setLoading(false)}},[orderId,seller]);
  useEffect(()=>{queueMicrotask(()=>void load())},[load]);
  async function act(action:()=>Promise<unknown>,message:string){if(busy)return;setBusy(true);setError("");
    try{await action();setNotice(message);await load()}
    catch(cause){setError(cause instanceof Error?cause.message:"Return changed; refresh and retry.")}
    finally{setBusy(false)}}
  const request=data?.request;
  return <PublicShell><main className="page-container trove-commerce reuse-returns">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href={`${base}/${orderId}`}>RELAY order</Link><span>›</span><span aria-current="page">Returns</span></nav>
    <header className="trove-commerce__heading"><p className="section-kicker">RELAY post-purchase</p><h1>Return and refund status</h1><p>Professional RELAY orders have a seven-calendar-day normal request window after confirmed delivery or handover. Defect and description claims remain reviewable after that window.</p></header>
    {error&&<p className="trove-commerce__error" role="alert">{error}</p>}{notice&&<p className="management-result" role="status">{notice}</p>}
    {loading?<p role="status">Loading return status…</p>:data&&<div className="trove-commerce__stack">
      <section className="trove-commerce__panel"><h2>Eligibility</h2><p>Order: {data.orderStatus.replaceAll("_"," ")}</p>
        {data.returnDeadline&&<p>Normal request deadline: <strong>{date(data.returnDeadline)} PKT</strong></p>}
        {!data.normalWindowOpen&&data.orderStatus==="completed"&&<p>After the normal window, select a defect, quality, wrong item, or description concern for review.</p>}
        {!seller&&!request&&data.orderStatus==="completed"&&<div className="reuse-handover__form"><label>Return reason<ThemeSelect value={reason} onChange={e=>setReason(e.target.value)}>{reasons.filter(([code])=>data.normalWindowOpen||data.lateClaimReasons.includes(code)).map(([code,label])=><option key={code} value={code}>{label}</option>)}</ThemeSelect></label><label>What happened?<textarea maxLength={2000} value={explanation} onChange={e=>setExplanation(e.target.value)}/></label><button className="button button--primary" disabled={busy} onClick={()=>void act(()=>requestReuseReturn(orderId,reason,explanation),"Return request saved.")}>Request return</button></div>}
      </section>
      {request&&<section className="trove-commerce__panel"><h2>Return request</h2><p>Status: <strong>{request.status}</strong> · Reason: {request.reasonCode.replaceAll("_"," ")}</p>
        {request.explanation&&<p>Buyer explanation: {request.explanation}</p>}{request.decisionReason&&<p>Seller decision: {request.decisionReason}</p>}{request.instructions&&<p>Return instructions: {request.instructions}</p>}
        {request.courierReference&&<p>Return courier: {request.courierName} · {request.courierReference}</p>}
        {request.assessmentNote&&<p>Receipt assessment: {request.assessmentNote} · {request.disposition}</p>}
        {request.refundState&&<p role="status">Refund: <strong>{request.refundState.replaceAll("_"," ")}</strong>. The return status alone does not confirm a refund.</p>}
        {seller&&request.status==="requested"&&<div className="reuse-handover__form"><label>Decision<ThemeSelect value={decision} onChange={e=>setDecision(e.target.value as "approved"|"rejected")}><option value="approved">Approve</option><option value="rejected">Reject</option></ThemeSelect></label><label>Decision reason<textarea maxLength={1000} value={decisionReason} onChange={e=>setDecisionReason(e.target.value)}/></label>{decision==="approved"&&<label>Return instructions<textarea maxLength={2000} value={instructions} onChange={e=>setInstructions(e.target.value)}/></label>}<button className="button button--primary" disabled={busy||decisionReason.trim().length<5||(decision==="approved"&&instructions.trim().length<5)} onClick={()=>void act(()=>decideReuseReturn(orderId,request.id,decision,decisionReason,instructions),"Return decision saved.")}>Save decision</button></div>}
        {!seller&&request.status==="approved"&&!request.courierReference&&data.orderStatus==="completed"&&<div className="reuse-handover__form"><label>Return courier<input maxLength={100} value={courier} onChange={e=>setCourier(e.target.value)}/></label><label>Return tracking reference<input maxLength={120} value={tracking} onChange={e=>setTracking(e.target.value)}/></label><button className="button button--secondary" disabled={busy||!courier.trim()||!tracking.trim()} onClick={()=>void act(()=>setReuseReturnCourier(orderId,request.id,courier,tracking),"Return tracking saved.")}>Record return tracking</button></div>}
        {seller&&request.status==="approved"&&<div className="reuse-handover__form"><label>Item assessment<ThemeSelect value={disposition} onChange={e=>setDisposition(e.target.value as "restockable"|"damaged")}><option value="damaged">Damaged or condition changed; do not restock</option><option value="restockable">Original listing condition confirmed; restock</option></ThemeSelect></label><label>Assessment note<textarea maxLength={1000} value={assessment} onChange={e=>setAssessment(e.target.value)}/></label>{disposition==="restockable"&&<label><input type="checkbox" checked={conditionConfirmed} onChange={e=>setConditionConfirmed(e.target.checked)}/> I inspected the returned item and confirm its condition still matches the listing.</label>}<button className="button button--primary" disabled={busy||assessment.trim().length<5||(disposition==="restockable"&&!conditionConfirmed)} onClick={()=>void act(()=>receiveReuseReturn(orderId,request.id,disposition,assessment,conditionConfirmed),"Returned item receipt saved.")}>Confirm returned item received</button></div>}
        {seller&&request.status==="received"&&request.refundState==="pending_offline"&&<div className="reuse-handover__form"><p>Record only an offline refund that has actually been sent. This does not send money.</p><label>Refund method<input maxLength={80} value={refundMethod} onChange={e=>setRefundMethod(e.target.value)}/></label><label>External reference<input maxLength={120} value={refundReference} onChange={e=>setRefundReference(e.target.value)}/></label><button className="button button--secondary" disabled={busy||!refundMethod.trim()||!refundReference.trim()} onClick={()=>void act(()=>recordReuseOfflineRefund(orderId,request.id,refundMethod,refundReference),"Offline refund evidence recorded.")}>Record offline refund</button></div>}
        {seller&&request.status==="received"&&request.refundState!=="pending_provider"&&request.refundState!=="pending_offline"&&<button className="button button--primary" disabled={busy} onClick={()=>void act(()=>completeReuseReturn(orderId,request.id),"Return completed.")}>Complete return</button>}
      </section>}
    </div>}
  </main></PublicShell>;
}
