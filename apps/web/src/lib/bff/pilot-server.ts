import "server-only";
import { createClient } from "@supabase/supabase-js";
import { createBffPilot } from "./pilot-boundary";
import { assertPublicSupabaseKey } from "../public-supabase-key";

// Deliberately one bounded process-local laboratory. Restart loses only pilot
// state. NOT a durable/serverless/multi-instance production session deployment.
let pilot: ReturnType<typeof createBffPilot> | undefined;
export async function handlePilot(request: Request) {
  if (process.env.BFF_PILOT_ENABLED !== "true") return new Response(null, { status: 404, headers: { "cache-control": "private, no-store" } });
  try {
    if (!pilot) {
      const origin = process.env.BFF_PILOT_ORIGIN;
      const apiOrigin = process.env.NEXT_PUBLIC_API_BASE_URL;
      const providerOrigin = process.env.NEXT_PUBLIC_SUPABASE_URL;
      const key = process.env.NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY;
      if (!origin || !apiOrigin || !providerOrigin || !key || process.env.VERCEL === "1") throw new Error("Isolated configuration required");
      assertPublicSupabaseKey(key);
      pilot = createBffPilot({ enabled: true, origin, apiOrigin, providerOrigin, production: process.env.NODE_ENV === "production",
        createProvider: () => {
          const storage = new Map<string, string>();
          return createClient(providerOrigin, key, { global: { fetch: (input, init) => fetch(input, { ...init,
            redirect: "error", signal: AbortSignal.any([...(init?.signal ? [init.signal] : []), AbortSignal.timeout(15000)]) }) },
            auth: { flowType: "pkce", detectSessionInUrl: false, autoRefreshToken: false, persistSession: true,
              storage: { getItem: k => storage.get(k) ?? null, setItem: (k, v) => { storage.set(k, v); }, removeItem: k => { storage.delete(k); } } } });
        },
        // Genuine registration/recovery/factor/upload mutations remain disabled.
        allowIdentityMutations: false, allowUploads: false,
      });
    }
    // Next may expose an internal localhost request.url behind its listener.
    // Bind routing to configured public origin only AFTER exact Host validation;
    // never derive authority from Forwarded/X-Forwarded-* or an arbitrary URL.
    const canonical = new URL(process.env.BFF_PILOT_ORIGIN!);
    if (request.headers.get("host") !== canonical.host)
      return new Response(null, { status: 403, headers: { "cache-control": "private, no-store" } });
    const incoming = new URL(request.url);
    return await pilot.handle(new Request(new URL(incoming.pathname + incoming.search, canonical), request));
  } catch {
    return Response.json({ error: "Pilot unavailable" }, { status: 503, headers: { "cache-control": "private, no-store", "retry-after": "2" } });
  }
}
