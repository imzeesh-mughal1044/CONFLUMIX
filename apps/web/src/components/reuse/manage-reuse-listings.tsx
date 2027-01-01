"use client";
import {confirmAction} from "@/components/system/feedback-provider";
import {ThemeSelect} from "@/components/system/theme-select";

import Image from "next/image";
import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";
import { AccountWorkspaceIdentity } from "@/components/system/workspace-identity";
import { Icon } from "@/components/public/icons";
import { PublicShell } from "@/components/public/public-shell";
import {SkeletonTable} from "@/components/system/async-state";
import { readAuthSession } from "@/lib/auth";
import { listManagedReuseListings, changeReuseListingStatus, removeReuseDraft, saveReuseCommercialSettings, categoryOptions, getPersonalReuseCategories, ReuseApiError, type ReuseManagementCounts, type ReusePathway } from "@/services/reuse-listing-api";
import { getCategoryConfiguration } from "@/services/category-configuration";
import type { ReuseListing } from "@/types/reuse";
import { reuseConditions } from "@/types/reuse";

const pageSize = 6;
const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 0 });
const date = new Intl.DateTimeFormat("en-PK", { day: "numeric", month: "short", year: "numeric" });
type PageState = "loading" | "permission" | "ready" | "error";

export function ManageReuseListings({ pathway = "professional" }: { pathway?: ReusePathway }) {
  const personal = pathway === "personal";
  const createHref = personal ? "/account/reuse/listings/new" : "/reuse/sell/new";
  const pathname = usePathname();
  const router = useRouter();
  const params = useSearchParams();
  const [state, setState] = useState<PageState>("loading");
  const [records, setRecords] = useState<ReuseListing[]>([]);
  const [categories, setCategories] = useState<{ id: string; name: string }[]>([]);
  const [total, setTotal] = useState(0);
  const [counts, setCounts] = useState<ReuseManagementCounts | null>(null);
  const [commercialSetup, setCommercialSetup] = useState<{ shippingConfigured: boolean; checkoutSetupNeeded: number } | null>(null);
  const [configureId, setConfigureId] = useState("");
  const [paymentChoice, setPaymentChoice] = useState<("cod" | "safepay")[]>([]);
  const [view, setView] = useState<"list" | "grid">("list");
  const [busy, setBusy] = useState("");
  const [notice, setNotice] = useState("");
  const [page, setPage] = useState(1);
  const [sort, setSort] = useState("updated");
  const requestNumber = useRef(0);

  const load = useCallback(async () => {
    try {
      const session = await readAuthSession();
      if (!session) {
        router.replace(`/auth/login?next=${encodeURIComponent(`${pathname}${params.size ? `?${params}` : ""}`)}`);
        return;
      }
      const request = ++requestNumber.current;
      const conditionCode = ({ New: "new", "Like New": "like_new", Good: "good", Fair: "fair", "Needs Repair": "needs_repair", Refurbished: "refurbished" } as Record<string, string>)[params.get("condition") ?? ""];
      const result = await listManagedReuseListings({ section: params.get("section") ?? "all", search: params.get("q") ?? "", categoryId: params.get("category") ?? undefined, condition: conditionCode, minPrice: parseMoney(params.get("min")), maxPrice: parseMoney(params.get("max")), negotiable: params.get("negotiable") === "true" ? true : params.get("negotiable") === "false" ? false : undefined, sort, page, pageSize }, session.email, session.fullName || "Seller", pathway);
      if (request !== requestNumber.current) return;
      setRecords(result.items); setTotal(result.total); setCounts(result.counts);
      setCommercialSetup(result.commercialSetup);
      setState("ready");
    } catch (cause) {
      setState(cause instanceof ReuseApiError && cause.status === 403 ? "permission" : "error");
    }
  }, [params, pathname, router, page, sort, pathway]);

  useEffect(() => {
    queueMicrotask(() => void load());
  }, [load]);
  useEffect(() => { if (personal) getPersonalReuseCategories().then(setCategories).catch(() => {}); else getCategoryConfiguration("reuse").then((config) => setCategories(categoryOptions(config))).catch(() => {}); }, [personal]);

  const query = params.get("q")?.trim() ?? "";
  const status = params.get("section") ?? "all";
  const rawCondition = params.get("condition") ?? "all";
  const condition = reuseConditions.includes(rawCondition as (typeof reuseConditions)[number]) ? rawCondition : "all";
  const category = params.get("category") ?? "all";
  const min = parseMoney(params.get("min"));
  const max = parseMoney(params.get("max"));
  const filtered = records;
  const pageCount = Math.max(1, Math.ceil(total / pageSize));
  const visible = filtered;

  function update(values: Record<string, string | undefined>) {
    const next = new URLSearchParams(params.toString());
    Object.entries(values).forEach(([key, value]) => value && value !== "all" ? next.set(key, value) : next.delete(key));
    setPage(1);
    if (!("page" in values)) next.delete("page");
    router.replace(`${pathname}${next.size ? `?${next}` : ""}`);
  }

  async function act(item: ReuseListing, action: "publish" | "deactivate" | "reactivate" | "sold" | "remove") {
    if (busy || !await confirmAction(action === "remove" ? `Remove the unused draft ${item.title}? This withdraws it from your workspace while preserving its audit record.` : action === "sold" ? `Mark ${item.title} as sold? This is your report, not a verified platform sale.` : `${action} ${item.title}?`)) return;
    setBusy(item.id); setNotice("");
    try { if (action === "remove") await removeReuseDraft(item.id, item.version ?? 1, pathway); else await changeReuseListingStatus(item.id, item.version ?? 1, action, pathway); await load(); setNotice("Listing updated."); }
    catch (cause) { setNotice(cause instanceof Error ? cause.message : "Listing could not be updated."); }
    finally { setBusy(""); }
  }
  const configuring = records.find(item => item.id === configureId);
  function openCommercialSettings(item: ReuseListing) {
    setConfigureId(item.id);
    setPaymentChoice([
      ...(item.paymentMethods?.includes("Cash on Delivery") ? ["cod" as const] : []),
      ...(item.paymentMethods?.includes("Safepay") ? ["safepay" as const] : []),
    ]);
    setNotice("");
  }
  async function saveCommercialSettings() {
    if (!configuring || !commercialSetup?.shippingConfigured || !paymentChoice.length || busy) return;
    setBusy(configuring.id); setNotice("");
    try {
      await saveReuseCommercialSettings(configuring.id, configuring.version ?? 1, paymentChoice);
      setConfigureId("");
      await load();
      setNotice("Delivery payment options saved. Existing reservations and agreed prices were kept.");
    } catch (cause) { setNotice(cause instanceof Error ? cause.message : "Purchase settings could not be saved."); }
    finally { setBusy(""); }
  }

  if (state === "loading") return <PublicShell><div className="reuse-management page-container"><SkeletonTable columns={6} label="Loading your Reuse listings"/></div></PublicShell>;
  if (state === "permission") return <PublicShell><Boundary title={personal ? "Account access required" : "Reuse seller access required"} text={personal ? "This account cannot manage personal RELAY listings." : "This account has not started Reuse seller setup."} href={personal ? "/account/profile" : "/become-a-seller"} action={personal ? "View profile" : "Start seller setup"} /></PublicShell>;
  if (state === "error") return <PublicShell><Boundary title="Listings could not be loaded" text="Saved RELAY listings remain in your account. Try again when the API is available." onRetry={() => { setState("loading"); void load(); }} /></PublicShell>;

  return (
    <PublicShell>
      <main className="reuse-management page-container">
        {personal && <AccountWorkspaceIdentity designation="RELAY Community Listings" inline/>}
        <header className="reuse-management__header">
          <div><p className="section-kicker">{personal ? "Your account · RELAY" : "Reuse Seller Center"}</p><h1>{personal ? "My Listings" : "Manage Reuse Listings"}</h1><p>Search and review only the RELAY listings owned by this {personal ? "account" : "shop"}.</p></div>
          <div className={`reuse-management__header-actions${personal ? " workspace-management-nav" : ""}`}>{!personal && <Link className="button button--secondary" href="/dashboard/reuse/offers">Incoming offers</Link>}{personal && <><Link className="button button--secondary" href="/account/reuse/listings/analytics"><Icon name="chart"/><span>Listing Engagement</span></Link><Link className="button button--secondary" href="/account/reuse/listings/haven"><Icon name="handHeart"/><span>HAVEN Contributions</span></Link><Link className="button button--secondary" href="/reuse/community"><Icon name="compass"/><span>Explore Community</span></Link></>}<Link className="button button--primary" href={createHref}>{personal && <Icon name="packagePlus"/>}<span>{personal ? "Post an Item" : "Create Reuse listing"}</span></Link></div>
        </header>
        {notice && <p className="management-result" role="status">{notice}</p>}
        {!personal && commercialSetup && (!commercialSetup.shippingConfigured || commercialSetup.checkoutSetupNeeded > 0) &&
          <section className="reuse-management-setup" aria-label="Purchase setup needed">
            <h2>Complete RELAY purchase setup</h2>
            <p>{!commercialSetup.shippingConfigured ? "Shipping and delivery terms are missing. Buyers cannot complete COD or Safepay checkout until the seller saves them." : `${commercialSetup.checkoutSetupNeeded} active or reserved listing${commercialSetup.checkoutSetupNeeded === 1 ? "" : "s"} still need seller delivery and COD or Safepay enabled.`}</p>
            <Link className="button button--secondary" href="/dashboard/reuse/shipping">Shipping &amp; Delivery settings</Link>
          </section>}
        {!personal && configuring && <section className="reuse-management-setup" aria-label="Listing payment setup">
          <h2>Checkout methods for {configuring.title}</h2>
          <p>Seller delivery and the selected payment methods will apply to future checkout quotes. Current reservations and agreed merchandise prices remain in place.</p>
          <div className="reuse-management-setup__choices">
            {(["cod", "safepay"] as const).map(value => <label key={value}><input type="checkbox" checked={paymentChoice.includes(value)} onChange={event => setPaymentChoice(current => event.target.checked ? [...current, value] : current.filter(choice => choice !== value))}/>{value === "cod" ? "Cash on Delivery" : "Safepay Sandbox"}</label>)}
          </div>
          {!commercialSetup?.shippingConfigured && <p>Save accurate Shipping &amp; Delivery settings before enabling checkout methods.</p>}
          <div className="reuse-management-setup__actions"><button className="button button--primary" type="button" disabled={!commercialSetup?.shippingConfigured || !paymentChoice.length || Boolean(busy)} onClick={() => void saveCommercialSettings()}>{busy === configuring.id ? "Saving…" : "Save checkout methods"}</button><button className="button button--secondary" type="button" onClick={() => setConfigureId("")}>Cancel</button></div>
        </section>}
        <nav className="management-sections" aria-label="Listing sections">{([['all','All Listings'],['published','Published'],['drafts','Drafts'],...(personal ? [] : [['reserved','Reserved']]),['sold','Sold'],['deactivated','Deactivated']] as [keyof ReuseManagementCounts,string][]).map(([id,label]) => <button key={id} type="button" aria-current={status === id ? "page" : undefined} className={status === id ? "is-active" : ""} onClick={() => update({ section: id === "all" ? undefined : id })}>{label} <span>{counts ? counts[id] : "—"}</span></button>)}</nav>

        <section className="reuse-management-filters" aria-labelledby="listing-filters-title">
          <div className="reuse-management-filters__heading"><div><p className="section-kicker">Find listings</p><h2 id="listing-filters-title">Search and filters</h2></div>{params.size > 0 && <button type="button" onClick={() => router.replace(pathname)}>Clear all</button>}</div>
          <form onSubmit={(event) => { event.preventDefault(); const form = new FormData(event.currentTarget); update({ q: String(form.get("q") ?? "").trim() || undefined, min: String(form.get("min") ?? "").trim() || undefined, max: String(form.get("max") ?? "").trim() || undefined }); }}>
            <label className="is-wide">Search title, category, brand, or model<input name="q" type="search" defaultValue={query} placeholder="Search your Reuse listings" /></label>
            <label>Sort<ThemeSelect value={sort} onChange={(event) => setSort(event.target.value)}><option value="updated">Recently updated</option><option value="newest">Newest created</option><option value="oldest">Oldest created</option><option value="price_asc">Price low to high</option><option value="price_desc">Price high to low</option><option value="title">Title</option></ThemeSelect></label>
            <label>Category<ThemeSelect value={category} onChange={(event) => update({ category: event.target.value })}><option value="all">All categories</option>{categories.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</ThemeSelect></label>
            <label>Condition<ThemeSelect value={condition} onChange={(event) => update({ condition: event.target.value })}><option value="all">All conditions</option>{reuseConditions.map((item) => <option key={item}>{item}</option>)}</ThemeSelect></label>
            <label>Negotiability<ThemeSelect value={params.get("negotiable") ?? "all"} onChange={(event) => update({ negotiable: event.target.value })}><option value="all">Any</option><option value="true">Negotiable</option><option value="false">Fixed price</option></ThemeSelect></label>
            <label>Minimum asking price<input name="min" type="number" min="0" step="1" defaultValue={min ?? ""} /></label>
            <label>Maximum asking price<input name="max" type="number" min="0" step="1" defaultValue={max ?? ""} /></label>
            <button className="button button--secondary" type="submit">Apply search and price</button>
          </form>
        </section>

        <div className="seller-products-toolbar reuse-management-toolbar"><p className="reuse-management-count" role="status">Showing {visible.length} of {total} matching seller listing{total === 1 ? "" : "s"}</p><div className="seller-products-view" role="group" aria-label="Listing view"><button type="button" aria-pressed={view === "list"} className={view === "list" ? "is-active" : ""} onClick={() => setView("list")}><svg aria-hidden="true" viewBox="0 0 20 20" fill="none" stroke="currentColor" strokeWidth="1.7"><path d="M3 5h14M3 10h14M3 15h14" /></svg> List</button><button type="button" aria-pressed={view === "grid"} className={view === "grid" ? "is-active" : ""} onClick={() => setView("grid")}><svg aria-hidden="true" viewBox="0 0 20 20" fill="none" stroke="currentColor" strokeWidth="1.7"><rect x="3" y="3" width="6" height="6" rx="1" /><rect x="11" y="3" width="6" height="6" rx="1" /><rect x="3" y="11" width="6" height="6" rx="1" /><rect x="11" y="11" width="6" height="6" rx="1" /></svg> Grid</button></div></div>

        <section className="reuse-management-results" aria-labelledby="listing-results-title">
          <div className="dashboard-section-title"><div><p className="section-kicker">Current records</p><h2 id="listing-results-title">Your Reuse listings</h2></div><p>Condition, listing status, and availability are separate fields.</p></div>
          {visible.length ? <div className={view === "grid" ? "reuse-management-list reuse-management-list--grid" : "reuse-management-list"}>{visible.map((item) => <ListingRow key={item.id} item={item} onAction={act} onConfigure={openCommercialSettings} busy={busy === item.id} pathway={pathway} />)}</div> : <div className="reuse-management-empty"><h3>{counts?.all ? "No listings match these filters" : "No Reuse listings yet"}</h3><p>{counts?.all ? "Clear or change the active filters to see other seller records." : "Create a draft or published listing to begin managing it here."}</p>{!counts?.all && <Link className="button button--primary" href={createHref}>Create listing</Link>}</div>}
          {total > pageSize && <nav className="reuse-pagination" aria-label="Listing pages"><button type="button" disabled={page === 1} onClick={() => setPage(page - 1)}>Previous</button><span>Page {page} of {pageCount}</span><button type="button" disabled={page === pageCount} onClick={() => setPage(page + 1)}>Next</button></nav>}
        </section>

      </main>
    </PublicShell>
  );
}

function ListingRow({ item, onAction, onConfigure, busy, pathway }: { item: ReuseListing; onAction: (item: ReuseListing, action: "publish" | "deactivate" | "reactivate" | "sold" | "remove") => void; onConfigure: (item: ReuseListing) => void; busy: boolean; pathway: ReusePathway }) {
  const image = item.media[0];
  const editable = item.lifecycle === "draft" || item.status === "Active";
  const needsCommercialSetup = pathway === "professional" && (item.status === "Active" || item.status === "Reserved") && (!item.handoverMethods.includes("Seller-arranged local delivery") || !(item.paymentMethods?.includes("Cash on Delivery") || item.paymentMethods?.includes("Safepay")));
  return <article className="reuse-management-row"><div className="reuse-management-row__image">{image?.type === "image" && image.src ? <Image src={image.src} alt={image.alt} fill sizes="80px" unoptimized /> : <span>No image</span>}</div><div className="reuse-management-row__main"><div><span className="reuse-management-status">{item.lifecycle === "draft" ? "Draft" : item.status === "Removed" ? "Deactivated" : item.status}</span><span>{item.availability}</span></div><h3>{item.title || "Untitled listing"}</h3><p>{item.category} · {item.condition} · {item.negotiable ? "Negotiable" : "Fixed price"}</p>{needsCommercialSetup && <p>Checkout setup needed</p>}</div><dl><div><dt>Asking price</dt><dd>{money.format(item.askingPrice)}</dd></div><div><dt>Listed</dt><dd><time dateTime={item.createdAt}>{date.format(new Date(item.createdAt))}</time></dd></div></dl><div className="reuse-management-row__actions">{(item.status === "Active" || item.status === "Sold") && <Link href={`/reuse/${item.id}`}>View listing</Link>}<Link href={`${pathway === "personal" ? "/account/reuse/listings/analytics" : "/dashboard/reuse/analytics"}?section=audience&listingId=${item.id}`}>View Performance</Link>{item.status === "Active" && <Link href={`/reuse/${item.id}/price-benchmark`}>View market benchmark</Link>}{pathway === "personal" && item.status === "Active" && item.availability === "Available" && <Link href={`/account/reuse/listings/haven?tab=matched&listingId=${item.id}`}>View Matched HAVEN Needs</Link>}{editable ? <Link href={pathway === "personal" ? `/account/reuse/listings/${item.id}/edit` : `/reuse/sell/${item.id}/edit`}>{item.lifecycle === "draft" ? "Continue draft" : "Edit listing"}</Link> : null}{needsCommercialSetup && <button type="button" disabled={busy} onClick={() => onConfigure(item)}>Set checkout methods</button>}{item.lifecycle === "draft" && <><button type="button" disabled={busy} onClick={() => onAction(item, "publish")}>Publish</button><button type="button" disabled={busy} onClick={() => onAction(item, "remove")}>Remove draft</button></>}{item.status === "Active" && <button type="button" disabled={busy} onClick={() => onAction(item, "deactivate")}>Deactivate</button>}{pathway === "personal" && item.status === "Active" && <button type="button" disabled={busy} onClick={() => onAction(item, "sold")}>Mark as Sold</button>}{item.status === "Removed" && <button type="button" disabled={busy} onClick={() => onAction(item, "reactivate")}>Reactivate</button>}</div></article>;
}

function Boundary({ title, text, href, action, onRetry }: { title: string; text: string; href?: string; action?: string; onRetry?: () => void }) {
  return <main className="reuse-dashboard-state page-container"><p className="section-kicker">Reuse Seller Center</p><h1>{title}</h1><p>{text}</p>{href && action ? <Link className="button button--primary" href={href}>{action}</Link> : <button className="button button--primary" type="button" onClick={onRetry}>Try again</button>}</main>;
}

function parseMoney(value: string | null) {
  if (!value?.trim()) return undefined;
  const parsed = Number(value);
  return Number.isFinite(parsed) && parsed >= 0 ? parsed : undefined;
}
