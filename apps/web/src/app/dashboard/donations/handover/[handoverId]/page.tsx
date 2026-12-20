import {Suspense} from "react";
import {OrganizationShell} from "@/components/donations/organization-shell";
import {OrganizationGate} from "@/components/donations/organization-studio";
import {HavenHandovers} from "@/components/donations/haven-handovers";
export const metadata={title:"Donation Handover | HAVEN"};
export default async function Page({params}:{params:Promise<{handoverId:string}>}){const {handoverId}=await params;return <OrganizationShell><OrganizationGate><Suspense fallback={<p role="status">Loading handover…</p>}><HavenHandovers workspace="organization" recordId={handoverId}/></Suspense></OrganizationGate></OrganizationShell>;}
