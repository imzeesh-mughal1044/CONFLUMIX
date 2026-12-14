"use client";

import Link from "next/link";
import { forgeLandingLinks } from "@/services/forge-navigation-policy";
import { useForgeNavigation } from "./forge-navigation-state";

export function ForgeLandingActions({ publisherOnly = false }: { publisherOnly?: boolean }) {
  const { state, retry } = useForgeNavigation();
  if (state.status === "loading") return <div className="task-hero__actions" aria-busy="true" aria-label="Loading FORGE actions">
    {Array.from({ length: publisherOnly ? 1 : 2 }, (_, index) => <span key={index} className="button button--secondary" aria-disabled="true">Loading…</span>)}
  </div>;
  if (state.status === "error") return <div className="task-hero__actions" role="status"><span>FORGE actions unavailable.</span><button className="button button--secondary" type="button" onClick={retry}>Retry actions</button></div>;
  const links = forgeLandingLinks(state).filter(([, href]) => !publisherOnly || href === "/tasks/new" || href === "/dashboard/tasks/publisher");
  return <div className="task-hero__actions">{links.map(([label, href], index) => <Link key={href} className={`button button--${publisherOnly ? "accent" : index === 0 ? "primary" : "secondary"}`} href={href}>{label}</Link>)}</div>;
}
