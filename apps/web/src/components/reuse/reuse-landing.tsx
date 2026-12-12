"use client";

import Link from "next/link";
import { FormEvent, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { PublicShell } from "@/components/public/public-shell";
import { Icon } from "@/components/public/icons";
import { localities } from "@/data/marketplace";
import { discoverReuse, listReuseCategories, toReuseListing, type ReuseCategory } from "@/services/public-reuse-api";
import type { ReuseListing } from "@/types/reuse";
import { ReuseCard } from "./reuse-card";

export function ReuseLanding() {
  const router = useRouter();
  const [query, setQuery] = useState("");
  const [listings, setListings] = useState<ReuseListing[]>([]);
  const [categories, setCategories] = useState<ReuseCategory[]>([]);
  const [refurbished,setRefurbished]=useState<ReuseListing[]>([]);
  const [surplus,setSurplus]=useState<ReuseListing[]>([]);
  const [reduced,setReduced]=useState<ReuseListing[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(false);
  useEffect(() => {
    let active=true;
    Promise.all([discoverReuse({sort:"newest",pageSize:4}),listReuseCategories(),
      discoverReuse({sort:"newest",classification:"Refurbished",pageSize:4}),
      discoverReuse({sort:"newest",classification:"Surplus",pageSize:4}),
      discoverReuse({sort:"price-reduced",reduced:"true",pageSize:4})])
      .then(([page,groups,refurbishedPage,surplusPage,reducedPage])=>{if(active){
        setListings(page.items.map(toReuseListing));setCategories(groups);
        setRefurbished(refurbishedPage.items.map(toReuseListing));setSurplus(surplusPage.items.map(toReuseListing));
        setReduced(reducedPage.items.map(toReuseListing).filter(item=>item.previousAskingPrice&&item.previousAskingPrice>item.askingPrice));
      }})
      .catch(()=>{if(active)setError(true)})
      .finally(()=>{if(active)setLoading(false)});
    return ()=>{active=false};
  }, []);
  function submit(event: FormEvent) {
    event.preventDefault();
    const value = query.trim();
    router.push(
      `/reuse/browse${value ? `?q=${encodeURIComponent(value)}` : ""}`,
    );
  }
  const recent = listings;
  return (
    <PublicShell>
      <div className="reuse-page">
        <section className="reuse-hero">
          <div className="page-container reuse-hero__grid">
            <div>
              <p className="section-kicker">RELAY · Pre-Owned Marketplace</p>
              <h1>Give Products Another Life.</h1>
              <p>
                Search second-hand and refurbished products offered through
                CONFLUMIX&apos;s local marketplace.
              </p>
              <form className="reuse-search" onSubmit={submit}>
                <label className="sr-only" htmlFor="reuse-landing-search">
                  Search RELAY products
                </label>
                <Icon name="search" />
                <input
                  id="reuse-landing-search"
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                  placeholder="Search laptops, furniture, books…"
                />
                {query && (
                  <button
                    type="button"
                    className="reuse-search__clear"
                    aria-label="Clear search"
                    onClick={() => setQuery("")}
                  >
                    <Icon name="close" />
                  </button>
                )}
                <button type="submit">Search RELAY</button>
              </form>
              <div className="reuse-hero__actions">
                <Link className="button button--primary" href="/reuse/browse">
                  Browse all listings
                </Link>
                <Link
                  className="button button--secondary"
                  href="/reuse/sell/new"
                >
                  Start a Reuse listing
                </Link>
              </div>
            </div>
            <aside>
              <span>RELAY marketplace</span>
              <strong>{loading ? "Loading listings…" : error ? "Catalogue unavailable" : `${listings.length} recently published listings`}</strong>
              <p>{error ? "The listing service did not respond. Please try again later." : "Explore published pre-owned, refurbished and surplus items."}</p>
            </aside>
          </div>
        </section>
        <section className="reuse-section">
          <div className="page-container">
            <div className="reuse-section__heading">
              <div>
                <p className="section-kicker">RELAY categories</p>
                <h2>Browse by category</h2>
              </div>
            </div>
            <div className="reuse-category-grid">
              {categories.map((category) => (
                <Link
                  key={category.name}
                  href={`/reuse/browse?category=${encodeURIComponent(category.name)}`}
                >
                  <span>{category.name} ({category.count})</span>
                  <Icon name="chevron" size={17} />
                </Link>
              ))}
            </div>
          </div>
        </section>
        <section className="reuse-section" aria-label="Discover RELAY listings by locality">
          <div className="page-container">
            <div className="reuse-section__heading"><div><p className="section-kicker">Nearby discovery</p>
              <h2>Explore by locality</h2></div></div>
            <div className="reuse-category-grid">{localities.slice(0,5).map(locality=><Link
              key={locality} href={`/reuse/browse?locality=${encodeURIComponent(locality)}`}>
              <span>{locality}</span><Icon name="chevron" size={17}/>
            </Link>)}</div>
          </div>
        </section>
        <Collection title="Recently listed" items={recent} loading={loading} error={error} />
        {refurbished.length > 0 && (
          <Collection title="Refurbished items" items={refurbished} />
        )}{" "}
        {surplus.length > 0 && (
          <Collection title="Surplus items" items={surplus} />
        )}{" "}
        {reduced.length > 0 && (
          <Collection title="Recent asking-price reductions" items={reduced} />
        )}
        <section className="reuse-cta">
          <div className="page-container">
            <div>
              <p className="section-kicker">Keep exploring</p>
              <h2>Filter the complete Reuse catalogue.</h2>
            </div>
            <Link className="button button--accent" href="/reuse/browse">
              Browse Reuse listings
            </Link>
          </div>
        </section>
      </div>
    </PublicShell>
  );
}

function Collection({
  title,
  items,
  loading=false,error=false,
}: {
  title: string;
  items: ReuseListing[];
  loading?:boolean;error?:boolean;
}) {
  return (
    <section className="reuse-section reuse-section--listings">
      <div className="page-container">
        <div className="reuse-section__heading">
          <h2>{title}</h2>
          <Link href="/reuse/browse">
            View all <Icon name="arrow" size={17} />
          </Link>
        </div>
        {loading?<p role="status">Loading published RELAY listings…</p>:error?
          <p role="alert">Published listings are temporarily unavailable.</p>:items.length?
          <div className="reuse-grid">{items.map((item) => <ReuseCard key={item.id} listing={item} />)}</div>:
          <p>No published RELAY listings are available yet.</p>}
      </div>
    </section>
  );
}
