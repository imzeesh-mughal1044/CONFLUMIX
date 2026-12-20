"use client";
import {attributeCaption} from "@/services/attribute-contract";
import {confirmAction} from "@/components/system/feedback-provider";
import { forgeMoney as money } from "@/lib/forge-pricing";
import "./task-discovery.css";
import Link from "next/link";
import { useEffect, useState } from "react";
import { readAuthSession, type AuthSession } from "@/lib/auth";
import type { TaskDetail } from "@/types/tasks";
import { PublicShell } from "@/components/public/public-shell";
import type { PublicTask } from "@/services/task-discovery";
import { closePublisherTask } from "@/services/task-api";
import { taskAuthoringCategories } from "@/data/task-authoring";


const labels = {
  open: "Open for proposals",
  reviewing: "Under review",
  "solver-selected": "Solver selected",
  "in-progress": "In progress",
  submitted: "Submitted for review",
  revision: "Revision requested",
  completed: "Completed",
  cancelled: "Cancelled",
  closed: "Closed",
  expired: "Expired",
} as const;
export function TaskDetailPage({ task, record }: { task: TaskDetail; record?: PublicTask }) {
  const [closing,setClosing]=useState(false),[closeError,setCloseError]=useState("");
  const [session, setSession] = useState<AuthSession | null>(null);
  useEffect(() => {
    void readAuthSession().then(setSession);
  }, []);
  const owner = record?.isOwner ?? false;
  const eligible = Boolean(record?.acceptingProposals) && !owner;
  const proposalCount = record?.proposalCount ?? 0;
  const browseHref = "/tasks/browse";
  return (
    <PublicShell>
      <div className="task-detail">
        <div className="page-container">
          <nav className="task-detail__breadcrumb" aria-label="Breadcrumb">
            <Link href="/marketplace">Marketplace</Link>
            <span>/</span>
            <Link href="/tasks">Tasks</Link>
            <span>/</span>
            <Link href={browseHref}>Browse Tasks</Link>
            <span>/</span>
            <span aria-current="page">{task.title}</span>
          </nav>
          <header className="task-detail__header">
            <div className="task-detail__labels">
              <span>{task.category}</span>
              <strong className={`task-status task-status--${task.status}`}>
                {labels[task.status]}
              </strong>
            </div>
            <h1>{task.title}</h1>
            <p>
              Posted by <strong>{task.owner}</strong> on{" "}
              <time dateTime={task.createdAt}>
                {new Intl.DateTimeFormat("en-PK", {
                  day: "numeric",
                  month: "long",
                  year: "numeric",
                }).format(new Date(task.createdAt))}
              </time>
            </p>
            <div className="task-skills">
              {task.skills.map((skill) => (
                <span key={skill}>{skill}</span>
              ))}
            </div>
          </header>
          <div className="task-detail__layout">
            <main className="task-detail__main">
              <section>
                <p className="section-kicker">Task overview</p>
                <h2>The problem to solve</h2>
                <p className="task-detail__lead">{task.description}</p>
              </section>
              <section>
                <p className="section-kicker">Scope and expectations</p>
                <h2>What successful completion looks like</h2>
                <h3>Expected deliverable</h3>
                <p>{task.expectedDeliverable}</p>
                <h3>Relevant requirements</h3>
                <ul>
                  {task.requirements.map((value) => (
                    <li key={value}>{value}</li>
                  ))}
                </ul>
                <h3>Submission expectations</h3>
                <p>{task.submissionExpectation}</p>
                {record?.duration&&<><h3>Estimated duration</h3><p>{record.duration}</p></>}
                {record?.compensationConditions&&<><h3>Compensation conditions</h3><p>{record.compensationConditions}</p></>}
                {record&&Object.keys(record.categoryFields).length>0&&<><h3>Category-specific details</h3><dl>{Object.entries(record.categoryFields).map(([key,value])=><div key={key}><dt>{taskAuthoringCategories.find(category=>category.id===record.categorySlug)?.fields.find(field=>field.id===key)?.label??record.categoryFieldLabels?.[key]??"Additional specification"}</dt><dd>{attributeCaption(value)}</dd></div>)}</dl></>}
                <p className="task-detail__boundary">
                  This page communicates the brief only. Deliverable submission
                  becomes available in the later task-work workflow.
                </p>
              </section>
              <section className="task-owner">
                <p className="section-kicker">Task owner</p>
                <div className="task-owner__identity">
                  <span aria-hidden="true">
                    {task.owner
                      .split(" ")
                      .map((value) => value[0])
                      .join("")
                      .slice(0, 2)}
                  </span>
                  <div>
                    <h2>{task.owner}</h2>
                    <p>Task locality: {task.locality}</p>
                  </div>
                </div>
                <p>
                  No recorded reviews or verification information are supplied with this task brief.
                </p>
              </section>
            </main>
            <aside className="task-detail__side">
              <section className="task-brief-facts">
                <h2>Opportunity brief</h2>
                <dl>
                  <div>
                    <dt>Compensation</dt>
                    <dd>{Number.isFinite(task.budget)?money.format(task.budget):"Not specified"}{record?` · ${record.budgetType}`:""}</dd>
                  </div>
                  <div>
                    <dt>Deadline</dt>
                    <dd>
                      <time dateTime={task.deadline}>
                        {task.deadline ? new Intl.DateTimeFormat("en-PK", {
                          day: "numeric",
                          month: "long",
                          year: "numeric",
                        }).format(new Date(`${task.deadline}T00:00:00`)) : "Not recorded"}
                      </time>
                    </dd>
                  </div>
                  <div>
                    <dt>Work arrangement</dt>
                    <dd>{task.arrangement}</dd>
                  </div>
                  <div>
                    <dt>Task locality</dt>
                    <dd>{task.locality}</dd>
                  </div>
                </dl>
                <p>
                  Locality is recorded task context. No distance is inferred.
                </p>
              </section>
              <section className="task-proposal">
                <p className="section-kicker">Proposals</p>
                <h2>
                  {eligible
                    ? "Ready to propose a solution?"
                    : owner
                      ? "You own this task"
                      : task.status === "reviewing"
                        ? "Proposals are under review"
                        : "Proposals are unavailable"}
                </h2>
                <p>
                  {eligible
                    ? "Review the brief, then continue to the protected proposal workflow."
                    : owner
                      ? "Manage your task using the permitted publisher actions."
                      : task.status === "expired"
                        ? "The deadline has passed, so this task no longer accepts proposals."
                        : task.status === "closed"
                          ? "This task is closed and does not accept proposals."
                          : "A solver has already been selected or work is underway."}
                </p>
                {eligible && (
                  <Link
                    className="button button--accent"
                    href={
                      session
                        ? `/tasks/${task.slug}/propose`
                        : `/auth/required?next=${encodeURIComponent(`/tasks/${task.slug}/propose`)}`
                    }
                  >
                    Submit Proposal
                  </Link>
                )}
                {owner && (
                  <>
                    {record?.canEdit&&<Link
                      className="button button--primary"
                      href={`/tasks/${task.id}/edit`}
                    >
                      Edit Task
                    </Link>}
                    {record?.canClose&&<button className="button button--secondary" type="button" disabled={closing} onClick={async ()=>{if(!await confirmAction("Close this task? Existing records will be retained."))return;setClosing(true);void closePublisherTask({id:task.id,version:record.version}).then(()=>window.location.reload()).catch((cause:unknown)=>setCloseError(cause instanceof Error?cause.message:"Closure failed.")).finally(()=>setClosing(false));}}>Close Task</button>}
                    {closeError&&<p role="alert">{closeError}</p>}
                    <Link
                      className="button button--secondary"
                      href="/dashboard/tasks/posted"
                    >
                      Manage Posted Tasks
                    </Link>
                  </>
                )}
                <Link className="task-return" href={browseHref}>
                  Return to Browse Tasks
                </Link>
                <small>
                  {proposalCount === 0
                    ? "No submitted proposals are recorded."
                    : `${proposalCount} submitted ${proposalCount === 1 ? "proposal" : "proposals"} recorded.`}
                </small>
              </section>
            </aside>
          </div>
        </div>
      </div>
    </PublicShell>
  );
}
