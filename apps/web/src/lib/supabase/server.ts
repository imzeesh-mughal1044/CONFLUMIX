import { createServerClient } from "@supabase/ssr";
import { cookies } from "next/headers";
import { requireSupabaseConfig } from "./config";
import { REMEMBER_ME_COOKIE, REMEMBER_ME_COOKIE_OPTIONS, rememberMeEnabled, sessionCookieOptions } from "./session-persistence";

export async function createSupabaseServerClient() {
  const cookieStore = await cookies();
  const { url, key } = requireSupabaseConfig();
  const remember = rememberMeEnabled(cookieStore.get(REMEMBER_ME_COOKIE)?.value);

  return createServerClient(url, key, {
    cookies: {
      getAll() {
        return cookieStore.getAll();
      },
      setAll(cookiesToSet) {
        try {
          if (remember && cookiesToSet.some((cookie) => cookie.value && !cookie.name.includes("-code-verifier"))) {
            cookieStore.set(REMEMBER_ME_COOKIE, "yes", REMEMBER_ME_COOKIE_OPTIONS);
          }
          cookiesToSet.forEach((cookie) => cookieStore.set(cookie.name, cookie.value, sessionCookieOptions(cookie, remember)));
        } catch {}
      },
    },
  });
}
