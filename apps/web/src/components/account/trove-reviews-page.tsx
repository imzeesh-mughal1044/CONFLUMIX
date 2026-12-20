"use client";
import {promptAction} from "@/components/system/feedback-provider";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { authSessionEvent, readAuthSession } from "@/lib/auth";
import { listMyTroveReviews,listReviewOpportunities,listSellerTroveReviews,listMyTroveReturns,requestTroveReturn,submitTroveReview,trackTroveReturn,
  type ReviewOpportunity,type SubmittedReview,type SellerTroveReview,type TroveReturn } from "@/services/trove-commerce-api";

type Tab="received"|"submitted"|"pending"|"returns";
const tabs:Record<Tab,string>={received:"Reviews received",submitted:"Reviews submitted",pending:"Review opportunities",returns:"Return requests"};
const reasons=[
  ["wrong_size","Wrong size"],["compatibility_problem","Compatibility issue"],
  ["description_mismatch","Description mismatch"],["wrong_product","Wrong product"],
  ["damaged_product","Damaged product"],["quality_issue","Quality issue"],
  ["missing_feature","Missing feature"],["changed_mind","Changed mind"],["other","Other"]
] as const;
const eligibility:Record<string,string>={reviewed:"Already reviewed",awaiting_delivery:"Available after delivery is completed",payment_unverified:"Payment has not been verified",listing_unavailable:"Product listing is unavailable"};

export function TroveReviewsPage(){
  const router=useRouter(),params=useSearchParams();
  const requested=params.get("tab"),tab:Tab=requested==="submitted"||requested==="pending"||requested==="returns"?requested:"received";
  const [ready,setReady]=useState(false),[loading,setLoading]=useState(true),[busy,setBusy]=useState(false);
  const [error,setError]=useState(""),[message,setMessage]=useState("");
  const [opportunities,setOpportunities]=useState<ReviewOpportunity[]>([]);
  const [submitted,setSubmitted]=useState<SubmittedReview[]>([]);
  const [received,setReceived]=useState<SellerTroveReview[]>([]);
  const [returns,setReturns]=useState<TroveReturn[]>([]);
  const [selected,setSelected]=useState<ReviewOpportunity|null>(null);
  const [rating,setRating]=useState(5),[comment,setComment]=useState("");
  const [returnFor,setReturnFor]=useState<ReviewOpportunity|null>(null);
  const [reason,setReason]=useState(""),[explanation,setExplanation]=useState(""),[returnQuantity,setReturnQuantity]=useState(1);
  const requestVersion=useRef(0);
  const refresh=useCallback(async()=>{const version=++requestVersion.current;setLoading(true);const results=await Promise.allSettled([
    listReviewOpportunities(),listMyTroveReviews(),listSellerTroveReviews(),listMyTroveReturns()]);
    if(version!==requestVersion.current)return;
    if(results[0].status==="fulfilled")setOpportunities(results[0].value.items);
    if(results[1].status==="fulfilled")setSubmitted(results[1].value.items);
    if(results[2].status==="fulfilled")setReceived(results[2].value.items);
    if(results[3].status==="fulfilled")setReturns(results[3].value.items);
    setError(results[0].status==="rejected"||results[1].status==="rejected"||results[3].status==="rejected"?
      "Some post-purchase records could not be loaded. Try again.":"");setLoading(false);
  },[]);
  useEffect(()=>{let active=true;const versionRef=requestVersion;
    const reload=()=>{++requestVersion.current;setOpportunities([]);setSubmitted([]);setReceived([]);setReturns([]);
      setSelected(null);setReturnFor(null);setReady(false);
      void readAuthSession().then(session=>{if(!active)return;
        if(!session){router.replace("/auth/login?next=%2Faccount%2Freviews");return}
        setReady(true);void refresh()})};
    queueMicrotask(reload);window.addEventListener(authSessionEvent,reload);
    return()=>{active=false;++versionRef.current;window.removeEventListener(authSessionEvent,reload)}},[router,refresh]);
  async function sendReview(){if(!selected||busy)return;setBusy(true);setError("");setMessage("");
    try{await submitTroveReview(selected.orderId,selected.itemId,rating,comment);
      setSelected(null);setComment("");setMessage("Your verified-purchase review was published.");await refresh();}
    catch(cause){setError(cause instanceof Error?cause.message:"Review could not be saved.")}
    finally{setBusy(false)}}
  async function sendReturn(){if(!returnFor||busy)return;setBusy(true);setError("");setMessage("");
    try{await requestTroveReturn(returnFor.orderId,returnFor.itemId,reason,explanation,returnQuantity);
      setReturnFor(null);setExplanation("");setReason("");setMessage("Return request recorded. The seller will review it; no refund or physical return has occurred.");await refresh();}
    catch(cause){setError(cause instanceof Error?cause.message:"Return request could not be saved.")}
    finally{setBusy(false)}}
  async function saveTracking(item:TroveReturn){const courier=await promptAction("Return courier name:");if(!courier?.trim())return;
    const reference=await promptAction("Return tracking reference:");if(!reference?.trim())return;
    setBusy(true);setError("");try{await trackTroveReturn(item.id,courier.trim(),reference.trim());await refresh();setMessage("Return courier reference saved and seller notified.")}
    catch(cause){setError(cause instanceof Error?cause.message:"Tracking could not be saved.")}finally{setBusy(false)}}
  if(!ready)return <PublicShell><main className="page-container" role="status">Loading account…</main></PublicShell>;
  const requestedItemIds=new Set(returns.map(item=>item.itemId));
  return <PublicShell><main className="account-reviews-page"><div className="page-container">
    <header className="account-records-hero"><div><p className="section-kicker">Shared account</p><h1>Reviews &amp; Feedback</h1>
      <p>Verified TROVE purchases and recorded post-purchase requests.</p></div>
      <Link className="button button--secondary" href="/account/orders">Orders &amp; transactions</Link></header>
    {message&&<p className="management-result" role="status">{message}</p>}
    {error&&<p className="trove-commerce__error" role="alert">{error}</p>}
    <nav className="account-records-tabs" aria-label="Review sections">{(Object.keys(tabs) as Tab[]).map(id=><button key={id}
      type="button" className={tab===id?"is-active":""} aria-current={tab===id?"page":undefined}
      onClick={()=>router.replace(`/account/reviews/trove?tab=${id}`,{scroll:false})}>{tabs[id]}</button>)}</nav>
    {loading?<p role="status">Loading post-purchase records…</p>:<>
      {tab==="pending"&&<section className="post-purchase-list" aria-label="Review opportunities">
        {opportunities.length===0?<p className="account-record-empty">No purchased items are available yet.</p>:
          opportunities.map(item=><article key={item.itemId}><div><strong>{item.title}</strong><small>Order {item.orderReference}</small>
            <p>{item.eligibility==="eligible"?"Delivered purchase · eligible for review":eligibility[item.eligibility]}</p></div>
            <div className="post-purchase-actions"><Link href={`/account/orders/${item.orderId}`}>Order details</Link>
              {item.eligibility==="eligible"&&<button type="button" className="button button--primary" onClick={()=>{setSelected(item);setReturnFor(null)}}>Write review</button>}
              {(item.eligibility==="eligible"||item.eligibility==="reviewed")&&item.returnDeadlineUtc&&<small>Return deadline: {new Intl.DateTimeFormat("en-PK",{dateStyle:"medium",timeStyle:"short",timeZone:"Asia/Karachi"}).format(new Date(item.returnDeadlineUtc))} PKT</small>}
              {(item.eligibility==="eligible"||item.eligibility==="reviewed")&&item.returnRequestWindowOpen&&!requestedItemIds.has(item.itemId)&&<button type="button" className="button button--secondary" onClick={()=>{setReturnFor(item);setReturnQuantity(1);setSelected(null)}}>Request return</button>}</div></article>)}</section>}
      {tab==="submitted"&&<section className="post-purchase-list" aria-label="Submitted reviews">
        {submitted.length===0?<p className="account-record-empty">You have not submitted a TROVE review.</p>:submitted.map(item=><article key={item.id}>
          <div><strong>{item.title}</strong><small>{item.rating} of 5 · {item.status} · verified purchase</small><p>{item.comment||"No written comment"}</p></div>
          {item.productId&&<Link href={`/new-products/${item.productId}`}>View product</Link>}</article>)}</section>}
      {tab==="received"&&<section className="post-purchase-list" aria-label="Received reviews">
        {received.length===0?<p className="account-record-empty">No TROVE customer reviews have been received.</p>:received.map(item=><article key={item.id}>
          <div><strong>{item.title}</strong><small>{item.rating} of 5 · {item.displayName} · {item.status}</small><p>{item.comment||"No written comment"}</p></div>
          {item.productId&&<Link href={`/new-products/${item.productId}`}>View product</Link>}</article>)}</section>}
      {tab==="returns"&&<section className="post-purchase-list" aria-label="Return requests">
        {returns.length===0?<p className="account-record-empty">No TROVE return requests have been submitted.</p>:returns.map(item=><article key={item.id}>
          <div><strong>{item.title}</strong><small>{item.reasonCode.replaceAll("_"," ")} · {item.status}</small>
            <p>{item.explanation||"No additional explanation"}</p>{item.decisionReason&&<p>Seller decision: {item.decisionReason}</p>}
            {item.instructions&&<p><strong>Return instructions:</strong> {item.instructions}</p>}
            {item.trackingReference&&<p>Manual courier: {item.courierName} · {item.trackingReference}</p>}
            {item.receivedAt&&<p>Seller confirmed receipt · {item.disposition} · {item.restockQuantity??0} unit(s) restocked.</p>}
            <p>Refund: {item.refundState.replaceAll("_"," ")}</p>
            {item.history.length>0&&<ol className="post-purchase-history">{item.history.map((event,index)=><li key={`${event.occurredAt}-${index}`}>
              <strong>{event.toStatus.replaceAll("_"," ")}</strong><time dateTime={event.occurredAt}>{new Date(event.occurredAt).toLocaleDateString()}</time>
              {event.note&&<span>{event.note}</span>}</li>)}</ol>}</div>
          <div className="post-purchase-actions"><Link href={`/account/orders/${item.orderId}`}>View order</Link>{item.status==="approved"&&!item.trackingReference&&<button className="button button--secondary" disabled={busy} onClick={()=>void saveTracking(item)}>Add return courier reference</button>}</div></article>)}</section>}
    </>}
    {selected&&<section className="post-purchase-form" aria-label="Write a review"><h2>Review {selected.title}</h2>
      <p>Verified purchase from order {selected.orderReference}. One review is allowed for this purchased item.</p>
      <div className="review-star-field"><span id="trove-review-rating-label">Rating (required)</span><div className="review-star-picker" role="radiogroup" aria-labelledby="trove-review-rating-label" onKeyDown={event=>{if(event.key==="ArrowRight"||event.key==="ArrowUp"){event.preventDefault();setRating(value=>Math.min(5,value+1))}else if(event.key==="ArrowLeft"||event.key==="ArrowDown"){event.preventDefault();setRating(value=>Math.max(1,value-1))}else if(event.key==="Home"){event.preventDefault();setRating(1)}else if(event.key==="End"){event.preventDefault();setRating(5)}}}>{[1,2,3,4,5].map(value=><button key={value} type="button" role="radio" aria-checked={rating===value} aria-label={`${value} ${value===1?"star":"stars"}`} className={value<=rating?"is-selected":""} onClick={()=>setRating(value)}>★</button>)}</div><small>{rating} of 5 stars selected</small></div>
      <label>Written feedback (optional)<textarea value={comment} maxLength={2000} rows={5} onChange={event=>setComment(event.target.value)}/></label>
      <div><button type="button" className="button button--primary" disabled={busy} onClick={()=>void sendReview()}>{busy?"Saving…":"Publish review"}</button>
        <button type="button" className="button button--secondary" disabled={busy} onClick={()=>setSelected(null)}>Cancel</button></div></section>}
    {returnFor&&<section className="post-purchase-form" aria-label="Request a return"><h2>Request a return for {returnFor.title}</h2>
      <p>This records a request for seller review. It does not confirm a physical return or refund.</p>
      <label>Reason<ThemeSelect value={reason} onChange={event=>setReason(event.target.value)}><option value="">Choose a reason</option>{reasons.map(([code,label])=><option key={code} value={code}>{label}</option>)}</ThemeSelect></label>
      <label>Quantity<ThemeSelect value={returnQuantity} onChange={event=>setReturnQuantity(Number(event.target.value))}>{Array.from({length:returnFor.quantity},(_,index)=>index+1).map(value=><option key={value} value={value}>{value}</option>)}</ThemeSelect></label>
      <label>Explanation{reason==="other"?" (required)":" (optional)"}<textarea value={explanation} maxLength={2000} rows={4} onChange={event=>setExplanation(event.target.value)}/></label>
      <div><button type="button" className="button button--primary" disabled={busy||!reason||(reason==="other"&&!explanation.trim())} onClick={()=>void sendReturn()}>{busy?"Saving…":"Submit request"}</button>
        <button type="button" className="button button--secondary" disabled={busy} onClick={()=>setReturnFor(null)}>Cancel</button></div></section>}
  </div></main></PublicShell>;
}
