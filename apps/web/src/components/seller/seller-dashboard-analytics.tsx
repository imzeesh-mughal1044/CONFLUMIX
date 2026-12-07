"use client";

import Image from "next/image";
import Link from "next/link";
import { useState } from "react";
import type { SellerDashboardAnalytics } from "@/types/seller-dashboard-analytics";

type Filters = { from?: string; to?: string; category?: string };

export function SellerDashboardAnalyticsPanel({ data, loading, error, onRetry, onApplyFilters }: {
  data: SellerDashboardAnalytics | null;
  loading: boolean;
  error: string;
  onRetry: () => void;
  onApplyFilters?: (filters: Filters) => void;
}) {
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const available = !loading && !error && data?.status === "available";
  const noData = !loading && !error && data?.status === "no_data";
  const unavailable = !loading && Boolean(error || !data);
  const unauthorized = /not authorized|sign in/i.test(error);
  const latestWeek = data?.kpis.weeklyOrderActivity.at(-1);
  const money = (value: number | null | undefined) => value == null ? "No observations" : `Rs ${value.toLocaleString("en-PK", { maximumFractionDigits: 2 })}`;
  const percent = (value: number | null | undefined) => value == null ? "No observations" : `${value.toFixed(1)}%`;
  const number = (value: number | null | undefined) => value == null ? "No observations" : value.toLocaleString("en-PK", { maximumFractionDigits: 2 });

  return <section className="seller-analytics" aria-labelledby="seller-analytics-title" aria-busy={loading}>
    <div className="dashboard-section-title"><div><p className="section-kicker">Recorded activity</p><h2 id="seller-analytics-title">Seller performance analytics</h2></div><Link href="/insights/new-products">View analytics</Link></div>
    <p className="seller-analytics__definition">{data?.definitions.valueMeaning ?? "Authorized seller records are calculated by the analytical service; unavailable data is never replaced with sample values."}</p>
    <form className="seller-analytics__filters" onSubmit={(event) => { event.preventDefault(); onApplyFilters?.({ from: from || undefined, to: to || undefined }); }}>
      <label><span>From date</span><input type="date" value={from} max={to || undefined} onChange={(event) => setFrom(event.target.value)}/></label>
      <label><span>To date</span><input type="date" value={to} min={from || undefined} onChange={(event) => setTo(event.target.value)}/></label>
      <button className="button button--secondary" type="submit" disabled={loading || !onApplyFilters}>Apply date range</button>
    </form>

    {loading && <StateMessage tone="loading" title="Loading recorded seller analytics…" text="The chart structure remains visible while authorized records are calculated."/>}
    {noData && <StateMessage tone="empty" title="No marketplace activity recorded yet" text="Charts will populate automatically when eligible products and orders are persisted."/>}
    {unavailable && <StateMessage tone="warning" title={unauthorized ? "Analytics access denied" : "Analytics are temporarily unavailable"} text={error || "The analytical service did not return a result."} action={!unauthorized ? <button className="button button--secondary" type="button" onClick={onRetry}>Retry analytics</button> : undefined}/>} 

    <div className="seller-analytics__kpis" aria-label="Seller performance indicators">
      <Metric label="Completed order value" value={available ? money(data?.kpis.totalCompletedOrderValue) : "—"}/>
      <Metric label="Average order value" value={available ? money(data?.kpis.averageOrderValue) : "—"}/>
      <Metric label="Median order value" value={available ? money(data?.kpis.medianOrderValue) : "—"}/>
      <Metric label="Completion rate" value={available ? percent(data?.kpis.orderCompletionRate) : "—"}/>
      <Metric label="Cancellation rate" value={available ? percent(data?.kpis.orderCancellationRate) : "—"}/>
      <Metric label="Return rate" value={available ? percent(data?.kpis.returnRate) : "—"}/>
      <Metric label="Out-of-stock" value={available ? percent(data?.kpis.outOfStockPercentage) : "—"}/>
      <Metric label="Best-selling category" value={available && data?.kpis.bestSellingCategories.length ? data.kpis.bestSellingCategories.join(" · ") : "—"}/>
      <Metric label="Latest weekly activity" value={available && latestWeek ? `${latestWeek.orderCount} orders` : "—"}/>
    </div>

    <div className="seller-analytics__charts">
      <Chart title="Weekly completed-order value" source={available ? data?.charts.weeklyOrderValue : null} kind="line" unit="Value (PKR)" empty={loading ? "Loading observations…" : unavailable ? "Analytical service unavailable" : "No completed sales recorded"}/>
      <Chart title="Order status distribution" source={available ? data?.charts.orderStatus : null} kind="ring" unit="Orders" empty={loading ? "Loading observations…" : unavailable ? "Analytical service unavailable" : "No orders recorded"}/>
      <Chart title="Completed quantity by category" source={available ? data?.charts.categorySales : null} kind="bar" unit="Quantity" empty={loading ? "Loading observations…" : unavailable ? "Analytical service unavailable" : "No category sales recorded"}/>
    </div>

    {available && data && <details className="seller-analytics__details">
      <summary>Descriptive statistics and data quality</summary>
      <dl>
        <Stat label="Minimum completed order" value={money(data.statistics.minimumCompletedOrderValue)}/>
        <Stat label="Maximum completed order" value={money(data.statistics.maximumCompletedOrderValue)}/>
        <Stat label="Order-value range" value={money(data.statistics.completedOrderValueRange)}/>
        <Stat label="Mean order quantity" value={number(data.statistics.meanOrderQuantity)}/>
        <Stat label="Median order quantity" value={number(data.statistics.medianOrderQuantity)}/>
        <Stat label="Population standard deviation" value={money(data.statistics.completedOrderValuePopulationStdDev)}/>
      </dl>
      <p>{data.dataQuality.completedOrdersWithValidAmounts} completed orders had valid amounts. {data.dataQuality.invalidAmounts + data.dataQuality.invalidDates + data.dataQuality.invalidQuantities + data.dataQuality.invalidReferences + data.dataQuality.invalidStatuses} field or relationship issues were excluded only from affected calculations.</p>
    </details>}
  </section>;
}

function Metric({ label, value }: { label: string; value: string }) { return <article><span>{label}</span><strong>{value}</strong></article>; }
function Stat({ label, value }: { label: string; value: string }) { return <div><dt>{label}</dt><dd>{value}</dd></div>; }
function StateMessage({ tone, title, text, action }: { tone: "loading" | "empty" | "warning"; title: string; text: string; action?: React.ReactNode }) {
  return <div className={`seller-analytics-state is-${tone}`} role={tone === "warning" ? "alert" : "status"}><div><strong>{title}</strong><span>{text}</span></div>{action}</div>;
}
function Chart({ title, source, kind, unit, empty }: { title: string; source?: string | null; kind: "line" | "ring" | "bar"; unit: string; empty: string }) {
  return <figure><h3>{title}</h3><div className="seller-analytics__chart-frame">{source ? <Image src={source} alt={`${title}. ${unit}.`} width={920} height={460} unoptimized/> : <EmptyChart kind={kind} label={empty} unit={unit}/>}</div><figcaption>{kind === "ring" ? `${unit} grouped by recorded status` : `${unit} over ${kind === "line" ? "week" : "category"}`}</figcaption></figure>;
}
function EmptyChart({ kind, label, unit }: { kind: "line" | "ring" | "bar"; label: string; unit: string }) {
  if (kind === "ring") return <div className="seller-analytics__empty-ring" role="img" aria-label={`${label}. Empty order status chart.`}><span>{label}</span></div>;
  return <div className="seller-analytics__empty-axis" role="img" aria-label={`${label}. Empty chart with ${unit} vertical axis.`}>
    <span className="seller-analytics__axis-unit">{unit}</span><i/><i/><i/><i/>
    <strong>{label}</strong><span className="seller-analytics__axis-x">{kind === "line" ? "Date" : "Category"}</span>
  </div>;
}
