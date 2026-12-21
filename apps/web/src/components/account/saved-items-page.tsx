"use client";
import {ThemeSelect} from "@/components/system/theme-select";

import Image from "next/image";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useMemo, useState } from "react";
import { readAuthSession } from "@/lib/auth";
import { findPublicProduct } from "@/services/products";
import { savedItemsEvent } from "@/services/saved-items";
import { listTroveSavedProducts, removeTroveSavedProduct, type PersistedSavedProduct } from "@/services/trove-commerce-api";
import { listSavedReuse, removePublicReuse, type SavedReuseListing } from "@/services/public-reuse-api";
import { PublicShell } from "@/components/public/public-shell";
import {useAccountIdentityGuard} from "./use-account-identity-guard";

type Entry = { key:string;id:string;mode:"new-products"|"reuse";title:string;
  savedAt:string;detail:string;status:string;image:string;href?:string;listingType?:"professional"|"personal" };
const apiBase=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??"";

export function SavedItemsPage(){
  const router=useRouter();
  const [trove,setTrove]=useState<PersistedSavedProduct[]>([]);
  const [reuse,setReuse]=useState<SavedReuseListing[]>([]);
  const [ready,setReady]=useState(false);
  const [mode,setMode]=useState<"all"|"new-products"|"reuse">("all");
  const [listingType,setListingType]=useState<"all"|"professional"|"personal">("all");
  const [sort,setSort]=useState<"recent"|"oldest">("recent");
  const [notice,setNotice]=useState("");
  useAccountIdentityGuard(()=>{setTrove([]);setReuse([]);setReady(false);setNotice("")});
  const load=useCallback(async()=>{
    const [products,listings]=await Promise.allSettled([listTroveSavedProducts(),listSavedReuse()]);
    if(products.status==="fulfilled")setTrove(products.value.items);
    if(listings.status==="fulfilled")setReuse(listings.value.items);
    if(products.status==="rejected"||listings.status==="rejected")setNotice("Some saved items could not be loaded. Please retry.");
  },[]);
  useEffect(()=>{
    let active=true;
    void readAuthSession().then(session=>{
      if(!active)return;
      if(!session){router.replace("/auth/login?next=%2Faccount%2Fsaved");return}
      void load().finally(()=>{if(active)setReady(true)});
    });
    const sync=()=>void load();window.addEventListener(savedItemsEvent,sync);
    return()=>{active=false;window.removeEventListener(savedItemsEvent,sync)};
  },[router,load]);
  const entries=useMemo<Entry[]>(()=>[
    ...trove.map(item=>({key:`trove:${item.id}`,id:item.id,mode:"new-products" as const,title:item.title,
      savedAt:item.savedAt,detail:item.price===null?"Price unavailable":`PKR ${item.price.toLocaleString("en-PK")}`,
      status:item.stock>0?"Available":"Out of stock",image:findPublicProduct(item.id)?.image||"/products/home.jpg",href:`/new-products/${item.id}`,listingType:undefined})),
    ...reuse.map(item=>({key:`reuse:${item.id}`,id:item.id,mode:"reuse" as const,title:item.title,
      savedAt:item.savedAt,detail:`${item.category} · PKR ${item.askingPrice.toLocaleString("en-PK")}`,
      status:item.status==="active"?item.availability:"Unavailable",
      image:item.imageUrl?`${apiBase}${item.imageUrl}`:"/marketplace/used-laptop.png",
      href:item.status==="active"?`/reuse/${item.id}`:undefined,listingType:item.sellerPathway})),
  ].filter(item=>(mode==="all"||item.mode===mode)&&(listingType==="all"||item.listingType===listingType)).sort((a,b)=>sort==="recent"
    ?b.savedAt.localeCompare(a.savedAt):a.savedAt.localeCompare(b.savedAt)),[trove,reuse,mode,listingType,sort]);
  async function remove(item:Entry){
    try{
      if(item.mode==="reuse")await removePublicReuse(item.id);else await removeTroveSavedProduct(item.id);
      await load();setNotice(`${item.title} removed from Saved Items.`);
      window.dispatchEvent(new Event(savedItemsEvent));
    }catch(error){setNotice(error instanceof Error?error.message:"Could not remove saved item.")}
  }
  return <PublicShell><div className="saved-page"><div className="page-container">
    <header className="saved-hero"><div><p className="section-kicker">Shared account</p><h1>Saved Items</h1>
      <p>Keep track of TROVE and RELAY listings you want to revisit.</p></div>
      <div><strong>{trove.length+reuse.length}</strong><span>Total saved</span></div></header>
    {notice&&<div className="profile-notice" role="status">{notice}</div>}
    <section className="saved-controls" aria-label="Saved item controls">
      <label><span>Marketplace mode</span><ThemeSelect value={mode} onChange={event=>setMode(event.target.value as typeof mode)}>
        <option value="all">All Saved Items</option><option value="new-products">TROVE</option><option value="reuse">RELAY</option>
      </ThemeSelect></label>
      <label><span>RELAY listing type</span><ThemeSelect value={listingType} onChange={event=>setListingType(event.target.value as typeof listingType)}><option value="all">All listing types</option><option value="professional">Professional Seller</option><option value="personal">Community Listing</option></ThemeSelect></label>
      <label><span>Sort by</span><ThemeSelect value={sort} onChange={event=>setSort(event.target.value as typeof sort)}>
        <option value="recent">Recently Saved</option><option value="oldest">Oldest Saved</option>
      </ThemeSelect></label><Link className="button button--primary" href="/marketplace">Explore More</Link>
    </section>
    {!ready?<div className="route-loading" role="status">Loading saved items…</div>:entries.length?
      <div className="saved-grid">{entries.map(item=><article key={item.key}>
        <div className="saved-image"><Image src={item.image} alt="" fill sizes="(max-width: 600px) 100vw, 300px" unoptimized/></div>
        <div><span>{item.mode==="new-products"?"TROVE":item.listingType==="personal"?"RELAY · Community Listing":"RELAY · Professional Seller"}</span><h2>{item.title}</h2>
          <p>{item.detail}</p><small>Saved {new Date(item.savedAt).toLocaleDateString("en-PK")}</small><b>{item.status}</b>
          <footer>{item.href?<Link href={item.href}>View Item</Link>:<span>Item unavailable</span>}
            <button type="button" onClick={()=>void remove(item)}>Remove from Saved</button></footer>
        </div></article>)}</div>:
      <div className="saved-empty"><strong>No saved items match this view</strong>
        <p>Save a TROVE product or RELAY listing to revisit it here.</p>
        <Link className="button button--primary" href="/marketplace">Explore More</Link></div>}
  </div></div></PublicShell>;
}
