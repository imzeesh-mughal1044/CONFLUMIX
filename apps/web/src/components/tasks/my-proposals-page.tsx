"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthSession } from "@/lib/auth";
import { getMyPersistedProposals, type PersistedProposal, TaskApiError, withdrawPersistedProposal } from "@/services/task-api";
import { ProposalStatusBadge } from "./proposal-status-badge";
import { TaskDashboardNav } from "./task-dashboard-nav";

const filters = ["all", "pending", "accepted", "rejected", "withdrawn", "completed"] as const;
type Filter = (typeof filters)[number];
const dateFormat = new Intl.DateTimeFormat("en-PK", { day: "numeric", month: "short", year: "numeric" });
const money = new Intl.NumberFormat("en-PK", { style: "currency", currency: "PKR", maximumFractionDigits: 0 });

export function MyProposalsPage() {
  const router = useRouter(); const params = useSearchParams();
  const requested = params.get("status"); const filter: Filter = filters.includes(requested as Filter) ? requested as Filter : "all";
  const [records, setRecords] = useState<PersistedProposal[]>([]); const [summary, setSummary] = useState<Record<string, number>>({});
  const [loading, setLoading] = useState(true); const [busy, setBusy] = useState<string | null>(null); const [error, setError] = useState("");
  const refresh = async () => { setLoading(true); setError(""); try { const result = await getMyPersistedProposals(filter); setRecords(result.items); setSummary(result.statusSummary); } catch (e) { setError(e instanceof Error ? e.message : "Proposals could not be loaded."); } finally { setLoading(false); } };
  useEffect(() => { let active = true; void readAuthSession().then(session => { if (!session) router.replace("/auth/login?next=%2Fdashboard%2Ftasks%2Fproposals"); else if (active) void refresh(); }); return () => { active = false; }; // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter, router]);
  const choose = (value: Filter) => router.push(`/dashboard/tasks/proposals${value === "all" ? "" : `?status=${value}`}`);
  const withdraw = async (proposal: PersistedProposal) => { if (!window.confirm("Withdraw this pending proposal?")) return; setBusy(proposal.id); setError(""); try { await withdrawPersistedProposal(proposal.id); await refresh(); } catch (e) { setError(e instanceof TaskApiError ? e.message : "Proposal could not be withdrawn."); } finally { setBusy(null); } };
  return <PublicShell><div className="task-dashboard"><div className="page-container"><TaskDashboardNav />
    <header className="task-dashboard__header"><div><p className="section-kicker">Personal dashboard</p><h1>My Proposals</h1><p>Track proposals submitted to solve FORGE tasks.</p></div><Link className="button button--primary" href="/tasks/browse">Browse Tasks</Link></header>
    {params.get("submitted") === "1" && <p className="task-author-notice" role="status">Proposal submitted. The task owner can now review it.</p>}
    {error && <p className="field-error" role="alert">{error}</p>}
    <div className="proposal-filters" aria-label="Filter proposals by status">{filters.map(value => <button key={value} type="button" className={filter === value ? "is-active" : ""} onClick={() => choose(value)}>{value === "all" ? "All" : value}<span>{value === "all" ? records.length : summary[value] ?? 0}</span></button>)}</div>
    {loading ? <div className="task-dashboard-loading" role="status"><div /><div /><div /></div> : records.length === 0 ? <div className="task-dashboard-empty"><h2>No proposals found</h2><p>Submitted proposals will appear here after they are saved to FORGE.</p></div> : <div className="proposal-management-list">{records.map(proposal => <ProposalRow key={proposal.id} proposal={proposal} busy={busy === proposal.id} withdraw={() => void withdraw(proposal)} />)}</div>}
  </div></div></PublicShell>;
}

function ProposalRow({ proposal, withdraw, busy }: { proposal: PersistedProposal; withdraw: () => void; busy: boolean }) {
  return <article className="proposal-list-item"><div className="proposal-list-item__identity"><ProposalStatusBadge status={proposal.status} /><h2><Link href={`/tasks/${proposal.taskSlug}`}>{proposal.taskTitle}</Link></h2><p>Task owner: <strong>{proposal.ownerName}</strong></p></div><dl><div><dt>Submitted</dt><dd>{proposal.submittedAt ? dateFormat.format(new Date(proposal.submittedAt)) : "Not submitted"}</dd></div><div><dt>Proposed timeline</dt><dd>{proposal.completionDate ? dateFormat.format(new Date(`${proposal.completionDate}T00:00:00`)) : "Not recorded"}</dd></div><div><dt>Proposed compensation</dt><dd>{proposal.proposedCompensation === null ? "Not recorded" : money.format(proposal.proposedCompensation)}</dd></div><div><dt>Assignment</dt><dd>{proposal.assignmentStatus ?? "Not assigned"}</dd></div></dl><div className="proposal-list-actions"><Link href={`/tasks/${proposal.taskSlug}`}>View Task</Link>{proposal.status === "pending" && <button className="is-danger" type="button" disabled={busy} onClick={withdraw}>{busy ? "Withdrawing…" : "Withdraw Proposal"}</button>}{proposal.assignmentId && <Link href={`/dashboard/tasks/work/${proposal.taskId}`}>View Active Work</Link>}</div></article>;
}
