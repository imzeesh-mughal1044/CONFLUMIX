"use client";

import { FormEvent, useEffect, useMemo, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { localities } from "@/data/marketplace";
import { productCategories } from "@/data/product-taxonomy";
import { browseProducts } from "@/services/products";
import type { Locality } from "@/types/marketplace";
import type {
  Product,
  ProductCategory,
  ProductQuery,
  ProductSort,
} from "@/types/products";
import { Breadcrumb, PublicShell } from "@/components/public/public-shell";
import { Icon } from "@/components/public/icons";
import {
  EmptyState,
  ErrorState,
  SkeletonGrid,
} from "@/components/system/async-state";
import { ProductCard, ProductDetail } from "./product-card";
import { BrowseAnalyticsSummary } from "./trove-analytics";
import { getBrowseAnalytics } from "@/services/trove-analytics";
import type { BrowseAnalytics } from "@/types/trove-analytics";

export function ProductBrowser() {
  const router = useRouter();
  const params = useSearchParams();
  const q = params.get("q")?.trim() ?? "";
  const category = productCategories.includes(
    params.get("category") as ProductCategory,
  )
    ? (params.get("category") as ProductCategory)
    : undefined;
  const availability =
    params.get("availability") === "in-stock" ||
    params.get("availability") === "out-of-stock"
      ? (params.get("availability") as ProductQuery["availability"])
      : undefined;
  const seller = params.get("seller")?.trim() || undefined;
  const locality = localities.includes(params.get("locality") as Locality)
    ? (params.get("locality") as Locality)
    : undefined;
  const sort = (
    ["newest", "price-low", "price-high"] as ProductSort[]
  ).includes(params.get("sort") as ProductSort)
    ? (params.get("sort") as ProductSort)
    : "newest";
  const min = validPrice(params.get("min"));
  const max = validPrice(params.get("max"));
  const attribute = params.get("attribute") ?? undefined;
  const [search, setSearch] = useState(q);
  const [minDraft, setMinDraft] = useState(params.get("min") ?? "");
  const [maxDraft, setMaxDraft] = useState(params.get("max") ?? "");
  const [priceError, setPriceError] = useState("");
  const [items, setItems] = useState<Product[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState(false);
  const [reload, setReload] = useState(0);
  const [visible, setVisible] = useState(10);
  const [selected, setSelected] = useState<Product | null>(null);
  const [cart, setCart] = useState<string[]>([]);
  const [notice, setNotice] = useState("");
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [analytics, setAnalytics] = useState<BrowseAnalytics | null>(null);
  const [analyticsLoading, setAnalyticsLoading] = useState(true);
  const query = useMemo<ProductQuery>(
    () => ({
      q,
      category,
      availability,
      seller,
      locality,
      sort,
      min,
      max,
      attribute,
    }),
    [q, category, availability, seller, locality, sort, min, max, attribute],
  );
  useEffect(() => {
    let active = true;
    queueMicrotask(() => {
      if (active) {
        setLoading(true);
        setLoadError(false);
      }
    });
    browseProducts(query)
      .then((result) => {
        if (active) {
          setItems(result);
          setVisible(10);
        }
      })
      .catch(() => {
        if (active) setLoadError(true);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [query, reload]);
  useEffect(() => {
    let active = true;
    queueMicrotask(() => active && setAnalyticsLoading(true));
    getBrowseAnalytics(query)
      .then((result) => {
        if (active) setAnalytics(result);
      })
      .finally(() => {
        if (active) setAnalyticsLoading(false);
      });
    return () => {
      active = false;
    };
  }, [query, reload]);
  const update = (changes: Record<string, string | undefined>) => {
    const next = new URLSearchParams(params.toString());
    Object.entries(changes).forEach(([key, value]) =>
      value ? next.set(key, value) : next.delete(key),
    );
    router.push(`/new-products/browse${next.size ? `?${next}` : ""}`);
  };
  const submitSearch = (event: FormEvent) => {
    event.preventDefault();
    update({ q: search.trim() || undefined });
  };
  const applyPrice = () => {
    const low = validPrice(minDraft);
    const high = validPrice(maxDraft);
    if ((minDraft && low === undefined) || (maxDraft && high === undefined))
      return setPriceError("Enter non-negative prices.");
    if (low !== undefined && high !== undefined && low > high)
      return setPriceError("Minimum price cannot exceed maximum price.");
    setPriceError("");
    update({ min: minDraft || undefined, max: maxDraft || undefined });
  };
  const clearFilters = () => {
    setMinDraft("");
    setMaxDraft("");
    setPriceError("");
    update({
      category: undefined,
      min: undefined,
      max: undefined,
      availability: undefined,
      seller: undefined,
      locality: undefined,
      attribute: undefined,
      sort: undefined,
    });
  };
  const attributes = category
    ? Array.from(
        new Set(
          items
            .filter((item) => item.category === category)
            .flatMap((item) => item.attributes.map((entry) => entry.value)),
        ),
      ).sort()
    : [];
  const sellers = Array.from(
    new Set(items.map((item) => item.seller).concat(seller ? [seller] : [])),
  ).sort();
  const filterCount = [
    category,
    min !== undefined ? String(min) : "",
    max !== undefined ? String(max) : "",
    availability,
    seller,
    locality,
    attribute,
  ].filter(Boolean).length;
  const add = (product: Product) => {
    if (!product.stock) return;
    setCart((current) => [...current, product.id]);
    setNotice(`${product.title} added to your cart.`);
    window.setTimeout(() => setNotice(""), 2400);
  };
  return (
    <PublicShell>
      <div className="product-page product-browse">
        <div className="page-container">
          <Breadcrumb current="Browse Products" />
          <div className="product-browse__heading">
            <div>
              <p className="section-kicker">TROVE · New Product Marketplace</p>
              <h1>Browse New Products</h1>
              <p>Search and compare the complete available catalogue.</p>
            </div>
            <div className="cart-summary">
              <strong>{cart.length}</strong>
              <span>Cart</span>
            </div>
          </div>
          <form
            className="product-search product-search--browse"
            onSubmit={submitSearch}
          >
            <label className="sr-only" htmlFor="browse-product-search">
              Search new products
            </label>
            <Icon name="search" />
            <input
              id="browse-product-search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Search products, categories, sellers…"
            />
            {search && (
              <button
                type="button"
                className="product-search__clear"
                aria-label="Clear search"
                onClick={() => {
                  setSearch("");
                  update({ q: undefined });
                }}
              >
                <Icon name="close" size={18} />
              </button>
            )}
            <button type="submit">Search</button>
          </form>
          <div className="product-toolbar">
            <button
              className="product-filter-trigger"
              type="button"
              aria-expanded={filtersOpen}
              onClick={() => setFiltersOpen(true)}
            >
              Filters{filterCount ? ` (${filterCount})` : ""}
            </button>
            <p aria-live="polite">
              <strong>{loading ? "…" : items.length}</strong>{" "}
              {items.length === 1 ? "product" : "products"}
            </p>
            <label>
              Sort
              <select
                value={sort}
                onChange={(event) =>
                  update({
                    sort:
                      event.target.value === "newest"
                        ? undefined
                        : event.target.value,
                  })
                }
              >
                <option value="newest">Newest</option>
                <option value="price-low">Price: Low to High</option>
                <option value="price-high">Price: High to Low</option>
              </select>
            </label>
          </div>
          {filterCount > 0 && (
            <div className="active-filters">
              <span>Active filters</span>
              {category && (
                <FilterChip
                  label={category}
                  onRemove={() =>
                    update({ category: undefined, attribute: undefined })
                  }
                />
              )}{" "}
              {min !== undefined && (
                <FilterChip
                  label={`Min Rs ${min.toLocaleString()}`}
                  onRemove={() => {
                    setMinDraft("");
                    update({ min: undefined });
                  }}
                />
              )}{" "}
              {max !== undefined && (
                <FilterChip
                  label={`Max Rs ${max.toLocaleString()}`}
                  onRemove={() => {
                    setMaxDraft("");
                    update({ max: undefined });
                  }}
                />
              )}{" "}
              {availability && (
                <FilterChip
                  label={
                    availability === "in-stock" ? "In stock" : "Out of stock"
                  }
                  onRemove={() => update({ availability: undefined })}
                />
              )}{" "}
              {seller && (
                <FilterChip
                  label={seller}
                  onRemove={() => update({ seller: undefined })}
                />
              )}{" "}
              {locality && (
                <FilterChip
                  label={locality}
                  onRemove={() => update({ locality: undefined })}
                />
              )}{" "}
              {attribute && (
                <FilterChip
                  label={attribute}
                  onRemove={() => update({ attribute: undefined })}
                />
              )}
              <button type="button" onClick={clearFilters}>
                Clear all
              </button>
            </div>
          )}
          <BrowseAnalyticsSummary data={analytics} loading={analyticsLoading} />
          <div className="product-browse__layout">
            <aside
              className={`product-filters ${filtersOpen ? "is-open" : ""}`}
              aria-label="Product filters"
            >
              <div className="product-filters__title">
                <h2>Refine</h2>
                <button
                  type="button"
                  onClick={() => setFiltersOpen(false)}
                  aria-label="Close filters"
                >
                  <Icon name="close" />
                </button>
              </div>
              <label>
                Category
                <select
                  value={category ?? ""}
                  onChange={(event) =>
                    update({
                      category: event.target.value || undefined,
                      attribute: undefined,
                    })
                  }
                >
                  <option value="">All categories</option>
                  {productCategories.map((item) => (
                    <option key={item}>{item}</option>
                  ))}
                </select>
              </label>
              <fieldset>
                <legend>Price range</legend>
                <div className="price-fields">
                  <label>
                    Minimum
                    <input
                      inputMode="numeric"
                      value={minDraft}
                      onChange={(event) => setMinDraft(event.target.value)}
                      placeholder="0"
                    />
                  </label>
                  <label>
                    Maximum
                    <input
                      inputMode="numeric"
                      value={maxDraft}
                      onChange={(event) => setMaxDraft(event.target.value)}
                      placeholder="Any"
                    />
                  </label>
                </div>
                {priceError && (
                  <p className="filter-error" role="alert">
                    {priceError}
                  </p>
                )}
                <button
                  type="button"
                  className="price-apply"
                  onClick={applyPrice}
                >
                  Apply price
                </button>
              </fieldset>
              <label>
                Availability
                <select
                  value={availability ?? ""}
                  onChange={(event) =>
                    update({ availability: event.target.value || undefined })
                  }
                >
                  <option value="">All products</option>
                  <option value="in-stock">In stock</option>
                  <option value="out-of-stock">Out of stock</option>
                </select>
              </label>
              <label>
                Seller
                <select
                  value={seller ?? ""}
                  onChange={(event) =>
                    update({ seller: event.target.value || undefined })
                  }
                >
                  <option value="">All sellers</option>
                  {sellers.map((item) => (
                    <option key={item}>{item}</option>
                  ))}
                </select>
              </label>
              <label>
                Locality
                <select
                  value={locality ?? ""}
                  onChange={(event) =>
                    update({ locality: event.target.value || undefined })
                  }
                >
                  <option value="">All localities</option>
                  {localities.map((item) => (
                    <option key={item}>{item}</option>
                  ))}
                </select>
              </label>
              {category && (
                <label>
                  Category attribute
                  <select
                    value={attribute ?? ""}
                    onChange={(event) =>
                      update({ attribute: event.target.value || undefined })
                    }
                  >
                    <option value="">All attributes</option>
                    {attributes.map((item) => (
                      <option key={item}>{item}</option>
                    ))}
                  </select>
                </label>
              )}
              <button
                className="button button--secondary"
                type="button"
                onClick={clearFilters}
              >
                Clear filters
              </button>
            </aside>
            <main className="product-results" aria-busy={loading}>
              {loading ? (
                <SkeletonGrid kind="product" label="Loading new products" />
              ) : loadError ? (
                <ErrorState
                  title="Products could not be loaded"
                  description="We couldn't load these products. Your search and filters have been preserved."
                  onRetry={() => setReload((value) => value + 1)}
                />
              ) : items.length ? (
                <>
                  <div className="product-grid">
                    {items.slice(0, visible).map((item) => (
                      <ProductCard
                        key={item.id}
                        product={item}
                        onView={setSelected}
                        onAdd={add}
                      />
                    ))}
                  </div>
                  {visible < items.length && (
                    <button
                      className="button button--secondary product-load-more"
                      type="button"
                      onClick={() => setVisible((count) => count + 10)}
                    >
                      Load more products
                    </button>
                  )}
                </>
              ) : (
                <EmptyState
                  title="No Products Found"
                  description="We couldn't find products matching your current search or filters."
                  actions={[
                    {
                      label: "Clear Filters",
                      onClick: clearFilters,
                      variant: "primary",
                    },
                    {
                      label: "Explore Products",
                      href: "/new-products",
                      variant: "secondary",
                    },
                  ]}
                />
              )}
            </main>
          </div>
        </div>
      </div>
      {notice && (
        <div className="product-toast" role="status">
          {notice}
        </div>
      )}
      <ProductDetail
        product={selected}
        onClose={() => setSelected(null)}
        onAdd={add}
      />
    </PublicShell>
  );
}

function validPrice(value: string | null) {
  if (!value) return undefined;
  const number = Number(value);
  return Number.isFinite(number) && number >= 0 ? number : undefined;
}
function FilterChip({
  label,
  onRemove,
}: {
  label: string;
  onRemove: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onRemove}
      aria-label={`Remove ${label} filter`}
    >
      {label}
      <Icon name="close" size={14} />
    </button>
  );
}
