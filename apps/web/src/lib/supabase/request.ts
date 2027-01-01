import { createServerClient } from "@supabase/ssr";
import { NextResponse, type NextRequest } from "next/server";
import { requireSupabaseConfig } from "./config";
import { REMEMBER_ME_COOKIE, REMEMBER_ME_COOKIE_OPTIONS, rememberMeEnabled, sessionCookieOptions } from "./session-persistence";

export function createSupabaseRequestClient(request: NextRequest, forwardedHeaders?: Headers) {
  const { url, key } = requireSupabaseConfig();
  const remember = rememberMeEnabled(request.cookies.get(REMEMBER_ME_COOKIE)?.value);
  function nextResponse() {
    if (!forwardedHeaders) return NextResponse.next({ request });
    // Cookie refresh and CSP forwarding must survive every response rebuild.
    const cookie = request.headers.get("cookie");
    if (cookie) forwardedHeaders.set("cookie", cookie); else forwardedHeaders.delete("cookie");
    return NextResponse.next({ request: { headers: forwardedHeaders } });
  }
  let response = nextResponse();

  const supabase = createServerClient(url, key, {
    cookies: {
      getAll() {
        return request.cookies.getAll();
      },
      setAll(cookiesToSet, headers) {
        cookiesToSet.forEach(({ name, value }) => request.cookies.set(name, value));
        response = nextResponse();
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
