"use client";
import {useEffect,useState} from "react";
import {taskRequest} from "@/services/task-api";
import {forgeMoney} from "@/lib/forge-pricing";
import {ForgeCountChart} from "./forge-count-chart";
type Summary={assignmentCount:number;completedAgreedValue:number;verifiedSandboxCount:number;verifiedSandboxValue:number;paymentStates:{label:string;value:number}[]};
export function ForgePaymentSummary({role}:{role:"publisher"|"solver"}){
 const [data,setData]=useState<Summary|null>(null),[error,setError]=useState("");
 useEffect(()=>{let active=true;void taskRequest<Summary>(`/api/tasks/analytics/payments?role=${role}`).then(v=>{if(active)setData(v);}).catch(e=>{if(active)setError(e instanceof Error?e.message:"Payment analysis unavailable.");});return()=>{active=false;};},[role]);
 return <section className="workroom-panel"><h2>Sandbox payment activity</h2>
 {error?<p role="alert" className="field-error">{error}</p>:!data?<p role="status">Loading payment analysis…</p>:<>
 <p>Completed agreed value: {forgeMoney.format(data.completedAgreedValue)} · Verified Sandbox payments: {data.verifiedSandboxCount} ({forgeMoney.format(data.verifiedSandboxValue)})</p>
 <ForgeCountChart title="Your assignment payment states" x="Payment state" y="Assignments" rows={data.paymentStates} emptyMessage="No assignment payments yet"/>
 </>}<p>Contract values and verified Sandbox test payments are separate measures. Neither represents a payout to the solver.</p></section>;
}
