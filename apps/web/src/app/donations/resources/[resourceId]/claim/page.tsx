import type { Metadata } from "next";
import { HavenResourceClaim } from "@/components/donations/haven-resource-claim";

type PageProps = { params: Promise<{ resourceId: string }> };

export const metadata:Metadata={title:"Request a HAVEN resource"};

export default async function DonationResourceClaimPage({ params }: PageProps) {
  return <HavenResourceClaim resourceId={(await params).resourceId} />;
}
