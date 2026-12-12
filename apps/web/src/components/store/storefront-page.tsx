"use client";

import Link from "next/link";
import Image from "next/image";
import { useEffect, useState } from "react";
import { Breadcrumb, PublicShell } from "@/components/public/public-shell";
import {discoverTroveProducts,type PublicTroveProduct} from "@/services/public-product-api";

type PublicStore = {
  id: string;
  name: string;
  description: string | null;
  publicContact: string | null;
  deliveryOptions: string[];
  paymentMethod: string | null;
  returnPolicy: string | null;
  createdAt: string;
  sellerName: string;
  sellerType: "individual" | "business";
  verified: boolean;
  logoPath: string | null;
  bannerPath: string | null;
};

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";

export function StorefrontPage({ storeId }: { storeId: string }) {
  const [store, setStore] = useState<PublicStore | null>(null);
  const [sections, setSections] = useState<{ id: string; name: string }[]>([]);
  const [products, setProducts] = useState<PublicTroveProduct[]>([]);
  const [page,setPage]=useState(1);
  const [sectionId,setSectionId]=useState<string|undefined>();
  const [total,setTotal]=useState(0);
  const [rating,setRating]=useState<{count:number;average:number|null}|null>(null);
  const [state, setState] = useState<"loading" | "ready" | "missing" | "error">("loading");

  useEffect(() => {
    const controller = new AbortController();
    if (!apiBaseUrl || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(storeId)) {
      queueMicrotask(() => setState(apiBaseUrl ? "missing" : "error"));
      return () => controller.abort();
    }
    fetch(`${apiBaseUrl}/api/stores/${encodeURIComponent(storeId)}`, {
      headers: { Accept: "application/json" },
      cache: "no-store",
      signal: controller.signal,
    }).then(async (response) => {
      if (response.status === 404) { setState("missing"); return; }
      if (!response.ok) { setState("error"); return; }
      const result = await response.json() as PublicStore;
      if (!result || result.id.toLowerCase() !== storeId.toLowerCase() || typeof result.name !== "string") {
        setState("error"); return;
      }
      setStore(result);
      const sectionResponse = await fetch(`${apiBaseUrl}/api/stores/${encodeURIComponent(storeId)}/sections`, { signal: controller.signal, cache: "no-store" });
      if (!sectionResponse.ok) { setState("error"); return; }
      setSections(await sectionResponse.json() as { id: string; name: string }[]);
      const catalogue=await discoverTroveProducts({storeId,page,pageSize:12,sectionId});
      setProducts(catalogue.items);
      setTotal(catalogue.total);
      const ratingResponse=await fetch(`${apiBaseUrl}/api/stores/${encodeURIComponent(storeId)}/trove-rating`,{signal:controller.signal,cache:"no-store"});
      setRating(ratingResponse.ok?await ratingResponse.json() as {count:number;average:number|null}:null);
      setState("ready");
    }).catch((error: unknown) => {
      if (error instanceof DOMException && error.name === "AbortError") return;
      setState("error");
    });
    return () => controller.abort();
  }, [storeId,page,sectionId]);

  if (state === "loading") return <PublicShell><div className="store-state page-container" role="status">Loading store…</div></PublicShell>;
  if (state === "missing") return <PublicShell><div className="store-state page-container"><p className="section-kicker">Store unavailable</p><h1>We couldn’t find this store.</h1><p>The link may be incorrect, or the store is no longer public.</p><Link className="button button--primary" href="/new-products">Return to TROVE</Link></div></PublicShell>;
  if (state === "error" || !store) return <PublicShell><div className="store-state page-container" role="alert"><p className="section-kicker">Store unavailable</p><h1>We couldn’t load this store.</h1><p>Check your connection and try again.</p><button className="button button--primary" type="button" onClick={() => window.location.reload()}>Try again</button></div></PublicShell>;
  const mediaBase = `${process.env.NEXT_PUBLIC_SUPABASE_URL?.replace(/\/+$/, "") ?? ""}/storage/v1/object/public/seller-shop-media/`;

  return <PublicShell><div className="storefront page-container">
    <Breadcrumb current={store.name}/>
    <header className="store-hero">
      <div className="store-banner">{store.bannerPath ? <Image src={`${mediaBase}${store.bannerPath}`} alt={`${store.name} banner`} fill unoptimized sizes="(max-width: 767px) 100vw, 1200px"/> : <div className="store-banner__fallback" aria-hidden="true"/>}</div>
      <div className="store-identity"><div className="store-logo">{store.logoPath ? <Image src={`${mediaBase}${store.logoPath}`} alt={`${store.name} logo`} width={96} height={96} unoptimized/> : <span aria-hidden="true">{store.name.slice(0, 1)}</span>}</div><div><div className="store-title-row"><h1>{store.name}</h1>{store.verified && <span className="verified-badge">Verified on CONFLUMIX</span>}</div><p>{store.sellerName} · {store.sellerType === "business" ? "Business" : "Individual seller"}</p><p className="store-rating">{rating?rating.count?`★ ${Number(rating.average).toFixed(1)} · ${rating.count} verified product ratings`:"No product reviews yet":"Product ratings unavailable"}</p></div><Link className="button button--secondary" href="/new-products">Return to marketplace</Link></div>
    </header>
    <div className="store-layout"><main className="store-main"><section className="store-about"><p className="section-kicker">About the store</p><h2>Store information</h2><p>{store.description || "This store has not added a description yet."}</p></section>
      {sections.length > 0 && <section aria-labelledby="store-sections"><div className="store-section-heading"><div><p className="section-kicker">Shop organization</p><h2 id="store-sections">Sections</h2></div></div><nav className="store-section-filters" aria-label="Store sections"><button type="button" aria-current={!sectionId?"page":undefined} onClick={()=>{setSectionId(undefined);setPage(1);}}>All products</button>{sections.map((section)=><button key={section.id} type="button" aria-current={sectionId===section.id?"page":undefined} onClick={()=>{setSectionId(section.id);setPage(1);}}>{section.name}</button>)}</nav></section>}
      <section aria-labelledby="store-products"><div className="store-section-heading"><div><p className="section-kicker">Store catalogue</p><h2 id="store-products">Products</h2><p className="store-section-count">{total} published {total === 1 ? "product" : "products"}</p></div></div>{products.length?<div className="store-product-grid">{products.map((product)=><article className="store-product-card" key={product.id}><Link href={`/new-products/${product.id}`} className="store-product-card__link"><div className="store-product-card__image">{product.imageUrl?<Image src={product.imageUrl.startsWith("http")?product.imageUrl:`${apiBaseUrl}${product.imageUrl}`} alt={product.title} fill sizes="(max-width: 520px) 50vw, (max-width: 800px) 33vw, 240px" unoptimized/>:<span aria-hidden="true">No image</span>}</div><div className="store-product-card__body"><h3>{product.title}</h3><p className="store-product-card__rating">{product.ratingCount?`★ ${Number(product.ratingAverage).toFixed(1)} (${product.ratingCount})`:"No reviews yet"}</p><p className="store-product-card__price">Rs {Number(product.price).toLocaleString("en-PK")}{product.promotionLabel&&product.originalPrice!==undefined&&<del className="store-product-card__original-price">Rs {Number(product.originalPrice).toLocaleString("en-PK")}</del>}</p>{product.promotionLabel&&<p className="store-product-card__promotion">{product.promotionLabel}</p>}<p className="store-product-card__meta">{product.quantity} in stock · {sections.find((section)=>section.id===product.sectionId)?.name??"Store catalogue"}</p></div></Link></article>)}</div>:<div className="store-empty"><h3>No published products in this section.</h3></div>}<nav className="product-pagination" aria-label="Store product pages"><button type="button" disabled={page<=1} onClick={()=>setPage(page-1)}>Previous</button><span>Page {page} of {Math.max(1,Math.ceil(total/12))}</span><button type="button" disabled={page*12>=total} onClick={()=>setPage(page+1)}>Next</button></nav></section>
    </main><aside className="store-info" aria-label="Store information"><h2>Store information</h2><Info title="Delivery" value={store.deliveryOptions.length ? store.deliveryOptions.join(" · ") : "Not provided"}/><Info title="Returns & exchanges" value={store.returnPolicy || "Not provided"}/>{store.paymentMethod && <Info title="Payment" value={store.paymentMethod}/>}<Info title="Member since" value={new Intl.DateTimeFormat("en-PK", { month: "long", year: "numeric" }).format(new Date(store.createdAt))}/>{store.publicContact && <Info title="Public support" value={store.publicContact}/>}</aside></div>
  </div></PublicShell>;
}

function Info({ title, value }: { title: string; value: string }) { return <div className="store-info__item"><h3>{title}</h3><p>{value}</p></div>; }
