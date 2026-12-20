"use client";
import {useLocationId} from "@/services/geographic-navigation";

import {UrlLocationSelector} from "@/components/system/location-selector";
import {SpecificationRangeFilter} from "@/components/system/specification-range-filter";
import {ThemeSelect} from "@/components/system/theme-select";

import { FormEvent, useEffect, useMemo, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { localities } from "@/data/marketplace";
import { discoverTroveProducts, getTroveFacets, listTroveCategories, toProduct, type PublicTroveCategory, type PublicTroveFacets } from "@/services/public-product-api";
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
import { ProductCard } from "./product-card";
import { BrowseAnalyticsSummary } from "./trove-analytics";
import { getBrowseAnalytics } from "@/services/trove-analytics";
import type { BrowseAnalytics } from "@/types/trove-analytics";

export function ProductBrowser() {
 const locationId=useLocationId();
  const router = useRouter();
  const params = useSearchParams();
  const q = params.get("q")?.trim() ?? "";
  const category = params.get("category")?.trim() as ProductCategory | undefined;
  const availability =
    params.get("availability") === "in-stock" ||
    params.get("availability") === "out-of-stock"
      ? (params.get("availability") as ProductQuery["availability"])
      : undefined;
  const seller = params.get("seller")?.trim() || undefined;
  const locality=params.get("locality")?.trim()||undefined;
  const sort = (
    ["relevance", "newest", "price-low", "price-high", "discount-high"] as ProductSort[]
  ).includes(params.get("sort") as ProductSort)
    ? (params.get("sort") as ProductSort)
    : q ? "relevance" : "newest";
  const min = validPrice(params.get("min"));
  const max = validPrice(params.get("max"));
  const attribute = params.get("attribute") ?? undefined;
  const specificationId=params.get("specificationId")??undefined,specificationMin=params.get("specificationMin")??undefined,specificationMax=params.get("specificationMax")??undefined,specificationUnit=params.get("specificationUnit")??undefined;
  const [search, setSearch] = useState(q);
  const [minDraft, setMinDraft] = useState(params.get("min") ?? "");
  const [maxDraft, setMaxDraft] = useState(params.get("max") ?? "");
  const [priceError, setPriceError] = useState("");
  const [items, setItems] = useState<Product[]>([]);
  const [categories, setCategories] = useState<PublicTroveCategory[]>([]);
  const [facets,setFacets]=useState<PublicTroveFacets>({sellers:[],attributes:[]});
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState(false);
  const [reload, setReload] = useState(0);
  useEffect(()=>{const refresh=()=>{if(!document.hidden)setReload(value=>value+1)};window.addEventListener("focus",refresh);return()=>window.removeEventListener("focus",refresh)},[]);
  const page = Math.max(1, Number(params.get("page")) || 1);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [analytics, setAnalytics] = useState<BrowseAnalytics | null>(null);
  const [analyticsLoading, setAnalyticsLoading] = useState(true);
  const query = useMemo<ProductQuery>(
    () => ({
      specificationId,specificationMin,specificationMax,specificationUnit,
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
    [q, category, availability, seller, locality, sort, min, max, attribute,specificationId,specificationMin,specificationMax,specificationUnit],
  );
  useEffect(() => {
    let active = true;
    queueMicrotask(() => {
      if (active) {
        setLoading(true);
        setLoadError(false);
      }
    });
    discoverTroveProducts({...query,page,pageSize:12})
      .then((result) => {
        if (active) {
          setItems(result.items.map(toProduct));
          setTotal(result.total);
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
  }, [query, page, reload, locationId]);
  useEffect(() => { let active=true; listTroveCategories().then((value)=>{if(active)setCategories(value);}).catch(()=>{});return()=>{active=false;}; },[locationId]);
  useEffect(() => { let active=true; getTroveFacets(category).then(value=>{if(active)setFacets(value);}).catch(()=>{if(active)setFacets({sellers:[],attributes:[]});});return()=>{active=false;}; },[category,locationId]);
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
  }, [query, reload, locationId]);
  const update = (changes: Record<string, string | undefined>) => {
    const next = new URLSearchParams(params.toString());
    if('category' in changes)for(const key of ['specificationId','specificationMin','specificationMax','specificationUnit'])next.delete(key);
    Object.entries(changes).forEach(([key, value]) =>
      value ? next.set(key, value) : next.delete(key),
    );
    if (!("page" in changes)) next.delete("page");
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
  const attributes = Array.from(new Set(facets.attributes.map((entry)=>entry.value))).sort();
  const sellers = facets.sellers;
  const filterCount = [
    category,
    min !== undefined ? String(min) : "",
    max !== undefined ? String(max) : "",
    availability,
    seller,
    locality,
    attribute,
  ].filter(Boolean).length;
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
              <strong>{loading ? "…" : total}</strong>{" "}
              {total === 1 ? "product" : "products"}
            </p>
            <label>
              Sort
              <ThemeSelect
                value={sort}
                onChange={(event) =>
                  update({
                    sort: event.target.value === (q ? "relevance" : "newest") ? undefined : event.target.value,
                  })
                }
              >
                {q && <option value="relevance">Most relevant</option>}
                <option value="newest">Newest</option>
                <option value="price-low">Price: Low to High</option>
                <option value="price-high">Price: High to Low</option>
                <option value="discount-high">Highest discount</option>
              </ThemeSelect>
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
                <ThemeSelect
                  value={category ?? ""}
                  onChange={(event) =>
                    update({
                      category: event.target.value || undefined,
                      attribute: undefined,
                    })
                  }
                >
                  <option value="">All categories</option>
                  {categories.map((item) => (
                    <option key={item.id} value={item.name}>{item.parentId ? "— " : ""}{item.name}</option>
                  ))}
                </ThemeSelect>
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
                <ThemeSelect
                  value={availability ?? ""}
                  onChange={(event) =>
                    update({ availability: event.target.value || undefined })
                  }
                >
                  <option value="">All products</option>
                  <option value="in-stock">In stock</option>
                  <option value="out-of-stock">Out of stock</option>
                </ThemeSelect>
              </label>
              <label>
                Seller
                <ThemeSelect
                  value={seller ?? ""}
                  onChange={(event) =>
                    update({ seller: event.target.value || undefined })
                  }
                >
                  <option value="">All sellers</option>
                  {sellers.map((item) => (
                    <option key={item}>{item}</option>
                  ))}
                </ThemeSelect>
              </label>
              <SpecificationRangeFilter facets={facets.attributes}/>
              <div><span>Location</span><UrlLocationSelector/>{locality&&<small>Legacy locality: {locality}. Choose a geographic area to replace it.</small>}</div>
              {category && (
                <label>
                  Category attribute
                  <ThemeSelect
                    value={attribute ?? ""}
                    onChange={(event) =>
                      update({ attribute: event.target.value || undefined })
                    }
                  >
                    <option value="">All attributes</option>
                    {attributes.map((item) => (
                      <option key={item} value={item}>{facets.attributes.find(facet=>facet.value===item)?.displayValue??item}</option>
                    ))}
                  </ThemeSelect>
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
                    {items.map((item) => (
                      <ProductCard
                        key={item.id}
                        product={item}
                      />
                    ))}
                  </div>
                  <nav className="product-pagination" aria-label="Product pages"><button type="button" disabled={page<=1} onClick={()=>update({page:String(page-1)})}>Previous</button><span>Page {page} of {Math.max(1,Math.ceil(total/12))}</span><button type="button" disabled={page*12>=total} onClick={()=>update({page:String(page+1)})}>Next</button></nav>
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
