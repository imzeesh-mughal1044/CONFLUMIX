// Server-only session boundary used by the default-off Next route and isolated
// acceptance harness. Extends the existing Node laboratory's SDK/vault model.
import { randomBytes, timingSafeEqual } from "node:crypto";
import type { SupabaseClient } from "@supabase/supabase-js";

export const PILOT_BASE = "/api/bff-pilot";
const uuid = "[0-9a-fA-F-]{36}";
export const pilotMappings = [
  { methods: ["GET", "HEAD"], path: /^\/api\/(auth\/me|account\/profile|seller\/trove\/intelligence|seller\/reuse\/listings\/intelligence|account\/reuse\/listings\/intelligence|tasks\/mine|tasks\/proposals|tasks\/analytics\/intelligence|haven\/organization\/me|haven\/organization\/needs|haven\/intelligence|haven\/contributions\/claims|haven\/matching)$/ },
  { methods: ["GET", "HEAD"], path: new RegExp(`^/api/(trove/products/${uuid}/images/${uuid}|haven/organization/documents/${uuid}|haven/my/resources/${uuid}/images/${uuid})$`) },
  // Mutation mappings exist for intercepted fixture acceptance only. The real
  // Next adapter never enables allowIdentityMutations or allowUploads.
  { methods: ["POST"], path: new RegExp(`^/api/haven/my/resources/${uuid}/images$`), upload: true },
] as const;
const queryKeys = new Set(["role", "status", "from", "to", "frequency", "entityId", "productId", "taskId", "listingId", "workspace", "needId", "category", "locationId", "unit", "mechanism"]);
type Session = { client: SupabaseClient; csrf: string; expires: number; closed: boolean; queue: Promise<unknown>; authenticated: boolean; flow?: "oauth" | "recovery"; state?: string; parentId?: string };
export type PilotOptions = {
  enabled: boolean; origin: string; apiOrigin: string; providerOrigin: string;
  production?: boolean; clock?: () => number; timeoutMs?: number;
  createProvider: () => SupabaseClient; fetcher?: typeof fetch;
  allowIdentityMutations?: boolean; allowUploads?: boolean;
};
class BoundaryError extends Error { constructor(public status: number) { super("Pilot request unavailable"); } }
const secret = () => randomBytes(32).toString("hex");
const equal = (a: string, b: string) => /^[a-f0-9]{64}$/.test(a) && /^[a-f0-9]{64}$/.test(b) && timingSafeEqual(Buffer.from(a), Buffer.from(b));
function trustedOrigin(value: string, production = false) {
  const u = new URL(value);
  const local = ["localhost", "127.0.0.1", "[::1]"].includes(u.hostname);
  if (u.username || u.password || u.pathname !== "/" || u.search || u.hash ||
      (u.protocol !== "https:" && !(local && !production && u.protocol === "http:"))) throw new Error("Invalid fixed pilot origin");
  return u.origin;
}
async function bounded(stream: ReadableStream<Uint8Array> | null, max: number, signal: AbortSignal) {
  if (!stream) return new Uint8Array();
  const reader = stream.getReader(); const chunks: Uint8Array[] = []; let size = 0;
  try {
    while (true) {
      const next = await reader.read().then(result => { signal.throwIfAborted(); return result; });
      if (next.done) break;
      size += next.value.byteLength;
      if (size > max || chunks.length >= 4096) throw new BoundaryError(413);
      chunks.push(next.value);
    }
    return Buffer.concat(chunks, size);
  } finally { await reader.cancel().catch(() => undefined); reader.releaseLock(); }
}
function containsCredentials(value: unknown): boolean {
  if (!value || typeof value !== "object") return false;
  return Object.entries(value).some(([key, child]) => /^(access_token|refresh_token|id_token|code_verifier)$/i.test(key) || containsCredentials(child));
}

export function createBffPilot(options: PilotOptions) {
  const origin = trustedOrigin(options.origin, options.production);
  const api = trustedOrigin(options.apiOrigin, options.production);
  const provider = trustedOrigin(options.providerOrigin, true);
  const clock = options.clock ?? Date.now, fetcher = options.fetcher ?? fetch;
  const timeout = options.timeoutMs ?? 15000;
  if (timeout < 10 || timeout > 20000) throw new Error("Bounded pilot deadline required");
  const secure = new URL(origin).protocol === "https:";
  const name = secure ? "__Host-conflumix-bff08" : "conflumix-bff08";
  const sessions = new Map<string, Session>(); let active = 0, attempts = 0, attemptWindow = 0;
  const cookie = (id: string, age?: number, flow = false) => `${name}${flow ? "-flow" : ""}=${id}; Path=/; HttpOnly; SameSite=Lax${secure ? "; Secure" : ""}${age === undefined ? "" : `; Max-Age=${age}`}`;
  function sweep() { for (const [id, s] of sessions) if (s.expires <= clock()) { s.closed = true; sessions.delete(id); } }
  function create() {
    sweep(); if (sessions.size >= 32) throw new BoundaryError(503);
    const id = secret(); const s: Session = { client: options.createProvider(), csrf: secret(), expires: clock() + 1800000, closed: false, queue: Promise.resolve(), authenticated: false };
    sessions.set(id, s); return { id, s };
  }
  function identify(request: Request, flow = false) {
    const matches = (request.headers.get("cookie") ?? "").split(";").map(s => s.trim()).filter(s => s.startsWith(`${name}${flow ? "-flow" : ""}=`));
    if (matches.length > 1) throw new BoundaryError(400);
    const id = matches[0]?.split("=")[1] ?? "";
    return { id, s: /^[a-f0-9]{64}$/.test(id) ? sessions.get(id) : undefined };
  }
  function detach(id: string, s?: Session) { if (s) s.closed = true; sessions.delete(id); }
  function rotate(id: string, s: Session) { sessions.delete(id); const next = secret(); s.csrf = secret(); s.expires = clock() + 1800000; sessions.set(next, s); return next; }
  function serial<T>(s: Session, work: () => Promise<T>) { const next = s.queue.then(work); s.queue = next.catch(() => undefined); return next; }
  async function identity(s: Session) {
    return serial(s, async () => {
      if (s.closed || !s.authenticated || s.expires <= clock()) throw new BoundaryError(401);
      const current = await s.client.auth.getSession();
      if (current.error || !current.data.session) throw new BoundaryError(401);
      let session = current.data.session;
      if ((session.expires_at ?? 0) * 1000 <= clock() + 60000) {
        const refreshed = await s.client.auth.refreshSession();
        if (refreshed.error || !refreshed.data.session) throw new BoundaryError(401);
        session = refreshed.data.session;
      }
      const verified = await s.client.auth.getUser();
      if (verified.error) throw new BoundaryError(verified.error.status && verified.error.status < 500 ? 401 : 503);
      if (!verified.data.user || verified.data.user.id !== session.user.id || s.closed) throw new BoundaryError(401);
      return { userId: verified.data.user.id, token: session.access_token };
    });
  }
  return {
    // Deliberately drop pilot memory only on harness shutdown: never invoke
    // provider logout for genuine acceptance identities or export token state.
    discard() { for (const s of sessions.values()) s.closed = true; sessions.clear(); },
    async handle(request: Request): Promise<Response> {
      const response = (status: number, body?: unknown, extra?: HeadersInit) => {
        const headers = new Headers(extra);
        headers.set("cache-control", "private, no-store"); headers.set("pragma", "no-cache");
        headers.set("x-content-type-options", "nosniff"); headers.set("referrer-policy", "no-referrer");
        if (body !== undefined && !(body instanceof Uint8Array)) headers.set("content-type", "application/json");
        return new Response(body === undefined ? null : body instanceof Uint8Array ? body as BodyInit : JSON.stringify(body), { status, headers });
      };
      if (!options.enabled) return response(404);
      let acquired = false;
      const deadline = AbortSignal.any([request.signal, AbortSignal.timeout(timeout)]);
      // Also bounds dependencies/readers ignoring cancellation; their result can
      // never publish a session after timeout (deadline checked before rotation).
      const run = async () => {
        deadline.throwIfAborted();
        sweep(); const url = new URL(request.url);
        if (url.origin !== origin || (request.headers.has("host") && request.headers.get("host") !== new URL(origin).host)) throw new BoundaryError(403);
        if (/%|\\|\/\/|\.{2}/.test(url.pathname) || !url.pathname.startsWith(PILOT_BASE + "/")) throw new BoundaryError(400);
        const path = url.pathname.slice(PILOT_BASE.length), method = request.method;
        const callback = path === "/auth/callback" && method === "GET";
        const unsafe = !["GET", "HEAD"].includes(method);
        if (!["GET", "HEAD", "POST", "PUT", "PATCH", "DELETE"].includes(method)) throw new BoundaryError(405);
        if (!callback) {
          const supplied = request.headers.get("origin"), referer = request.headers.get("referer"), site = request.headers.get("sec-fetch-site");
          if (supplied && supplied !== origin || site && !["same-origin", "none"].includes(site)) throw new BoundaryError(403);
          if (referer) { try { if (new URL(referer).origin !== origin) throw new Error(); } catch { throw new BoundaryError(403); } }
          if (unsafe && supplied !== origin) throw new BoundaryError(403);
        }
        if (active >= 4) throw new BoundaryError(503); active++; acquired = true;
        let { id, s } = identify(request);
        if (path === "/session" && method === "GET") {
          const created = !s;
          if (!s) ({ id, s } = create());
          const user = s.authenticated ? await identity(s) : null;
          return response(200, { authenticated: Boolean(user), ...(user ? { userId: user.userId } : {}), csrf: s.csrf }, created ? { "set-cookie": cookie(id) } : undefined);
        }
        if (unsafe && (!s || !equal(request.headers.get("x-conflumix-csrf") ?? "", s.csrf))) throw new BoundaryError(403);
        const json = async () => {
          if (request.headers.get("content-type")?.split(";")[0] !== "application/json") throw new BoundaryError(415);
          const data = JSON.parse(new TextDecoder().decode(await bounded(request.body, 8192, deadline)));
          if (!data || typeof data !== "object" || Array.isArray(data)) throw new BoundaryError(400);
          return data;
        };
        if ((path === "/auth/login" || path === "/auth/register") && method === "POST") {
          if (clock() - attemptWindow >= 60000) { attemptWindow = clock(); attempts = 0; }
          if (++attempts > 20) return response(429, undefined, { "retry-after": "60" });
          if (path.endsWith("register") && !options.allowIdentityMutations) throw new BoundaryError(501);
          const input = await json();
          if (typeof input.email !== "string" || input.email.length > 254 || typeof input.password !== "string" || Buffer.byteLength(input.password) > 1024) throw new BoundaryError(400);
          if (path.endsWith("register") && ([...input.password].length < 8 || Buffer.byteLength(input.password) > 72)) throw new BoundaryError(400);
          // New independent SDK client: never reuse identity/refresh state when switching.
          const next = create();
          try {
            const result = path.endsWith("register") ? await next.s.client.auth.signUp({ email: input.email, password: input.password }) : await next.s.client.auth.signInWithPassword({ email: input.email, password: input.password });
            if (result.error) throw new BoundaryError(result.error.status === 429 ? 429 : 401);
            next.s.authenticated = Boolean(result.data.session);
            if (next.s.authenticated) await identity(next.s);
            deadline.throwIfAborted(); if (s?.closed) throw new BoundaryError(409);
            detach(id, s); next.s.csrf = secret();
            return response(200, { authenticated: next.s.authenticated, csrf: next.s.csrf }, { "set-cookie": cookie(next.id, input.remember === true ? 1800 : undefined) });
          } catch (error) { detach(next.id, next.s); throw error; }
        }
        if (path === "/auth/oauth" && method === "POST") {
          const next = create(); next.s.flow = "oauth"; next.s.state = secret(); next.s.parentId = id; next.s.expires = clock() + 300000;
          try {
            const result = await next.s.client.auth.signInWithOAuth({ provider: "google", options: { redirectTo: `${origin}${PILOT_BASE}/auth/callback?flow=${next.s.state}`, skipBrowserRedirect: true, queryParams: { prompt: "select_account" } } });
            if (result.error || !result.data.url) throw new BoundaryError(503);
            const target = new URL(result.data.url);
            if (target.origin !== provider || target.pathname !== "/auth/v1/authorize" || target.username || target.password) throw new BoundaryError(502);
            deadline.throwIfAborted(); return response(200, { url: target.href }, { "set-cookie": cookie(next.id, 300, true) });
          } catch (error) { detach(next.id, next.s); throw error; }
        }
        if (callback) {
          const pending = identify(request, true), code = url.searchParams.get("code"), flow = url.searchParams.get("flow");
          if (!pending.s?.flow || !code || code.length > 4096 || !flow || !equal(flow, pending.s.state ?? "") || [...url.searchParams.keys()].some(k => !["code", "flow"].includes(k))) throw new BoundaryError(400);
          if (pending.s.parentId !== id) throw new BoundaryError(409);
          sessions.delete(pending.id); // consume before first await: replay/concurrent exchange denied
          const result = await pending.s.client.auth.exchangeCodeForSession(code);
          if (result.error || !result.data.session) throw new BoundaryError(401);
          pending.s.authenticated = true; await identity(pending.s); deadline.throwIfAborted();
          if (s?.closed) throw new BoundaryError(409);
          detach(id, s); pending.s.flow = undefined;
          const headers = new Headers({ location: `${PILOT_BASE}/session` });
          headers.append("set-cookie", cookie(rotate(pending.id, pending.s))); headers.append("set-cookie", cookie("", 0, true));
          return response(303, undefined, headers);
        }
        if (!s) throw new BoundaryError(401);
        if (path === "/auth/logout" && method === "POST") {
          detach(id, s);
          try {
            await s.queue;
            const result = await s.client.auth.signOut({ scope: "local" });
            return response(result.error ? 503 : 204, undefined, { "set-cookie": cookie("", 0) });
          } catch { return response(503, undefined, { "set-cookie": cookie("", 0), "retry-after": "2" }); }
        }
        if (path === "/auth/recovery" && method === "POST") {
          if (!options.allowIdentityMutations) throw new BoundaryError(501);
          const input = await json(); if (typeof input.email !== "string" || input.email.length > 254) throw new BoundaryError(400);
          const next = create(); next.s.flow = "recovery"; next.s.state = secret(); next.s.parentId = id; next.s.expires = clock() + 300000;
          const result = await next.s.client.auth.resetPasswordForEmail(input.email, { redirectTo: `${origin}${PILOT_BASE}/auth/callback?flow=${next.s.state}` });
          if (result.error) { detach(next.id, next.s); throw new BoundaryError(503); }
          deadline.throwIfAborted(); return response(202, { accepted: true }, { "set-cookie": cookie(next.id, 300, true) });
        }
        const auth = await identity(s);
        if (path === "/auth/refresh" && method === "POST") return response(200, { authenticated: true }); // identity owns refresh once
        if (path === "/auth/mfa/challenge" && method === "POST" || path === "/auth/mfa/verify" && method === "POST") {
          if (!options.allowIdentityMutations) throw new BoundaryError(501);
          const input = await json();
          if (typeof input.factorId !== "string" || !new RegExp(`^${uuid}$`).test(input.factorId)) throw new BoundaryError(400);
          if (path.endsWith("challenge")) {
            const r = await s.client.auth.mfa.challenge({ factorId: input.factorId });
            if (r.error) throw new BoundaryError(401); return response(200, { challengeId: r.data.id });
          }
          if (typeof input.challengeId !== "string" || typeof input.code !== "string" || !/^\d{6}$/.test(input.code)) throw new BoundaryError(400);
          const r = await serial(s, () => s.client.auth.mfa.verify({ factorId: input.factorId, challengeId: input.challengeId, code: input.code }));
          if (r.error) throw new BoundaryError(401); deadline.throwIfAborted();
          const rotated = rotate(id, s);
          return response(200, { authenticated: true, csrf: s.csrf }, { "set-cookie": cookie(rotated) });
        }
        if (!path.startsWith("/api/")) throw new BoundaryError(404);
        const mapping = pilotMappings.find(m => m.path.test(path));
        if (!mapping) throw new BoundaryError(404);
        if (!(mapping.methods as readonly string[]).includes(method)) return response(405, undefined, { allow: mapping.methods.join(", ") });
        if ([...url.searchParams].some(([key, value]) => !queryKeys.has(key) || value.length > 256 || url.searchParams.getAll(key).length !== 1) || url.searchParams.size > 16) throw new BoundaryError(400);
        const upload = "upload" in mapping && mapping.upload;
        if (upload && !options.allowUploads) throw new BoundaryError(501);
        const contentType = request.headers.get("content-type") ?? "";
        if (upload && !contentType.startsWith("multipart/form-data; boundary=")) throw new BoundaryError(415);
        const body = unsafe ? await bounded(request.body, 6 * 1024 * 1024, deadline) : undefined;
        const headers = new Headers({ authorization: "Bearer " + auth.token, accept: upload ? "application/json" : "application/json, image/*, application/pdf" });
        if (upload) headers.set("content-type", contentType);
        deadline.throwIfAborted(); if (s.closed) throw new BoundaryError(401);
        const upstream = await fetcher(api + path + url.search, { method, headers, body: body as BodyInit | undefined, redirect: "manual", cache: "no-store", signal: deadline });
        if (upstream.status >= 300 && upstream.status < 400) { await upstream.body?.cancel(); throw new BoundaryError(502); }
        const output = new Headers();
        for (const key of ["content-type", "retry-after", "content-disposition"]) if (upstream.headers.has(key)) output.set(key, upstream.headers.get(key)!);
        const type = output.get("content-type") ?? "";
        if (type && !/^(application\/(json|problem\+json|pdf|octet-stream)|image\/(png|jpeg|webp))($|;)/i.test(type)) throw new BoundaryError(502);
        const bytes = await bounded(upstream.body, 8 * 1024 * 1024, deadline);
        if (type.includes("json") && bytes.length && containsCredentials(JSON.parse(new TextDecoder().decode(bytes)))) throw new BoundaryError(502);
        return response(upstream.status, method === "HEAD" || [204, 304].includes(upstream.status) ? undefined : bytes, output);
      };
      let abort: (() => void) | undefined;
      try {
        const work = run().finally(() => { if (acquired) { active--; acquired = false; } });
        return await Promise.race([work, new Promise<Response>((_, reject) => { abort = () => reject(new BoundaryError(503)); deadline.addEventListener("abort", abort, { once: true }); if (deadline.aborted) abort(); })]);
      } catch (error) {
        return response(error instanceof BoundaryError ? error.status : error instanceof SyntaxError ? 400 : 503,
          { error: "Pilot request unavailable" }, error instanceof BoundaryError && [429,503].includes(error.status) ? { "retry-after": "2" } : undefined);
      } finally { if (abort) deadline.removeEventListener("abort", abort); }
    },
  };
}
