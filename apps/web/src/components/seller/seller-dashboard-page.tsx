"use client";

import Link from "next/link";
import Image from "next/image";
import { useCallback, useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile, readAuthSession } from "@/lib/auth";
import type { AuthProfile } from "@/lib/auth-api";
import { getOwnSections, getOwnStore, updateOwnStore, uploadStoreMedia, type SellerStore } from "@/lib/seller-api";
import type { ShopSection } from "@/types/shop-section";
import { getSellerDashboardAnalytics } from "@/services/seller-dashboard-analytics";
import type { SellerDashboardAnalytics } from "@/types/seller-dashboard-analytics";
import { SellerDashboardAnalyticsPanel } from "./seller-dashboard-analytics";
import "./trove-dashboard.css";

export function SellerDashboardPage() {
  const [store, setStore] = useState<SellerStore | null>(null);
  const [profile, setProfile] = useState<AuthProfile | null>(null);
  const [sections, setSections] = useState<ShopSection[]>([]);
  const [state, setState] = useState<"loading" | "guest" | "ready" | "error">("loading");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState("");
  const [analytics, setAnalytics] = useState<SellerDashboardAnalytics | null>(null);
  const [analyticsLoading, setAnalyticsLoading] = useState(true);
  const [analyticsError, setAnalyticsError] = useState("");
  const analyticsFilters = useRef<{ from?: string; to?: string; category?: string }>({});
  const analyticsRequest = useRef<AbortController | null>(null);
  const loadAnalytics = useCallback(async (filters = analyticsFilters.current) => {
    analyticsFilters.current = filters;
    analyticsRequest.current?.abort();
    const controller = new AbortController();
    analyticsRequest.current = controller;
    setAnalyticsLoading(true);
    setAnalyticsError("");
    try {
      const result = await getSellerDashboardAnalytics(filters, controller.signal);
      if (!controller.signal.aborted) setAnalytics(result);
    }
    catch (cause) {
      if (controller.signal.aborted) return;
      setAnalytics(null);
      setAnalyticsError(cause instanceof Error ? cause.message : "Seller analytics are unavailable.");
    } finally { if (!controller.signal.aborted) setAnalyticsLoading(false); }
  }, []);
  useEffect(() => {
    const refresh = () => { if (!document.hidden) void loadAnalytics(); };
    window.addEventListener("focus", refresh);
    window.addEventListener("conflumix-trove-products-changed", refresh);
    return () => {
      window.removeEventListener("focus", refresh);
      window.removeEventListener("conflumix-trove-products-changed", refresh);
      analyticsRequest.current?.abort();
    };
  }, [loadAnalytics]);
  useEffect(() => {
    let active = true;
    void (async () => {
      try {
        const session = await readAuthSession();
        if (!active) return;
        if (!session) { setState("guest"); return; }
        const [ownStore, ownSections, ownProfile] = await Promise.all([getOwnStore(), getOwnSections(), readAuthProfile()]);
        if (!active) return;
        setStore(ownStore); setSections(ownSections); setProfile(ownProfile); setState("ready");
        void loadAnalytics();
      } catch (cause) {
        if (active) { setError(cause instanceof Error ? cause.message : "The seller workspace could not be loaded."); setState("error"); }
      }
    })();
    return () => { active = false; };
  }, [loadAnalytics]);
  if (state === "loading") return <PublicShell><div className="seller-dashboard td-page page-container"><div className="dashboard-loading" role="status">Loading your seller workspace…</div></div></PublicShell>;
  if (state === "guest") return <PublicShell><div className="store-state page-container"><p className="section-kicker">Seller workspace</p><h1>Sign in to open your dashboard.</h1><Link className="button button--primary" href="/auth/login?next=/dashboard/new-products">Sign in</Link></div></PublicShell>;
  if (state === "error" || !store) return <PublicShell><div className="store-state page-container" role="alert"><p className="section-kicker">Seller workspace unavailable</p><h1>We couldn’t load your store.</h1><p>{error}</p><Link className="button button--primary" href="/become-a-seller">Seller setup</Link></div></PublicShell>;
  const sellerActive = Boolean(profile?.sellerAccess.hasSellerWorkspace);
  const publicMediaBase = `${process.env.NEXT_PUBLIC_SUPABASE_URL?.replace(/\/+$/, "") ?? ""}/storage/v1/object/public/seller-shop-media/`;
  async function saveStore() {
    if (!store || saving) return;
    setSaving(true); setNotice("");
    try { setStore(await updateOwnStore(store)); setNotice("Shop details saved."); }
    catch (cause) { setNotice(cause instanceof Error ? cause.message : "Shop details could not be saved."); }
    finally { setSaving(false); }
  }
  async function saveMedia(file: File | undefined, kind: "logo" | "banner") {
    if (!file || saving) return;
    setSaving(true); setNotice("");
    try {
      const path = await uploadStoreMedia(file, kind);
      setStore((current) => current ? { ...current, [kind === "logo" ? "logoPath" : "bannerPath"]: path } : current);
      setNotice(`${kind === "logo" ? "Logo" : "Banner"} saved.`);
    } catch (cause) { setNotice(cause instanceof Error ? cause.message : "Shop image could not be saved."); }
    finally { setSaving(false); }
  }
  return <PublicShell><div className="seller-dashboard td-page page-container">
    <header className="seller-dashboard__header"><div><p className="section-kicker">TROVE Seller Dashboard</p><h1>{store.name}</h1><p>Manage your shop, follow recorded performance and keep your catalogue up to date.</p></div><div className="dashboard-primary-actions"><Link className="button button--primary" href="/new-products/sell/new">Create a listing</Link><Link className="button button--secondary" href={`/stores/${store.id}`}>View storefront</Link></div></header>
    <nav className="td-shortcuts" aria-label="Store shortcuts"><Link href="/dashboard/new-products/products"><span className="td-shortcuts__number" aria-hidden="true">01</span><strong>Products</strong><span>Manage your catalogue</span><b aria-hidden="true">↗</b></Link><Link href="/dashboard/new-products/orders"><span className="td-shortcuts__number" aria-hidden="true">02</span><strong>Orders</strong><span>Review and fulfil orders</span><b aria-hidden="true">↗</b></Link><Link href="/dashboard/new-products/analytics?section=audience"><span className="td-shortcuts__number" aria-hidden="true">03</span><strong>Audience</strong><span>Explore observed engagement</span><b aria-hidden="true">↗</b></Link><Link href="/dashboard/new-products/analytics"><span className="td-shortcuts__number" aria-hidden="true">04</span><strong>Analytics</strong><span>Explore commercial results</span><b aria-hidden="true">↗</b></Link></nav>
    <section aria-labelledby="summary-title"><div className="dashboard-section-title"><div><p className="section-kicker">Store overview</p><h2 id="summary-title">At a glance</h2></div><p>Live seller and shop information</p></div><div className="metric-grid td-overview"><Metric kind="identity" label="Seller" value={profile?.displayName ?? "Unavailable"}/><Metric kind="status" label="Store status" value={store.status}/><Metric kind="count" label="Shop sections" value={String(sections.length)}/><Metric kind="status" label="Seller eligibility" value={sellerActive ? "active" : "incomplete"}/></div></section>
    <SellerDashboardAnalyticsPanel data={analytics} loading={analyticsLoading} error={analyticsError} onRetry={() => void loadAnalytics()} onApplyFilters={(filters) => void loadAnalytics(filters)}/>
    <div className="dashboard-columns"><div className="dashboard-stack"><Panel kicker="Store" title="Shop configuration"><div className="setup-fields"><label className="setup-field">Shop name<input value={store.name} maxLength={120} onChange={(event) => setStore({ ...store, name: event.target.value })}/></label><label className="setup-field">Description<textarea value={store.description ?? ""} maxLength={600} onChange={(event) => setStore({ ...store, description: event.target.value })}/></label><label className="setup-field">Public contact<input value={store.publicContact ?? ""} maxLength={80} onChange={(event) => setStore({ ...store, publicContact: event.target.value })}/></label></div><button className="button button--primary" type="button" disabled={saving || !store.name.trim()} onClick={() => void saveStore()}>Save shop details</button></Panel><Panel kicker="Branding" title="Shop images">{store.logoPath && <Image src={`${publicMediaBase}${store.logoPath}`} width={96} height={96} unoptimized alt="Current shop logo"/>}<label className="setup-field">Shop logo<input type="file" accept="image/jpeg,image/png,image/webp" disabled={saving} onChange={(event) => void saveMedia(event.target.files?.[0], "logo")}/></label>{store.bannerPath && <Image src={`${publicMediaBase}${store.bannerPath}`} width={480} height={160} unoptimized alt="Current shop banner"/>}<label className="setup-field">Shop banner<input type="file" accept="image/jpeg,image/png,image/webp" disabled={saving} onChange={(event) => void saveMedia(event.target.files?.[0], "banner")}/></label><p>JPEG, PNG or WebP, up to 5 MB. Shop images are public; never upload identity documents here.</p></Panel><Panel kicker="Organization" title="Shop sections" action={<Link href="/dashboard/new-products/sections">Manage sections</Link>}>{sections.length ? <ul className="dashboard-list">{sections.slice(0, 5).map((section) => <li key={section.id}><strong>{section.name}</strong></li>)}</ul> : <p className="dashboard-empty">No shop sections have been created.</p>}</Panel></div><aside className="dashboard-stack"><Panel kicker="Verification" title="Publication eligibility"><p className="dashboard-empty">Seller workspace access and listing publication are separate. Products must meet the current category and publication requirements.</p></Panel><Panel kicker="Operational data" title="Products and orders"><p className="dashboard-empty">Dashboard analytics use only authorized PostgreSQL records. Missing information remains unavailable rather than being replaced with sample totals.</p></Panel></aside></div>
    {notice && <p role="status" className="management-result">{notice}</p>}
  </div></PublicShell>;
}
function Metric({ label, value, kind }: { label: string; value: string; kind: "identity" | "status" | "count" }) { return <article className={`metric-card td-overview__${kind}`}><span>{label}</span><strong data-state={kind === "status" ? value : undefined}>{value}</strong></article>; }
function Panel({ kicker, title, action, children }: { kicker: string; title: string; action?: React.ReactNode; children: React.ReactNode }) { return <section className="dashboard-panel"><div className="panel-heading"><div><p className="section-kicker">{kicker}</p><h2>{title}</h2></div>{action}</div>{children}</section>; }
