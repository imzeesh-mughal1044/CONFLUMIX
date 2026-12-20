"use client";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import {useCallback,useEffect,useState} from "react";
import {PublicShell} from "@/components/public/public-shell";
import {getMyReuseReview,getPublicReuseReviews,getSellerReuseReviews,submitReuseReview,
  type ReuseReview} from "@/services/reuse-commerce-api";

type Props={listingId?:string;orderId?:string;seller?:boolean};
export function ReuseReviewsPage({listingId,orderId,seller=false}:Props){
  const [items,setItems]=useState<ReuseReview[]>([]),[own,setOwn]=useState<ReuseReview|null>(null);
  const [eligible,setEligible]=useState(false),[average,setAverage]=useState<number|null>(null);
  const [loading,setLoading]=useState(true),[busy,setBusy]=useState(false),[error,setError]=useState("");
  const [rating,setRating]=useState(5),[comment,setComment]=useState("");
  const load=useCallback(async()=>{try{if(orderId){const value=await getMyReuseReview(orderId);
      setOwn(value.review);setEligible(value.eligible)}else if(listingId){const value=await getPublicReuseReviews(listingId);
      setItems(value.items);setAverage(value.summary.average)}else if(seller){setItems((await getSellerReuseReviews()).items)}
      setError("");}catch(cause){setError(cause instanceof Error?cause.message:"Reviews could not be loaded.");}
    finally{setLoading(false)}},[listingId,orderId,seller]);
  useEffect(()=>{queueMicrotask(()=>void load())},[load]);
  async function submit(){if(!orderId||busy)return;setBusy(true);setError("");
    try{await submitReuseReview(orderId,rating,comment);await load()}
    catch(cause){setError(cause instanceof Error?cause.message:"Review could not be saved.")}
    finally{setBusy(false)}}
  return <PublicShell><main className="page-container trove-commerce reuse-reviews">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href={seller?"/dashboard/reuse":orderId?`/account/reuse/orders/${orderId}`:listingId?`/reuse/${listingId}`:"/reuse"}>RELAY</Link><span>›</span><span aria-current="page">Reviews</span></nav>
    <header className="trove-commerce__heading"><p className="section-kicker">Verified RELAY purchases</p><h1>{orderId?"Review your purchase":seller?"Customer feedback":"Item reviews"}</h1><p>Ratings come from completed transactions only.</p></header>
    {error&&<p className="trove-commerce__error" role="alert">{error}</p>}
    {loading?<p role="status">Loading reviews…</p>:orderId?<section className="trove-commerce__panel">
      {own?<><h2>Your review</h2><p>{own.rating} of 5 stars · {own.comment||"No written comment"}</p></>:
        eligible?<div className="reuse-handover__form"><h2>Rate your completed purchase</h2><label>Rating<ThemeSelect value={rating} onChange={e=>setRating(Number(e.target.value))}>{[5,4,3,2,1].map(n=><option key={n} value={n}>{n} of 5</option>)}</ThemeSelect></label><label>Comment (optional)<textarea maxLength={2000} value={comment} onChange={e=>setComment(e.target.value)}/></label><button className="button button--primary" disabled={busy} onClick={()=>void submit()}>Publish review</button></div>:
          <p>This order is not yet a completed purchase, or a review already exists.</p>}
    </section>:<><p>{items.length} verified review{items.length===1?"":"s"}{average!==null&&` · ${average.toFixed(1)} average rating`}</p>
      {items.length===0?<section className="trove-commerce__panel"><h2>No verified reviews yet</h2></section>:
        <div className="trove-commerce__stack">{items.map(item=><article className="trove-commerce__panel" key={item.id}><h2>{item.rating} of 5 stars</h2><p>{item.title||item.displayName||"Verified buyer"}</p>{item.comment&&<p>{item.comment}</p>}{seller&&item.orderId&&<Link href={`/dashboard/reuse/orders/${item.orderId}`}>View order</Link>}</article>)}</div>}</>}
  </main></PublicShell>;
}
