"use client";
import {heatmapBackground} from "@/lib/chart-theme";
import {useLocationId} from "@/services/geographic-navigation";
import {ThemeSelect} from "@/components/system/theme-select";

import { useCallback, useEffect, useRef, useState } from "react";
import Link from "next/link";
import Image from "next/image";
import { PublicShell } from "@/components/public/public-shell";
import { InsightBars, InsightNav } from "./insight-ui";
import { getTroveSellerInsights, type InsightFilters, type TroveSellerInsights } from "@/services/trove-seller-insights";
import { getBrowseAnalytics } from "@/services/trove-analytics";
import type { BrowseAnalytics } from "@/types/trove-analytics";

const initial: InsightFilters = { from: "", to: "", category: "", status: "all" };
const currency = (value?: string) => !value || !Number.isFinite(Number(value)) ? "—" : `Rs ${Number(value).toLocaleString("en-PK", { maximumFractionDigits: 2 })}`;
const percent = (value: number | null) => value == null ? "—" : `${value.toFixed(1)}%`;

export function NewProductInsightsPage() {
  const locationId=useLocationId();
  const [draft, setDraft] = useState<InsightFilters>(initial);
  const [data, setData] = useState<TroveSellerInsights | null>(null);
  const [state, setState] = useState<"loading" | "available" | "no_data" | "error">("loading");
  const [error, setError] = useState("");
  const [publicData, setPublicData] = useState<BrowseAnalytics | null>(null);
  const [publicLoading, setPublicLoading] = useState(true);
  const requestId = useRef(0);
  const load = useCallback(async (filters: InsightFilters) => {
    const currentRequest = ++requestId.current;
    setState("loading"); setError("");
    try { const result = await getTroveSellerInsights(filters); if (currentRequest !== requestId.current) return; setData(result); setState(result.status); }
    catch (reason) { if (currentRequest !== requestId.current) return; setData(null); setError(reason instanceof Error ? reason.message : "Insights are unavailable."); setState("error"); }
  }, []);
  useEffect(() => {
    let active = true;
    const requests = requestId;
    queueMicrotask(() => { if (active) void load(initial); });
    return () => { active = false; requests.current++; };
  }, [load]);
  useEffect(() => { let active = true; void getBrowseAnalytics({}).then(result => { if (active) { setPublicData(result); setPublicLoading(false); } }); return () => { active = false; }; }, [locationId]);
  function apply(event: React.FormEvent) {
    event.preventDefault();
    if (draft.from && draft.to && draft.from > draft.to) { setError("End date must be on or after start date."); return; }
    void load(draft);
  }
  const visible = state === "available" && data;
  const emptyLabel = state === "loading" ? "Calculating observations…" : state === "error" ? "Analytics service unavailable." : "No qualifying records in this scope.";
  const categories = data?.series.productCategories.map(item => item.category) ?? [];
  return <PublicShell><main className="insights-page detail-insights"><div className="page-container">
    <InsightNav active="new-products" />
    <header className="insights-hero"><p className="section-kicker">TROVE · New Product Marketplace</p><h1>New Product Insights</h1>
      <p>Public catalogue patterns and private seller performance from persisted records. Seller information requires your authorized TROVE store.</p>
      <Link href="/dashboard/new-products">Back to Seller Center</Link><Link href="/dashboard/new-products/analytics?section=audience">Audience & Engagement and commercial intelligence</Link></header>
    <section className="insights-panel" aria-labelledby="public-trove-heading"><h2 id="public-trove-heading">Public catalogue overview</h2><p>Published, discoverable listings only. Price and availability describe current supply, not purchases or seller revenue.</p>
      {publicLoading ? <p role="status">Loading public catalogue analysis…</p> : !publicData ? <p role="alert">Public catalogue analysis is temporarily unavailable.</p> : publicData.status === "no_data" ? <p role="status">No public listing observations yet.</p> : <><div className="insights-finance-grid"><div><dt>Public listings</dt><dd>{publicData.totalObservations.toLocaleString("en-PK")}</dd></div><div><dt>Median listed price</dt><dd>{publicData.statistics ? currency(String(publicData.statistics.medianPrice)) : "Insufficient data"}</dd></div><div><dt>Available listings</dt><dd>{publicData.statistics?.availabilityPercentage == null ? "Insufficient data" : percent(publicData.statistics.availabilityPercentage)}</dd></div><div><dt>Most frequent category</dt><dd>{publicData.statistics?.mostFrequentCategory ?? "Insufficient data"}</dd></div></div><div className="insights-grid"><PublicChart title="Public price distribution" source={publicData.charts?.priceHistogram} alt="Histogram of public TROVE listed prices in PKR" /><PublicChart title="Availability by category" source={publicData.charts?.categoryAvailability} alt="Bar comparison of current public listing availability percentages by category" /></div></>}
    </section>
    <h2 className="insights-private-title">Your TROVE seller performance</h2><p>Authorized, persisted listings, orders, payments, returns and published reviews. Date filters apply to order cohorts and review creation; inventory is current.</p>
    <form className="insights-filters" onSubmit={apply}>
      <label>From date<input type="date" value={draft.from ?? ""} max={draft.to || undefined} onChange={event => setDraft({ ...draft, from: event.target.value })} /></label>
      <label>To date<input type="date" value={draft.to ?? ""} min={draft.from || undefined} onChange={event => setDraft({ ...draft, to: event.target.value })} /></label>
      <label>Category<ThemeSelect value={draft.category ?? ""} onChange={event => setDraft({ ...draft, category: event.target.value })}><option value="">All categories</option>{categories.map(category => <option key={category} value={category}>{category}</option>)}</ThemeSelect></label>
      <label>Product<ThemeSelect value={draft.productId ?? ""} onChange={event => setDraft({ ...draft, productId: event.target.value })}><option value="">All products</option>{(data?.series.productPerformance ?? []).map(product => <option key={product.id} value={product.id}>{product.title}</option>)}</ThemeSelect></label>
      <label>Listing status<ThemeSelect value={draft.status ?? "all"} onChange={event => setDraft({ ...draft, status: event.target.value })}><option value="all">All statuses</option><option value="published">Published</option><option value="sold_out">Sold out</option><option value="draft">Draft</option><option value="deactivated">Deactivated</option><option value="archived">Archived</option></ThemeSelect></label>
      <div><button className="button button--primary" type="submit" disabled={state === "loading"}>Apply filters</button><button className="button button--secondary" type="button" onClick={() => { setDraft(initial); void load(initial); }}>Reset</button><button className="button button--quiet" type="button" onClick={() => void load(draft)}>Refresh</button></div>
    </form>
    <div className="insights-state" role={state === "error" ? "alert" : "status"} aria-live="polite">{state === "loading" ? "Calculating authorized seller insights…" : state === "error" ? error : state === "no_data" ? "No qualifying persisted records in this scope. Charts will populate when activity is recorded." : "Showing authorized persisted seller records."}</div>
    <section className="insights-summary" aria-label="TROVE seller indicators">
      <Metric label="Listings" value={visible ? String(data.counts.products) : "—"} detail="Current listings in the selected scope" />
      <Metric label="Available units" value={visible ? data.counts.availableUnits.toLocaleString("en-PK") : "—"} detail="Current stock, not historical inventory" />
      <Metric label="Reserved units" value={visible ? data.counts.currentReservedUnits.toLocaleString("en-PK") : "—"} detail="Current unexpired Safepay reservations" />
      <Metric label="Completed units" value={visible ? data.counts.completedUnits.toLocaleString("en-PK") : "—"} detail="Order-item quantities in completed orders" />
      <Metric label="Received return units" value={visible ? data.counts.receivedReturnUnits.toLocaleString("en-PK") : "—"} detail="Physically received; includes restockable and non-restockable" />
      <Metric label="Restocked return units" value={visible ? data.counts.restockedReturnUnits.toLocaleString("en-PK") : "—"} detail="Received units classified as restockable" />
      <Metric label="Non-restocked return units" value={visible ? data.counts.nonRestockedReturnUnits.toLocaleString("en-PK") : "—"} detail="Received units not restored to saleable stock" />
      <Metric label="Completed orders" value={visible ? String(data.counts.completedOrders) : "—"} detail="Recorded completed-order cohort" />
      <Metric label="Completion rate" value={visible ? percent(data.rates.completion) : "—"} detail="Completed orders / all orders" />
      <Metric label="Cancellation rate" value={visible ? percent(data.rates.cancellation) : "—"} detail="Cancelled orders / all orders" />
      <Metric label="Return rate" value={visible ? percent(data.rates.return) : "—"} detail="Returned orders / completed-order cohort" />
      <Metric label="Published review rating" value={visible && data.feedback.average != null ? `${data.feedback.average.toFixed(2)} / 5` : "—"} detail={visible ? `${data.feedback.count} published reviews` : "Published reviews only"} />
      <Metric label="Median listing price" value={visible ? currency(String(data.statistics.productPrice.median ?? "")) : "—"} detail="Current listing prices" />
    </section>
    <div className="insights-grid">
      <InsightBars title="Listings by category" description="Current listing count in each seller category." items={visible ? data.series.productCategories.map(row => [row.category, row.count]) : []} empty={emptyLabel} />
      <InsightBars title="Current availability" description="Current listing statuses; dated filters do not reconstruct stock history." items={visible ? Object.entries(data.counts.productStates) : []} empty={emptyLabel} />
      <WeeklyLine rows={visible ? data.series.weeklyOrders : []} empty={emptyLabel} />
      <InsightBars title="Completed quantity by category" description="Units in recorded completed orders, not unique buyers." items={visible ? data.series.categoryQuantity.map(row => [row.category, row.quantity]) : []} empty={emptyLabel} />
      <OrderStatusRing rows={visible ? data.series.orderStatuses : []} empty={emptyLabel} />
      <InsightBars title="Published review ratings" description="Count of public reviews by star rating." items={visible ? Object.entries(data.feedback.distribution).map(([star, count]) => [`${star} stars`, count]) : []} empty={emptyLabel} />
      <InsightBars title="Return reason Pareto" description="Requests by reason, sorted by frequency. A request is not a completed physical return." items={visible ? data.series.returnPareto.map(row => [row.reason.replaceAll("_", " "), row.count]) : []} empty={emptyLabel} />
      <ReturnHeatmap rows={visible ? data.series.categoryReasons : []} empty={emptyLabel} />
      <InsightBars title="Top products by completed units" description="At most 20 products with completed quantities; stock changes alone are not purchases." items={visible ? data.series.productPerformance.filter(row => row.completedQuantity > 0).sort((a,b) => b.completedQuantity - a.completedQuantity).slice(0,20).map(row => [row.title, row.completedQuantity]) : []} empty={emptyLabel} />
    </div>
    <section className="insights-panel"><h2>Payment and order value</h2><p>Whole-store totals for the selected order cohort. Refunds are counted only after provider confirmation or offline recording.</p>
      {visible && data.finance ? <dl className="insights-finance-grid"><div><dt>Completed-order value</dt><dd>{currency(data.finance.completedOrderValue)}</dd></div><div><dt>Settled merchandise</dt><dd>{currency(data.finance.settledMerchandise)}</dd></div><div><dt>Gross collected</dt><dd>{currency(data.finance.grossCollected)}</dd></div><div><dt>Completed refunds</dt><dd>{currency(data.finance.completedRefunds)}</dd></div><div><dt>Net collected</dt><dd>{currency(data.finance.netCollected)}</dd></div><div><dt>Pending refunds</dt><dd>{currency(data.finance.pendingRefunds)}</dd></div><div><dt>Cancelled-order value</dt><dd>{currency(data.finance.cancelledOrderValue)}</dd></div><div><dt>Settled orders</dt><dd>{data.finance.settledOrderCount}</dd></div></dl> : <p>{visible ? "Financial totals are shown only for the full store; clear category and product filters." : "Financial totals will appear when authorized data is available."}</p>}</section>
    <section className="insights-panel"><h2>Descriptive analysis</h2><p>Calculations use the available observations; insufficient samples are labelled.</p>{visible && <><dl className="insights-finance-grid"><div><dt>Mean completed order value</dt><dd>{currency(String(data.statistics.completedOrderValue.mean ?? ""))}</dd></div><div><dt>Median completed order value</dt><dd>{currency(String(data.statistics.completedOrderValue.median ?? ""))}</dd></div><div><dt>Population standard deviation</dt><dd>{currency(String(data.statistics.completedOrderValue.populationStdDev ?? ""))}</dd></div><div><dt>Mean order quantity</dt><dd>{data.statistics.completedOrderQuantity.mean?.toFixed(2) ?? "Insufficient data"}</dd></div><div><dt>Price outliers (IQR, n≥8)</dt><dd>{data.statistics.productPriceOutliers.status === "available" ? data.statistics.productPriceOutliers.outlierCount : "Insufficient data"}</dd></div><div><dt>Product correlation (n≥3)</dt><dd>{data.statistics.correlation.status === "available" ? "Descriptive matrix below" : "Insufficient data"}</dd></div></dl><CorrelationTable value={data.statistics.correlation} /></>}</section>
    <section className="insights-method"><p className="section-kicker">Definitions and limitations</p><h2>How these numbers are calculated</h2><div><p><strong>Source:</strong> seller-authorized records from the API and PostgreSQL, calculated by Python/Pandas/NumPy. No fixture or browser-local commercial data is included.</p><p><strong>Time:</strong> UTC records are grouped by Pakistan local calendar date. Order periods use placement date; reviews use review creation date. Listing status, price, stock and active reservations are current snapshots. Status filtering affects listings; category and product filtering also scope orders.</p><p><strong>Financial meaning:</strong> completed-order value is not received revenue. Gross and net collected use settled payment records. Pending refunds are separate.</p><p><strong>Quality:</strong> {visible ? `${Object.values(data.quality.invalid).reduce((sum, value) => sum + value, 0)} invalid source rows excluded; ${Object.values(data.quality.duplicatesRemoved).reduce((sum, value) => sum + value, 0)} duplicate identifiers removed.` : "Data quality details appear with authorized records."}</p></div></section>
  </div></main></PublicShell>;
}

function Metric({ label, value, detail }: { label: string; value: string; detail: string }) { return <article><span>{label}</span><strong>{value}</strong><p>{detail}</p></article>; }

function PublicChart({ title, source, alt }: { title: string; source?: string | null; alt: string }) { return <figure className="insights-panel"><h3>{title}</h3>{source ? <Image src={source} width={780} height={390} unoptimized alt={alt} style={{width:"100%",height:"auto"}} /> : <div className="insights-heatmap-empty" role="img" aria-label={`${title}: no observations`}>No qualifying public observations.</div>}</figure>; }

function CorrelationTable({ value }: { value: TroveSellerInsights["statistics"]["correlation"] }) {
  if (value.status !== "available" || !value.labels || !value.values) return <p>Product price, stock and completed-quantity correlation requires at least three eligible products.</p>;
  return <div className="insights-heatmap-scroll"><table className="insights-heatmap"><caption>Product-level Pearson correlations; descriptive only, no causal claim</caption><thead><tr><th scope="col">Measure</th>{value.labels.map(label => <th key={label} scope="col">{label}</th>)}</tr></thead><tbody>{value.labels.map((label, index) => <tr key={label}><th scope="row">{label}</th>{value.values?.[index]?.map((number, column) => <td key={value.labels?.[column] ?? column}>{number == null ? "—" : number.toFixed(3)}</td>)}</tr>)}</tbody></table></div>;
}

function WeeklyLine({ rows, empty }: { rows: { week: string; orderCount: number }[]; empty: string }) {
  const max = Math.max(1, ...rows.map(row => row.orderCount));
  const points = rows.map((row, index) => `${40 + index * 520 / Math.max(1, rows.length - 1)},${150 - row.orderCount * 110 / max}`).join(" ");
  return <section className="insights-panel"><h2>Weekly order activity</h2><p>Unique orders by placement week in Pakistan time. Vertical axis: orders; horizontal axis: week.</p>
    <div className="insights-line-frame" role="img" aria-label={rows.length ? `Weekly order activity: ${rows.map(row => `${row.week}: ${row.orderCount}`).join(", ")}` : "Empty weekly order chart, orders by week"}>
      <svg viewBox="0 0 600 190" preserveAspectRatio="none" aria-hidden="true"><path d="M40 25 V150 H575" fill="none" stroke="var(--chart-line-6)" strokeWidth="2"/><path d="M40 95 H575 M40 40 H575" fill="none" stroke="var(--chart-line-6)" strokeWidth="1"/>
        {rows.length > 1 && <polyline points={points} fill="none" stroke="var(--chart-line-1)" strokeWidth="3" strokeLinejoin="round"/>}
        {rows.map((row, index) => <circle key={row.week} cx={40 + index * 520 / Math.max(1, rows.length - 1)} cy={150 - row.orderCount * 110 / max} r="5" fill="var(--chart-2)"><title>{row.week}: {row.orderCount} orders</title></circle>)}
        <text x="8" y="42" fontSize="11" fill="var(--chart-3)">{max}</text><text x="20" y="154" fontSize="11" fill="var(--chart-3)">0</text></svg>
      {!rows.length && <span>{empty}</span>}</div><div className="insights-line-labels"><span>{rows.at(0)?.week ?? "Week"}</span><span>{rows.at(-1)?.week ?? "Week"}</span></div></section>;
}

function OrderStatusRing({ rows, empty }: { rows: { status: string; count: number }[]; empty: string }) {
  const colors = ["var(--chart-1)", "var(--chart-2)", "var(--chart-6)", "var(--chart-6)", "var(--chart-6)", "var(--chart-6)", "var(--chart-6)", "var(--chart-6)", "var(--chart-6)"];
  const total = rows.reduce((sum, row) => sum + row.count, 0);
  let offset = 0;
  const stops = rows.map((row, index) => { const start = offset; offset += row.count / total * 100; return `${colors[index % colors.length]} ${start}% ${offset}%`; });
  return <section className="insights-panel"><h2>Order status distribution</h2><p>Distinct orders by current lifecycle status.</p><div className="insights-ring-layout"><div className="insights-ring" style={{ background: total ? `conic-gradient(${stops.join(",")})` : "var(--chart-6)" }} role="img" aria-label={total ? rows.map(row => `${row.status}: ${row.count}`).join(", ") : empty}><span>{total ? total : "—"}<small>orders</small></span></div><ul className="insights-ring-legend">{rows.length ? rows.map((row, index) => <li key={row.status}><i style={{ background: colors[index % colors.length] }} />{row.status.replaceAll("_", " ")} <strong>{row.count}</strong></li>) : <li>{empty}</li>}</ul></div></section>;
}

function ReturnHeatmap({ rows, empty }: { rows: { category: string; reason: string; count: number }[]; empty: string }) {
  const categories = [...new Set(rows.map(row => row.category))];
  const reasons = [...new Set(rows.map(row => row.reason))];
  const max = Math.max(1, ...rows.map(row => row.count));
  return <section className="insights-panel"><h2>Return category × reason</h2><p>Request counts by category and reported reason. Color intensity represents frequency, not return severity.</p>
    {rows.length ? <div className="insights-heatmap-scroll"><table className="insights-heatmap"><caption>Return requests by category and reason</caption><thead><tr><th scope="col">Category</th>{reasons.map(reason => <th key={reason} scope="col">{reason.replaceAll("_", " ")}</th>)}</tr></thead><tbody>{categories.map(category => <tr key={category}><th scope="row">{category}</th>{reasons.map(reason => { const count = rows.find(row => row.category === category && row.reason === reason)?.count ?? 0; return <td key={reason} style={{ background: heatmapBackground(count,max) }} title={`${category}, ${reason.replaceAll("_", " ")}: ${count}`}><mark className="heatmap-value">{count}</mark></td>; })}</tr>)}</tbody></table></div> : <div className="insights-heatmap-empty" role="img" aria-label="Empty category by return reason heatmap">Category × return reason grid · {empty}</div>}</section>;
}
