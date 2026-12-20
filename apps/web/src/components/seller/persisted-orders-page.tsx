"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { getSellerTroveOrderAnalysis, getSellerTroveOrderSectionCounts, listSellerTroveOrders, type OrderAnalysis, type OrderSectionCounts, type OrderSummary } from "@/services/trove-commerce-api";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR" });
const date = new Intl.DateTimeFormat("en-PK", { dateStyle: "medium" });

export function PersistedOrdersPage() {
  const [orders, setOrders] = useState<OrderSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [analysis, setAnalysis] = useState<OrderAnalysis | null>(null);
  const [analysisError, setAnalysisError] = useState("");
  const [query, setQuery] = useState("");
  const [status, setStatus] = useState("all");
  const [sort, setSort] = useState("newest");
  const [page, setPage] = useState(1);
  const [hasMore, setHasMore] = useState(false);
  const [total, setTotal] = useState(0);
  const [sectionCounts,setSectionCounts]=useState<OrderSectionCounts|null>(null);
  useEffect(() => {
    let live = true;
    const timer = window.setTimeout(() => {
      listSellerTroveOrders({ q: query, status:status==="archived"?"all":status, archived:status==="archived", sort }).then(result => {
        if (!live) return;
        setOrders(result.items); setPage(1); setHasMore(result.hasMore); setTotal(result.total); setError("");
      }).catch(cause => { if (live) setError(cause instanceof Error ? cause.message : "Orders unavailable."); })
        .finally(() => { if (live) setLoading(false); });
    }, 250);
    return () => { live = false; window.clearTimeout(timer); };
  }, [query, status, sort]);
  useEffect(() => {
    let live = true;
    getSellerTroveOrderAnalysis().then(result => { if (live) setAnalysis(result); })
      .catch(cause => { if (live) setAnalysisError(cause instanceof Error ? cause.message : "Order analysis unavailable."); });
    return () => { live = false; };
  }, []);
  useEffect(()=>{let live=true;void getSellerTroveOrderSectionCounts().then(result=>{if(live)setSectionCounts(result)}).catch(()=>{});return()=>{live=false}},[status]);
  async function loadMore() {
    try {
      const result = await listSellerTroveOrders({ q: query, status:status==="archived"?"all":status, archived:status==="archived", sort, page: page + 1 });
      setOrders(current => [...current, ...result.items]); setPage(result.page); setHasMore(result.hasMore);
    } catch (cause) { setError(cause instanceof Error ? cause.message : "More orders could not be loaded."); }
  }
  const pending = analysis ? ["pending", "confirmed", "processing"].reduce((sum,key) => sum + (analysis.statusCounts[key] ?? 0),0) : null;
  return <PublicShell><main className="page-container orders-page">
    <header className="orders-header"><div><Link href="/dashboard/new-products">← Seller dashboard</Link>
      <p className="section-kicker">TROVE · New Product Marketplace</p><h1>Orders</h1>
      <p>Saved customer orders for your store. Payment state and fulfillment state are separate.</p></div></header>
    {loading ? <div className="management-loading" role="status">Loading saved orders…</div> : error ?
      <section className="management-empty" role="alert"><h2>Orders unavailable</h2><p>{error}</p></section> : <>
      <section className="orders-summary" aria-label="Order summary"><article><span>Matching orders</span><strong>{total}</strong></article>
        <article><span>Open fulfillment · all orders</span><strong>{pending ?? "—"}</strong></article>
        <article><span>Completed · all orders</span><strong>{analysis?.statusCounts.completed ?? "—"}</strong></article>
        <article><span>Loaded on this page</span><strong>{orders.length}</strong></article></section>
      <section className="orders-analysis" aria-label="Order value analysis">
        <div><p className="section-kicker">NPM-14 · Descriptive analysis</p><h2>Order patterns</h2></div>
        {analysisError ? <p role="status">Analysis service unavailable: {analysisError}</p> : !analysis ?
          <p role="status">Calculating order statistics…</p> : analysis.status === "no_data" ?
          <p>No saved orders to analyze yet.</p> : analysis.typicalValue ? <>
            <dl><div><dt>Typical order value · median</dt><dd>{money.format(analysis.typicalValue.median)}</dd></div>
              <div><dt>Mean order value</dt><dd>{money.format(analysis.typicalValue.mean)}</dd></div>
              <div><dt>Order value spread · population SD</dt><dd>{money.format(analysis.typicalValue.populationStdDev)}</dd></div>
              <div><dt>Ordered units</dt><dd>{analysis.quantity?.total ?? "—"}</dd></div></dl>
            <p>Statuses: {Object.entries(analysis.statusCounts).map(([name,count]) => `${name.replaceAll("_"," ")} ${count}`).join(" · ")}</p>
            <p>{analysis.outliers.status === "available" ?
              `${analysis.outliers.count} unusually large order values by the IQR rule. This does not imply fraud.` :
              `IQR outlier analysis needs at least ${analysis.outliers.minimum} valid orders.`}</p>
          </> : <p>Order data is insufficient for value statistics.</p>}
      </section>
      <nav className="management-sections" aria-label="Order sections">{(["all","pending","confirmed","processing","completed","cancelled","archived"] as const).map(value=><button key={value} type="button" className={status===value?"is-active":""} aria-current={status===value?"page":undefined} onClick={()=>setStatus(value)}>{value==="all"?"All Orders":value==="archived"?"Archived":value.replaceAll("_"," ")} <span>{sectionCounts?.[value]??"—"}</span></button>)}<Link href="/dashboard/new-products/reviews">Returns <span>{sectionCounts?.returns??"—"}</span></Link></nav>
      <section className="orders-controls" aria-label="Search and filter orders"><label><span>Search orders</span>
        <input value={query} onChange={event => setQuery(event.target.value)} placeholder="Order reference or product" /></label>
        <label><span>Status</span><ThemeSelect value={status} onChange={event => setStatus(event.target.value)}>
          <option value="all">All statuses</option>{["pending", "confirmed", "processing", "completed", "cancelled", "archived"].map(value => <option value={value} key={value}>{value}</option>)}</ThemeSelect></label>
        <label><span>Sort</span><ThemeSelect value={sort} onChange={event => setSort(event.target.value)}><option value="newest">Newest first</option><option value="oldest">Oldest first</option></ThemeSelect></label></section>
      {total === 0 && !query && status === "all" ? <section className="management-empty"><h2>No customer orders yet</h2><p>Orders placed through the saved TROVE checkout will appear here.</p></section> :
        orders.length === 0 ? <section className="management-empty"><h2>No matching orders</h2><p>Try another reference or status.</p></section> :
        <><div className="orders-table-wrap"><table className="orders-table"><thead><tr><th>Order</th><th>Placed</th><th>Total</th><th>Payment</th><th>Fulfillment</th><th>Action</th></tr></thead>
          <tbody>{orders.map(order => <tr key={order.id}><td><strong>{order.reference}</strong></td><td>{date.format(new Date(order.placedAt))}</td><td>{money.format(order.total)}</td>
            <td>{order.paymentState.replaceAll("_", " ")}{order.paymentMethod === "safepay_sandbox" && <small>Sandbox test</small>}</td>
            <td><span className={`order-state order-state--${order.status}`}>{order.status}</span></td><td><Link className="order-detail-link" href={`/dashboard/new-products/orders/${order.id}`}>View details</Link></td></tr>)}</tbody></table></div>
        <div className="order-cards">{orders.map(order => <article key={order.id}><h2>{order.reference}</h2><p>{date.format(new Date(order.placedAt))}</p>
          <dl><div><dt>Total</dt><dd>{money.format(order.total)}</dd></div><div><dt>Payment</dt><dd>{order.paymentState.replaceAll("_", " ")}</dd></div><div><dt>Fulfillment</dt><dd>{order.status}</dd></div></dl>
          <Link className="button button--secondary" href={`/dashboard/new-products/orders/${order.id}`}>View details</Link></article>)}</div>
        {hasMore && <button className="button button--secondary" type="button" onClick={() => void loadMore()}>Load more orders</button>}</>}
    </>}
  </main></PublicShell>;
}
