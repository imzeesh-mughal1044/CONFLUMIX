"use client";
import {useSyncExternalStore, type ComponentPropsWithRef} from "react";
import "./theme-controls.css";

/** Native form semantics and platform keyboard behavior with shared visual tokens. */
export function ThemeSelect({className,...props}:ComponentPropsWithRef<"select">){return <select {...props} data-shared-control="select" className={className}/>}

/** A non-sensitive preference for existing analytical panels, never the shell. */
const themeKey = "conflumix.analytical-theme";
let sessionTheme = "auto";
function readTheme() {
 try {
  const saved = localStorage.getItem(themeKey);
  if (saved === "light" || saved === "dark" || saved === "auto") return saved;
 } catch { /* Storage may be unavailable. */ }
 return sessionTheme;
}
function subscribeTheme(notify: () => void) {
 window.addEventListener("storage", notify);
 window.addEventListener(themeKey, notify);
 return () => { window.removeEventListener("storage", notify); window.removeEventListener(themeKey, notify); };
}
export function useAnalyticalTheme() {
 const theme = useSyncExternalStore(subscribeTheme, readTheme, () => "auto");
 function setTheme(value: string) {
  if (value !== "light" && value !== "dark" && value !== "auto") return;
  sessionTheme = value;
  try { localStorage.setItem(themeKey, value); } catch { /* Session-only preference. */ }
  window.dispatchEvent(new Event(themeKey));
 }
 return [theme, setTheme] as const;
}
