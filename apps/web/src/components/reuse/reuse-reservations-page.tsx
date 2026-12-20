"use client";
import {confirmAction} from "@/components/system/feedback-provider";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { cancelReuseReservation, getReuseReservation, listReuseReservations, renewReuseReservation, type ReuseReservation } from "@/services/reuse-commerce-api";

const money=new Intl.NumberFormat("en-PK",{style:"currency",currency:"PKR"});
const date=new Intl.DateTimeFormat("en-PK",{dateStyle:"medium",timeStyle:"short",timeZone:"Asia/Karachi"});

export function ReuseReservationsPage({reservationId}:{reservationId?:string}){
  const router=useRouter();
  const [items,setItems]=useState<ReuseReservation[]>([]);
  const [loading,setLoading]=useState(true);
  const [busy,setBusy]=useState(false);
  const [error,setError]=useState("");
  const [reason,setReason]=useState("");
  const [now,setNow]=useState(0);
  const load=useCallback(async()=>{
    try{const records=reservationId?[await getReuseReservation(reservationId)]:(await listReuseReservations()).items;
      setItems(records);setError("");}
    catch(cause){if((cause as {status?:number}).status===401){router.replace(`/auth/login?next=${encodeURIComponent(reservationId?`/reuse/reservations/${reservationId}`:"/reuse/reservations")}`);return;}
      setError(cause instanceof Error?cause.message:"Reservations could not be loaded.");}
    finally{setLoading(false)}
  },[reservationId,router]);
  useEffect(()=>{queueMicrotask(()=>void load());const timer=window.setInterval(()=>setNow(Date.now()),1000);
    return()=>window.clearInterval(timer)},[load]);
  async function renew(item:ReuseReservation){if(!await confirmAction(`Extend this reservation once until ${date.format(new Date(item.proposedRenewedExpiry??item.expiresAt))} PKT?`))return;
    setBusy(true);setError("");try{await renewReuseReservation(item.id,item.version);await load();}
    catch(cause){setError(cause instanceof Error?cause.message:"Renewal failed.");await load();}
    finally{setBusy(false)}}
  async function cancel(item:ReuseReservation){if(reason.trim().length<5){setError("Enter a reason of at least five characters.");return;}
    if(!await confirmAction("Cancel this reservation and release the item?"))return;
    setBusy(true);setError("");try{await cancelReuseReservation(item.id,item.version,reason.trim());setReason("");await load();}
    catch(cause){setError(cause instanceof Error?cause.message:"Cancellation failed.");await load();}
    finally{setBusy(false)}}
  return <PublicShell><main className="page-container trove-commerce">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href="/reuse">RELAY</Link><span>›</span><span aria-current="page">Reservations</span></nav>
    <div className="trove-commerce__heading"><p className="section-kicker">RELAY commitments</p><h1>{reservationId?"Reservation details":"Reservations"}</h1>
      <p>Reservations hold an item for a bounded period. A cart item and an accepted offer are separate records.</p></div>
    {error&&<p className="trove-commerce__error" role="alert">{error}</p>}
    {loading?<p role="status">Loading reservations…</p>:items.length===0?
      <section className="trove-commerce__panel"><h2>No reservations</h2><p>No reservation is available to this account.</p><Link href="/reuse/browse">Browse RELAY</Link></section>:
      <div className="trove-commerce__stack">{items.map(item=>{
        const seconds=Math.max(0,Math.ceil((new Date(item.expiresAt).getTime()-now)/1000));
        return <article className="trove-commerce__panel" key={item.id}>
          <p className="section-kicker">{item.role==="buyer"?"Your purchase hold":"Buyer reservation"} · {item.status}</p>
          <h2><Link href={`/reuse/${item.listingId}`}>{item.title}</Link></h2>
          <p>Agreed merchandise price: <strong>{money.format(item.price)}</strong> · Quantity {item.quantity}</p>
          {item.price!==item.originalPrice&&<p>Original asking price: {money.format(item.originalPrice)}</p>}
          <p>Created via {item.source==="accepted_offer"?"accepted offer":"direct checkout"}.</p>
          <p>Expires <time dateTime={item.expiresAt}>{date.format(new Date(item.expiresAt))} PKT</time>.</p>
          {item.status==="active"&&<p role="status">Remaining: {Math.floor(seconds/3600)}h {Math.floor(seconds%3600/60)}m. The server enforces expiry.</p>}
          <p>Renewals used: {item.renewalCount} of {item.renewalLimit}.</p>
          {item.role==="buyer"&&item.canCheckout&&item.status==="active"&&seconds>0&&<Link className="button button--primary" href={`/reuse/checkout?reservationId=${item.id}`}>Proceed to Checkout</Link>}
          {item.role==="buyer"&&!item.canCheckout&&item.status==="active"&&<p>Personal-item checkout is outside this commercial workflow.</p>}
          {item.canRenew&&<button type="button" className="button button--secondary" disabled={busy}
            onClick={()=>void renew(item)}>Renew once for 24 hours{item.proposedRenewedExpiry?` · until ${date.format(new Date(item.proposedRenewedExpiry))} PKT`:""}</button>}
          {!item.canRenew&&item.role==="buyer"&&item.status==="active"&&<p>Renewal unavailable{item.renewalCount>=item.renewalLimit?": the one renewal was used.":item.hasOrder?": checkout already created an order.":"."}</p>}
          {item.canCancel&&<div><label>Cancellation reason<input value={reason} maxLength={500} onChange={event=>setReason(event.target.value)} placeholder="Why are you cancelling?"/></label>
            <button type="button" className="button button--secondary" disabled={busy||reason.trim().length<5}
              onClick={()=>void cancel(item)}>Cancel reservation</button></div>}
          {!reservationId&&<Link href={`${item.role==="seller"?"/dashboard/reuse/reservations":"/reuse/reservations"}/${item.id}`}>View reservation details</Link>}
        </article>})}</div>}
  </main></PublicShell>;
}
