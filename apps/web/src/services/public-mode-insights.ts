import {publicGeographicParams} from "./geographic-query";
import {withRequestDeadline} from "@/lib/request-deadline";
export type PublicModeInsights={state:"ready"|"empty";metrics:Record<string,number|null>;charts:Record<string,{label:string;value:number}[]>;facets:{categories:{id:string;name:string}[];localities:string[]};asOf:string;definition:string;quality:Record<string,number>};
export async function getPublicModeInsights(mode:"reuse"|"donations",filters:Record<string,string>,signal?:AbortSignal):Promise<PublicModeInsights>{
 const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"");
 if(!base)throw new Error("Public Insights service is not configured.");
 const values={...filters};
 if(mode==="reuse"){
  values.condition=({New:"new","Like New":"like_new",Good:"good",Fair:"fair","Needs Repair":"needs_repair",Refurbished:"refurbished"} as Record<string,string>)[values.condition]??values.condition;
  values.status=values.status?.toLowerCase()??"";
 }
 const query=publicGeographicParams(new URLSearchParams(Object.entries(values).filter(([,value])=>value!=="")));
 return withRequestDeadline(async requestSignal=>{
  const response=await fetch(`${base}/api/insights/${mode}?${query}`,{signal:requestSignal,cache:"no-store",headers:{Accept:"application/json"}});
  if(!response.ok){const body=await response.json().catch(()=>({}));throw new Error(body.detail??body.error??body.title??"Public Insights are unavailable. Retry later.")}
  return response.json();
 },signal).catch(cause=>{if(cause instanceof Error&&cause.message.includes("HAVEN information took too long"))throw new Error("Insights data took too long to load. Please retry.");throw cause});
}
