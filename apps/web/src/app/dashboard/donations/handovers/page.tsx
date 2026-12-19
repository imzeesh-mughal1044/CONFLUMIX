import {Suspense} from "react";
import {OrganizationHandovers} from "@/components/donations/haven-handovers";
export const metadata={title:"Handover and Delivery | HAVEN"};
export default function Page(){return <Suspense fallback={<p role="status">Loading handover workspace…</p>}><OrganizationHandovers/></Suspense>;}
