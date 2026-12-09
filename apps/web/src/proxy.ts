import { NextResponse, type NextRequest } from "next/server";
import { safeReturnPath } from "@/lib/routes";
import { supabaseConfigured } from "@/lib/supabase/config";
import { createSupabaseRequestClient } from "@/lib/supabase/request";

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

  if (!supabaseConfigured) {
    if (!requiresSession(pathname)) return NextResponse.next();
    const required = new URL("/auth/required", request.url);
    required.searchParams.set("next", next);
    return NextResponse.redirect(required);
  }

  const { supabase, getResponse } = createSupabaseRequestClient(request);
  const { data, error } = await supabase.auth.getUser();
  if (process.env.NODE_ENV === "development" && (requiresSession(pathname) || pathname === "/auth/login")) {
    console.info("[auth-session]", { path: pathname, host: request.nextUrl.host, hasAuthCookie: request.cookies.getAll().some((cookie) => /^sb-.*-auth-token(?:\.\d+)?$/.test(cookie.name)), authenticated: Boolean(data.user), errorCode: error?.code ?? null, errorName: error?.name ?? null, errorStatus: error?.status ?? null });
  }
  const response = getResponse();

  // An unreachable identity service does not establish that the user signed out.
  // Keep protection in place, but avoid sending an existing session into a login loop.
  if (requiresSession(pathname) && error &&
      (error.name === "AuthRetryableFetchError" || (error.status ?? 0) >= 500)) {
    return new NextResponse("We could not verify your session because the sign-in service is temporarily unavailable. Please refresh this page shortly.", {
      status: 503,
      headers: { "Cache-Control": "private, no-store", "Retry-After": "5", "Content-Type": "text/plain; charset=utf-8" },
    });
  }

  if (!data.user && requiresSession(pathname)) {
    const login = new URL("/auth/login", request.url);
    login.searchParams.set("next", next);
    const redirect = NextResponse.redirect(login);
    response.cookies.getAll().forEach((cookie) => redirect.cookies.set(cookie));
    redirect.headers.set("Cache-Control", "private, no-store");
    return redirect;
  }

  return response;
}

export const config = {
  matcher: [
    "/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp|ico|woff|woff2|ttf|map)$).*)",
  ],
};
