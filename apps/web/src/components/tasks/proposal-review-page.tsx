"use client";
import {confirmAction} from "@/components/system/feedback-provider";
import { forgeMoney as money, finalPricingError } from "@/lib/forge-pricing";

import Link from "next/link";
import {SolverProfessionalCard} from "./solver-professional-card";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { PublicShell } from "@/components/public/public-shell";
import { readAuthSession } from "@/lib/auth";
import { getTaskProposals, rejectTaskProposal, selectTaskProposal, type PersistedProposal, TaskApiError } from "@/services/task-api";
import { ProposalStatusBadge } from "./proposal-status-badge";
import { ProposalAnalyticsPanel } from "./proposal-analytics-panel";


const dateFormat = new Intl.DateTimeFormat("en-PK", { day: "numeric", month: "long", year: "numeric" });

export function ProposalReviewPage({ identifier }: { identifier: string }) {
  const [prices,setPrices]=useState<Record<string,string>>({});
  const router = useRouter(); const [proposals, setProposals] = useState<PersistedProposal[]>([]); const [loading, setLoading] = useState(true); const [busy, setBusy] = useState<string | null>(null); const [error, setError] = useState("");
  const refresh = async () => { setLoading(true); setError(""); try { setProposals((await getTaskProposals(identifier)).items); } catch (e) { setError(e instanceof Error ? e.message : "Private proposals could not be loaded."); } finally { setLoading(false); } };
  useEffect(() => { let active=true; void readAuthSession().then(session => { if (!session) router.replace(`/auth/login?next=${encodeURIComponent(`/dashboard/tasks/posted/${identifier}/proposals`)}`); else if(active) void refresh(); }); return()=>{active=false;}; // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [identifier,router]);
  const decide = async (proposal:PersistedProposal, action:"select"|"reject") => {
    const price=prices[proposal.id]?.trim()?Number(prices[proposal.id]):undefined;
    if(action==="select"){const pricingError=finalPricingError(proposal.pricingMode,proposal.minimumAmount,proposal.maximumAmount,prices[proposal.id]??"");if(pricingError){setError(pricingError);return;}}
    if(!await confirmAction(action==="reject"?"Reject this proposal?":proposal.pricingMode==="offered"?"Select this solver at their agreed offered price? If the task price changed, a new confirmation is required.":`Propose PKR ${price?.toLocaleString("en-PK")}? The solver must accept before an assignment is created.`))return;
    setBusy(proposal.id);setError("");try{if(action==="select")await selectTaskProposal(identifier,proposal.id,price);else await rejectTaskProposal(identifier,proposal.id);await refresh();}catch(e){setError(e instanceof TaskApiError?e.message:"The review action failed.");}finally{setBusy(null);}
  };
  return <PublicShell><div className="proposal-review"><div className="page-container"><nav className="task-detail__breadcrumb" aria-label="Breadcrumb"><Link href="/dashboard">Dashboard</Link><span>/</span><Link href="/dashboard/tasks/posted">Manage Tasks</Link><span>/</span><span aria-current="page">Review Proposals</span></nav>
    <header className="proposal-review__header"><div><p className="section-kicker">Proposal review</p><h1>Review proposals</h1><p>Compare submitted terms directly. CONFLUMIX does not rank or recommend solvers.</p></div><Link className="button button--secondary" href="/dashboard/tasks/posted">Manage Tasks</Link></header>
    {error && <p className="field-error" role="alert">{error}</p>}
    <ProposalAnalyticsPanel taskId={identifier} refreshKey={proposals}/>
    {loading ? <div className="proposal-review-loading" role="status"><div /><div /><div /></div> : proposals.length === 0 ? <div className="task-dashboard-empty"><h2>No proposals yet</h2><p>Submitted proposals will appear here for the task publisher only.</p></div> : <main className="proposal-review-list">{proposals.map(p => <article key={p.id} className={`proposal-review-card${p.status === "accepted" ? " is-selected" : ""}`}><div><ProposalStatusBadge status={p.status}/><h2>{p.solverName ?? "Solver"}</h2><p>Submitted {p.submittedAt ? dateFormat.format(new Date(p.submittedAt)) : "not recorded"}</p></div><dl><div><dt>Compensation</dt><dd>{p.proposedCompensation === null ? "Not recorded" : money.format(p.proposedCompensation)}</dd></div><div><dt>Completion</dt><dd>{p.completionDate ?? "Not recorded"}</dd></div></dl><section><h3>Approach</h3><p>{p.approach}</p>{p.experience && <><h3>Experience</h3><p>{p.experience}</p></>}</section><SolverProfessionalCard proposalId={p.id}/>{p.pricingMode==="range"&&<p>Negotiated range: PKR {p.minimumAmount?.toLocaleString("en-PK")} to {p.maximumAmount?.toLocaleString("en-PK")}; preferred PKR {p.preferredAmount?.toLocaleString("en-PK")}</p>}{p.status==="pending_confirmation"&&<p role="status">Awaiting solver confirmation of PKR {p.pendingFinalPrice?.toLocaleString("en-PK")}. No assignment exists until agreement.</p>}{p.status === "pending" && <div className="proposal-form-actions"><label>Final proposed price (PKR){p.pricingMode==="offered"?" - leave blank to use the unchanged offered price":""}<input type="number" min={p.minimumAmount??0.01} max={p.maximumAmount??999999999999.99} step="0.01" value={prices[p.id]??""} onChange={e=>setPrices(v=>({...v,[p.id]:e.target.value}))}/></label><button className="button button--primary" type="button" disabled={busy === p.id} onClick={() => void decide(p,"select")}>{busy === p.id ? "Saving…" : p.pricingMode==="offered"?"Select solver":"Propose final price"}</button><button className="button button--secondary" type="button" disabled={busy === p.id} onClick={() => void decide(p,"reject")}>Reject</button></div>}{p.assignmentId && <Link href={`/dashboard/tasks/work/${identifier}`}>View assignment</Link>}</article>)}</main>}
  </div></div></PublicShell>;
}
