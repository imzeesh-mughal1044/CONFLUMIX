"use client";
import Link from "next/link";
import {useEffect,useState} from "react";
import {useRouter} from "next/navigation";
import {getHavenOrganization,HavenApiError,type HavenOrganizationState} from "@/services/haven-organization";
import {OrganizationShell} from "./organization-shell";
import {OrganizationAnalytics} from "./organization-analytics";

export function OrganizationStudio(){
  const router=useRouter(),[state,setState]=useState<HavenOrganizationState|null>(null),[error,setError]=useState(""),[attempt,setAttempt]=useState(0);
  useEffect(()=>{const abort=new AbortController();void getHavenOrganization(abort.signal).then(data=>{setState(data);setError("");}).catch(e=>{if(abort.signal.aborted)return;if(e instanceof HavenApiError&&e.status===401){router.replace(`/auth/login?next=${encodeURIComponent("/dashboard/donations")}`);return;}setError(e instanceof Error?e.message:"Organization Studio unavailable.");});return()=>abort.abort();},[router,attempt]);
  return <OrganizationShell><p className="section-kicker">HAVEN workspace</p><h1>{state?.organization?.profile.name??"Organization Studio"}</h1>{error&&<p role="alert" className="haven-message">{error} <button onClick={()=>setAttempt(n=>n+1)}>Retry</button></p>}{!state&&!error&&<p role="status">Loading your persisted organization profile…</p>}{state&&!state.eligible&&<section className="haven-panel"><h2>{state.organization&&["suspended","rejected"].includes(state.organization.verificationStatus)?"Organization access restricted":"Complete your organization profile"}</h2><p>Validated profile completion enables Studio access. Authenticity verification is separate and does not require an approval application at this stage.</p><Link className="button button--primary" href="/dashboard/donations/profile">{state.organization?"Review profile":"Create organization profile"}</Link></section>}{state?.eligible&&<><section className="haven-panel"><h2>Organization profile complete</h2><p>{state.completeness?.completed} / {state.completeness?.total} operational fields complete.</p><progress max={state.completeness?.total??12} value={state.completeness?.completed??0} aria-label="Required organization profile fields completed"/><p>Authenticity status: {state.organization!.verificationStatus.replaceAll("_"," ")}. Profile completion and uploaded supporting evidence do not establish verified authenticity.</p><Link className="button button--secondary" href="/dashboard/donations/profile">Edit profile and private documents</Link></section><OrganizationAnalytics/></>}</OrganizationShell>;
}
