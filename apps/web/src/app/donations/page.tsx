import type { Metadata } from "next";
import { Suspense } from "react";
import { DonationLanding } from "@/components/donations/donation-landing";
export const metadata:Metadata={title:"HAVEN",description:"Connecting Resources With Real Needs through the CONFLUMIX Donation & Social Impact Marketplace."};
export default function DonationsPage(){return <Suspense fallback={<div className="route-loading">Loading HAVEN…</div>}><DonationLanding/></Suspense>}
