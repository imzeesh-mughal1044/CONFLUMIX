"use client";
import Link from "next/link";
import type { AuthChangeEvent, Session } from "@supabase/supabase-js";
import { usePathname } from "next/navigation";
import { useEffect, useState } from "react";
import { Icon } from "@/components/public/icons";
import { WorkspaceIdentity } from "@/components/system/workspace-identity";
import { useWorkspaceDrawer } from "@/components/system/use-workspace-drawer";
import { authConfigured, authSessionEvent, getAuthClient } from "@/lib/auth";
import { accountChanged } from "@/services/account-api";
import { getOwnReuseStore, getOwnStore } from "@/lib/seller-api";
import { getActionableTroveOrderCount, refreshTroveSellerEngagement } from "@/services/trove-commerce-api";
import { useNotificationSnapshot } from "@/services/notifications";

type Mode = "trove" | "reuse";
type Entry = { label: string; href: string; icon: React.ComponentProps<typeof Icon>["name"]; badge?: boolean };
type Group = { label: string; items: Entry[] };
const nav: Record<Mode, Group[]> = {
  trove: [
    { label: "Workspace", items: [{ label: "Dashboard", href: "/dashboard", icon: "dashboard" }, { label: "TROVE Seller Overview", href: "/dashboard/new-products", icon: "shop" }] },
    { label: "Listings", items: [{ label: "Create a TROVE Listing", href: "/new-products/sell/new", icon: "packagePlus" }, { label: "Manage TROVE Listings", href: "/dashboard/new-products/products", icon: "boxes" }, { label: "Import & Export", href: "/dashboard/new-products/import-export", icon: "spreadsheet" }] },
    { label: "Orders & Customers", items: [{ label: "TROVE Orders", href: "/dashboard/new-products/orders", icon: "bag", badge: true }, { label: "Customer Feedback", href: "/dashboard/new-products/reviews", icon: "feedback" }, { label: "Returns & Insights", href: "/dashboard/new-products/returns", icon: "undo" }] },
    { label: "HAVEN Contributions", items: [{label:"Manage Contributions",href:"/dashboard/new-products/haven",icon:"handHeart"}] },
    { label: "Marketing", items: [{ label: "Promotions", href: "/dashboard/new-products/promotions", icon: "megaphone" }] },
    { label: "Analytics", items: [{ label: "TROVE Analytics", href: "/dashboard/new-products/analytics", icon: "chart" }, { label: "Audience & Engagement", href: "/dashboard/new-products/analytics?section=audience", icon: "users" }] },
    { label: "Operations", items: [{ label: "Bulk Operations", href: "/dashboard/new-products/bulk-preview", icon: "layers" }, { label: "Operation History", href: "/dashboard/new-products/activity", icon: "history" }] },
    { label: "Store", items: [{ label: "TROVE Shop Sections", href: "/dashboard/new-products/sections", icon: "layout" }, { label: "Shipping & Fulfillment", href: "/dashboard/new-products/shipping", icon: "truck" }, { label: "Store / Profile Settings", href: "/dashboard/seller-center/setup", icon: "cog" }, { label: "Category & Attribute Settings", href: "/dashboard/seller-center/new-products/categories", icon: "network" }] },
  ],
  reuse: [
    { label: "Workspace", items: [{ label: "Dashboard", href: "/dashboard", icon: "dashboard" }, { label: "RELAY Seller Overview", href: "/dashboard/reuse", icon: "shop" }] },
    { label: "Listings", items: [{ label: "Create a RELAY Listing", href: "/reuse/sell/new", icon: "packagePlus" }, { label: "Manage RELAY Listings", href: "/dashboard/reuse/listings", icon: "boxes" }, { label: "Incoming Offers", href: "/dashboard/reuse/offers", icon: "handshake" }] },
    { label: "Orders & Customers", items: [{ label: "RELAY Orders", href: "/dashboard/reuse/orders", icon: "bag" }, { label: "Reservations", href: "/dashboard/reuse/reservations", icon: "calendarClock" }, { label: "Returns and Cancellations", href: "/dashboard/reuse/returns", icon: "undo" }, { label: "Customer Feedback", href: "/dashboard/reuse/reviews", icon: "feedback" }] },
    { label: "HAVEN Contributions", items: [{label:"Manage Contributions",href:"/dashboard/reuse/haven",icon:"handHeart"}] },
    { label: "Analytics & Insights", items: [{ label: "Seller Analytics", href: "/dashboard/reuse/analytics", icon: "chart" }, { label: "Reuse Insights", href: "/insights/reuse", icon: "lightbulb" }] },
    { label: "Store Configuration", items: [{ label: "Categories & Attributes", href: "/dashboard/seller-center/reuse/categories", icon: "network" }, { label: "Shipping & Fulfillment", href: "/dashboard/reuse/shipping", icon: "truck" }, { label: "Store Settings", href: "/dashboard/reuse#reuse-shop-configuration", icon: "cog" }] },
  ],
};

export function SellerSidebar({ marketplace }: { marketplace: Mode }) {
  const pathname = usePathname();
  const { open, setOpen, mobile, toggle, sidebar, onKeyDown } = useWorkspaceDrawer(true);
  const [logo, setLogo] = useState("");
  const [store, setStore] = useState("Your store");
  const [storeId, setStoreId] = useState("");
  const [ordersCount, setOrdersCount] = useState(0);
  const { unseenCount: unreadCount } = useNotificationSnapshot();
  const [fragment, setFragment] = useState("");
  useEffect(() => { const sync = () => setFragment(window.location.hash); sync(); window.addEventListener("hashchange", sync); return () => window.removeEventListener("hashchange", sync); }, [pathname]);
  useEffect(() => {
    let active = true, sequence = 0, account: string | null = null;
    let timer: ReturnType<typeof setTimeout> | undefined;
    const load = () => {
      const current = ++sequence;
      setStore("Your store"); setStoreId(""); setLogo("");
      void (marketplace === "reuse" ? getOwnReuseStore() : getOwnStore()).then(value => {
        if (!active || current !== sequence) return;
        setStore(value.name); setStoreId(value.id);
        const base = process.env.NEXT_PUBLIC_SUPABASE_URL?.replace(/\/+$/, "");
        setLogo(base && value.logoPath ? `${base}/storage/v1/object/public/seller-shop-media/${value.logoPath.split("/").map(encodeURIComponent).join("/")}` : "");
      }).catch(() => {});
    };
    const refresh = () => { clearTimeout(timer); timer = setTimeout(() => { if (active) load(); }, 0); };
    refresh();
    const auth = authConfigured ? getAuthClient().auth.onAuthStateChange((_event: AuthChangeEvent, session: Session | null) => {
      const next = session?.user.email?.toLowerCase() ?? null;
      if (next !== account) {
        account = next; sequence++; setStore("Your store"); setStoreId(""); setLogo("");
        if (next) refresh(); else clearTimeout(timer);
      }
    }) : null;
    window.addEventListener(authSessionEvent, refresh); window.addEventListener(accountChanged, refresh);
    return () => { active = false; sequence++; clearTimeout(timer); auth?.data.subscription.unsubscribe(); window.removeEventListener(authSessionEvent, refresh); window.removeEventListener(accountChanged, refresh); };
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
    <button ref={toggle} className="seller-nav-toggle" type="button" aria-expanded={open} aria-controls="seller-navigation" onClick={() => setOpen(!open)}><Icon name={open ? "close" : "menu"}/><span>{open ? "Close seller menu" : "Seller Center menu"}</span></button>
    {open && <button className="seller-nav-backdrop" type="button" aria-label="Close seller menu" onClick={() => setOpen(false)}/>}
    <aside ref={sidebar} onKeyDown={onKeyDown} role={open && mobile ? "dialog" : undefined} aria-modal={open && mobile ? true : undefined} id="seller-navigation" className={`seller-sidebar ${open ? "is-open" : ""}`} aria-label={`${title} Seller Center`}>
      <WorkspaceIdentity designation={`${title} Seller Center`} name={store} image={logo}/>
      <nav>{nav[marketplace].map((group) => <section key={group.label}><h2>{group.label}</h2>{group.items.map((item) => <Link key={item.href} href={item.href} className={active(item.href) ? "is-active" : ""} aria-current={active(item.href) ? "page" : undefined} onClick={() => setOpen(false)}><Icon name={item.icon}/><span>{item.label}</span>{item.badge && ordersCount > 0 && <b className="seller-sidebar__badge" aria-label={`${ordersCount} actionable orders`}>{ordersCount > 99 ? "99+" : ordersCount}</b>}</Link>)}</section>)}<section><h2>Account</h2><Link href="/account/notifications" onClick={() => setOpen(false)}><Icon name="bell"/><span>Notifications</span>{unreadCount !== null && unreadCount > 0 && <b className="seller-sidebar__badge" aria-label={`${unreadCount} unseen notifications`}>{unreadCount !== null && unreadCount > 99 ? "99+" : unreadCount}</b>}</Link></section>{marketplace === "trove" && storeId && <section><h2>Store</h2><Link href={`/stores/${storeId}`} onClick={() => setOpen(false)}><Icon name="storefront"/><span>View TROVE Storefront</span></Link></section>}<section><h2>Explore</h2><Link href={marketplace === "trove" ? "/new-products" : "/reuse"} onClick={() => setOpen(false)}><Icon name="compass"/><span>Return to {title}</span></Link></section><section><h2>Marketplace Expansion</h2><Link href="/become-a-seller" onClick={() => setOpen(false)}><Icon name="appPlus"/><span>Add Another Marketplace</span></Link></section></nav>
      <Link className="seller-sidebar__marketplace" href="/marketplace"><Icon name="globe"/><span>Return to Marketplace</span></Link>
    </aside>
  </>;
}
