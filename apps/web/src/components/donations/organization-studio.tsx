"use client";
import dynamic from "next/dynamic";
import Link from "next/link";
import { useEffect, useState, type ReactNode } from "react";
import { Icon } from "@/components/public/icons";
import { EmptyState, ErrorState, PageLoadingState } from "@/components/system/async-state";
import { getNeeds, type NeedRecord } from "@/services/haven-needs";
import { getMatching, type MatchingData } from "@/services/haven-matching";
import { OrganizationShell } from "./organization-shell";
import { useHavenNavigation } from "./haven-navigation-state";

// Studio overview does not render analytics. Keep the chart/authoring modules
// out of its initial route chunks, and load legacy charts only on disclosure.
const chartLoading = () => <PageLoadingState label="Loading organization analytics"/>;
const HavenIntelligencePanel = dynamic(() => import("./haven-intelligence").then(module => module.HavenIntelligencePanel), {loading: chartLoading});
const HavenImpactAnalytics = dynamic(() => import("./haven-impact-analytics").then(module => module.HavenImpactAnalytics), {loading: chartLoading});
const OrganizationAnalytics = dynamic(() => import("./organization-analytics").then(module => module.OrganizationAnalytics), {loading: chartLoading});
const NeedSummaryCharts = dynamic(() => import("./haven-needs").then(module => module.NeedSummaryCharts), {loading: chartLoading});

export function OrganizationGate({children}:{children:ReactNode}){
  const {state,retry}=useHavenNavigation();
  if(state.status==="loading"||state.status==="guest")return <PageLoadingState label="Loading your organization"/>;
  if(state.status==="error")return <ErrorState title="Organization access unavailable" description="We could not load your current organization profile. Try again before continuing." onRetry={retry}/>;
  if(!state.profile.eligible)return <EmptyState title={(state.profile.organization?.completedAt||["suspended","rejected"].includes(state.profile.organization?.verificationStatus??""))?"Organization access restricted":"Complete your organization profile"} description="An active, completed organization profile enables Studio. Profile completion does not establish independently verified authenticity." actions={[{label:state.profile.organization?"Review organization profile":"Register Organization",href:"/dashboard/donations/profile",variant:"primary"}]}/>;
  return children;
}

function StudioOverview(){
  const {state,account}=useHavenNavigation();
  const eligible=state.status==="ready"&&!!state.profile.eligible;
  const [needs,setNeeds]=useState<NeedRecord[]|null>(null),[matching,setMatching]=useState<MatchingData|null>(null);
  const [needError,setNeedError]=useState(""),[matchError,setMatchError]=useState(""),[attempt,setAttempt]=useState(0);
  useEffect(()=>{
    if(!eligible)return;
    let live=true;
    void getNeeds("",true).then(result=>{if(live){setNeeds(result.items);setNeedError("");}}).catch(()=>{if(live){setNeeds(null);setNeedError("Need activity is unavailable.");}});
    void getMatching("organization").then(result=>{if(live){setMatching(result);setMatchError("");}}).catch(()=>{if(live){setMatching(null);setMatchError("Matching opportunities are unavailable.");}});
    return()=>{live=false;};
  },[eligible,account,attempt]);
  const profile=state.status==="ready"?state.profile:null;
  const active=needs?.filter(n=>["published","approved","matched","allocated"].includes(n.status));
  const eligibleMatches=matching?matching.items.filter(m=>m.eligibility==="eligible"&&m.decision!=="declined").length+matching.nativeMatches.filter(m=>m.eligibility==="eligible").length:null;
  const unconfirmed=matching?.items.filter(m=>m.eligibility!=="eligible").length;
  return <div className="haven-studio-overview"><header className="haven-studio-header"><div><p className="section-kicker">HAVEN / Organization Studio</p><h1>Overview</h1><p>Manage your organization, publish resource needs and review matching opportunities.</p></div>{eligible&&<Link className="button button--primary" href="/donations/needs/new"><Icon name="plus"/>Publish Need</Link>}</header><OrganizationGate>
    <section className="haven-studio-identity"><span className="haven-studio-mark"><Icon name="shop" size={28}/></span><div><p className="section-kicker">Your organization</p><h2>{profile?.organization?.profile.name}</h2><p>Profile complete · Authenticity: {profile?.organization?.verificationStatus.replaceAll("_"," ")}</p></div><Link href="/dashboard/donations/profile">Edit profile <Icon name="arrow" size={16}/></Link></section>
    <div className="haven-studio-metrics">{[
      {label:"Active needs",value:needError?"Unavailable":active?.length??"Loading…",note:"Published, approved, matched or allocated",icon:"package" as const},
      {label:"Eligible matching opportunities",value:matchError?"Unavailable":eligibleMatches??"Loading…",note:matching?`${unconfirmed} commercial opportunities have unconfirmed evidence. Matches are not donations.`:"Matching stock is not confirmed donation stock.",icon:"search" as const},
      {label:"Saved needs",value:needError?"Unavailable":needs?.length??"Loading…",note:"Drafts, current and retained previous needs",icon:"heart" as const},
    ].map(m=><article key={m.label}><div><span>{m.label}</span><Icon name={m.icon}/></div><strong>{m.value}</strong><p>{m.note}</p></article>)}</div>
    {(needError||matchError)&&<p role="alert" className="haven-message">{[needError,matchError].filter(Boolean).join(" ")} <button type="button" onClick={()=>setAttempt(n=>n+1)}>Retry activity</button></p>}
    <section aria-label="Organization workspace shortcuts"><div className="haven-studio-section-heading"><div><p className="section-kicker">Your workspace</p><h2>Keep your resources moving</h2></div></div><div className="haven-studio-shortcuts">{[
      {label:"Manage Needs",description:"Edit drafts, review outstanding quantities and manage active needs.",href:"/dashboard/donations/needs",icon:"package" as const},
      {label:"Matched Listings",description:"Review compatible TROVE, RELAY and available HAVEN resources.",href:"/dashboard/donations/matching",icon:"search" as const},
      {label:"Analytics",description:"Explore recorded needs, resource activity and fulfilment evidence.",href:"/dashboard/donations/analytics",icon:"spark" as const},
      {label:"History",description:"Review retained previous needs and their individual update histories.",href:"/dashboard/donations/history",icon:"bell" as const},
    ].map(item=><Link href={item.href} key={item.href}><Icon name={item.icon} size={24}/><h3>{item.label}</h3><p>{item.description}</p><span>Open <Icon name="arrow" size={16}/></span></Link>)}</div></section>
    <section className="haven-panel"><h2>Recent needs</h2>{needError?<p>Saved needs could not be loaded. Use Retry activity above.</p>:!needs?<p role="status">Loading saved needs…</p>:needs.length?<ul className="haven-studio-recent">{needs.slice(0,5).map(n=><li key={n.id}><Link href={`/dashboard/donations/needs/${n.id}`}>{n.title}</Link><span>{n.status.replaceAll("_"," ")}</span><small>{n.remaining.toLocaleString()} {n.unit} outstanding</small></li>)}</ul>:<EmptyState title="No saved needs yet" description="Publish your first resource need or save a draft to return to later." actions={[{label:"Publish Need",href:"/donations/needs/new",variant:"primary"}]}/>}</section>
    <p className="haven-studio-scope"><Icon name="heart"/>Review contributions and claims from the Studio sidebar. Manage allocated resources and actual receipts in Handover and Delivery. Matching alone never reserves, purchases or donates a product.</p>
  </OrganizationGate></div>;
}

export function OrganizationStudio(){return <OrganizationShell><StudioOverview/></OrganizationShell>;}
function StudioAnalytics(){const [legacy,setLegacy]=useState(false);return <OrganizationGate><HavenIntelligencePanel/><details onToggle={event=>setLegacy(event.currentTarget.open)}><summary>Existing operational analytics and need summaries</summary>{legacy&&<><HavenImpactAnalytics/><OrganizationAnalytics/><NeedSummaryCharts/></>}</details></OrganizationGate>;}
export function OrganizationAnalyticsPage(){return <OrganizationShell><StudioAnalytics/></OrganizationShell>;}
