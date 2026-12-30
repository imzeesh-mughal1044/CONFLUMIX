import { NextResponse, type NextRequest } from "next/server";
import { createSupabaseRequestClient } from "@/lib/supabase/request";
import { handleAccountSecurity } from "@/lib/account-security-handler";

export async function POST(request: NextRequest) {
  try {
    const { supabase, getResponse } = createSupabaseRequestClient(request);
    const result = await handleAccountSecurity(request, supabase);
    const response = new NextResponse(result.body, { status: result.status, headers: result.headers });
    getResponse().cookies.getAll().forEach(cookie => response.cookies.set(cookie));
    console.info("[security-action]", { status: result.status, utc: new Date().toISOString() });
    return response;
  } catch {
    console.warn("[security-action]", { status: 503, utc: new Date().toISOString() });
    return NextResponse.json({ error: "Account security is temporarily unavailable. Retry after checking your current session." }, { status: 503, headers: { "Cache-Control": "private, no-store", "Referrer-Policy": "no-referrer" } });
  }
}
