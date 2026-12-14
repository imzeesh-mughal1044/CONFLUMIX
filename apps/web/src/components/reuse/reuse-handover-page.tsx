"use client";
import Link from "next/link";
import {useCallback,useEffect,useState} from "react";
import {PublicShell} from "@/components/public/public-shell";
import {confirmReuseHandover,confirmReuseHandoverTime,getReuseHandover,inspectReuseHandover,
  proposeReuseHandover,type ReuseHandover} from "@/services/reuse-commerce-api";

export function ReuseHandoverPage({orderId,seller=false}:{orderId:string;seller?:boolean}){
  const [data,setData]=useState<ReuseHandover|null>(null),[loading,setLoading]=useState(true);
  const [busy,setBusy]=useState(false),[error,setError]=useState(""),[notice,setNotice]=useState("");
  const [windowText,setWindowText]=useState(""),[location,setLocation]=useState(""),[reason,setReason]=useState("");
  const base=seller?"/dashboard/reuse/orders":"/account/reuse/orders";
  const load=useCallback(async()=>{try{setData(await getReuseHandover(orderId,seller));setError("");}
    catch(cause){setError(cause instanceof Error?cause.message:"Handover unavailable.");}
    finally{setLoading(false)}},[orderId,seller]);
  useEffect(()=>{queueMicrotask(()=>void load())},[load]);
  async function act(action:()=>Promise<unknown>,message:string){if(busy)return;setBusy(true);setError("");
    try{await action();setNotice(message);await load()}
    catch(cause){setError(cause instanceof Error?cause.message:"The handover changed. Refresh and retry.")}
    finally{setBusy(false)}}
  const ready=data?.orderStatus==="purchased"&&data.paymentState==="not_collected";
  return <PublicShell><main className="page-container trove-commerce reuse-handover">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href={`${base}/${orderId}`}>RELAY order</Link><span>›</span><span aria-current="page">Local handover</span></nav>
    <header className="trove-commerce__heading"><p className="section-kicker">RELAY local collection</p><h1>Inspection and handover</h1><p>The seller proposes a meeting, the buyer confirms it and inspects the item, then both participants confirm the physical transfer.</p></header>
    {error&&<p className="trove-commerce__error" role="alert">{error}</p>}{notice&&<p role="status" className="management-result">{notice}</p>}
    {loading?<p role="status">Loading handover…</p>:data&&<div className="trove-commerce__stack">
      <section className="trove-commerce__panel"><h2>Meeting</h2><p>State: <strong>{data.status.replaceAll("_"," ")}</strong></p>
        {data.window&&<p>Proposed time: <strong>{data.window}</strong></p>}
        {data.locationGuidance&&<p>Meeting guidance: <strong>{data.locationGuidance}</strong></p>}
        {seller&&ready&&["pending_scheduling","time_proposed"].includes(data.status)&&<div className="reuse-handover__form"><label>Time and date window<input maxLength={200} value={windowText} onChange={e=>setWindowText(e.target.value)} placeholder="15 Dec, 2:00–4:00 PM"/></label><label>Public meeting place or collection guidance<textarea maxLength={500} value={location} onChange={e=>setLocation(e.target.value)} placeholder="Use a safe meeting point; avoid residential addresses"/></label><button className="button button--primary" disabled={busy||windowText.trim().length<10||location.trim().length<5} onClick={()=>void act(()=>proposeReuseHandover(orderId,data.version,windowText,location),"Meeting proposal saved.")}>Propose meeting</button></div>}
        {!seller&&ready&&data.status==="time_proposed"&&<button className="button button--primary" disabled={busy} onClick={()=>void act(()=>confirmReuseHandoverTime(orderId,data.version),"Meeting confirmed.")}>Confirm meeting</button>}
      </section><section className="trove-commerce__panel"><h2>Inspection</h2><p>State: <strong>{data.inspectionOutcome??data.inspectionStatus}</strong></p>
        {data.inspectionReason&&<p>Recorded reason: {data.inspectionReason}</p>}
        {!seller&&ready&&data.status==="time_confirmed"&&data.inspectionStatus==="pending"&&<div className="reuse-handover__form"><p>Inspect the item in person before accepting or rejecting it. Cash is recorded only after both sides confirm transfer.</p><button className="button button--primary" disabled={busy} onClick={()=>void act(()=>inspectReuseHandover(orderId,data.version,"accepted"),"Inspection accepted.")}>Accept inspected item</button><label>Reason for rejection<textarea maxLength={1000} value={reason} onChange={e=>setReason(e.target.value)}/></label><button className="button button--secondary" disabled={busy||reason.trim().length<5} onClick={()=>void act(()=>inspectReuseHandover(orderId,data.version,"rejected",reason),"Inspection rejection recorded; unpaid order cancelled.")}>Reject inspected item</button></div>}
      </section><section className="trove-commerce__panel"><h2>Transfer confirmation</h2><p>Buyer: {data.buyerConfirmed?"confirmed":"waiting"} · Seller: {data.sellerConfirmed?"confirmed":"waiting"}</p>
        {ready&&data.status==="awaiting_confirmation"&&!(seller?data.sellerConfirmed:data.buyerConfirmed)&&<button className="button button--primary" disabled={busy} onClick={()=>void act(()=>confirmReuseHandover(orderId,data.version,seller),"Your transfer confirmation was saved.")}>Confirm physical handover</button>}
        {data.status==="completed"&&<p role="status">Both participants confirmed the transfer. The order is complete.</p>}
        {data.issue&&<p role="alert">Issue: {data.issue}</p>}
      </section></div>}
  </main></PublicShell>;
}
