"use client";
import {confirmAction} from "@/components/system/feedback-provider";
import {useCallback,useEffect,useState} from "react";
import {getExecutionFiles,uploadExecutionFile,removeExecutionFile,downloadExecutionFile,type ExecutionFile} from "@/services/task-execution-api";

export function TaskExecutionFiles({taskId,editable=false,submissionId,onSelection}:{taskId:string;editable?:boolean;submissionId?:string;onSelection?:(ids:string[])=>void}){
  const [files,setFiles]=useState<ExecutionFile[]>([]),[error,setError]=useState(""),[loading,setLoading]=useState(true),[busy,setBusy]=useState(false),[selected,setSelected]=useState<string[]>([]);
  const refresh=useCallback(async(signal?:AbortSignal)=>{setLoading(true);setError("");try{const result=await getExecutionFiles(taskId,signal);if(!signal?.aborted)setFiles(result);}catch(e){if(!signal?.aborted)setError(e instanceof Error?e.message:"Files could not be loaded.");}finally{if(!signal?.aborted)setLoading(false);}},[taskId]);
  useEffect(()=>{const controller=new AbortController();queueMicrotask(()=>{if(!controller.signal.aborted)void refresh(controller.signal);});return()=>controller.abort();},[refresh]);
  async function run(action:()=>Promise<unknown>,reload=true){setBusy(true);setError("");try{await action();if(reload)await refresh();}catch(e){setError(e instanceof Error?e.message:"File operation failed.");}finally{setBusy(false);}}
  return <section className="workroom-panel execution-files"><h2>{submissionId?"Deliverable files":"Task and workroom files"}</h2>
    {error&&<p className="field-error" role="alert">{error} <button type="button" onClick={()=>void refresh()}>Retry files</button></p>}
    {loading?<p role="status">Loading files…</p>:<ul>{files.filter(file=>!submissionId||file.submissionId===submissionId).map(file=><li key={file.id}>
      {onSelection&&file.canSubmit&&<label className="execution-files__selection"><input type="checkbox" disabled={busy} checked={selected.includes(file.id)} onChange={event=>{const value=event.target.checked?[...selected,file.id]:selected.filter(id=>id!==file.id);setSelected(value);onSelection(value);}}/> Include with deliverable </label>}
      <button type="button" disabled={busy} onClick={()=>void run(()=>downloadExecutionFile(taskId,file),false)}>Download {file.name}</button> <span>{Math.ceil(file.byteSize/1024)} KiB</span>
      {editable&&file.canRemove&&<button type="button" disabled={busy} onClick={async ()=>{if(await confirmAction(`Remove ${file.name} from the workroom?`))void run(async()=>{await removeExecutionFile(taskId,file.id);const ids=selected.filter(id=>id!==file.id);setSelected(ids);onSelection?.(ids);});}}>Remove</button>}
    </li>)}</ul>}
    {!loading&&!error&&!files.some(file=>!submissionId||file.submissionId===submissionId)&&<p>No files recorded.</p>}
    {busy&&<p role="status">Processing file request...</p>}
    {editable&&<label className="execution-files__upload">Upload a private file (PNG, JPEG, WebP or PDF, up to 5 MiB)<input type="file" accept="image/png,image/jpeg,image/webp,application/pdf" disabled={busy} onChange={event=>{const file=event.target.files?.[0];event.target.value="";if(file)void run(()=>uploadExecutionFile(taskId,file));}}/></label>}
  </section>;
}
