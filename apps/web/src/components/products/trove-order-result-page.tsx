"use client";
import {confirmAction} from "@/components/system/feedback-provider";

import Link from "next/link";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { cancelBuyerTroveOrder, getBuyerTroveOrder, resumeTroveSafepayOrder, verifyTroveSafepayOrder, type OrderDetail } from "@/services/trove-commerce-api";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR" });

export function TroveOrderResultPage({ orderId }: { orderId: string | null }) {
  const [record, setRecord] = useState<OrderDetail | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(Boolean(orderId));
  const [resuming, setResuming] = useState(false);
  const [cancelReason, setCancelReason] = useState("");
  const [cancelling, setCancelling] = useState(false);
  useEffect(() => {
    if (!orderId) return;
    let live = true;
    getBuyerTroveOrder(orderId).then(value => { if (live) setRecord(value); })
      .catch(cause => { if (live) setError(cause instanceof Error ? cause.message : "Order unavailable."); })
      .finally(() => { if (live) setLoading(false); });
    return () => { live = false; };
  }, [orderId]);
  useEffect(() => {
    if (!orderId || record?.order.paymentMethod !== "safepay_sandbox" ||
        record.order.paymentState !== "pending_sandbox") return;
    let checking = false;
    const timer = window.setInterval(() => {
      if (checking) return;
      checking = true;
      void verifyTroveSafepayOrder(orderId).then(() => getBuyerTroveOrder(orderId)).then(setRecord).catch(() => {
        setError("Payment status could not be refreshed. Your saved order remains available in order history.");
      }).finally(() => { checking = false; });
    }, 5000);
    return () => window.clearInterval(timer);
  }, [orderId, record?.order.paymentMethod, record?.order.paymentState]);
  const order = record?.order;
  const sandboxPending = order?.paymentMethod === "safepay_sandbox" && order.paymentState !== "sandbox_confirmed";
  async function resume() {
    if (!orderId || resuming) return;
    setResuming(true);
    try { const result = await resumeTroveSafepayOrder(orderId); window.location.assign(result.checkoutUrl); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Safepay checkout could not be resumed."); setResuming(false); }
  }
  async function cancel() {
    if (!orderId || cancelReason.trim().length < 5 || cancelling) return;
    if(!await confirmAction(`Cancel this order before dispatch and restore reserved stock? ${order?.paymentState==="sandbox_confirmed"?"Your Safepay Sandbox payment will remain paid until a separate refund is verified.":"No cash collection will be due."}`))return;
    setCancelling(true); setError("");
    try { await cancelBuyerTroveOrder(orderId, cancelReason.trim()); setRecord(await getBuyerTroveOrder(orderId)); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Order could not be cancelled."); }
    finally { setCancelling(false); }
  }
  return <PublicShell><main className="page-container trove-commerce">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href="/new-products">TROVE</Link><span>›</span><span aria-current="page">Order status</span></nav>
    <section className="trove-commerce__panel trove-commerce__result">
      <p className="section-kicker">TROVE order</p><h1>Order status</h1>
      {error && <p role="alert" className="trove-commerce__error">{error}</p>}
      {loading ? <p role="status">Loading the saved order…</p> : !order ?
        <p>No order reference was provided. Open your order history to review a purchase.</p> : <>
          <p><strong>{order.reference}</strong> · {money.format(order.total)}</p>
          <p>Fulfillment: <strong>{order.status.replaceAll("_", " ")}</strong></p>
          <p>Payment: <strong>{order.paymentState.replaceAll("_", " ")}</strong></p>
          {sandboxPending && <p role="status">Safepay Sandbox payment is awaiting independent server verification. This page does not confirm a charge.</p>}
          {order.paymentMethod === "safepay_sandbox" && order.paymentState === "pending_sandbox" &&
            <button className="button button--secondary" disabled={resuming} type="button" onClick={() => void resume()}>{resuming ? "Opening Safepay…" : "Continue Safepay test checkout"}</button>}
          {order.paymentMethod === "cod" && order.paymentState === "not_collected" && <p>Cash on Delivery was selected. Payment has not been collected.</p>}
          {["pending","confirmed","processing"].includes(order.status)&&
            ["placed","confirmed","processing"].includes(order.shipmentStatus??"")&&
            (order.paymentMethod==="cod"?order.paymentState==="not_collected":order.paymentState==="sandbox_confirmed")&&
            <details className="trove-commerce__cancel"><summary>Cancel this order before dispatch</summary><p>Cancellation restores reserved stock and keeps the order in your history. A paid digital order will require separate refund resolution.</p>
              <label htmlFor="trove-cancel-reason">Reason</label><textarea id="trove-cancel-reason" value={cancelReason} minLength={5} maxLength={500} rows={3} onChange={event => setCancelReason(event.target.value)} />
              <button className="button button--secondary" type="button" disabled={cancelling || cancelReason.trim().length < 5} onClick={() => void cancel()}>{cancelling ? "Cancelling…" : "Confirm cancellation"}</button></details>}
          {order.paymentState === "sandbox_confirmed" && <p>Safepay Sandbox verified this test payment. No live funds were collected.</p>}
          {order.returnDeadlineUtc&&<p>Return request deadline: <strong>{new Intl.DateTimeFormat("en-PK",{dateStyle:"medium",timeStyle:"short",timeZone:"Asia/Karachi"}).format(new Date(order.returnDeadlineUtc))} PKT</strong>. {order.returnRequestWindowOpen?"Eligible delivered items can be requested until this deadline.":"The request window has closed; existing requests remain valid."}</p>}
          {record?.refunds.map(refund=><p key={refund.id}>Refund {money.format(refund.amountMinor/100)}: <strong>{refund.state.replaceAll("_"," ")}</strong>{refund.offlineReference&&` · Offline reference ${refund.offlineReference}`}</p>)}
          {order.returnDeadlineUtc&&<Link className="button button--secondary" href="/account/reviews?tab=pending">Reviews and returns</Link>}
          <h2>Items</h2><ul>{record?.items.map(item => <li key={item.id}>{item.title} × {item.quantity} · {money.format(item.lineTotal)}</li>)}</ul>
          <Link className="button button--primary" href="/account/orders">View order history</Link>
        </>}
    </section>
  </main></PublicShell>;
}
