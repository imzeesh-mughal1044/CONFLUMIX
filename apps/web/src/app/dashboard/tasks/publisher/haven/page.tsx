import {Suspense} from "react";
import {ForgeHavenWorkspace} from "@/components/donations/forge-haven-workspace";
export const metadata={title:"HAVEN contributions"};
export default function Page(){return <Suspense fallback={<p role="status">Loading contribution workspace…</p>}><ForgeHavenWorkspace role="publisher"/></Suspense>;}
