import {havenScoped,type HavenWorkspace} from "./haven-workspace";
import {getAuthClient} from "@/lib/auth";
import {HavenApiError} from "./haven-organization";

export type PhysicalInput={direction:"resource_claim"|"donor_offer";needId:string;sourceMode:"haven"|"trove"|"reuse";sourceId:string;quantity:number;intendedUse:string;message?:string;instructions?:string;variantId?:string;clientRequestId?:string;consentDigest?:string};
export type PhysicalPreview={summary:{title:string;needTitle:string;recipientOrganization:string;quantity:number;unit:string;sourceAvailable:number;unallocatedRequirement:number;terms:string;intendedUse:string};consentDigest:string};
export type HavenClaim={id:string;direction:string;needId:string;resourceId:string|null;sourceMode:string;sourceId:string;sourceOwnerId:string;recipientId:string;createdBy:string;requestedQuantity:number;approvedQuantity:number|null;unit:string;category:string;intendedUse:string;message:string;instructions:string;status:string;reviewOutcome:string|null;decisionReason:string|null;version:number;createdAt:string;decidedAt:string|null;summary:PhysicalPreview["summary"]|null};
export type ClaimList={actorId:string;items:HavenClaim[]};
export async function contributionRequest<T>(path:string,body?:unknown,method?:"POST"):Promise<T>{
 const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"");if(!base)throw new HavenApiError("HAVEN contributions are not configured.");
 const {data}=await getAuthClient().auth.getSession();if(!data.session)throw new HavenApiError("Sign in to view your contribution activity.",401);
 const response=await fetch(`${base}/api/haven/contributions${path}`,{method:method??(body===undefined?"GET":"POST"),headers:{Authorization:`Bearer ${data.session.access_token}`,...(body===undefined?{}:{"Content-Type":"application/json"})},body:body===undefined?undefined:JSON.stringify(body),cache:"no-store"});
 if(!response.ok){const error=await response.json().catch(()=>({}));throw new HavenApiError(error.detail??error.error??error.title??"Contribution request failed.",response.status);}
 return response.json();
}
export const previewPhysical=(input:PhysicalInput)=>contributionRequest<PhysicalPreview>("/physical/preview",input);
export const confirmPhysical=(input:PhysicalInput)=>contributionRequest<{id:string;status:string}>("/physical",input);
export const listClaims=(workspace?:HavenWorkspace)=>contributionRequest<ClaimList>(workspace?havenScoped("/claims",workspace):"/claims");
export const decideClaim=(id:string,operation:string,version:number,quantity?:number,reason?:string)=>contributionRequest(`/claims/${encodeURIComponent(id)}/${operation}`,{version,quantity,reason});
