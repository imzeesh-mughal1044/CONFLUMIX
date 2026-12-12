"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { Icon } from "@/components/public/icons";
import { listPersistedNotifications, markPersistedNotificationRead, type PersistedNotification } from "@/services/trove-commerce-api";
import { refreshNotifications, useNotificationSnapshot } from "@/services/notifications";

function safeHref(href: string | null) {
  return href?.startsWith("/") && !href.startsWith("//") && !href.includes("\\") ? href : null;
}

export function NotificationBell() {
  const { account, count, error } = useNotificationSnapshot();
  const [open, setOpen] = useState(false);
  const [items, setItems] = useState<PersistedNotification[]>([]);
  const [loading, setLoading] = useState(false);
  const [listError, setListError] = useState("");
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open || !account) return;
    let active = true;
    queueMicrotask(() => { if (active) setLoading(true); });
    void listPersistedNotifications(undefined, 1).then(result => {
      if (active) { setItems(result.items.slice(0, 5)); setListError(""); }
    }).catch(cause => { if (active) setListError(cause instanceof Error ? cause.message : "Notifications are unavailable."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [open, account, count]);
  useEffect(() => {
    if (!open) return;
    const close = (event: PointerEvent) => { if (ref.current && !ref.current.contains(event.target as Node)) setOpen(false); };
    const escape = (event: KeyboardEvent) => { if (event.key === "Escape") setOpen(false); };
    document.addEventListener("pointerdown", close);
    document.addEventListener("keydown", escape);
    return () => { document.removeEventListener("pointerdown", close); document.removeEventListener("keydown", escape); };
  }, [open]);
  async function follow(item: PersistedNotification) {
    if (!item.readAt) {
      try { await markPersistedNotificationRead(item.id); await refreshNotifications(); }
      catch { /* The destination remains available; the page will show the saved read state. */ }
    }
    setOpen(false);
  }
  return <div className="header-notification-wrap" ref={ref}>
    <button className="header-notifications header-icon-action" type="button" aria-label={count ? `${count} unread notifications` : "Notifications"} aria-expanded={open} aria-controls="header-notification-menu" onClick={() => setOpen(value => !value)} title="Notifications"><Icon name="bell" size={19}/>{count !== null && count > 0 && <span>{count > 99 ? "99+" : count}</span>}</button>
    {open && <div className="header-notification-menu" id="header-notification-menu" role="region" aria-label="Recent notifications">
      <div className="header-notification-menu__heading"><strong>Notifications</strong><Link href="/account/notifications" onClick={() => setOpen(false)}>View all</Link></div>
      {(error || listError) && <p role="alert">{listError || error}</p>}
      {loading && <p role="status">Loading notifications…</p>}
      {!loading && !listError && !items.length && <p>No notifications yet.</p>}
      {!loading && items.map(item => {
        const href = safeHref(item.href);
        return <div className={item.readAt ? "header-notification-item" : "header-notification-item is-unread"} key={item.id}>
          {href ? <Link href={href} onClick={() => void follow(item)}><strong>{item.title}</strong><small>{item.body}</small></Link> : <><strong>{item.title}</strong><small>{item.body}</small></>}
        </div>;
      })}
    </div>}
  </div>;
}
