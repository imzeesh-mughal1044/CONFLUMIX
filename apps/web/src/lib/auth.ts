import type { AuthSession } from "./auth-session";
import type { AuthChangeEvent, Session } from "@supabase/supabase-js";
import { ensureAuthProfile, ProfileSyncError, type AuthProfile } from "./auth-api";
import { DEFAULT_AUTH_REDIRECT, safeReturnPath } from "./routes";
import { getBrowserClient } from "./supabase/client";
import { supabaseConfigured } from "./supabase/config";
import { clearRememberMePreference, getRememberMePreference, setRememberMePreference } from "./supabase/session-persistence";
import { IdentityReadCoordinator } from "./identity-read-coordinator";
import { invalidateAccountMetadata } from "./account-metadata-reads";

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
const identityReads = new IdentityReadCoordinator();
let observingIdentity = false;
let observedUserId: string | null | undefined;

function dispatchAuthSessionEvent() {
  if (typeof window !== "undefined") window.dispatchEvent(new Event(authSessionEvent));
}

export function getAuthClient() {
  if (!supabaseConfigured) {
    throw new Error(
      "Authentication is not configured. Add NEXT_PUBLIC_SUPABASE_URL and NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY.",
    );
  }
  const client = getBrowserClient();
  if (typeof window !== "undefined" && !observingIdentity) {
    observingIdentity = true;
    client.auth.onAuthStateChange((event: AuthChangeEvent, session: Session | null) => {
      const id = session?.user.id ?? null;
      if ((observedUserId !== undefined && observedUserId !== id) || event === "SIGNED_OUT" || event === "USER_UPDATED") {
        identityReads.invalidate();
        invalidateAccountMetadata();
        activeSession = null;
        activeProfile = null;
      }
      observedUserId = id;
    });
  }
  return client;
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

  const client = getAuthClient();
  const load = async (): Promise<AuthSession | null> => {
    const { data, error } = await client.auth.getUser();
    if (error || !data.user?.email) return null;
    return { email: data.user.email, fullName: String(data.user.user_metadata?.full_name || data.user.email.split("@")[0]) };
  };
  // These helpers belong to browser consumers. Never share an in-flight
  // identity or its snapshots between server requests/users in a Node runtime.
  if (typeof window === "undefined") return load();
  return identityReads.run("verified-user", load, value => {
    activeSession = value;
    if (!value) activeProfile = null;
  });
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
    throw new AuthSignInError("Email or password is incorrect. Check your details and try again.", "invalid_credentials");
  }
  await readAuthSession();
  dispatchAuthSessionEvent();
}

export async function syncAuthProfile() {
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) {
    throw new Error("Your session ended before your profile could be synchronized. Sign in again.");
  }
  const session = data.session;

  try {
    const load = () => ensureAuthProfile(session.access_token);
    const profile = await (typeof window === "undefined" ? load() : identityReads.run(`profile:${session.user.id}`, load));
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
  const current = data.session;
  const load = () => ensureAuthProfile(current.access_token);
  activeProfile = await (typeof window === "undefined" ? load() : identityReads.run(`profile:${current.user.id}`, load));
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
  // The settings UI signs out this session. Do not revoke the owner's other
  // devices or approved acceptance sessions as a side effect of local logout.
  const { error } = await getAuthClient().auth.signOut({ scope: "local" });
  if (error) throw error;
  clearRememberMePreference();
  identityReads.invalidate();
  invalidateAccountMetadata();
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
