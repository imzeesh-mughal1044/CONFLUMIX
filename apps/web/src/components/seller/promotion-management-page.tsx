"use client";
import {confirmAction} from "@/components/system/feedback-provider";

import Image from "next/image";
import Link from "next/link";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { PromotionAnalyticsPanel } from "@/components/seller/promotion-analytics-panel";
import { readAuthSession } from "@/lib/auth";
import { getCategoryConfiguration } from "@/services/category-configuration";
import { cancelPromotion, createPromotion, getPromotionHistory, listPromotionProducts, listPromotions,
  previewPromotion, updatePromotion, type PromotionPreview, type PromotionProduct, type PromotionRecord,
  type PromotionWrite } from "@/services/promotion-api";
import type { TaxonomyCategory } from "@/types/category-configuration";

const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 0 });
const dateLabel = (date: string) => new Intl.DateTimeFormat("en-PK", { day: "numeric", month: "short", year: "numeric" }).format(new Date(`${date}T12:00:00`));
const apiBase = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
function flatten(items: TaxonomyCategory[]): TaxonomyCategory[] { return items.flatMap((item) => [item, ...flatten(item.children)]); }
function emptyPromotion(): PromotionWrite {
  const today = new Date(Date.now() + 5 * 60 * 60 * 1000);
  const end = new Date(today); end.setUTCDate(end.getUTCDate() + 7);
  return { id: crypto.randomUUID(), version: 1, name: "", discountType: "percentage", discountValue: 10,
    productIds: [], categoryIds: [], startDate: today.toISOString().slice(0, 10),
    endDate: end.toISOString().slice(0, 10), enabled: true };
}

export function PromotionManagementPage() {
  const [authorized, setAuthorized] = useState<boolean | null>(null);
  const [promotions, setPromotions] = useState<PromotionRecord[]>([]);
  const [products, setProducts] = useState<PromotionProduct[]>([]);
  const [categories, setCategories] = useState<{ id: string; name: string }[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [analyticsRefresh, setAnalyticsRefresh] = useState(0);
  const [filter, setFilter] = useState<"all" | PromotionRecord["status"]>("all");
  const [search, setSearch] = useState(""); const [page, setPage] = useState(1); const [hasMore, setHasMore] = useState(false);
  const [productSearch, setProductSearch] = useState(""); const [productPage, setProductPage] = useState(1);
  const [productHasMore, setProductHasMore] = useState(false);
  const [editing, setEditing] = useState<PromotionWrite | null>(null);
  const [preview, setPreview] = useState<PromotionPreview | null>(null);
  const [busy, setBusy] = useState(false);
  const [history, setHistory] = useState<{ id: string; action: string; createdAt: string }[] | null>(null);
  const [historyId, setHistoryId] = useState<string | null>(null);
  const dialog = useRef<HTMLDialogElement>(null); const submitting = useRef(false);

  const refresh = useCallback(async (term = search, nextPage = page) => {
    try { setLoading(true); setError(null); const result = await listPromotions(term, nextPage);
      setPromotions(result.items); setHasMore(result.hasMore); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Promotions could not be loaded."); }
    finally { setLoading(false); }
  }, [search, page]);
  const loadProducts = useCallback(async (term = productSearch, nextPage = productPage) => {
    try { const result = await listPromotionProducts(term, nextPage);
      setProducts(result.items); setProductHasMore(result.hasMore); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Products could not be loaded."); }
  }, [productSearch, productPage]);
  useEffect(() => { void readAuthSession().then((session) => {
    setAuthorized(Boolean(session));
    if (session) { void listPromotions().then((result) => { setPromotions(result.items); setHasMore(result.hasMore); })
      .catch((cause) => setError(cause instanceof Error ? cause.message : "Promotions could not be loaded."))
      .finally(() => setLoading(false));
      void listPromotionProducts().then((result) => { setProducts(result.items); setProductHasMore(result.hasMore); })
        .catch((cause) => setError(cause instanceof Error ? cause.message : "Products could not be loaded."));
      void getCategoryConfiguration().then((result) => setCategories(flatten(result.taxonomy)
        .filter((category) => result.configuration.categoryIds.includes(category.id))
        .map(({ id, name }) => ({ id, name })))).catch(() => setCategories([])); }
    else setLoading(false);
  }); }, []); // Initial authenticated load; later searches use explicit submit.

  const visible = useMemo(() => promotions.filter((item) => filter === "all" || item.status === filter), [promotions, filter]);
  const productSections = useMemo(() => {
    const groups = new Map<string, { name: string; items: PromotionProduct[] }>();
    for (const product of products) {
      const key = product.sectionId ?? "unassigned";
      if (!groups.has(key)) groups.set(key, { name: product.sectionName, items: [] });
      groups.get(key)!.items.push(product);
    }
    return [...groups.entries()].map(([id, value]) => ({ id, ...value }));
  }, [products]);
  const eligiblePageProducts = products.filter((product) => product.eligible);
  function selectProducts(ids: string[], checked: boolean) {
    if (!editing) return;
    const selected = new Set(editing.productIds);
    ids.forEach((id) => checked ? selected.add(id) : selected.delete(id));
    if (selected.size + editing.categoryIds.length > 100) {
      setError("A promotion supports up to 100 selected products and categories. Narrow your selection.");
      return;
    }
    change({ productIds: [...selected] });
  }
  const counts = useMemo(() => ({ active: promotions.filter((item) => item.status === "active").length,
    scheduled: promotions.filter((item) => item.status === "scheduled").length,
    expired: promotions.filter((item) => item.status === "expired").length,
    disabled: promotions.filter((item) => item.status === "disabled").length }), [promotions]);
  function open(item?: PromotionRecord) {
    setEditing(item ? { id: item.id, version: item.version, name: item.name,
      discountType: item.discountType, discountValue: item.discountValue, productIds: [...item.productIds],
      categoryIds: [...item.categoryIds], startDate: item.startDate, endDate: item.endDate, enabled: item.enabled }
      : emptyPromotion());
    setPreview(null); setError(null); setTimeout(() => dialog.current?.showModal(), 0);
  }
  function close() { dialog.current?.close(); setEditing(null); setPreview(null); }
  function change(patch: Partial<PromotionWrite>) { setEditing((current) => current ? { ...current, ...patch, previewToken: undefined } : null); setPreview(null); }
  async function showPreview() {
    if (!editing || submitting.current) return;
    try { submitting.current = true; setBusy(true); setError(null); setPreview(await previewPromotion(editing)); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "The preview could not be generated."); }
    finally { submitting.current = false; setBusy(false); }
  }
  async function confirm() {
    if (!editing || !preview || submitting.current || !preview.canConfirm) return;
    try { submitting.current = true; setBusy(true); setError(null);
      const value = { ...editing, previewToken: preview.previewToken };
      if (promotions.some((item) => item.id === editing.id)) await updatePromotion(value);
      else await createPromotion(value);
      close(); setMessage("Promotion saved. Prices follow its enabled schedule; base listing prices remain unchanged.");
      await refresh();
      setAnalyticsRefresh((value) => value + 1);
    } catch (cause) { setError(cause instanceof Error ? cause.message : "The promotion could not be saved.");
      if (cause instanceof Error && cause.message.toLowerCase().includes("stale")) setPreview(null); }
    finally { submitting.current = false; setBusy(false); }
  }
  async function deactivate(item: PromotionRecord) {
    if (!await confirmAction(`Deactivate “${item.name}”? Published products will return to their base prices.`)) return;
    try { setError(null); const result = await cancelPromotion(item.id, item.version);
      setMessage(result.alreadyCancelled ? "Promotion was already deactivated." : "Promotion deactivated. Base prices remain unchanged.");
      await refresh(); setAnalyticsRefresh((value) => value + 1); }
    
    catch (cause) { setError(cause instanceof Error ? cause.message : "Deactivation failed."); }
  }
  async function showHistory(id: string) {
    try { setError(null); setHistory(await getPromotionHistory(id)); setHistoryId(id); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "History could not be loaded."); }
  }
  if (authorized === null || loading && authorized === null) return <PublicShell><main className="page-container promotion-page"><div className="management-loading">Loading promotions…</div></main></PublicShell>;
  if (!authorized) return <PublicShell><main className="page-container promotion-page"><div className="management-empty"><h1>Sign in to manage promotions</h1><p>This seller workspace requires your TROVE seller account.</p><Link className="button button--primary" href="/auth/login?next=/dashboard/new-products/promotions">Sign in</Link></div></main></PublicShell>;

  return <PublicShell><main className="page-container promotion-page">
    <header className="promotion-header"><div><p className="section-kicker">TROVE · New Product Marketplace</p><h1>Promotion management</h1><p>Plan discounts, preview every affected price, and avoid overlapping offers.</p></div><div><Link className="button button--secondary" href="/dashboard/new-products">Seller dashboard</Link><button type="button" className="button button--primary" onClick={() => open()}>Create promotion</button></div></header>
    {message && <div className="management-result" role="status">{message}</div>}
    {error && <div className="promotion-error" role="alert">{error}<button type="button" onClick={() => setError(null)} aria-label="Dismiss error">×</button></div>}
    <section className="promotion-summary" aria-label="Status counts on this page">{(["active", "scheduled", "expired", "disabled"] as const).map((status) => <button type="button" key={status} className={filter === status ? "is-selected" : ""} onClick={() => setFilter(filter === status ? "all" : status)}><span>{status} · this page</span><strong>{counts[status]}</strong></button>)}</section>
    <form className="promotion-search" onSubmit={(event) => { event.preventDefault(); setPage(1); void refresh(search, 1); }}><label htmlFor="promotion-search">Search promotions</label><input id="promotion-search" value={search} onChange={(event) => setSearch(event.target.value)} maxLength={80} placeholder="Promotion name"/><button className="button button--secondary">Search</button></form>
    <div className="promotion-list-heading"><div><p className="section-kicker">Your promotions</p><h2>{filter === "all" ? "All promotions" : `${filter} promotions`}</h2></div>{filter !== "all" && <button type="button" onClick={() => setFilter("all")}>Clear filter</button>}</div>
    {loading ? <div className="management-loading" role="status">Loading promotions…</div> : !visible.length ? <section className="management-empty"><h2>{promotions.length ? "No matching promotions on this page" : "No promotions yet"}</h2><p>{promotions.length ? "Choose another filter or page." : "Create a promotion to configure products, dates and a safe discounted price."}</p></section> : <section className="promotion-grid">{visible.map((item) => <article className="promotion-card" key={item.id}><div className="promotion-card__top"><div><span className={`promotion-status promotion-status--${item.status}`}>{item.status}</span><h2>{item.name}</h2></div><strong>{item.discountType === "percentage" ? `${item.discountValue}% off` : `${money.format(item.discountValue)} off`}</strong></div><dl><div><dt>Scope</dt><dd>{item.productIds.length} product{item.productIds.length === 1 ? "" : "s"}, {item.categoryIds.length} categor{item.categoryIds.length === 1 ? "y" : "ies"}</dd></div><div><dt>Dates</dt><dd>{dateLabel(item.startDate)} – {dateLabel(item.endDate)}</dd></div></dl><div className="promotion-card__actions">{item.enabled && item.status !== "expired" && <button type="button" onClick={() => open(item)}>Edit and preview</button>}<button type="button" onClick={() => void showHistory(item.id)}>History</button>{item.enabled && item.status !== "expired" && <button type="button" className="danger-link" onClick={() => void deactivate(item)}>Deactivate</button>}</div>{historyId === item.id && <div className="promotion-history"><h3>Audit history</h3>{history?.length ? <ul>{history.map((entry) => <li key={entry.id}>{entry.action} · {new Date(entry.createdAt).toLocaleString("en-PK")}</li>)}</ul> : <p>No audit events recorded.</p>}</div>}</article>)}</section>}
    <nav className="promotion-pages" aria-label="Promotion pages"><button type="button" disabled={page === 1} onClick={() => { setPage(page - 1); void refresh(search, page - 1); }}>Previous</button><span>Page {page}</span><button type="button" disabled={!hasMore} onClick={() => { setPage(page + 1); void refresh(search, page + 1); }}>Next</button></nav>
    <PromotionAnalyticsPanel refreshKey={analyticsRefresh} />
    <dialog ref={dialog} className="promotion-dialog" onCancel={close}>{editing && <><div className="promotion-dialog__heading"><div><p className="section-kicker">{promotions.some((item) => item.id === editing.id) ? "Edit promotion" : "Create promotion"}</p><h2>{preview ? "Server price preview" : "Promotion details"}</h2></div><button type="button" onClick={close}>Close</button></div>
      {!preview ? <form onSubmit={(event) => { event.preventDefault(); void showPreview(); }}><div className="promotion-fields"><label><span>Promotion name *</span><input required maxLength={80} value={editing.name} onChange={(e) => change({ name: e.target.value })}/></label><fieldset><legend>Discount type *</legend><label><input type="radio" checked={editing.discountType === "percentage"} onChange={() => change({ discountType: "percentage" })}/> Percentage</label><label><input type="radio" checked={editing.discountType === "fixed"} onChange={() => change({ discountType: "fixed" })}/> Fixed amount</label></fieldset><label><span>{editing.discountType === "percentage" ? "Discount (%)" : "Discount (PKR)"} *</span><input required type="number" min="0.01" step="0.01" max={editing.discountType === "percentage" ? 100 : undefined} value={editing.discountValue} onChange={(e) => change({ discountValue: Number(e.target.value) })}/></label><label><span>Start date *</span><input required type="date" value={editing.startDate} onChange={(e) => change({ startDate: e.target.value })}/></label><label><span>End date *</span><input required type="date" min={editing.startDate} value={editing.endDate} onChange={(e) => change({ endDate: e.target.value })}/></label><label className="promotion-enable"><input type="checkbox" checked={editing.enabled} onChange={(e) => change({ enabled: e.target.checked })}/><span>Enable after saving</span></label></div>
        <section className="scope-section"><h3>Applicable products</h3><p>Select published products by store section. Draft and inactive listings remain visible but cannot receive a promotion. Selection across pages is retained.</p><div className="promotion-product-search"><label htmlFor="promotion-product-search">Search products</label><input id="promotion-product-search" value={productSearch} onChange={(e) => setProductSearch(e.target.value)} maxLength={80} placeholder="Title or SKU"/><button type="button" onClick={() => { setProductPage(1); void loadProducts(productSearch, 1); }}>Search</button></div>
          <div className="promotion-select-all"><label><input type="checkbox" disabled={!eligiblePageProducts.length} checked={eligiblePageProducts.length > 0 && eligiblePageProducts.every((item) => editing.productIds.includes(item.id))} onChange={(e) => selectProducts(eligiblePageProducts.map((item) => item.id), e.target.checked)}/><span>Select all eligible listings on this page ({eligiblePageProducts.length})</span></label><span>{editing.productIds.length} selected total</span></div>
          <div className="product-selector">{productSections.map((section) => { const eligible = section.items.filter((item) => item.eligible); return <section className="promotion-product-section" key={section.id}><div className="promotion-product-section__heading"><label><input type="checkbox" disabled={!eligible.length} checked={eligible.length > 0 && eligible.every((item) => editing.productIds.includes(item.id))} onChange={(e) => selectProducts(eligible.map((item) => item.id), e.target.checked)}/><span>{section.name} <small>({section.items.length} listing{section.items.length === 1 ? "" : "s"})</small></span></label><span>Select all in section</span></div><div className="promotion-product-section__items">{section.items.map((product) => <label key={product.id}><input type="checkbox" disabled={!product.eligible} checked={editing.productIds.includes(product.id)} onChange={(e) => selectProducts([product.id], e.target.checked)}/>{product.imageUrl ? <Image src={`${apiBase}${product.imageUrl}`} alt="" width={44} height={44} unoptimized/> : <span className="promotion-thumb-empty" aria-hidden="true"/>}<span><strong>{product.title}</strong><small>{product.sku ?? "No SKU"} · {product.price === null ? "No price" : money.format(product.price)} · {product.quantity ?? 0} in stock · {product.status}{!product.eligible && ` · ${product.reason ?? "Ineligible"}`}</small></span></label>)}</div></section>; })}</div><div className="promotion-pages"><button type="button" disabled={productPage === 1} onClick={() => { setProductPage(productPage - 1); void loadProducts(productSearch, productPage - 1); }}>Previous products</button><span>Page {productPage} · {editing.productIds.length} selected</span><button type="button" disabled={!productHasMore} onClick={() => { setProductPage(productPage + 1); void loadProducts(productSearch, productPage + 1); }}>Next products</button></div></section>
        <section className="scope-section"><h3>Applicable categories</h3><p>Category scope also covers published products added later; price and overlap checks run again when products change.</p><div className="category-selector">{categories.map((category) => <label key={category.id}><input type="checkbox" checked={editing.categoryIds.includes(category.id)} onChange={(e) => change({ categoryIds: e.target.checked ? [...editing.categoryIds, category.id] : editing.categoryIds.filter((id) => id !== category.id) })}/><span>{category.name}</span></label>)}</div></section><div className="dialog-actions"><button type="button" className="button button--secondary" onClick={close}>Cancel</button><button type="submit" className="button button--primary" disabled={busy}>{busy ? "Checking…" : "Preview promotion"}</button></div></form>
        : <div><section className="preview-prices"><h3>Price preview</h3><p>{editing.discountType === "percentage" ? `${editing.discountValue}% off` : `${money.format(editing.discountValue)} off`} · {dateLabel(editing.startDate)} – {dateLabel(editing.endDate)} · {editing.enabled ? "Enabled" : "Save disabled"}</p><p>{preview.items.length} eligible published product{preview.items.length === 1 ? "" : "s"}. Base listing prices are unchanged.</p>{preview.items.map((item) => <article key={item.productId}><div><strong>{item.title}</strong><span>{item.category}</span></div><div><del>{money.format(item.originalPrice)}</del><strong>{money.format(item.discountedPrice)}</strong><small>Save {money.format(item.savings)} · {item.effectivePercent}%</small></div></article>)}</section>{preview.conflicts.length ? <div className="promotion-conflicts" role="alert"><strong>{preview.conflicts.length} overlapping promotion{preview.conflicts.length === 1 ? "" : "s"}</strong>{preview.conflicts.map((conflict) => <p key={conflict.id}>“{conflict.name}” overlaps {conflict.productIds.length} selected product{conflict.productIds.length === 1 ? "" : "s"} from {dateLabel(conflict.startDate)} to {dateLabel(conflict.endDate)}.</p>)}<p>Change the dates or scope, deactivate the other promotion, or save this one disabled. Discounts never stack.</p></div> : <div className="promotion-safe"><strong>No conflicts detected</strong><p>The server will check again when you confirm.</p></div>}<div className="dialog-actions"><button type="button" className="button button--secondary" onClick={() => setPreview(null)}>Back to edit</button><button type="button" className="button button--primary" disabled={busy || !preview.canConfirm} onClick={() => void confirm()}>{busy ? "Saving…" : "Confirm promotion"}</button></div></div>}
    </>}</dialog>
  </main></PublicShell>;
}
