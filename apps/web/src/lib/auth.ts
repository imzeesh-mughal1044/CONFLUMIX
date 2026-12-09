import type { AuthSession } from "./auth-session";
import { ensureAuthProfile, ProfileSyncError, type AuthProfile } from "./auth-api";
import { DEFAULT_AUTH_REDIRECT, safeReturnPath } from "./routes";
import { getBrowserClient } from "./supabase/client";
import { supabaseConfigured } from "./supabase/config";
import { clearRememberMePreference, getRememberMePreference, setRememberMePreference } from "./supabase/session-persistence";

export type { AuthSession } from "./auth-session";
export { safeReturnPath };

export const authConfigured = supabaseConfigured;
export const authSessionEvent = "conflumix-auth-session";

export class AuthSignInError extends Error {
  constructor(message: string, readonly code: "email_not_confirmed" | "invalid_credentials" | "rate_limited" | "network") {
    super(message);
    this.name = "AuthSignInError";
  }
}

let activeSession: AuthSession | null = null;
let activeProfile: AuthProfile | null = null;

function dispatchAuthSessionEvent() {
  if (typeof window !== "undefined") window.dispatchEvent(new Event(authSessionEvent));
}

export function getAuthClient() {
  if (!supabaseConfigured) {
    throw new Error(
      "Authentication is not configured. Add NEXT_PUBLIC_SUPABASE_URL and NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY.",
    );
  }
  return getBrowserClient();
}

export function getActiveAuthSession() {
  return activeSession;
}

export async function readAuthSession(): Promise<AuthSession | null> {
  if (!supabaseConfigured) {
    activeSession = null;
    activeProfile = null;
    return null;
  }

  const { data, error } = await getAuthClient().auth.getUser();
  if (error || !data.user?.email) {
    activeSession = null;
    activeProfile = null;
    return null;
  }

  activeSession = {
    email: data.user.email,
    fullName: String(data.user.user_metadata?.full_name || data.user.email.split("@")[0]),
  };
  return activeSession;
}

export async function signInAccount(email: string, password: string, remember = false) {
  const previousPreference = getRememberMePreference();
  setRememberMePreference(remember);
  try {
    const { error } = await getAuthClient().auth.signInWithPassword({ email, password });
    if (error) throw error;
  } catch (error) {
    setRememberMePreference(previousPreference);
    const code = error && typeof error === "object" && "code" in error ? String(error.code) : "";
    if (code === "email_not_confirmed") {
      throw new AuthSignInError("Confirm your email address before signing in. Check your inbox for the verification link.", "email_not_confirmed");
    }
    if (code === "over_request_rate_limit" || code === "over_email_send_rate_limit") {
      throw new AuthSignInError("Too many sign-in attempts. Wait a few minutes and try again.", "rate_limited");
    }
    if (error instanceof Error && error.name === "AuthRetryableFetchError") {
      throw new AuthSignInError("The authentication service could not be reached. Check your connection and try again.", "network");
    }
    throw new AuthSignInError("We couldn't sign you in with those details. Check them and try again.", "invalid_credentials");
  }
  await readAuthSession();
  dispatchAuthSessionEvent();
}

export async function syncAuthProfile() {
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) {
    throw new Error("Your session ended before your profile could be synchronized. Sign in again.");
  }

  try {
    const profile = await ensureAuthProfile(data.session.access_token);
    activeProfile = profile;
    activeSession = {
      email: profile.email,
      fullName: profile.fullName || profile.displayName || profile.email.split("@")[0],
    };
    dispatchAuthSessionEvent();
    return profile;
  } catch (error) {
    if (error instanceof ProfileSyncError) {
      if (error.code === "config") {
        throw new Error(
          "Account synchronization is not configured on this environment. Contact the project administrator.",
        );
      }
      if (error.code === "unauthorized") {
        throw new Error("Your sign-in session could not be verified. Please sign in again.");
      }
      if (error.transient) {
        throw new Error(
          "Your account was signed in, but the CONFLUMIX profile service is temporarily unavailable. Please try again.",
        );
      }
    }
    throw error;
  }
}

export function getActiveAuthProfile() {
  return activeProfile;
}

export async function readAuthProfile(): Promise<AuthProfile | null> {
  const session = await readAuthSession();
  if (!session) return null;
  if (activeProfile?.email.toLowerCase() === session.email.toLowerCase()) return activeProfile;

  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) return null;
  activeProfile = await ensureAuthProfile(data.session.access_token);
  return activeProfile;
}

export async function signInWithGoogle(next = DEFAULT_AUTH_REDIRECT, remember = false) {
  const client = getAuthClient();
  const { data: existing, error: sessionError } = await client.auth.getSession();
  if (!sessionError && existing.session?.access_token) {
    return "authenticated" as const;
  }

  const previousPreference = getRememberMePreference();
  setRememberMePreference(remember);
  const redirectTo = `${window.location.origin}/auth/callback?next=${encodeURIComponent(safeReturnPath(next))}`;
  try {
    const { error } = await client.auth.signInWithOAuth({
      provider: "google",
      options: {
        redirectTo,
        queryParams: {
          prompt: "select_account",
        },
      },
    });
    if (error) throw error;
  } catch {
    setRememberMePreference(previousPreference);
    throw new Error("We couldn't open Google sign-in. Try again.");
  }
  return "redirecting" as const;
}

export async function signOutAccount() {
  const { error } = await getAuthClient().auth.signOut();
  if (error) throw error;
  clearRememberMePreference();
  activeSession = null;
  activeProfile = null;
  dispatchAuthSessionEvent();
}

export function maskEmail(email: string) {
  const [local, domain] = email.split("@");
  if (!local || !domain) return "your email address";
  const visible = local.slice(0, Math.min(2, local.length));
  return `${visible}${"•".repeat(Math.max(3, local.length - visible.length))}@${domain}`;
}

export function errorMessage(error: unknown) {
  return error instanceof Error ? error.message : "Something went wrong. Please try again.";
}
