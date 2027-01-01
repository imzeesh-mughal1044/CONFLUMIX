"use client";
import { withRequestDeadline } from "@/lib/request-deadline";

import { useCallback, useEffect, useRef, useState } from "react";
import "./intelligence.css";

export type IntelligenceFilters = { period: "7" | "30" | "90" | "all" | "custom"; from: string; to: string;
  categoryId: string; entityId: string; locationId: string; frequency: "daily" | "weekly" | "monthly" };
export const defaultIntelligenceFilters: IntelligenceFilters = { period: "30", from: "", to: "", categoryId: "", entityId: "", locationId: "", frequency: "daily" };

// Date-only contract. API interprets local midnight in Asia/Karachi and exclusive next-day end.
export function reportingDates(filters: IntelligenceFilters, now = new Date(), collectionStart?: string) {
  const formatter = new Intl.DateTimeFormat("en-CA", { timeZone: "Asia/Karachi", year: "numeric", month: "2-digit", day: "2-digit" });
  const today = formatter.format(now);
  if (filters.period === "custom") {
    const valid = /^\d{4}-\d{2}-\d{2}$/.test(filters.from) && /^\d{4}-\d{2}-\d{2}$/.test(filters.to) &&
      filters.from <= filters.to && filters.to <= today &&
      Number.isFinite(Date.parse(filters.from)) && Number.isFinite(Date.parse(filters.to)) &&
      new Date(filters.from).toISOString().slice(0,10) === filters.from && new Date(filters.to).toISOString().slice(0,10) === filters.to &&
      Date.parse(filters.to) - Date.parse(filters.from) <= 365 * 86400_000;
    if (!valid) throw new Error("Choose a valid start and end date through today.");
    return { from: filters.from, to: filters.to };
  }
  if (filters.period === "all" && !collectionStart) throw new Error("The start of collection is not yet available.");
  const start = new Date(today + "T00:00:00Z");
  start.setUTCDate(start.getUTCDate() - (Number(filters.period === "all" ? 366 : filters.period) - 1));
  const from = filters.period === "all" ? formatter.format(new Date(collectionStart!)) : start.toISOString().slice(0, 10);
  if (Date.parse(today) - Date.parse(from) > 365 * 86400_000) throw new Error("Choose a reporting period of at most 366 days.");
  return { from, to: today };
}

export function IntelligenceControls({ value, onChange, onRefresh, busy = false, groupActions = false, children }: {
  value: IntelligenceFilters; onChange: (next: IntelligenceFilters) => void; onRefresh: () => void;
  busy?: boolean; groupActions?: boolean; children?: React.ReactNode }) {
  const actions = <><button type="button" disabled={busy} onClick={onRefresh} aria-label={groupActions ? "Refresh analysis" : undefined}>{busy ? "Refreshing…" : groupActions ? "Refresh" : "Refresh analysis"}</button><button type="button" onClick={() => onChange(defaultIntelligenceFilters)} aria-label={groupActions ? "Clear filters" : undefined}>{groupActions ? "Clear" : "Clear filters"}</button></>;
  return <div className="intelligence-filters" aria-label="Analytical reporting filters">
    <label>Reporting period<select value={value.period} onChange={e => onChange({ ...value, period: e.target.value as IntelligenceFilters["period"] })}>
      <option value="7">Last 7 days</option><option value="30">Last 30 days</option><option value="90">Last 90 days</option><option value="all">All available history</option><option value="custom">Custom dates</option>
    </select></label>
    {value.period === "custom" && <><label>From<input type="date" value={value.from} onChange={e => onChange({ ...value, from: e.target.value })}/></label><label>Through<input type="date" value={value.to} onChange={e => onChange({ ...value, to: e.target.value })}/></label></>}
    <label>Group by<select value={value.frequency} onChange={e => onChange({ ...value, frequency: e.target.value as IntelligenceFilters["frequency"] })}><option value="daily">Day</option><option value="weekly">Week</option><option value="monthly">Month</option></select></label>
    {children}{groupActions ? <div className="intelligence-filter-actions">{actions}</div> : actions}
  </div>;
}

// Consumers supply one stable loader for their existing authorized service boundary.
// All KPIs/charts/insights consume this same response. Cancellation + sequence
// checks prevent an earlier filter request replacing a later result.
export function useIntelligence<T>(key: string, load: (signal: AbortSignal) => Promise<T>) {
  const [state, setState] = useState<{ status: "loading" | "available" | "unavailable"; data: T | null; error: string }>({ status: "loading", data: null, error: "" });
  const [revision, setRevision] = useState(0);
  const sequence = useRef(0);
  useEffect(() => {
    const controller = new AbortController(), current = ++sequence.current;
    queueMicrotask(() => { if (!controller.signal.aborted) setState({ status: "loading", data: null, error: "" }); });
    void withRequestDeadline(load, controller.signal, 30000, "Analysis took too long to load. Please retry.").then(data => {
      if (!controller.signal.aborted && current === sequence.current) setState({ status: "available", data, error: "" });
    }).catch((error: unknown) => {
      if (!controller.signal.aborted && current === sequence.current) setState({ status: "unavailable", data: null, error: error instanceof Error ? error.message : "Analysis unavailable." });
    });
    return () => controller.abort();
  }, [key, revision, load]);
  const refresh = useCallback(() => setRevision(value => value + 1), []);
  return { ...state, refresh };
}

export type StatisticalInsight = { id: string; title: string; message: string; suggestion: string | null;
  ruleId: string; observationCount: number; reportingPeriod: { start: string; endExclusive: string } };
export function InsightCards({ insights }: { insights: StatisticalInsight[] }) {
  return <div aria-label="Statistical observations">{insights.map(insight => <article className="intelligence-insight" key={insight.id}>
    <h3>{insight.title}</h3><p>{insight.message}</p>{insight.suggestion && <p>{insight.suggestion}</p>}
    <details><summary>How this observation was calculated</summary><p>{insight.observationCount} observations · Rule: {insight.ruleId}</p><p>{insight.reportingPeriod.start} through {insight.reportingPeriod.endExclusive} (exclusive)</p></details>
  </article>)}</div>;
}
