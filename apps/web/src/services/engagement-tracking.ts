import { getAuthClient } from "@/lib/auth";
import type { AuthChangeEvent, Session } from "@supabase/supabase-js";

export type EngagementEntity = "product" | "reuse_listing" | "task" | "need" | "resource";
export type EngagementSource = "search" | "category" | "homepage" | "related" | "saved" | "discovery" | "direct" | "other";
export type EngagementEvent = { id: string; entityType: EngagementEntity; entityId: string;
  type: "impression" | "listing_click" | "detail_view" | "contact_initiation";
  source: EngagementSource; occurredAt: string; impressionId: string | null };

export const engagementPolicy = { visibleRatio: .5, visibleMs: 1000, windowMs: 1_800_000,
  batch: 24, queue: 96, retries: 2, flushMs: 2000, requestTimeoutMs: 30_000, browserLifetimeMs: 30 * 86400_000 } as const;
export const persistedEntityId = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
let enabled = false;
let queue: { event: EngagementEvent; attempts: number }[] = [];
let timer: ReturnType<typeof setTimeout> | undefined;
let sending = false;
let generation = 0;
const memoryLedger = new Map<string, { at: number; event: EngagementEvent }>();
let unsubscribeAuth: (() => void) | undefined;

export function engagementAttributes(entityType: EngagementEntity, entityId: string, href: string, source?: EngagementSource) {
  return persistedEntityId.test(entityId) ? { "data-intelligence-entity": entityType,
    "data-intelligence-id": entityId, "data-intelligence-href": href, "data-intelligence-source": source } : {};
}

export function discoverySource(url: URL): EngagementSource {
  if (url.pathname.includes("/saved")) return "saved";
  if (url.pathname === "/search" || url.searchParams.has("q") || url.searchParams.has("search")) return "search";
  if (url.searchParams.has("category") || url.searchParams.has("categoryId")) return "category";
  if (url.pathname === "/") return "homepage";
  if (/^\/(new-products|reuse|tasks)\/[^/]+$/.test(url.pathname) && !url.pathname.endsWith("/browse")) return "related";
  return "discovery";
}

export function rememberListingClick(entityType: EngagementEntity, entityId: string, source: EngagementSource) {
  try { sessionStorage.setItem("conflumix.engagement.navigation.v1", JSON.stringify({ entityType, entityId, source, at: Date.now() })); } catch { /* Attribution is optional. */ }
}

export function detailSource(entityType: EngagementEntity, entityId: string): EngagementSource {
  try {
    const previous = JSON.parse(sessionStorage.getItem("conflumix.engagement.navigation.v1") ?? "null");
    if (previous?.entityType === entityType && previous.entityId === entityId && Date.now() - previous.at >= 0 && Date.now() - previous.at <= 300_000) return previous.source;
  } catch { /* Direct views do not need an impression or a navigation marker. */ }
  return "direct";
}

function browserId(): string | null {
  // No fingerprint/IP/coordinates. Collection continues without persistence only
  // for authenticated visitors; blocked browser storage does not produce new fake identities.
  try {
    const key = "conflumix.engagement.browser.v1", now = Date.now();
    const old = JSON.parse(localStorage.getItem(key) ?? "null") as { id: string; expires: number } | null;
    if (old && persistedEntityId.test(old.id) && old.expires > now && old.expires <= now + engagementPolicy.browserLifetimeMs) return old.id;
    const next = { id: crypto.randomUUID(), expires: now + engagementPolicy.browserLifetimeMs };
    localStorage.setItem(key, JSON.stringify(next));
    return next.id;
  } catch { return null; }
}

// Shared browser ledger bounds repeated mounts/tabs. Server uniqueness remains authoritative.
export function qualifyEvent(entityType: EngagementEntity, entityId: string, type: EngagementEvent["type"],
  source: EngagementSource, impressionId: string | null = null): EngagementEvent | null {
  if (!enabled || !persistedEntityId.test(entityId) || document.visibilityState !== "visible") return null;
  const now = Date.now(), duration = type === "listing_click" || type === "contact_initiation" ? 5000 : engagementPolicy.windowMs;
  const key = [entityType, entityId, type, source, Math.floor(now / duration)].join(":");
  for (const [oldKey, entry] of memoryLedger) if (now - entry.at >= engagementPolicy.windowMs) memoryLedger.delete(oldKey);
  const existing = memoryLedger.get(key);
  if (existing) return type === "impression" ? existing.event : null;
  const event: EngagementEvent = { id: crypto.randomUUID(), entityType, entityId, type, source,
    occurredAt: new Date(now).toISOString(), impressionId };
  try {
    const storage = "conflumix.engagement.ledger.v1";
    const ledger = (JSON.parse(localStorage.getItem(storage) ?? "[]") as { key: string; at: number; id: string }[])
      .filter(item => Number.isFinite(item.at) && now - item.at < engagementPolicy.windowMs).slice(-255);
    const previous = ledger.find(item => item.key === key);
    if (previous) return type === "impression" && persistedEntityId.test(previous.id) ? { ...event, id: previous.id } : null;
    localStorage.setItem(storage, JSON.stringify([...ledger, { key, at: now, id: event.id }]));
  } catch { /* Storage unavailable: bounded memory + backend constraints still protect retries. */ }
  if (queue.length >= engagementPolicy.queue) return null;
  if (memoryLedger.size >= 512) memoryLedger.delete(memoryLedger.keys().next().value!);
  memoryLedger.set(key, { at: now, event });
  queue.push({ event, attempts: 0 });
  schedule();
  return event;
}

function schedule() {
  if (!timer && enabled && queue.length) timer = setTimeout(() => { timer = undefined; void flushEngagement(); }, engagementPolicy.flushMs);
}

export async function flushEngagement() {
  if (!enabled || sending || !queue.length) return;
  sending = true;
  const batch = queue.splice(0, engagementPolicy.batch), current = generation;
  const controller = new AbortController(), timeout = setTimeout(() => controller.abort(), engagementPolicy.requestTimeoutMs);
  try {
    const { data, error } = await getAuthClient().auth.getSession();
    if (current !== generation || !enabled) return;
    if (error) throw new Error("Session unavailable");
    const token = data.session?.access_token;
    const id = browserId();
    if (!token && !id) return;
    const response = await fetch(`${base}/api/intelligence/engagement/events`, { method: "POST", cache: "no-store",
      credentials: "omit", keepalive: true, signal: controller.signal,
      headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
      body: JSON.stringify({ browserId: id, events: batch.map(item => item.event) }) });
    if (response.status === 503) { enabled = false; queue = []; return; }
    if (response.status === 429 || response.status >= 500) throw new Error("Temporary collection failure");
    // Invalid/auth failures are dropped; never retry them as anonymous traffic.
  } catch {
    if (current === generation && enabled) queue = [...batch.filter(item => ++item.attempts <= engagementPolicy.retries), ...queue].slice(0, engagementPolicy.queue);
  } finally { clearTimeout(timeout); sending = false; schedule(); }
}

export async function enableEngagement(signal: AbortSignal): Promise<boolean> {
  if (!base) return false;
  try {
    const response = await fetch(`${base}/api/intelligence/engagement/config`, { cache: "no-store", signal });
    if (signal.aborted || !response.ok) return false;
    const config = await response.json() as { enabled?: boolean };
    if (signal.aborted) return false;
    if (config.enabled !== true) return false;
    const auth = getAuthClient().auth;
    const { data, error } = await auth.getSession();
    if (signal.aborted || error) return false;
    let identity = data.session?.user.id ?? "anonymous";
    const subscription = auth.onAuthStateChange((_event: AuthChangeEvent, session: Session | null) => {
      const next = session?.user.id ?? "anonymous";
      if (next !== identity) {
        // Never relabel an anonymous queue after sign-in, or a previous account's
        // observations after sign-out. Browser ledger remains conservative.
        generation++; queue = []; memoryLedger.clear(); identity = next;
      }
    }).data.subscription;
    unsubscribeAuth = () => subscription.unsubscribe();
    enabled = true;
    return enabled;
  } catch { return false; }
}

export function stopEngagement() {
  generation++; enabled = false; queue = [];
  if (timer) clearTimeout(timer);
  timer = undefined;
  unsubscribeAuth?.(); unsubscribeAuth = undefined;
}
