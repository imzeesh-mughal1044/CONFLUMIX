"use client";
import {Suspense,useEffect,useId,useRef,useState} from "react";
import {usePathname,useRouter,useSearchParams} from "next/navigation";
import {locationRequest,locationCaption,type GeographicLocation,type LocationPage} from "@/services/locations";
import {Icon} from "@/components/public/icons";
import "./location-selector.css";

export function LocationSelector({value,onApply,label="Location",disabled=false}:{value?:string|null;onApply:(value:GeographicLocation|null)=>void;label?:string;disabled?:boolean}){
 const id=useId(),trigger=useRef<HTMLButtonElement>(null),dialog=useRef<HTMLDialogElement>(null),search=useRef<HTMLInputElement>(null);
 const [open,setOpen]=useState(false),[selected,setSelected]=useState<GeographicLocation|null>(null),[draft,setDraft]=useState<GeographicLocation|null>(null);
 const [parent,setParent]=useState<string|null>(null),[query,setQuery]=useState(""),[data,setData]=useState<LocationPage|null>(null),[loading,setLoading]=useState(false),[error,setError]=useState(""),[attempt,setAttempt]=useState(0),[cursor,setCursor]=useState<string|null>(null);
 useEffect(()=>{const controller=new AbortController();queueMicrotask(()=>{if(controller.signal.aborted)return;setSelected(null);if(value)void locationRequest<GeographicLocation>(`/${encodeURIComponent(value)}`,controller.signal).then(result=>{if(!controller.signal.aborted)setSelected(result)}).catch(()=>{});});return()=>controller.abort()},[value]);
 useEffect(()=>{if(!open)return;const element=dialog.current,returnTo=trigger.current;element?.showModal();search.current?.focus();return()=>{element?.close();returnTo?.focus()}},[open]);
 useEffect(()=>{
  if(!open)return;const controller=new AbortController();
  const timer=setTimeout(()=>{setLoading(true);setError("");const params=new URLSearchParams({limit:"30"});if(query.trim())params.set("q",query.trim());if(cursor)params.set("cursor",cursor);
   const path=query.trim()?`/search?${params}`:parent?`/${parent}/children?${params}`:`/regions?${params}`;
   void locationRequest<LocationPage>(path,controller.signal).then(result=>{if(!controller.signal.aborted)setData(result)}).catch(cause=>{if(!controller.signal.aborted){setData(null);setError(cause instanceof Error?cause.message:"Location search failed.")}}).finally(()=>{if(!controller.signal.aborted)setLoading(false)});
  },250);return()=>{clearTimeout(timer);controller.abort()};
 },[open,parent,query,cursor,attempt]);
 useEffect(()=>{
  if(!open||!parent)return;
  const controller=new AbortController();
  void locationRequest<GeographicLocation>(`/${encodeURIComponent(parent)}`,controller.signal).then(result=>{if(!controller.signal.aborted)setDraft(result)}).catch(cause=>{if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Selected location unavailable.")});
  return()=>controller.abort();
 },[open,parent,attempt]);
 function close(){setOpen(false)}
 function choose(item:GeographicLocation){setDraft(item);setParent(item.id);setQuery("");setCursor(null);setData(null)}
 return <div className="shared-location"><button ref={trigger} className="button button--secondary shared-location__trigger" type="button" disabled={disabled} aria-label={`${label}: ${selected?.name??(value?"Selected location":"All Pakistan")}`} aria-haspopup="dialog" onClick={()=>{setDraft(selected);setParent(value??null);setQuery("");setData(null);setCursor(null);setError("");setOpen(true)}}>{selected?.name??(value?"Review selected location":"All Pakistan")}<Icon name="chevron" size={16}/></button>
 {open&&<dialog ref={dialog} className="shared-location__dialog" onKeyDown={event=>{if(event.key==="Escape")event.stopPropagation()}} aria-labelledby={`${id}-title`} onCancel={event=>{event.preventDefault();close()}}><header><h2 id={`${id}-title`}>Choose a location</h2><button type="button" className="button button--secondary" aria-label="Close location selector" onClick={close}>Close</button></header><p>Choose any supported level. Areas are optional; administrative links do not confirm city-area membership.</p><label htmlFor={`${id}-search`}>Search locations</label><input ref={search} id={`${id}-search`} type="search" value={query} maxLength={100} onChange={event=>{setQuery(event.target.value);setCursor(null);setData(null)}} onKeyDown={event=>{if(event.key==="ArrowDown"){event.preventDefault();dialog.current?.querySelector<HTMLButtonElement>('.shared-location__options button')?.focus()}}}/>
 <nav className="shared-location__breadcrumb" aria-label="Geographic scope"><button type="button" onClick={()=>{setDraft(null);setParent(null);setQuery("");setCursor(null);setData(null)}}>All Pakistan</button>{draft?.breadcrumb.filter(x=>x.type!=="country").map(item=><button key={item.id} type="button" onClick={()=>{setDraft(null);setParent(item.id);setQuery("");setCursor(null);setData(null)}}>{item.name}</button>)}</nav>
 <p aria-live="polite">Selected: {draft?locationCaption(draft):"All Pakistan"}</p>
 {loading&&<p role="status">Loading locations…</p>}{error&&<div role="alert"><p>{error}</p><button type="button" className="button button--secondary" onClick={()=>setAttempt(n=>n+1)}>Retry locations</button></div>}
 <ul className="shared-location__options" aria-label="Location results">{!loading&&data?.items.map(item=><li key={item.id}><button type="button" onClick={()=>choose(item)}><strong>{item.name}</strong><small>{locationCaption(item)} · {item.type}{item.hasChildren?" · Browse children":""}</small></button></li>)}</ul>
 {!loading&&!error&&data&&!data.items.length&&<p>No supported child locations found. You can apply the selected scope or search another place.</p>}
 <div className="shared-location__pages">{cursor&&<button type="button" className="button button--secondary" onClick={()=>setCursor(null)}>First page</button>}{data?.nextCursor&&<button type="button" className="button button--secondary" onClick={()=>{setCursor(data.nextCursor);setData(null)}}>More locations</button>}</div>
 <small>{data?`${data.attribution} · ${data.datasetVersion}`:"Source: GeoNames CC BY 4.0"}. Coverage is not exhaustive or officially verified.</small><footer><button type="button" className="button button--secondary" onClick={()=>{onApply(null);close()}}>Clear</button><button type="button" className="button button--primary" disabled={Boolean(error)||Boolean(parent&&draft?.id!==parent)} onClick={()=>{onApply(draft);close()}}>Apply location</button></footer></dialog>}
 </div>;
}
function UrlSelector({label}:{label?:string}){const pathname=usePathname(),router=useRouter(),params=useSearchParams();return <LocationSelector label={label} value={params.get("locationId")} onApply={value=>{const next=new URLSearchParams(params.toString());next.delete("location");next.delete("locality");next.delete("localityId");next.delete("page");if(value)next.set("locationId",value.id);else next.delete("locationId");const target=["/","/discover","/search","/marketplace","/new-products","/new-products/browse","/reuse","/reuse/browse","/tasks","/tasks/browse","/donations","/donations/needs","/donations/resources","/insights","/insights/reuse","/insights/donations","/insights/new-products","/insights/tasks"].includes(pathname)?pathname:"/discover";router.push(`${target}${next.size?`?${next}`:""}`)}}/>}
export function UrlLocationSelector({label}:{label?:string}){return <Suspense fallback={<span>Location</span>}><UrlSelector label={label}/></Suspense>}
