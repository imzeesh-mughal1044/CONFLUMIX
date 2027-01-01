"use client";
import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { Suspense, useEffect, useRef, useState, type ReactNode } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { AccountWorkspaceIdentity } from "@/components/system/workspace-identity";
import { Icon } from "@/components/public/icons";
import { ErrorState, PageLoadingState } from "@/components/system/async-state";
import { useHavenNavigation } from "./haven-navigation-state";
import "./organization.css";
import "./organization-workspace.css";

type Entry = { label: string; href?: string; icon: React.ComponentProps<typeof Icon>["name"] };
export const organizationMenu: { label: string; items: Entry[] }[] = [
  { label: "Workspace", items: [
    { label: "Overview", href: "/dashboard/donations", icon: "dashboard" },
    { label: "Organization Profile", href: "/dashboard/donations/profile", icon: "building" },
  ] },
  { label: "Resource needs", items: [
    { label: "Publish Need", href: "/donations/needs/new", icon: "listPlus" },
    { label: "Manage Needs", href: "/dashboard/donations/needs", icon: "listTree" },
    { label: "Matched Listings", href: "/dashboard/donations/matching", icon: "packageSearch" },
  ] },
  { label: "Contributions and delivery", items: [
    { label: "Contributions", href:"/dashboard/donations/contributions", icon: "handHeart" },
    { label: "Claims and Allocation", href:"/dashboard/donations/claims", icon: "workflow" },
    { label: "Handover and Delivery", href:"/dashboard/donations/handovers", icon: "truck" },
  ] },
  { label: "Insights", items: [
    { label: "Analytics", href: "/dashboard/donations/analytics", icon: "chart" },
    { label: "Reach & Engagement", href: "/dashboard/donations/analytics?section=audience", icon: "users" },
    { label: "History", href: "/dashboard/donations/history", icon: "history" },
  ] },
];

function WorkspaceContent({ children }: { children: ReactNode }) {
  const { state, account } = useHavenNavigation();
  const router = useRouter(), path = usePathname();
  useEffect(() => {
    if (state.status === "guest") router.replace(`/auth/login?next=${encodeURIComponent(path)}`);
  }, [state.status, router, path]);
  if (!account) return state.status === "guest"
    ? <ErrorState title="Sign in to Organization Studio" description="Use your organization account to continue." actions={[{ label: "Sign in", href: `/auth/login?next=${encodeURIComponent(path)}` }]} />
    : <PageLoadingState label="Loading organization workspace" />;
  // Remount private UI on account changes; API ownership remains authoritative.
  return <div key={account}>{children}</div>;
}

export function OrganizationShell({ children }: { children: ReactNode }) {
  return <Suspense fallback={<PageLoadingState label="Loading Organization Studio"/>}><OrganizationShellContent>{children}</OrganizationShellContent></Suspense>;
}

function OrganizationShellContent({ children }: { children: ReactNode }) {
  const path = usePathname();
  const params=useSearchParams();
  const [open, setOpen] = useState(false), [mobile, setMobile] = useState(false);
  const toggle = useRef<HTMLButtonElement>(null), sidebar = useRef<HTMLElement>(null);
  useEffect(() => {
    const query = window.matchMedia("(max-width:1100px)");
    const sync = () => { setMobile(query.matches); if (!query.matches) setOpen(false); };
    sync(); query.addEventListener("change", sync);
    return () => query.removeEventListener("change", sync);
  }, []);
  useEffect(() => {
    if (!open || !mobile) return;
    const previous = document.body.style.overflow, toggleButton = toggle.current;
    document.body.style.overflow = "hidden";
    sidebar.current?.querySelector<HTMLButtonElement>("button")?.focus();
    return () => { document.body.style.overflow = previous; toggleButton?.focus(); };
  }, [open, mobile]);
  const selected = (href: string) => href.includes("?section=") ? path===href.split("?")[0]&&params.get("section")===href.split("?section=")[1] : href.endsWith("/analytics") ? path===href&&params.get("section")!=="audience" : href.endsWith("/handovers") ? path.startsWith("/dashboard/donations/handover") : href === "/dashboard/donations" ? path === href
    : href.endsWith("/profile") ? path === href || path === "/donations/organization/register"
    : path === href || path.startsWith(`${href}/`);
  return <div className="seller-workspace haven-organization-workspace">
    <button ref={toggle} className="seller-nav-toggle" type="button" aria-expanded={open} aria-controls="organization-navigation" onClick={() => setOpen(value => !value)}><Icon name={open ? "close" : "menu"}/><span>Organization Studio menu</span></button>
    {open && mobile && <button className="seller-nav-backdrop" type="button" aria-label="Close Organization Studio menu" onClick={() => setOpen(false)}/>}
    <aside ref={sidebar} id="organization-navigation" className={`seller-sidebar ${open ? "is-open" : ""}`} aria-label="Organization Studio" role={open && mobile ? "dialog" : undefined} aria-modal={open && mobile ? true : undefined}
      onKeyDown={event => {
        if (!open || !mobile) return;
        if (event.key === "Escape") { event.preventDefault(); setOpen(false); }
        if (event.key === "Tab") {
          const focusable = Array.from(sidebar.current?.querySelectorAll<HTMLElement>("a[href],button:not(:disabled)") ?? []);
          const first = focusable[0], last = focusable.at(-1);
          if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
          if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
        }
      }}>
      <AccountWorkspaceIdentity designation="HAVEN Organization Studio" organization><button className="haven-studio-close" type="button" aria-label="Close Organization Studio menu" onClick={() => setOpen(false)}><Icon name="close"/></button></AccountWorkspaceIdentity>
      <nav aria-label="Organization management">{organizationMenu.map(group => <section key={group.label}><h2>{group.label}</h2>{group.items.map(item => item.href
        ? <Link key={item.label} href={item.href} className={selected(item.href) ? "is-active" : ""} aria-current={selected(item.href) ? "page" : undefined} onClick={() => setOpen(false)}><Icon name={item.icon}/><span>{item.label}</span></Link>
        : <div key={item.label} className="haven-studio-pending" aria-disabled="true"><Icon name={item.icon}/><span>{item.label}<small>Not yet available</small></span></div>)}</section>)}</nav>
      <Link className="seller-sidebar__marketplace" href="/donations" onClick={() => setOpen(false)}><Icon name="compass"/><span>Back to HAVEN</span></Link>
    </aside>
    <div className="seller-workspace__content" inert={open && mobile}><PublicShell><div className="page-container haven-main haven-studio-content"><WorkspaceContent>{children}</WorkspaceContent></div></PublicShell></div>
  </div>;
}
