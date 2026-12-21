"use client";
import {confirmAction} from "@/components/system/feedback-provider";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { ReuseShipmentPanel } from "@/components/reuse/reuse-shipment-panel";
import {
  cancelReuseOrder, getBuyerReuseOrder, getSellerReuseOrder,
  listBuyerReuseOrders, listSellerReuseOrders, recordReuseCashSettlement,
  resumeReuseSafepayOrder, verifyReuseSafepayOrder,
  type ReuseOrderDetail, type ReuseOrderSummary, type ReuseOrderListSummary,
} from "@/services/reuse-commerce-api";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR" });
const date = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeZone: "Asia/Karachi" });
const human = (value: string) => value.replaceAll("_", " ");

export function ReuseOrdersPage({ seller = false, orderId, issuesOnly = false }: { seller?: boolean; orderId?: string; issuesOnly?: boolean }) {
  const router = useRouter();
  const [items, setItems] = useState<ReuseOrderSummary[]>([]);
  const [summary,setSummary]=useState<ReuseOrderListSummary|null>(null);
  const [section,setSection]=useState("all");
  const [query,setQuery]=useState("");
  const [sort,setSort]=useState("newest");
  const [record, setRecord] = useState<ReuseOrderDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [reason, setReason] = useState("");
  const base = seller ? "/dashboard/reuse/orders" : "/account/reuse/orders";
  const load = useCallback(async () => {
    try {
      if (orderId) setRecord(await (seller ? getSellerReuseOrder(orderId) : getBuyerReuseOrder(orderId)));
      else if(seller){const result=await listSellerReuseOrders();
        setItems(result.items);setSummary(result.summary);}
      else setItems((await listBuyerReuseOrders()).items);
      setError("");
    } catch (cause) {
      if ((cause as { status?: number }).status === 401) {
        router.replace(`/auth/login?next=${encodeURIComponent(orderId ? `${base}/${orderId}` : base)}`);
        return;
      }
      setError(cause instanceof Error ? cause.message : "Orders could not be loaded.");
    } finally { setLoading(false); }
  }, [base, orderId, router, seller]);
  useEffect(() => { queueMicrotask(() => void load()); }, [load]);
  const order = record?.order;
  async function cancel() {
    if (!order || reason.trim().length < 5 || busy) return;
    if (!await confirmAction("Cancel this unfulfilled order and restore its item quantity?")) return;
    setBusy(true); setError("");
    try { await cancelReuseOrder(order.id, order.version, reason.trim(), seller); setReason(""); await load(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Order cancellation failed."); }
    finally { setBusy(false); }
  }
  async function settle() {
    if (!order || busy || !await confirmAction("Record that cash was collected outside CONFLUMIX for this completed order?")) return;
    setBusy(true);
    try { await recordReuseCashSettlement(order.id); await load(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Cash settlement could not be recorded."); }
    finally { setBusy(false); }
  }
  async function resume() {
    if (!order || busy) return;
    setBusy(true);
    try { const result = await resumeReuseSafepayOrder(order.id); window.location.assign(result.checkoutUrl); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Safepay checkout is unavailable."); setBusy(false); }
  }
  async function verify() {
    if (!order || busy) return;
    setBusy(true);
    try { await verifyReuseSafepayOrder(order.id); await load(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Payment could not be verified yet."); }
    finally { setBusy(false); }
  }
  const sections=[
    ["all","All orders"],["pending","Pending payment"],["purchased","Confirmed"],
    ["processing","Processing"],["completed","Completed"],["cancelled","Cancelled"]
  ] as const;
  const inSection=(item:ReuseOrderSummary,value:string)=>value==="all"||
    (value==="processing"?item.status==="purchased"&&["processing","dispatched","out_for_delivery"].includes(item.shipmentStatus??""):
      value==="purchased"?item.status==="purchased"&&!(["processing","dispatched","out_for_delivery"].includes(item.shipmentStatus??"")):item.status===value);
  const scoped=issuesOnly?items.filter(item=>item.returnStatus||item.status==="cancelled"):items;
  const visible=scoped.filter(item=>inSection(item,section)&&
    `${item.reference} ${item.title}`.toLowerCase().includes(query.trim().toLowerCase()))
    .sort((a,b)=>sort==="oldest"?a.createdAt.localeCompare(b.createdAt):b.createdAt.localeCompare(a.createdAt));
  const count=(value:string)=>summary?value==="all"?summary.total:value==="pending"?summary.pending:
    value==="purchased"?summary.open-summary.processing:value==="processing"?summary.processing:
    value==="completed"?summary.completed:summary.cancelled:items.filter(item=>inSection(item,value)).length;
  return <PublicShell><main className="page-container trove-commerce reuse-orders orders-page">
    <nav className="product-breadcrumb" aria-label="Breadcrumb"><Link href={seller ? "/dashboard/reuse" : "/reuse"}>RELAY</Link><span>›</span><Link href={base}>{seller ? "Seller orders" : "Your orders"}</Link>{orderId && <><span>›</span><span aria-current="page">Order details</span></>}</nav>
    <header className="trove-commerce__heading"><p className="section-kicker">{seller ? "RELAY Seller Center" : "Your RELAY purchases"}</p><h1>{orderId ? "Order details" : issuesOnly ? "Returns and cancellations" : seller ? "RELAY orders" : "Your RELAY orders"}</h1><p>Offers, reservations, payment, and fulfillment are tracked separately.</p></header>
    {error && <p className="trove-commerce__error" role="alert">{error}</p>}
    {loading ? <p role="status">Loading orders…</p> : orderId ? !order ? <p>Order unavailable.</p> : <article className="trove-commerce__panel">
      <h2>{order.title}</h2><p><strong>{order.reference}</strong> · {date.format(new Date(order.createdAt))}</p>
      <dl className="reuse-orders__facts"><div><dt>Order</dt><dd>{human(order.status)}</dd></div><div><dt>Payment</dt><dd>{human(order.paymentState)}</dd></div><div><dt>Fulfillment</dt><dd>{human(order.deliveryMethod ?? "Unselected")}</dd></div><div><dt>Quantity</dt><dd>{order.quantity}</dd></div><div><dt>Agreed price</dt><dd>{money.format(order.agreedPrice)}</dd></div><div><dt>Delivery</dt><dd>{money.format(order.deliveryCharge)}</dd></div><div><dt>Total</dt><dd>{money.format(order.total)}</dd></div></dl>
      {order.originalAskingPrice !== null && order.originalAskingPrice !== order.agreedPrice && <p>Original asking price: {money.format(order.originalAskingPrice)}. The accepted amount is preserved.</p>}
      {order.paymentState === "pending_sandbox" && <p role="status">Safepay Sandbox is awaiting independent server verification. The browser return alone does not confirm payment.</p>}
      {!seller && order.paymentMethod === "safepay_sandbox" && order.paymentState === "pending_sandbox" && <div className="reuse-orders__actions"><button className="button button--secondary" disabled={busy} onClick={() => void resume()}>Continue Sandbox checkout</button><button className="button button--secondary" disabled={busy} onClick={() => void verify()}>Refresh payment status</button></div>}
      {order.paymentMethod === "cod" && order.paymentState === "not_collected" && <p>Cash on Delivery has not been collected.</p>}
      {order.paymentMethod === "cash_handover" && order.paymentState === "not_collected" && <p>Cash at handover has not been collected.</p>}
      {order.cancellationReason && <p>Cancellation reason: {order.cancellationReason}</p>}
      {order.deliveryMethod !== "local_collection" && <div className="reuse-orders__shipment">
        <ReuseShipmentPanel orderId={order.id} seller={seller} embedded onUpdated={load}/>
        <Link className="button button--secondary" href={`${base}/${order.id}/tracking`}>{seller ? "Open full delivery timeline" : "Open full tracking page"}</Link>
      </div>}
      {order.deliveryMethod === "local_collection" && <p><Link className="button button--secondary" href={`${base}/${order.id}/handover`}>Inspection and handover</Link></p>}
      <p><Link className="button button--secondary" href={`${base}/${order.id}/returns`}>{seller?"Manage return":"Return or refund status"}</Link></p>
      {!seller&&order.status==="completed"&&<p><Link className="button button--secondary" href={`${base}/${order.id}/review`}>Review completed purchase</Link></p>}
      {order.estimateFrom && order.estimateTo && <p>Original delivery estimate: {order.estimateFrom} to {order.estimateTo}.</p>}
      {(order.status === "pending" || order.status === "purchased") && order.paymentState === "not_collected" && (!order.shipmentStatus || ["placed", "confirmed"].includes(order.shipmentStatus)) && <details className="trove-commerce__cancel"><summary>Cancel before fulfillment</summary><label htmlFor="reuse-order-reason">Reason</label><textarea id="reuse-order-reason" minLength={5} maxLength={500} value={reason} onChange={event => setReason(event.target.value)} /><button className="button button--secondary" disabled={busy || reason.trim().length < 5} onClick={() => void cancel()}>Confirm cancellation</button></details>}
      {seller && order.status === "completed" && order.paymentState === "not_collected" && ["cod", "cash_handover"].includes(order.paymentMethod ?? "") && <button className="button button--secondary" disabled={busy} onClick={() => void settle()}>Record offline cash settlement</button>}
      <h3>Order history</h3><ol>{record?.history.map((event, index) => <li key={`${event.at}-${index}`}><strong>{human(event.to)}</strong> · {date.format(new Date(event.at))}{event.note && ` — ${event.note}`}</li>)}</ol>
      <Link href={base}>Back to orders</Link>
    </article> : <>
      {seller&&!issuesOnly&&<><section className="orders-summary" aria-label="RELAY order summary">
        <article><span>All orders</span><strong>{count("all")}</strong></article>
        <article><span>Pending payment</span><strong>{count("pending")}</strong></article>
        <article><span>Confirmed or in delivery</span><strong>{summary?.open??items.filter(item=>item.status==="purchased").length}</strong></article>
        <article><span>Completed</span><strong>{count("completed")}</strong></article>
      </section><nav className="management-sections" aria-label="Order sections">{sections.map(([value,label])=><button type="button" key={value} className={section===value?"is-active":""} aria-current={section===value?"page":undefined} onClick={()=>setSection(value)}>{label} <span>{count(value)}</span></button>)}</nav>
      <section className="orders-controls" aria-label="Search and sort RELAY orders"><label><span>Search orders</span><input value={query} onChange={event=>setQuery(event.target.value)} placeholder="Reference or listing title"/></label><label><span>Sort</span><ThemeSelect value={sort} onChange={event=>setSort(event.target.value)}><option value="newest">Newest first</option><option value="oldest">Oldest first</option></ThemeSelect></label></section></>}
      {seller&&summary&&summary.total>items.length&&<p role="status">Showing the latest {items.length} of {summary.total} orders. Section counts include all orders; search covers the loaded records.</p>}
      {visible.length===0?<section className="management-empty"><h2>{scoped.length===0?issuesOnly?"No returns or cancellations":"No RELAY orders yet":"No matching orders"}</h2><p>{scoped.length===0?"Recorded orders and requests appear here.":"Try another section or search term."}</p></section>:<>
        <div className="orders-table-wrap"><table className="orders-table"><thead><tr><th>Order</th><th>Placed</th><th>Total</th><th>Payment</th><th>Status</th><th>Action</th></tr></thead><tbody>{visible.map(item=><tr key={item.id}><td><strong>{item.reference}</strong><small>{item.title}</small></td><td>{date.format(new Date(item.createdAt))}</td><td>{money.format(item.total)}</td><td>{human(item.paymentState)}</td><td><span className={`order-state order-state--${item.status}`}>{human(item.status)}</span></td><td><Link className="order-detail-link" href={`${base}/${item.id}`}>View order</Link></td></tr>)}</tbody></table></div>
        <div className="order-cards">{visible.map(item=><article key={item.id}><h2>{item.reference}</h2><p>{item.title}</p><dl><div><dt>Total</dt><dd>{money.format(item.total)}</dd></div><div><dt>Payment</dt><dd>{human(item.paymentState)}</dd></div><div><dt>Status</dt><dd>{human(item.status)}</dd></div></dl><Link className="button button--secondary" href={`${base}/${item.id}`}>View order</Link></article>)}</div>
      </>}
    </>}
  </main></PublicShell>;
}
