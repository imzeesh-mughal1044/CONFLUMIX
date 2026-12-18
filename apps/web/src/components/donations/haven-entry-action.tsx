"use client";

import Link from "next/link";
import { Icon } from "@/components/public/icons";
import { havenEntry } from "@/services/haven-navigation-policy";
import "./organization-workspace.css";
import { useHavenNavigation } from "./haven-navigation-state";

export function HavenEntryAction({ className, dashboard = false, onNavigate }: { className?: string; dashboard?: boolean; onNavigate?: () => void }) {
  const { state, retry } = useHavenNavigation();
  if (state.status === "loading") return <span className={`haven-entry-action ${className??""}`} role="status"><Icon name="shop"/>Checking organization…</span>;
  if (state.status === "error") return <button className={`haven-entry-action ${className??""}`} type="button" onClick={retry}><Icon name="shop"/>Retry organization access</button>;
  const entry = havenEntry(state)!;
  const label = dashboard && state.status === "ready" && state.profile.eligible ? "My Dashboard" : entry.label;
  return <Link className={`haven-entry-action ${className??""}`} href={entry.href} onClick={onNavigate}><Icon name="shop"/><span>{label}</span></Link>;
}
