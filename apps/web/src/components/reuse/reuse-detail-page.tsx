"use client";
import {DetailEngagement} from "@/components/system/engagement-observer";
import {ThemeSelect} from "@/components/system/theme-select";

import Image from "next/image";
import Link from "next/link";
import { useCallback, useEffect, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { Icon } from "@/components/public/icons";
import { PublicShell } from "@/components/public/public-shell";
import { SaveItemButton } from "@/components/account/save-item-button";
import { getPublicReuseDetail, getRelatedPublicReuse, reportCommunityListing } from "@/services/public-reuse-api";
import { readAuthSession } from "@/lib/auth";
import { getReusePriceBenchmark, type ReuseBenchmarkResult } from "@/services/reuse-benchmark";
import type { ReuseListing } from "@/types/reuse";
import { ReuseCard } from "./reuse-card";
import { addReuseCartItem, createDirectReuseReservation, listReuseReservations, type ReuseReservation } from "@/services/reuse-commerce-api";

const money = new Intl.NumberFormat("en-PK", {
  style: "currency",
  currency: "PKR",
  maximumFractionDigits: 0,
});
const date = new Intl.DateTimeFormat("en-PK", {
  day: "numeric",
  month: "short",
  year: "numeric",
  timeZone: "UTC",
});

function ReuseBenchmarkSummary({ item }: { item: ReuseListing }) {
  const [result, setResult] = useState<ReuseBenchmarkResult | null>(null);
  const [state, setState] = useState<"loading" | "ready" | "error">("loading");
  useEffect(() => {
    let active = true;
    void getReusePriceBenchmark(item).then(value => {
      if (active) { setResult(value); setState("ready"); }
    }).catch(() => { if (active) setState("error"); });
    return () => { active = false; };
  }, [item]);
  return <section className="reuse-detail-section reuse-benchmark-summary">
    <div className="reuse-detail-section__heading"><div>
      <p className="section-kicker">RELAY price evidence</p><h2>Comparable asking-price evidence</h2>
    </div></div>
    {state === "loading" && <p role="status">Checking comparable prices…</p>}
    {state === "error" && <p role="status">Price evidence is temporarily unavailable.</p>}
    {state === "ready" && result?.status === "insufficient" &&
      <p role="status">Reliable range unavailable: {result.comparableCount ?? 0} comparable asking prices. At least {result.minimumCount} are required.</p>}
    {state === "ready" && result?.status === "available" && <div>
      <strong>{money.format(result.lowerBound)}–{money.format(result.upperBound)}</strong>
      <p>Middle 50% of {result.comparableCount} comparable active asking prices; median {money.format(result.statistics.median)}.
        Your listing asks {money.format(item.askingPrice)} ({result.statistics.askingPercentageDifferenceFromMedian == null ? "Unavailable" : `${result.statistics.askingPercentageDifferenceFromMedian}%`} from the median).</p>
      <p>CONFLUMIX listing observations only. This is not a completed-sale valuation.</p>
    </div>}
    <Link className="button button--secondary" href={`/reuse/${item.id}/price-benchmark`}>
      View detailed price analysis
    </Link>
  </section>;
}

export function ReuseDetailPage({ itemId }: { itemId: string }) {
  const router = useRouter();
  const [item, setItem] = useState<ReuseListing | null>(null);
  const [related, setRelated] = useState<ReuseListing[]>([]);
  const [state, setState] = useState<"loading" | "ready" | "missing" | "error">(
    "loading",
  );
  const [mediaIndex, setMediaIndex] = useState(0);
  const [viewerOpen, setViewerOpen] = useState(false);
  const viewerCloseRef = useRef<HTMLButtonElement>(null);
  const [failedMedia, setFailedMedia] = useState<string[]>([]);
  const [purchaseBusy,setPurchaseBusy]=useState<"reserve"|"cart"|null>(null);
  const [purchaseError,setPurchaseError]=useState("");
  const [myReservation,setMyReservation]=useState<ReuseReservation|null>(null);
  const [reportOpen,setReportOpen]=useState(false);
  const [reportReason,setReportReason]=useState<"fraud"|"misleading"|"inappropriate"|"other">("misleading");
  const [reportDetails,setReportDetails]=useState("");
  const [reportBusy,setReportBusy]=useState(false);
  const [reportNotice,setReportNotice]=useState("");
  const load = useCallback(async () => {
    if (!/^[0-9a-f-]{36}$/i.test(itemId)) {
      setState("missing");
      return;
    }
    setState("loading");
    try {
      const result = await getPublicReuseDetail(itemId);
      if (!result || result.status === "Removed") {
        setState("missing");
        return;
      }
      setItem(result);

      if(result.status==="Reserved")
        void listReuseReservations().then(value=>setMyReservation(value.items.find(entry=>
          entry.listingId===result.id&&entry.status==="active"&&entry.role==="buyer")??null)).catch(()=>setMyReservation(null));
      else setMyReservation(null);
      setRelated(await getRelatedPublicReuse(result.id));
      setMediaIndex(0);
      setFailedMedia([]);
      setState("ready");
    } catch {
      setState("error");
    }
  }, [itemId]);
  useEffect(() => {
    queueMicrotask(() => void load());
  }, [load]);
  useEffect(() => {
    if (!viewerOpen) return;
    viewerCloseRef.current?.focus();
    const close = (event: KeyboardEvent) => {
      if (event.key === "Escape") setViewerOpen(false);
    };
    window.addEventListener("keydown", close);
    return () => window.removeEventListener("keydown", close);
  }, [viewerOpen]);
  if (state === "loading")
    return (
      <PublicShell>
        <DetailState
          title="Loading Reuse listing…"
          text="Retrieving the selected RELAY listing."
          loading
        />
      </PublicShell>
    );
  if (state === "missing")
    return (
      <PublicShell>
        <DetailState
          title="Reuse listing unavailable"
          text="The identifier is invalid, the listing does not exist, or it is not publicly available."
        />
      </PublicShell>
    );
  if (state === "error")
    return (
      <PublicShell>
        <DetailState
          title="We could not load this listing"
          text="The listing service did not respond. Your selected identifier has been preserved."
          retry={() => void load()}
        />
      </PublicShell>
    );
  if (!item) return null;
  const media = item.media.filter((entry) => !failedMedia.includes(entry.id));
  const activeIndex = Math.min(mediaIndex, Math.max(media.length - 1, 0));
  const activeMedia = media[activeIndex];
  const canOffer =
    item.status === "Active" &&
    item.availability === "Available" &&
    item.negotiable && !item.demo && item.sellerPathway === "professional" &&
    item.commercialReady===true;
  const canPurchase=item.status==="Active"&&item.availability==="Available"&&
    item.sellerPathway==="professional"&&item.commercialReady===true&&!item.demo;
  async function purchase(action:"reserve"|"cart"){
    if(!canPurchase||purchaseBusy)return;
    setPurchaseBusy(action);setPurchaseError("");
    try{
      if(action==="cart"){
        await addReuseCartItem(item!.id,1);router.push("/cart");
      }else{
        const hold=await createDirectReuseReservation(item!.id,1);
        router.push(`/reuse/reservations/${encodeURIComponent(hold.id)}`);
      }
    }catch(cause){
      if((cause as {status?:number}).status===401){router.push(`/auth/login?next=${encodeURIComponent(`/reuse/${item!.id}`)}`);return;}
      setPurchaseError(cause instanceof Error?cause.message:"The purchase action could not be completed.");
      void load();
    }finally{setPurchaseBusy(null);}
  }
  return (
    <PublicShell><DetailEngagement entityType="reuse_listing" entityId={item.id}/>
      <div className="reuse-page reuse-detail-page">
        <div className="page-container">
          <nav className="reuse-detail-breadcrumb" aria-label="Breadcrumb">
            <Link href="/">Home</Link>
            <Icon name="chevron" size={14} />
            <Link href="/reuse">Reuse</Link>
            <Icon name="chevron" size={14} />
            <Link
              href={`${item.sellerPathway === "personal" ? "/reuse/community" : "/reuse/browse"}?category=${encodeURIComponent(item.category)}`}
            >
              {item.category}
            </Link>
            <Icon name="chevron" size={14} />
            <span aria-current="page">{item.title}</span>
          </nav>
          <section className="reuse-detail-overview">
            <div className="reuse-gallery">
              <div className="reuse-gallery__main">
                {activeMedia?.type === "video" ? <video className="reuse-gallery__video" src={activeMedia.src} controls preload="metadata" aria-label={activeMedia.alt} /> : activeMedia ? (
                  <button
                    className="reuse-gallery__expand"
                    type="button"
                    onClick={() => setViewerOpen(true)}
                    aria-label={`View full image: ${activeMedia.alt}`}
                  >
                    <Image
                      key={activeMedia.id}
                      src={activeMedia.src}
                      alt={activeMedia.alt}
                      fill
                      unoptimized={!item.demo}
                      priority
                      sizes="(max-width: 820px) calc(100vw - 36px), 52vw"
                      onError={() =>
                        setFailedMedia((current) => [...current, activeMedia.id])
                      }
                    />
                    <span>View larger</span>
                  </button>
                ) : (
                  <div className="reuse-gallery__missing">
                    <Icon name="package" size={44} />
                    <strong>Image unavailable</strong>
                    <span>The listing remains readable without media.</span>
                  </div>
                )}
                {item.demo && <b>Demo listing</b>}
                {media.length > 1 && (
                  <>
                    <button
                      className="product-gallery__arrow product-gallery__arrow--previous"
                      type="button"
                      aria-label="Previous listing image"
                      onClick={() => setMediaIndex((index) => (index - 1 + media.length) % media.length)}
                    >
                      ‹
                    </button>
                    <button
                      className="product-gallery__arrow product-gallery__arrow--next"
                      type="button"
                      aria-label="Next listing image"
                      onClick={() => setMediaIndex((index) => (index + 1) % media.length)}
                    >
                      ›
                    </button>
                    <span className="product-gallery__count" aria-live="polite">
                      {activeIndex + 1} / {media.length}
                    </span>
                  </>
                )}
              </div>
              {media.length > 1 && (
                <div className="reuse-gallery__thumbnails" aria-label="Listing photos">
                  {media.map((photo, index) => (
                    <button
                      key={photo.id}
                      type="button"
                      className={index === activeIndex ? "is-active" : ""}
                      aria-label={`Show image ${index + 1} of ${media.length}`}
                      aria-pressed={index === activeIndex}
                      onClick={() => setMediaIndex(index)}
                    >
                      {photo.type === "video" ? <span className="reuse-video-thumb">Video</span> : <Image src={photo.src} alt="" fill unoptimized={!item.demo} sizes="88px" />}
                    </button>
                  ))}
                </div>
              )}
            </div>
            <article className="reuse-detail-summary">
              <p className="section-kicker">{item.sellerPathway === "personal" ? "Community Listing" : "Professional Seller"} · {item.category}</p>
              <h1>{item.title}</h1>
              <div className="reuse-detail__price">
                <strong>{money.format(item.askingPrice)}</strong>
                {item.previousAskingPrice && (
                  <del>{money.format(item.previousAskingPrice)}</del>
                )}
              </div>
              <p className="reuse-negotiability">
                {item.negotiable
                  ? "Seller has marked the asking price as negotiable."
                  : "Seller has marked the asking price as fixed."}
              </p>
              <div className="reuse-state-grid">
                <StateFact label="Product condition" value={item.condition} />
                <StateFact label="Listing status" value={item.status} />
                <StateFact label="Availability" value={item.availability} />
                <StateFact label="Classification" value={item.classification} />
              </div>
              <div className="reuse-detail-actions">
                <SaveItemButton mode="reuse" itemId={item.id} returnPath={`/reuse/${item.id}`} />
                {item.sellerPathway==="professional"&&item.status==="Active"&&!item.commercialReady&&
                  <p role="status">The seller is completing RELAY delivery and payment setup. Purchase options will appear when eligible.</p>}
                {canPurchase&&<><Link className="button button--primary" href={`/reuse/checkout?listingId=${encodeURIComponent(item.id)}`}>Buy Now</Link>
                  <button className="button button--secondary" type="button" disabled={purchaseBusy!==null}
                    onClick={()=>void purchase("reserve")}>{purchaseBusy==="reserve"?"Reserving…":"Reserve for 24 hours"}</button>
                  <button className="button button--secondary" type="button" disabled={purchaseBusy!==null}
                  onClick={()=>void purchase("cart")}>{purchaseBusy==="cart"?"Adding…":"Add to Cart"}</button></>}
                {myReservation&&<Link className="button button--primary" href={`/reuse/reservations/${myReservation.id}`}>
                  View your reservation</Link>}
                {item.sellerPathway === "personal" && item.status === "Active" && item.contact && <div data-intelligence-contact={item.id} className="reuse-community-contact" aria-label="Contact this item owner">
                  {item.contact.whatsapp && <a className="button button--primary" href={`https://wa.me/${item.contact.whatsapp.replace(/\D/g, "")}?text=${encodeURIComponent(`Hi, I am interested in ${item.title}: /reuse/${item.id}`)}`} target="_blank" rel="noopener noreferrer">Contact on WhatsApp</a>}
                  {item.contact.phone && <a className="button button--secondary" href={`tel:${item.contact.phone}`}>Call Seller</a>}
                  {item.contact.email && <a className="button button--secondary" href={`mailto:${encodeURIComponent(item.contact.email)}?subject=${encodeURIComponent(`RELAY enquiry: ${item.title}`)}`}>Send Email</a>}
                </div>}
                {canOffer ? (
                  <Link
                    className="button button--primary"
                    href={`/reuse/${item.id}/offer`}
                  >
                    Negotiate price
                  </Link>
                ) : item.sellerPathway === "professional" && item.negotiable && item.status==="Active" ? (
                  <button
                    className="button button--primary"
                    type="button"
                    disabled
                    title="Offers are unavailable while this item cannot be purchased"
                  >
                    Offers unavailable
                  </button>
                ) : null}
                <Link className="button button--secondary" href={`/reuse/${item.id}/price-benchmark`}>
                  Price benchmark
                </Link>
                {item.sellerPathway === "professional" && <Link className="button button--secondary" href={`/reuse/${item.id}/reviews`}>
                  Verified reviews
                </Link>}
                {item.sellerPathway === "personal" && <button type="button" className="button button--secondary" onClick={() => void readAuthSession().then(session => session ? setReportOpen(true) : router.push(`/auth/login?next=${encodeURIComponent(`/reuse/${item.id}`)}`))}>Report Listing</button>}
              </div>
              {reportOpen && item.sellerPathway === "personal" && <form className="reuse-community-report" onSubmit={event => {event.preventDefault();setReportBusy(true);setReportNotice("");void reportCommunityListing(item.id,reportReason,reportDetails).then(()=>{setReportNotice("Report received for review.");setReportOpen(false)}).catch(error=>setReportNotice(error instanceof Error?error.message:"Report failed.")).finally(()=>setReportBusy(false))}}>
                <label>Reason<ThemeSelect value={reportReason} onChange={event=>setReportReason(event.target.value as typeof reportReason)}><option value="fraud">Fraud or scam</option><option value="misleading">Misleading information</option><option value="inappropriate">Inappropriate content</option><option value="other">Other concern</option></ThemeSelect></label>
                <label>Details (optional)<textarea maxLength={400} value={reportDetails} onChange={event=>setReportDetails(event.target.value)} /></label>
                <div><button type="submit" className="button button--primary" disabled={reportBusy}>{reportBusy?"Submitting…":"Submit report"}</button><button type="button" className="button button--secondary" onClick={()=>setReportOpen(false)}>Cancel</button></div>
              </form>}
              {reportNotice && <p role="status">{reportNotice}</p>}
              {purchaseError&&<p className="field-error" role="alert">{purchaseError}</p>}
              <p className="reuse-action-note">
                {item.status==="Reserved"?"This item is temporarily held for a buyer. New purchases and offers are unavailable.":
                 item.status==="Sold"?"This item has sold; its details remain visible as history.":
                 item.sellerPathway==="personal"?"Discuss price directly using an owner-selected contact method. CONFLUMIX does not process community payments or arrange handover.":
                 "Buy Now and Add to Cart do not reserve this item. Use Reserve for 24 hours for an exclusive hold; checkout verifies availability and price."}
              </p>
            </article>
          </section>
          <section className="reuse-detail-section reuse-detail-description-section">
            <p className="section-kicker">About this item</p>
            <h2>Seller description</h2>
            <p className="reuse-detail-description">{item.description}</p>
          </section>
          <section className="reuse-detail-section reuse-detail-columns">
            <div>
              <p className="section-kicker">Item details</p>
              <h2>Specifications and disclosures</h2>
              <DetailList item={item} />
            </div>
            <div>
              <h2>Category attributes</h2>
              {item.attributes.length ? (
                <dl className="reuse-specs">
                  {item.attributes.map((attribute) => (
                    <div key={attribute.label}>
                      <dt>{attribute.label}</dt>
                      <dd>{attribute.value}</dd>
                    </div>
                  ))}
                </dl>
              ) : (
                <p className="reuse-detail-empty">
                  No structured attributes were supplied.
                </p>
              )}
              <h2 className="reuse-subheading">Known defects or damage</h2>
              {item.defects?.length ? (
                <ul className="reuse-disclosure-list">
                  {item.defects.map((defect) => (
                    <li key={defect}>{defect}</li>
                  ))}
                </ul>
              ) : (
                <p className="reuse-detail-empty">
                  The seller disclosed no known defects in this listing.
                  This is not an independent inspection.
                </p>
              )}
            </div>
          </section>
          <section className="reuse-detail-section">
            <div className="reuse-detail-section__heading">
              <div>
                <p className="section-kicker">Seller disclosures</p>
                <h2>Repair and refurbishment history</h2>
              </div>
              <p>
                Entries are supplied by the seller and are not
                independently verified.
              </p>
            </div>
            {item.repairHistory.length ? (
              <ol className="reuse-timeline">
                {item.repairHistory.map((entry) => (
                  <li key={entry.id}>
                    <time dateTime={entry.date}>{formatDate(entry.date)}</time>
                    <div>
                      <span>{entry.type}</span>
                      <h3>{entry.component}</h3>
                      <p>{entry.notes}</p>
                      <small>
                        Parts warranty: {entry.partsWarranty ?? "Not provided"}
                      </small>
                    </div>
                  </li>
                ))}
              </ol>
            ) : (
              <p className="reuse-detail-empty">
                No repair or refurbishment history was supplied for this
                listing.
              </p>
            )}
          </section>
          <section className="reuse-detail-section">
            <div className="reuse-detail-section__heading">
              <div>
                <p className="section-kicker">Asking-price record</p>
                <h2>Price history</h2>
              </div>
              <p>
                These are asking prices, not completed sale prices or market
                benchmarks.
              </p>
            </div>
            {item.priceHistory.length ? (
              <ol className="reuse-price-history">
                {item.priceHistory.map((entry, index) => (
                  <li key={entry.id}>
                    <span>
                      {index === item.priceHistory.length - 1
                        ? "Current asking price"
                        : "Previous asking price"}
                    </span>
                    <strong>{money.format(entry.askingPrice)}</strong>
                    <time dateTime={entry.changedAt}>
                      {formatDate(entry.changedAt)}
                    </time>
                  </li>
                ))}
              </ol>
            ) : (
              <p className="reuse-detail-empty">
                No asking-price changes were recorded.
              </p>
            )}
          </section>
          <ReuseBenchmarkSummary item={item} />
          <section className="reuse-detail-section reuse-seller-location">
            <div>
              <p className="section-kicker">Public seller information</p>
              {item.sellerPathway === "personal" && item.sellerPhotoUrl && <Image className="reuse-seller-avatar" src={item.sellerPhotoUrl} alt="" width={56} height={56} unoptimized />}
              <h2>{item.sellerName}</h2>
              {item.sellerUserId && <Link href={`/users/${item.sellerUserId}`}>View public seller profile</Link>}
              <dl className="reuse-specs">
                <div>
                  <dt>Seller type</dt>
                  <dd>{item.sellerPathway === "personal" ? "Community member" : item.sellerType}</dd>
                </div>
                {item.sellerPathway === "professional" && <div>
                  <dt>Verification state</dt>
                  <dd>{item.sellerVerification}</dd>
                </div>}
                <div>
                  <dt>Public location</dt>
                  <dd>{[item.communityArea,item.communityCity,item.communityRegion].filter(Boolean).join(", ") || item.locality}</dd>
                </div>
              </dl>
              {item.sellerPathway === "professional" && <p className="reuse-verification-note">
                Verification is a manual or simulated prototype state. It is not
                government verification, product certification, or a transaction
                guarantee.
              </p>}
            </div>
            {item.sellerPathway === "professional" && <div>
              <p className="section-kicker">Handover context</p>
              <h2>Location and method</h2>
              {item.handoverMethods.length ? (
                <ul className="reuse-disclosure-list">
                  {item.handoverMethods.map((method) => (
                    <li key={method}>{method}</li>
                  ))}
                </ul>
              ) : (
                <p className="reuse-detail-empty">
                  No handover or delivery method was provided.
                </p>
              )}
              {Boolean(item.paymentMethods?.length) && (
                <div className="reuse-seller-note">
                  <strong>Seller-declared payment options</strong>
                  <p>{item.paymentMethods?.join(" · ")}</p>
                  <p>Checkout presents only methods enabled for this item and fulfillment choice.</p>
                </div>
              )}
              {item.sellerNotes && (
                <div className="reuse-seller-note">
                  <strong>Seller note</strong>
                  <p>{item.sellerNotes}</p>
                </div>
              )}
            </div>}
          </section>
          {related.length > 0 && (
            <section className="reuse-detail-section">
              <div className="reuse-detail-section__heading">
                <div>
                  <p className="section-kicker">Same category</p>
                  <h2>Related RELAY listings</h2>
                </div>
                <Link
                  href={`${item.sellerPathway === "personal" ? "/reuse/community" : "/reuse/browse"}?category=${encodeURIComponent(item.category)}`}
                >
                  Browse {item.category}
                </Link>
              </div>
              <div className="reuse-grid">
                {related.map((listing) => (
                  <ReuseCard key={listing.id} listing={listing} />
                ))}
              </div>
            </section>
          )}
          <div className="reuse-detail__notice">
            <strong>Transaction status</strong>
            <p>
              {item.sellerPathway === "personal" ? "Inspect items in person where practical, protect your personal information and take care when arranging a meeting or payment. The owner reports sold status; it is not a verified sale." : "RELAY purchase availability is checked by the server at reservation and checkout. A listing or accepted offer alone does not confirm payment or delivery."}
            </p>
          </div>
        </div>
      </div>
      {viewerOpen && activeMedia?.type === "image" && (
        <div
          className="image-viewer"
          role="dialog"
          aria-modal="true"
          aria-label="Expanded RELAY listing image"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) setViewerOpen(false);
          }}
        >
          <button
            ref={viewerCloseRef}
            type="button"
            onClick={() => setViewerOpen(false)}
            aria-label="Close expanded image"
          >
            <Icon name="close" />
          </button>
          <div>
            <Image
              src={activeMedia.src}
              alt={activeMedia.alt}
              fill
              unoptimized={!item.demo}
              sizes="92vw"
            />
            {media.length > 1 && (
              <>
                <button
                  className="product-gallery__arrow product-gallery__arrow--previous"
                  type="button"
                  aria-label="Previous expanded image"
                  onClick={() => setMediaIndex((index) => (index - 1 + media.length) % media.length)}
                >
                  ‹
                </button>
                <button
                  className="product-gallery__arrow product-gallery__arrow--next"
                  type="button"
                  aria-label="Next expanded image"
                  onClick={() => setMediaIndex((index) => (index + 1) % media.length)}
                >
                  ›
                </button>
                <span className="product-gallery__count" aria-live="polite">
                  {activeIndex + 1} / {media.length}
                </span>
              </>
            )}
          </div>
        </div>
      )}
    </PublicShell>
  );
}

function formatDate(value: string) {
  const parsed = new Date(
    value.length === 7 ? `${value}-01T00:00:00Z` : value.includes("T") ? value : `${value}T00:00:00Z`,
  );
  return Number.isNaN(parsed.valueOf()) ? value : date.format(parsed);
}
function StateFact({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <span>{label}</span>
      <strong>{value}</strong>
    </div>
  );
}
function DetailList({ item }: { item: ReuseListing }) {
  const rows = [
    { label: "Brand", value: item.brand },
    { label: "Model", value: item.model },
    {
      label: "Purchase date",
      value: item.purchaseDate ? formatDate(item.purchaseDate) : undefined,
    },
    { label: "Usage duration", value: item.usageDuration },
    { label: "Reason for selling", value: item.reasonForSelling },
    { label: "Warranty", value: item.warrantyStatus },
    {
      label: "Accessories",
      value: item.accessories?.length ? item.accessories.join(", ") : undefined,
    },
  ];
  return (
    <dl className="reuse-specs">
      {rows.map((row) => (
        <div key={row.label}>
          <dt>{row.label}</dt>
          <dd>{row.value ?? "Not provided"}</dd>
        </div>
      ))}
    </dl>
  );
}
function DetailState({
  title,
  text,
  loading,
  retry,
}: {
  title: string;
  text: string;
  loading?: boolean;
  retry?: () => void;
}) {
  return (
    <div
      className="page-container reuse-detail-route-state"
      role={loading ? "status" : undefined}
    >
      <span>
        <Icon name={loading ? "spark" : "package"} size={34} />
      </span>
      <h1>{title}</h1>
      <p>{text}</p>
      <div>
        {retry && (
          <button
            className="button button--primary"
            type="button"
            onClick={retry}
          >
            Retry
          </button>
        )}
        <Link className="button button--secondary" href="/reuse/browse">
          Browse Reuse listings
        </Link>
      </div>
    </div>
  );
}
