import { NextResponse, type NextRequest } from "next/server";
import { createSupabaseRequestClient } from "@/lib/supabase/request";
import { handleAccountSecurity } from "@/lib/account-security-handler";

export async function POST(request: NextRequest) {
  try {
    const { supabase, getResponse } = createSupabaseRequestClient(request);
    const result = await handleAccountSecurity(request, supabase);
    const response = new NextResponse(result.body, { status: result.status, headers: result.headers });
    getResponse().cookies.getAll().forEach(cookie => response.cookies.set(cookie));
    console.info(JSON.stringify({ utc: new Date().toISOString(), service: "web", component: "account_security", severity: "INFO", status: result.status }));
    return response;
  } catch {
    console.warn(JSON.stringify({ utc: new Date().toISOString(), service: "web", component: "account_security", severity: "WARNING", status: 503 }));
    return NextResponse.json({ error: "Account security is temporarily unavailable. Retry after checking your current session." }, { status: 503, headers: { "Cache-Control": "private, no-store", "Referrer-Policy": "no-referrer" } });
  }
}
