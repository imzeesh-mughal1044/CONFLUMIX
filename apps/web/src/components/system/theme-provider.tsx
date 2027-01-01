"use client";

import {createContext, useCallback, useContext, useEffect, useRef, useState} from "react";
import Image from "next/image";
import {authConfigured, getAuthClient} from "@/lib/auth";
import {GUEST_THEME_COOKIE, guestTheme, resolveTheme, themePreference, type ThemePreference} from "@/lib/theme";
import {accountRequest, announceAccountChange} from "@/services/account-api";

const ThemeContext = createContext<{preference: ThemePreference; save: (value: ThemePreference) => Promise<void>} | null>(null);

function apply(value: ThemePreference) {
  document.documentElement.dataset.theme = resolveTheme(value, matchMedia("(prefers-color-scheme: dark)").matches);
}

export function ThemeProvider({initialPreference, initialAccountId, children}: {initialPreference: ThemePreference; initialAccountId: string | null; children: React.ReactNode}) {
  const [preference, setPreference] = useState(initialPreference), current = useRef(initialPreference), account = useRef(initialAccountId), generation = useRef(0), pendingSave = useRef(false), channel = useRef<BroadcastChannel | null>(null);
  const update = useCallback((value: ThemePreference) => {current.current = value; setPreference(value); apply(value);}, []);
  const unsavedAccount = useRef<string | null>(null);
  useEffect(() => {
    if (preference !== "system") return;
    const media = matchMedia("(prefers-color-scheme: dark)"), changed = () => {if (current.current === "system") apply("system");};
    media.addEventListener("change", changed);
    return () => media.removeEventListener("change", changed);
  }, [preference]);
  useEffect(() => {
    let active = true;
    apply(current.current);
    const refresh = async () => {
      if (!authConfigured) {if (active) update(guestTheme(document.cookie ?? "")); return;}
      const request = generation.current;
      const {data} = await getAuthClient().auth.getSession();
      if (!active || request !== generation.current) return;
      const nextAccount = data.session?.user.id ?? null;
      if (account.current !== nextAccount) {generation.current++; unsavedAccount.current = null; account.current = nextAccount; pendingSave.current = false; update(nextAccount ? "light" : guestTheme(document.cookie ?? "")); void refresh(); return;}
      if (!nextAccount) {if (!pendingSave.current) update(guestTheme(document.cookie ?? "")); return;}
      if (pendingSave.current || unsavedAccount.current === nextAccount) return;
      try {
        const saved = await accountRequest<{themePreference: ThemePreference}>("/api/account/profile/appearance");
        if (active && request === generation.current && account.current === nextAccount) update(themePreference(saved.themePreference));
      } catch { /* Retain the server-rendered preference during temporary outages. */ }
    };
    const subscription = authConfigured ? getAuthClient().auth.onAuthStateChange(() => {queueMicrotask(() => void refresh());}).data : null;
    if (typeof BroadcastChannel !== "undefined") {channel.current = new BroadcastChannel("conflumix-appearance"); channel.current.onmessage = () => {void refresh();};}
    const sharedChannel = channel.current;
    window.addEventListener("focus", refresh);
    return () => {active = false; subscription?.subscription.unsubscribe(); window.removeEventListener("focus", refresh); sharedChannel?.close(); channel.current = null;};
  }, [update]);
  const save = async (value: ThemePreference) => {
    const previous = current.current, request = ++generation.current, owner = account.current;
    pendingSave.current = true;
    update(value);
    try {
      if (!owner) {
        document.cookie = `${GUEST_THEME_COOKIE}=${value}; Path=/; Max-Age=31536000; SameSite=Lax${location.protocol === "https:" ? "; Secure" : ""}`;
        channel.current?.postMessage("appearance");
        return;
      }
      await accountRequest("/api/account/profile/appearance", {method: "PUT", headers: {"Content-Type": "application/json"}, body: JSON.stringify({themePreference: value})});
      if (owner === account.current) unsavedAccount.current = null;
      if (request === generation.current && owner === account.current) {announceAccountChange(); channel.current?.postMessage("appearance");}
    } catch (error) {
      const status = error && typeof error === "object" && "status" in error ? error.status : null;
      if (request === generation.current && owner === account.current && owner && (status === 503 || status === 500)) {
        unsavedAccount.current = owner;
        throw new Error("Theme applied for this session. It could not be saved to your account because account storage is unavailable. Retry the same theme after the database migration is repaired.");
      }
      if (request === generation.current && owner === account.current) update(previous);
      throw error;
    } finally {
      if (request === generation.current && owner === account.current) pendingSave.current = false;
    }
  };
  return <ThemeContext.Provider value={{preference, save}}>{children}</ThemeContext.Provider>;
}

/** A compact shared entry point also gives guests access to their browser preference. */
export function AppearanceControl() {
  const theme = useContext(ThemeContext), [busy, setBusy] = useState(false), [error, setError] = useState("");
  if (!theme) return null;
  return <div className="appearance-control"><label>Appearance<select value={theme.preference} disabled={busy} onChange={async event => {
    setBusy(true); setError("");
    try {await theme.save(themePreference(event.target.value));} catch (e) {setError(e instanceof Error ? e.message : "Appearance could not be saved.");} finally {setBusy(false);}
  }}><option value="light">Light</option><option value="dark">Dark</option><option value="system">System Default</option></select></label>{busy && <span role="status">Saving…</span>}{error && <span role="alert">{error}</span>}</div>;
}

export function AppearanceSettings() {
  const theme = useContext(ThemeContext), [busy, setBusy] = useState(false), [error, setError] = useState(""), [notice, setNotice] = useState("");
  if (!theme) return null;
  return <section id="appearance" className="settings-panel"><h2>Appearance</h2><p>Choose an appearance for all four marketplaces.</p>
    <fieldset className="appearance-options" disabled={busy}><legend>Theme</legend>{(["light", "dark", "system"] as const).map(value => <label key={value}>
      <input type="radio" name="appearance" value={value} checked={theme.preference === value} onChange={async () => {setBusy(true); setError(""); setNotice(""); try {await theme.save(value); setNotice("Appearance saved to your account.");} catch (e) {setError(e instanceof Error ? e.message : "Appearance could not be saved.");} finally {setBusy(false);}}}/>
      {value === "system" ? <span className="appearance-preview-pair" aria-hidden="true"><AppearancePreview appearance="light"/><AppearancePreview appearance="dark"/></span> : <AppearancePreview appearance={value}/>}
      <strong>{value === "system" ? "System Default" : value === "dark" ? "Dark" : "Light"}</strong>
      <small>{value === "system" ? "Follows your device appearance" : value === "dark" ? "Calm surfaces for low light" : "The original CONFLUMIX appearance"}</small>
    </label>)}</fieldset>
    {busy && <p role="status">Saving appearance…</p>}{notice && <p role="status">{notice}</p>}{error && <div role="alert"><p>{error}</p><button type="button" disabled={busy} onClick={async () => {setBusy(true);setError("");try {await theme.save(theme.preference);setNotice("Appearance saved to your account.");} catch (cause) {setError(cause instanceof Error ? cause.message : "Appearance could not be saved.");} finally {setBusy(false);}}}>Retry saving appearance</button></div>}
  </section>;
}

function AppearancePreview({appearance}: {appearance: "light" | "dark"}) {
  return <span className={`appearance-preview appearance-preview--${appearance}`} aria-hidden="true">
    <span className="appearance-preview__masthead theme-brand-masthead"><Image src="/CONFLUMIX_nav.png" alt="" width={990} height={185} unoptimized/></span>
    <span className="appearance-preview__search">Search marketplace</span>
    <span className="appearance-preview__modes">TROVE · RELAY · FORGE · HAVEN</span>
    <span className="appearance-preview__cards">{[0,1].map(index => <span className="appearance-preview__card" key={index}><i/><b/></span>)}</span>
  </span>;
}
