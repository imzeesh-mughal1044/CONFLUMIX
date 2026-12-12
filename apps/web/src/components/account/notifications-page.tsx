"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useState } from "react";
import { authSessionEvent, readAuthSession } from "@/lib/auth";
import { PublicShell } from "@/components/public/public-shell";
import { listPersistedNotifications, markAllPersistedNotificationsRead, markPersistedNotificationRead, type PersistedNotification } from "@/services/trove-commerce-api";
import { notificationEvent, refreshNotifications, useNotificationSnapshot } from "@/services/notifications";

type Filter = "all" | "trove" | "reuse" | "forge" | "haven" | "account";
const filters: [Filter, string][] = [["all", "All notifications"], ["trove", "TROVE"], ["reuse", "RELAY"], ["forge", "FORGE"], ["haven", "HAVEN"], ["account", "Account"]];
const safeHref = (href: string | null) => href?.startsWith("/") && !href.startsWith("//") && !href.includes("\\") ? href : null;
const format = (value: string) => new Intl.DateTimeFormat("en-PK", { dateStyle: "medium", timeStyle: "short" }).format(new Date(value));

export function NotificationsPage() {
  const router = useRouter();
  const { account, count, error: countError } = useNotificationSnapshot();
  const [ready, setReady] = useState(false);
  const [filter, setFilter] = useState<Filter>("all");
  const [items, setItems] = useState<PersistedNotification[]>([]);
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  useEffect(() => {
    let active = true;
    void readAuthSession().then(session => {
      if (!active) return;
      if (!session) { router.replace("/auth/login?next=%2Faccount%2Fnotifications"); return; }
      setReady(true);
    });
    const changed = () => { void readAuthSession().then(session => { if (!session) router.replace("/auth/login?next=%2Faccount%2Fnotifications"); }); };
    window.addEventListener(authSessionEvent, changed);
    return () => { active = false; window.removeEventListener(authSessionEvent, changed); };
  }, [router]);
  const load = useCallback(async () => {
    if (!account) return;
    setLoading(true);
    try {
      const result = await listPersistedNotifications(filter === "all" ? undefined : filter, 1);
      setItems(result.items); setPage(1); setTotal(result.total); setError("");
    } catch (cause) {
      setItems([]); setTotal(0);
      setError(cause instanceof Error ? cause.message : "Notifications are unavailable.");
    } finally { setLoading(false); }
  }, [account, filter]);
  useEffect(() => { queueMicrotask(() => void load()); }, [load]);
  useEffect(() => {
    const sync = () => { if (!document.hidden) void load(); };
    window.addEventListener(notificationEvent, sync);
    window.addEventListener("focus", sync);
    document.addEventListener("visibilitychange", sync);
    return () => { window.removeEventListener(notificationEvent, sync); window.removeEventListener("focus", sync); document.removeEventListener("visibilitychange", sync); };
  }, [load]);
  async function more() {
    if (busy) return;
    setBusy(true);
    try {
      const next = page + 1;
      const result = await listPersistedNotifications(filter === "all" ? undefined : filter, next);
      setItems(current => [...current, ...result.items.filter(item => !current.some(existing => existing.id === item.id))]);
      setPage(next); setTotal(result.total);
    } catch (cause) { setNotice(cause instanceof Error ? cause.message : "Could not load more notifications."); }
    finally { setBusy(false); }
  }
  async function markRead(id: string) {
    try { await markPersistedNotificationRead(id); await refreshNotifications(); await load(); }
    catch (cause) { setNotice(cause instanceof Error ? cause.message : "Could not mark notification as read."); }
  }
  async function markAll() {
    setBusy(true);
    try { await markAllPersistedNotificationsRead(); await refreshNotifications(); await load(); setNotice("All notifications marked as read."); }
    catch (cause) { setNotice(cause instanceof Error ? cause.message : "Could not update notifications."); }
    finally { setBusy(false); }
  }
  return <PublicShell><div className="notification-page"><div className="page-container">
    <header className="notification-hero"><div><p className="section-kicker">Shared account</p><h1>Notifications</h1><p>Recorded marketplace updates for your account. No email, SMS, or push delivery is configured.</p></div><button className="button button--primary" type="button" disabled={!count || busy} onClick={() => void markAll()}>{busy ? "Updating…" : "Mark All as Read"}</button></header>
    {notice && <div className="profile-notice" role="status">{notice}</div>}
    {(error || countError) && <p className="trove-commerce__error" role="alert">{error || countError}</p>}
    <nav className="notification-filters" aria-label="Notification filters">{filters.map(([value, label]) => <button type="button" key={value} className={filter === value ? "is-active" : ""} aria-pressed={filter === value} onClick={() => setFilter(value)}>{label}</button>)}</nav>
    <section className="notification-list" aria-labelledby="notification-list-title"><div className="notification-heading"><div><p className="section-kicker">In-app delivery</p><h2 id="notification-list-title">Recent notifications</h2></div><span>{count === null ? "—" : count} unread</span></div>
      {(!ready || loading) && <p role="status">Loading notifications…</p>}
      {ready && !loading && !error && !items.length && <div className="dashboard-empty"><strong>No notifications here</strong><p>No persisted notification matches this category yet.</p></div>}
      {ready && !loading && items.map(item => { const href = safeHref(item.href); return <article className={item.readAt ? "" : "is-unread"} key={item.id}><span className="notification-indicator" aria-label={item.readAt ? "Read" : "Unread"}/><div><div><span>{filters.find(([value]) => value === item.mode)?.[1] || "Account"}</span><time dateTime={item.createdAt}>{format(item.createdAt)}</time></div><h3>{item.title}</h3><p>{item.body}</p><footer><small>{item.type.replaceAll("_", " ")}</small><div>{!item.readAt && <button type="button" onClick={() => void markRead(item.id)}>Mark as Read</button>}{href && <Link href={href} onClick={() => { if (!item.readAt) void markRead(item.id); }}>Open Related Item</Link>}</div></footer></div></article>; })}
    </section>
    {items.length < total && <button className="button button--secondary" type="button" disabled={busy} onClick={() => void more()}>Load more notifications</button>}
  </div></div></PublicShell>;
}
