"use client";

import "./posted-tasks.css";
import { ForgeCountChart as Chart } from "./forge-count-chart";
export { ForgeCountChart as Chart } from "./forge-count-chart";

import Link from "next/link";
import {useSearchParams,useRouter} from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { SkeletonGrid } from "@/components/system/async-state";
import { getPublisherTasks, closePublisherTask, getPublisherAnalytics, type PublisherTask, type PublisherAnalytics } from "@/services/task-api";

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
  const params=useSearchParams(),router=useRouter();
  const [tasks,setTasks] = useState<PublisherTask[]>([]);
  const [ready,setReady] = useState(false);
  const [error,setError] = useState("");
  const filter=params.get("view")==="active"?"in_progress":params.get("status")??"all";
  const setFilter=(value:string)=>router.replace(`/dashboard/tasks/posted${value==="all"?"":`?status=${encodeURIComponent(value)}`}`);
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
  const visible = tasks.filter((task) => matches(task,filter)&&(params.get("view")!=="proposals"||task.proposalCount>0));
  function actions(task: PublisherTask) {
    return <div className="task-row-actions">
      <Link href={task.status === "draft" ? `/tasks/${task.id}/edit` : `/tasks/${task.id}`}>{task.status === "draft" ? "Open draft" : "View Task"}</Link>
      {task.canEdit && <Link href={`/tasks/${task.id}/edit`}>Edit</Link>}
      {!task.canEdit && <span title="Editing is unavailable in this lifecycle or after assignment.">Editing unavailable</span>}
      {task.proposalCount > 0 && <Link href={`/dashboard/tasks/posted/${task.id}/proposals`}>Review proposals ({task.proposalCount})</Link>}
      {task.canClose && <button type="button" disabled={busy} onClick={() => requestClose(task)}>Close</button>}
      {task.assignmentId && <Link href={`/dashboard/tasks/work/${task.id}`}>View workroom</Link>}
    </div>;
  }
  return <PublicShell><div className="task-dashboard task-dashboard--posted"><div className="page-container">
    <header className="task-dashboard__header"><div><p className="section-kicker">Publisher Studio</p><h1>Manage Tasks</h1><p>Your persisted tasks and recorded proposal activity.</p></div><Link className="button button--primary" href="/tasks/new">Post New Task</Link></header>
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
    <section id="publisher-analytics" aria-label="Publisher descriptive analytics"><h2>Recorded task activity</h2>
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
