"use client";
import Link from "next/link";
import {havenLabel} from "@/services/haven-display";
import {type HavenWorkspace} from "@/services/haven-workspace";
import {shortHavenReference} from "./haven-presentation";
import {HavenContributionHistory} from "./haven-contribution-history";
import "./haven-financial-card.css";

export type HavenMoney={confirmed_at:string|null;source_id:string|null;basis_minor:number|null;percentage:number|null;created_at:string;id:string;contributor_user_id:string;mechanism:string;state:string;amount_minor:number;need_id:string;consent_snapshot:{needTitle:string;recipientOrganization?:string;basisDefinition:string;workspace?:string;contributorRole?:string;task?:{id:string;taskId:string;title:string;workroomPath:string}|null}};
const statusLabels:Record<string,string>={intent:"Awaiting payment",pending_payment:"Payment pending",reconciliation_required:"Payment verification required",payment_failed:"Payment not completed",sandbox_confirmed:"Sandbox payment confirmed",cancelled:"Cancelled"};
const currency=(minor:number)=>`PKR ${(minor/100).toLocaleString("en-PK",{minimumFractionDigits:2,maximumFractionDigits:2})}`;
export function HavenFinancialCard({record:m,actor,workspace,busy,action,error,onPayment,onCancel}:{record:HavenMoney;actor:string;workspace:HavenWorkspace;busy:boolean;action:string;error?:string;onPayment:(id:string,operation:"checkout"|"verify")=>void;onCancel:(id:string)=>void}){
 const paying=action===`${m.id}/checkout`,verifying=action===`${m.id}/verify`,uncertain=m.state==="reconciliation_required";
 return <article className="haven-panel haven-financial-card" id={`contribution-${m.id}`} aria-busy={paying||verifying}>
  <header><div><p className="section-kicker">{havenLabel(m.mechanism)}</p><h3>{m.consent_snapshot.needTitle}</h3><p className="haven-financial-card__recipient">{m.consent_snapshot.recipientOrganization??"Recorded organization"}</p></div><span className={`haven-financial-card__status haven-financial-card__status--${m.state}`}>{statusLabels[m.state]??havenLabel(m.state)}</span></header>
  <div className="haven-financial-card__summary"><strong>{currency(m.amount_minor)}</strong><div><span>Contribution reference</span><b>{shortHavenReference(m.id)}</b></div><div><span>Created</span><time dateTime={m.created_at}>{new Date(m.created_at).toLocaleDateString("en-PK",{day:"numeric",month:"short",year:"numeric"})}</time></div></div>
  {uncertain&&<p className="haven-financial-card__notice">We could not confirm the payment outcome. Verify your payment status before trying again. Do not start a second payment for this contribution.</p>}
  {m.state==="pending_payment"&&<p className="haven-financial-card__notice">Checkout has started. Resume the existing checkout or verify its status before trying again.</p>}
  <p className="haven-financial-card__definition">{m.consent_snapshot.basisDefinition}</p>
  {m.consent_snapshot.task&&<p><Link href={m.consent_snapshot.task.workroomPath}>{m.consent_snapshot.task.title}</Link> · {havenLabel(m.consent_snapshot.contributorRole??m.mechanism)}{m.basis_minor!=null&&` · Reference ${currency(m.basis_minor)}`}{m.percentage!=null&&` · ${m.percentage}%`}</p>}
  {m.confirmed_at&&<p>Verified <time dateTime={m.confirmed_at}>{new Date(m.confirmed_at).toLocaleString()}</time>. Sandbox evidence does not establish organization disbursement.</p>}
  <HavenContributionHistory workspace={workspace} path={`/financial/${m.id}`}/>
  {error&&<p className="haven-financial-card__error" role="alert">{error}</p>}
  {(paying||verifying)&&<p role="status" className="haven-financial-card__loading"><span aria-hidden="true"/>{paying?"Preparing your secure Sandbox checkout…":"Checking the payment provider…"}</p>}
  <footer className="haven-actions">
   {m.contributor_user_id===actor&&!["sandbox_confirmed","cancelled","reconciliation_required"].includes(m.state)&&<button type="button" disabled={busy} onClick={()=>onPayment(m.id,"checkout")} className="button button--primary">{paying?"Preparing checkout…":m.state==="pending_payment"?"Resume Safepay Sandbox":"Pay separately with Safepay Sandbox"}</button>}
   {m.state!=="intent"&&m.state!=="cancelled"&&<button type="button" className={uncertain?"button button--primary":"button button--secondary"} disabled={busy} onClick={()=>onPayment(m.id,"verify")}>{verifying?"Verifying payment…":"Verify payment status"}</button>}
   {m.state==="intent"&&m.contributor_user_id===actor&&<button type="button" className="button button--secondary" disabled={busy} onClick={()=>onCancel(m.id)}>Cancel unpaid intent</button>}
   <Link href={`/donations/needs/${m.need_id}`}>View need</Link>
  </footer>
 </article>;
}
