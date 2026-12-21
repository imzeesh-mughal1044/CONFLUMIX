"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import Image from "next/image";
import Link from "next/link";
import {SellerIdentity} from "@/components/public/seller-identity";
import { useRouter } from "next/navigation";
import { FormEvent, useEffect, useMemo, useRef, useState } from "react";
import {
  checkRequirements,
} from "@/services/products";
import { discoverTroveProducts, toProduct } from "@/services/public-product-api";
import type {
  Product,
  ProductVariant,
  RequirementResult,
} from "@/types/products";
import { PublicShell } from "@/components/public/public-shell";
import { Icon } from "@/components/public/icons";
import { ProductCard } from "./product-card";
import { ProductCompleteness } from "./trove-analytics";
import { TroveProductReviews } from "./trove-product-reviews";
import { getProductAnalytics } from "@/services/trove-analytics";
import type { ProductAnalytics } from "@/types/trove-analytics";
import { addTroveCartItem } from "@/services/trove-commerce-api";

const money = new Intl.NumberFormat("en-PK", {
  style: "currency",
  currency: "PKR",
  maximumFractionDigits: 0,
});

export function ProductDetailsPage({ product }: { product: Product }) {
  const router = useRouter();
  const detail = product.detail ?? {gallery:[]};
  const [imageIndex, setImageIndex] = useState(0);
  const [viewerOpen, setViewerOpen] = useState(false);
  const [purchaseBusy, setPurchaseBusy] = useState(false);
  const [purchaseError, setPurchaseError] = useState("");
  const [variant, setVariant] = useState<ProductVariant | undefined>(
    detail.variants?.find((item) => item.stock > 0),
  );
  const [requirements, setRequirements] = useState<Record<string, string>>({});
  const [results, setResults] = useState<RequirementResult[] | null>(null);
  const [analytics, setAnalytics] = useState<ProductAnalytics | null>(null);
  const [analyticsReady,setAnalyticsReady]=useState(false);
  const [related, setRelated] = useState<Product[]>([]);
  const closeRef = useRef<HTMLButtonElement>(null);
  const stock = variant ? variant.stock : product.stock;
  const price = variant ? variant.price : product.price;
  const alternatives = useMemo(() => results ? related.filter(item=>item.stock>0).map(item=>({product:item,results:checkRequirements(item,requirements)}))
    .sort((a,b)=>b.results.filter(result=>result.status==="match").length-a.results.filter(result=>result.status==="match").length||a.product.id.localeCompare(b.product.id)) : [], [related,requirements,results]);
  useEffect(()=>{let active=true;discoverTroveProducts({category:product.category,pageSize:6}).then(result=>{if(active)setRelated(result.items.filter(item=>item.id!==product.id).slice(0,5).map(toProduct));}).catch(()=>{if(active)setRelated([]);});return()=>{active=false;};},[product.category,product.id]);

  useEffect(() => {
    if (!viewerOpen) return;
    closeRef.current?.focus();
    const close = (event: KeyboardEvent) =>
      event.key === "Escape" && setViewerOpen(false);
    window.addEventListener("keydown", close);
    return () => window.removeEventListener("keydown", close);
  }, [viewerOpen]);
  useEffect(() => {
    let active = true;
    getProductAnalytics(product.slug).then((result) => {
      if (active) setAnalytics(result);
    }).finally(()=>{if(active)setAnalyticsReady(true);});
    return () => {
      active = false;
    };
  }, [product.slug]);

  function selectVariant(next: ProductVariant) {
    setVariant(next);
  }
  function submitRequirements(event: FormEvent) {
    event.preventDefault();
    setResults(checkRequirements(product, requirements));
  }
  function resetRequirements() {
    setRequirements({});
    setResults(null);
  }
  function moveImage(direction: number) {
    setImageIndex((current) => (current + direction + detail.gallery.length) % detail.gallery.length);
  }
  async function addToCart(next: "cart" | "checkout") {
    setPurchaseBusy(true);
    setPurchaseError("");
    try {
      await addTroveCartItem(product.id, 1, variant?.id);
      router.push(next === "checkout" ? "/new-products/checkout" : "/new-products/cart");
    } catch (cause) {
      if ((cause as { status?: number }).status === 401) {
        router.push(`/auth/login?next=${encodeURIComponent(`/new-products/${product.id}`)}`);
      } else setPurchaseError(cause instanceof Error ? cause.message : "This item could not be added to your cart.");
    } finally { setPurchaseBusy(false); }
  }

  return (
    <PublicShell>
      <div className="product-detail-page">
        <div className="page-container">
          <nav className="product-breadcrumb" aria-label="Breadcrumb">
            <Link href="/">Home</Link>
            <Icon name="chevron" size={14} />
            <Link href="/new-products">New Products</Link>
            <Icon name="chevron" size={14} />
            <Link
              href={`/new-products/browse?category=${encodeURIComponent(product.category)}`}
            >
              {product.category}
            </Link>
            <Icon name="chevron" size={14} />
            <span aria-current="page">{product.title}</span>
          </nav>
          <section className="product-overview">
            <div className="product-gallery">
              <div className="product-gallery__stage">
              <button
                className="product-gallery__main"
                type="button"
                onClick={() => setViewerOpen(true)}
                aria-label={detail.gallery[imageIndex] ? `Enlarge image: ${detail.gallery[imageIndex].alt}` : "Product image unavailable"}
                disabled={!detail.gallery[imageIndex]}
              >
                {detail.gallery[imageIndex] ? <Image
                  src={detail.gallery[imageIndex].src}
                  alt={detail.gallery[imageIndex].alt}
                  fill
                  priority
                  unoptimized
                  sizes="(max-width: 800px) 100vw, 48vw"
                /> : <span>Image unavailable</span>}
                {detail.gallery[imageIndex] && <span>View larger</span>}
              </button>
              {detail.gallery.length > 1 && <>
                <button className="product-gallery__arrow product-gallery__arrow--previous" type="button" onClick={() => moveImage(-1)} aria-label="Previous product image">‹</button>
                <button className="product-gallery__arrow product-gallery__arrow--next" type="button" onClick={() => moveImage(1)} aria-label="Next product image">›</button>
                <span className="product-gallery__count" aria-live="polite">{imageIndex + 1} / {detail.gallery.length}</span>
              </>}
              </div>
              {detail.gallery.length > 1 && (
                <div className="product-thumbnails" aria-label="Product images">
                  {detail.gallery.map((image, index) => (
                    <button
                      key={image.src}
                      type="button"
                      className={index === imageIndex ? "is-active" : ""}
                      aria-label={`Show image ${index + 1}: ${image.alt}`}
                      aria-current={index === imageIndex}
                      onClick={() => setImageIndex(index)}
                    >
                      <Image src={image.src} alt="" fill sizes="76px" unoptimized />
                    </button>
                  ))}
                </div>
              )}
            </div>
            <div className="product-purchase">
              <p className="section-kicker">{product.category}</p>
              <h1>{product.title}</h1>
              <div className="product-price product-price--large">
                <strong>{money.format(price)}</strong>
                {product.originalPrice && !variant && (
                  <del>{money.format(product.originalPrice)}</del>
                )}
              </div>
              <p
                className={`stock-line ${stock ? "is-available" : "is-unavailable"}`}
              >
                {stock > 5
                  ? "In stock"
                  : stock > 0
                    ? `Low stock · ${stock} available`
                    : "Out of stock"}
              </p>
              {product.attributes.length > 0 && <div className="product-purchase__highlights">
                <h2>At a glance</h2>
                <dl>{product.attributes.slice(0, 4).map((attribute, index) => <div key={`${attribute.label}-${index}`}><dt>{attribute.label}</dt><dd>{attribute.value}</dd></div>)}</dl>
              </div>}
              <div className="product-purchase__summary">
                <h2>About this product</h2>
                <p>{product.description || "The seller has not supplied a description for this product."}</p>
                {product.description && <a href="#product-description">Read full description</a>}
              </div>
              {detail.variants && (
                <fieldset className="variant-selector">
                  <legend>Choose an option</legend>
                  <div>
                    {detail.variants.map((item) => (
                      <button
                        key={item.id}
                        type="button"
                        className={variant?.id === item.id ? "is-active" : ""}
                        disabled={!item.stock}
                        aria-pressed={variant?.id === item.id}
                        onClick={() => selectVariant(item)}
                      >
                        {item.label}
                        <small>{money.format(item.price)}</small>
                      </button>
                    ))}
                  </div>
                </fieldset>
              )}
              {stock > 0 ? <div className="product-purchase__actions">
                <button className="button button--primary" type="button" disabled={purchaseBusy} onClick={() => void addToCart("checkout")}>{purchaseBusy ? "Adding…" : "Buy now"}</button>
                <button className="button button--secondary" type="button" disabled={purchaseBusy} onClick={() => void addToCart("cart")}>Add to cart</button>
                <Link href="/new-products/cart">View cart</Link>
              </div> : <p className="purchase-note">Currently unavailable.</p>}
              {purchaseError && <p className="trove-commerce__error" role="alert">{purchaseError}</p>}
              <SellerBlock product={product} policies={detail.policies} />
            </div>
          </section>
          <section className="product-detail-section product-information">
            <div id="product-description">
              <p className="section-kicker">Product information</p>
              <h2>Description</h2>
              <p>
                {product.description || "No seller description is available."}
              </p>
            </div>
            <div>
              <h2>Specifications</h2>
              {product.attributes.length ? (
                <dl className="specification-list">
                  {product.attributes.map((attribute, index) => (
                    <div key={`${attribute.label}-${index}`}>
                      <dt>{attribute.label}</dt>
                      <dd>{attribute.value}</dd>
                    </div>
                  ))}
                </dl>
              ) : (
                <p className="missing-state">
                  No structured specifications were supplied.
                </p>
              )}
            </div>
          </section>
          <ConfidenceSummary
            product={product}
            hasPolicies={Boolean(detail.policies)}
            stockUpdatedAt={detail.stockUpdatedAt}
            analytics={analyticsReady?analytics:null}
          />
          <section className="product-detail-section requirement-section">
            <div className="detail-section-heading">
              <p className="section-kicker">Requirement check</p>
              <h2>Does this product fit what you need?</h2>
              <p>
                Select only the requirements that matter. Results use the
                seller-supplied specifications shown above.
              </p>
            </div>
            <form onSubmit={submitRequirements}>
              <div className="requirement-fields">
                {product.attributes.map((entry)=>entry.label).filter((label,index,array)=>array.indexOf(label)===index).map((label) => (
                  <label key={label}>
                    {label}
                    <ThemeSelect
                      value={requirements[label] ?? ""}
                      onChange={(event) => {
                        setRequirements((current) => ({
                          ...current,
                          [label]: event.target.value,
                        }));
                        setResults(null);
                      }}
                    >
                      <option value="">No preference</option>
                      {Array.from(new Set([product,...related].flatMap(item=>item.attributes.filter(entry=>entry.label===label).map(entry=>entry.value)))).map(
                        (option) => (
                          <option key={option}>{option}</option>
                        ),
                      )}
                    </ThemeSelect>
                  </label>
                ))}
              </div>
              <div className="requirement-actions">
                <button className="button button--primary" type="submit">
                  Check compatibility
                </button>
                <button
                  className="button button--secondary"
                  type="button"
                  onClick={resetRequirements}
                >
                  Reset
                </button>
              </div>
            </form>
            {results && <RequirementResults results={results} />}
          </section>
          {results && (
            <section className="product-detail-section">
              <div className="detail-section-heading">
                <p className="section-kicker">Requirement-aware alternatives</p>
                <h2>Compare nearby catalogue matches</h2>
                <p>
                  Ranked deterministically by your selected requirements.
                  Unknown data is never counted as a match.
                </p>
              </div>
              {alternatives.length ? (
                <div className="alternative-grid">
                  {alternatives.map(
                    ({ product: alternative, results: comparison }) => (
                      <div key={alternative.id}>
                        <ComparisonSummary results={comparison} />
                        <ProductCard product={alternative} />
                      </div>
                    ),
                  )}
                </div>
              ) : (
                <p className="missing-state">
                  No in-stock alternatives are available in this category.
                </p>
              )}
            </section>
          )}
          <section className="product-detail-section review-policy-section">
            <div>
              <TroveProductReviews productId={product.id}/>
            </div>
            <div>
              <p className="section-kicker">Purchase terms</p>
              <h2>Returns and cancellation</h2>
              {detail.policies?.returns || detail.policies?.cancellation ? (
                <ul>
                  {detail.policies.returns && (
                    <li>{detail.policies.returns}</li>
                  )}
                  {detail.policies.cancellation && (
                    <li>{detail.policies.cancellation}</li>
                  )}
                </ul>
              ) : (
                <p className="missing-state">
                  The seller has not supplied return or cancellation terms.
                  Confirm them before purchasing.
                </p>
              )}
            </div>
          </section>
          {related.length > 0 && (
            <section className="product-detail-section related-section">
              <div className="detail-section-heading">
                <p className="section-kicker">More in {product.category}</p>
                <h2>Related products</h2>
              </div>
              <div className="product-grid">
                {related.map((item) => (
                  <ProductCard key={item.id} product={item} />
                ))}
              </div>
            </section>
          )}
        </div>
      </div>
      {viewerOpen && (
        <div
          className="image-viewer"
          role="dialog"
          aria-modal="true"
          aria-label="Expanded product image"
          onMouseDown={(event) =>
            event.target === event.currentTarget && setViewerOpen(false)
          }
        >
          <button
            ref={closeRef}
            type="button"
            onClick={() => setViewerOpen(false)}
            aria-label="Close expanded image"
          >
            <Icon name="close" />
          </button>
          <div>
            <Image
              src={detail.gallery[imageIndex].src}
              alt={detail.gallery[imageIndex].alt}
              fill
              unoptimized
              sizes="92vw"
            />
          </div>
        </div>
      )}
    </PublicShell>
  );
}

function SellerBlock({
  product,
  policies,
}: {
  product: Product;
  policies?: { delivery?: string };
}) {
  return (
    <section className="seller-block" aria-labelledby="seller-heading">
      <div>
        <p className="section-kicker">Sold by</p>
        <h2 id="seller-heading">{product.seller}</h2>
        <SellerIdentity name={product.seller} href={product.storeId?`/stores/${product.storeId}`:undefined} logo={product.storeId?`${process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??""}/api/stores/${product.storeId}/logo`:undefined}/>
        {product.storeId && <Link href={`/stores/${product.storeId}`}>Visit store</Link>}
      </div>
      <span>
        {product.verifiedSeller
          ? "Verified seller profile"
          : "Verification not confirmed"}
      </span>
      <p>{product.locality}</p>
      {policies?.delivery && <p>{policies.delivery}</p>}
      <small>
        Seller verification is not a purchase guarantee.
      </small>
    </section>
  );
}

function ConfidenceSummary({
  product,
  hasPolicies,
  stockUpdatedAt,
  analytics,
}: {
  product: Product;
  hasPolicies: boolean;
  stockUpdatedAt?: string;
  analytics: ProductAnalytics | null;
}) {
  const required = [
    product.title,
    product.description,
    product.image,
    product.category,
    product.price > 0 ? String(product.price) : "",
    product.attributes.length ? "attributes" : "",
  ];
  const complete = required.every(Boolean);
  const evidence = [
    {
      title: "Listing information",
      state: complete ? "Complete" : "Needs review",
      text: complete
        ? "Core product, price, image, category, description, and specification data are present."
        : "One or more core listing fields are missing.",
    },
    {
      title: "Seller verification",
      state: product.verifiedSeller ? "Verified" : "Not confirmed",
      text: product.verifiedSeller
        ? "Seller verification is recorded. This is not a transaction guarantee."
        : "Seller identity verification is not confirmed.",
    },
    {
      title: "Stock freshness",
      state: stockUpdatedAt ? "Timestamp available" : "Unknown",
      text: stockUpdatedAt
        ? `Local stock data is dated ${stockUpdatedAt}. Confirm availability before purchase.`
        : "No stock update timestamp is available.",
    },
    {
      title: "Purchase terms",
      state: hasPolicies ? "Terms supplied" : "Incomplete",
      text: hasPolicies
        ? "At least one seller policy is available for review below."
        : "No seller policy is available for this listing.",
    },
  ];
  return (
    <section className="product-detail-section confidence-section">
      <div className="detail-section-heading">
        <p className="section-kicker">Purchase confidence summary</p>
        <h2>Evidence to review before you decide</h2>
        <p>
          This summary reports available evidence. It does not score safety or
          guarantee a purchase outcome.
        </p>
      </div>
      <div className="confidence-grid">
        {evidence.map((item) => (
          <article key={item.title}>
            <span>{item.state}</span>
            <h3>{item.title}</h3>
            <p>{item.text}</p>
          </article>
        ))}
        <ProductCompleteness data={analytics} />
      </div>
    </section>
  );
}

function RequirementResults({ results }: { results: RequirementResult[] }) {
  if (!results.length)
    return (
      <div className="requirement-results" role="status">
        <h3>No requirements selected</h3>
        <p>
          Select one or more preferences to receive an evidence-based
          comparison.
        </p>
      </div>
    );
  return (
    <div className="requirement-results" aria-live="polite">
      <h3>Compatibility result</h3>
      {results.map((result) => (
        <div
          key={result.label}
          className={`requirement-result is-${result.status}`}
        >
          <strong>
            {result.status === "match"
              ? "Match"
              : result.status === "mismatch"
                ? "Mismatch"
                : "Unknown"}{" "}
            · {result.label}
          </strong>
          <p>{result.explanation}</p>
        </div>
      ))}
    </div>
  );
}

function ComparisonSummary({ results }: { results: RequirementResult[] }) {
  const matches = results.filter((item) => item.status === "match").length;
  return (
    <p className="comparison-summary">
      {results.length
        ? `${matches} of ${results.length} selected requirements match`
        : "No preference-based claim"}
    </p>
  );
}

export function ProductNotFound() {
  return (
    <PublicShell>
      <div className="product-not-found">
        <p className="section-kicker">Product unavailable</p>
        <h1>We could not find that product.</h1>
        <p>
          The link may be incomplete, or the product is not part of the current
          catalogue.
        </p>
        <Link className="button button--primary" href="/new-products/browse">
          Browse New Products
        </Link>
      </div>
    </PublicShell>
  );
}
