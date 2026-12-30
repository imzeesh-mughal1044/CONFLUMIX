import {withRequestDeadline} from "@/lib/request-deadline";
import { getAuthClient } from "@/lib/auth";
import { accountMetadataRead, invalidateAccountMetadata } from "@/lib/account-metadata-reads";

export type HavenProfile = {
  locationId?:string|null;clearLocation?:boolean;
  name:string; organizationType:string; mission:string; description:string; establishmentYear:number|null;
  registrationNumber:string; email:string; phone:string; whatsapp:string; address:string; city:string;
  operationalArea:string; representative:string; designation:string; website:string; socialLinks:string[];
  beneficiaryGroups:string[]; previousActivities:string;
};
export type HavenDocument={id:string;kind:string;name:string;mimeType:string;byteSize:number};
export type HavenOrganization={id:string;profile:HavenProfile;version:number;completedAt:string|null;verificationStatus:string;documents:HavenDocument[]};
export type HavenOrganizationState={organization:HavenOrganization|null;eligible?:boolean;completeness?:{completed:number;total:number;missing:string[]};defaults?:{email:string;representative:string;phone?:string;city?:string}};
export type HavenDashboard={needSummary?:import("./haven-needs").NeedSummary;state:"empty"|"ready";resourceCount:number;availableResourceCount:number;activeNeedCount:number;unmatchedNeedCount:number;pendingClaimCount:number;completedHandoverCount:number;eligibleHandoverCount:number;completionRate:number|null;durationSampleCount:number;meanFulfilmentHours:number|null;medianFulfilmentHours:number|null;activity:{week:string;event:string;count:number}[];handoverStatuses:{label:string;value:number}[];contributionCategories:{label:string;value:number}[];mostFrequentCategories:string[];allocationGroups:{category:string;categoryName:string;unit:string;available:number;reserved:number;handedOver:number;allocationPercentage:number|null}[];estimatedContributionValue:null;quality:Record<string,number>;definitions:Record<string,string>};
export class HavenApiError extends Error {
  constructor(message:string,readonly status?:number,readonly fields?:Record<string,string[]>){super(message);}
}
async function response(path:string,init?:RequestInit){return withRequestDeadline(async requestSignal=>{
  const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"");
  if(!base)throw new HavenApiError("Organization persistence is not configured.");
  const {data,error}=await getAuthClient().auth.getSession();
  if(error||!data.session?.access_token)throw new HavenApiError("Sign in to manage your organization.",401);
  const r=await fetch(`${base}/api/haven/organization${path}`,{...init,signal:requestSignal,headers:{Authorization:`Bearer ${data.session.access_token}`,...init?.headers},cache:"no-store"});
  if(!r.ok){const body=await r.json().catch(()=>({}));throw new HavenApiError(body.detail??body.error??body.title??"Organization request failed. Please retry.",r.status,body.errors);}
  if(init?.method && !["GET","HEAD"].includes(init.method.toUpperCase()))invalidateAccountMetadata();
  return r;
},init?.signal??undefined,!init?.method||["GET","HEAD"].includes(init.method.toUpperCase())?25000:0);}

export async function getHavenOrganization(signal?:AbortSignal):Promise<HavenOrganizationState>{
  return withRequestDeadline(async requestSignal=>{
  const {data,error}=await getAuthClient().auth.getSession();
  if(error||!data.session)throw new HavenApiError("Sign in to manage your organization.",401);
  return accountMetadataRead("/api/haven/organization/me",data.session.user.id,async sharedSignal=>(await response("/me",{signal:sharedSignal})).json(),requestSignal);
  },signal,25000);
}
export async function saveHavenOrganization(profile:HavenProfile,version:number,complete:boolean){const result=await (await response("/me",{method:"PUT",headers:{"Content-Type":"application/json"},body:JSON.stringify({profile,version,complete})})).json() as {id:string;version:number;complete:boolean};if(typeof window!=="undefined")window.dispatchEvent(new Event(havenProfileChanged));return result;}
export async function uploadHavenDocument(kind:string,file:File){const body=new FormData();body.append("file",file);return (await response(`/documents/${kind}`,{method:"POST",body})).json() as Promise<HavenDocument>;}
export async function deleteHavenDocument(id:string){await response(`/documents/${encodeURIComponent(id)}`,{method:"DELETE"});}
export async function downloadHavenDocument(document:HavenDocument){
  const blob=await (await response(`/documents/${encodeURIComponent(document.id)}`)).blob();
  const url=URL.createObjectURL(blob),link=window.document.createElement("a");link.href=url;link.download=document.name;link.click();setTimeout(()=>URL.revokeObjectURL(url),1000);
}
export async function getHavenDashboard(signal?:AbortSignal):Promise<HavenDashboard>{return withRequestDeadline(async requestSignal=>(await response("/analytics",{signal:requestSignal})).json(),signal);}
export const havenProfileChanged="conflumix-haven-profile-changed";
export const emptyHavenProfile:HavenProfile={name:"",organizationType:"",mission:"",description:"",establishmentYear:null,registrationNumber:"",email:"",phone:"",whatsapp:"",address:"",city:"",operationalArea:"",representative:"",designation:"",website:"",socialLinks:[],beneficiaryGroups:[],previousActivities:""};
