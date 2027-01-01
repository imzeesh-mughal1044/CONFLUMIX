import {announceAccountChange} from "./account-api";
import { taskRequest, type ForgeReferenceOption } from "./task-api";
import { getAuthClient } from "@/lib/auth";
export type ForgeRole = "publisher" | "solver";
export type ForgeRoleData = {location_id?:string|null; introduction:string|null;whatsapp:string|null;professional_email:string|null;secondary_mobile:string|null;secondary_whatsapp:string|null;experience:string|null;availability:string|null;category_ids:string[];skill_ids:string[];custom_categories:string[];custom_skills:string[];portfolio_links:string[];professional_links:string[] };
export type ForgeProfile = { accountId:string;email:string;fullName:string|null;phone:string|null;city:string|null;hasPhoto:boolean;roles:Partial<Record<ForgeRole,ForgeRoleData>> };
export const forgeProfileChanged = "conflumix-forge-profile-changed";
export const getForgeProfile = (signal?:AbortSignal) => taskRequest<ForgeProfile>("/api/tasks/profiles/me",{signal});
export const saveForgeProfile = async (role:ForgeRole,input:Record<string,unknown>) => {
  const result=await taskRequest<{complete:boolean}>(`/api/tasks/profiles/${role}`,{method:"PUT",headers:{"Content-Type":"application/json"},body:JSON.stringify(input)});
  if(typeof window!=="undefined")announceAccountChange();
  return result;
};
export const uploadForgePhoto = async (file:File) => {const body=new FormData();body.append("file",file);const result=await taskRequest<{hasPhoto:boolean}>("/api/tasks/profiles/photo",{method:"POST",body});announceAccountChange();return result;};
export async function forgePhotoUrl(id:string) {
  const {data}=await getAuthClient().auth.getSession();if(!data.session)throw new Error("Sign in to view this profile photograph.");
  const response=await fetch(`${process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??""}/api/tasks/profiles/${id}/photo`,{headers:{Authorization:`Bearer ${data.session.access_token}`},cache:"no-store"});
  if(!response.ok)throw new Error("Profile photograph unavailable.");return URL.createObjectURL(await response.blob());
}
export type SolverProfessional = {accountId:string;name:string;hasPhoto:boolean;introduction:string|null;categories:string[];skills:string[];customCategories:string[];customSkills:string[];experience:string|null;portfolioLinks:string[];professionalLinks:string[];availability:string|null;requiredSkillCount:number;matchedSkillCount:number;reviewCount?:number;ratingCount:number;averageRating:number|null;completedTaskCount:number;ratingDistribution:{label:string;value:number}[];publishedFeedback:{rating:number|null;comment:string|null;createdAt:string}[];completedHistory:{title:string;completedAt:string}[]};
export const getSolverProfessional=(proposalId:string)=>taskRequest<SolverProfessional>(`/api/tasks/profiles/solver/${proposalId}`);
export function forgeRoleComplete(p:ForgeProfile,role:ForgeRole){const r=p.roles[role];return !!(r&&p.hasPhoto&&p.fullName?.trim()&&p.phone?.trim()&&p.city?.trim()&&(role==="publisher"||(r.whatsapp?.trim()&&r.introduction?.trim()&&(r.category_ids.length+r.custom_categories.length)>0&&(r.skill_ids.length+r.custom_skills.length)>0)));}
export const referenceLabels=(ids:string[],options:ForgeReferenceOption[])=>options.filter(x=>ids.includes(x.id)).map(x=>x.name);
