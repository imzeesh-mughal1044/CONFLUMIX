"use client";
import {confirmAction,promptAction} from "@/components/system/feedback-provider";

import Link from "next/link";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { archiveSellerTroveOrder, cancelSellerTroveOrder, changeSellerTroveShipment, getSellerTroveOrder, getSellerTroveTracking, recordOfflineTroveRefund, recordTroveCodSettlement, restoreSellerTroveOrder, type OrderDetail, type ShipmentTracking } from "@/services/trove-commerce-api";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR" });
const date = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short" });
const nextStatus: Record<string,string> = { placed: "confirmed", confirmed: "processing", processing: "dispatched", dispatched: "out_for_delivery", out_for_delivery: "delivered", failed_delivery: "processing" };

export function PersistedOrderDetailsPage({ orderId }: { orderId: string }) {
  const [record, setRecord] = useState<OrderDetail | null>(null);
  const [tracking, setTracking] = useState<ShipmentTracking | null>(null);
  const [courierName,setCourierName]=useState("");
  const [courierReference,setCourierReference]=useState("");
  const [fulfillmentNote,setFulfillmentNote]=useState("");
  const [delayReason,setDelayReason]=useState("");
  const [delayFrom,setDelayFrom]=useState("");
  const [delayTo,setDelayTo]=useState("");
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  async function refresh() {
    try { const [order,shipment]=await Promise.all([getSellerTroveOrder(orderId),getSellerTroveTracking(orderId)]);setRecord(order);setTracking(shipment);setError(""); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Order unavailable."); }
    finally { setLoading(false); }
  }
  useEffect(() => {
    let live = true;
    Promise.all([getSellerTroveOrder(orderId),getSellerTroveTracking(orderId)]).then(([value,shipment]) => { if (live) {setRecord(value);setTracking(shipment);} })
      .catch(cause => { if (live) setError(cause instanceof Error ? cause.message : "Order unavailable."); })
      .finally(() => { if (live) setLoading(false); });
    return () => { live = false; };
  }, [orderId]);
  async function advance() {
    const shipment=tracking?.shipment;
    if (!record?.order || !shipment?.status || !shipment.version || busy) return;
    const next = nextStatus[shipment.status];
    if (!next || !await confirmAction(`Update this order to ${next}? This is a manual seller fulfillment record.`)) return;
    if(next==="dispatched"&&shipment.method==="courier"&&(!courierName.trim()||!courierReference.trim())){setError("Enter a courier name and reference before dispatch.");return;}
    setBusy(true); setMessage("");
    try {
      await changeSellerTroveShipment(orderId, { expectedStatus: shipment.status, nextStatus: next, version: shipment.version,
        courierName:courierName.trim(),courierReference:courierReference.trim(),note:fulfillmentNote.trim() });
      await refresh(); setMessage(`Order updated to ${next}.`);
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Order could not be updated."); }
    finally { setBusy(false); }
  }
  async function settle() {
    if (!await confirmAction("Record that cash was received offline for this completed COD order?")) return;
    setBusy(true); setMessage("");
    try { await recordTroveCodSettlement(orderId); await refresh(); setMessage("Offline cash settlement recorded."); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Settlement could not be recorded."); }
    finally { setBusy(false); }
  }
  async function reportDelay(){const shipment=tracking?.shipment;if(!shipment?.status||!shipment.version||busy)return;
    if(!delayReason.trim()||!delayFrom||!delayTo||delayTo<delayFrom){setError("Enter a reason and valid revised delivery range.");return;}
    setBusy(true);setError("");try{await changeSellerTroveShipment(orderId,{expectedStatus:shipment.status,nextStatus:"delay",version:shipment.version,
      note:delayReason.trim(),revisedFrom:delayFrom,revisedTo:delayTo});await refresh();setMessage("Revised estimate recorded and buyer notified.");}
    catch(cause){setError(cause instanceof Error?cause.message:"Delay could not be recorded.")}finally{setBusy(false)} }
  async function cancelOrder(){if(busy)return;const reason=await promptAction("Why are you cancelling this order? A reason is required.");
    if(!reason?.trim())return;
    const paid=record?.order.paymentState==="sandbox_confirmed";
    if(!await confirmAction(`Cancel this order before dispatch and restore reserved stock? ${paid?"The paid Safepay amount will remain a pending refund obligation; no money is refunded by this action.":"The uncollected COD obligation will end."}`))return;
    setBusy(true);setError("");try{await cancelSellerTroveOrder(orderId,reason.trim());await refresh();setMessage("Order cancelled. Review its payment and refund state below.")}
    catch(cause){setError(cause instanceof Error?cause.message:"Cancellation failed.")}finally{setBusy(false)}}
  async function setArchive(archive:boolean){if(busy||!await confirmAction(archive?"Archive this closed order from the active seller workspace? The buyer and financial history remain available.":"Restore this order to your active workspace?"))return;
    setBusy(true);setError("");try{if(archive)await archiveSellerTroveOrder(orderId);else await restoreSellerTroveOrder(orderId);await refresh();setMessage(archive?"Order archived.":"Order restored.")}
    catch(cause){setError(cause instanceof Error?cause.message:"Order archive could not be updated.")}finally{setBusy(false)}}
  async function refundOffline(refundId:string){const method=await promptAction("How was the COD amount refunded offline? (for example bank transfer)");if(!method?.trim())return;
    const reference=await promptAction("Enter a non-sensitive payment reference or receipt number.");if(!reference?.trim()||!await confirmAction("Confirm that this refund was actually paid offline? This records a seller assertion, not gateway verification."))return;
    setBusy(true);setError("");try{await recordOfflineTroveRefund(orderId,refundId,method.trim(),reference.trim());await refresh();setMessage("Offline COD refund recorded.")}
    catch(cause){setError(cause instanceof Error?cause.message:"Refund record could not be saved.")}finally{setBusy(false)}}
  const order = record?.order;
  const shipment=tracking?.shipment;
  const canAdvance = Boolean(order && shipment?.status && nextStatus[shipment.status] &&
    (order.paymentMethod === "cod" ? ["not_collected", "offline_recorded"].includes(order.paymentState) : order.paymentState === "sandbox_confirmed"));
  return <PublicShell><main className="page-container order-detail-page">
    <header className="order-detail-header"><div><Link href="/dashboard/new-products/orders">← Return to orders</Link>
      <p className="section-kicker">TROVE order details</p><h1>{order?.reference ?? "Order"}</h1>
      {order && <p>Placed {date.format(new Date(order.placedAt))}</p>}</div>{order && <span className={`order-state order-state--${order.status}`}>{order.status}</span>}</header>
    {message && <p className="management-result" role="status">{message}</p>}
    {error && <p className="trove-commerce__error" role="alert">{error}</p>}
    {loading ? <p role="status">Loading saved order…</p> : order && <div className="order-detail-layout">
      <div className="order-detail-main"><section className="order-panel"><p className="section-kicker">Purchase snapshots</p><h2>Order items</h2>
        {record?.items.map(item => <article className="order-item" key={item.id}><div><h3>{item.title}</h3><p>{item.category}{item.sku && ` · ${item.sku}`}</p>
          <span>Quantity {item.quantity} × {money.format(item.unitPrice)}</span>{item.promotion && <small>Promotion: {item.promotion}</small>}</div><strong>{money.format(item.lineTotal)}</strong></article>)}
        <div className="order-total"><span>Order total</span><strong>{money.format(order.total)}</strong></div></section>
        <section className="order-panel" id="history"><p className="section-kicker">Recorded activity</p><h2>Order timeline</h2>
          <ol className="order-timeline">{record?.history.map((event,index) => <li key={`${event.at}-${index}`}><span aria-hidden="true"/><div><strong>{event.to.replaceAll("_", " ")}</strong>
            <p>{event.actorRole}{event.note && ` · ${event.note}`}</p><time>{date.format(new Date(event.at))}</time></div></li>)}</ol></section>
        {tracking?.events.length? <section className="order-panel"><p className="section-kicker">Fulfillment evidence</p><h2>Shipment events</h2>
          <ol className="order-timeline">{tracking.events.map((event,index)=><li key={`${event.at}-${index}`}><span aria-hidden="true"/><div><strong>{event.type.replaceAll("_"," ")}</strong><p>{event.note||"Manual seller update"}</p><time>{date.format(new Date(event.at))}</time></div></li>)}</ol></section>:null}</div>
      <aside className="order-detail-side"><section className="order-panel"><p className="section-kicker">Buyer details</p><h2>Delivery</h2>
          {shipment?.recipientName&&<p><strong>Recipient:</strong> {shipment.recipientName}</p>}
          {shipment?.contactPhone&&<p><strong>Phone:</strong> {shipment.contactPhone}</p>}
          {shipment?.contactEmail&&<p><strong>Email:</strong> {shipment.contactEmail}</p>}
          <p>{order.deliveryAddress||"No saved address for this earlier order."}</p>
          {shipment?.destination?.landmark&&<p><strong>Landmark:</strong> {shipment.destination.landmark}</p>}
          {shipment?.destination?.instructions&&<p><strong>Instructions:</strong> {shipment.destination.instructions}</p>}
          {shipment?.originalFrom&&shipment?.originalTo&&<p><strong>Original estimate:</strong> {shipment.originalFrom}–{shipment.originalTo}</p>}
          {shipment?.revisedFrom&&shipment?.revisedTo&&<p><strong>Revised estimate:</strong> {shipment.revisedFrom}–{shipment.revisedTo}</p>}
        </section>
        <section className="order-panel"><p className="section-kicker">Payment</p><h2>{order.paymentMethod === "cod" ? "Cash on Delivery" : "Safepay Sandbox"}</h2>
          <p>State: <strong>{order.paymentState.replaceAll("_", " ")}</strong></p>
          {record?.refunds.map(refund=><div className="order-refund" key={refund.id}><strong>Refund: {refund.state.replaceAll("_"," ")}</strong>
            <p>{money.format(refund.amountMinor/100)} · {refund.method==="cod"?"Manual COD":"Safepay Sandbox"}</p>
            {refund.offlineReference&&<p>Offline reference: {refund.offlineReference}</p>}
            {refund.state==="pending_offline"&&<button className="button button--secondary" disabled={busy} onClick={()=>void refundOffline(refund.id)}>Record offline refund</button>}
            {refund.state==="pending_provider"&&<small>Provider refund is pending. This screen cannot mark it paid.</small>}</div>)}
          {order.paymentMethod === "safepay_sandbox" && <small>Sandbox only. No live payment or seller payout.</small>}
          {order.paymentMethod === "cod" && <small>Offline settlement is a seller record, not provider verification.</small>}</section>
        <section className="order-panel order-actions"><p className="section-kicker">Available actions</p><h2>Manage order</h2>
          <Link href="/dashboard/new-products/reviews">Customer feedback and return requests</Link>
          {shipment?.trackingReference&&<p>Tracking reference: <strong>{shipment.trackingReference}</strong></p>}
          {shipment?.status&&<p>Shipment status: <strong>{shipment.status.replaceAll("_"," ")}</strong></p>}
          {shipment?.status==="processing"&&shipment.method==="courier"&&<div className="order-actions__fields"><label>Courier name<input value={courierName} maxLength={100} onChange={event=>setCourierName(event.target.value)} /></label><label>Courier reference<input value={courierReference} maxLength={120} onChange={event=>setCourierReference(event.target.value)} /></label></div>}
          {canAdvance&&<label>Fulfillment note <span>(optional)</span><textarea value={fulfillmentNote} maxLength={500} rows={3} onChange={event=>setFulfillmentNote(event.target.value)} /></label>}
          {canAdvance && <button className="button button--primary" disabled={busy} type="button" onClick={() => void advance()}>Update to {nextStatus[shipment!.status!]!.replaceAll("_"," ")}</button>}
          {shipment?.status&&shipment.status!=="delivered"&&shipment.status!=="cancelled"&&<details className="order-delay"><summary>Report a delivery delay</summary><p>Keep the original estimate visible to the buyer and record a revised range.</p><div className="order-actions__fields"><label>Revised from<input type="date" value={delayFrom} onChange={event=>setDelayFrom(event.target.value)} /></label><label>Revised to<input type="date" value={delayTo} onChange={event=>setDelayTo(event.target.value)} /></label></div><label>Reason<textarea value={delayReason} maxLength={500} rows={3} onChange={event=>setDelayReason(event.target.value)} /></label><button className="button button--secondary" disabled={busy} type="button" onClick={()=>void reportDelay()}>Save revised estimate</button></details>}
          {shipment?.status==="out_for_delivery"&&<button className="button button--secondary" disabled={busy} type="button" onClick={async ()=>{if(!shipment.version)return;const reason=await promptAction("Why did delivery fail?");if(!reason?.trim())return;setBusy(true);void changeSellerTroveShipment(orderId,{expectedStatus:shipment.status!,nextStatus:"failed_delivery",version:shipment.version,note:reason.trim()}).then(refresh).catch(cause=>setError(cause instanceof Error?cause.message:"Update failed.")).finally(()=>setBusy(false));}}>Record failed delivery</button>}
          {order.paymentMethod === "cod" && order.status === "completed" && order.paymentState === "not_collected" &&
            <button className="button button--secondary" disabled={busy} type="button" onClick={() => void settle()}>Record cash received</button>}
          {["pending","confirmed","processing"].includes(order.status)&&["placed","confirmed","processing"].includes(shipment?.status??"")&&
            (order.paymentMethod==="cod"?order.paymentState==="not_collected":order.paymentState==="sandbox_confirmed")&&
            <button className="button button--secondary" disabled={busy} type="button" onClick={()=>void cancelOrder()}>Cancel order</button>}
          {order.archived?<button className="button button--secondary" disabled={busy} onClick={()=>void setArchive(false)}>Restore order</button>:
            (["completed","cancelled","returned"].includes(order.status)&&!(order.status==="completed"&&order.paymentMethod==="cod"&&order.paymentState==="not_collected")&&!record?.refunds.some(refund=>refund.state.startsWith("pending")))&&
              <button className="button button--secondary" disabled={busy} onClick={()=>void setArchive(true)}>Archive closed order</button>}
          {!canAdvance && !(order.paymentMethod === "cod" && order.status === "completed" && order.paymentState === "not_collected") && <p>No seller action is available in this state.</p>}
          <small>Tracking updates are entered by the seller. No courier API or GPS feed is connected.</small></section></aside>
    </div>}
  </main></PublicShell>;
}
