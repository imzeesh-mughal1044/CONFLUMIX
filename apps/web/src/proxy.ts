import { NextResponse, type NextRequest } from "next/server";
import { safeReturnPath } from "@/lib/routes";
import { supabaseConfigured } from "@/lib/supabase/config";
import { createSupabaseRequestClient } from "@/lib/supabase/request";
import { nonceScriptPolicy } from "@/lib/security-headers";

const protectedPrefixes = [
  "/dashboard",
  "/account",
  "/admin",
  "/become-a-seller",
  "/new-products/sell",
  "/reuse/sell",
  "/reuse/offers",
  "/reuse/handover",
];
const protectedExact = new Set(["/tasks/new", "/donations/needs/new", "/donations/new"]);

function requiresSession(pathname: string) {
  if (protectedExact.has(pathname)) return true;
  if (protectedPrefixes.some((prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`))) return true;
  return (
    /^\/tasks\/[^/]+\/(propose|edit)\/?$/.test(pathname) ||
    /^\/donations\/[^/]+\/edit\/?$/.test(pathname) ||
    /^\/donations\/resources\/[^/]+\/claim\/?$/.test(pathname)
  );
}

export async function proxy(request: NextRequest) {
  const { pathname, search } = request.nextUrl;
  const next = safeReturnPath(`${pathname}${search}`, "/");
  const forwardedHeaders = new Headers(request.headers);
  // Replace caller-supplied nonce/CSP headers; never trust them as authority.
  forwardedHeaders.delete("x-nonce");
  forwardedHeaders.delete("content-security-policy");
  let policy: string | undefined;
  if (process.env.NODE_ENV === "production") {
    const nonce = Buffer.from(crypto.getRandomValues(new Uint8Array(16))).toString("base64");
    policy = nonceScriptPolicy(nonce, process.env.NEXT_PUBLIC_API_BASE_URL, process.env.NEXT_PUBLIC_SUPABASE_URL);
    forwardedHeaders.set("x-nonce", nonce);
    forwardedHeaders.set("Content-Security-Policy", policy);
  }
  const protect = (response: NextResponse) => {
    if (policy) {
      response.headers.set("Content-Security-Policy", policy);
      response.headers.delete("Content-Security-Policy-Report-Only");
      // Nonce-bearing HTML must not be replayed by a shared intermediary.
      response.headers.set("Cache-Control", "private, no-store");
    }
    return response;
  };

  // Laboratory-only fixed rewrite: ASP.NET verifies bearer identity/ownership.
  // The default-off BFF owns its separate cookies/identity. Never refresh the
  // legacy browser session or make a duplicate getUser call on pilot requests.
  if (pathname.startsWith("/api/bff-pilot/")) {
    const response = NextResponse.next({ request: { headers: forwardedHeaders } });
    response.headers.set("Cache-Control", "private, no-store");
    return protect(response);
  }
  // Do not add a second provider round trip to every request on this transport.
  // Cookie-authenticated Next routes (including /auth/security) never use it.
  if (process.env.CONFLUMIX_VERIFY_BUILD === "1" && process.env.CONFLUMIX_VERIFY_API_PROXY === "1" && process.env.VERCEL !== "1" && pathname.startsWith("/api/"))
    return protect(NextResponse.next({ request: { headers: forwardedHeaders } }));

  if (!supabaseConfigured) {
    if (!requiresSession(pathname)) return protect(NextResponse.next({request:{headers:forwardedHeaders}}));
    const required = new URL("/auth/required", request.url);
    required.searchParams.set("next", next);
    return protect(NextResponse.redirect(required));
  }

  const { supabase, getResponse } = createSupabaseRequestClient(request, forwardedHeaders);
  const { data, error } = await supabase.auth.getUser();
  if (process.env.NODE_ENV === "development" && (requiresSession(pathname) || pathname === "/auth/login")) {
    console.info("[auth-session]", { category: pathname === "/auth/login" ? "login-page" : "protected-page", hasAuthCookie: request.cookies.getAll().some((cookie) => /^sb-.*-auth-token(?:\.\d+)?$/.test(cookie.name)), authenticated: Boolean(data.user), errorCode: error?.code ?? null, errorName: error?.name ?? null, errorStatus: error?.status ?? null });
  }
  const response = getResponse();
  if (requiresSession(pathname) || pathname.startsWith("/auth/")) {
    response.headers.set("Cache-Control", "private, no-store");
    response.headers.set("Referrer-Policy", "no-referrer");
  }

  // An unreachable identity service does not establish that the user signed out.
  // Keep protection in place, but avoid sending an existing session into a login loop.
  if (requiresSession(pathname) && error &&
      (error.name === "AuthRetryableFetchError" || (error.status ?? 0) >= 500)) {
    return protect(new NextResponse("We could not verify your session because the sign-in service is temporarily unavailable. Please refresh this page shortly.", {
      status: 503,
      headers: { "Cache-Control": "private, no-store", "Retry-After": "5", "Content-Type": "text/plain; charset=utf-8" },
    }));
  }

  if (!data.user && requiresSession(pathname)) {
    const login = new URL("/auth/login", request.url);
    login.searchParams.set("next", next);
    const redirect = NextResponse.redirect(login);
    response.cookies.getAll().forEach((cookie) => redirect.cookies.set(cookie));
    redirect.headers.set("Cache-Control", "private, no-store");
    return protect(redirect);
  }

  return protect(response);
}

export const config = {
  matcher: [
    "/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp|ico|woff|woff2|ttf|map)$).*)",
  ],
};
