"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useId, useRef, useState } from "react";
import { Icon } from "@/components/public/icons";
import { acknowledgePersistedNotifications, markAllPersistedNotificationsRead, markPersistedNotificationRead, type PersistedNotification } from "@/services/trove-commerce-api";
import { notificationSnapshot, notificationStateChanged, refreshNotifications, useNotificationSnapshot } from "@/services/notifications";

const noNotifications: PersistedNotification[] = [];
export const notificationModes: Record<string, string> = { trove: "TROVE", reuse: "RELAY", forge: "FORGE", haven: "HAVEN", account: "Account / System" };
export function safeNotificationHref(href: string | null) {
  return href?.startsWith("/") && !href.startsWith("//") && !/[\\\u0000-\u001f]/.test(href) && !/%(?:2f|5c)/i.test(href) ? href : null;
}
function relativeTime(value: string) {
  const minutes = Math.max(0, Math.floor((Date.now() - new Date(value).getTime()) / 60000));
  return minutes < 1 ? "Just now" : minutes < 60 ? `${minutes}m ago` : minutes < 1440 ? `${Math.floor(minutes / 60)}h ago` : `${Math.floor(minutes / 1440)}d ago`;
}
export function NotificationBell({ expectedAccount }: { expectedAccount: string }) {
  const snapshot = useNotificationSnapshot();
  const valid = snapshot.account === expectedAccount.toLowerCase();
  const { account, unseenCount, error } = snapshot;
  const items = valid ? snapshot.items : noNotifications;
  const [open, setOpen] = useState(false);
  const [actionError, setActionError] = useState("");
  const [busy, setBusy] = useState(false);
  const [retry, setRetry] = useState(0);
  const ref = useRef<HTMLDivElement>(null);
  const acknowledging = useRef(false);
  const menuId = useId();
  const router = useRouter();
  useEffect(() => {
    if (!open || !valid || !account || document.hidden || acknowledging.current) return;
    const ids = items.filter(item => !item.seenAt).map(item => item.id);
    if (!ids.length) return;
    acknowledging.current = true;
    // Runs after the retrieved batch has rendered. Only these IDs are acknowledged.
    void acknowledgePersistedNotifications(ids).then(async () => {
      if (notificationSnapshot().account === account) { setActionError(""); await notificationStateChanged(); setRetry(value => value + 1); }
    }).catch(cause => { if (notificationSnapshot().account === account) setActionError(cause instanceof Error ? cause.message : "Could not acknowledge notifications. Retry below."); })
      .finally(() => { acknowledging.current = false; });
  }, [open, valid, account, items, retry]);
  useEffect(() => {
    if (!open) return;
    const close = (event: PointerEvent) => { if (ref.current && !ref.current.contains(event.target as Node)) setOpen(false); };
    const escape = (event: KeyboardEvent) => { if (event.key === "Escape") { setOpen(false); ref.current?.querySelector("button")?.focus(); } };
    document.addEventListener("pointerdown", close);
    document.addEventListener("keydown", escape);
    return () => { document.removeEventListener("pointerdown", close); document.removeEventListener("keydown", escape); };
  }, [open]);
  async function follow(item: PersistedNotification) {
    setBusy(true);
    try {
      await markPersistedNotificationRead(item.id);
      if (notificationSnapshot().account !== account) return;
      await notificationStateChanged();
      const href = safeNotificationHref(item.href);
      if (href) { setOpen(false); router.push(href); }
    } catch (cause) { setActionError(cause instanceof Error ? cause.message : "Could not save read state. Please retry."); }
    finally { setBusy(false); }
  }
  async function readAll() {
    setBusy(true);
    try {
      await markAllPersistedNotificationsRead();
      if (notificationSnapshot().account === account) { setActionError(""); await notificationStateChanged(); }
    } catch (cause) { setActionError(cause instanceof Error ? cause.message : "Could not save read state."); }
    finally { setBusy(false); }
  }
  return <div className="header-notification-wrap" ref={ref} onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false); }}>
    <button className="header-notifications header-icon-action" type="button" aria-label={valid && unseenCount ? `${unseenCount} unseen notifications` : "Notifications"} aria-expanded={open} aria-controls={menuId} onClick={() => { setOpen(value => !value); void refreshNotifications(); }} title="Notifications"><Icon name="bell" size={19}/>{valid && unseenCount !== null && unseenCount > 0 && <span>{unseenCount > 99 ? "99+" : unseenCount}</span>}</button>
    {open && <div className="header-notification-menu" id={menuId} role="region" aria-label="Recent notifications">
      <div className="header-notification-menu__heading"><strong>Notifications</strong><Link href="/account/notifications" onClick={() => setOpen(false)}>View All Notifications</Link></div>
      <button type="button" className="notification-read-all" disabled={busy || !valid || !snapshot.count} title="Mark all existing unread notifications across every marketplace and page as read" onClick={() => void readAll()}>Mark All as Read</button>
      {(error || actionError) && <p role="alert">{actionError || error} <button type="button" onClick={() => { setRetry(value => value + 1); void refreshNotifications(); }}>Retry</button></p>}
      {valid && snapshot.count === null && !error && <p role="status">Loading notifications…</p>}
      {valid && snapshot.count !== null && !error && !items.length && <p>No notifications yet.</p>}
      <div className="notification-recent-list">{items.map(item => <div className={item.readAt ? "header-notification-item" : "header-notification-item is-unread"} key={item.id}>
        <button type="button" disabled={busy} onClick={() => void follow(item)}>
          <span className="notification-item-meta"><Icon name={/order|shipping|delivery|inventory/.test(item.type) ? "package" : /task|proposal|work|price/.test(item.type) ? "spark" : /donation|claim|contribution/.test(item.type) ? "heart" : "bell"} size={16}/>{notificationModes[item.mode] || "Account / System"}<time dateTime={item.createdAt} title={new Date(item.createdAt).toLocaleString()}>{relativeTime(item.createdAt)}</time></span>
          <strong>{item.title}</strong><small>{item.body}</small><span className="sr-only">{item.readAt ? "Read" : "Unread"}</span>
        </button>
      </div>)}</div>
      <p className="notification-batch-note">Showing up to 30 recent updates. Older updates remain in notification history.</p>
    </div>}
  </div>;
}
