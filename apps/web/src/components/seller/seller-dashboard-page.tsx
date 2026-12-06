"use client";

import Link from "next/link";
import Image from "next/image";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile, readAuthSession } from "@/lib/auth";
import type { AuthProfile } from "@/lib/auth-api";
import { getOwnSections, getOwnStore, getSellerDraft, updateOwnStore, uploadStoreMedia, type SellerDraft, type SellerStore } from "@/lib/seller-api";
import type { ShopSection } from "@/types/shop-section";

export function SellerDashboardPage() {
  const [store, setStore] = useState<SellerStore | null>(null);
  const [draft, setDraft] = useState<SellerDraft | null>(null);
  const [profile, setProfile] = useState<AuthProfile | null>(null);
  const [sections, setSections] = useState<ShopSection[]>([]);
  const [state, setState] = useState<"loading" | "guest" | "ready" | "error">("loading");
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState("");
  useEffect(() => {
    let active = true;
    void (async () => {
      try {
        const session = await readAuthSession();
        if (!active) return;
        if (!session) { setState("guest"); return; }
        const [ownStore, ownDraft, ownSections, ownProfile] = await Promise.all([getOwnStore(), getSellerDraft(), getOwnSections(), readAuthProfile()]);
        if (!active) return;
        setStore(ownStore); setDraft(ownDraft); setSections(ownSections); setProfile(ownProfile); setState("ready");
      } catch (cause) {
        if (active) { setError(cause instanceof Error ? cause.message : "The seller workspace could not be loaded."); setState("error"); }
      }
    })();
    return () => { active = false; };
  }, []);
  if (state === "loading") return <PublicShell><div className="seller-dashboard page-container"><div className="dashboard-loading" role="status">Loading your seller workspace…</div></div></PublicShell>;
  if (state === "guest") return <PublicShell><div className="store-state page-container"><p className="section-kicker">Seller workspace</p><h1>Sign in to open your dashboard.</h1><Link className="button button--primary" href="/auth/login?next=/dashboard/new-products">Sign in</Link></div></PublicShell>;
  if (state === "error" || !store) return <PublicShell><div className="store-state page-container" role="alert"><p className="section-kicker">Seller workspace unavailable</p><h1>We couldn’t load your store.</h1><p>{error}</p><Link className="button button--primary" href="/become-a-seller">Seller setup</Link></div></PublicShell>;
  const submitted = draft?.status === "submitted";
  const identityStatus = profile?.sellerAccess.identityStatus ?? "unknown";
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
  return <PublicShell><div className="seller-dashboard page-container">
    <header className="seller-dashboard__header"><div><p className="section-kicker">TROVE Seller Dashboard</p><h1>{store.name}</h1><p>Your store configuration and verification status are saved to your account.</p></div><div className="dashboard-primary-actions"><Link className="button button--primary" href="/dashboard/new-products/sections">Manage sections</Link><Link className="button button--secondary" href={`/stores/${store.id}`}>View storefront</Link></div></header>
    <section className="setup-notice"><div><strong>{identityStatus === "accepted" ? "Identity verified" : identityStatus === "requires_changes" ? "Seller corrections requested" : identityStatus === "pending_review" ? "Identity review pending" : "Continue seller setup"}</strong><span>{identityStatus === "accepted" ? "Your identity review is approved. Product publication still requires later category and listing controls." : identityStatus === "requires_changes" ? "Review and resubmit your seller information. Shop access is paused until then." : submitted ? "Your submitted documents await manual review. Public product publication remains unavailable." : "Complete and submit your seller details before managing the shop."}</span></div><Link className="button button--primary" href="/dashboard/seller-center/setup">{submitted ? "View setup" : "Continue setup"}</Link></section>
    <section aria-labelledby="summary-title"><div className="dashboard-section-title"><div><p className="section-kicker">Store overview</p><h2 id="summary-title">At a glance</h2></div><p>Live seller and shop information</p></div><div className="metric-grid"><Metric label="Seller" value={profile?.displayName ?? "Unavailable"}/><Metric label="Store status" value={store.status}/><Metric label="Shop sections" value={String(sections.length)}/><Metric label="Identity review" value={identityStatus.replaceAll("_", " ")}/></div></section>
    <div className="dashboard-columns"><div className="dashboard-stack"><Panel kicker="Store" title="Shop configuration"><div className="setup-fields"><label className="setup-field">Shop name<input value={store.name} maxLength={120} onChange={(event) => setStore({ ...store, name: event.target.value })}/></label><label className="setup-field">Description<textarea value={store.description ?? ""} maxLength={600} onChange={(event) => setStore({ ...store, description: event.target.value })}/></label><label className="setup-field">Public contact<input value={store.publicContact ?? ""} maxLength={80} onChange={(event) => setStore({ ...store, publicContact: event.target.value })}/></label></div><button className="button button--primary" type="button" disabled={saving || !store.name.trim()} onClick={() => void saveStore()}>Save shop details</button></Panel><Panel kicker="Branding" title="Shop images">{store.logoPath && <Image src={`${publicMediaBase}${store.logoPath}`} width={96} height={96} unoptimized alt="Current shop logo"/>}<label className="setup-field">Shop logo<input type="file" accept="image/jpeg,image/png,image/webp" disabled={saving} onChange={(event) => void saveMedia(event.target.files?.[0], "logo")}/></label>{store.bannerPath && <Image src={`${publicMediaBase}${store.bannerPath}`} width={480} height={160} unoptimized alt="Current shop banner"/>}<label className="setup-field">Shop banner<input type="file" accept="image/jpeg,image/png,image/webp" disabled={saving} onChange={(event) => void saveMedia(event.target.files?.[0], "banner")}/></label><p>JPEG, PNG or WebP, up to 5 MB. Shop images are public; never upload identity documents here.</p></Panel><Panel kicker="Organization" title="Shop sections" action={<Link href="/dashboard/new-products/sections">Manage sections</Link>}>{sections.length ? <ul className="dashboard-list">{sections.slice(0, 5).map((section) => <li key={section.id}><strong>{section.name}</strong></li>)}</ul> : <p className="dashboard-empty">No shop sections have been created.</p>}</Panel></div><aside className="dashboard-stack"><Panel kicker="Verification" title="Publication eligibility"><p className="dashboard-empty">Public product publication requires manual identity approval and later product/category controls. This dashboard does not grant publication rights.</p></Panel><Panel kicker="Future workflows" title="Products and orders"><p className="dashboard-empty">Product, order, revenue and performance data are not connected to the backend yet. No totals are available.</p></Panel></aside></div>
    {notice && <p role="status" className="management-result">{notice}</p>}
  </div></PublicShell>;
}
function Metric({ label, value }: { label: string; value: string }) { return <article className="metric-card"><span>{label}</span><strong>{value}</strong></article>; }
function Panel({ kicker, title, action, children }: { kicker: string; title: string; action?: React.ReactNode; children: React.ReactNode }) { return <section className="dashboard-panel"><div className="panel-heading"><div><p className="section-kicker">{kicker}</p><h2>{title}</h2></div>{action}</div>{children}</section>; }
