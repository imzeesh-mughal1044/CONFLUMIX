import {Suspense} from "react";
import {TroveHavenWorkspace} from "@/components/donations/trove-haven-workspace";
export const metadata={title:"TROVE HAVEN contributions"};
export default function Page(){return <Suspense fallback={<p role="status">Loading TROVE contributions…</p>}><TroveHavenWorkspace/></Suspense>;}
