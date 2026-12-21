export type GeographicLocation={id:string;name:string;type:string;featureCode:string;breadcrumb:{id:string;name:string;type:string}[];hasChildren:boolean;coverageStatus:string};
export type LocationPage={items:GeographicLocation[];nextCursor:string|null;datasetVersion:string;relationship:string;attribution:string};
const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??"";
export async function locationRequest<T>(path:string,signal?:AbortSignal):Promise<T>{
 if(!base)throw new Error("Location service is not configured.");
 const response=await fetch(`${base}/api/v1/locations${path}`,{cache:"no-store",signal:signal?AbortSignal.any([signal,AbortSignal.timeout(20000)]):AbortSignal.timeout(20000)});
 if(!response.ok){const error=await response.json().catch(()=>({}));throw new Error(error.detail??error.error??error.title??"Locations are unavailable. Please retry.")}
 return response.json();
}
export function locationCaption(value:GeographicLocation){return value.breadcrumb.map(x=>x.name).join(" / ")}
