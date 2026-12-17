"use client";
import { getPersistedUnreadCount, listPersistedNotifications, type PersistedNotification } from "@/services/trove-commerce-api";
import { useSyncExternalStore } from "react";
export const notificationEvent = "conflumix-notifications";
type Snapshot = { account: string | null; count: number | null; unseenCount: number | null; items: PersistedNotification[]; error: string | null };
const empty: Snapshot = { account: null, count: null, unseenCount: null, items: [], error: null };
let snapshot: Snapshot = empty;
const listeners = new Set<() => void>();
let timer: number | undefined;
let pending: Promise<void> | null = null;
let again = false;
let generation = 0;
let lastRefresh = 0;
let channel: BroadcastChannel | null = null;
export function notificationSnapshot() { return snapshot; }
export function useNotificationSnapshot() { return useSyncExternalStore(subscribeNotifications, notificationSnapshot, () => empty); }
function publish(next: Snapshot) {
  if (JSON.stringify(next) === JSON.stringify(snapshot)) return;
  snapshot = next;
  listeners.forEach(listener => listener());
  if (typeof window !== "undefined") window.dispatchEvent(new Event(notificationEvent));
}
export function setNotificationAccount(email: string | null) {
  const account = email?.toLowerCase() ?? null;
  if (snapshot.account === account) return;
  generation++;
  lastRefresh = 0;
  publish({ ...empty, account });
  if (account) void refreshNotifications();
}
export async function refreshNotifications(): Promise<void> {
  if (!snapshot.account || typeof document === "undefined" || document.hidden) return;
  if (pending) { again = true; return pending; }
  pending = (async () => {
    do {
      again = false;
      const current = generation;
      lastRefresh = Date.now();
      try {
        const [counts, recent] = await Promise.all([getPersistedUnreadCount(), listPersistedNotifications(undefined, 1, false, 30)]);
        if (current === generation) publish({ ...snapshot, count: counts.unreadCount, unseenCount: counts.unseenCount, items: recent.items, error: null });
      } catch (cause) {
        if (current === generation) publish({ ...snapshot, error: cause instanceof Error ? cause.message : "Notifications are unavailable." });
      }
    } while (again && snapshot.account && !document.hidden);
  })();
  try { await pending; } finally { pending = null; }
}
// Broadcast invalidation only, never private notification content or identity.
export async function notificationStateChanged() {
  channel?.postMessage("changed");
  await refreshNotifications();
}
function onFocus() { if (Date.now() - lastRefresh >= 5000) void refreshNotifications(); }
export function subscribeNotifications(listener: () => void) {
  listeners.add(listener);
  if (listeners.size === 1 && typeof window !== "undefined") {
    if (typeof BroadcastChannel !== "undefined") {
      channel = new BroadcastChannel("conflumix-notification-invalidation");
      channel.onmessage = () => { void refreshNotifications(); };
    }
    timer = window.setInterval(onFocus, 25000);
    window.addEventListener("focus", onFocus);
    document.addEventListener("visibilitychange", onFocus);
    onFocus();
  }
  return () => {
    listeners.delete(listener);
    if (!listeners.size && typeof window !== "undefined") {
      window.clearInterval(timer);
      channel?.close(); channel = null;
      window.removeEventListener("focus", onFocus);
      document.removeEventListener("visibilitychange", onFocus);
    }
  };
}
