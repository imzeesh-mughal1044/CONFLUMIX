"use client";

import { useId, type ReactNode } from "react";
import { Bar, BarChart, CartesianGrid, ComposedChart, Legend, Line, LineChart,
  ResponsiveContainer, Scatter, ScatterChart, Tooltip, Treemap, XAxis, YAxis, ZAxis, ReferenceLine,
  Sankey, type SankeyNodeProps } from "recharts";
import "./intelligence.css";

export type AnalyticalState = "loading" | "available" | "zero_activity" | "missing_observations" |
  "insufficient_data" | "unavailable" | "not_applicable" | "invalid_source";
export type ChartContext = { title: string; description: string; unit: string; status: AnalyticalState;
  methodology?: string; onRetry?: () => void };
const colors = ["var(--brand, #0B5D63)", "var(--accent, #FF6B2C)", "var(--text-secondary, #526365)"];
const messages: Partial<Record<AnalyticalState, string>> = {
  loading: "Loading observations…", zero_activity: "No recorded activity in this reporting period.",
  missing_observations: "No observations are available for this measure.",
  insufficient_data: "More observations are needed for this comparison.",
  unavailable: "The analytical service is unavailable. This does not mean zero activity.",
  not_applicable: "This measure does not apply to the selected records.", invalid_source: "The source data could not be validated.",
};
type TableRow = Record<string, string | number | null>;
export function ChartFrame({ children, rows, ...context }: ChartContext & { children: ReactNode; rows: TableRow[] }) {
  const id = useId();
  return <figure className="intelligence-chart" aria-labelledby={id} aria-busy={context.status === "loading"}>
    <figcaption><h3 id={id}>{context.title}</h3><p>{context.description}</p><small>Unit: {context.unit}</small></figcaption>
    <div className="intelligence-chart__plot">{children}</div>
    {messages[context.status] && <p role={context.status === "unavailable" || context.status === "invalid_source" ? "alert" : "status"}>{messages[context.status]}</p>}
    {context.status === "unavailable" && context.onRetry && <button type="button" onClick={context.onRetry}>Retry analysis</button>}
    <details><summary>View observations and methodology</summary>
      <p>{context.methodology ?? "Descriptive observations only. Missing observations are not replaced with zero."}</p>
      {rows.length ? <div className="intelligence-chart__table"><table><caption>{context.title} — {context.unit}</caption>
        <thead><tr>{Object.keys(rows[0]).map(key => <th scope="col" key={key}>{key}</th>)}</tr></thead>
        <tbody>{rows.slice(0, 200).map((row, i) => <tr key={i}>{Object.keys(rows[0]).map(key => <td key={key}>{row[key] ?? "Unavailable"}</td>)}</tr>)}</tbody>
      </table>{rows.length > 200 && <p>Showing the first 200 observations. Narrow the reporting scope for complete detail.</p>}</div> : <p>No observations to display.</p>}
    </details>
  </figure>;
}

const grid = <CartesianGrid stroke="var(--border, #DDE4E5)" strokeDasharray="3 3" />;
export type TrendPoint = { label: string; count: number | null; rollingAverage?: number | null; previous?: number | null };
export function TrendChart({ points, ...context }: ChartContext & { points: TrendPoint[] }) {
  return <ChartFrame {...context} rows={points.map(p => ({ Period: p.label, Observations: p.count, "Rolling average": p.rollingAverage ?? null, "Previous period": p.previous ?? null }))}>
    <ResponsiveContainer width="100%" height={260} minWidth={0}><LineChart data={points.slice(0, 366)} accessibilityLayer>
      {grid}<XAxis dataKey="label" minTickGap={32} /><YAxis allowDecimals={false} domain={[0, "auto"]} /><Tooltip formatter={v=>typeof v==="number"?v.toLocaleString("en-PK",{maximumFractionDigits:2}):String(v??"Unavailable")} contentStyle={{maxWidth:220,whiteSpace:"normal",overflowWrap:"anywhere"}}/><Legend />
      <Line dataKey="count" name="Observed activity" stroke={colors[0]} connectNulls={false} isAnimationActive={false}/>
      <Line dataKey="rollingAverage" name="Rolling average" stroke={colors[1]} dot={false} connectNulls={false} isAnimationActive={false}/>
      <Line dataKey="previous" name="Previous equivalent period" stroke={colors[2]} strokeDasharray="5 4" dot={false} connectNulls={false} isAnimationActive={false}/>
    </LineChart></ResponsiveContainer>
  </ChartFrame>;
}

export function ActivityHeatmap({ cells, timezone = "Asia/Karachi", ...context }: ChartContext & {
  cells: { day: number; hour: number; count: number | null }[]; timezone?: string }) {
  const maximum = Math.max(1, ...cells.map(c => c.count ?? 0));
  const lookup = new Map(cells.map(c => [`${c.day}:${c.hour}`, c.count]));
  const days = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
  return <ChartFrame {...context} rows={cells.map(c => ({ Day: days[c.day], Hour: c.hour, Count: c.count }))}>
    <div className="intelligence-heatmap"><table><caption>Activity by day and hour · {timezone}</caption>
      <thead><tr><th scope="col">Day / hour</th>{Array.from({ length: 24 }, (_, h) => <th scope="col" key={h}>{h}</th>)}</tr></thead>
      <tbody>{days.map((day, d) => <tr key={day}><th scope="row">{day.slice(0, 3)}</th>{Array.from({ length: 24 }, (_, h) => {
        const count = lookup.get(`${d}:${h}`) ?? null;
        const label = `${day}, ${h}:00–${h}:59 ${timezone}: ${count === null ? "unavailable" : count + " observations"}`;
        return <td key={h}><span tabIndex={0} aria-label={label} title={label} data-missing={count === null}
          style={{ backgroundColor: count === null ? "transparent" : `color-mix(in srgb, var(--brand, #0B5D63) ${15 + 85 * count / maximum}%, white)` }}>{count === null ? "—" : count}</span></td>;
      })}</tr>)}</tbody></table></div><p className="intelligence-chart__legend">Lighter = less activity · Darker = more activity · — = unavailable. Exact counts are shown in each cell.</p>
  </ChartFrame>;
}

export type CategoryPoint = { label: string; count: number; cumulativePercentage?: number; [key: string]: string | number | undefined };
export function CategoryChart({ points, series = [{ key: "count", label: "Observations" }], pareto = false, maxBarSize, ...context }:
  ChartContext & { points: CategoryPoint[]; series?: { key: string; label: string }[]; pareto?: boolean; maxBarSize?: number }) {
  return <ChartFrame {...context} rows={points.map(p => Object.fromEntries(Object.entries(p).filter(([,v]) => v !== undefined)) as TableRow)}>
    <ResponsiveContainer width="100%" height={280} minWidth={0}><ComposedChart data={points.slice(0, 50)} accessibilityLayer>
      {grid}<XAxis dataKey="label" minTickGap={24}/><YAxis yAxisId="count" allowDecimals={false}/><Tooltip/><Legend/>
      {series.map((s, i) => <Bar key={s.key} dataKey={s.key} name={s.label} yAxisId="count" stackId="observations" fill={colors[i % colors.length]} maxBarSize={maxBarSize} isAnimationActive={false}/>)}
      {pareto && <><YAxis yAxisId="percent" orientation="right" domain={[0,100]} unit="%"/><Line yAxisId="percent" dataKey="cumulativePercentage" name="Cumulative share (%)" stroke={colors[1]} isAnimationActive={false}/></>}
    </ComposedChart></ResponsiveContainer>
  </ChartFrame>;
}

export function HierarchyChart({ nodes, ...context }: ChartContext & { nodes: { name: string; value: number }[] }) {
  return <ChartFrame {...context} rows={nodes.map(n => ({ Category: n.name, Count: n.value }))}>
    <ResponsiveContainer width="100%" height={260} minWidth={0}><Treemap data={nodes.slice(0, 50)} dataKey="value" nameKey="name" fill={colors[0]} stroke="white" isAnimationActive={false}><Tooltip/></Treemap></ResponsiveContainer>
  </ChartFrame>;
}

export function PerformanceMatrix({ points, xLabel, yLabel, thresholds, onSelect, medians, ...context }: ChartContext & {
  points: { label: string; x: number; y: number; size?: number; segment?: string }[];
  xLabel: string; yLabel: string; thresholds: string; onSelect?: (label: string) => void; medians?: {x:number;y:number} }) {
  return <ChartFrame {...context} methodology={thresholds} rows={points.map(p => ({ Listing: p.label, [xLabel]: p.x, [yLabel]: p.y, Size: p.size ?? null, Classification: p.segment ?? "Unclassified" }))}>
    <ResponsiveContainer width="100%" height={280} minWidth={0}><ScatterChart accessibilityLayer margin={{ bottom: 20, left: 12, right: 16 }}>
      {grid}<XAxis type="number" dataKey="x" name={xLabel} label={{ value: xLabel, position: "bottom" }}/>
      <YAxis type="number" dataKey="y" name={yLabel} width={65} label={{ value: yLabel, angle: -90, position: "insideLeft", style:{fontSize:12} }}/>
      {medians && <><ReferenceLine x={medians.x} stroke={colors[2]} strokeDasharray="5 4"/><ReferenceLine y={medians.y} stroke={colors[2]} strokeDasharray="5 4"/></>}
      <ZAxis type="number" dataKey="size" range={[40, 250]} name="Observation size"/><Tooltip cursor={{ strokeDasharray: "3 3" }} content={({payload})=>{const point=payload?.[0]?.payload as {label:string;x:number;y:number;segment?:string}|undefined;return point?<div className="intelligence-point-tooltip" style={{background:"white",padding:12,border:"1px solid var(--border)"}}><strong>{point.label}</strong><p>{xLabel}: {point.x}</p><p>{yLabel}: {point.y.toFixed(2)}</p><p>{point.segment}</p></div>:null;}}/>
      <Scatter name="Listings" data={points.slice(0, 200).map(p => ({ ...p, size: p.size ?? 1 }))} fill={colors[0]} isAnimationActive={false} onClick={point=>{const p=point as unknown as {label?:string;payload?:{label?:string}};const label=p.label??p.payload?.label;if(label)onSelect?.(label);}}/>
    </ScatterChart></ResponsiveContainer>
    {onSelect && <div aria-label="Product performance drill-down">{points.slice(0,200).map((point,index)=><button type="button" key={`${point.label}-${index}`} onClick={()=>onSelect(point.label)}>{point.label} · {point.segment}</button>)}</div>}
  </ChartFrame>;
}

export function Histogram({ bins, maxBarSize, ...context }: ChartContext & { bins: { label: string; count: number }[]; maxBarSize?: number }) {
  return <ChartFrame {...context} rows={bins.map(b => ({ Range: b.label, Count: b.count }))}>
    <ResponsiveContainer width="100%" height={260} minWidth={0}><BarChart data={bins.slice(0, 50)} barCategoryGap={0} accessibilityLayer>
      {grid}<XAxis dataKey="label" minTickGap={20}/><YAxis allowDecimals={false}/><Tooltip/><Bar dataKey="count" name="Observations" fill={colors[0]} maxBarSize={maxBarSize} isAnimationActive={false}/>
    </BarChart></ResponsiveContainer>
  </ChartFrame>;
}

export type RangeObservation = { label: string; count: number; minimum: number; lower: number; median: number; upper: number; maximum: number; selected?: number; percentileLow?: number; percentileHigh?: number };
export function ComparativeRange({ ranges, ...context }: ChartContext & { ranges: RangeObservation[] }) {
  const rangeLabel = (value: number) => value !== 0 && Math.abs(value) < 0.01
    ? value.toPrecision(3)
    : value.toLocaleString("en-PK", { maximumFractionDigits: 2 });
  const finiteRanges = ranges.filter(r => [r.minimum,r.lower,r.median,r.upper,r.maximum,r.selected ?? 0,r.percentileLow ?? 0,r.percentileHigh ?? 0].every(Number.isFinite) && r.minimum <= r.lower && r.lower <= r.median && r.median <= r.upper && r.upper <= r.maximum && r.count >= 1 &&
    (r.percentileLow === undefined || r.percentileLow >= r.minimum && r.percentileLow <= r.median) && (r.percentileHigh === undefined || r.percentileHigh >= r.median && r.percentileHigh <= r.maximum));
  const low = Math.min(0, ...finiteRanges.map(r => Math.min(r.minimum, r.selected ?? r.minimum)));
  const high = Math.max(1, ...finiteRanges.map(r => Math.max(r.maximum, r.selected ?? r.maximum)));
  const x = (value: number) => 20 + (value-low)/(high-low)*560;
  return <ChartFrame {...context} status={finiteRanges.length !== ranges.length ? "invalid_source" : context.status}
    rows={finiteRanges.map(r => ({ Group: r.label, Count: r.count, Minimum: r.minimum, "Lower quartile": r.lower, "Typical value": r.median, "Upper quartile": r.upper, Maximum: r.maximum, Selected: r.selected ?? null, "Lower percentile": r.percentileLow ?? null, "Upper percentile": r.percentileHigh ?? null }))}>
    <svg className="intelligence-range" viewBox={`0 0 600 ${Math.max(100, finiteRanges.length * 65 + 40)}`} role="img" aria-label={`${context.title}: boxes show the typical middle half; line shows observed minimum to maximum; dot shows selected observation`}>
      {finiteRanges.slice(0,20).map((r,i) => { const y=35+i*65; return <g key={r.label} tabIndex={0} aria-label={`${r.label}: typical ${r.median}, middle half ${r.lower} to ${r.upper}, ${r.count} observations`}>
        <title>{r.label}: {r.minimum}–{r.maximum}; middle half {r.lower}–{r.upper}; typical {r.median}; selected {r.selected ?? "none"}; n={r.count}</title>
        <text x={20} y={y-16} fill="currentColor" fontSize={20}>{r.label} (n={r.count})</text>
        <line x1={x(r.minimum)} x2={x(r.maximum)} y1={y} y2={y} stroke={colors[0]} strokeWidth={2}/>
        <rect x={x(r.lower)} y={y-9} width={Math.max(2,x(r.upper)-x(r.lower))} height={18} fill="var(--brand-light, #E2F0F0)" stroke={colors[0]}/>
        <line x1={x(r.median)} x2={x(r.median)} y1={y-12} y2={y+12} stroke={colors[0]} strokeWidth={3}/>
        {r.percentileLow !== undefined && r.percentileHigh !== undefined && <line x1={x(r.percentileLow)} x2={x(r.percentileHigh)} y1={y+17} y2={y+17} stroke={colors[2]} strokeWidth={2} strokeDasharray="5 3"/>}
        {r.selected !== undefined && <circle cx={x(r.selected)} cy={y} r={5} fill={colors[1]}/>}
      </g>; })}<text x={20} y={Math.max(90,finiteRanges.length*65+25)} fontSize={20} fill="currentColor">{rangeLabel(low)}–{rangeLabel(high)} {context.unit}</text>
    </svg><p>Box: typical middle half · Line: observed range · Marker: typical value · Dot: selected observation · Dashed line, where present: supplied percentile range. Observed prices do not establish a correct price.</p>
  </ChartFrame>;
}

export type FunnelData = { kind: "cohort_funnel" | "activity_comparison"; cohort: string | null; unit: string;
  stages: { label: string; count: number; rate: { value: number | null } | null; dropoff: number | null }[] };
export function ConversionStages({ data, ...context }: ChartContext & { data: FunnelData }) {
  const sequential = data.kind === "cohort_funnel" && !!data.cohort && data.stages.every((s,i) => Number.isInteger(s.count) && s.count >= 0 && (!i || s.count <= data.stages[i-1].count));
  return <ChartFrame {...context} methodology={sequential ? `Linked cohort: ${data.cohort}` : "Independent activity totals; no stage-to-stage conversion or drop-off is implied."}
    rows={data.stages.map(s => ({ Stage: s.label, Count: s.count, "Stage conversion (%)": sequential ? s.rate?.value ?? null : null, "Drop-off": sequential ? s.dropoff : null }))}>
    <p>{sequential ? "Linked visitor funnel" : "Activity-stage comparison"}</p>
    <ResponsiveContainer width="100%" height={260} minWidth={0}><BarChart data={data.stages} layout="vertical" accessibilityLayer>
      {grid}<XAxis type="number" allowDecimals={false}/><YAxis type="category" dataKey="label" width={110}/><Tooltip/><Bar dataKey="count" name={data.unit} fill={colors[0]} isAnimationActive={false}/>
    </BarChart></ResponsiveContainer>
  </ChartFrame>;
}

export function FlowChart({ nodes, links, ...context }: ChartContext & { nodes: { name: string }[]; links: { source: number; target: number; value: number }[] }) {
  // Flow quantities must be one documented unit. Internal nodes conserve flow.
  const incoming = nodes.map((_,i) => links.filter(l=>l.target===i).reduce((s,l)=>s+l.value,0));
  const outgoing = nodes.map((_,i) => links.filter(l=>l.source===i).reduce((s,l)=>s+l.value,0));
  const valid = nodes.length <= 40 && links.length <= 100 && links.every(l => Number.isInteger(l.source) && Number.isInteger(l.target) && l.source>=0 && l.target>l.source && l.target<nodes.length && Number.isFinite(l.value) && l.value>0) &&
    incoming.every((value,i)=>!value || !outgoing[i] || Math.abs(value-outgoing[i])<=1e-8*Math.max(1,value));
  return <ChartFrame {...context} status={valid ? context.status : "invalid_source"}
    rows={valid ? links.map(l=>({ From:nodes[l.source].name,To:nodes[l.target].name,Quantity:l.value })) : []}>
    {valid && links.length ? <><ResponsiveContainer width="100%" height={280} minWidth={0}><Sankey data={{ nodes, links }} margin={{top:30,left:10,right:10,bottom:10}} nodePadding={20}
      node={(props: SankeyNodeProps) => <g tabIndex={0} aria-label={`${props.payload.name}: ${props.payload.value} ${context.unit}`}>
        <title>{props.payload.name}: {props.payload.value} {context.unit}</title>
        <rect x={props.x} y={props.y} width={props.width} height={props.height} fill={colors[0]} onMouseEnter={props.onMouseEnter} onMouseLeave={props.onMouseLeave}/>
        <text x={props.index === nodes.length-1 ? props.x+props.width : props.x} y={Math.max(14,props.y-10)} textAnchor={props.index === nodes.length-1 ? "end" : "start"} fontSize={12} fill="currentColor">{props.payload.name.length>18 ? props.payload.name.slice(0,17)+"…" : props.payload.name}</text>
      </g>}
      link={{ stroke: colors[0] }}><Tooltip/></Sankey></ResponsiveContainer><p>Flow quantities in {context.unit}; each connecting band represents its recorded source-to-destination quantity.</p></> : <div className="intelligence-flow-empty">Source → allocation → destination · {context.unit}</div>}
  </ChartFrame>;
}
