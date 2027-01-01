"use client";

import type { ProposalAnalytics } from "@/services/task-analytics-api";
import { ForgeCountChart } from "./forge-count-chart";
import { BoxPlot, StatisticsList, analyticalValue } from "./forge-statistics";
import { ForgeGroupedBarChart } from "./forge-grouped-bar-chart";

const compensationSeries = [
  {key:"offered",label:"Original offered",color:"var(--chart-3)"},
  {key:"requested",label:"Recorded requested",color:"var(--chart-1)"},
  {key:"minimum",label:"Solver minimum",color:"var(--chart-6)"},
  {key:"preferred",label:"Solver preferred",color:"var(--chart-1)"},
  {key:"maximum",label:"Solver maximum",color:"var(--chart-4)"},
  {key:"negotiated",label:"Latest negotiated offer (see decision)",color:"var(--chart-2)"},
  {key:"agreed",label:"Assigned agreed",color:"var(--chart-2)"},
];

function CompensationCharts({data,message}:{data:ProposalAnalytics|null;message:string}) {
  const groups = new Map<string, NonNullable<ProposalAnalytics["compensationComparison"]>>();
  for (const row of data?.compensationComparison ?? []) {
    const label = `${row.currency ?? "Unspecified currency"} / ${row.budgetType ?? "Unspecified basis"}`;
    const group = groups.get(label) ?? [];
    group.push(row);groups.set(label,group);
  }
  return <section aria-label="Task proposal compensation comparison"><h3>Individual proposal compensation comparison</h3>
    <p>Recorded proposal amounts, not payments. A latest negotiated offer may be pending, declined or cancelled. Only a persisted assignment supplies an agreed amount. Missing historical snapshots are not reconstructed. Hover or focus bars for exact values; scroll horizontally on narrow screens.</p>
    {groups.size ? [...groups].map(([label,rows]) => <ForgeGroupedBarChart key={label} title={`Proposal compensation: ${label}`} units={label} series={compensationSeries}
      rows={rows.map(row=>({key:row.proposalId,label:row.label,detail:`${row.pricingMode}; proposal ${row.status}; offer decision ${row.confirmationStatus??"not recorded"}`,values:{offered:row.offered,requested:row.requested,minimum:row.minimum,preferred:row.preferred,maximum:row.maximum,negotiated:row.negotiated,agreed:row.agreed}}))}/>)
      : <ForgeGroupedBarChart title="Proposal compensation comparison" units="PKR / task (where recorded)" series={compensationSeries} rows={[]} emptyMessage={message}/>}
  </section>;
}

export function ProposalAnalyticsContent({ data, loading, error, taskId, onRetry }: {
  data: ProposalAnalytics | null;
  loading: boolean;
  error: string;
  taskId?: string;
  onRetry: () => void;
}) {
  const state = loading ? "loading" : error ? "error" : data?.totalSubmitted === 0 ? "empty" : "ready";
  const chartMessage = loading ? "Loading analytics…" : error ? "Analytics unavailable. Retry to load recorded data." : "No submitted proposals in this scope.";
  const compensationMessage = !loading && !error && data && data.totalSubmitted > 0 ? "No comparable compensation was recorded." : chartMessage;
  return <section className="forge-analysis forge-analysis--proposals" aria-label="Proposal descriptive analytics" aria-busy={loading} data-state={state}>
    <header className="forge-analysis__heading"><h2>{taskId ? "Received proposal statistics" : "Your proposal statistics"}</h2>
      <button className="button button--secondary" type="button" disabled={loading} onClick={onRetry}>{loading ? "Loading…" : "Refresh analytics"}</button>
    </header>
    {error && <p className="field-error" role="alert">{error} <button type="button" onClick={onRetry}>Retry analytics</button></p>}
    {loading && <p role="status">Loading recorded proposal analytics…</p>}
    {data && <><dl className="forge-statistics">{Object.entries({ "Submitted proposals": data.totalSubmitted, "Recorded decisions": data.decidedCount, "Acceptance rate (%)": data.acceptanceRate, "Rejection rate (%)": data.rejectionRate, "Pending (%)": data.pendingPercentage }).map(([name, value]) => <div key={name}><dt>{name}</dt><dd>{analyticalValue(value)}</dd></div>)}</dl>
      <p>Acceptance/rejection rates use recorded decisions only. Pending decisions, including price confirmations, and withdrawn proposals are excluded; completed assignments preserve acceptance.</p></>}
    {state === "empty" && <p>No proposals have been submitted yet. Chart axes remain visible until records are available.</p>}
    {taskId && <CompensationCharts data={data} message={chartMessage}/>}
    <div className="forge-proposal-charts">
      <ForgeCountChart title="Proposal statuses" x="Status" y="Proposals" rows={data?.statuses ?? []} emptyMessage={chartMessage}/>
      <ForgeCountChart title="Proposal submission activity" x="UTC week" y="Submitted proposals" kind="line" rows={data?.activity ?? []} emptyMessage={chartMessage}/>
      <ForgeCountChart title="Proposal pricing modes" x="Declared pricing mode" y="Submitted proposals" rows={data?.negotiation?.pricingModes??[]} emptyMessage={chartMessage}/><ForgeCountChart title="Price confirmation outcomes" x="Latest offer decision" y="Proposals" rows={data?.negotiation?.confirmationOutcomes??[]} emptyMessage={chartMessage}/>{data?.negotiation&&<section><h3>Agreed versus offered task values (PKR)</h3><StatisticsList statistics={data.negotiation.agreedDifference}/><p>{data.negotiation.definition}</p></section>}<div className="forge-proposal-compensation">{data?.compensationGroups.length ? data.compensationGroups.map(group => <section key={group.label}>
        <h3>{group.label}</h3><StatisticsList statistics={group.statistics}/><BoxPlot title="Proposed compensation distribution" units={group.label} box={group.box}/>
      </section>) : <BoxPlot title="Proposed compensation distribution" units="Comparable compensation" emptyMessage={compensationMessage}/>}</div>
    </div>
  </section>;
}
