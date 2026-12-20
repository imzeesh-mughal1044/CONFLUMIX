import type { DiscoveryQuery, DiscoveryResult, MarketplaceListing } from "@/types/marketplace";

type PublicCard={distanceKm?:number|null;sellerLogo:string|null;hasVariants:boolean;variantPriceFrom:number|null;publisher:string|null;deadline:string|null;id:string;mode:MarketplaceListing["mode"];title:string;description:string;category:string;locality:string;createdAt:string;status:string;visual:string;href:string;image:string|null;seller:string|null;sellerHref:string|null;quantity:number|null;condition:string|null;price:number|null;budget:number|null;skill:string;workStyle:string;organization:string|null;unit:string;received:number|null;required:number|null;urgency:number;ratingCount:number|null;ratingAverage:number|null};
const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??"";
export async function discoverMarketplace(query:DiscoveryQuery={},signal?:AbortSignal):Promise<DiscoveryResult>{
 if(!base)throw new Error("Marketplace discovery is not configured.");
 const params=new URLSearchParams();
 for(const [key,value] of Object.entries({q:query.query,mode:query.mode,locality:query.locality,locationId:query.locationId,category:query.category,status:query.status,condition:query.condition,kind:query.donationKind,sort:query.sort,page:query.page??1,pageSize:query.limit??24,min:query.min,max:query.max}))if(value!==undefined&&value!=="")params.set(key,String(value));
 const response=await fetch(`${base}/api/discovery?${params}`,{cache:"no-store",signal:signal?AbortSignal.any([signal,AbortSignal.timeout(30000)]):AbortSignal.timeout(30000)});
 if(!response.ok){const error=await response.json().catch(()=>({}));throw new Error(error.detail??error.title??"Marketplace discovery is unavailable. Please retry.");}
 const result=await response.json() as Omit<DiscoveryResult,"items">&{items:PublicCard[]};
 return {...result,items:result.items.map(row=>({...row,image:row.image?`${base}${row.image}`:null,sellerLogo:row.sellerLogo?`${base}${row.sellerLogo}`:null,availableQuantity:row.quantity,quantity:row.mode==="donations"?`${row.quantity??0} ${row.unit} remaining of ${row.required??0}`:undefined,kind:row.mode==="donations"?"need":undefined,stock:row.quantity==null?"Quantity unavailable":`${row.quantity} available`,seller:row.seller??"Public name unavailable",organization:row.organization??"Organization name unavailable",price:row.price,budget:row.budget})) as MarketplaceListing[]};
}

export type DiscoveryReferences={localities:{id:string;name:string;slug:string;city:string}[]};
export async function getDiscoveryReferences(signal?:AbortSignal):Promise<DiscoveryReferences>{
 if(!base)throw new Error("Discovery references are not configured.");
 const response=await fetch(`${base}/api/discovery/references`,{cache:"no-store",signal:signal?AbortSignal.any([signal,AbortSignal.timeout(30000)]):AbortSignal.timeout(30000)});
 if(!response.ok)throw new Error("Discovery locations are unavailable. Please retry.");
 return response.json();
}
