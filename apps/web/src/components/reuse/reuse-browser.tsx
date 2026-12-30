"use client";
import {useLocationId} from "@/services/geographic-navigation";

import {UrlLocationSelector} from "@/components/system/location-selector";
import {SpecificationRangeFilter} from "@/components/system/specification-range-filter";
import {ThemeSelect} from "@/components/system/theme-select";

import { FormEvent, useEffect, useMemo, useRef, useState } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { Breadcrumb, PublicShell } from "@/components/public/public-shell";
import { Icon } from "@/components/public/icons";
import {EmptyState, ErrorState, SkeletonGrid} from "@/components/system/async-state";
import { localities } from "@/data/marketplace";
import { discoverReuse, listReuseCategories, listReuseAttributeFacets, toReuseListing, type ReuseAttributeFacet, type ReuseCategory, type ReuseDiscoveryPage } from "@/services/public-reuse-api";
import type { ReuseListing } from "@/types/reuse";
import {
  reuseClassifications,
  reuseConditions,
  reuseSellerTypes,
  type ReuseAvailability,
  type ReuseClassification,
  type ReuseCondition,
  type ReuseQuery,
  type ReuseSellerType,
  type ReuseSort,
} from "@/types/reuse";
import { ReuseCard } from "./reuse-card";

const validPrice = (value: string | null) =>
  value !== null &&
  value.trim() !== "" &&
  Number.isFinite(Number(value)) &&
  Number(value) >= 0
    ? Number(value)
    : undefined;

export function ReuseBrowser({ pathway = "professional" }: { pathway?: "professional" | "personal" }) {
 const locationId=useLocationId();
  const router = useRouter();
  const params = useSearchParams();
  const closeButton = useRef<HTMLButtonElement>(null);
  const q = params.get("q")?.trim() ?? "";
  const category = params.get("category")?.trim() || undefined;
  const attributeId=params.get("attributeId")||undefined;
  const attributeValue=params.get("attributeValue")||undefined;
  const brand=params.get("brand")||undefined;
  const model=params.get("model")||undefined;
  const negotiable=params.get("negotiable")||undefined;
  const region=params.get("region")||undefined;
  const city=params.get("city")||undefined;
  const page = Math.max(1,Math.min(10000,Number(params.get("page"))||1));
  const condition = reuseConditions.includes(
    params.get("condition") as ReuseCondition,
  )
    ? (params.get("condition") as ReuseCondition)
    : undefined;
  const classification = reuseClassifications.includes(
    params.get("classification") as ReuseClassification,
  )
    ? (params.get("classification") as ReuseClassification)
    : undefined;
  const sellerType = reuseSellerTypes.includes(
    params.get("sellerType") as ReuseSellerType,
  )
    ? (params.get("sellerType") as ReuseSellerType)
    : undefined;
  const locality=params.get("locality")?.trim()||undefined;
  const availability = (
    ["Available", "Temporarily unavailable", "Unavailable"] as ReuseAvailability[]
  ).includes(params.get("availability") as ReuseAvailability)
    ? (params.get("availability") as ReuseAvailability)
    : undefined;
  const sort = (
    ["newest", "price-low", "price-high", "price-reduced"] as ReuseSort[]
  ).includes(params.get("sort") as ReuseSort)
    ? (params.get("sort") as ReuseSort)
    : "newest";
  const min = validPrice(params.get("min"));
  const max = validPrice(params.get("max"));
  const specificationId=params.get("specificationId")??undefined,specificationMin=params.get("specificationMin")??undefined,specificationMax=params.get("specificationMax")??undefined,specificationUnit=params.get("specificationUnit")??undefined;
  const [search, setSearch] = useState(q);
  const [brandDraft,setBrandDraft]=useState(brand??"");
  const [modelDraft,setModelDraft]=useState(model??"");
  useEffect(()=>{queueMicrotask(()=>{setBrandDraft(brand??"");setModelDraft(model??"")})},[brand,model]);
  const [minDraft, setMinDraft] = useState(params.get("min") ?? "");
  const [maxDraft, setMaxDraft] = useState(params.get("max") ?? "");
  const [priceError, setPriceError] = useState("");
  const [items, setItems] = useState<ReuseListing[]>([]);
  const [categories,setCategories] = useState<ReuseCategory[]>([]);
  const [attributeFacets,setAttributeFacets] = useState<ReuseAttributeFacet[]>([]);
  const [total,setTotal] = useState(0);
  const [analysis,setAnalysis] = useState<ReuseDiscoveryPage["analysis"]>({status:"service_unavailable"});
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState(false);
  const [reload, setReload] = useState(0);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const query = useMemo<ReuseQuery & {attributeId?:string;attributeValue?:string;brand?:string;model?:string;negotiable?:string;pathway?:"professional"|"personal";region?:string;city?:string}>(
    () => ({
      specificationId,specificationMin,specificationMax,specificationUnit,
      q,
      category,
      attributeId,attributeValue,brand,model,negotiable,pathway,region,city,
      min,
      max,
      condition,
      classification,
      sellerType,
      locality,
      availability,
      sort,
    }),
    [
      specificationId,specificationMin,specificationMax,specificationUnit,
      q,
      category,
      attributeId,attributeValue,brand,model,negotiable,pathway,region,city,
      min,
      max,
      condition,
      classification,
      sellerType,
      locality,
      availability,
      sort,
    ],
  );
  useEffect(() => {
    let active = true;
    queueMicrotask(() => { setLoading(true); setLoadError(false); });
    discoverReuse({...query,page,pageSize:12}).then((result) => {
      if (active) {
        setItems(result.items.map(toReuseListing));setTotal(result.total);setAnalysis(result.analysis);
      }
    }).catch(() => { if (active) setLoadError(true); }).finally(() => { if (active) setLoading(false); });
    return () => {
      active = false;
    };
  }, [query, page, reload, locationId]);
  useEffect(()=>{let active=true;listReuseCategories(pathway).then(value=>{if(active)setCategories(value)}).catch(()=>{});return()=>{active=false}},[pathway,locationId]);
  useEffect(()=>{let active=true;if(!category){queueMicrotask(()=>setAttributeFacets([]));return()=>{active=false}}
    listReuseAttributeFacets(category,pathway).then(value=>{if(active)setAttributeFacets(value)}).catch(()=>{if(active)setAttributeFacets([])});
    return()=>{active=false}},[category,pathway,locationId]);
  useEffect(() => {
    if (filtersOpen) {
      closeButton.current?.focus();
      document.body.style.overflow = "hidden";
    } else document.body.style.overflow = "";
    return () => {
      document.body.style.overflow = "";
    };
  }, [filtersOpen]);
  const update = (changes: Record<string, string | undefined>) => {
    const next = new URLSearchParams(params.toString());
    if('category' in changes)for(const key of ['specificationId','specificationMin','specificationMax','specificationUnit'])next.delete(key);
    if(!Object.prototype.hasOwnProperty.call(changes,"page"))next.delete("page");
    Object.entries(changes).forEach(([key, value]) =>
      value ? next.set(key, value) : next.delete(key),
    );
    router.push(`${pathway === "personal" ? "/reuse/community" : "/reuse/browse"}${next.size ? `?${next}` : ""}`);
  };
  const submit = (event: FormEvent) => {
    event.preventDefault();
    update({ q: search.trim() || undefined });
  };
  const applyPrice = () => {
    const low = validPrice(minDraft);
    const high = validPrice(maxDraft);
    if ((minDraft && low === undefined) || (maxDraft && high === undefined))
      return setPriceError("Enter non-negative numeric prices.");
    if (low !== undefined && high !== undefined && low > high)
      return setPriceError("Minimum price cannot exceed maximum price.");
    setPriceError("");
    update({ min: minDraft || undefined, max: maxDraft || undefined });
  };
  const clearAll = () => {
    setBrandDraft("");setModelDraft("");
    setMinDraft("");
    setMaxDraft("");
    setPriceError("");
    update({
      category: undefined,
      attributeId:undefined,attributeValue:undefined,brand:undefined,model:undefined,negotiable:undefined,
      min: undefined,
      max: undefined,
      condition: undefined,
      classification: undefined,
      sellerType: undefined,
      locality: undefined,
      region: undefined,
      city: undefined,
      availability: undefined,
      sort: undefined,
    });
  };
  const chips: [string, string, () => void][] = [
    category && ["Category", category, () => update({ category: undefined,attributeId:undefined,attributeValue:undefined })],
    attributeValue && ["Attribute",attributeValue,()=>update({attributeId:undefined,attributeValue:undefined})],
    brand && ["Brand",brand,()=>update({brand:undefined})],
    model && ["Model",model,()=>update({model:undefined})],
    negotiable && ["Negotiability",negotiable==="true"?"Negotiable":"Fixed",()=>update({negotiable:undefined})],
    min !== undefined && [
      "Minimum",
      `PKR ${min.toLocaleString()}`,
      () => {
        setMinDraft("");
        update({ min: undefined });
      },
    ],
    max !== undefined && [
      "Maximum",
      `PKR ${max.toLocaleString()}`,
      () => {
        setMaxDraft("");
        update({ max: undefined });
      },
    ],
    condition && [
      "Condition",
      condition,
      () => update({ condition: undefined }),
    ],
    classification && [
      "Classification",
      classification,
      () => update({ classification: undefined }),
    ],
    sellerType && [
      "Seller",
      sellerType,
      () => update({ sellerType: undefined }),
    ],
    locality && ["Locality", locality, () => update({ locality: undefined })],
    availability && [
      "Availability",
      availability,
      () => update({ availability: undefined }),
    ],
  ].filter(Boolean) as [string, string, () => void][];
  return (
    <PublicShell>
      <div className="reuse-page reuse-browse">
        <div className="page-container">
          <Breadcrumb current={pathway === "personal" ? "Explore Community" : "Shop Pre-Owned"} />
          <header className="reuse-browse__heading">
            <div>
              <p className="section-kicker">RELAY · {pathway === "personal" ? "Community Listings" : "Professional Sellers"}</p>
              <h1>{pathway === "personal" ? "Explore Community" : "Shop Pre-Owned"}</h1>
              <p>
                {pathway === "personal" ? "Find personal second-hand belongings near you. Contact the owner directly to arrange inspection and any transaction." : "Browse published products from professional RELAY shops with platform checkout and delivery."}
              </p>
            </div>
            {pathway === "personal" ? <div className="reuse-management__header-actions"><Link className="button button--primary" href="/account/reuse/listings/new">Post an Item</Link><Link className="button button--secondary" href="/account/reuse/listings">My Listings</Link></div> : <span>Professional RELAY listings</span>}
          </header>
          <form className="reuse-search reuse-search--browse" onSubmit={submit}>
            <label className="sr-only" htmlFor="reuse-browse-search">
              Search Reuse listings
            </label>
            <Icon name="search" />
            <input
              id="reuse-browse-search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Search products, categories, sellers…"
            />
            {search && (
              <button
                type="button"
                className="reuse-search__clear"
                aria-label="Clear search"
                onClick={() => {
                  setSearch("");
                  update({ q: undefined });
                }}
              >
                <Icon name="close" />
              </button>
            )}
            <button type="submit">Search</button>
          </form>
          <div className="reuse-toolbar">
            <button
              type="button"
              onClick={() => setFiltersOpen(true)}
              aria-expanded={filtersOpen}
            >
              Filters{chips.length ? ` (${chips.length})` : ""}
            </button>
            <p aria-live="polite">
              <strong>{loading ? "…" : total}</strong>{" "}
              {total === 1 ? "listing" : "listings"}
            </p>
            {!loading && !loadError && <p className="reuse-browse__summary" aria-live="polite">{analysis.status==="available" ? `Mean asking price: PKR ${analysis.meanAskingPrice?.toLocaleString("en-PK")} · Median: PKR ${analysis.medianAskingPrice?.toLocaleString("en-PK")} (${analysis.validPriceCount} priced listings)` : analysis.status==="no_data" ? "No matching prices to summarize." : analysis.status==="insufficient_data" ? "Matching listings have no valid PKR asking prices to summarize." : "Asking-price summary is temporarily unavailable."}</p>}
            <label>
              Sort
              <ThemeSelect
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
                <option value="price-low">Price: low to high</option>
                <option value="price-high">Price: high to low</option>
                <option value="price-reduced">Recent price reductions</option>
              </ThemeSelect>
            </label>
          </div>
          {chips.length > 0 && (
            <div className="reuse-chips" aria-label="Active filters">
              {chips.map(([name, value, remove]) => (
                <button
                  key={name}
                  type="button"
                  onClick={remove}
                  aria-label={`Remove ${name}: ${value}`}
                >
                  {value}
                  <Icon name="close" size={15} />
                </button>
              ))}
              <button type="button" onClick={clearAll}>
                Clear all
              </button>
            </div>
          )}
          <div className="reuse-browse__layout">
            <aside
              className={`reuse-filters ${filtersOpen ? "is-open" : ""}`}
              aria-label="Reuse listing filters"
            >
              <div className="reuse-filters__title">
                <h2>Refine</h2>
                <button
                  ref={closeButton}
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
                    update({ category: event.target.value || undefined,attributeId:undefined,attributeValue:undefined })
                  }
                >
                  <option value="">All categories</option>
                  {categories.map((item) => (
                    <option key={item.name} value={item.name}>{item.name} ({item.count})</option>
                  ))}
                </ThemeSelect>
              </label>
              {category && attributeFacets.length>0 && <label>Category attribute
                <ThemeSelect value={attributeId&&attributeValue?`${attributeId}|${attributeValue}`:""}
                  onChange={event=>{const [id,...rest]=event.target.value.split("|");update({attributeId:id||undefined,attributeValue:rest.join("|")||undefined})}}>
                  <option value="">Any attribute</option>
                  {attributeFacets.map(facet=><option key={`${facet.id}:${facet.value}`} value={`${facet.id}|${facet.value}`}>
                    {facet.label}: {facet.displayValue??(facet.type==="boolean"?(facet.value==="true"?"Yes":"No"):facet.value)}
                  </option>)}
                </ThemeSelect>
              </label>}
              <label>Brand<input value={brandDraft} onChange={event=>setBrandDraft(event.target.value)} placeholder="Any brand" maxLength={120} /></label>
              <label>Model<input value={modelDraft} onChange={event=>setModelDraft(event.target.value)} placeholder="Any model" maxLength={120} /></label>
              {pathway === "personal" && <>
                <label>Province or region<ThemeSelect value={region??""} onChange={event=>update({region:event.target.value||undefined})}>
                  <option value="">All regions</option>{["Punjab","Sindh","Khyber Pakhtunkhwa","Balochistan","Islamabad Capital Territory","Gilgit-Baltistan","Azad Jammu and Kashmir"].map(value=><option key={value}>{value}</option>)}
                </ThemeSelect></label>
                <label>City<input defaultValue={city??""} key={city??""} maxLength={80} onBlur={event=>update({city:event.target.value.trim()||undefined})} placeholder="Any city" /></label>
              </>}
              <button type="button" className="button button--secondary" onClick={()=>update({brand:brandDraft.trim()||undefined,model:modelDraft.trim()||undefined})}>Apply brand and model</button>
              <label>Negotiability<ThemeSelect value={negotiable??""} onChange={event=>update({negotiable:event.target.value||undefined})}>
                <option value="">Any</option><option value="true">Negotiable</option><option value="false">Fixed price</option>
              </ThemeSelect></label>
              <fieldset>
                <legend>Asking price</legend>
                <div className="reuse-price">
                  <label>
                    Minimum
                    <input
                      inputMode="numeric"
                      value={minDraft}
                      onChange={(event) => setMinDraft(event.target.value)}
                      placeholder="0"
                      aria-describedby={
                        priceError ? "reuse-price-error" : undefined
                      }
                    />
                  </label>
                  <label>
                    Maximum
                    <input
                      inputMode="numeric"
                      value={maxDraft}
                      onChange={(event) => setMaxDraft(event.target.value)}
                      placeholder="Any"
                      aria-describedby={
                        priceError ? "reuse-price-error" : undefined
                      }
                    />
                  </label>
                </div>
                {priceError && (
                  <p id="reuse-price-error" role="alert">
                    {priceError}
                  </p>
                )}
                <button type="button" onClick={applyPrice}>
                  Apply price
                </button>
              </fieldset>
              <Select
                label="Condition"
                value={condition}
                values={reuseConditions}
                onChange={(value) => update({ condition: value })}
              />
              <Select
                label="Classification"
                value={classification}
                values={reuseClassifications}
                onChange={(value) => update({ classification: value })}
              />
              {pathway === "professional" && <Select
                label="Seller type"
                value={sellerType}
                values={reuseSellerTypes}
                onChange={(value) => update({ sellerType: value })}
              />}
              <SpecificationRangeFilter facets={attributeFacets}/>
              <div><span>Location</span><UrlLocationSelector/>{locality&&<small>Legacy locality: {locality}. Choose a geographic area to replace it.</small>}</div>
              <Select
                label="Availability"
                value={availability}
          values={["Available", "Temporarily unavailable", "Unavailable"]}
                onChange={(value) => update({ availability: value })}
              />
              <button
                className="button button--secondary"
                type="button"
                onClick={clearAll}
              >
                Clear filters
              </button>
            </aside>
            <section className="reuse-results" aria-busy={loading}>
              {loading ? (
                <SkeletonGrid kind="reuse" label="Loading Reuse listings" />
              ) : loadError ? (
                <ErrorState title="Reuse listings could not be loaded" description="We couldn't load these listings. Your search and filters have been preserved." onRetry={() => setReload((value) => value + 1)} />
              ) : items.length ? (
                <>
                  <div className="reuse-grid">
                    {items.map((item, index) => (
                      <ReuseCard key={item.id} listing={item} eagerImage={index < 2} />
                    ))}
                  </div>
                  <nav className="reuse-browse__pagination" aria-label="Listing pages">
                    <button type="button" disabled={page<=1} onClick={()=>update({page:String(page-1)})}>Previous</button>
                    <span>Page {page} of {Math.max(1,Math.ceil(total/12))}</span>
                    <button type="button" disabled={page*12>=total} onClick={()=>update({page:String(page+1)})}>Next</button>
                  </nav>
                </>
              ) : (
                <EmptyState title="No Reuse Items Found" description="There are currently no items matching your search. Try adjusting your filters or exploring other categories." actions={[{label:"Clear Filters",onClick:clearAll,variant:"primary"},{label:"Explore Reuse Listings",href:"/reuse",variant:"secondary"}]} />
              )}
            </section>
          </div>
        </div>
      </div>
    </PublicShell>
  );
}

function Select({
  label,
  value,
  values,
  onChange,
}: {
  label: string;
  value?: string;
  values: readonly string[];
  onChange: (value: string | undefined) => void;
}) {
  return (
    <label>
      {label}
      <ThemeSelect
        value={value ?? ""}
        onChange={(event) => onChange(event.target.value || undefined)}
      >
        <option value="">Any {label.toLowerCase()}</option>
        {values.map((item) => (
          <option key={item}>{item}</option>
        ))}
      </ThemeSelect>
    </label>
  );
}
