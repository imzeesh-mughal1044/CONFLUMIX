"use client";
import {promptAction,confirmAction} from "@/components/system/feedback-provider";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import { useCallback,useEffect,useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { listAllOwnedProducts } from "@/services/product-api";
import { completeTroveReturn,decideTroveReturn,listSellerTroveReturns,listSellerTroveReviews,receiveTroveReturn,
  type SellerTroveReview,type TroveReturn } from "@/services/trove-commerce-api";

export function TroveFeedbackPage(){
  const [reviews,setReviews]=useState<SellerTroveReview[]>([]),[returns,setReturns]=useState<TroveReturn[]>([]);
  const [rating,setRating]=useState(0),[page,setPage]=useState(1),[hasMore,setHasMore]=useState(false);
  const [productId,setProductId]=useState(""),[products,setProducts]=useState<{id:string;title:string}[]>([]);
  const [busy,setBusy]=useState(false),[loading,setLoading]=useState(true),[error,setError]=useState(""),[notice,setNotice]=useState("");
  const load=useCallback(async()=>{setLoading(true);const results=await Promise.allSettled([listSellerTroveReviews({rating,page,productId:productId||undefined}),listSellerTroveReturns()]);
    if(results[0].status==="fulfilled"){setReviews(results[0].value.items);setHasMore(results[0].value.hasMore)}
    if(results[1].status==="fulfilled")setReturns(results[1].value.items);
    setError(results.some(result=>result.status==="rejected")?"Feedback or return records could not be loaded.":"");setLoading(false)},[rating,page,productId]);
  useEffect(()=>{queueMicrotask(()=>void load())},[load]);
  useEffect(()=>{let active=true;void listAllOwnedProducts().then(rows=>{if(active)setProducts(rows.map(item=>({id:item.id,title:item.title})))}).catch(()=>{});return()=>{active=false}},[]);
  async function decide(item:TroveReturn,decision:"approved"|"rejected"){
    const reason=await promptAction(`Explain why this return request is ${decision}:`);
    if(!reason?.trim()||busy)return;setBusy(true);setNotice("");setError("");
    const instructions=decision==="approved"?await promptAction("Return instructions for the buyer (optional):")??"":"";
    try{await decideTroveReturn(item.id,decision,reason.trim(),instructions);setNotice(`Return request ${decision}. The buyer was notified. No refund or physical return was recorded.`);await load()}
    catch(cause){setError(cause instanceof Error?cause.message:"Decision could not be recorded.")}
    finally{setBusy(false)}}
  async function receive(item:TroveReturn){if(busy)return;const choice=await promptAction("Physical receipt assessment: type restockable or damaged");
    if(choice!=="restockable"&&choice!=="damaged")return;const note=await promptAction("Assessment note (optional):")??"";
    if(!await confirmAction(`Confirm actual receipt of ${item.quantity} unit(s) as ${choice}? ${choice==="restockable"?"Available stock will increase exactly once.":"No stock will be restored."} Refund handling remains separate.`))return;
    setBusy(true);setError("");try{await receiveTroveReturn(item.id,choice,note);await load();setNotice("Physical return receipt and disposition saved. Review refund state before completion.")}
    catch(cause){setError(cause instanceof Error?cause.message:"Receipt could not be recorded.")}finally{setBusy(false)}}
  async function complete(item:TroveReturn){if(busy||!await confirmAction("Complete this physically received return after any refund is resolved?"))return;
    setBusy(true);setError("");try{await completeTroveReturn(item.id);await load();setNotice("Return completed.")}
    catch(cause){setError(cause instanceof Error?cause.message:"Return could not be completed.")}finally{setBusy(false)}}
  return <PublicShell><main className="page-container orders-page"><header className="orders-header"><div><p className="section-kicker">TROVE Seller Center</p>
    <h1>Customer feedback</h1><p>Verified purchase reviews and return requests for your store.</p></div></header>
    {notice&&<p className="management-result" role="status">{notice}</p>}{error&&<p className="trove-commerce__error" role="alert">{error}</p>}
    <section className="order-panel"><div className="product-reviews__heading"><div><p className="section-kicker">Reviews</p><h2>Product feedback</h2></div>
      <div className="product-reviews__filters"><label>Product<ThemeSelect value={productId} onChange={event=>{setPage(1);setProductId(event.target.value)}}>
        <option value="">All products</option>{products.map(item=><option key={item.id} value={item.id}>{item.title}</option>)}</ThemeSelect></label>
      <label>Rating <ThemeSelect value={rating} onChange={event=>{setPage(1);setRating(Number(event.target.value))}}>
        <option value={0}>All ratings</option>{[5,4,3,2,1].map(value=><option key={value} value={value}>{value} stars</option>)}</ThemeSelect></label></div></div>
      {loading?<p role="status">Loading feedback…</p>:<div className="post-purchase-list">{reviews.length===0?<p>No reviews match this filter.</p>:
        reviews.map(item=><article key={item.id}><div><strong>{item.title}</strong><small>{item.rating} of 5 · {item.displayName} · {item.status}</small>
          <p>{item.comment||"Rating only"}</p></div>{item.productId&&<Link href={`/new-products/${item.productId}`}>View product</Link>}</article>)}</div>}
      <div className="product-reviews__pages"><button className="button button--secondary" disabled={page===1} onClick={()=>setPage(page-1)}>Previous</button>
        <span>Page {page}</span><button className="button button--secondary" disabled={!hasMore} onClick={()=>setPage(page+1)}>Next</button></div></section>
    <section className="order-panel"><p className="section-kicker">Post-purchase</p><h2>Return requests</h2>
      <p>A request or seller approval does not prove a physical return or refund.</p>
      {loading?<p role="status">Loading requests…</p>:<div className="post-purchase-list">{returns.length===0?<p>No recorded return requests.</p>:
        returns.map(item=><article key={item.id}><div><strong>{item.title}</strong><small>{item.reasonCode.replaceAll("_"," ")} · {item.status} · quantity {item.quantity}</small>
          {item.explanation&&<p>{item.explanation}</p>}{item.decisionReason&&<p>Decision: {item.decisionReason}</p>}
          {item.instructions&&<p>Instructions: {item.instructions}</p>}{item.trackingReference&&<p>Buyer return tracking: {item.courierName} · {item.trackingReference}</p>}
          {item.receivedAt&&<p>Received {new Date(item.receivedAt).toLocaleDateString("en-PK")} · {item.disposition} · {item.restockQuantity??0} restocked</p>}
          <p>Refund: {item.refundState.replaceAll("_"," ")}</p>
          {item.history.length>0&&<ol className="post-purchase-history">{item.history.map((event,index)=><li key={`${event.occurredAt}-${index}`}>
            <strong>{event.toStatus.replaceAll("_"," ")}</strong><time dateTime={event.occurredAt}>{new Date(event.occurredAt).toLocaleDateString()}</time>
            {event.note&&<span>{event.note}</span>}</li>)}</ol>}</div>
          <div className="post-purchase-actions"><Link href={`/dashboard/new-products/orders/${item.orderId}`}>View order</Link>
            {item.status==="requested"&&<><button className="button button--secondary" disabled={busy} onClick={()=>void decide(item,"approved")}>Approve request</button>
              <button className="button button--secondary" disabled={busy} onClick={()=>void decide(item,"rejected")}>Reject request</button></>}
            {item.status==="approved"&&<button className="button button--secondary" disabled={busy} onClick={()=>void receive(item)}>Confirm physical receipt</button>}
            {item.status==="received"&&item.refundState!=="pending_provider"&&item.refundState!=="pending_offline"&&<button className="button button--secondary" disabled={busy} onClick={()=>void complete(item)}>Complete return</button>}
            {item.refundState==="pending_offline"&&<Link href={`/dashboard/new-products/orders/${item.orderId}`}>Record offline refund in order</Link>}</div></article>)}</div>}
    </section></main></PublicShell>;
}
