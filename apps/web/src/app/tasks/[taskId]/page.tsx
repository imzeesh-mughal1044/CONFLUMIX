import type { Metadata } from "next";
import { TaskDetailRoute } from "@/components/tasks/task-detail-route";
export async function generateMetadata({params}:{params:Promise<{taskId:string}>}):Promise<Metadata>{
  const base=process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/,"");
  if(!base)return {title:"Task details"};
  try { const response=await fetch(`${base}/api/tasks/public/${encodeURIComponent((await params).taskId)}`,{cache:"no-store"});
    if(!response.ok)return {title:"Task unavailable"};const task=await response.json();return {title:typeof task.title==="string"?task.title:"Task details"};
  } catch {return {title:"Task details"};}
}
export default async function TaskPage({params}:{params:Promise<{taskId:string}>}){return <TaskDetailRoute identifier={(await params).taskId}/>} 
