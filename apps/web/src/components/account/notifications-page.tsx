"use client";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { readAuthSession } from "@/lib/auth";
import { PublicShell } from "@/components/public/public-shell";
import { acknowledgePersistedNotifications, listPersistedNotifications, markAllPersistedNotificationsRead, markPersistedNotificationRead, type PersistedNotification } from "@/services/trove-commerce-api";
import { notificationSnapshot, notificationStateChanged, useNotificationSnapshot } from "@/services/notifications";
import { notificationModes, safeNotificationHref } from "./notification-bell";
const filters = [["all", "All"], ["unread", "Unread"], ...Object.entries(notificationModes)];
export function NotificationsPage() { return <PublicShell><NotificationHistory/></PublicShell>; }
function NotificationHistory() {
  const router = useRouter();
  const { account, count, items: recent } = useNotificationSnapshot();
  const [filter, setFilter] = useState("all");
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<{account:string;items:PersistedNotification[];total:number}|null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [revision, setRevision] = useState(0);
  const requestId = useRef(0);
  useEffect(() => { let active=true; void readAuthSession().then(session=>{if(active&&!session)router.replace("/auth/login?next=%2Faccount%2Fnotifications");}); return()=>{active=false;}; }, [account,router]);
  const items = result?.account === account ? result.items : [];
  useEffect(() => {
    if (!account) return;
    let active = true;
    const request = ++requestId.current;
    queueMicrotask(() => { if (active) setLoading(true); });
    void listPersistedNotifications(filter === "all" || filter === "unread" ? undefined : filter, page, filter === "unread").then(data => {
      if (active && request === requestId.current && notificationSnapshot().account === account) { setResult({ ...data, account }); setError(""); }
    }).catch(cause => { if (active) setError(cause instanceof Error ? cause.message : "Notifications are unavailable."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [account, filter, page, revision, recent]);
  useEffect(() => {
    if (loading || !account || result?.account !== account) return;
    const ids = result.items.filter(item => !item.seenAt).map(item => item.id);
    if (!ids.length) return;
    void acknowledgePersistedNotifications(ids).then(() => notificationStateChanged()).catch(cause => {
      if (notificationSnapshot().account === account) setError(cause instanceof Error ? cause.message : "Acknowledgement failed.");
    });
  }, [loading, account, result]);
  async function mutate(id?: string, href?: string | null) {
    if (busy) return;
    setBusy(true);
    try {
      if (id) await markPersistedNotificationRead(id);
      else await markAllPersistedNotificationsRead();
      if (notificationSnapshot().account !== account) return;
      setError(""); await notificationStateChanged(); setRevision(value => value + 1);
      if (href) router.push(href);
    } catch (cause) { setError(cause instanceof Error ? cause.message : "Could not save notification state. Please retry."); }
    finally { setBusy(false); }
  }
  return <div className="notification-page"><div className="page-container">
    <header className="notification-hero"><div><p className="section-kicker">Shared account</p><h1>Notifications</h1><p>Your marketplace updates, including previously read notifications.</p></div><button className="button button--primary" type="button" disabled={busy || !account || !count} title="Marks all existing unread notifications across every marketplace and page as read" onClick={()=>void mutate()}>Mark All as Read</button></header>
    <p>Mark All as Read covers every marketplace and page. Notifications arriving afterward keep their own state.</p>
    {error && <p role="alert">{error} <button type="button" onClick={()=>setRevision(value=>value+1)}>Retry</button></p>}
    <nav className="notification-filters" aria-label="Notification filters">{filters.map(([value,label])=><button type="button" key={value} className={filter===value?"is-active":""} aria-pressed={filter===value} onClick={()=>{setFilter(value);setPage(1);}}>{label}</button>)}</nav>
    <section className="notification-list" aria-label="Notification history"><div className="notification-heading"><h2>Notification history</h2><span>{count??"—"} unread</span></div>
      {(!account || loading) && <p role="status">Loading notifications…</p>}
      {account && !loading && !error && !items.length && <p>No notifications match this filter.</p>}
      {account && !loading && items.map(item=>{const href=safeNotificationHref(item.href);return <article className={item.readAt?"":"is-unread"} key={item.id}><span className="notification-indicator" aria-label={item.readAt?"Read":"Unread"}/><div><div><span>{notificationModes[item.mode]??"Account / System"}</span><time dateTime={item.createdAt}>{new Date(item.createdAt).toLocaleString()}</time></div><h3>{item.title}</h3><p>{item.body}</p><footer><small>{item.type.replaceAll("_"," ")}</small><div>{!item.readAt&&<button type="button" disabled={busy} onClick={()=>void mutate(item.id)}>Mark as Read</button>}{href&&<Link href={href} onClick={event=>{event.preventDefault();void mutate(item.id,href);}}>Open Related Item</Link>}</div></footer></div></article>})}
    </section>
    <nav className="notification-pagination" aria-label="Notification pages"><button type="button" disabled={loading||page===1} onClick={()=>setPage(value=>value-1)}>Previous</button><span>Page {page}</span><button type="button" disabled={loading||page*30>=(result?.total??0)} onClick={()=>setPage(value=>value+1)}>Next</button></nav>
  </div></div>;
}
