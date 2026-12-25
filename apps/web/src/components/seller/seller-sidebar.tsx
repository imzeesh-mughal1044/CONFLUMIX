"use client";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useState } from "react";
import { Icon } from "@/components/public/icons";
import { getOwnReuseStore, getOwnStore } from "@/lib/seller-api";
import { getActionableTroveOrderCount, refreshTroveSellerEngagement } from "@/services/trove-commerce-api";
import { useNotificationSnapshot } from "@/services/notifications";

type Mode = "trove" | "reuse";
type Entry = { label: string; href: string; icon: React.ComponentProps<typeof Icon>["name"]; badge?: boolean };
type Group = { label: string; items: Entry[] };
const nav: Record<Mode, Group[]> = {
  trove: [
    { label: "Workspace", items: [{ label: "Dashboard", href: "/dashboard", icon: "user" }, { label: "TROVE Seller Overview", href: "/dashboard/new-products", icon: "shop" }] },
    { label: "Listings", items: [{ label: "Create a TROVE Listing", href: "/new-products/sell/new", icon: "plus" }, { label: "Manage TROVE Listings", href: "/dashboard/new-products/products", icon: "package" }, { label: "Import & Export", href: "/dashboard/new-products/import-export", icon: "arrow" }] },
    { label: "Orders & Customers", items: [{ label: "TROVE Orders", href: "/dashboard/new-products/orders", icon: "package", badge: true }, { label: "Customer Feedback", href: "/dashboard/new-products/reviews", icon: "heart" }, { label: "Returns & Insights", href: "/dashboard/new-products/returns", icon: "heart" }] },
    { label: "HAVEN Contributions", items: [{label:"Manage Contributions",href:"/dashboard/new-products/haven",icon:"heart"}] },
    { label: "Marketing", items: [{ label: "Promotions", href: "/dashboard/new-products/promotions", icon: "spark" }] },
    { label: "Analytics", items: [{ label: "TROVE Analytics", href: "/dashboard/new-products/analytics", icon: "spark" }, { label: "Audience & Engagement", href: "/dashboard/new-products/analytics?section=audience", icon: "arrow" }] },
    { label: "Operations", items: [{ label: "Bulk Operations", href: "/dashboard/new-products/bulk-preview", icon: "arrow" }, { label: "Operation History", href: "/dashboard/new-products/activity", icon: "arrow" }] },
    { label: "Store", items: [{ label: "TROVE Shop Sections", href: "/dashboard/new-products/sections", icon: "package" }, { label: "Shipping & Fulfillment", href: "/dashboard/new-products/shipping", icon: "arrow" }, { label: "Store / Profile Settings", href: "/dashboard/seller-center/setup", icon: "user" }, { label: "Category & Attribute Settings", href: "/dashboard/seller-center/new-products/categories", icon: "package" }] },
  ],
  reuse: [
    { label: "Workspace", items: [{ label: "Dashboard", href: "/dashboard", icon: "user" }, { label: "RELAY Seller Overview", href: "/dashboard/reuse", icon: "shop" }] },
    { label: "Listings", items: [{ label: "Create a RELAY Listing", href: "/reuse/sell/new", icon: "plus" }, { label: "Manage RELAY Listings", href: "/dashboard/reuse/listings", icon: "package" }, { label: "Incoming Offers", href: "/dashboard/reuse/offers", icon: "package" }] },
    { label: "Orders & Customers", items: [{ label: "RELAY Orders", href: "/dashboard/reuse/orders", icon: "package" }, { label: "Reservations", href: "/dashboard/reuse/reservations", icon: "heart" }, { label: "Returns and Cancellations", href: "/dashboard/reuse/returns", icon: "arrow" }, { label: "Customer Feedback", href: "/dashboard/reuse/reviews", icon: "heart" }] },
    { label: "HAVEN Contributions", items: [{label:"Manage Contributions",href:"/dashboard/reuse/haven",icon:"heart"}] },
    { label: "Analytics & Insights", items: [{ label: "Seller Analytics", href: "/dashboard/reuse/analytics", icon: "spark" }, { label: "Reuse Insights", href: "/insights/reuse", icon: "arrow" }] },
    { label: "Store Configuration", items: [{ label: "Categories & Attributes", href: "/dashboard/seller-center/reuse/categories", icon: "package" }, { label: "Shipping & Fulfillment", href: "/dashboard/reuse/shipping", icon: "arrow" }, { label: "Store Settings", href: "/dashboard/reuse#reuse-shop-configuration", icon: "user" }] },
  ],
};

export function SellerSidebar({ marketplace }: { marketplace: Mode }) {
  const pathname = usePathname();
  const [open, setOpen] = useState(false);
  const [store, setStore] = useState("Your store");
  const [storeId, setStoreId] = useState("");
  const [ordersCount, setOrdersCount] = useState(0);
  const { unseenCount: unreadCount } = useNotificationSnapshot();
  const [fragment, setFragment] = useState("");
  useEffect(() => { const sync = () => setFragment(window.location.hash); sync(); window.addEventListener("hashchange", sync); return () => window.removeEventListener("hashchange", sync); }, [pathname]);
  useEffect(() => {
    let active = true;
    void (marketplace === "reuse" ? getOwnReuseStore() : getOwnStore()).then((value) => { if (active) { setStore(value.name); setStoreId(value.id); } }).catch(() => {});
    return () => { active = false; };
  }, [marketplace]);
  useEffect(() => {
    let active = true, pending = false;
    const refresh = () => {
      if (!active || pending || document.hidden) return;
      pending = true;
      const orders = marketplace === "trove" ? refreshTroveSellerEngagement().then(() => getActionableTroveOrderCount()).then((result) => result.count).catch(() => 0) : Promise.resolve(0);
      void orders.then((count) => { if (active) setOrdersCount(count); }).finally(() => { pending = false; });
    };
    refresh();
    const timer = window.setInterval(refresh, 25000);
    window.addEventListener("focus", refresh);
    return () => { active = false; window.clearInterval(timer); window.removeEventListener("focus", refresh); };
  }, [marketplace]);
  const active = (href: string) => {
    const path = href.split("#")[0].split("?")[0];
    if (href.includes("?")) return false; // Exact section state is shown in the analytical navigation.
    if (marketplace === "reuse" && path === "/dashboard/reuse") {
      if (href.includes("#")) return pathname === path && fragment === "#reuse-shop-configuration";
      return pathname === path && fragment !== "#reuse-shop-configuration";
    }
    if (marketplace === "reuse" && path === "/dashboard/reuse/listings" && /^\/reuse\/sell\/[^/]+\/edit$/.test(pathname)) return true;
    return pathname === path || (path !== "/dashboard" && path !== "/dashboard/reuse" && path !== "/dashboard/new-products" && pathname.startsWith(`${path}/`));
  };
  const title = marketplace === "trove" ? "TROVE" : "RELAY";
  return <>
    <button className="seller-nav-toggle" type="button" aria-expanded={open} aria-controls="seller-navigation" onClick={() => setOpen(!open)}><Icon name={open ? "close" : "menu"}/><span>{open ? "Close seller menu" : "Seller Center menu"}</span></button>
    {open && <button className="seller-nav-backdrop" type="button" aria-label="Close seller menu" onClick={() => setOpen(false)}/>}
    <aside id="seller-navigation" className={`seller-sidebar ${open ? "is-open" : ""}`} aria-label={`${title} Seller Center`}>
      <div className="seller-sidebar__identity"><span>{title} Seller Center</span><strong>{store}</strong></div>
      <nav>{nav[marketplace].map((group) => <section key={group.label}><h2>{group.label}</h2>{group.items.map((item) => <Link key={item.href} href={item.href} className={active(item.href) ? "is-active" : ""} aria-current={active(item.href) ? "page" : undefined} onClick={() => setOpen(false)}><Icon name={item.icon}/><span>{item.label}</span>{item.badge && ordersCount > 0 && <b className="seller-sidebar__badge" aria-label={`${ordersCount} actionable orders`}>{ordersCount > 99 ? "99+" : ordersCount}</b>}</Link>)}</section>)}<section><h2>Account</h2><Link href="/account/notifications" onClick={() => setOpen(false)}><Icon name="bell"/><span>Notifications</span>{unreadCount !== null && unreadCount > 0 && <b className="seller-sidebar__badge" aria-label={`${unreadCount} unseen notifications`}>{unreadCount !== null && unreadCount > 99 ? "99+" : unreadCount}</b>}</Link></section>{marketplace === "trove" && storeId && <section><h2>Store</h2><Link href={`/stores/${storeId}`} onClick={() => setOpen(false)}><Icon name="shop"/><span>View TROVE Storefront</span></Link></section>}<section><h2>Explore</h2><Link href={marketplace === "trove" ? "/new-products" : "/reuse"}>Return to {title}</Link></section><section><h2>Marketplace Expansion</h2><Link href="/become-a-seller" onClick={() => setOpen(false)}><Icon name="plus"/><span>Add Another Marketplace</span></Link></section></nav>
      <Link className="seller-sidebar__marketplace" href="/marketplace"><Icon name="arrow"/><span>Return to Marketplace</span></Link>
    </aside>
  </>;
}
