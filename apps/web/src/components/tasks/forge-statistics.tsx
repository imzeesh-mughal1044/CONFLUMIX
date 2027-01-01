"use client";
import type {Box,Matrix,Statistics} from "@/services/task-analytics-api";
export const analyticalValue=(value:number|null|undefined)=>value==null?"Insufficient records":value.toLocaleString("en-PK",{maximumFractionDigits:2});
export function StatisticsList({statistics}:{statistics:Statistics}){return <dl className="forge-statistics">{Object.entries(statistics).map(([key,value])=><div key={key}><dt>{key.replace(/([A-Z])/g," $1")}{key.endsWith("Rate")?" (%)":key.endsWith("Days")?" (days)":""}</dt><dd>{analyticalValue(value)}</dd></div>)}</dl>;}
export function BoxPlot({title,units,box,emptyMessage}:{title:string;units:string;box?:Box;emptyMessage?:string}){
  const max=Math.max(1,box?.statistics.maximum??0),position=(value:number)=>60+value/max*500;
  const stat=box?.statistics;
  return <figure className="insights-panel"><figcaption><h3>{title}</h3></figcaption><svg viewBox="0 0 640 180" role="img" aria-label={`${title}; ${units}`}>
    <line x1="60" x2="580" y1="130" y2="130" stroke="var(--chart-line-3)"/>{[0,.25,.5,.75,1].map(ratio=><text key={ratio} x={position(max*ratio)} y="148" fontSize="11" textAnchor="middle">{analyticalValue(max*ratio)}</text>)}<text x="320" y="170" fontSize="12" textAnchor="middle">{units}</text>
    {box?.available&&stat?<><line x1={position(box.lowerWhisker!)} x2={position(box.upperWhisker!)} y1="70" y2="70" stroke="var(--chart-line-1)"/>
      {[box.lowerWhisker!,box.upperWhisker!].map((v,i)=><line key={i} x1={position(v)} x2={position(v)} y1="50" y2="90" stroke="var(--chart-line-1)"/>)}
      <rect x={position(stat.q1!)} y="45" width={Math.max(1,position(stat.q3!)-position(stat.q1!))} height="50" fill="var(--primary-soft-bg)" stroke="var(--chart-line-1)"/>
      <line x1={position(stat.median!)} x2={position(stat.median!)} y1="45" y2="95" stroke="var(--chart-line-1)" strokeWidth="3"/>
      {box.outliers.map((v,i)=><circle key={i} cx={position(v)} cy="70" r="3" fill="var(--chart-2)"><title>Potential statistical outlier: {v}</title></circle>)}</>:<text x="100" y="75" fontSize="12">{emptyMessage??box?.reason??"No comparable observations available"}</text>}
  </svg><p>Q1: {analyticalValue(stat?.q1)} · Median: {analyticalValue(stat?.median)} · Q3: {analyticalValue(stat?.q3)}. Outliers remain in the dataset.</p></figure>;
}
export function XYPlot({title,x,y,points,line=false}:{title:string;x:string;y:string;points:{x:number;y:number;category?:string}[];line?:boolean}){
  const maxX=Math.max(1,...points.map(p=>p.x)),maxY=Math.max(1,...points.map(p=>p.y));
  const px=(value:number)=>65+value/maxX*500,py=(value:number)=>210-value/maxY*170;
  return <figure className="insights-panel"><figcaption><h3>{title}</h3></figcaption><svg viewBox="0 0 640 270" role="img" aria-label={title}>
    {[0,.25,.5,.75,1].map(ratio=><g key={ratio}><line x1="65" x2="580" y1={py(maxY*ratio)} y2={py(maxY*ratio)} stroke="var(--chart-grid)"/><text x="4" y={py(maxY*ratio)} fontSize="10">{analyticalValue(maxY*ratio)}</text><text x={px(maxX*ratio)} y="230" textAnchor="middle" fontSize="10">{analyticalValue(maxX*ratio)}</text></g>)}
    <text x="320" y="260" textAnchor="middle" fontSize="12">{x}</text><text x="5" y="18" fontSize="12">{y}</text>
    {line?<polyline points={points.map(p=>`${px(p.x)},${py(p.y)}`).join(" ")} fill="none" stroke="var(--chart-line-1)" strokeWidth="2"/>:points.map((point,i)=><circle key={i} cx={px(point.x)} cy={py(point.y)} r="3" fill="var(--chart-1)" opacity=".65"><title>{point.category??"Observation"}: {point.x}, {point.y}</title></circle>)}
    {!points.length&&<text x="160" y="110" fontSize="13">Insufficient comparable observations</text>}
  </svg></figure>;
}
export function Heatmap({title,matrix}:{title:string;matrix:Matrix}){
  const values=matrix.values.flat().filter((v):v is number=>v!==null);const max=Math.max(1,...values.map(Math.abs));
  return <section className="insights-panel"><h3>{title}</h3>
    <div className="forge-matrix" tabIndex={0} role="region" aria-label={title}><table>
      <thead><tr><th scope="col">Category / variable</th>{matrix.columns.map(column=><th scope="col" key={column}>{column}</th>)}</tr></thead>
      <tbody>{matrix.rows.map((row,i)=><tr key={row}><th scope="row">{row}</th>{matrix.columns.map((column,j)=>{
        const value=matrix.values[i]?.[j]??null;
        return <td key={column} style={{background:value===null?"var(--surface-subtle)":`var(--heat-${1+Math.min(4,Math.floor(Math.abs(value)/max*4))})`}}><span className="heatmap-value">{analyticalValue(value)}</span></td>;
      })}</tr>)}</tbody>
    </table></div>{!matrix.rows.length&&<p>No qualifying records; category and skill axes remain unavailable.</p>}
  </section>;
}
