import {Suspense} from "react";
import {ContributorWorkspace} from "@/components/donations/contributor-workspace";
export const metadata={title:"HAVEN contributions"};
export default function Page(){return <Suspense fallback={<p role="status">Loading contribution workspace…</p>}><ContributorWorkspace workspace="forge_publisher"/></Suspense>;}
