"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { Suspense, useState, type FormEvent } from "react";
import { AuthHeader, AuthShell } from "@/components/auth/auth-shell";
import { AuthDivider, Field, GoogleButton, PasswordField, SubmitButton } from "@/components/auth/form-controls";
import { StatusPanel } from "@/components/auth/status-panel";
import { AuthSignInError, errorMessage, safeReturnPath, signInAccount, signInWithGoogle, syncAuthProfile } from "@/lib/auth";
import { DEFAULT_AUTH_REDIRECT } from "@/lib/routes";
import { validateEmail } from "@/lib/validation";

function callbackErrorMessage(code: string | null): { tone: "error" | "warning"; title?: string; message: string } | null {
  switch (code) {
    case "callback":
      return { tone: "error", message: "We couldn't complete Google sign-in. Please try again." };
    case "profile_sync":
      return {
        tone: "warning",
        title: "Account sync incomplete",
        message: "Your sign-in completed, but we could not finish setting up your CONFLUMIX profile. Please try again.",
      };
    case "profile_sync_unavailable":
      return {
        tone: "warning",
        title: "Profile service unavailable",
        message: "Your account was signed in, but the profile service is temporarily unavailable. Please try again in a moment.",
      };
    case "profile_sync_config":
      return {
        tone: "error",
        title: "Profile database not configured",
        message: "Sign-in succeeded, but this environment has no application database connection. Contact the project administrator.",
      };
    case "profile_sync_session":
      return {
        tone: "error",
        title: "Session verification failed",
        message: "Your sign-in session could not be verified by the profile service. Please sign in again.",
      };
    default:
      return code
        ? { tone: "error", message: "Google sign-in was not completed. Try again or use your email and password." }
        : null;
  }
}

function LoginContent() {
  const router = useRouter();
  async function diagnostic(stage: string) {
    if (process.env.NODE_ENV === "development") await fetch(`/auth/diagnostics?stage=${encodeURIComponent(stage)}`, { method: "POST" }).catch(() => undefined);
  }
  const params = useSearchParams();
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [failure, setFailure] = useState("");
  const [verificationEmail, setVerificationEmail] = useState("");
  const [loading, setLoading] = useState(false);
  const [googleLoading, setGoogleLoading] = useState(false);
  const [remember, setRemember] = useState(false);
  const next = safeReturnPath(params.get("next"), DEFAULT_AUTH_REDIRECT);
  const nextQuery = next !== DEFAULT_AUTH_REDIRECT ? `?next=${encodeURIComponent(next)}` : "";
  const callbackError = callbackErrorMessage(params.get("error"));
  const busy = loading || googleLoading;

  async function googleSignIn() {
    if (busy) return;
    setFailure("");
    setGoogleLoading(true);
    try {
      const result = await signInWithGoogle(next, remember);
      if (result === "authenticated") {
        await syncAuthProfile();
        window.location.replace(next);
      }
    } catch (error) {
      setFailure(errorMessage(error));
      setGoogleLoading(false);
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const email = String(data.get("email") ?? "").trim();
    const password = String(data.get("password") ?? "");
    const nextErrors = {
      email: validateEmail(email),
      password: password ? "" : "Enter your password.",
    };
    setErrors(nextErrors);
    setFailure("");
    setVerificationEmail("");
    if (Object.values(nextErrors).some(Boolean)) return;

    setLoading(true);
    try {
      await signInAccount(email, password, remember);
      await syncAuthProfile();
      router.replace(next);
      router.refresh();
    } catch (error) {
      setFailure(errorMessage(error));
      if (error instanceof AuthSignInError && error.code === "email_not_confirmed") setVerificationEmail(email);
    } finally {
      setLoading(false);
    }
  }

  return (
    <AuthShell brandTitle="Welcome back." brandCopy="Your local exchange network is waiting.">
      <AuthHeader title="Sign in" description="Continue to your CONFLUMIX account." />

      {params.get("registered") === "1" && (
        <StatusPanel title="Account created">
          Your account is ready. Sign in with the email and password you registered.
        </StatusPanel>
      )}

      {callbackError && (
        <StatusPanel tone={callbackError.tone} title={callbackError.title}>
          {callbackError.message}
        </StatusPanel>
      )}

      {failure && <StatusPanel tone="error">{failure}{verificationEmail && <><br /><Link href={`/auth/verify-email?email=${encodeURIComponent(verificationEmail)}`}>Open email verification</Link></>}</StatusPanel>}

      <div className="action-stack">
        <GoogleButton loading={googleLoading} disabled={loading} onClick={googleSignIn} />
      </div>

      <AuthDivider label="or continue with email" />

      <form onSubmit={submit} noValidate>
        <Field
          label="Email address"
          name="email"
          type="email"
          autoComplete="email"
          defaultValue={params.get("email") ?? undefined}
          placeholder="you@example.com"
          error={errors.email}
          disabled={busy}
        />
        <PasswordField
          label="Password"
          name="password"
          autoComplete="current-password"
          placeholder="Enter your password"
          error={errors.password}
          disabled={busy}
        />
        <div className="form-row">
          <label className="checkbox"><input type="checkbox" checked={remember} onChange={(event) => setRemember(event.target.checked)} disabled={busy} />Remember me</label>
          <Link href={`/auth/forgot-password${nextQuery}`}>Forgot password?</Link>
        </div>
        <SubmitButton loading={loading} disabled={googleLoading}>Sign in</SubmitButton>
      </form>

      <p className="auth-switch">
        New to CONFLUMIX? <Link href={`/auth/register${nextQuery}`}>Create an account</Link>
      </p>
    </AuthShell>
  );
}

export default function LoginPage() {
  return (
    <Suspense
      fallback={
        <AuthShell brandTitle="Welcome back." brandCopy="Your local exchange network is waiting.">
          <AuthHeader title="Sign in" description="Loading your account access…" />
        </AuthShell>
      }
    >
      <LoginContent />
    </Suspense>
  );
}
