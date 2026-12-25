"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthSession } from "@/lib/auth";
import { Suspense } from "react";
import { ReuseResaleIntelligence } from "./reuse-resale-intelligence";

export function ReuseSellerAnalytics() {
  const pathname = usePathname();
  const router = useRouter();
  const [ready, setReady] = useState(false);
  useEffect(() => {
    let active = true;
    void readAuthSession().then((session) => {
      if (!active) return;
      if (session) setReady(true);
      else router.replace(`/auth/login?next=${encodeURIComponent(pathname)}`);
    });
    return () => { active = false; };
  }, [pathname, router]);
  if (!ready) return <PublicShell><div className="route-loading" role="status">Loading RELAY seller analytics…</div></PublicShell>;
  return <PublicShell><main className="reuse-analytics page-container"><header className="reuse-analytics__header"><div><p className="section-kicker">RELAY Seller Center</p><h1>Seller analytics</h1><p>Descriptive evidence from your persisted RELAY listings.</p></div><Link className="button button--secondary" href="/dashboard/reuse">Back to dashboard</Link></header><Suspense fallback={<p role="status">Loading resale intelligence…</p>}><ReuseResaleIntelligence model="professional"/></Suspense></main></PublicShell>;
}
