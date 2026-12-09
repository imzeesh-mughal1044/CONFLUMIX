"use client";

import "./posted-tasks.css";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { SkeletonGrid } from "@/components/system/async-state";
import { getPublisherTasks, closePublisherTask, getPublisherAnalytics, type PublisherTask, type PublisherAnalytics } from "@/services/task-api";
import { TaskDashboardNav } from "./task-dashboard-nav";

const summaries = [
  ["draft", "Draft"], ["published", "Published"], ["receiving_proposals", "Receiving proposals"],
  ["under_review", "Under review"], ["in_progress", "In progress"], ["completed", "Completed"], ["closed", "Closed / expired"],
] as const;
function matches(task: PublisherTask, filter: string) {
  if (filter === "all") return true;
  if (filter === "in_progress") return ["solver_selected","in_progress","submitted","revision"].includes(task.status);
  if (filter === "closed") return ["closed","expired"].includes(task.status);
  return task.status === filter;
}
const dates = new Intl.DateTimeFormat("en-PK", {day:"numeric",month:"short",year:"numeric",timeZone:"UTC"});
function date(value: string | null) { return value ? dates.format(new Date(value)) : "Not recorded"; }
function label(value: string) { return value.replaceAll("_", " "); }

export function PostedTasksPage() {
  const [tasks,setTasks] = useState<PublisherTask[]>([]);
  const [ready,setReady] = useState(false);
  const [error,setError] = useState("");
  const [filter,setFilter] = useState("all");
  const [closing,setClosing] = useState<PublisherTask|null>(null);
  const [busy,setBusy] = useState(false);
  const [analytics,setAnalytics] = useState<PublisherAnalytics|null>(null);
  const [analyticsError,setAnalyticsError] = useState("");
  const dialog = useRef<HTMLDialogElement>(null);
  async function refresh() {
    setError(""); setReady(false);
    try { setTasks(await getPublisherTasks()); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Your tasks could not be loaded."); }
    finally { setReady(true); }
    setAnalyticsError("");
    try { setAnalytics(await getPublisherAnalytics()); }
    catch (cause) { setAnalytics(null); setAnalyticsError(cause instanceof Error ? cause.message : "Analytics unavailable."); }
  }
  useEffect(() => { queueMicrotask(() => { void refresh(); }); }, []);
  async function confirmClose() {
    if (!closing || busy) return;
    setBusy(true); setError("");
    try { await closePublisherTask(closing); dialog.current?.close(); setClosing(null); await refresh(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "Closure failed."); }
    finally { setBusy(false); }
  }
  function requestClose(task: PublisherTask) { setClosing(task); dialog.current?.showModal(); }
  const visible = tasks.filter((task) => matches(task,filter));
  function actions(task: PublisherTask) {
    return <div className="task-row-actions">
      <Link href={task.status === "draft" ? `/tasks/${task.id}/edit` : `/tasks/${task.id}`}>{task.status === "draft" ? "Open draft" : "View Task"}</Link>
      {task.canEdit && <Link href={`/tasks/${task.id}/edit`}>Edit</Link>}
      {!task.canEdit && <span title="Editing is unavailable in this lifecycle or after assignment.">Editing unavailable</span>}
      {task.proposalCount > 0 && <span title="Persistent proposal review is a future backend dependency.">Review proposals: pending integration</span>}
      {task.canClose && <button type="button" disabled={busy} onClick={() => requestClose(task)}>Close</button>}
      {task.assignmentId && <span title={`Workroom route: /dashboard/tasks/work/${task.id}. Persistent workroom is a future backend dependency.`}>Work progress: pending integration</span>}
    </div>;
  }
  return <PublicShell><div className="task-dashboard task-dashboard--posted"><div className="page-container">
    <TaskDashboardNav/>
    <header className="task-dashboard__header"><div><p className="section-kicker">Personal dashboard</p><h1>My Posted Tasks</h1><p>Your persisted tasks and recorded proposal activity.</p></div><Link className="button button--primary" href="/tasks/new">Post New Task</Link></header>
    {!ready ? <SkeletonGrid kind="task" count={4} label="Loading your posted tasks"/> : error ? <div role="alert"><p>{error}</p><button type="button" onClick={() => void refresh()}>Retry</button></div> : <>
      <section className="task-summary-strip" aria-label="Filter tasks by lifecycle">
        <button type="button" aria-pressed={filter==="all"} onClick={() => setFilter("all")}><span>All</span><strong>{tasks.length}</strong></button>
        {summaries.map(([key,name]) => <button type="button" key={key} className={filter===key?"is-active":""} aria-pressed={filter===key} onClick={() => setFilter(key)}><span>{name}</span><strong>{tasks.filter((task) => matches(task,key)).length}</strong></button>)}
      </section>
      {!visible.length ? <div className="task-dashboard-empty"><h2>{tasks.length ? "No tasks in this status" : "You haven’t posted any tasks yet."}</h2><Link href="/tasks/new">Post New Task</Link></div> :
      <div className="task-management-list" role="region" aria-label="Posted tasks" tabIndex={0}>
        <table><thead><tr>{["Task","Published","Deadline","Status","Proposals","Selected solver","Actions"].map((name) => <th key={name}>{name}</th>)}</tr></thead>
        <tbody>{visible.map((task) => <tr key={task.id}><th scope="row">{task.title}</th><td>{task.publishedAt?date(task.publishedAt):"Not published"}</td><td>{date(task.deadline)}</td><td><span className="task-management-status">{label(task.status)}</span></td><td>{task.proposalCount}</td><td>{task.assignmentId ? task.solverName ?? "Name unavailable" : "Not selected"}</td><td>{actions(task)}</td></tr>)}</tbody></table>
        <div className="task-management-cards">{visible.map((task) => <article key={task.id}><span className="task-management-status">{label(task.status)}</span><h2>{task.title}</h2><dl><dt>Published</dt><dd>{task.publishedAt?date(task.publishedAt):"Not published"}</dd><dt>Deadline</dt><dd>{date(task.deadline)}</dd><dt>Proposals</dt><dd>{task.proposalCount}</dd><dt>Selected solver</dt><dd>{task.assignmentId?task.solverName??"Name unavailable":"Not selected"}</dd></dl>{actions(task)}</article>)}</div>
      </div>}
    </>}
    <section aria-label="Publisher descriptive analytics"><h2>Recorded task activity</h2>
      <p>Published cohort: tasks with a recorded publication date, excluding drafts. All recorded dates; UTC weeks. Outcomes may still be in progress.</p>
      {analyticsError && <div role="alert"><p>{analyticsError} Operational task management remains available.</p><button type="button" onClick={() => void refresh()}>Retry analytics</button></div>}
      {!analytics && !analyticsError && <p role="status">Loading analytics…</p>}
      {analytics && <><p>{analytics.cohortSize} published tasks; {analytics.durationSampleSize} valid completed durations.</p><dl>{Object.entries(analytics.metrics).map(([key,value]) => <div key={key}><dt>{key.replace(/([A-Z])/g," $1")}{key.includes("Rate")?" (%)":""}</dt><dd>{value === null ? "No available records" : value.toLocaleString("en-PK",{maximumFractionDigits:2})}</dd></div>)}</dl></>}
      <Chart title="Task status distribution" x="Lifecycle status" y="Tasks" kind="donut" rows={analytics?.statuses??[]}/>
      <Chart title="Proposals per published task" x="Proposal-count interval" y="Tasks" rows={analytics?.proposalHistogram??[]}/>
      <Chart title="Task activity" x="UTC week" y="Tasks" kind="line" rows={(analytics?.activity??[]).map((row)=>({label:row.label,value:row.published,second:row.completed}))}/>
      <Chart title="Completion duration" x="Publication to completion (days)" y="Completed tasks" rows={analytics?.durationHistogram??[]}/>
    </section>
    <dialog ref={dialog} className="task-confirm-dialog" onClose={() => setClosing(null)}><h2>Close this task?</h2><p>New proposals stop. Existing records and attachments are retained. This cannot be reopened here.</p>{error&&<p role="alert">{error}</p>}<button type="button" disabled={busy} onClick={() => dialog.current?.close()}>Keep task open</button><button type="button" disabled={busy} onClick={() => void confirmClose()}>{busy?"Closing…":"Confirm closure"}</button></dialog>
  </div></div></PublicShell>;
}
function Chart({title,x,y,rows,kind="bar"}:{title:string;x:string;y:string;rows:{label:string;value:number;second?:number}[];kind?:"bar"|"line"|"donut"}) {
  const max=Math.max(1,...rows.flatMap((row)=>[row.value,row.second??0]));
  const total=rows.reduce((sum,row)=>sum+row.value,0);
  const colors=["#0B5D63","#FF6B2C","#526365","#718083","#08484D","#C87931","#6A8A89","#B0C7C7"];
  let offset=0;
  return <figure><figcaption>{title}</figcaption><svg viewBox="0 0 640 260" role="img" aria-label={title} style={{width:"100%",maxWidth:720}}>
    {[0,1,2,3,4].map((i)=><g key={i}><line x1="55" x2="610" y1={210-i*45} y2={210-i*45} stroke="#DDE4E5"/><text x="5" y={214-i*45} fontSize="10">{(max*i/4).toFixed(1)}</text></g>)}
    <text x="270" y="255" fontSize="12">{x}</text><text x="4" y="18" fontSize="12">{y}</text>
    {kind==="donut" && total>0 ? rows.map((row,i)=>{const fraction=row.value/total;const start=offset;offset+=fraction;return <circle key={row.label} cx="320" cy="120" r="70" fill="none" stroke={colors[i%colors.length]} strokeWidth="32" pathLength="100" strokeDasharray={`${fraction*100} ${100-fraction*100}`} strokeDashoffset={-start*100}><title>{row.label}: {row.value}</title></circle>}) :
    kind==="line" ? <>{[false,true].map((second)=><g key={String(second)}><polyline fill="none" stroke={second?"#FF6B2C":"#0B5D63"} strokeWidth="3" points={rows.map((row,i)=>`${70+i*520/Math.max(1,rows.length-1)},${210-(second?row.second??0:row.value)/max*180}`).join(" ")}/>{rows.map((row,i)=><circle key={row.label} cx={70+i*520/Math.max(1,rows.length-1)} cy={210-(second?row.second??0:row.value)/max*180} r="4" fill={second?"#FF6B2C":"#0B5D63"}/>)}</g>)}</> :
    rows.map((row,i)=><rect key={row.label} x={60+i*550/Math.max(1,rows.length)} y={210-row.value/max*180} width={Math.max(2,500/Math.max(1,rows.length))} height={row.value/max*180} fill="#0B5D63"><title>{row.label}: {row.value}</title></rect>)}
    {!rows.length&&<text x="160" y="125" fontSize="14">No chart data available</text>}
  </svg>{kind==="line"&&<p>Teal: published; orange: completed.</p>}
  <ul>{rows.map((row)=><li key={row.label}>{row.label}: {row.value}{row.second!==undefined?` published, ${row.second} completed`:""}</li>)}</ul></figure>;
}
