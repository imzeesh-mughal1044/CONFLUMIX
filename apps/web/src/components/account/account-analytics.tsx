"use client";
import {useAccountData} from "./use-account-data";
import {modeName} from "./account-history-page";

type Analysis={state:string;months:{month:string;direction:string;currency:string;amount:string}[];activity:{mode:string;count:number;percentage:number|null}[];ratings:{mode:string;direction:string;rating:number;count:number}[];definition:string;statistics:{currency:string;direction:string;observedMonths:number;meanMonthly:string;medianMonthly:string;populationStdMonthly:number}[]};
export function AccountAnalytics(){
 const {data,loading,error,retry}=useAccountData<Analysis>('/api/account/analytics','/account/orders');
 const activity=data?.activity??[],months=data?.months??[];
 const max=Math.max(1,...activity.map(row=>row.count));
 const moneyMax=Math.max(1,...months.map(row=>Number(row.amount)));
 const periods=[...new Set(months.map(row=>row.month))].sort();
 const x=(month:string)=>periods.length===1?260:60+periods.indexOf(month)*400/Math.max(1,periods.length-1);
 const y=(amount:string)=>190-Number(amount)/moneyMax*150;
 return <section id="account-insights" className="dashboard-section account-analytics" tabIndex={-1}>
  <div className="dashboard-heading"><div><p className="section-kicker">Recorded participation</p><h2>Account activity and payment trends</h2></div></div>
  {loading&&<p role="status">Loading analytics…</p>}
  {error&&<div className="account-analytics-error" role="alert"><p>Analytics unavailable: {error}</p><button className="button button--secondary" type="button" onClick={retry}>Retry analytics</button></div>}
  <div className="dashboard-two-column">
   <section><h3>Activity by marketplace</h3>
    <svg viewBox="0 0 500 230" role="img" aria-label="Retained activity distribution">
     <line x1="40" y1="190" x2="480" y2="190" stroke="var(--chart-line-6)"/><line x1="40" y1="20" x2="40" y2="190" stroke="var(--chart-line-6)"/>
     {activity.map((row,i)=><g key={row.mode}>
      <rect x={60+i*80} y={190-row.count/max*150} width="45" height={row.count/max*150} fill="var(--chart-1)"><title>{`${modeName(row.mode)}: ${row.count} retained events`}</title></rect>
      <text x={82+i*80} y={180-row.count/max*150} textAnchor="middle" fontSize="12">{row.count}</text>
      <text x={60+i*80} y="215" fontSize="12">{modeName(row.mode)}</text>
     </g>)}
     {!activity.length&&<text x="250" y="100" textAnchor="middle">{error?'Unavailable':loading?'Loading':'No retained activity'}</text>}
    </svg>
   </section>
   <section><h3>Confirmed / recorded payment months</h3>
    <svg viewBox="0 0 500 230" role="img" aria-label="Incoming and outgoing recorded monthly payments">
     <line x1="40" y1="190" x2="480" y2="190" stroke="var(--chart-line-6)"/><line x1="40" y1="20" x2="40" y2="190" stroke="var(--chart-line-6)"/>
     {months.length>0&&<><text x="36" y="194" textAnchor="end" fontSize="11">0</text><text x="40" y="14" fontSize="11">PKR · max {moneyMax.toLocaleString('en-PK')}</text></>}
     {['outgoing','incoming'].map((direction,i)=>{
      const rows=months.filter(row=>row.direction===direction),color=i?"var(--chart-2)":"var(--chart-1)";
      return <g key={direction}>
       <polyline fill="none" stroke={String(color).replace(/--chart-(\d)/g,"--chart-line-$1")} strokeWidth="3" points={rows.map(row=>`${x(row.month)},${y(row.amount)}`).join(' ')}/>
       {rows.map(row=><circle key={row.month} cx={x(row.month)} cy={y(row.amount)} r={i?4:6} fill={color}><title>{`${row.month} · ${direction}: ${row.currency} ${row.amount} · Sandbox / offline recorded`}</title></circle>)}
      </g>;
     })}
     {periods.filter((_month,i)=>i===0||i===periods.length-1||i%Math.max(1,Math.ceil(periods.length/4))===0).map(month=><text key={month} x={x(month)} y="215" textAnchor="middle" fontSize="11">{month}</text>)}
     {!months.length&&<text x="250" y="100" textAnchor="middle">{error?'Unavailable':loading?'Loading':'No recorded payments'}</text>}
    </svg>
    <div className="account-chart-legend"><span data-direction="outgoing">Outgoing</span><span data-direction="incoming">Incoming</span></div><p className="account-chart-note">Sandbox confirmations are test payments.</p>
   </section>
  </div>
  {data&&<><p>{data.definition}</p>
   {data.statistics.map(s=><p key={s.currency+s.direction}>{s.currency} {s.direction}: {s.observedMonths} observed months; mean {Number(s.meanMonthly).toFixed(2)}, median {Number(s.medianMonthly).toFixed(2)}, population standard deviation {s.populationStdMonthly.toFixed(2)}.</p>)}
   <div className="account-record-list">{data.ratings.map(r=><p key={r.mode+r.direction+r.rating}>{modeName(r.mode)} · {r.direction} · {r.rating} stars: {r.count} reviews</p>)}</div>
   {months.length>0&&<details><summary>Monthly payment data</summary>{months.map(row=><p key={row.month+row.direction+row.currency}>{row.month} · {row.direction}: {row.currency} {row.amount}</p>)}</details>}
  </>}
 </section>;
}
