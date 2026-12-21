"use client";
import {useLocationId,withLocationHref} from "@/services/geographic-navigation";


import {CategoryGrid} from "@/components/public/category-grid";
import {CategoryCard} from "@/components/public/category-card";
import Image from "next/image";
import {GeographicLink as Link} from "@/components/system/geographic-link";
import { useRouter } from "next/navigation";
import { FormEvent, useEffect, useState } from "react";
import { discoverTroveProducts, listTroveCategories, toProduct, type PublicTroveCategory } from "@/services/public-product-api";
import type { Product } from "@/types/products";
import { PublicShell } from "@/components/public/public-shell";
import { Icon } from "@/components/public/icons";
import { ProductCard } from "./product-card";

export function ProductLanding() {
 const locationId=useLocationId();
  const router = useRouter();
  const [query, setQuery] = useState("");
  const [catalogue,setCatalogue]=useState<Product[]>([]);
  const [categories,setCategories]=useState<PublicTroveCategory[]>([]);
  const [catalogueError, setCatalogueError] = useState(false);
  const [loading,setLoading]=useState(true);
  useEffect(()=>{let active=true;const refresh=()=>{if(document.hidden)return;void Promise.all([discoverTroveProducts({pageSize:5}),listTroveCategories()]).then(([result,taxonomy])=>{if(active){setCatalogue(result.items.map(toProduct));setCategories(taxonomy);setCatalogueError(false);}}).catch(()=>{if(active)setCatalogueError(true);}).finally(()=>{if(active)setLoading(false);});};refresh();window.addEventListener("focus",refresh);return()=>{active=false;window.removeEventListener("focus",refresh)};},[locationId]);
  const recent = catalogue;
  function submit(event: FormEvent) { event.preventDefault(); router.push(withLocationHref(`/new-products/browse${query.trim() ? `?q=${encodeURIComponent(query.trim())}` : ""}`,locationId)); }
  if (catalogueError) return <PublicShell><main className="page-container" role="alert"><h1>Product catalogue unavailable</h1><p>We could not load products right now. Please try again later.</p></main></PublicShell>;
  if (loading) return <PublicShell><main className="page-container" role="status"><h1>Loading TROVE products…</h1></main></PublicShell>;
return <PublicShell><div className="product-page"><section className="product-intro"><div className="page-container product-intro__grid"><div><p className="section-kicker">TROVE</p><h1>Find something worth bringing home.</h1><p>Explore new products from local stores and sellers.</p><form className="product-search" onSubmit={submit}><label className="sr-only" htmlFor="landing-product-search">Search new products</label><Icon name="search"/><input id="landing-product-search" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Search products, categories, stores…"/><button type="submit">Search products</button></form><div className="product-intro__actions"><Link className="button button--primary" href="/new-products/browse">Browse all products</Link></div></div><div className="product-intro__visual"><Image src="/marketplace/banners/local-retail.jpg" alt="A modern retail store with products on display" fill priority sizes="(max-width: 900px) 100vw, 42vw"/><span><strong>Discover products worth having.</strong><Link href="/new-products/browse">Browse the catalogue <Icon name="arrow" size={17}/></Link></span></div></div></section><section className="product-section product-categories"><div className="page-container"><div className="product-section__heading"><div><p className="section-kicker">Shop by category</p><h2>Start with what you need</h2></div></div><CategoryGrid>{categories.filter((category)=>!category.parentId).map((category)=><CategoryCard key={category.id} mode="trove" id={category.id} slug={category.slug} name={category.name} count={category.productCount} noun="products" href={`/new-products/browse?category=${encodeURIComponent(category.name)}`}/>)}</CategoryGrid></div></section><ProductCollection title="Recently Published" kicker="New to the catalogue" items={recent}/><section className="product-cta"><div className="page-container"><div><p className="section-kicker">Browse every category</p><h2>Compare available new products.</h2></div><Link className="button button--accent" href="/new-products/browse">Browse all products</Link></div></section></div></PublicShell>;
}

function ProductCollection({ title, kicker, items }: { title: string; kicker: string; items: Product[] }) { return <section className="product-section"><div className="page-container"><div className="product-section__heading"><div><p className="section-kicker">{kicker}</p><h2>{title}</h2></div><Link href="/new-products/browse">View all <Icon name="arrow" size={17}/></Link></div>{items.length?<div className="product-grid">{items.map((item) => <ProductCard key={item.id} product={item}/>)}</div>:<p>No published products are available yet.</p>}</div></section>; }
