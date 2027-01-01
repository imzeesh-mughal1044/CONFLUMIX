"use client";
import {HavenIntelligencePanel} from "./haven-intelligence";
import {HavenHandovers} from "./haven-handovers";
import {HavenImpactAnalytics} from "./haven-impact-analytics";
import Link from "next/link";
import {useSearchParams} from "next/navigation";
import {useState} from "react";
import {AccountWorkspaceIdentity} from "@/components/system/workspace-identity";
import {Icon} from "@/components/public/icons";
import {PublicShell} from "@/components/public/public-shell";
import {HavenAccountBoundary} from "./haven-account-boundary";
import {HavenMatchingPage} from "./haven-matching";
import {HavenClaims} from "./haven-claims";
import {HavenContribute} from "./haven-contribute";
import {HavenContributionActivity} from "./haven-contribution-activity";
import {havenWorkspaceHome,type ContributorWorkspace} from "@/services/haven-workspace";
import "./haven-contributions.css";
import "./contributor-workspace.css";
import "./haven-personal-history.css";
const contributionIcons: Record<string,React.ComponentProps<typeof Icon>["name"]> = {
 matched:"packageSearch",physical:"handHeart",sponsorships:"gift",financial:"wallet",
 handovers:"truck",analytics:"chart",history:"history",contribute:"heartPlus",
};
export function ContributorWorkspace({workspace}:{workspace:ContributorWorkspace}){
 const params=useSearchParams(),home=havenWorkspaceHome(workspace),forge=workspace.startsWith("forge_"),community=workspace==="community";
 const tabs=[...(!forge?[["matched","Matched HAVEN Needs"],["physical","Physical Donations"]]:[]),...(!forge&&!community?[["sponsorships","Sponsored Purchases"]]:[]),...(!community?[["financial","Voluntary Financial Contributions"]]:[]),...(!forge?[["handovers","Handover and Delivery"],["analytics","Impact Analytics"]]:[]),["history","Contribution History"],["contribute","Support a Need"]];
 const tab=tabs.some(([key])=>key===params.get("tab"))?params.get("tab")!:forge?"financial":"matched";
 const personalHistory=workspace==="donor"&&tab==="history";
 const Shell=PublicShell;
 const brand=workspace==="trove"?"TROVE":workspace==="reuse"||community?"RELAY":forge?"FORGE":"HAVEN";
 return <Shell><HavenAccountBoundary><div className={`haven-contributor-workspace${personalHistory?" haven-personal-history":""}`}>{(workspace==="donor"||community)&&<AccountWorkspaceIdentity designation={`${brand} ${community?"Community Listings":"Contributor Workspace"}`} inline/>}<header className="haven-contributor-header"><div><p className="section-kicker">{brand} / {community?"Community listings":forge?workspace==="forge_solver"?"Solver Studio":"Publisher Studio":"Contributor workspace"}</p><h1>{personalHistory?"Contribution history":"HAVEN Contributions"}</h1><p>{personalHistory?"Your financial support, sponsored purchases and physical donations, together in one place.":<>Support organization needs and follow contributions from your {brand} activity. Allocation, Sandbox payment and physical receipt remain separate.</>}</p></div>{personalHistory&&<Link className="button button--primary" href={`${home}?tab=contribute`}>Support a Need</Link>}{community&&<Link href="/account/reuse/listings">Return to My Listings</Link>}</header><nav className="haven-contributor-tabs workspace-management-nav" aria-label="HAVEN contribution sections">{tabs.filter(([key])=>!personalHistory||key!=="contribute").map(([key,label])=><Link key={key} href={`${home}?tab=${key}`} aria-current={tab===key?"page":undefined}><Icon name={contributionIcons[key]}/><span>{label}</span></Link>)}</nav>
 <div key={`${workspace}-${tab}-${params.get("needId")??""}`}>
 {tab==="matched"&&<HavenMatchingPage initialRole="seller" workspace={workspace} embedded/>}
 {workspace==="donor"&&tab==="analytics"?<ContributorIntelligence/>:tab==="analytics"&&<HavenImpactAnalytics workspace={workspace}/>}
 {tab==="handovers"&&<HavenHandovers workspace={workspace}/>}
 {tab==="physical"&&<HavenClaims workspace={workspace}/>}
 {tab==="contribute"&&<HavenContribute workspace={workspace} embedded initialNeed={params.get("needId")??""} initialMechanism={community?"physical_donation":params.get("mechanism")??undefined}/>}
 {["sponsorships","financial","history"].includes(tab)&&<>{!community&&<HavenContributionActivity workspace={workspace} embedded showAnalytics={!personalHistory} view={tab==="sponsorships"?"sponsorships":tab==="financial"||forge?"financial":"all"}/>}{tab==="history"&&!forge&&<HavenClaims workspace={workspace} embedded={personalHistory} showAnalytics={!personalHistory}/>}</>}
 </div></div></HavenAccountBoundary></Shell>;
}
function ContributorIntelligence(){const [legacy,setLegacy]=useState(false);return <><HavenIntelligencePanel role="resource" embedded/><details onToggle={event=>setLegacy(event.currentTarget.open)}><summary>Existing contribution and handover analytics</summary>{legacy&&<HavenImpactAnalytics workspace="donor"/>}</details></>;}
