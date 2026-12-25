import { Suspense } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { ReuseResaleIntelligence } from "@/components/reuse/reuse-resale-intelligence";
export default function Page() {
  return <PublicShell><main className="page-container reuse-analytics"><Suspense fallback={<p role="status">Loading listing engagement…</p>}><ReuseResaleIntelligence model="community"/></Suspense></main></PublicShell>;
}
