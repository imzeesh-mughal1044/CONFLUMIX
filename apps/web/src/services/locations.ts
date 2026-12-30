import {PublicLocationCache} from "@/lib/public-location-cache";
export type GeographicLocation={id:string;name:string;type:string;featureCode:string;breadcrumb:{id:string;name:string;type:string}[];hasChildren:boolean;coverageStatus:string};
export type LocationPage={items:GeographicLocation[];nextCursor:string|null;datasetVersion:string;relationship:string;attribution:string};
const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??"";
const publicLocations=new PublicLocationCache();
export async function locationRequest<T>(path:string,signal?:AbortSignal):Promise<T>{
 if(!base)throw new Error("Location service is not configured.");
 if(!/^\/(?:regions|search|[0-9a-f-]{36}(?:\/children)?)(?:\?|$)/i.test(path))throw new Error("Invalid location lookup.");
 const url=new URL(`${base}/api/v1/locations${path}`);url.searchParams.sort();
 return publicLocations.read(url.href,async()=>{
  const response=await fetch(url.href,{cache:"no-store",signal:AbortSignal.timeout(20000)});
  if(!response.ok){const error=await response.json().catch(()=>({}));throw new Error(error.detail??error.error??error.title??"Locations are unavailable. Please retry.")}
  return response.json() as Promise<T>;
 },signal);
}
export function locationCaption(value:GeographicLocation){return value.breadcrumb.map(x=>x.name).join(" / ")}
