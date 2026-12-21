"use client";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import { useEffect,useState } from "react";
import { getPublicTroveReviews,type PublicReviewPage } from "@/services/public-product-api";

export function TroveProductReviews({productId}:{productId:string}){
  const [data,setData]=useState<PublicReviewPage|null>(null),[loading,setLoading]=useState(true),[error,setError]=useState(false);
  const [rating,setRating]=useState(0),[sort,setSort]=useState("recent"),[page,setPage]=useState(1);
  useEffect(()=>{let active=true;queueMicrotask(()=>setLoading(true));
    void getPublicTroveReviews(productId,{rating,sort,page}).then(result=>{if(active){setData(result);setError(false)}})
      .catch(()=>{if(active)setError(true)}).finally(()=>{if(active)setLoading(false)});
    return()=>{active=false}},[productId,rating,sort,page]);
  return <section className="product-detail-section product-reviews" aria-labelledby="product-reviews-title">
    <div className="product-reviews__heading"><div><p className="section-kicker">Verified purchases</p><h2 id="product-reviews-title">Buyer reviews</h2></div>
      <Link href="/account/reviews?tab=pending">Review a purchase</Link></div>
    {loading&&<p role="status">Loading reviews…</p>}
    {error&&<p role="alert">Reviews are temporarily unavailable. Try again later.</p>}
    {!loading&&!error&&data&&<><p className="product-reviews__summary">
      <strong>{data.summary.average===null?"Unrated":`${data.summary.average.toFixed(2)} / 5`}</strong>
      <span>{data.summary.count} published verified-purchase review{data.summary.count===1?"":"s"}</span></p>
      <div className="product-reviews__distribution" aria-label="Rating distribution">
        {[5,4,3,2,1].map(value=><div key={value}><span>{value} stars</span><div><i style={{width:data.summary.count?`${data.summary.distribution[value-1]/data.summary.count*100}%`:"0%"}}/></div>
          <strong>{data.summary.distribution[value-1]}</strong></div>)}</div>
      {data.summary.count===0?<p className="missing-state">No published buyer reviews yet.</p>:<>
        <div className="product-reviews__filters"><label>Rating<ThemeSelect value={rating} onChange={event=>{setRating(Number(event.target.value));setPage(1)}}>
          <option value={0}>All ratings</option>{[5,4,3,2,1].map(value=><option key={value} value={value}>{value} stars</option>)}</ThemeSelect></label>
          <label>Sort<ThemeSelect value={sort} onChange={event=>{setSort(event.target.value);setPage(1)}}><option value="recent">Most recent</option><option value="highest">Highest rated</option><option value="lowest">Lowest rated</option></ThemeSelect></label></div>
        {data.items.length===0?<p>No reviews match this rating.</p>:<div className="product-reviews__list">{data.items.map(item=><article key={item.id}>
          <div><strong>{item.rating} / 5</strong><span>Verified purchase</span></div><p>{item.comment||"Rating only"}</p>
          <small>{item.displayName} · {new Date(item.createdAt).toLocaleDateString("en-PK")}</small></article>)}</div>}
        <div className="product-reviews__pages"><button type="button" className="button button--secondary" disabled={page===1} onClick={()=>setPage(page-1)}>Previous</button>
          <span>Page {page}</span><button type="button" className="button button--secondary" disabled={!data.hasMore} onClick={()=>setPage(page+1)}>Next</button></div>
      </>}
    </>}
  </section>
}
