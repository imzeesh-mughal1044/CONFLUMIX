import { forgeReferenceData } from "./forge-reference-data";
import type {TypedValue} from "@/components/system/dynamic-attribute-fields";
import type {CategoryAttribute} from "@/types/category-configuration";
import { getAuthClient } from "@/lib/auth";

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ?? "";

export type ForgeTaskWrite = {
  locationId?:string|null;
  clearLocation?:boolean;
  title: string;
  categoryId: string;
  skillIds: string[];
  customSkills?: string[];
  description: string;
  expectedDeliverable: string;
  requirements: string[];
  submissionExpectation: string;
  budgetType: "fixed" | "hourly";
  budgetAmount: number;
  currency: "PKR";
  deadline: string;
  duration: string;
  experienceLevel: "beginner" | "intermediate" | "expert";
  arrangement: "remote";
  publicationState: "draft" | "published";
  version?: number;
  categoryFields?: Record<string, TypedValue>;
  compensationConditions?: string;
};

export type PersistedForgeTask = ForgeTaskWrite & {
  id: string;
  slug: string;
  status: string;
  version: number;
  createdAt: string;
  updatedAt: string;
  categoryName: string;
  categorySlug: string;
  skills: { id: string; name: string; slug: string }[];
};

export type ForgeReferenceOption = {attributes?:CategoryAttribute[]; id: string; name: string; slug: string; groupName?: string | null; parentId?: string | null; sortOrder?: number };

export class TaskApiError extends Error {
  constructor(message: string, readonly status?: number, readonly fields?: Record<string, string[]>) {
    super(message);
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  if (!apiBaseUrl) throw new TaskApiError("Task persistence is not configured for this environment.");
  const { data, error } = await getAuthClient().auth.getSession();
  if (error || !data.session?.access_token) throw new TaskApiError("Your session ended. Please sign in again.", 401);
  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...init,
    headers: { Accept: "application/json", Authorization: `Bearer ${data.session.access_token}`, ...(init?.headers ?? {}) },
    cache: "no-store",
  });
  const body: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    const record = body && typeof body === "object" ? body as Record<string, unknown> : {};
    const errors = record.errors && typeof record.errors === "object" ? record.errors as Record<string, string[]> : undefined;
    const detail = typeof record.detail === "string" ? record.detail : typeof record.error === "string" ? record.error : typeof record.title === "string" ? record.title : response.status===404 ? "The requested record is unavailable or you do not have access." : response.status===403 ? "You are not authorized to perform this action." : "The task request could not be completed. Try again.";
    throw new TaskApiError(detail, response.status, errors);
  }
  return body as T;
}

export { request as taskRequest };

export function getForgeTaskCategories() { return forgeReferenceData<ForgeReferenceOption[]>("categories"); }
export function getForgeTaskSkillSupport() { return request<{customSkills:boolean}>("/api/tasks/skill-entry"); }
export function getForgeSkills() { return forgeReferenceData<ForgeReferenceOption[]>("skills"); }
export function createForgeTask(input: ForgeTaskWrite) {
  return request<PersistedForgeTask>("/api/tasks", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(input) });
}
export function getForgeTaskForEdit(taskId: string) { return request<PersistedForgeTask>(`/api/tasks/${encodeURIComponent(taskId)}/edit`); }
export function updateForgeTask(taskId: string, input: ForgeTaskWrite) {
  return request<PersistedForgeTask>(`/api/tasks/${encodeURIComponent(taskId)}`, { method: "PUT", headers: { "Content-Type": "application/json" }, body: JSON.stringify(input) });
}
export type TaskAttachment = { id: string; name: string; mimeType: string; byteSize: number };
export type PublisherTask = { id: string; title: string; status: string; version: number; publishedAt: string | null; deadline: string | null; createdAt: string; updatedAt: string; category: string | null; categorySlug: string | null; proposalCount: number; assignmentId: string | null; solverName: string | null; completedAt: string | null; canEdit: boolean; canClose: boolean };
export function getPublisherTasks() { return request<PublisherTask[]>("/api/tasks/mine"); }
export function closePublisherTask(task: Pick<PublisherTask,"id"|"version">) { return request<{id:string;status:string;version:number}>(`/api/tasks/${task.id}/close`, {method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({version:task.version})}); }
export type PublisherAnalytics = { cohortSize:number; metrics:Record<string,number|null>; statuses:{label:string;value:number}[]; proposalHistogram:{label:string;value:number}[]; durationHistogram:{label:string;value:number}[]; activity:{label:string;published:number;completed:number}[]; durationSampleSize:number };
export function getPublisherAnalytics() { return request<PublisherAnalytics>("/api/tasks/mine/analytics"); }
export type PersistedProposal = { id:string; taskId:string; status:"pending"|"pending_confirmation"|"accepted"|"rejected"|"withdrawn"|"completed"; approach:string; experience:string|null; completionDate:string|null; proposedCompensation:number|null; currency:string; submittedAt:string|null; withdrawnAt:string|null; createdAt:string; taskTitle:string; taskSlug:string; taskStatus:string; ownerName:string; solverName:string|null; assignmentId:string|null; assignmentStatus:string|null; pricingMode:"legacy"|"offered"|"range";offeredAmount:number|null;minimumAmount:number|null;preferredAmount:number|null;maximumAmount:number|null;pendingFinalPrice:number|null;confirmationId:string|null };
export type ProposalPage = { items:PersistedProposal[]; total:number; page:number; pageSize:number; statusSummary:Record<string,number> };
export type PersistedProposalInput = { approach:string; experience?:string; completionDate:string; proposedCompensation:number;pricingMode:"offered"|"range";minimumAmount?:number;preferredAmount?:number;maximumAmount?:number };
export function submitPersistedProposal(taskId:string,input:PersistedProposalInput){return request<PersistedProposal>(`/api/tasks/${encodeURIComponent(taskId)}/proposals`,{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(input)});}
export function getMyPersistedProposals(status?:string){return request<ProposalPage>(`/api/tasks/proposals${status&&status!=="all"?`?status=${encodeURIComponent(status)}`:""}`);}
export function withdrawPersistedProposal(id:string){return request<{id:string;status:string}>(`/api/tasks/proposals/${encodeURIComponent(id)}/withdraw`,{method:"PATCH"});}
export function getTaskProposals(taskId:string,status?:string){return request<ProposalPage>(`/api/tasks/${encodeURIComponent(taskId)}/proposals${status&&status!=="all"?`?status=${encodeURIComponent(status)}`:""}`);}
export function rejectTaskProposal(taskId:string,proposalId:string){return request<{id:string;status:string}>(`/api/tasks/${encodeURIComponent(taskId)}/proposals/${encodeURIComponent(proposalId)}/reject`,{method:"POST"});}
export function selectTaskProposal(taskId:string,proposalId:string,finalPrice?:number){return request<{id:string;status:string}>(`/api/tasks/${encodeURIComponent(taskId)}/proposals/${encodeURIComponent(proposalId)}/select`,{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({finalPrice})});}
export function listTaskAttachments(id: string) { return request<TaskAttachment[]>(`/api/tasks/${encodeURIComponent(id)}/attachments`); }
export function uploadTaskAttachment(id: string, file: File) {
  const body = new FormData(); body.append("file", file);
  return request<TaskAttachment>(`/api/tasks/${encodeURIComponent(id)}/attachments`, { method: "POST", body }).catch((error: unknown) => {
    if (error instanceof TaskApiError && error.status === 404) throw new TaskApiError("The task was saved, but its attachment endpoint is unavailable. Restart the API with the latest build, then retry this upload; the saved task will be reused.", 404);
    throw error;
  });
}
export async function removeTaskAttachment(id: string, attachmentId: string) {
  await request<unknown>(`/api/tasks/${encodeURIComponent(id)}/attachments/${encodeURIComponent(attachmentId)}`, { method: "DELETE" });
}
export async function downloadTaskAttachment(id: string, attachment: TaskAttachment) {
  const { data } = await getAuthClient().auth.getSession();
  if (!data.session) throw new TaskApiError("Sign in again.", 401);
  const response = await fetch(`${apiBaseUrl}/api/tasks/${encodeURIComponent(id)}/attachments/${encodeURIComponent(attachment.id)}`, { headers: { Authorization: `Bearer ${data.session.access_token}` }, cache: "no-store" });
  if (!response.ok) throw new TaskApiError("Attachment could not be downloaded.", response.status);
  const url = URL.createObjectURL(await response.blob()); const link = document.createElement("a"); link.href=url; link.download=attachment.name; link.click(); setTimeout(() => URL.revokeObjectURL(url),1000);
}

export function confirmProposalPrice(p:PersistedProposal,accept:boolean){return request<{status:string}>(`/api/tasks/${p.taskId}/proposals/${p.id}/confirm-price`,{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({confirmationId:p.confirmationId,accept})});}
