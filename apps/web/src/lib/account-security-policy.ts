export function sameOriginMutation(request: Request): boolean {
  const origin = request.headers.get("origin");
  const site = request.headers.get("sec-fetch-site");
  return origin === new URL(request.url).origin && (!site || site === "same-origin");
}

/** Per-instance defense supplements provider limits; no IP/header trust. */
export class SecurityActionBudget {
  private entries = new Map<string, { used: number; until: number }>();
  take(account: string, now = Date.now()): number {
    let entry = this.entries.get(account);
    if (!entry || entry.until <= now) {
      if (this.entries.size >= 512) {
        for (const [key, value] of this.entries) if (value.until <= now) this.entries.delete(key);
        if (this.entries.size >= 512 && !entry) return 60;
      }
      entry = { used: 0, until: now + 60_000 };
      this.entries.set(account, entry);
    }
    if (entry.used >= 5) return Math.max(1, Math.ceil((entry.until - now) / 1000));
    entry.used++;
    return 0;
  }
}

/** Call only with claims verified by Supabase, never a decoded browser JWT. */
export function hasRecentAuthentication(claims: Record<string, unknown>, requireMfa: boolean, now = Date.now()): boolean {
  if (requireMfa && claims.aal !== "aal2") return false;
  if (!Array.isArray(claims.amr)) return false;
  return claims.amr.some(entry => {
    if (!entry || typeof entry !== "object") return false;
    const method = entry.method;
    const timestamp = entry.timestamp;
    if (typeof method !== "string" || typeof timestamp !== "number") return false;
    if (requireMfa && !["totp", "mfa/totp"].includes(method)) return false;
    // Future timestamps beyond the ordinary JWT clock-skew allowance fail.
    const age = now / 1000 - timestamp;
    return age >= -30 && age <= 300;
  });
}

export async function boundedSecurityBody(request: Request): Promise<Record<string, unknown>> {
  if (!request.headers.get("content-type")?.toLowerCase().startsWith("application/json")) throw new Error("content_type");
  const reader = request.body?.getReader();
  if (!reader) throw new Error("invalid_body");
  const chunks: Uint8Array[] = [];
  let size = 0;
  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) break;
      size += value.byteLength;
      if (size > 8192) { await reader.cancel(); throw new Error("body_limit"); }
      chunks.push(value);
    }
  } finally { reader.releaseLock(); }
  const body = new Uint8Array(size);
  let position = 0;
  for (const chunk of chunks) { body.set(chunk, position); position += chunk.byteLength; }
  const value: unknown = JSON.parse(new TextDecoder().decode(body));
  if (!value || typeof value !== "object" || Array.isArray(value)) throw new Error("invalid_body");
  return value as Record<string, unknown>;
}
