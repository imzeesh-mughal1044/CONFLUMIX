import type { Metadata } from "next";
import { HavenClaims } from "@/components/donations/haven-claims";
import { OrganizationGate } from "@/components/donations/organization-studio";
import { OrganizationShell } from "@/components/donations/organization-shell";

export const metadata: Metadata = { title: "Manage HAVEN Claims" };

export default function Page() {
  return <OrganizationShell><OrganizationGate><HavenClaims /></OrganizationGate></OrganizationShell>;
}
