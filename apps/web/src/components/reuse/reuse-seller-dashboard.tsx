"use client";

import Link from "next/link";
import Image from "next/image";
import { usePathname, useRouter } from "next/navigation";
import { useCallback, useEffect, useId, useMemo, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthProfile, readAuthSession, type AuthSession } from "@/lib/auth";
import { getOwnReuseStore, SellerApiError, updateOwnStore, uploadStoreMedia, type SellerStore } from "@/lib/seller-api";
import { reuseOfferEvent } from "@/services/reuse-offers";
import { listReuseDashboardListings, type ReuseManagementCounts } from "@/services/reuse-listing-api";
import { listReuseOfferThreads } from "@/services/reuse-offer-api";
import { listReuseReservations, listSellerReuseOrders, type ReuseOrderListSummary } from "@/services/reuse-commerce-api";
import { getCategoryConfiguration } from "@/services/category-configuration";
import { ReuseAnalyticsPanel } from "./reuse-analytics-panel";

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
      listings: { id: string; title: string; status: string; category: string; createdAt: string; updatedAt: string; lifecycle: "draft" | "published" }[];
      listingCounts: ReuseManagementCounts;
      operations: {
        offers: { open: number; accepted: number } | null;
        reservations: number | null;
        orders: ReuseOrderListSummary | null;
      };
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
      const [configuration, profile, managed] = await Promise.all([getCategoryConfiguration("reuse"), readAuthProfile(), listReuseDashboardListings()]);
      const [offerResult, reservationResult, orderResult] = await Promise.allSettled([
        listReuseOfferThreads("selling", 1, true), listReuseReservations(), listSellerReuseOrders(),
      ]);
      const selectedCategories = configuration.taxonomy.flatMap((parent) =>
        configuration.configuration.categoryIds.includes(parent.id) ? [parent.name] : []);
      const categoryNames = new Map([
        ...configuration.taxonomy.map((item) => [item.id, item.name] as const),
        ...configuration.configuration.customCategories.map((item) => [item.id, item.name] as const),
      ]);
      setState({
        kind: "ready",
        session,
        sellerName: profile?.displayName || session.fullName || session.email,
        eligible: Boolean(profile?.sellerAccess.hasSellerWorkspace),
        store,
        configured: Boolean(configuration.configuration.completedAt),
        categories: selectedCategories,
        listings: managed.items.map((item) => ({ id: item.id, title: item.title, status: item.status,
          category: categoryNames.get(item.categoryId ?? item.customCategoryId ?? "") ?? "Uncategorized",
          createdAt: item.createdAt, updatedAt: item.updatedAt,
          lifecycle: item.status === "draft" ? "draft" as const : "published" as const })),
        listingCounts: managed.counts,
        operations: {
          offers: offerResult.status === "fulfilled" ? { open: offerResult.value.openCount, accepted: offerResult.value.acceptedCount } : null,
          reservations: reservationResult.status === "fulfilled" ? reservationResult.value.sellerActiveCount : null,
          orders: orderResult.status === "fulfilled" ? orderResult.value.summary : null,
        },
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
    active: state.listingCounts.published,
    drafts: state.listingCounts.drafts,
    reserved: state.listingCounts.reserved,
  }), [state.listingCounts]);
  const recent = useMemo(
    () => [...state.listings].sort((a, b) => (b.updatedAt ?? b.createdAt).localeCompare(a.updatedAt ?? a.createdAt)).slice(0, 5),
    [state.listings],
  );

  return (
    <PublicShell>
      <main className="seller-dashboard reuse-dashboard page-container">
        <header className="seller-dashboard__header">
          <div>
            <p className="section-kicker">RELAY Seller Center</p>
            <h1>{state.store.name}</h1>
            <p>Manage your pre-owned listings and review recorded seller activity.</p>
          </div>
          <div className="dashboard-primary-actions">
            {state.configured ? <Link className="button button--primary" href="/reuse/sell/new">Create RELAY listing</Link> : <Link className="button button--primary" href="/dashboard/seller-center/reuse/categories">Configure RELAY</Link>}
            <Link className="button button--secondary" href="/dashboard/reuse/listings">Manage listings</Link>
            <Link className="button button--secondary" href="/dashboard/reuse/listings?section=published">View market benchmarks</Link>
          </div>
        </header>

        <section className="reuse-dashboard__identity" aria-label="RELAY store identity"><div><span>Seller</span><strong>{state.sellerName}</strong></div><div><span>Store status</span><strong>{state.store.status}</strong></div><div><span>Category setup</span><strong>{state.configured ? `${state.categories.length} configured` : "Incomplete"}</strong></div><div><span>Seller access</span><strong>{state.eligible ? "Active" : "Incomplete"}</strong></div></section>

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

        <section aria-labelledby="reuse-summary-title">
          <div className="dashboard-section-title"><div><p className="section-kicker">Listing management</p><h2 id="reuse-summary-title">At a glance</h2></div><Link href="/dashboard/reuse/listings">Manage listings</Link></div>
          <div className="metric-grid reuse-metric-grid">
            <Metric label="Total listings" value={state.listingCounts.all} detail="Current seller records" href="/dashboard/reuse/listings" />
            <Metric label="Published listings" value={summary.active} detail="Active public records" href="/dashboard/reuse/listings?section=published" />
            <Metric label="Draft listings" value={summary.drafts} detail="Private saved drafts" href="/dashboard/reuse/listings?section=drafts" />
            <Metric label="Reserved listings" value={summary.reserved} detail="Reserved is not sold" href="/dashboard/reuse/listings?section=reserved" />
            <Metric label="Sold listings" value={state.listingCounts.sold} detail="Transaction-driven status" href="/dashboard/reuse/listings?section=sold" />
            <Metric label="Deactivated listings" value={state.listingCounts.deactivated} detail="Withdrawn from public view" href="/dashboard/reuse/listings?section=deactivated" />
          </div>
          {Object.values(state.operations).some((value) => value === null) && <p role="status">Some live transaction counts are unavailable. Refresh to retry; unavailable values are shown as —.</p>}
        </section>

        <section aria-labelledby="reuse-operations-title">
          <div className="dashboard-section-title"><div><p className="section-kicker">Persisted transaction activity</p><h2 id="reuse-operations-title">Offers, holds and orders</h2></div><Link href="/dashboard/reuse/orders">Manage orders</Link></div>
          <div className="metric-grid reuse-metric-grid">
            <Metric label="Open negotiations" value={state.operations.offers?.open ?? "—"} detail="Seller-owned professional threads" href="/dashboard/reuse/offers" />
            <Metric label="Accepted negotiations" value={state.operations.offers?.accepted ?? "—"} detail="Agreement, not a sale" href="/dashboard/reuse/offers" />
            <Metric label="Active reservations" value={state.operations.reservations ?? "—"} detail="Exclusive holds, not orders" href="/dashboard/reuse/reservations" />
            <Metric label="Pending payment orders" value={state.operations.orders?.pending ?? "—"} detail="Awaiting verified Sandbox payment" href="/dashboard/reuse/orders" />
            <Metric label="Open orders" value={state.operations.orders?.open ?? "—"} detail="Fulfillment needs attention" href="/dashboard/reuse/orders" />
            <Metric label="Delivery processing" value={state.operations.orders?.processing ?? "—"} detail="Seller-reported shipping progress" href="/dashboard/reuse/orders" />
            <Metric label="Completed orders" value={state.operations.orders?.completed ?? "—"} detail="Delivered or handed over" href="/dashboard/reuse/orders" />
            <Metric label="Cancelled orders" value={state.operations.orders?.cancelled ?? "—"} detail="Recorded cancellations" href="/dashboard/reuse/orders" />
            <Metric label="Cash uncollected" value={state.operations.orders?.cashUncollected ?? "—"} detail="Payment still separate from completion" href="/dashboard/reuse/orders" />
            <Metric label="Payments recorded" value={state.operations.orders?.paymentsRecorded ?? "—"} detail="Sandbox verified or cash recorded" href="/dashboard/reuse/orders" />
          </div>
          {Object.values(state.operations).some((value) => value === null) && <p role="status">Some live transaction counts are unavailable. Refresh to retry; unavailable values are shown as —.</p>}
        </section>

        <ReuseAnalyticsPanel />

        <div className="dashboard-columns">
          <div className="dashboard-stack">
            <Panel kicker="Listings" title="Recent seller records" action={state.configured ? <Link href="/reuse/sell/new">Create listing</Link> : undefined}>
              {recent.length ? <ul className="dashboard-list">{recent.map((item) => <li key={item.id}><div><strong>{item.title || "Untitled listing"}</strong><span>{item.lifecycle === "draft" ? "Draft" : item.status} · {item.category}</span><time dateTime={item.updatedAt ?? item.createdAt}>{date.format(new Date(item.updatedAt ?? item.createdAt))}</time></div><Link href={item.lifecycle === "draft" ? `/reuse/sell/${item.id}/edit` : `/reuse/${item.id}`}>{item.lifecycle === "draft" ? "Continue editing" : "View listing"}</Link></li>)}</ul> : <Empty text="No seller-owned Reuse listings are stored for this account." />}
            </Panel>
          </div>
          <aside className="dashboard-stack">
            <Panel kicker="Offers" title="Offer activity"><p className="dashboard-empty">{state.operations.offers === null ? "Live offer activity is unavailable. Refresh to retry." : state.operations.offers.open ? `${state.operations.offers.open} open professional negotiation${state.operations.offers.open === 1 ? "" : "s"} need a response or buyer action.` : "No open professional negotiations are recorded."} Accepted agreements remain separate from completed orders and payment.</p><Link href="/dashboard/reuse/offers">Review offers</Link></Panel>
            <Panel kicker="Next steps" title="Manage your store" action={<Link href="/dashboard/seller-center/reuse/categories">Categories</Link>}><p className="dashboard-empty">Update your store details and configured RELAY categories as your inventory changes.</p></Panel>
          </aside>
        </div>
        <ReuseShopConfig initial={state.store} configured={state.configured}/>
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
  const dialog = useRef<HTMLDialogElement>(null);
  const heading = useId();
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
  return <section className="reuse-dashboard__settings" id="reuse-shop-configuration" aria-label="Shop settings">
    <div className="reuse-shop-settings__summary"><div><h2>Shop settings</h2><p>Manage your public name, description, contact details and images.</p></div><button className="button button--secondary" type="button" onClick={() => dialog.current?.showModal()}>Edit shop details</button></div>
    <dialog ref={dialog} className="reuse-shop-dialog" aria-labelledby={heading} onCancel={event => { if (saving) event.preventDefault(); }}>
    <header className="reuse-shop-dialog__heading"><div><p className="section-kicker">RELAY Professional</p><h2 id={heading}>Edit shop details</h2></div><button className="button button--secondary" type="button" disabled={saving} onClick={() => dialog.current?.close()}>Close</button></header>
    <form className="reuse-shop-form" onSubmit={(event) => { event.preventDefault(); void save(); }}>
      <p className="reuse-shop-form__intro">These details appear on your public shop. Save to continue to {configured ? "your listings" : "category setup"}.</p>
      <div className="setup-fields reuse-shop-form__fields">
        <label className="setup-field">Shop name<input required disabled={saving} value={store.name} maxLength={120} onChange={(event) => setStore({ ...store, name: event.target.value })}/></label>
        <label className="setup-field">Description<textarea aria-describedby={`${heading}-description-help`} disabled={saving} value={store.description ?? ""} maxLength={600} rows={4} onChange={(event) => setStore({ ...store, description: event.target.value })}/><small id={`${heading}-description-help`}>Describe what your shop sells and what buyers can expect. {(store.description ?? "").length}/600 characters.</small></label>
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
    </dialog>
  </section>;
}
