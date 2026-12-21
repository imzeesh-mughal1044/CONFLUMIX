"use client";
import "./discovery-distance.css";
import {ThemeSelect} from "@/components/system/theme-select";
import Link from "next/link";
import {useCallback,useEffect,useRef,useState} from "react";
import {usePathname,useRouter,useSearchParams} from "next/navigation";
import {modeMeta} from "@/data/marketplace";
import {discoverMarketplace,getDiscoveryReferences} from "@/services/marketplace";
import type {MarketplaceListing,MarketplaceMode,SortOption} from "@/types/marketplace";
import {Breadcrumb,PublicShell} from "./public-shell";
import {SearchBar} from "./search-bar";
import {ListingCard} from "./listing-card";
import {Icon} from "./icons";
import {UrlLocationSelector} from "@/components/system/location-selector";

const modes=[{value:"all",label:"All modes"},...Object.entries(modeMeta).map(([value,meta])=>({value,label:meta.short}))];
const statuses:Record<string,[string,string][]>={"new-products":[["available","In stock"],["out_of_stock","Out of stock"]],reuse:[["available","Available"],["temporarily_unavailable","Temporarily unavailable"],["unavailable","Unavailable"]],tasks:[["open","Open for proposals"]],donations:[["published","Published"],["approved","Approved"],["matched","Matched"],["allocated","Allocated"]]};
export function DiscoveryExplorer({kind}:{kind:"marketplace"|"search"|"discover"}){
 const pathname=usePathname(),router=useRouter(),params=useSearchParams();
 const candidate=params.get("mode"),mode=(modes.some(x=>x.value===candidate)?candidate:"all") as MarketplaceMode|"all";
 const locationId=params.get("locationId")||undefined;
 const locality=params.get("location")||undefined,query=params.get("q")?.trim()??"",category=params.get("category")??"",status=params.get("status")??"",condition=params.get("condition")??"";
 const sort=(params.get("sort")??"newest") as SortOption,min=params.get("min")??"",max=params.get("max")??"";
 const parsedPage=Number(params.get("page")),page=Number.isInteger(parsedPage)&&parsedPage>0?parsedPage:1;
 const [items,setItems]=useState<MarketplaceListing[]>([]),[categories,setCategories]=useState<string[]>([]),[referenceNames,setReferenceNames]=useState<{name:string;slug:string}[]>([]);
 const [total,setTotal]=useState(0),[loading,setLoading]=useState(true),[error,setError]=useState(""),[attempt,setAttempt]=useState(0),[filtersOpen,setFiltersOpen]=useState(false);
 const panel=useRef<HTMLElement>(null),trigger=useRef<HTMLButtonElement>(null),close=useRef<HTMLButtonElement>(null);
 const update=useCallback((changes:Record<string,string|undefined>)=>{const next=new URLSearchParams(params.toString());if(!("page" in changes))next.delete("page");Object.entries(changes).forEach(([key,value])=>value?next.set(key,value):next.delete(key));router.push(`${pathname}${next.size?`?${next}`:""}`)},[params,pathname,router]);
 useEffect(()=>{const controller=new AbortController();void getDiscoveryReferences(controller.signal).then(result=>{if(!controller.signal.aborted)setReferenceNames(result.localities)}).catch(()=>{});return()=>controller.abort();},[]);
 useEffect(()=>{
  let active=true,sequence=0,controller=new AbortController();
  const refresh=()=>{if(document.hidden)return;controller.abort();controller=new AbortController();const signal=controller.signal,request=++sequence;
   queueMicrotask(()=>{if(active&&request===sequence){setLoading(true);setError("");}});
   void discoverMarketplace({query,mode,locality,locationId,category:category||undefined,status:status||undefined,condition:condition||undefined,sort,page,limit:24,min:min!==""?Number(min):undefined,max:max!==""?Number(max):undefined},signal).then(result=>{if(active&&request===sequence&&!signal.aborted){setItems(result.items);setCategories(result.categories);setTotal(result.total);}}).catch(e=>{if(active&&request===sequence&&!signal.aborted){setItems([]);setTotal(0);setError(e instanceof Error?e.message:"Discovery unavailable.");}}).finally(()=>{if(active&&request===sequence&&!signal.aborted)setLoading(false);});
  };refresh();window.addEventListener("focus",refresh);return()=>{active=false;controller.abort();window.removeEventListener("focus",refresh)};
 },[query,mode,locality,locationId,category,status,condition,sort,page,min,max,attempt]);
 useEffect(()=>{if(!filtersOpen)return;const returnFocus=trigger.current;const previous=document.body.style.overflow;document.body.style.overflow="hidden";close.current?.focus();const resized=()=>{if(innerWidth>=768)setFiltersOpen(false)};window.addEventListener("resize",resized);return()=>{document.body.style.overflow=previous;window.removeEventListener("resize",resized);returnFocus?.focus()};},[filtersOpen]);
 function panelKey(event:React.KeyboardEvent<HTMLElement>){if(!filtersOpen)return;if(event.key==="Escape"){event.preventDefault();setFiltersOpen(false)}if(event.key==="Tab"){const focusable=Array.from(panel.current?.querySelectorAll<HTMLElement>('button:not([disabled]),select,input,a[href]')??[]).filter(el=>el.getClientRects().length);const first=focusable[0],last=focusable.at(-1);if(event.shiftKey&&document.activeElement===first){event.preventDefault();last?.focus()}else if(!event.shiftKey&&document.activeElement===last){event.preventDefault();first?.focus()}}}
 const selectedLocation=referenceNames.find(x=>x.slug===locality||x.name===locality)?.name??locality;
 const heading=kind==="marketplace"?"Explore the marketplace":kind==="search"?"Search results":"Discover around you";
 const hasFilters=Boolean(locationId||locality||category||status||condition||min||max);
 const clear=()=>update({locationId:undefined,location:undefined,category:undefined,status:undefined,condition:undefined,kind:undefined,min:undefined,max:undefined,sort:undefined});
 const monetary=mode==="new-products"||mode==="reuse"||mode==="tasks";
 return <PublicShell><div className="discovery-page"><div className="page-container"><Breadcrumb current={heading}/><section className="discovery-heading"><div><p className="section-kicker">Unified local discovery</p><h1>{heading}</h1><p>{query?`Showing matches for "${query}".`:"Discover published products, pre-owned listings, open tasks and organization needs."}</p></div>{kind==="discover"&&<div className="location-spotlight"><Icon name="pin"/><span>Exploring</span><strong>{selectedLocation??(locationId?"Selected geographic scope":"All Pakistan")}</strong></div>}</section>
 <p>Each marketplace retains its own workflow. <Link href="/donations/resources">Browse HAVEN resource offers</Link>.</p>{sort==="distance"&&<p>Approximate straight-line distances between recorded location points, not travel or address distances. Broad, missing and remote locations remain unranked.</p>}<SearchBar key={JSON.stringify([query,locality])} initialValue={query} locality={locality}/>
 <div className="mode-tabs" role="group" aria-label="Marketplace mode">{modes.map(x=><button key={x.value} aria-pressed={mode===x.value} className={mode===x.value?"is-active":""} onClick={()=>update({mode:x.value==="all"?undefined:x.value,category:undefined,status:undefined,condition:undefined,kind:undefined,min:undefined,max:undefined,sort:undefined})}>{x.label}</button>)}</div>
 <section className="discovery-layout">
 {filtersOpen&&<button className="discovery-filter-backdrop" aria-label="Close discovery filters" tabIndex={-1} onClick={()=>setFiltersOpen(false)}/>}
 <aside ref={panel} className={`filter-panel ${filtersOpen?"is-open":""}`} role={filtersOpen?"dialog":undefined} aria-modal={filtersOpen?true:undefined} aria-label="Discovery filters" onKeyDown={panelKey}><div className="filter-title"><h2>Refine</h2><div>{hasFilters&&<button onClick={clear}>Clear</button>}<button ref={close} className="filter-close" onClick={()=>setFiltersOpen(false)} aria-label="Close filters"><Icon name="close"/></button></div></div>
 <div><span>Location</span><UrlLocationSelector/>{locality&&<p>Legacy locality: {selectedLocation}. Clear or choose a catalogue location to replace it.</p>}</div>
 <label>Category<ThemeSelect value={category} onChange={e=>update({category:e.target.value||undefined})}><option value="">All categories</option>{[...new Set([...categories,...(category?[category]:[])])].sort().map(x=><option key={x}>{x}</option>)}</ThemeSelect></label>
 {mode!=="all"&&<label>Status<ThemeSelect value={status} onChange={e=>update({status:e.target.value||undefined})}><option value="">Any public status</option>{statuses[mode]?.map(([value,label])=><option key={value} value={value}>{label}</option>)}</ThemeSelect></label>}
 {monetary&&<><label>Minimum {mode==="tasks"?"budget":"price"}<input type="number" min="0" step="0.01" value={min} onChange={e=>update({min:e.target.value||undefined})}/></label><label>Maximum {mode==="tasks"?"budget":"price"}<input type="number" min="0" step="0.01" value={max} onChange={e=>update({max:e.target.value||undefined})}/></label></>}
 {mode==="reuse"&&<label>Condition<ThemeSelect value={condition} onChange={e=>update({condition:e.target.value||undefined})}><option value="">Any condition</option>{[["new","New"],["like_new","Like new"],["good","Good"],["fair","Fair"],["needs_repair","Needs repair"],["refurbished","Refurbished"]].map(([value,label])=><option key={value} value={value}>{label}</option>)}</ThemeSelect></label>}
 <button className="button button--primary discovery-filter-done" onClick={()=>setFiltersOpen(false)}>Show results</button></aside>
 <div className="result-region"><div className="result-toolbar"><button ref={trigger} className="filter-trigger" aria-expanded={filtersOpen} onClick={()=>setFiltersOpen(true)}>Filters</button><p aria-live="polite">{loading?"Loading records...":error?"Results unavailable":`${total} ${total===1?"result":"results"}`}</p><label>Sort by<ThemeSelect value={sort==="recommended"?"newest":sort} onChange={e=>update({sort:e.target.value})}><option value="newest">Recently published</option><option value="alphabetical">Alphabetical</option>{locationId&&<option value="distance">Approximate nearest location</option>}{monetary&&<><option value="price-low">{mode==="tasks"?"Budget":"Price"}: low to high</option><option value="price-high">{mode==="tasks"?"Budget":"Price"}: high to low</option></>}{mode==="donations"&&<option value="urgency">Urgency</option>}</ThemeSelect></label></div>
 {error?<div className="empty-state" role="alert"><h2>Discovery unavailable</h2><p>{error}</p><button className="button button--secondary" onClick={()=>setAttempt(n=>n+1)}>Retry</button></div>:loading?<div className="listing-grid" aria-label="Loading results">{Array.from({length:6},(_,index)=><div className="listing-skeleton" key={index}/>)}</div>:items.length?<><div className="listing-grid">{items.map(item=><ListingCard key={`${item.mode}:${item.id}`} item={item}/>)}</div>{total>24&&<nav className="discovery-pagination" aria-label="Discovery pages"><button className="button button--secondary" disabled={page===1} onClick={()=>update({page:String(page-1)})}>Previous</button><span>Page {page} of {Math.ceil(total/24)}</span><button className="button button--secondary" disabled={page*24>=total} onClick={()=>update({page:String(page+1)})}>Next</button></nav>}</>:<div className="empty-state"><span><Icon name="search" size={28}/></span><h2>No matching public records</h2><p>Try another locality or marketplace, or clear your filters.</p><button className="button button--primary" onClick={clear}>Clear filters</button><Link className="button button--secondary" href="/marketplace">Explore all modes</Link></div>}
 </div></section></div></div></PublicShell>;
}
