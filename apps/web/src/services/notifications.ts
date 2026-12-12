"use client";

import { getPersistedUnreadCount } from "@/services/trove-commerce-api";
import { useSyncExternalStore } from "react";

export const notificationEvent = "conflumix-notifications";
type Snapshot = { account: string | null; count: number | null; error: string | null };
let snapshot: Snapshot = { account: null, count: null, error: null };
const listeners = new Set<() => void>();
let timer: number | undefined;
let pending = false;
let generation = 0;

export function notificationSnapshot() { return snapshot; }
const serverSnapshot: Snapshot = { account: null, count: null, error: null };
export function useNotificationSnapshot() { return useSyncExternalStore(subscribeNotifications, notificationSnapshot, () => serverSnapshot); }
function publish(next: Snapshot) {
  if (next.account === snapshot.account && next.count === snapshot.count && next.error === snapshot.error) return;
  snapshot = next;
  listeners.forEach(listener => listener());
  if (typeof window !== "undefined") window.dispatchEvent(new Event(notificationEvent));
}
export function setNotificationAccount(email: string | null) {
  const account = email?.toLowerCase() ?? null;
  if (snapshot.account === account) return;
  generation++;
  publish({ account, count: null, error: null });
  if (account) void refreshNotifications();
}
export async function refreshNotifications() {
  if (!snapshot.account || pending || typeof document === "undefined" || document.hidden) return;
  pending = true;
  const current = generation;
  try {
    const response = await getPersistedUnreadCount();
    if (current === generation) publish({ ...snapshot, count: response.count, error: null });
  } catch (cause) {
    if (current === generation) publish({ ...snapshot, count: null, error: cause instanceof Error ? cause.message : "Notifications are unavailable." });
  } finally { pending = false; if (current !== generation) queueMicrotask(() => void refreshNotifications()); }
}
function onFocus() { void refreshNotifications(); }
export function subscribeNotifications(listener: () => void) {
  listeners.add(listener);
  if (listeners.size === 1 && typeof window !== "undefined") {
    timer = window.setInterval(onFocus, 25000);
    window.addEventListener("focus", onFocus);
    document.addEventListener("visibilitychange", onFocus);
  }
  return () => {
    listeners.delete(listener);
    if (!listeners.size && typeof window !== "undefined") {
      window.clearInterval(timer);
      window.removeEventListener("focus", onFocus);
      document.removeEventListener("visibilitychange", onFocus);
    }
  };
}
