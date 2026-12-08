import { createServerClient } from "@supabase/ssr";
import { NextResponse, type NextRequest } from "next/server";
import { requireSupabaseConfig } from "./config";
import { REMEMBER_ME_COOKIE, REMEMBER_ME_COOKIE_OPTIONS, rememberMeEnabled, sessionCookieOptions } from "./session-persistence";

export function createSupabaseRequestClient(request: NextRequest) {
  const { url, key } = requireSupabaseConfig();
  const remember = rememberMeEnabled(request.cookies.get(REMEMBER_ME_COOKIE)?.value);
  let response = NextResponse.next({ request });

  const supabase = createServerClient(url, key, {
    cookies: {
      getAll() {
        return request.cookies.getAll();
      },
      setAll(cookiesToSet, headers) {
        cookiesToSet.forEach(({ name, value }) => request.cookies.set(name, value));
        response = NextResponse.next({ request });
        if (remember && cookiesToSet.some((cookie) => cookie.value && !cookie.name.includes("-code-verifier"))) {
          response.cookies.set(REMEMBER_ME_COOKIE, "yes", {
            ...REMEMBER_ME_COOKIE_OPTIONS,
            secure: request.nextUrl.protocol === "https:",
          });
        }
        cookiesToSet.forEach((cookie) => response.cookies.set(cookie.name, cookie.value, {
          ...sessionCookieOptions(cookie, remember),
          secure: cookie.options.secure ?? request.nextUrl.protocol === "https:",
        }));
        Object.entries(headers).forEach(([header, value]) => response.headers.set(header, value));
      },
    },
  });

  return { supabase, getResponse: () => response };
}
