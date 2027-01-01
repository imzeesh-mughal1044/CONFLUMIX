/** Presentation only: every value/bin is supplied by the existing analytics API. */
export function SemanticBarChart({title, rows, x, y, width = 832, height = 416, series = 1}: {
  title: string; rows: {label: string; value: number}[]; x: string; y: string; width?: number; height?: number; series?: 1 | 2;
}) {
  const max = Math.max(1, ...rows.map(row => row.value)), plot = height - 95, slot = (width - 95) / Math.max(1, rows.length);
  return <svg className="semantic-chart" viewBox={`0 0 ${width} ${height}`} width={width} height={height} role="img" aria-label={`${title}. ${rows.length ? rows.map(row => `${row.label}: ${row.value}`).join("; ") : "No observations"}`}>
    <title>{title}</title>
    {[0,.25,.5,.75,1].map(fraction => <g key={fraction}><line x1={60} x2={width - 15} y1={plot - fraction * (plot - 20)} y2={plot - fraction * (plot - 20)} stroke="var(--chart-grid)"/><text x={52} y={plot - fraction * (plot - 20) + 4} textAnchor="end" fontSize={11}>{(fraction * max).toLocaleString("en-PK", {maximumFractionDigits: 1})}</text></g>)}
    {rows.map((row, index) => <g key={`${row.label}-${index}`}><rect x={65 + index * slot} y={plot - row.value / max * (plot - 20)} width={Math.max(1, slot - 8)} height={row.value / max * (plot - 20)} fill={`var(--chart-${series})`}><title>{`${row.label}: ${row.value} ${y}`}</title></rect><text x={65 + (index + .5) * slot} y={plot + 18} textAnchor="middle" fontSize={10}>{row.label.length > 18 ? `${row.label.slice(0,16)}…` : row.label}</text></g>)}
    <text x={8} y={14} fontSize={11}>{y}</text><text x={width / 2} y={height - 12} textAnchor="middle" fontSize={12}>{x}</text>
    {!rows.length && <text x={width / 2} y={plot / 2} textAnchor="middle">No observations</text>}
  </svg>;
}
