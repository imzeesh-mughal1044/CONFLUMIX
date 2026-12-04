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
  const { data } = await supabase.auth.getUser();
  const response = getResponse();

  if (!data.user && requiresSession(pathname)) {
    const login = new URL("/auth/login", request.url);
    login.searchParams.set("next", next);
    return NextResponse.redirect(login);
  }

  return response;
}

export const config = {
  matcher: [
    "/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp|ico|woff|woff2|ttf|map)$).*)",
  ],
};
