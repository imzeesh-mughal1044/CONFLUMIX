const palette = ["var(--chart-1)", "var(--chart-2)", "var(--chart-6)"];

/** Matching-only chart: HTML labels stay readable at every viewport width. */
export function MatchingChart({title, rows, series, unit, message}: {
  title: string;
  rows: {label: string; values: number[]}[];
  series: string[];
  unit: string;
  message: string;
}) {
  const max = Math.max(1, ...rows.flatMap(row => row.values));
  const format = (value: number) => value.toLocaleString(undefined, {maximumFractionDigits: 3});
  return <section className="haven-matching-chart" aria-label={title}>
    <header><h3>{title}</h3><p>{unit}</p></header>
    <ul className="haven-chart-legend" aria-label="Chart legend">
      {series.map((label, index) => <li key={label}><span aria-hidden="true" style={{background: palette[index % palette.length]}}/>{label}</li>)}
    </ul>
    <div className="haven-chart-plot">
      {rows.length ? rows.map((row, index) => <div className="haven-chart-group" key={`${row.label}-${index}`}>
        <h4>{row.label}</h4>
        {series.map((label, column) => <div className="haven-chart-bar-row" key={label}>
          <span className="sr-only">{label}: </span>
          <div className="haven-chart-track" aria-hidden="true"><div style={{width: `${Math.max(0, row.values[column] ?? 0) / max * 100}%`, background: palette[column % palette.length]}}/></div>
          <strong>{format(row.values[column] ?? 0)}</strong>
        </div>)}
      </div>) : <div className="haven-chart-no-data"><span>{message}</span></div>}
    </div>
    {rows.length > 0 && <details className="haven-chart-values"><summary>View recorded values</summary><div className="haven-analytics-table-scroll" tabIndex={0} role="region" aria-label={`${title} recorded values`}><table><caption className="sr-only">{title} recorded values ({unit})</caption><thead><tr><th scope="col">Group</th>{series.map(label => <th scope="col" key={label}>{label}</th>)}</tr></thead><tbody>{rows.map((row, index) => <tr key={`${row.label}-${index}`}><th scope="row">{row.label}</th>{series.map((label, column) => <td key={label}>{format(row.values[column] ?? 0)}</td>)}</tr>)}</tbody></table></div></details>}
  </section>;
}
