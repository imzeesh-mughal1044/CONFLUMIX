"use client";

export function ForgeCountChart({title,x,y,rows,kind="bar",emptyMessage="No chart data available",seriesLabel}:{title:string;x:string;y:string;rows:{label:string;value:number;second?:number}[];kind?:"bar"|"line"|"donut";emptyMessage?:string;seriesLabel?:string}) {
  const max=Math.max(1,...rows.flatMap((row)=>[row.value,row.second??0]));
  const total=rows.reduce((sum,row)=>sum+row.value,0);
  const colors=[1,2,3,4,5,6].map(index=>`var(--chart-${index})`);
  let offset=0;
  return <figure><figcaption>{title}</figcaption><svg width="640" height="260" viewBox="0 0 640 260" role="img" aria-label={title} style={{width:"100%",maxWidth:720,height:"auto"}}>
    {[0,1,2,3,4].map((i)=><g key={i}><line x1="55" x2="610" y1={210-i*45} y2={210-i*45} stroke="var(--chart-grid)"/><text x="5" y={214-i*45} fontSize="10">{(max*i/4).toFixed(1)}</text></g>)}
    <text x="270" y="255" fontSize="12">{x}</text><text x="4" y="18" fontSize="12">{y}</text>
    {kind==="donut" && total>0 ? rows.map((row,i)=>{const fraction=row.value/total;const start=offset;offset+=fraction;return <circle key={row.label} cx="320" cy="120" r="70" fill="none" stroke={String(colors[i%colors.length]).replace(/--chart-(\d)/g,"--chart-line-$1")} strokeWidth="32" pathLength="100" strokeDasharray={`${fraction*100} ${100-fraction*100}`} strokeDashoffset={-start*100}><title>{`${row.label}: ${row.value}`}</title></circle>}) :
    kind==="line" ? <>{[false,...(rows.some(row=>row.second!==undefined)?[true]:[])].map((second)=><g key={String(second)}><polyline fill="none" stroke={String(second?"var(--chart-2)":"var(--chart-1)").replace(/--chart-(\d)/g,"--chart-line-$1")} strokeWidth="3" points={rows.map((row,i)=>`${70+i*520/Math.max(1,rows.length-1)},${210-(second?row.second??0:row.value)/max*180}`).join(" ")}/>{rows.map((row,i)=><circle key={row.label} cx={70+i*520/Math.max(1,rows.length-1)} cy={210-(second?row.second??0:row.value)/max*180} r="4" fill={second?"var(--chart-2)":"var(--chart-1)"}/>)}</g>)}</> :
    rows.map((row,i)=><rect key={row.label} x={60+i*550/Math.max(1,rows.length)} y={210-row.value/max*180} width={Math.max(2,500/Math.max(1,rows.length))} height={row.value/max*180} fill="var(--chart-1)"><title>{`${row.label}: ${row.value}`}</title></rect>)}
    {!rows.length&&<text x="160" y="125" fontSize="14">{emptyMessage}</text>}
  </svg>{kind==="line"&&<p>{rows.some(row=>row.second!==undefined)?"Teal: published; orange: completed.":seriesLabel?`Teal: ${seriesLabel}.`:"Teal: recorded count."}</p>}
  <ul>{rows.map((row)=><li key={row.label}>{row.label}: {row.value}{row.second!==undefined?` published, ${row.second} completed`:""}</li>)}</ul></figure>;
}
