import type { HavenOrganizationState } from "./haven-organization";

export type HavenNavigationState =
  | { status: "loading" }
  | { status: "error" }
  | { status: "guest" }
  | { status: "ready"; profile: HavenOrganizationState };

// The API's current eligibility decision is authoritative. Completeness is not authenticity.
export function havenEntry(state: HavenNavigationState) {
  if (state.status === "loading" || state.status === "error") return null;
  if (state.status === "guest") return { label: "Register Organization", href: "/auth/login?next=%2Fdonations%2Forganization%2Fregister" };
  if (state.profile.eligible) return { label: "Organization Studio", href: "/dashboard/donations" };
  if (!state.profile.organization) return { label: "Register Organization", href: "/donations/organization/register" };
  const organization = state.profile.organization;
  const restricted = organization.completedAt || ["suspended", "rejected"].includes(organization.verificationStatus);
  return { label: restricted ? "Review Organization Access" : "Complete Organization Profile", href: "/dashboard/donations/profile" };
}
