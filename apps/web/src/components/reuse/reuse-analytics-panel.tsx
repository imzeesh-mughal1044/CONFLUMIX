"use client";
import "./reuse-workspace-polish.css";
import {ThemeSelect} from "@/components/system/theme-select";

import Link from "next/link";
import { useCallback, useEffect, useRef, useState } from "react";
import { Area, AreaChart, Bar, BarChart, CartesianGrid, Cell, Pie, PieChart, PolarAngleAxis, RadialBar, RadialBarChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { getReuseDashboardAnalytics, type ReuseAnalyticsFilters, type ReuseDashboardAnalytics } from "@/services/reuse-seller-analytics";
import { ReuseAdvancedAnalytics } from "./reuse-advanced-analytics";

const money = (value: string | null) => value === null ? "No observations" : `Rs ${Number(value).toLocaleString("en-PK", { maximumFractionDigits: 2 })}`;
const categoryColors = ["var(--chart-1)", "var(--chart-2)", "var(--chart-3)", "var(--chart-4)", "var(--chart-2)", "var(--chart-4)", "var(--chart-6)", "var(--chart-5)"];
const statusColors: Record<string, string> = { Published: "var(--chart-1)", Draft: "var(--chart-6)", Reserved: "var(--chart-3)", Sold: "var(--chart-4)", Deactivated: "var(--chart-6)", Expired: "var(--chart-5)", Transitioned: "var(--chart-6)" };
const conditionColors: Record<string, string> = { New: "var(--chart-1)", "Like New": "var(--chart-4)", Good: "var(--chart-4)", Fair: "var(--chart-5)", "Needs Repair": "var(--chart-2)", Refurbished: "var(--chart-3)" };
type CountRow = { label: string; count: number };

export function ReuseAnalyticsPanel({ full = false }: { full?: boolean }) {
  const [data, setData] = useState<ReuseDashboardAnalytics | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [category, setCategory] = useState("");
  const [condition, setCondition] = useState("");
  const [listingStatus, setListingStatus] = useState("");
  const [productId, setProductId] = useState("");
  const [allProducts, setAllProducts] = useState<NonNullable<ReuseDashboardAnalytics["products"]>>([]);
  const [applied, setApplied] = useState<ReuseAnalyticsFilters>({});
  const requestId = useRef(0);
  const load = useCallback(async (filters: ReuseAnalyticsFilters) => {
    const current = ++requestId.current;
    setLoading(true); setError("");
    try { const result = await getReuseDashboardAnalytics(filters); if (current === requestId.current) { setData(result); if (!filters.category && !filters.condition && !filters.listingStatus && !filters.productId) setAllProducts(result.products ?? []); } }
    catch (cause) { if (current === requestId.current) { setData(null); setError(cause instanceof Error ? cause.message : "Analytics unavailable."); } }
    finally { if (current === requestId.current) setLoading(false); }
  }, []);
  useEffect(() => { const activeRequest = requestId; let active = true; queueMicrotask(() => { if (active) void load({}); }); return () => { active = false; activeRequest.current++; }; }, [load]);
  const snapshot = data?.snapshot;
  return <section className="reuse-insights" aria-labelledby="reuse-insights-title" aria-busy={loading}>
    <div className="dashboard-section-title"><div><p className="section-kicker">Recorded listing activity</p><h2 id="reuse-insights-title">RELAY seller analytics</h2></div>{!full && <Link href="/dashboard/reuse/analytics">View analytics</Link>}</div>
    <p className="reuse-insights__description">Current listing states and asking prices are seller scoped. Date filters apply to listing activity and completed transactions; asking prices are not sale value.</p>
    <form className="reuse-insights__filters" onSubmit={(event) => { event.preventDefault(); if (from && to && from > to) { setError("From date must be on or before To date."); return; } const filters = { from: from || undefined, to: to || undefined, category: category || undefined, condition: condition || undefined, listingStatus: listingStatus || undefined, productId: productId || undefined }; setApplied(filters); void load(filters); }}>
      <label>From date<input type="date" value={from} max={to || undefined} onChange={(event) => setFrom(event.target.value)} /></label>
      <label>To date<input type="date" value={to} min={from || undefined} onChange={(event) => setTo(event.target.value)} /></label>
      {full && <><label>Category<ThemeSelect value={category} onChange={event => setCategory(event.target.value)}><option value="">All categories</option>{[...new Set(allProducts.map(row => row.category))].sort().map(value => <option key={value} value={value}>{value}</option>)}</ThemeSelect></label><label>Condition<ThemeSelect value={condition} onChange={event => setCondition(event.target.value)}><option value="">All conditions</option>{[...new Set(allProducts.map(row => row.condition))].sort().map(value => <option key={value} value={value}>{value.replaceAll("_", " ")}</option>)}</ThemeSelect></label><label>Listing status<ThemeSelect value={listingStatus} onChange={event => setListingStatus(event.target.value)}><option value="">All statuses</option>{[...new Set(allProducts.map(row => row.status))].sort().map(value => <option key={value} value={value}>{value}</option>)}</ThemeSelect></label><label>Product<ThemeSelect value={productId} onChange={event => setProductId(event.target.value)}><option value="">All products</option>{allProducts.map(row => <option key={row.id} value={row.id}>{row.title}</option>)}</ThemeSelect></label></>}
      <button className="button button--secondary" type="submit" disabled={loading}>Apply filters</button>
      {Object.values(applied).some(Boolean) && <button className="button button--secondary" type="button" onClick={() => { setFrom(""); setTo(""); setCategory(""); setCondition(""); setListingStatus(""); setProductId(""); setApplied({}); void load({}); }}>Clear</button>}
    </form>
    {loading && <p className="reuse-insights__state" role="status">Loading recorded RELAY analytics…</p>}
    {error && <div className="reuse-insights__state is-error" role="alert"><span>{error}</span><button type="button" onClick={() => void load(applied)}>Retry</button></div>}
    {!loading && !error && data?.status === "no_data" && <p className="reuse-insights__state" role="status">No seller listings have been recorded yet. Chart structure remains available.</p>}
    <div className="reuse-insights__kpis" aria-label="Listing analysis indicators">
      <Kpi label="Available listings" value={snapshot ? snapshot.available.toLocaleString("en-PK") : "—"} detail="Active and available now" />
      <Kpi label="Average asking price" value={snapshot ? money(snapshot.averageAskingPrice) : "—"} detail={snapshot ? `${snapshot.askingPriceSample} active price observations` : "Active listings only"} />
      <Kpi label="Median asking price" value={snapshot ? money(snapshot.medianAskingPrice) : "—"} detail="Active listings only" />
    </div>
    <div className="reuse-insights__kpis" aria-label="Negotiation analysis indicators">
      <Kpi label="Negotiations submitted" value={data?.offerAnalysis ? data.offerAnalysis.submittedNegotiations.toLocaleString("en-PK") : "—"} detail="Distinct seller negotiations" />
      <Kpi label="Offers accepted at least once" value={data?.offerAnalysis ? data.offerAnalysis.everAccepted.toLocaleString("en-PK") : "—"} detail="Agreement, not a completed sale" />
      <Kpi label="Offer acceptance rate" value={data?.offerAnalysis?.acceptanceRatePercent === null || !data?.offerAnalysis ? "No observations" : `${data.offerAnalysis.acceptanceRatePercent}%`} detail="Accepted / submitted negotiations" />
    </div>
    <div className="reuse-insights__kpis" aria-label="Completed transaction indicators">
      <Kpi label="Completed settled purchases" value={data?.commercial ? data.commercial.completedOrders.toLocaleString("en-PK") : "—"} detail="Delivered or handed over; payment recorded" />
      <Kpi label="Median merchandise sale" value={data?.commercial ? money(data.commercial.medianSale) : "—"} detail="Excludes delivery and pending payments" />
      <Kpi label="Median time to sale" value={data?.completedTransactions?.medianDaysFromPublication == null ? "No observations" : `${data.completedTransactions.medianDaysFromPublication} days`} detail="Publication to completion" />
    </div>
    <div className="reuse-insights__charts">
      <ActivityChart points={data?.charts.weeklyListingActivity ?? []} message={error ? "Analytics unavailable" : loading ? "Loading observations…" : "No listings recorded for this period"} />
      <StatusChart rows={data?.charts.statusDistribution ?? []} message={error ? "Analytics unavailable" : "No listing states recorded"} />
      <CategoryChart rows={data?.charts.categoryDistribution ?? []} message={error ? "Analytics unavailable" : "No active listings recorded"} />
      <ConditionChart rows={data?.charts.conditionDistribution ?? []} message={error ? "Analytics unavailable" : "No active conditions recorded"} />
    </div>
    {full && !loading && !error && <ReuseAdvancedAnalytics data={data} />}
    {full && <details className="reuse-insights__method"><summary>Professional report definitions</summary><dl>
      <div><dt>Listing activity</dt><dd>{data?.definitions.activity ?? "Listing activity is grouped by Pakistan-local week."}</dd></div>
      <div><dt>Asking prices</dt><dd>{data?.definitions.askingPrice ?? "Asking prices are not completed transaction values."}</dd></div>
      <div><dt>Negotiations</dt><dd>{data?.offerAnalysis?.definition ?? "Offer analysis requires persisted negotiation records."}</dd></div>
      <div><dt>Completed transactions</dt><dd>{data?.completedTransactions?.definition ?? "Completed transaction analysis requires persisted records."}</dd></div>
      <div><dt>Return requests in this period</dt><dd>{data?.completedTransactions?.returnRequestCount ?? "—"}</dd></div>
    </dl></details>}
  </section>;
}

function Kpi({ label, value, detail }: { label: string; value: string; detail: string }) { return <article><span>{label}</span><strong>{value}</strong><small>{detail}</small></article>; }

function ActivityChart({ points, message }: { points: { week: string; count: number }[]; message: string }) {
  const visible = points.slice(-16);
  return <figure className="reuse-insights__chart"><h3>Listing activity over time</h3><p className="reuse-insights__chart-subtitle">Listings created per Pakistan-local week</p><div className="reuse-insights__plot" role="img" aria-label={`Listing activity: ${visible.map((point) => `${point.week}, ${point.count}`).join("; ") || message}`}><ResponsiveContainer width="100%" height={195}><AreaChart data={visible} margin={{ top: 12, right: 14, left: -14, bottom: 2 }}><defs><linearGradient id="reuseActivityFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="var(--chart-1)" stopOpacity={0.24}/><stop offset="100%" stopColor="var(--chart-1)" stopOpacity={0.02}/></linearGradient></defs><CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" vertical={false}/><XAxis dataKey="week" tickFormatter={(value: string) => new Date(`${value}T00:00:00`).toLocaleDateString("en-PK", { day: "numeric", month: "short" })} tick={{ fontSize: 11, fill: "var(--chart-axis-text)" }} tickLine={false} axisLine={false} minTickGap={24}/><YAxis allowDecimals={false} domain={[0, Math.max(1, ...visible.map((point) => point.count))]} allowDataOverflow ticks={visible.length === 1 && visible[0].count === 1 ? [0, 1] : undefined} tick={{ fontSize: 11, fill: "var(--chart-axis-text)" }} tickLine={false} axisLine={false} width={35}/><Tooltip labelFormatter={(label) => `Week of ${label}`} formatter={(value) => [`${value} listings`, "Created"]} contentStyle={{ borderRadius: 10, border: "1px solid #dde4e5" }}/><Area isAnimationActive={false} type="linear" dataKey="count" stroke="var(--chart-line-1)" strokeWidth={3} fill="url(#reuseActivityFill)" dot={{ r: 4, fill: "var(--chart-1)", stroke: "var(--chart-bg)", strokeWidth: 2 }} activeDot={{ r: 6 }}/></AreaChart></ResponsiveContainer>{!visible.length && <EmptyOverlay message={message}/>}</div><figcaption>{visible.length === 1 ? `One observed week: ${visible[0].week} · ${visible[0].count} listing${visible[0].count === 1 ? "" : "s"}` : "Counts, not asking prices or sales"}</figcaption></figure>;
}

function StatusChart({ rows, message }: { rows: CountRow[]; message: string }) {
  const used = rows.filter((row) => row.count > 0);
  const total = used.reduce((sum, row) => sum + row.count, 0);
  return <figure className="reuse-insights__chart"><h3>Listing status distribution</h3><p className="reuse-insights__chart-subtitle">Current seller listing states</p><div className="reuse-insights__donut-layout"><div className="reuse-insights__donut" role="img" aria-label={`Listing statuses: ${used.map((row) => `${row.label} ${row.count}`).join(", ") || message}`}><ResponsiveContainer width="100%" height={188}><PieChart><Pie isAnimationActive={false} data={used} dataKey="count" nameKey="label" startAngle={90} endAngle={-270} innerRadius={58} outerRadius={82} paddingAngle={used.length > 1 ? 2 : 0} stroke={used.length > 1 ? "var(--chart-bg)" : "none"} strokeWidth={used.length > 1 ? 2 : 0}>{used.map((row) => <Cell key={row.label} fill={statusColors[row.label] ?? "var(--chart-6)"}/>)}</Pie><Tooltip formatter={(value, name) => [`${value} listings (${total ? Math.round(Number(value) / total * 100) : 0}%)`, name]} contentStyle={{ borderRadius: 10, border: "1px solid #dde4e5" }}/></PieChart></ResponsiveContainer><div className="reuse-insights__donut-total"><strong>{total}</strong><span>listings</span></div>{!total && <EmptyOverlay message={message}/>}</div><ul className="reuse-insights__legend">{rows.map((row) => <li key={row.label}><i style={{ background: statusColors[row.label] ?? "var(--chart-6)" }}/><span>{row.label}</span><strong>{row.count}</strong><small>{total ? `${Math.round(row.count / total * 100)}%` : "0%"}</small></li>)}</ul></div><figcaption>Genuine current status counts</figcaption></figure>;
}

function CategoryChart({ rows, message }: { rows: CountRow[]; message: string }) {
  const used = rows.filter((row) => row.count > 0);
  return <figure className="reuse-insights__chart"><h3>Listings by category</h3><p className="reuse-insights__chart-subtitle">Current published listings</p><div className="reuse-insights__plot reuse-insights__plot--scroll" role="img" aria-label={`Categories: ${used.map((row) => `${row.label} ${row.count}`).join(", ") || message}`}><div style={{ minWidth: used.length > 6 ? used.length * 78 : "100%", height: 195 }}><ResponsiveContainer width="100%" height="100%"><BarChart data={used} margin={{ top: 24, right: 10, left: -14, bottom: 0 }} barCategoryGap={used.length === 1 ? "76%" : "22%"}><CartesianGrid stroke="#e4eaeb" strokeDasharray="3 5" vertical={false}/><XAxis dataKey="label" tick={{ fontSize: 10, fill: "#607173" }} tickLine={false} axisLine={false} interval={0} tickFormatter={(value: string) => value.length > 12 ? `${value.slice(0, 11)}…` : value}/><YAxis allowDecimals={false} domain={[0, Math.max(1, ...used.map((row) => row.count))]} allowDataOverflow ticks={used.length === 1 && used[0].count === 1 ? [0, 1] : undefined} tick={{ fontSize: 11, fill: "#607173" }} tickLine={false} axisLine={false} width={35}/><Tooltip formatter={(value) => [`${value} listings`, "Published"]} contentStyle={{ borderRadius: 10, border: "1px solid #dde4e5" }}/><Bar isAnimationActive={false} dataKey="count" radius={[6, 6, 0, 0]} barSize={used.length === 1 ? 48 : undefined} maxBarSize={48} label={{ position: "top", fill: "#33494a", fontSize: 11 }}>{used.map((row, index) => <Cell key={row.label} fill={categoryColors[index % categoryColors.length]}/>)}</Bar></BarChart></ResponsiveContainer></div>{!used.length && <EmptyOverlay message={message}/>}</div><figcaption>{used.length > 6 ? "Scroll horizontally to see all categories" : "Actual published listing counts"}</figcaption></figure>;
}

function ConditionChart({ rows, message }: { rows: CountRow[]; message: string }) {
  const total = rows.reduce((sum, row) => sum + row.count, 0);
  return <figure className="reuse-insights__chart"><h3>Product condition distribution</h3><p className="reuse-insights__chart-subtitle">Share of current published listings</p><div className="reuse-insights__conditions" role="img" aria-label={`Conditions: ${rows.map((row) => `${row.label} ${row.count}`).join(", ") || message}`}>{rows.map((row) => { const percent = total ? row.count / total * 100 : 0; return <div className="reuse-insights__condition" key={row.label} title={`${row.label}: ${row.count} listings, ${Math.round(percent)}%`}><RadialBarChart width={54} height={54} cx={27} cy={27} innerRadius={17} outerRadius={25} startAngle={90} endAngle={-270} data={[{ value: percent, fill: conditionColors[row.label] ?? "var(--chart-6)" }]}><PolarAngleAxis type="number" domain={[0, 100]} tick={false}/><RadialBar isAnimationActive={false} dataKey="value" background={{ fill: "var(--chart-6)" }} cornerRadius={6}/></RadialBarChart><span>{row.label}<small>{row.count} listing{row.count === 1 ? "" : "s"}</small></span><strong>{Math.round(percent)}%</strong></div>; })}{!total && <p className="reuse-insights__condition-empty" role="status">{message}</p>}</div><figcaption>Each arc is its share of {total} applicable listing{total === 1 ? "" : "s"}</figcaption></figure>;
}

function EmptyOverlay({ message }: { message: string }) { return <div className="reuse-insights__overlay" role="status">{message}</div>; }
