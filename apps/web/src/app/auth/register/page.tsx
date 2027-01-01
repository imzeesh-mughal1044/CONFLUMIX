"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { Suspense, useState, type FormEvent } from "react";
import { AuthHeader, AuthShell } from "@/components/auth/auth-shell";
import { AuthDivider, Field, GoogleButton, PasswordField, SubmitButton } from "@/components/auth/form-controls";
import { StatusPanel } from "@/components/auth/status-panel";
import { errorMessage, getAuthClient, safeReturnPath, signInWithGoogle, signOutAccount, syncAuthProfile } from "@/lib/auth";
import { DEFAULT_AUTH_REDIRECT } from "@/lib/routes";
import { PASSWORD_MIN_LENGTH, PASSWORD_REQUIREMENTS, validateEmail, validatePassword } from "@/lib/validation";
import { setRememberMePreference } from "@/lib/supabase/session-persistence";

function RegisterContent() {
  const router = useRouter();
  const params = useSearchParams();
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [failure, setFailure] = useState("");
  const [loading, setLoading] = useState(false);
  const [googleLoading, setGoogleLoading] = useState(false);
  const next = safeReturnPath(params.get("next"), DEFAULT_AUTH_REDIRECT);
  const nextQuery = next !== DEFAULT_AUTH_REDIRECT ? `?next=${encodeURIComponent(next)}` : "";
  const busy = loading || googleLoading;

  async function googleSignUp() {
    if (busy) return;
    setFailure("");
    setGoogleLoading(true);
    try {
      const result = await signInWithGoogle(next);
      if (result === "authenticated") {
        await syncAuthProfile();
        router.replace(next);
        router.refresh();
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
    const fullName = String(data.get("fullName") ?? "").trim();
    const email = String(data.get("email") ?? "").trim();
    const password = String(data.get("password") ?? "");
    const confirmPassword = String(data.get("confirmPassword") ?? "");
    const consent = data.get("consent") === "on";
    const nextErrors = {
      fullName: fullName ? "" : "Enter your full name.",
      email: validateEmail(email),
      password: validatePassword(password),
      confirmPassword: confirmPassword === password ? "" : "Passwords must match.",
      consent: consent ? "" : "Accept the terms and privacy notice to continue.",
    };
    setErrors(nextErrors);
    setFailure("");
    if (Object.values(nextErrors).some(Boolean)) return;

    setLoading(true);
    try {
      setRememberMePreference(false);
      const verifyPath = `/auth/verify-email?email=${encodeURIComponent(email)}`;
      const redirectTo = `${window.location.origin}/auth/callback?next=${encodeURIComponent(next)}`;
      const { data: result, error } = await getAuthClient().auth.signUp({
        email,
        password,
        options: {
          emailRedirectTo: redirectTo,
          data: {
            full_name: fullName,
            contact_number: String(data.get("phone") ?? "").trim() || null,
          },
        },
      });
      if (error) throw error;

      if (result.session) {
        await signOutAccount();
        const loginParams = new URLSearchParams({ registered: "1", email });
        if (next !== DEFAULT_AUTH_REDIRECT) loginParams.set("next", next);
        router.replace(`/auth/login?${loginParams.toString()}`);
      } else {
        router.replace(verifyPath);
      }
    } catch (error) {
      const message = errorMessage(error);
      setFailure(
        message.toLowerCase().includes("already")
          ? "An account may already use this email. Try signing in or reset your password."
          : message,
      );
    } finally {
      setLoading(false);
    }
  }

  return (
    <AuthShell brandTitle="Your next exchange starts here." brandCopy="One account. Four ways to exchange value.">
      <AuthHeader title="Create your account" description="Join the CONFLUMIX community." />

      {failure && <StatusPanel tone="error">{failure}</StatusPanel>}

      <div className="action-stack">
        <GoogleButton loading={googleLoading} disabled={loading} onClick={googleSignUp}>
          Sign up with Google
        </GoogleButton>
      </div>

      <AuthDivider label="or register with email" />

      <form onSubmit={submit} noValidate>
        <div className="field-grid">
          <Field
            label="Full name"
            name="fullName"
            autoComplete="name"
            placeholder="Your full name"
            error={errors.fullName}
            disabled={busy}
          />
          <Field
            label="Contact number"
            name="phone"
            type="tel"
            autoComplete="tel"
            placeholder="Optional"
            disabled={busy}
          />
        </div>

        <Field
          label="Email address"
          name="email"
          type="email"
          autoComplete="email"
          placeholder="you@example.com"
          error={errors.email}
          disabled={busy}
        />

        <div className="field-grid">
          <PasswordField
            label="Password"
            name="password"
            autoComplete="new-password"
            placeholder={`At least ${PASSWORD_MIN_LENGTH} characters`}
            minLength={PASSWORD_MIN_LENGTH}
            hint={PASSWORD_REQUIREMENTS}
            error={errors.password}
            disabled={busy}
          />
          <PasswordField
            label="Confirm password"
            name="confirmPassword"
            autoComplete="new-password"
            placeholder="Repeat password"
            error={errors.confirmPassword}
            disabled={busy}
          />
        </div>

        <label className={`checkbox consent ${errors.consent ? "checkbox--error" : ""}`}>
          <input type="checkbox" name="consent" disabled={busy} />
          <span>
            I agree to the <Link href="/terms">terms</Link> and <Link href="/privacy">privacy notice</Link>.
          </span>
        </label>
        {errors.consent && <p className="standalone-error">{errors.consent}</p>}

        <SubmitButton loading={loading} disabled={googleLoading}>Create account</SubmitButton>
      </form>

      <p className="auth-switch">
        Already have an account? <Link href={`/auth/login${nextQuery}`}>Sign in</Link>
      </p>
    </AuthShell>
  );
}

export default function RegisterPage() {
  return (
    <Suspense
      fallback={
        <AuthShell brandTitle="Your next exchange starts here." brandCopy="One account. Four ways to exchange value.">
          <AuthHeader title="Create your account" description="Loading registration…" />
        </AuthShell>
      }
    >
      <RegisterContent />
    </Suspense>
  );
}
