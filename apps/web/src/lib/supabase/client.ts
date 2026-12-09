import { createBrowserClient } from "@supabase/ssr";
import { requireSupabaseConfig } from "./config";
import { browserCookies, setBrowserAuthCookies } from "./session-persistence";

let client: ReturnType<typeof createBrowserClient> | null = null;

export function getBrowserClient() {
  const { url, key } = requireSupabaseConfig();
  if (!client) {
    client = createBrowserClient(url, key, {
      cookies: { getAll: browserCookies, setAll: setBrowserAuthCookies },
      auth: {
        persistSession: true,
        autoRefreshToken: true,
        detectSessionInUrl: false,
        flowType: "pkce",
      },
    });
  }
  return client;
}
