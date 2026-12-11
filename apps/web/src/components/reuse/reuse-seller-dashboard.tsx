"use client";

import Link from "next/link";
import Image from "next/image";
import { usePathname, useRouter } from "next/navigation";
import { useCallback, useEffect, useMemo, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile, readAuthSession, type AuthSession } from "@/lib/auth";
import { getOwnReuseStore, SellerApiError, updateOwnStore, uploadStoreMedia, type SellerStore } from "@/lib/seller-api";
import { readReuseOffers, reuseOfferEvent } from "@/services/reuse-offers";
import { listOwnedReuseListings } from "@/services/reuse-listing-api";
import { getCategoryConfiguration } from "@/services/category-configuration";
import type { ReuseListing, ReuseOffer } from "@/types/reuse";

type DashboardState =
  | { kind: "loading" }
  | { kind: "permission" }
  | {
      kind: "ready";
      session: AuthSession;
      sellerName: string;
      eligible: boolean;
      store: SellerStore;
      configured: boolean;
      categories: string[];
      listings: ReuseListing[];
      offers: ReuseOffer[];
    }
  | { kind: "error" };

const date = new Intl.DateTimeFormat("en-PK", {
  day: "numeric",
  month: "short",
  year: "numeric",
});

export function ReuseSellerDashboard() {
  const pathname = usePathname();
  const router = useRouter();
  const [state, setState] = useState<DashboardState>({ kind: "loading" });

  const load = useCallback(async () => {
    try {
      const session = await readAuthSession();
      if (!session) {
        router.replace(`/auth/login?next=${encodeURIComponent(pathname)}`);
        return;
      }
      let store: SellerStore;
      try { store = await getOwnReuseStore(); } catch (cause) {
        setState(cause instanceof SellerApiError && [403, 404].includes(cause.status) ? { kind: "permission" } : { kind: "error" });
        return;
      }
      const normalized = session.email.toLowerCase();
      const [configuration, profile, listings] = await Promise.all([getCategoryConfiguration("reuse"), readAuthProfile(), listOwnedReuseListings(session.email, session.fullName || "Seller")]);
      const selectedCategories = configuration.taxonomy.flatMap((parent) =>
        configuration.configuration.categoryIds.includes(parent.id) ? [parent.name] : []);
      setState({
        kind: "ready",
        session,
        sellerName: profile?.displayName || session.fullName || session.email,
        eligible: Boolean(profile?.sellerAccess.hasSellerWorkspace),
        store,
        configured: Boolean(configuration.configuration.completedAt),
        categories: selectedCategories,
        listings,
        offers: readReuseOffers().filter(
          (offer) => offer.sellerEmail?.toLowerCase() === normalized,
        ),
      });
    } catch {
      setState({ kind: "error" });
    }
  }, [pathname, router]);

  useEffect(() => {
    queueMicrotask(() => void load());
    const refresh = () => void load();
    window.addEventListener(reuseOfferEvent, refresh);
    window.addEventListener("storage", refresh);
    return () => {
      window.removeEventListener(reuseOfferEvent, refresh);
      window.removeEventListener("storage", refresh);
    };
  }, [load]);

  if (state.kind === "loading") {
    return <PublicShell><div className="route-loading" role="status">Loading your Reuse seller workspace…</div></PublicShell>;
  }
  if (state.kind === "permission") {
    return (
      <PublicShell>
        <main className="reuse-dashboard-state page-container">
          <p className="section-kicker">Reuse Seller Center</p>
          <h1>Reuse seller setup required</h1>
          <p>This account has not started the shared Seller Center setup for Reuse.</p>
          <Link className="button button--primary" href="/become-a-seller">Start Reuse seller setup</Link>
        </main>
      </PublicShell>
    );
  }
  if (state.kind === "error") {
    return (
      <PublicShell>
        <main className="reuse-dashboard-state page-container" role="alert">
          <p className="section-kicker">Reuse Seller Center</p>
          <h1>Dashboard could not be loaded</h1>
          <p>Your browser-local seller records were not changed.</p>
          <button className="button button--primary" type="button" onClick={() => { setState({ kind: "loading" }); void load(); }}>Try again</button>
        </main>
      </PublicShell>
    );
  }

  return <DashboardContent state={state} />;
}

function DashboardContent({ state }: { state: Extract<DashboardState, { kind: "ready" }> }) {
  const summary = useMemo(() => ({
    active: state.listings.filter((item) => (item.lifecycle ?? "published") === "published" && item.status === "Active").length,
    drafts: state.listings.filter((item) => item.lifecycle === "draft").length,
    reserved: state.listings.filter((item) => (item.lifecycle ?? "published") === "published" && item.status === "Reserved").length,
    pendingOffers: state.offers.filter((offer) => offer.status === "pending").length,
  }), [state.listings, state.offers]);
  const recent = useMemo(
    () => [...state.listings].sort((a, b) => (b.updatedAt ?? b.createdAt).localeCompare(a.updatedAt ?? a.createdAt)).slice(0, 5),
    [state.listings],
  );

  return (
    <PublicShell>
      <main className="seller-dashboard reuse-dashboard page-container">
        <header className="seller-dashboard__header">
          <div>
            <p className="section-kicker">Shared Seller Center · Reuse</p>
            <h1>{state.store.name}</h1>
            <p>Manage your saved RELAY listings and review the available seller activity.</p>
          </div>
          <div className="dashboard-primary-actions">
            {state.configured ? <Link className="button button--primary" href="/reuse/sell/new">Create Reuse listing</Link> : <Link className="button button--primary" href="/dashboard/seller-center/reuse/categories">Configure Reuse</Link>}
            <Link className="button button--secondary" href="/reuse">Browse RELAY</Link>
          </div>
        </header>

        <section id="reuse-shop-configuration"><ReuseShopConfig initial={state.store} configured={state.configured}/></section>

        {!state.configured ? (
          <section className="setup-notice" aria-label="Reuse setup incomplete">
            <div><strong>Configure Reuse categories</strong><span>Select at least one supported category before creating a listing.</span></div>
            <Link className="button button--primary" href="/dashboard/seller-center/reuse/categories">Continue setup</Link>
          </section>
        ) : (
          <section className="setup-success" aria-label="Reuse setup configured">
            <div><strong>Reuse category setup configured</strong><span>{state.categories.length} categor{state.categories.length === 1 ? "y" : "ies"} available to this shared seller account.</span></div>
            <Link href="/dashboard/seller-center/reuse/categories">Manage categories</Link>
          </section>
        )}

        <div className="prototype-banner" role="note"><strong>Evidence scope</strong><span>Listing counts use saved RELAY records. Pending offers still come from this browser&apos;s prototype records.</span></div>

        <section aria-labelledby="reuse-summary-title">
          <div className="dashboard-section-title"><div><p className="section-kicker">Seller scope</p><h2 id="reuse-summary-title">At a glance</h2></div><p>Current records for {state.session.email}</p></div>
          <div className="metric-grid reuse-metric-grid">
            <Metric label="Seller" value={state.sellerName} detail="Account profile" />
            <Metric label="Store status" value={state.store.status} detail="Persisted shop record" />
            <Metric label="Seller eligibility" value={state.eligible ? "Active" : "Incomplete"} detail="Shared seller access" />
            <Metric label="Active listings" value={summary.active} detail="Published records in Active state" href="/dashboard/reuse/listings?status=Active" />
            <Metric label="Draft listings" value={summary.drafts} detail="Private saved drafts" href="/dashboard/reuse/listings?status=draft" />
            <Metric label="Reserved listings" value={summary.reserved} detail="Reserved is not sold" href="/dashboard/reuse/listings?status=Reserved" />
            <Metric label="Pending offers" value={summary.pendingOffers} detail="Pending is not completed" />
            <Metric label="Completed transactions" value="Unavailable" detail="No Reuse transaction service" />
            <Metric label="Average days listed" value="Unavailable" detail="No approved completed-period definition" />
          </div>
        </section>

        <div className="dashboard-columns">
          <div className="dashboard-stack">
            <Panel kicker="Listings" title="Recent seller records" action={state.configured ? <Link href="/reuse/sell/new">Create listing</Link> : undefined}>
              {recent.length ? <ul className="dashboard-list">{recent.map((item) => <li key={item.id}><div><strong>{item.title || "Untitled listing"}</strong><span>{item.lifecycle === "draft" ? "Draft" : item.status} · {item.category}</span><time dateTime={item.updatedAt ?? item.createdAt}>{date.format(new Date(item.updatedAt ?? item.createdAt))}</time></div><Link href={item.lifecycle === "draft" ? `/reuse/sell/${item.id}/edit` : `/reuse/${item.id}`}>{item.lifecycle === "draft" ? "Continue editing" : "View listing"}</Link></li>)}</ul> : <Empty text="No seller-owned Reuse listings are stored for this account." />}
            </Panel>
            <Panel kicker="Attention" title="Listing issues and expiry alerts">
              <Empty text="No validation, moderation, or expiry service exists for Reuse listings. No issue or expiry alert is inferred from listing age or draft state." />
            </Panel>
          </div>
          <aside className="dashboard-stack">
            <Panel kicker="Offers" title="Offer activity">
              {summary.pendingOffers ? <p className="dashboard-empty"><strong>{summary.pendingOffers}</strong> pending offer{summary.pendingOffers === 1 ? "" : "s"} recorded for this seller. A seller-wide offer-management route is not implemented; open an offer from its existing private status link.</p> : <Empty text="No pending seller offers are recorded in this browser." />}
            </Panel>
            <Panel kicker="Transactions" title="Reservations and handovers"><Empty text="No authoritative Reuse reservation, completed transaction, schedule, or handover activity is available." /></Panel>
            <Panel kicker="Analytics" title="Reuse performance" action={<Link href="/dashboard/reuse/analytics">View evidence</Link>}><Empty text="Transaction-dependent and undefined metrics remain unavailable. The analytics page shows traceable listing and asking-price evidence only." /></Panel>
            <Panel kicker="Activity" title="Event history"><Empty text="There is no Reuse activity-event service. Listing records above use their stored timestamps; no sale or handover events are fabricated." /></Panel>
          </aside>
        </div>
      </main>
    </PublicShell>
  );
}

function Metric({ label, value, detail, href }: { label: string; value: number | string; detail: string; href?: string }) {
  const content = <><span>{label}</span><strong className={typeof value === "string" ? "is-unavailable" : ""}>{value}</strong><small>{detail}</small></>;
  return <article className="metric-card">{href ? <Link href={href}>{content}</Link> : content}</article>;
}
function Panel({ kicker, title, action, children }: { kicker: string; title: string; action?: React.ReactNode; children: React.ReactNode }) {
  return <section className="dashboard-panel"><div className="panel-heading"><div><p className="section-kicker">{kicker}</p><h2>{title}</h2></div>{action}</div>{children}</section>;
}
function Empty({ text }: { text: string }) {
  return <p className="dashboard-empty">{text}</p>;
}

function ReuseShopConfig({ initial, configured }: { initial: SellerStore; configured: boolean }) {
  const router = useRouter();
  const [store, setStore] = useState(initial);
  const [saving, setSaving] = useState(false);
  const [feedback, setFeedback] = useState<{ kind: "success" | "error"; text: string } | null>(null);
  const mediaBase = `${process.env.NEXT_PUBLIC_SUPABASE_URL?.replace(/\/+$/, "") ?? ""}/storage/v1/object/public/seller-shop-media/`;
  async function save() {
    if (saving || !store.name.trim()) return;
    setSaving(true); setFeedback(null);
    try {
      await updateOwnStore(store, "reuse");
      const persisted = await getOwnReuseStore();
      if (persisted.name !== store.name.trim() || (persisted.description ?? "") !== (store.description ?? "").trim() || (persisted.publicContact ?? "") !== (store.publicContact ?? "").trim())
        throw new Error("The shop update could not be verified. Please try again.");
      setStore(persisted);
      setFeedback({ kind: "success", text: "RELAY shop details saved. Opening the next step…" });
      router.push(configured ? "/dashboard/reuse/listings" : "/dashboard/seller-center/reuse/categories");
    }
    catch (cause) { setFeedback({ kind: "error", text: cause instanceof Error ? cause.message : "Shop details could not be saved." }); }
    finally { setSaving(false); }
  }
  async function image(file: File | undefined, kind: "logo" | "banner") {
    if (!file) return;
    setSaving(true); setFeedback(null);
    try {
      const path = await uploadStoreMedia(file, kind, "reuse");
      setStore((current) => ({ ...current, [kind === "logo" ? "logoPath" : "bannerPath"]: path }));
      setFeedback({ kind: "success", text: `${kind === "logo" ? "Logo" : "Banner"} saved.` });
    } catch (cause) { setFeedback({ kind: "error", text: cause instanceof Error ? cause.message : "Shop image could not be saved." }); }
    finally { setSaving(false); }
  }
  return <Panel kicker="Store" title="RELAY shop configuration">
    <form className="reuse-shop-form" onSubmit={(event) => { event.preventDefault(); void save(); }}>
      <p className="reuse-shop-form__intro">Keep your public shop details current. Save to continue to {configured ? "your listings" : "category setup"}.</p>
      <div className="setup-fields reuse-shop-form__fields">
        <label className="setup-field">Shop name<input required disabled={saving} value={store.name} maxLength={120} onChange={(event) => setStore({ ...store, name: event.target.value })}/></label>
        <label className="setup-field">Description<textarea disabled={saving} value={store.description ?? ""} maxLength={600} rows={4} onChange={(event) => setStore({ ...store, description: event.target.value })}/></label>
        <label className="setup-field">Public contact<input disabled={saving} value={store.publicContact ?? ""} maxLength={80} onChange={(event) => setStore({ ...store, publicContact: event.target.value })}/></label>
      </div>
      <div className="reuse-shop-form__media">
        <h3>Shop images <span>Optional</span></h3>
        <div className="setup-fields">
          <label className="setup-field">Shop logo{store.logoPath && <Image src={`${mediaBase}${store.logoPath}`} width={96} height={96} unoptimized alt="Current RELAY shop logo"/>}<input type="file" accept="image/jpeg,image/png,image/webp" disabled={saving} onChange={(event) => void image(event.target.files?.[0], "logo")}/></label>
          <label className="setup-field">Shop banner{store.bannerPath && <Image src={`${mediaBase}${store.bannerPath}`} width={240} height={80} unoptimized alt="Current RELAY shop banner"/>}<input type="file" accept="image/jpeg,image/png,image/webp" disabled={saving} onChange={(event) => void image(event.target.files?.[0], "banner")}/></label>
        </div>
        <p>Shop images are public. Use JPEG, PNG or WebP files up to 5 MB. Do not upload identity documents.</p>
      </div>
      {feedback && <p className={`reuse-shop-form__feedback is-${feedback.kind}`} role={feedback.kind === "error" ? "alert" : "status"}>{feedback.text}</p>}
      <div className="reuse-shop-form__actions"><button className="button button--primary" type="submit" disabled={saving || !store.name.trim()}>{saving ? "Saving…" : `Save and continue to ${configured ? "listings" : "categories"}`}</button></div>
    </form>
  </Panel>;
}
