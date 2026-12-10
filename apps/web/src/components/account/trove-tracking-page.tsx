"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { getBuyerTroveTracking, type ShipmentTracking } from "@/services/trove-commerce-api";

const steps = ["placed", "confirmed", "processing", "dispatched", "out_for_delivery", "delivered"];
const label = (value: string) => value.replaceAll("_", " ");
const formatDate = (value: string) => new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeZone: "Asia/Karachi" }).format(new Date(`${value}T12:00:00+05:00`));
const formatTime = (value: string) => new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Karachi" }).format(new Date(value));

export function TroveTrackingPage({ orderId }: { orderId: string }) {
  const [data, setData] = useState<ShipmentTracking | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  useEffect(() => {
    let live = true;
    const load = () => { if (!live || document.hidden) return; void getBuyerTroveTracking(orderId)
      .then(value => { if (live) { setData(value); setError(""); } })
      .catch(cause => { if (live) setError(cause instanceof Error ? cause.message : "Tracking is unavailable."); })
      .finally(() => { if (live) setLoading(false); }); };
    load(); window.addEventListener("focus", load);
    return () => { live = false; window.removeEventListener("focus", load); };
  }, [orderId]);
  const shipment = data?.shipment;
  return <PublicShell><main className="page-container trove-tracking">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href="/account/orders">Orders</Link><span>›</span><span aria-current="page">Tracking</span></nav>
    <header><p className="section-kicker">TROVE fulfillment</p><h1>Track your order</h1>
      {shipment && <p>{shipment.reference} · {shipment.trackingReference ?? "Awaiting payment confirmation"}</p>}</header>
    {loading && <p role="status">Loading current order tracking…</p>}
    {error && <p className="trove-commerce__error" role="alert">{error}</p>}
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
    </aside></div>}
  </main></PublicShell>;
}
