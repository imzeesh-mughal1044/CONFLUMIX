"use client";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import {AccountPagination} from "./account-pagination";
import {useAccountIdentityGuard} from "./use-account-identity-guard";
import {useEffect,useState} from "react";
import {PublicShell} from "@/components/public/public-shell";
import {accountRequest,type JourneyEvent} from "@/services/account-api";
import {getOwnedItems,type OwnedItemResult} from "@/services/item-lifecycle";
import "./exchange-activity.css";
import "./shared-account-layout.css";
type Page<T>={items:T[];total:number;page:number;pageSize:number};
export function ExchangeActivityPage(){
 const [mode,setMode]=useState(""),[page,setPage]=useState(1),[from,setFrom]=useState(""),[to,setTo]=useState("");
 const [history,setHistory]=useState<Page<JourneyEvent>|null>(null),[owned,setOwned]=useState<OwnedItemResult|null>(null),[error,setError]=useState(""),[ownedError,setOwnedError]=useState(""),[refresh,setRefresh]=useState(0);
 useAccountIdentityGuard(()=>{setHistory(null);setOwned(null);setError("");setOwnedError("")});
 const invalidDates=Boolean(from&&to&&from>to);
 useEffect(()=>{
  const controller=new AbortController();
  queueMicrotask(()=>{if(!controller.signal.aborted){setError("");setOwnedError("");setHistory(null);setOwned(null)}});
  if(invalidDates)return()=>controller.abort();
  const query=new URLSearchParams({page:String(page),pageSize:"20"});if(mode)query.set("mode",mode);if(from)query.set("from",from);if(to)query.set("to",to);
  void accountRequest<Page<JourneyEvent>>(`/api/account/exchanges?${query}`,{signal:controller.signal}).then(events=>{if(!controller.signal.aborted)setHistory(events)}).catch(cause=>{if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Exchange history unavailable")});
  void getOwnedItems(controller.signal).then(items=>{if(!controller.signal.aborted)setOwned(items)}).catch(cause=>{if(!controller.signal.aborted)setOwnedError(cause instanceof Error?cause.message:"Acquisitions unavailable")});
  return()=>controller.abort();
 },[mode,page,from,to,refresh,invalidDates]);
 useEffect(()=>{const onFocus=()=>setRefresh(n=>n+1);window.addEventListener("focus",onFocus);return()=>window.removeEventListener("focus",onFocus)},[]);
 const acquisitions=owned?.items.filter(item=>(!mode||item.mode===mode)&&(!from||new Date(item.acquiredAt)>=new Date(`${from}T00:00:00+05:00`))&&(!to||new Date(item.acquiredAt).getTime()<new Date(`${to}T00:00:00+05:00`).getTime()+86400000));
 return <PublicShell><main className="exchange-page"><div className="page-container"><header className="exchange-hero"><div><p className="section-kicker">Cross-marketplace records</p><h1>My Exchange Activity</h1><p>Persisted marketplace events and completed acquisition evidence across CONFLUMIX.</p></div><div><Link className="button button--secondary" href="/account/activity">My Activity</Link><Link className="button button--secondary" href="/account/orders">Orders &amp; Transactions</Link></div></header>
 <section className="exchange-filters" aria-label="Exchange filters"><label>Marketplace<ThemeSelect value={mode} onChange={e=>{setMode(e.target.value);setPage(1)}}><option value="">All marketplaces</option>{[["trove","TROVE"],["reuse","RELAY"],["forge","FORGE"],["haven","HAVEN"]].map(([value,label])=><option key={value} value={value}>{label}</option>)}</ThemeSelect></label><label>From<input type="date" value={from} onChange={e=>{setFrom(e.target.value);setPage(1)}}/></label><label>To<input type="date" min={from||undefined} value={to} onChange={e=>{setTo(e.target.value);setPage(1)}}/></label><div className="account-control-actions"><button className="button button--secondary" type="button" onClick={()=>{setMode("");setFrom("");setTo("");setPage(1)}}>Clear filters</button><button className="button button--secondary" type="button" onClick={()=>setRefresh(n=>n+1)}>Refresh records</button></div></section>
 {invalidDates?<p role="alert">The start date must be on or before the end date.</p>:<>
 <section aria-label="Acquisitions"><div className="exchange-heading"><h2>Completed acquisitions</h2>{acquisitions&&<span>{acquisitions.length} {acquisitions.length===1?"record":"records"}</span>}</div>
 {ownedError?<div className="exchange-empty" role="alert"><h3>Acquisitions unavailable</h3><p>{ownedError}</p></div>:!owned?<p role="status">Loading completed acquisitions…</p>:<><p>{owned.definition}</p><div className="exchange-records">{acquisitions?.map(item=><article className="exchange-record exchange-record--text" key={item.id}><div className="exchange-record__body"><div className="exchange-record__meta"><span>{item.mode==="trove"?"TROVE":"RELAY"}</span><b>Completed purchase</b></div><h3>{item.title}</h3><p>{item.reference} · {item.quantity} purchased</p><footer><Link className="button button--secondary" href={item.transactionHref}>Original transaction</Link><Link className="button button--secondary" href={`/account/items/${item.id}/lifecycle`}>Review Item Lifecycle</Link></footer></div></article>)}</div>{acquisitions?.length===0&&<p>No settled, completed acquisitions match these filters. FORGE tasks and HAVEN activity remain in recorded events, not transferable product acquisitions.</p>}</>}
 </section>
 {error?<section className="exchange-empty" role="alert"><h2>Exchange records unavailable</h2><p>{error}</p></section>:!history?<p role="status">Loading persisted exchanges…</p>:<section className="exchange-records"><div className="exchange-heading"><h2>Recorded marketplace events</h2><span>{history.total} {history.total===1?"event":"events"}</span></div><p>Events retain their source status and date. Counts are events, not completed exchanges or payments.</p>{history.items.map(event=><Link href={event.href} className="exchange-record exchange-record--text exchange-record--linked" key={event.id}><div className="exchange-record__body"><div className="exchange-record__meta"><span>{event.mode==="forge"?"FORGE":event.mode==="haven"?"HAVEN":event.mode==="trove"?"TROVE":"RELAY"}</span><b>{event.status.replaceAll("_"," ")}</b></div><h3>{event.title}</h3><p>{event.detail}</p><time dateTime={event.occurred_at}>{new Intl.DateTimeFormat("en-PK",{dateStyle:"medium",timeStyle:"short",timeZone:"Asia/Karachi"}).format(new Date(event.occurred_at))}</time></div></Link>)}{history.items.length===0&&<p>No recorded events match the selected filters.</p>}<AccountPagination page={page} total={history.total} pageSize={history.pageSize} onPageChange={setPage} label="Exchange history pages"/></section>}
 </>}
 </div></main></PublicShell>;
}
