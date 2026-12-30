"use client";
import Link from "next/link";
import { usePathname,useSearchParams } from "next/navigation";
import { AccountWorkspaceIdentity } from "@/components/system/workspace-identity";
import { useWorkspaceDrawer } from "@/components/system/use-workspace-drawer";
import { useState,useEffect } from "react";
import { Icon } from "@/components/public/icons";
import type { ForgeRole } from "@/services/forge-profile-api";

type StudioGroup = {label:string;items:[string,string,React.ComponentProps<typeof Icon>["name"]][]};
export function forgeStudioGroups(role:ForgeRole):StudioGroup[]{return role==="publisher"?[
  {label:"Workspace",items:[["Overview","/dashboard/tasks/publisher","dashboard"],["Publisher Profile","/dashboard/tasks/publisher/profile","user"]]},
  {label:"Task management",items:[["Post a Task","/tasks/new","clipboardPlus"],["Manage Tasks","/dashboard/tasks/posted","clipboard"],["Received Proposals","/dashboard/tasks/posted?view=proposals","fileUser"]]},
  {label:"Execution",items:[["Active Assignments","/dashboard/tasks/posted?view=active","briefcase"],["Task History","/dashboard/tasks/posted?status=completed","listChecks"]]},
  {label:"HAVEN Contributions",items:[["Voluntary Contributions","/dashboard/tasks/publisher/haven","handHeart"]]},
  {label:"Performance",items:[["Audience & Engagement","/dashboard/tasks/publisher/analytics?section=audience","users"],["Task Intelligence","/dashboard/tasks/publisher/analytics?section=performance","chart"],["Existing Task Reports","/dashboard/tasks/posted#publisher-analytics","table"],["Reviews and Feedback","/dashboard/tasks/publisher/reviews","feedback"]]},
]:[
  {label:"Workspace",items:[["Overview","/dashboard/tasks/solver","dashboard"],["Solver Profile","/dashboard/tasks/solver/profile","user"],["Skills and Portfolio","/dashboard/tasks/solver/profile#professional-details","graduation"]]},
  {label:"Opportunities",items:[["Browse Tasks","/tasks/browse","search"],["My Proposals","/dashboard/tasks/proposals","fileUser"],["Pending Price Confirmations","/dashboard/tasks/proposals?status=pending_confirmation","fileClock"]]},
  {label:"Execution",items:[["Active Work","/dashboard/tasks/proposals?status=accepted","briefcase"],["Work History","/dashboard/tasks/proposals?status=completed","listChecks"]]},
  {label:"HAVEN Contributions",items:[["Voluntary Contributions","/dashboard/tasks/solver/haven","handHeart"]]},
  {label:"Performance",items:[["Opportunity Intelligence","/dashboard/tasks/solver/analytics?section=opportunities","chart"],["Personal Performance","/dashboard/tasks/solver/analytics?section=proposals","gauge"],["Existing Proposal Reports","/dashboard/tasks/proposals#proposal-analytics","table"],["My Reputation","/dashboard/tasks/solver/reviews","badgeStar"]]},
];}
export function ForgeWorkspace({children}:{children:React.ReactNode}){
  const params=useSearchParams();const pathname=usePathname(),[workRole,setWorkRole]=useState<ForgeRole>("publisher");
  const {open,setOpen,mobile,toggle,sidebar,onKeyDown}=useWorkspaceDrawer();
  useEffect(()=>{const changed=(e:Event)=>{const role=(e as CustomEvent<string>).detail;if(role==="owner"||role==="solver")setWorkRole(role==="owner"?"publisher":"solver");};window.addEventListener("forge-workroom-role",changed);return()=>window.removeEventListener("forge-workroom-role",changed);},[]);
  const selected=(href:string)=>{const url=new URL(href,"http://forge.local");
    if(pathname===url.pathname&&pathname.endsWith("/analytics")){
      const section=params.get("section")??(pathname.includes("/publisher/")?"audience":"opportunities");
      const target=url.searchParams.get("section");
      if(pathname.includes("/publisher/"))return target==="audience"?section==="audience":section!=="audience";
      return target==="proposals"?["proposals","completion"].includes(section):!["proposals","completion"].includes(section);
    }
    return pathname===url.pathname&&pathname.endsWith("/haven")||pathname===url.pathname&&url.search===((params.toString())?`?${params.toString()}`:"")&&!url.hash;};
  const role:ForgeRole=pathname.startsWith("/dashboard/tasks/solver")||pathname.startsWith("/dashboard/tasks/proposals")?"solver":pathname.startsWith("/dashboard/tasks/work")?workRole:"publisher";
  return <div className="seller-workspace forge-workspace"><button ref={toggle} className="seller-nav-toggle" type="button" aria-expanded={open} aria-controls="forge-navigation" onClick={()=>setOpen(!open)}><Icon name={open?"close":"menu"}/>{open?"Close studio menu":"FORGE Studio menu"}</button>{open&&<button className="seller-nav-backdrop" aria-label="Close studio menu" onClick={()=>setOpen(false)}/>}
    <aside ref={sidebar} onKeyDown={onKeyDown} role={open&&mobile?"dialog":undefined} aria-modal={open&&mobile?true:undefined} id="forge-navigation" className={`seller-sidebar ${open?"is-open":""}`} aria-label="FORGE Studio"><AccountWorkspaceIdentity designation={`FORGE ${role==="publisher"?"Publisher":"Solver"} Studio`} forge/><nav>{forgeStudioGroups(role).map(group=><section key={group.label}><h2>{group.label}</h2>{group.items.map(([label,href,icon])=><Link key={href} href={href} className={selected(href)?"is-active":""} aria-current={selected(href)?"page":undefined} onClick={()=>setOpen(false)}><Icon name={icon}/><span>{label}</span></Link>)}</section>)}<section><h2>Switch studio</h2><Link href={`/dashboard/tasks/${role==="publisher"?"solver":"publisher"}`} onClick={()=>{setWorkRole(role==="publisher"?"solver":"publisher");setOpen(false);}}><Icon name="swap"/><span>{role==="publisher"?"Solver Studio":"Publisher Studio"}</span></Link><Link href="/tasks" onClick={()=>setOpen(false)}><Icon name="compass"/><span>FORGE marketplace</span></Link></section></nav></aside><div className="seller-workspace__content" inert={open&&mobile}>{children}</div></div>;
}
