"use client";

export type GroupedSeries = { key: string; label: string; color: string };
export type GroupedRow = { key: string; label: string; detail?: string; values: Record<string, number | null> };
const display = (value: number) => value.toLocaleString("en-PK", { maximumFractionDigits: 2 });

// Missing values remain absent, never zero bars. The table exposes every value.
export function ForgeGroupedBarChart({ title, units, series, rows, emptyMessage = "No recorded observations in this scope." }: {
  title: string; units: string; series: GroupedSeries[]; rows: GroupedRow[]; emptyMessage?: string;
}) {
  const width = Math.max(640, rows.length * Math.max(110, series.length * 18));
  const plot = width - 90;
  const max = Math.max(1, ...rows.flatMap(row => series.map(item => row.values[item.key] ?? 0)));
  const hasValues = rows.some(row => series.some(item => row.values[item.key] !== null && row.values[item.key] !== undefined));
  return <figure className="insights-panel"><figcaption>{title}</figcaption>
    <p>{series.map(item => <span key={item.key} style={{ display: "inline-block", marginRight: 16 }}><span aria-hidden="true" style={{ color: item.color }}>■ </span>{item.label}</span>)}</p>
    <div style={{ overflowX: "auto", maxWidth: "100%" }} tabIndex={0} role="region" aria-label={`${title}: scrollable chart and data`}>
      <svg width={width} height="310" viewBox={`0 0 ${width} 310`} role="img" aria-label={`${title}. ${units}. Exact values in the table below.`}>
        {[0, 1, 2, 3, 4].map(i => <g key={i}><line x1="70" x2={width - 20} y1={230 - i * 48} y2={230 - i * 48} stroke="var(--chart-grid)"/><text x="4" y={234 - i * 48} fontSize="10">{display(max * i / 4)}</text></g>)}
        <text x="5" y="16" fontSize="12">{units}</text><text x={width / 2} y="302" fontSize="12">{title.includes("compensation") ? "Submitted proposal" : "Declared skill"}</text>
        {rows.map((row, index) => <g key={row.key}>
          {series.map((item, s) => { const value = row.values[item.key]; if (value === null || value === undefined) return null;
            const slot = plot / Math.max(1, rows.length), bar = slot * .8 / series.length;
            return <rect key={item.key} tabIndex={0} role="img" aria-label={`${row.label}; ${item.label}: ${display(value)} ${units}${row.detail ? `; ${row.detail}` : ""}`} x={70 + index * slot + slot * .1 + s * bar} y={230 - value / max * 192} width={Math.max(2, bar - 2)} height={value / max * 192} fill={item.color}><title>{`${row.label} — ${item.label}: ${display(value)} ${units}${row.detail ? ` — ${row.detail}` : ""}`}</title></rect>;
          })}
          <text x={70 + (index + .5) * plot / Math.max(1, rows.length)} y="253" fontSize="10" textAnchor="middle">{row.label.length > 20 ? `${row.label.slice(0, 18)}…` : row.label}<title>{row.label}</title></text>
        </g>)}
        {!hasValues && <text x="90" y="130" fontSize="12">{emptyMessage}</text>}
      </svg>
      <table><caption>Exact recorded values — {units}</caption><thead><tr><th scope="col">Observation</th>{series.map(item => <th scope="col" key={item.key}>{item.label}</th>)}</tr></thead><tbody>{rows.map(row => <tr key={row.key}><th scope="row">{row.label}{row.detail && <small style={{ display: "block" }}>{row.detail}</small>}</th>{series.map(item => <td key={item.key}>{row.values[item.key] === null || row.values[item.key] === undefined ? "Not recorded" : display(row.values[item.key]!)}</td>)}</tr>)}</tbody></table>
    </div>
  </figure>;
}
