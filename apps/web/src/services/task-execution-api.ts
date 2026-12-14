import { taskRequest } from "./task-api";
import { getAuthClient } from "@/lib/auth";
import { saveExecutionDownload } from "./execution-file-download";
import type { TaskDetail, TaskProposal, TaskWorkroom, WorkSubmission, TaskRevision, TaskActivity } from "@/types/tasks";

export const taskWorkroomEvent = "conflumix-task-workroom-persisted";
export type WorkroomContext = {
  task: TaskDetail;
  proposal: TaskProposal;
  authored: { selectedProposalId: string; capability?: string };
  room: TaskWorkroom;
  role: "owner" | "solver" | "unauthorized";
  version: number;
  assignmentId: string;
  assignmentStatus: string;
  agreedCompensation:number|null;
  hasEarlierActivity:boolean;
  reviews:{id:string;rating:number|null;comment:string|null;status:string;isOwn:boolean;authorName?:string;createdAt:string}[];
  receivedPendingFeedbackCount:number;
};
type Snapshot = {
  task: {
    id: string; slug: string; title: string; description: string; expectedDeliverable: string | null;
    requirements: string[]; submissionExpectation: string | null; budget: number | null;
    budgetType: string; currency: string; deadline: string | null; publishedAt: string | null;createdAt:string;updatedAt:string;
    status: string; version: number; ownerName: string; solverName: string;
    category:string|null; skills:string[]; arrangement:string; locality:string|null;
    assignment: { id: string; status: string; assignedAt: string; agreedCompensation: number | null };
    proposal: { id: string; approach: string; experience: string | null; completionDate: string | null;
      proposedCompensation: number | null; submittedAt: string|null;createdAt:string;updatedAt:string; status: TaskProposal["status"] };
  };
  role: "owner" | "solver";
  activityHasMore:boolean;
  reviews:WorkroomContext["reviews"];
  receivedPendingFeedbackCount?:number;
  submissions: (Omit<WorkSubmission,"status"|"completionNotes"> & {status:string;completionNotes:string|null})[];
  revisions: TaskRevision[];
  activity: (Omit<TaskActivity,"detail"|"type"> & {detail:string|null;type:string})[];
};

export async function getWorkroomContext(taskId: string): Promise<WorkroomContext> {
  const data = await taskRequest<Snapshot>(`/api/tasks/${encodeURIComponent(taskId)}/workroom`);
  const t = data.task;
  const status = t.status.replaceAll("_", "-") as TaskWorkroom["status"];
  if(typeof window!=="undefined")window.dispatchEvent(new CustomEvent("forge-workroom-role",{detail:data.role}));
  const submissions: WorkSubmission[] = data.submissions.map(s => ({ ...s, completionNotes:s.completionNotes ?? "", status:s.status.replaceAll("_","-") as WorkSubmission["status"] }));
  return {
    task: { id:t.id,slug:t.slug,title:t.title,description:t.description,expectedDeliverable:t.expectedDeliverable??"Not recorded",
      requirements:t.requirements??[],submissionExpectation:t.submissionExpectation??"Not recorded",budget:t.budget??NaN,
      budgetType:t.budgetType,currency:t.currency,deadline:t.deadline?.slice(0,10)??"",status,
      owner:t.ownerName,createdAt:t.createdAt,category:t.category??"Not recorded",skills:t.skills,
      arrangement:t.arrangement==="remote"?"Remote":t.arrangement==="local"?"Local":"Hybrid",locality:t.locality??"Not recorded" },
    proposal: { id:t.proposal.id,taskId:t.id,solverEmail:"",solverName:t.solverName,approach:t.proposal.approach,
      experience:t.proposal.experience??"",completionDate:t.proposal.completionDate??"",
      proposedCompensation:t.proposal.proposedCompensation??undefined,currency:"PKR",
      status:t.proposal.status,submittedAt:t.proposal.submittedAt??undefined,createdAt:t.proposal.createdAt,updatedAt:t.proposal.updatedAt,
      latestUpdate:t.proposal.status },
    authored:{selectedProposalId:t.proposal.id},role:data.role,version:t.version,assignmentId:t.assignment.id,assignmentStatus:t.assignment.status,agreedCompensation:t.assignment.agreedCompensation,reviews:data.reviews,receivedPendingFeedbackCount:data.receivedPendingFeedbackCount??0,hasEarlierActivity:data.activityHasMore,
    room:{taskId:t.id,status,submissions,revisions:data.revisions,
      activity:data.activity.map(a=>({...a,type:a.type.replaceAll("_","-") as TaskActivity["type"],detail:a.detail??a.type.replaceAll("_"," ")})),
      updatedAt:t.updatedAt},
  };
}

export function getEffectiveWorkroom(context: WorkroomContext) { return context.room; }
export async function loadEarlierActivity(context:WorkroomContext):Promise<WorkroomContext>{
  const first=context.room.activity[0];if(!first||!context.hasEarlierActivity)return context;
  const query=new URLSearchParams({before:first.occurredAt,beforeId:first.id});
  const page=await taskRequest<{items:Snapshot["activity"];hasMore:boolean}>(`/api/tasks/${encodeURIComponent(context.task.id)}/workroom/activity?${query}`);
  const items=page.items.map(a=>({...a,type:a.type.replaceAll("_","-") as TaskActivity["type"],detail:a.detail??a.type.replaceAll("_"," ")}));
  return {...context,hasEarlierActivity:page.hasMore,room:{...context.room,activity:[...items,...context.room.activity]}};
}
export { workroomPermissions } from "./task-workroom-permissions";
type ActionResult = {ok:true}|{ok:false;message:string};
export async function changeWorkroom(taskId:string,operation:string,version:number,fields:Record<string,unknown>={}):Promise<ActionResult> {
  try {
    await taskRequest(`/api/tasks/${encodeURIComponent(taskId)}/workroom/${operation}`,{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({version,...fields})});
    window.dispatchEvent(new Event(taskWorkroomEvent));
    return {ok:true};
  } catch(error) { return {ok:false,message:error instanceof Error?error.message:"The workroom action failed."}; }
}
export const acceptTaskSubmission=(task:string,submissionId:string,version:number,rating:number,message?:string)=>changeWorkroom(task,"complete",version,{submissionId,rating,message});
export const requestTaskRevision=(task:string,submissionId:string,message:string,version:number)=>changeWorkroom(task,"revision",version,{submissionId,message});
export const cancelTaskWork=(task:string,version:number,message:string)=>changeWorkroom(task,"cancel",version,{message});
export const submitTaskDeliverable=(task:string,input:Pick<WorkSubmission,"message"|"deliverableDescription"|"links"|"completionNotes"> & {attachmentIds?:string[]},version:number)=>changeWorkroom(task,"submit",version,input);

export type ExecutionFile={id:string;name:string;mimeType:string;byteSize:number;submissionId:string|null;canRemove:boolean;canSubmit:boolean};
const filePath=(task:string)=>`/api/tasks/${encodeURIComponent(task)}/workroom/attachments`;
export const getExecutionFiles=(task:string,signal?:AbortSignal)=>taskRequest<ExecutionFile[]>(filePath(task),{signal});
export function uploadExecutionFile(task:string,file:File){const body=new FormData();body.append("file",file);return taskRequest(filePath(task),{method:"POST",body});}
export const removeExecutionFile=(task:string,id:string)=>taskRequest(`${filePath(task)}/${encodeURIComponent(id)}`,{method:"DELETE"});
export async function downloadExecutionFile(task:string,file:ExecutionFile){
  const {data,error}=await getAuthClient().auth.getSession();if(error||!data.session)throw new Error("Sign in again to download this file.");
  const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"");if(!base)throw new Error("The task API is not configured.");
  const response=await fetch(`${base}${filePath(task)}/${encodeURIComponent(file.id)}`,{headers:{Authorization:`Bearer ${data.session.access_token}`},cache:"no-store"});
  await saveExecutionDownload(response,file.name);
}
