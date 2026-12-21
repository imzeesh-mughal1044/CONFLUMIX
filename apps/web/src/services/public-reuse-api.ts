import { getAuthClient } from "@/lib/auth";
import {publicGeographicParams} from "./geographic-query";
import type { ReuseListing, ReuseQuery } from "@/types/reuse";

const base = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";
type Row = {description?:string;quantity?:number;storeId?:string|null;sellerUserId?:string|null;sellerPhotoUrl?:string|null; id:string;title:string;askingPrice:number;condition:string;classification:string;
  status?:string;availability:string;negotiable?:boolean;createdAt:string;category:string;locality:string;
  sellerName:string;sellerType:string;sellerPathway?:"professional"|"personal";imageUrl:string|null;previousAskingPrice?:number|null };
export type ReuseDiscoveryPage = {items:Row[];total:number;page:number;pageSize:number;
  analysis:{status:string;count?:number;validPriceCount?:number;meanAskingPrice?:number|null;medianAskingPrice?:number|null;currency?:string}};
export type ReuseCategory = {name:string;count:number};
export type ReuseAttributeFacet = {id:string;label:string;type:string;value:string;displayValue?:string;numericType?:string|null;units?:string[]|null};
export type SavedReuseListing = {id:string;savedAt:string;title:string;askingPrice:number;
  status:string;availability:string;category:string;imageUrl:string|null;sellerPathway?:"professional"|"personal"};

async function read<T>(path:string):Promise<T>{
  if(!base)throw new Error("RELAY catalogue is not configured.");
  const response=await fetch(`${base}${path}`,{cache:"no-store",headers:{Accept:"application/json"}});
  if(!response.ok)throw new Error("RELAY catalogue is temporarily unavailable.");
  return await response.json() as T;
}
export function toReuseListing(row:Row):ReuseListing{
  const image=row.imageUrl?`${base}${row.imageUrl}`:undefined;
  const condition=({new:"New",like_new:"Like New",good:"Good",fair:"Fair",needs_repair:"Needs Repair",refurbished:"Refurbished"} as Record<string,ReuseListing["condition"]>)[row.condition]??"Good";
  const classification=({pre_owned:"Pre-owned",refurbished:"Refurbished",surplus:"Surplus"} as Record<string,ReuseListing["classification"]>)[row.classification]??"Pre-owned";
  const sellerType=({individual:"Individual",local_business:"Local Business",refurbishment_shop:"Refurbishment Shop",secondary_dealer:"Secondary Dealer",lot_importer:"Secondary Dealer",used_vehicle_property_dealer:"Secondary Dealer"} as Record<string,ReuseListing["sellerType"]>)[row.sellerType]??"Individual";
  const availability=({available:"Available",temporarily_unavailable:"Temporarily unavailable",unavailable:"Unavailable"} as Record<string,ReuseListing["availability"]>)[row.availability]??"Unavailable";
  return {id:row.id,title:row.title,description:row.description??"",quantity:row.quantity,storeId:row.storeId??undefined,sellerUserId:row.sellerUserId??undefined,sellerPhotoUrl:row.sellerPhotoUrl?`${base}${row.sellerPhotoUrl}`:undefined,askingPrice:Number(row.askingPrice),
    previousAskingPrice:row.previousAskingPrice?Number(row.previousAskingPrice):undefined,
    condition,classification,availability,status:({reserved:"Reserved",sold:"Sold"} as Record<string,ReuseListing["status"]>)[row.status??""]??"Active",category:row.category,locality:row.locality as ReuseListing["locality"],
    sellerName:row.sellerName,sellerType,sellerPathway:row.sellerPathway,sellerVerification:"Unverified",image,
    media:image?[{id:row.id,src:image,alt:row.title,type:"image"}]:[],negotiable:row.negotiable??false,
    attributes:[],handoverMethods:[],repairHistory:[],priceHistory:[],createdAt:row.createdAt,demo:false};
}
const encode=(query:Record<string,string|number|undefined>)=>{const params=new URLSearchParams();
  Object.entries(query).forEach(([key,value])=>{if(value!==undefined&&value!=="")params.set(key,String(value))});return params.toString()};
export async function discoverReuse(query:ReuseQuery & {locationId?:string;page?:number;pageSize?:number;attribute?:string;attributeId?:string;attributeValue?:string;brand?:string;model?:string;negotiable?:string;reduced?:string;pathway?:"professional"|"personal";region?:string;city?:string}):Promise<ReuseDiscoveryPage>{
  const condition=({New:"new","Like New":"like_new",Good:"good",Fair:"fair","Needs Repair":"needs_repair",Refurbished:"refurbished"} as Record<string,string>)[query.condition??""];
  const classification=({"Pre-owned":"pre_owned",Refurbished:"refurbished",Surplus:"surplus"} as Record<string,string>)[query.classification??""];
  const sellerType=({Individual:"individual","Local Business":"local_business","Refurbishment Shop":"refurbishment_shop","Secondary Dealer":"secondary_dealer"} as Record<string,string>)[query.sellerType??""];
  const availability=({Available:"available","Temporarily unavailable":"temporarily_unavailable",Unavailable:"unavailable"} as Record<string,string>)[query.availability??""];
  const params=publicGeographicParams(new URLSearchParams(encode({...query,condition,classification,sellerType,availability})));
  return read<ReuseDiscoveryPage>(`/api/reuse/discovery?${params}`);
}
export const listReuseCategories=(pathway?:"professional"|"personal")=>read<ReuseCategory[]>(`/api/reuse/discovery/categories?${publicGeographicParams(new URLSearchParams(pathway?{pathway}:{}))}`);
export const listReuseAttributeFacets=(category:string,pathway?:"professional"|"personal")=>read<ReuseAttributeFacet[]>(`/api/reuse/discovery/attributes?${publicGeographicParams(new URLSearchParams({category,...(pathway?{pathway}:{})}))}`);
export const getRelatedPublicReuse=async(id:string)=>{
  const data=await read<{items:Row[]}>(`/api/reuse/listings/${encodeURIComponent(id)}/related`);
  return data.items.map(toReuseListing);
};
export async function getPublicReuseDetail(id:string):Promise<ReuseListing|null>{
  if(!/^[0-9a-f]{8}-[0-9a-f-]{27,36}$/i.test(id))return null;
  const response=await fetch(`${base}/api/reuse/listings/${encodeURIComponent(id)}`,{cache:"no-store"});
  if(response.status===404)return null;
  if(!response.ok)throw new Error("The RELAY listing could not be loaded.");
  type Detail=Row&{description:string;brand:string|null;model:string|null;purchaseDate:string|null;
    usageDuration:string|null;reasonForSelling:string|null;warrantyStatus:string|null;
    accessories:string[];defects:string[];attributes:{label:string;value:string}[];
    sellerNotes:string|null;quantity:number;negotiable:boolean;handoverMethods:string[];
    paymentMethods:string[];commercialReady:boolean;sellerVerification:string;updatedAt:string;media:{id:string;url:string;mimeType:string}[];
    contact?:ReuseListing["contact"];communityRegion?:string|null;communityCity?:string|null;communityArea?:string|null;
    sellerPathway?:"professional"|"personal";sellerUserId?:string|null;sellerPhotoUrl?:string|null;
    repairs:{date:string;component:string;type:string;notes:string|null;partsWarranty:string|null}[];
    priceHistory:{id:string;askingPrice:number;changedAt:string}[]};
  const row=await response.json() as Detail;
  const media=row.media.map(entry=>({id:entry.id,src:`${base}${entry.url}`,alt:row.title,type:entry.mimeType==="video/mp4"?"video" as const:"image" as const}));
  const mapped=toReuseListing({...row,imageUrl:row.media[0]?.url??null});
  return {...mapped,description:row.description,media,image:media.find(entry=>entry.type==="image")?.src,sellerPathway:row.sellerPathway,sellerUserId:row.sellerUserId,sellerPhotoUrl:row.sellerPhotoUrl?`${base}${row.sellerPhotoUrl}`:undefined,contact:row.contact,communityRegion:row.communityRegion??undefined,communityCity:row.communityCity??undefined,communityArea:row.communityArea??undefined,
    sellerVerification:({basic_verified_citizen:"Basic Verified Citizen",local_business_verified:"Local Business Verified"} as Record<string,ReuseListing["sellerVerification"]>)[row.sellerVerification]??"Unverified",
    brand:row.brand??undefined,
    model:row.model??undefined,purchaseDate:row.purchaseDate??undefined,usageDuration:row.usageDuration??undefined,
    reasonForSelling:row.reasonForSelling??undefined,warrantyStatus:row.warrantyStatus??undefined,
    accessories:row.accessories,defects:row.defects,attributes:row.attributes,
    sellerNotes:row.sellerNotes??undefined,quantity:row.quantity,negotiable:row.negotiable,
    handoverMethods:row.handoverMethods,paymentMethods:row.paymentMethods.map(value=>value==="cod"?"Cash on Delivery" as const:value==="cash_handover"?"Cash at Handover" as const:"Safepay" as const),commercialReady:row.commercialReady,
    updatedAt:row.updatedAt,repairHistory:row.repairs.map((repair,index)=>({id:`${index}-${repair.date}`,
      date:repair.date,component:repair.component,type:repair.type==="authorized"?"Authorized" as const:
        repair.type==="third_party"?"Third-party" as const:"DIY" as const,notes:repair.notes??"",
      partsWarranty:repair.partsWarranty??undefined})),priceHistory:row.priceHistory};
}
async function authorized<T>(path:string,method="GET"):Promise<T>{
  const {data:{session}}=await getAuthClient().auth.getSession();
  if(!session)throw new Error("Sign in to manage saved listings.");
  const response=await fetch(`${base}${path}`,{method,headers:{Authorization:`Bearer ${session.access_token}`,Accept:"application/json"},cache:"no-store"});
  if(!response.ok)throw new Error("Saved RELAY listings are temporarily unavailable.");
  return response.status===204?undefined as T:await response.json() as T;
}
export const listSavedReuse=()=>authorized<{items:SavedReuseListing[]}>("/api/reuse/saved-listings");
export const savePublicReuse=(id:string)=>authorized<void>(`/api/reuse/saved-listings/${encodeURIComponent(id)}`,"PUT");
export const removePublicReuse=(id:string)=>authorized<void>(`/api/reuse/saved-listings/${encodeURIComponent(id)}`,"DELETE");

export async function reportCommunityListing(id:string,reason:"fraud"|"misleading"|"inappropriate"|"other",details:string):Promise<void>{
  const {data:{session}}=await getAuthClient().auth.getSession();
  if(!session)throw new Error("Sign in before reporting a community listing.");
  const response=await fetch(`${base}/api/reuse/listings/${encodeURIComponent(id)}/report`,{
    method:"POST",headers:{Authorization:`Bearer ${session.access_token}`,"Content-Type":"application/json"},
    body:JSON.stringify({reason,details:details.trim()}),cache:"no-store"});
  if(!response.ok){const body=await response.json().catch(()=>null) as {error?:string}|null;throw new Error(body?.error??"The report could not be submitted.")}
}
