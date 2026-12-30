/** Isolated, non-routed BFF prototype. Activation needs the lead's approval.
 * No tokens are returned to the caller, logged, or stored by this module. */
import type { SupabaseClient } from "@supabase/supabase-js";

export function bffCookiePolicy(https: boolean, persistent: boolean) {
  return { httpOnly: true, secure: https, sameSite: "lax" as const, path: "/", ...(persistent ? { maxAge: 60 * 60 * 24 * 7 } : {}) };
}

export async function forwardSessionRequest(request: Request, apiOrigin: string, client: SupabaseClient, transport: typeof fetch = fetch) {
  const reply = (status: number) => new Response(null, { status, headers: { "Cache-Control": "private, no-store" } });
  const incoming = new URL(request.url), destination = new URL(apiOrigin);
  if (destination.protocol !== "https:" || destination.pathname !== "/" || destination.username || destination.password || destination.search || destination.hash) return reply(503);
  // A production route must supply this path from its fixed /bff/api adapter,
  // never a destination URL supplied by a caller.
  if (!incoming.pathname.startsWith("/bff/api/") || /%2f|%5c|\\/i.test(incoming.pathname)) return reply(400);
  const mutation = !["GET", "HEAD", "OPTIONS"].includes(request.method);
  if (mutation && (request.headers.get("origin") !== incoming.origin ||
      (request.headers.has("sec-fetch-site") && request.headers.get("sec-fetch-site") !== "same-origin"))) return reply(403);
  const { data: identity, error } = await client.auth.getUser();
  if (error || !identity.user) return reply(401);
  // The server-only SDK adapter owns refresh; identity is independently verified
  // above. The browser must not receive either session token.
  const { data: session, error: sessionError } = await client.auth.getSession();
  if (sessionError || !session.session || session.session.user.id !== identity.user.id) return reply(401);
  destination.pathname = incoming.pathname.slice("/bff".length);
  destination.search = incoming.search;
  const headers = new Headers({ Authorization: `Bearer ${session.session.access_token}`, Accept: request.headers.get("accept") || "application/json" });
  const type = request.headers.get("content-type");
  if (type) headers.set("Content-Type", type);
  let body: Uint8Array | undefined;
  if (mutation && request.body) {
    const reader = request.body.getReader();
    const chunks: Uint8Array[] = []; let size = 0;
    try {
      while (true) {
        const value = await reader.read(); if (value.done) break;
        size += value.value.length;
        if (size > 8 * 1024 * 1024 || chunks.length >= 4096) { await reader.cancel(); return reply(413); }
        chunks.push(value.value);
      }
    } finally { reader.releaseLock(); }
    body = new Uint8Array(size); let offset = 0;
    for (const chunk of chunks) { body.set(chunk, offset); offset += chunk.length; }
  }
  const response = await transport(destination, { method: request.method, headers, body: body as BodyInit | undefined,
    redirect: "manual", cache: "no-store", signal: request.signal });
  // Never forward a downstream redirect, cookie, CORS or token-bearing header.
  if (response.status >= 300 && response.status < 400) { await response.body?.cancel(); return reply(502); }
  const outgoing = new Headers({ "Cache-Control": "private, no-store", "X-Content-Type-Options": "nosniff" });
  for (const name of ["content-type", "content-disposition", "retry-after"]) {
    const value = response.headers.get(name); if (value) outgoing.set(name, value);
  }
  return new Response(response.body, { status: response.status, headers: outgoing });
}

/** Offline fixtures for a proposed authoritative session registry. Unknown
 * registry state fails closed only on a future opted-in sensitive route. */
export function sensitiveSessionDecision(claims: { exp?: number; session_id?: string }, revoked: boolean | undefined, now = Date.now() / 1000) {
  if (!claims.exp || claims.exp <= now || !claims.session_id) return "reject";
  if (revoked === undefined) return "unavailable";
  return revoked ? "reject" : "allow";
}
