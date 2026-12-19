export type NavigationLink = readonly [label: string, href: string];
export const personalLinks: NavigationLink[] = [
  ["Personal Dashboard", "/dashboard"], ["My Profile", "/account/profile"],
  ["My Activity", "/account/activity"], ["Orders & Transactions", "/account/orders"],
  ["Reviews & Feedback", "/account/reviews"], ["Saved Items", "/account/saved"],
  ["Exchange Activity", "/account/exchange-activity"], ["Notifications", "/account/notifications"],
  ["My Insights", "/account/orders#account-insights"],
  ["Account Settings", "/account/settings"],
];
export const marketplaceLinks: Record<string, NavigationLink[]> = {
  TROVE: [["Discover Products", "/new-products"], ["Browse Categories", "/new-products/browse"], ["Saved Items", "/account/saved"], ["My Orders", "/account/orders"]],
  RELAY: [["Shop Pre-Owned", "/reuse/browse"], ["Community Listings", "/reuse/community"], ["Post an Item", "/account/reuse/listings/new"], ["My Listings", "/account/reuse/listings"], ["My Offers", "/account/reuse/offers"], ["Incoming Offers", "/account/reuse/incoming-offers"], ["Reservations", "/reuse/reservations"], ["My Orders", "/account/reuse/orders"], ["Saved Items", "/account/saved"]],
  FORGE: [["Explore Tasks", "/tasks/browse"], ["Post a Task", "/tasks/new"], ["My Tasks", "/dashboard/tasks/posted"], ["My Proposals & Workrooms", "/dashboard/tasks/proposals"]],
  HAVEN: [["My Donations", "/account/donations"], ["Explore Needs", "/donations/needs"], ["Explore Donations", "/donations/resources"], ["Publish a Donation", "/donations/new"], ["Post a Need", "/donations/needs/new"], ["Organization Studio", "/dashboard/donations"], ["Matched Listings", "/dashboard/donations/matching"]],
};
export function withinRoute(pathname: string, prefix: string) { return pathname === prefix || pathname.startsWith(`${prefix}/`); }
export function marketplaceForPath(pathname: string) {
  if (["/reuse", "/dashboard/reuse", "/account/reuse", "/dashboard/seller-center/reuse"].some(prefix=>withinRoute(pathname,prefix))) return "RELAY";
  if (["/new-products", "/dashboard/new-products", "/dashboard/seller-center", "/stores"].some(prefix=>withinRoute(pathname,prefix))) return "TROVE";
  if (["/tasks", "/dashboard/tasks"].some(prefix=>withinRoute(pathname,prefix))) return "FORGE";
  if (["/donations", "/dashboard/donations", "/account/donations"].some(prefix=>withinRoute(pathname,prefix))) return "HAVEN";
  return null;
}
export function navigationActive(pathname: string, href: string, links: NavigationLink[], fragment = "") {
  const path = href.split(/[?#]/)[0];
  const anchor = href.includes("#") ? `#${href.split("#")[1]}` : "";
  if (anchor) return pathname === path && fragment === anchor;
  if (path === "/dashboard") return pathname === path;
  if (!withinRoute(pathname,path)) return false;
  if (pathname===path && links.some(([,other])=>other.startsWith(`${path}#`) && `#${other.split("#")[1]}`===fragment)) return false;
  return !links.some(([,other])=>{const candidate=other.split(/[?#]/)[0];return candidate.length>path.length && withinRoute(pathname,candidate);});
}

export type WorkspaceEligibility = {sellerModes: readonly string[]; publisher: boolean; solver: boolean; organization: boolean};
export function eligibleWorkspaceLinks(access: WorkspaceEligibility): NavigationLink[] {
  return [
    ...(access.sellerModes.includes("trove") ? [["TROVE Seller Center", "/dashboard/new-products"] as const] : []),
    ...(access.sellerModes.includes("reuse") ? [["RELAY Seller Center", "/dashboard/reuse"] as const] : []),
    ...(access.publisher ? [["FORGE Publisher Studio", "/dashboard/tasks/publisher"] as const] : []),
    ...(access.solver ? [["FORGE Solver Studio", "/dashboard/tasks/solver"] as const] : []),
    ...(access.organization ? [["HAVEN Organization Studio", "/dashboard/donations"] as const] : []),
  ];
}
export const accountExploreLinks: NavigationLink[] = [["Marketplace Insights", "/insights"], ["Start Selling", "/become-a-seller"]];
