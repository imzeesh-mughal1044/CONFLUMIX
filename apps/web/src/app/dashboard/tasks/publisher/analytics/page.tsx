import { Suspense } from "react";
import { ForgeIntelligencePage } from "@/components/tasks/forge-intelligence-page";
export default function Page(){return <Suspense fallback={<p role="status">Loading publisher intelligence…</p>}><ForgeIntelligencePage key="publisher" role="publisher"/></Suspense>;}
