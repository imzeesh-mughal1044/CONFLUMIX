import type { Metadata } from "next";
import { DonationClaimsManagement } from "@/components/donations/donation-claims-management";

export const metadata: Metadata = { title: "Manage HAVEN Claims" };

export default function Page() {
  return <DonationClaimsManagement />;
}
