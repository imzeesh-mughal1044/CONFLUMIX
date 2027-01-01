"use client";
import {DetailEngagement} from "@/components/system/engagement-observer";
import {useEffect,useState} from "react";
import Link from "next/link";
import {publicTask,type PublicTask,publicTaskView} from "@/services/task-discovery";
import {PublicShell} from "@/components/public/public-shell";
import {TaskDetailPage} from "./task-detail-page";
export function TaskDetailRoute({identifier}:{identifier:string}) {
  const [record,setRecord]=useState<PublicTask|null>(null),[error,setError]=useState(""),[loading,setLoading]=useState(true),[retry,setRetry]=useState(0);
  useEffect(()=>{const controller=new AbortController();void publicTask(identifier,controller.signal).then(setRecord).catch((cause:unknown)=>{if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Task unavailable.");}).finally(()=>{if(!controller.signal.aborted)setLoading(false);});return()=>controller.abort();},[identifier,retry]);
  if(loading)return <PublicShell><div className="page-container task-detail-loading" role="status">Loading task…</div></PublicShell>;
  if(error||!record)return <PublicShell><div className="page-container task-detail-missing"><h1>Task unavailable</h1><p>{error||"This task is not available for public viewing."}</p><button type="button" onClick={()=>{setError("");setLoading(true);setRetry(value=>value+1);}}>Retry</button><Link href="/tasks/browse">Return to Browse Tasks</Link></div></PublicShell>;
  return <><DetailEngagement entityType="task" entityId={record.id}/><TaskDetailPage task={publicTaskView(record)} record={record}/></>;
}
