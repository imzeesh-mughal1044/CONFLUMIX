"use client";
import {confirmAction} from "@/components/system/feedback-provider";

import Link from "next/link";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { cancelBuyerTroveOrder,getBuyerTroveOrder,getBuyerTroveTracking,type OrderDetail,type ShipmentTracking } from "@/services/trove-commerce-api";

const steps = ["placed", "confirmed", "processing", "dispatched", "out_for_delivery", "delivered"];
const label = (value: string) => value.replaceAll("_", " ");
const formatDate = (value: string) => new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeZone: "Asia/Karachi" }).format(new Date(`${value}T12:00:00+05:00`));
const formatTime = (value: string) => new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Karachi" }).format(new Date(value));

export function TroveTrackingPage({ orderId }: { orderId: string }) {
  const [data, setData] = useState<ShipmentTracking | null>(null);
  const [order,setOrder]=useState<OrderDetail|null>(null);
  const [cancelReason,setCancelReason]=useState(""),[busy,setBusy]=useState(false),[notice,setNotice]=useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  useEffect(() => {
    let live = true;
    const load = () => { if (!live || document.hidden) return; void Promise.all([getBuyerTroveTracking(orderId),getBuyerTroveOrder(orderId)])
      .then(([value,detail]) => { if (live) { setData(value);setOrder(detail); setError(""); } })
      .catch(cause => { if (live) setError(cause instanceof Error ? cause.message : "Tracking is unavailable."); })
      .finally(() => { if (live) setLoading(false); }); };
    load(); window.addEventListener("focus", load);
    return () => { live = false; window.removeEventListener("focus", load); };
  }, [orderId]);
  const shipment = data?.shipment;
  const detail=order?.order;
  const canCancel=detail&&["pending","confirmed","processing"].includes(detail.status)&&
    ["placed","confirmed","processing"].includes(detail.shipmentStatus??"")&&
    (detail.paymentMethod==="cod"?detail.paymentState==="not_collected":detail.paymentState==="sandbox_confirmed");
  async function cancel(){if(!canCancel||cancelReason.trim().length<5||busy)return;
    if(!await confirmAction(`Cancel before dispatch and restore reserved stock? ${detail?.paymentState==="sandbox_confirmed"?"The payment remains paid until a separate refund is verified.":"No COD collection will be due."}`))return;
    setBusy(true);setError("");try{await cancelBuyerTroveOrder(orderId,cancelReason.trim());const [tracking,record]=await Promise.all([getBuyerTroveTracking(orderId),getBuyerTroveOrder(orderId)]);setData(tracking);setOrder(record);setNotice("Order cancellation saved.")}
    catch(cause){setError(cause instanceof Error?cause.message:"Cancellation failed.")}finally{setBusy(false)}}
  return <PublicShell><main className="page-container trove-tracking">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href="/account/orders">Orders</Link><span>›</span><span aria-current="page">Tracking</span></nav>
    <header><p className="section-kicker">TROVE fulfillment</p><h1>Track your order</h1>
      {shipment && <p>{shipment.reference} · {shipment.trackingReference ?? "Awaiting payment confirmation"}</p>}</header>
    {loading && <p role="status">Loading current order tracking…</p>}
    {error && <p className="trove-commerce__error" role="alert">{error}</p>}
    {notice&&<p role="status" className="management-result">{notice}</p>}
    {shipment && <div className="trove-tracking__layout"><section className="order-panel">
      <p className="section-kicker">Recorded milestones</p><h2>{shipment.status ? label(shipment.status) : "Tracking pending"}</h2>
      {!shipment.shipmentId ? <p>Tracking begins after payment is verified or a Cash on Delivery order is placed.</p> :
      <ol className="trove-tracking__timeline">{steps.map(step => { const event = data?.events.find(item => item.type === step);
        const done = Boolean(event); return <li key={step} className={done ? "is-complete" : ""}><span aria-hidden="true" />
          <div><strong>{label(step)}</strong><p>{event ? formatTime(event.at) : "Not yet recorded"}</p>{event?.note && <small>{event.note}</small>}</div></li>; })}</ol>}
      {data?.events.filter(item => item.type === "delay" || item.type === "failed_delivery").map((event,index) =>
        <p className="trove-tracking__exception" key={`${event.at}-${index}`}><strong>{label(event.type)}</strong> · {formatTime(event.at)}{event.note && ` · ${event.note}`}</p>)}
    </section><aside className="order-panel"><p className="section-kicker">Delivery commitment</p><h2>Estimated delivery</h2>
      {shipment.originalFrom && shipment.originalTo ? <><p>{formatDate(shipment.originalFrom)}–{formatDate(shipment.originalTo)}</p>
        <small>Original estimate based on the seller’s saved processing and transit range.</small></> : <p>Estimate unavailable for this earlier order.</p>}
      {shipment.revisedFrom && shipment.revisedTo && <p><strong>Revised:</strong> {formatDate(shipment.revisedFrom)}–{formatDate(shipment.revisedTo)}{shipment.delayReason && ` · ${shipment.delayReason}`}</p>}
      <dl><div><dt>Method</dt><dd>{shipment.method ? label(shipment.method) : "Pending"}</dd></div>
        {shipment.courierName && <div><dt>Courier</dt><dd>{shipment.courierName}</dd></div>}
        {shipment.courierReference && <div><dt>Courier reference</dt><dd>{shipment.courierReference}</dd></div>}</dl>
      <p className="trove-commerce__fineprint">Updates are recorded manually by the seller. No live courier or GPS tracking is connected.</p>
      <Link className="button button--secondary" href={`/new-products/checkout/result?orderId=${encodeURIComponent(orderId)}`}>View order</Link>
      <Link className="button button--secondary" href="/account/reviews?tab=pending">Reviews and return requests</Link>
      {detail?.returnDeadlineUtc&&<p>Return request deadline: <strong>{formatTime(detail.returnDeadlineUtc)} PKT</strong>. {detail.returnRequestWindowOpen?"Eligible items can be requested until this time.":"The window has closed; existing requests remain valid."}</p>}
      {order?.refunds.map(refund=><p key={refund.id}>Refund: <strong>{refund.state.replaceAll("_"," ")}</strong> · Rs {(refund.amountMinor/100).toLocaleString("en-PK")}{refund.offlineReference&&` · Reference ${refund.offlineReference}`}</p>)}
      {canCancel&&<details className="trove-commerce__cancel"><summary>Cancel before dispatch</summary><label htmlFor="buyer-order-cancel-reason">Reason</label><textarea id="buyer-order-cancel-reason" rows={3} maxLength={500} value={cancelReason} onChange={event=>setCancelReason(event.target.value)}/><button className="button button--secondary" disabled={busy||cancelReason.trim().length<5} onClick={()=>void cancel()}>Confirm cancellation</button></details>}
    </aside></div>}
  </main></PublicShell>;
}
