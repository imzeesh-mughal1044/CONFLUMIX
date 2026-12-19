import type { Metadata } from "next";
import { HavenClaims } from "@/components/donations/haven-claims";
import { OrganizationShell } from "@/components/donations/organization-shell";

export const metadata: Metadata = { title: "Manage HAVEN Claims" };

export default function Page() {
  return <OrganizationShell><HavenClaims /></OrganizationShell>;
}
