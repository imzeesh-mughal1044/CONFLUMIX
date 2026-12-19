import {Suspense} from "react";
import {RelayHavenWorkspace} from "@/components/donations/relay-haven-workspace";
export const metadata={title:"HAVEN contributions"};
export default function Page(){return <Suspense fallback={<p role="status">Loading contribution workspace…</p>}><RelayHavenWorkspace workspace="community"/></Suspense>;}
