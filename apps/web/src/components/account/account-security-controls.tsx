"use client";

import Image from "next/image";
import { useCallback, useEffect, useState, type FormEvent } from "react";
import { getAuthClient } from "@/lib/auth";
import { accountSecurityAction, type AccountFactor, type AuthenticatorEnrollment } from "@/services/account-security";
import { PasswordField } from "@/components/auth/form-controls";
import { validatePassword } from "@/lib/validation";
import "./account-security-controls.css";

export function AccountSecurityControls() {
  const [open, setOpen] = useState(false);
  return <details className="account-security-disclosure" onToggle={event => setOpen(event.currentTarget.open)}><summary>Authenticator and password security</summary>{open && <SecurityWorkspace/>}</details>;
}

function SecurityWorkspace() {
  const [factors, setFactors] = useState<AccountFactor[]>([]);
  const [level, setLevel] = useState("Checking your session");
  const [enrollment, setEnrollment] = useState<AuthenticatorEnrollment | null>(null);
  const [selected, setSelected] = useState("");
  const [removing, setRemoving] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [passwordErrors, setPasswordErrors] = useState({ newPassword: "", confirmPassword: "" });
  const refresh = useCallback(async () => {
    const auth = getAuthClient().auth;
    const [factorResult, assurance] = await Promise.all([auth.mfa.listFactors(), auth.mfa.getAuthenticatorAssuranceLevel()]);
    if (factorResult.error || assurance.error) throw new Error("Authenticator information is unavailable. Retry before making a security change.");
    setFactors(factorResult.data.all);
    setLevel(assurance.data.currentLevel === "aal2" ? "Authenticator verified for this session" : "Password or provider sign-in session");
  }, []);
  useEffect(() => {
    let active = true;
    const timer = window.setTimeout(() => { void refresh().catch(() => { if (active) setError("Authenticator information is unavailable. Try loading it again."); }); }, 0);
    return () => { active = false; window.clearTimeout(timer); };
  }, [refresh]);

  async function run(operation: () => Promise<void>) {
    setBusy(true); setError(""); setNotice("");
    try { await operation(); } catch (value) { setError(value instanceof Error ? value.message : "The security request could not be completed."); }
    finally { setBusy(false); }
  }
  async function enroll() {
    await run(async () => {
      const result = await accountSecurityAction("enroll-totp", { label: "CONFLUMIX authenticator" });
      setEnrollment(result.enrollment); setSelected(result.enrollment.id); setRemoving(false);
    });
  }
  async function verify(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const code = String(new FormData(form).get("code") ?? "").trim();
    if (!/^\d{6}$/.test(code)) { setError("Enter the six-digit authenticator code."); return; }
    await run(async () => {
      const { error } = await getAuthClient().auth.mfa.challengeAndVerify({ factorId: selected, code });
      if (error) throw new Error("The authenticator code could not be verified. Check the code and your device time.");
      if (removing) {
        await accountSecurityAction("remove-factor", { factorId: selected });
        const refreshed = await getAuthClient().auth.refreshSession();
        if (refreshed.error) throw new Error("The authenticator was removed, but session refresh failed. Sign in again before continuing.");
      }
      setNotice(removing ? "Authenticator removed from this account." : "Authenticator verified for this session.");
      setEnrollment(null); setSelected(""); setRemoving(false); form.reset(); await refresh();
    });
  }
  async function changePassword(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); const form = event.currentTarget; const data = new FormData(form);
    const password = String(data.get("newPassword") ?? ""), confirmPassword = String(data.get("confirmPassword") ?? "");
    const problem = validatePassword(password);
    setPasswordErrors({ newPassword: problem, confirmPassword: password !== confirmPassword ? "Passwords must match." : "" });
    if (problem || password !== confirmPassword) {
      setError(problem || "Passwords must match.");
      form.querySelector<HTMLInputElement>(problem ? '[name="newPassword"]' : '[name="confirmPassword"]')?.focus();
      return;
    }
    await run(async () => {
      const nonce = String(data.get("nonce") ?? "").trim();
      await accountSecurityAction("change-password", { password, confirmPassword, ...(nonce ? { nonce } : {}) });
      form.reset(); setNotice("Your password was changed.");
    });
  }
  const qr = enrollment?.totp.qr_code;
  const safeQr = qr?.startsWith("data:image/svg+xml") ? qr : undefined;
  return <div className="settings-security-controls">
    <p role="status">{level}</p>
    <p>Authenticator setup is optional. Security changes require a recent sign-in, or a fresh authenticator verification if you already use one. Ordinary marketplace actions are unchanged.</p>
    {error && <p role="alert" className="settings-message settings-message--error">{error}</p>}
    {notice && <p role="status" className="settings-message">{notice}</p>}
    <button type="button" className="button button--secondary" disabled={busy} onClick={() => void run(refresh)}>Reload security information</button>
    <h3>Authenticator apps</h3>
    {!factors.length && <p>No authenticator is currently recorded for this account.</p>}
    <ul>{factors.map(factor => <li key={factor.id}><strong>{factor.friendly_name || "Authenticator"}</strong> — {factor.status === "verified" ? "Verified" : "Setup incomplete"}{factor.factor_type === "totp" && <span> <button type="button" disabled={busy} onClick={() => { setSelected(factor.id); setRemoving(false); }}>Verify</button> <button type="button" disabled={busy} onClick={() => {
      if (factor.status === "verified") { setSelected(factor.id); setRemoving(true); }
      else void run(async () => { await accountSecurityAction("remove-factor", { factorId: factor.id }); setEnrollment(null); await refresh(); });
    }}>{factor.status === "verified" ? "Verify and remove" : "Discard incomplete setup"}</button></span>}</li>)}</ul>
    <button type="button" className="button button--secondary" disabled={busy || Boolean(enrollment)} onClick={() => void enroll()}>Set up an authenticator</button>
    {enrollment && <div><h3>Complete authenticator setup</h3><p>Scan this QR code with your authenticator app. Do not share or save it in screenshots.</p>{safeQr && <Image unoptimized src={safeQr} width={180} height={180} alt="Scan to add your CONFLUMIX authenticator"/>}<details><summary>Enter the setup key manually</summary><code>{enrollment.totp.secret}</code></details></div>}
    {selected && <form onSubmit={verify}><label className="settings-field"><span>{removing ? "Verify before removing this authenticator" : "Authenticator code"}</span><input name="code" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} required/></label><button className="button button--secondary" disabled={busy}>{busy ? "Verifying…" : removing ? "Verify and remove authenticator" : "Verify authenticator"}</button></form>}
    <p>Keep access to your sign-in email and authenticator device. Before removing your last factor, confirm how you will sign in. Recovery-code support depends on the provider configuration; no recovery codes are fabricated here. If you lose every factor, contact the project lead for the approved account-recovery process.</p>
    <h3>Change your password</h3>
    <p>Sign in again and return within five minutes, or verify your authenticator above. Recovery links remain available through the existing password-reset flow.</p>
    <form onSubmit={changePassword} noValidate><PasswordField label="New password" name="newPassword" autoComplete="new-password" error={passwordErrors.newPassword} required hint="At least 8 characters; no more than 72 UTF-8 bytes. A long, unique passphrase is recommended."/><PasswordField label="Confirm password" name="confirmPassword" autoComplete="new-password" error={passwordErrors.confirmPassword} required/><details><summary>Provider verification code, if requested</summary><label className="settings-field"><span>Email verification code</span><input name="nonce" autoComplete="one-time-code" inputMode="numeric"/></label><button type="button" disabled={busy} onClick={() => void run(async () => { await accountSecurityAction("reauthenticate"); setNotice("Verification requested. Check your sign-in email; delivery depends on your provider settings."); })}>Request provider verification</button></details><button className="button button--secondary" disabled={busy}>Change password</button></form>
  </div>;
}
