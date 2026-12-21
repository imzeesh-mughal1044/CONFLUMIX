"use client";
import {confirmAction} from "@/components/system/feedback-provider";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { changeReuseShipment, getReuseTracking, type ReuseTracking } from "@/services/reuse-commerce-api";

const stages = ["placed", "confirmed", "processing", "dispatched", "out_for_delivery", "delivered"];
const nextStage: Record<string, string> = {
  placed: "confirmed", confirmed: "processing", processing: "dispatched",
  dispatched: "out_for_delivery", out_for_delivery: "delivered", failed_delivery: "processing",
};
const human = (value: string) => value.replaceAll("_", " ");
const timestamp = (value: string) => new Intl.DateTimeFormat("en-PK", {
  dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Karachi",
}).format(new Date(value));
const day = (value: string) => new Intl.DateTimeFormat("en-PK", {
  dateStyle: "medium", timeZone: "Asia/Karachi",
}).format(new Date(`${value}T00:00:00Z`));

export function ReuseShipmentPanel({ orderId, seller = false, embedded = false, onUpdated }: {
  orderId: string; seller?: boolean; embedded?: boolean; onUpdated?: () => Promise<void>;
}) {
  const [data, setData] = useState<ReuseTracking | null>(null);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState("");
  const [courier, setCourier] = useState("");
  const [reference, setReference] = useState("");
  const [delayReason, setDelayReason] = useState("");
  const [revisedFrom, setRevisedFrom] = useState("");
  const [revisedTo, setRevisedTo] = useState("");

  const load = useCallback(async () => {
    try { setData(await getReuseTracking(orderId, seller)); setError(""); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Tracking is unavailable."); }
    finally { setLoading(false); }
  }, [orderId, seller]);
  useEffect(() => {
    queueMicrotask(() => void load());
    window.addEventListener("focus", load);
    const timer = seller ? null : window.setInterval(() => void load(), 30000);
    return () => { window.removeEventListener("focus", load); if (timer !== null) window.clearInterval(timer); };
  }, [load, seller]);
  async function refresh() { setRefreshing(true); await load(); setRefreshing(false); }

  const shipment = data?.shipment;
  const status = shipment?.status;
  const next = status ? nextStage[status] : undefined;
  const canReportFailure = status === "dispatched" || status === "out_for_delivery";
  const canManage = Boolean(seller && shipment?.shipmentId && status && shipment.version !== null &&
    shipment.orderStatus === "purchased" &&
    (shipment.paymentState === "sandbox_confirmed" || shipment.paymentState === "not_collected"));
  const latest = data?.events.at(-1);

  async function update(nextStatus: string) {
    if (!shipment?.status || shipment.version === null || !canManage || busy) return;
    const text = nextStatus === "delay" ? delayReason.trim() : note.trim();
    if (nextStatus === "delay" && (!text || !revisedFrom || !revisedTo || revisedTo < revisedFrom)) {
      setError("Enter a reason and valid revised delivery dates."); return;
    }
    if (["dispatched", "failed_delivery"].includes(nextStatus) && !text) {
      setError(`Enter a note before recording ${human(nextStatus)}.`); return;
    }
    if (nextStatus === "dispatched" && (shipment.method === "courier" || courier.trim() || reference.trim()) &&
      (!courier.trim() || !reference.trim())) {
      setError("Enter both the courier name and tracking reference."); return;
    }
    if (nextStatus !== "delay" && !await confirmAction(`Record ${human(nextStatus)} for this RELAY order? Only record a milestone that has actually happened.`)) return;
    setBusy(true); setError(""); setMessage("");
    try {
      await changeReuseShipment(orderId, {
        expectedStatus: shipment.status, nextStatus, version: shipment.version,
        note: text || undefined,
        courierName: nextStatus === "dispatched" ? courier.trim() || undefined : undefined,
        courierReference: nextStatus === "dispatched" ? reference.trim() || undefined : undefined,
        revisedFrom: nextStatus === "delay" ? revisedFrom : undefined,
        revisedTo: nextStatus === "delay" ? revisedTo : undefined,
      });
      setNote(""); setDelayReason(""); setRevisedFrom(""); setRevisedTo("");
      await load(); await onUpdated?.();
      setMessage(nextStatus === "delay" ? "Revised delivery estimate saved and the buyer notified." :
        `${human(nextStatus)} recorded. The buyer's tracking and notifications have been updated.`);
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Shipment update failed."); }
    finally { setBusy(false); }
  }

  return <section className={`reuse-shipment${embedded ? " reuse-shipment--embedded" : ""}`} aria-label={seller ? "Manage RELAY delivery" : "RELAY delivery progress"}>
    <header className="reuse-shipment__header"><div><p className="section-kicker">RELAY fulfillment</p>
      <h2>{seller ? "Manage delivery" : "Delivery progress"}</h2>
      <p>{shipment?.trackingReference ? <>Tracking reference <strong>{shipment.trackingReference}</strong></> : "Tracking begins after order placement or verified payment."}</p>
      {latest && <p>Last recorded update: {timestamp(latest.at)}</p>}</div>
      <button className="button button--secondary" type="button" disabled={refreshing || busy} onClick={() => void refresh()}>{refreshing ? "Refreshing…" : "Refresh tracking"}</button>
    </header>
    {message && <p className="management-result" role="status">{message}</p>}
    {error && <p className="trove-commerce__error" role="alert">{error}</p>}
    {loading && <p role="status">Loading recorded milestones…</p>}
    {!loading && !shipment && !error && <p>Tracking is unavailable for this order.</p>}
    {shipment && <div className="trove-tracking__layout"><section className="order-panel">
      <h3>{status ? human(status) : "Tracking pending"}</h3>
      {!shipment.shipmentId ? <p>Shipment tracking starts after COD order placement or verified Safepay Sandbox payment.</p> :
        <ol className="trove-tracking__timeline">{stages.map(stage => {
          const event = data?.events.find(item => item.type === stage);
          return <li key={stage} className={event ? "is-complete" : ""}><span aria-hidden="true"/><div>
            <strong>{human(stage)}</strong><p>{event ? timestamp(event.at) : "Not yet recorded"}</p>
            {event?.note && <small>{event.note}</small>}
          </div></li>;
        })}</ol>}
      {data?.events.filter(event => event.type === "delay" || event.type === "failed_delivery").map((event, index) =>
        <p key={`${event.at}-${index}`} className="trove-tracking__exception"><strong>{human(event.type)}</strong> · {timestamp(event.at)}{event.note && ` · ${event.note}`}</p>)}
      {!seller && shipment.shipmentId && <p className="trove-commerce__fineprint">The seller records each milestone. New updates also appear in your notifications; this page checks for changes while open.</p>}
    </section><aside className="order-panel">
      <h3>Delivery commitment</h3>
      {shipment.originalFrom && shipment.originalTo ? <p>Original estimate: <strong>{day(shipment.originalFrom)}–{day(shipment.originalTo)}</strong></p> :
        <p>The delivery estimate is not recorded yet.</p>}
      {shipment.revisedFrom && shipment.revisedTo && <p>Revised estimate: <strong>{day(shipment.revisedFrom)}–{day(shipment.revisedTo)}</strong>{shipment.delayReason && ` · ${shipment.delayReason}`}</p>}
      {shipment.courierName && <p>Courier: {shipment.courierName} · {shipment.courierReference}</p>}
      {seller && shipment.recipientName && <div className="reuse-shipment__recipient"><h4>Recipient</h4><p>{shipment.recipientName}</p>
        {shipment.contactPhone && <p>{shipment.contactPhone}</p>}
        {shipment.contactEmail && <p>{shipment.contactEmail}</p>}
        {shipment.destination && <p>{[shipment.destination.line1, shipment.destination.area, shipment.destination.city, shipment.destination.province, shipment.destination.postalCode].filter(Boolean).join(", ")}</p>}
        {shipment.destination?.landmark && <p>Landmark: {shipment.destination.landmark}</p>}
        {shipment.destination?.instructions && <p>Instructions: {shipment.destination.instructions}</p>}</div>}
      {canManage && next && <div className="reuse-tracking__actions"><h4>Next fulfillment step</h4>
        <p>Record each step after it happens. The buyer sees the change in tracking and notifications.</p>
        <label>Fulfillment note {next === "dispatched" ? "(required before dispatch)" : canReportFailure ? "(required for failed delivery)" : "(optional)"}<textarea maxLength={500} value={note} onChange={event => setNote(event.target.value)}/></label>
        {next === "dispatched" && <div className="reuse-shipment__courier"><p>{shipment.method === "courier" ? "Courier details are required." : "Add courier details if a courier is handling delivery."}</p>
          <label>Courier name<input maxLength={100} value={courier} onChange={event => setCourier(event.target.value)}/></label>
          <label>Courier tracking reference<input maxLength={120} value={reference} onChange={event => setReference(event.target.value)}/></label></div>}
        <button className="button button--primary" type="button" disabled={busy} onClick={() => void update(next)}>{busy ? "Saving update…" : `Update to ${human(next)}`}</button>
        {canReportFailure && <button className="button button--secondary" type="button" disabled={busy} onClick={() => void update("failed_delivery")}>Report failed delivery</button>}
      </div>}
      {canManage && status !== "delivered" && <details className="order-delay"><summary>Report a delivery delay</summary>
        <p>Keep the original estimate visible and record a revised range for the buyer.</p>
        <label>New earliest date<input type="date" value={revisedFrom} onChange={event => setRevisedFrom(event.target.value)}/></label>
        <label>New latest date<input type="date" value={revisedTo} onChange={event => setRevisedTo(event.target.value)}/></label>
        <label>Reason<textarea maxLength={500} value={delayReason} onChange={event => setDelayReason(event.target.value)}/></label>
        <button className="button button--secondary" type="button" disabled={busy} onClick={() => void update("delay")}>Save revised estimate</button>
      </details>}
      {seller && shipment.shipmentId && !canManage && <p role="status">No fulfillment action is available while the order or payment is in this state.</p>}
      <p className="trove-commerce__fineprint">Milestones are seller records. No live courier location or GPS feed is connected.</p>
      {!embedded && <Link className="button button--secondary" href={`${seller ? "/dashboard/reuse/orders" : "/account/reuse/orders"}/${orderId}`}>View order</Link>}
    </aside></div>}
  </section>;
}
