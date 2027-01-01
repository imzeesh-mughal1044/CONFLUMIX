import { NextResponse, type NextRequest } from "next/server";
import { ensureAuthProfile, ProfileSyncError } from "@/lib/auth-api";
import { DEFAULT_AUTH_REDIRECT, safeReturnPath } from "@/lib/routes";
import { supabaseConfigured } from "@/lib/supabase/config";
import { createSupabaseRequestClient } from "@/lib/supabase/request";
import { REMEMBER_ME_COOKIE } from "@/lib/supabase/session-persistence";

const PROFILE_SYNC_RETRY_DELAYS_MS = [250, 750];

function wait(ms: number) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

function logCallbackError(stage: string, error: unknown) {
  // Provider/query error text can contain user-controlled or sensitive values.
  const candidate = error && typeof error === "object" && "code" in error ? String(error.code) : "callback_failure";
  const category = /^[a-z_]{1,64}$/.test(candidate) ? candidate : "callback_failure";
  console.error(JSON.stringify({ utc: new Date().toISOString(), service: "web", component: "auth_callback", severity: "ERROR", stage, category }));
}

export async function GET(request: NextRequest) {
  const { searchParams, origin } = new URL(request.url);
  const code = searchParams.get("code");
  const error = searchParams.get("error");
  const errorCode = searchParams.get("error_code");
  const next = safeReturnPath(searchParams.get("next"), DEFAULT_AUTH_REDIRECT);
  let getSupabaseResponse: (() => NextResponse) | null = null;

  const redirect = (target: string | URL) => {
    const response = NextResponse.redirect(
      typeof target === "string" ? new URL(target, origin) : target,
    );
    const supabaseResponse = getSupabaseResponse?.();
    if (supabaseResponse) {
      supabaseResponse.cookies.getAll().forEach((cookie) => response.cookies.set(cookie));
      for (const header of ["cache-control", "expires", "pragma"]) {
        const value = supabaseResponse.headers.get(header);
        if (value) response.headers.set(header, value);
      }
    }
    response.headers.set("Cache-Control", "private, no-store");
    return response;
  };

  const redirectToLogin = (codeValue: string, clearPreference = false) => {
    const url = new URL("/auth/login", origin);
    url.searchParams.set("error", codeValue);
    url.searchParams.set("next", next);
    const response = redirect(url);
    if (clearPreference) {
      response.cookies.set(REMEMBER_ME_COOKIE, "", { path: "/", maxAge: 0 });
    }
    return response;
  };

  if (error || errorCode) {
    logCallbackError("oauth_provider_error", `${errorCode ?? ""} ${error ?? ""}`.trim());
    return redirectToLogin("callback", true);
  }

  if (!code) {
    return redirectToLogin("callback", true);
  }

  if (!supabaseConfigured) {
    const required = new URL("/auth/required", origin);
    required.searchParams.set("next", next);
    return redirect(required);
  }

  const { supabase, getResponse } = createSupabaseRequestClient(request);
  getSupabaseResponse = getResponse;
  const { data: exchangeData, error: exchangeError } =
    await supabase.auth.exchangeCodeForSession(code);

  if (exchangeError) {
    logCallbackError("code_exchange", exchangeError);
    return redirectToLogin("callback", true);
  }

  const accessToken = exchangeData.session?.access_token;
  const sessionToken =
    accessToken ??
    (await supabase.auth.getSession().then(({ data }) => data.session?.access_token ?? null));

  if (!sessionToken) {
    logCallbackError("session_missing", "No access token after code exchange");
    return redirectToLogin("profile_sync", true);
  }

  for (let attempt = 0; attempt <= PROFILE_SYNC_RETRY_DELAYS_MS.length; attempt += 1) {
    try {
      await ensureAuthProfile(sessionToken);
      return redirect(next);
    } catch (syncError) {
      const transient =
        syncError instanceof ProfileSyncError ? syncError.transient : true;
      const hasRetry = attempt < PROFILE_SYNC_RETRY_DELAYS_MS.length;
      logCallbackError(`profile_sync_attempt_${attempt + 1}`, syncError);

      if (transient && hasRetry) {
        await wait(PROFILE_SYNC_RETRY_DELAYS_MS[attempt]);
        continue;
      }

      if (syncError instanceof ProfileSyncError && syncError.code === "config") {
        return redirectToLogin("profile_sync_config");
      }
      if (syncError instanceof ProfileSyncError && syncError.code === "unauthorized") {
        return redirectToLogin("profile_sync_session");
      }
      return redirectToLogin(transient ? "profile_sync_unavailable" : "profile_sync");
    }
  }

  return redirectToLogin("profile_sync");
}
