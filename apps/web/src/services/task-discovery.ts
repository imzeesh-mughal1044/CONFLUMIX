import { getAuthClient, authConfigured } from "@/lib/auth";
import {publicGeographicParams} from "./geographic-query";
import type { TaskDetail, TaskStatus } from "@/types/tasks";

export type Reference = { id: string; name: string; slug: string; parentId?: string | null };
export type DiscoveryReferences = { categories: Reference[]; skills: Reference[]; localities: Reference[] };
export type PublicTask = { id:string; slug:string; title:string; description:string; category:string|null; categoryId:string|null; categorySlug:string|null; parentCategory:string|null; skills:Reference[]; budget:number|null; budgetType:string; currency:string; deadline:string|null; status:string; acceptingProposals:boolean; deadlinePassed:boolean; owner:string|null; isOwner:boolean; arrangement:string; locality:string|null; localityId:string|null; publishedAt:string; createdAt:string; version:number; expectedDeliverable:string|null; expectedOutcome:string; requirements:string[]; submissionExpectation:string|null; duration:string|null; experienceLevel:string|null; compensationConditions:string; categoryFieldLabels?:Record<string,string>; categoryFields:Record<string,import("@/components/system/dynamic-attribute-fields").TypedValue>; proposalCount:number; canEdit:boolean; canClose:boolean };
export type DiscoveryPage = { items:PublicTask[]; total:number; page:number; pageSize:number; hasMore:boolean };
export type DiscoveryAnalytics = { sampleSize:number; budgets:{budgetType:string;currency:string;count:number;mean:number;median:number;minimum:number;maximum:number;range:number;q1:number;q3:number;histogram:{label:string;value:number}[]}[]; skills:{label:string;value:number}[]; categories:{label:string;value:number}[] };
const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"")??"";
async function read<T>(path:string, signal?:AbortSignal):Promise<T> {
  if(!base)throw new Error("Task discovery API is not configured.");
  const headers:Record<string,string>={Accept:"application/json"};
  if(authConfigured){const {data}=await getAuthClient().auth.getSession();if(data.session)headers.Authorization=`Bearer ${data.session.access_token}`;}
  const response=await fetch(base+path,{headers,signal,cache:"no-store"});
  const body=await response.json().catch(()=>null);
  if(!response.ok)throw new Error(body?.detail??body?.error??body?.title??"Task service unavailable. Please retry.");
  return body as T;
}
export const discoveryReferences=()=>read<DiscoveryReferences>("/api/tasks/discovery/references");
export const discoverTasks=(query:URLSearchParams,signal?:AbortSignal)=>read<DiscoveryPage>(`/api/tasks/discovery?${publicGeographicParams(query)}`,signal);
export const discoveryAnalytics=(query:URLSearchParams,signal?:AbortSignal)=>read<DiscoveryAnalytics>(`/api/tasks/discovery/analytics?${publicGeographicParams(query)}`,signal);
export const publicTask=(id:string,signal?:AbortSignal)=>read<PublicTask>(`/api/tasks/public/${encodeURIComponent(id)}`,signal);
export function publicTaskView(task:PublicTask):TaskDetail {
  const status=({published:"open",receiving_proposals:"open",under_review:"reviewing",solver_selected:"solver-selected",in_progress:"in-progress"} as Record<string,TaskStatus>)[task.status]??task.status as TaskStatus;
  return {id:task.id,slug:task.slug,title:task.title,description:task.description,category:task.category??"Not recorded",skills:task.skills.map(s=>s.name),budget:task.budget??NaN,budgetType:task.budgetType,currency:task.currency,deadline:task.deadline?.slice(0,10)??"",status:status==="open"&&!task.acceptingProposals?(task.deadlinePassed?"expired":"reviewing"):status,owner:task.owner??"Display name unavailable",arrangement:task.arrangement==="remote"?"Remote":task.arrangement==="local"?"Local":"Hybrid",locality:task.locality??"Not recorded",createdAt:task.publishedAt,expectedDeliverable:task.expectedDeliverable??task.expectedOutcome,requirements:task.requirements,submissionExpectation:task.submissionExpectation??"Not recorded"};
}
