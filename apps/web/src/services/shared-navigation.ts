export type NavigationLink = readonly [label: string, href: string];
export const personalLinks: NavigationLink[] = [
  ["Personal Dashboard", "/dashboard"], ["My Profile", "/account/profile"],
  ["My Orders", "/account/orders"], ["Saved Items", "/account/saved"], ["My Donations", "/account/donations"],
  ["My RELAY Listings", "/account/reuse/listings"], ["My Offers", "/account/reuse/offers"],
  ["Incoming RELAY Offers", "/account/reuse/incoming-offers"], ["Reservations", "/reuse/reservations"], ["Exchange Activity", "/account/exchange-activity"],
  ["Notifications", "/account/notifications"], ["My Insights", "/insights"],
  ["Account Settings", "/account/settings"],
];
export const marketplaceLinks: Record<string, NavigationLink[]> = {
  TROVE: [["Discover Products", "/new-products"], ["Browse Categories", "/new-products/browse"], ["Saved Items", "/account/saved"], ["My Orders", "/account/orders"]],
  RELAY: [["Shop Pre-Owned", "/reuse/browse"], ["Community Listings", "/reuse/community"], ["Post an Item", "/account/reuse/listings/new"], ["My Listings", "/account/reuse/listings"], ["My Offers", "/account/reuse/offers"], ["Reservations", "/reuse/reservations"], ["My Orders", "/account/reuse/orders"], ["Saved Items", "/account/saved"]],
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
export function navigationActive(pathname: string, href: string, links: NavigationLink[]) {
  const path = href.split(/[?#]/)[0];
  if (!withinRoute(pathname,path)) return false;
  return !links.some(([,other])=>{const candidate=other.split(/[?#]/)[0];return candidate.length>path.length && withinRoute(pathname,candidate);});
}
