"use client";
import Link from "next/link";
import { usePathname,useSearchParams } from "next/navigation";
import { useState,useEffect } from "react";
import { Icon } from "@/components/public/icons";
import type { ForgeRole } from "@/services/forge-profile-api";

export function forgeStudioGroups(role:ForgeRole){return role==="publisher"?[
  {label:"Workspace",items:[["Overview","/dashboard/tasks/publisher"],["Publisher Profile","/dashboard/tasks/publisher/profile"]]},
  {label:"Task management",items:[["Post a Task","/tasks/new"],["Manage Tasks","/dashboard/tasks/posted"],["Received Proposals","/dashboard/tasks/posted?view=proposals"]]},
  {label:"Execution",items:[["Active Assignments","/dashboard/tasks/posted?view=active"],["Task History","/dashboard/tasks/posted?status=completed"]]},
  {label:"HAVEN Contributions",items:[["Voluntary Contributions","/dashboard/tasks/publisher/haven"]]},
  {label:"Performance",items:[["Audience & Engagement","/dashboard/tasks/publisher/analytics?section=audience"],["Task Intelligence","/dashboard/tasks/publisher/analytics?section=performance"],["Existing Task Reports","/dashboard/tasks/posted#publisher-analytics"],["Reviews and Feedback","/dashboard/tasks/publisher/reviews"]]},
]:[
  {label:"Workspace",items:[["Overview","/dashboard/tasks/solver"],["Solver Profile","/dashboard/tasks/solver/profile"],["Skills and Portfolio","/dashboard/tasks/solver/profile#professional-details"]]},
  {label:"Opportunities",items:[["Browse Tasks","/tasks/browse"],["My Proposals","/dashboard/tasks/proposals"],["Pending Price Confirmations","/dashboard/tasks/proposals?status=pending_confirmation"]]},
  {label:"Execution",items:[["Active Work","/dashboard/tasks/proposals?status=accepted"],["Work History","/dashboard/tasks/proposals?status=completed"]]},
  {label:"HAVEN Contributions",items:[["Voluntary Contributions","/dashboard/tasks/solver/haven"]]},
  {label:"Performance",items:[["Opportunity Intelligence","/dashboard/tasks/solver/analytics?section=opportunities"],["Personal Performance","/dashboard/tasks/solver/analytics?section=proposals"],["Existing Proposal Reports","/dashboard/tasks/proposals#proposal-analytics"],["My Reputation","/dashboard/tasks/solver/reviews"]]},
];}
export function ForgeWorkspace({children}:{children:React.ReactNode}){
  const params=useSearchParams();const pathname=usePathname(),[open,setOpen]=useState(false),[workRole,setWorkRole]=useState<ForgeRole>("publisher");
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
  return <div className="seller-workspace forge-workspace"><button className="seller-nav-toggle" type="button" aria-expanded={open} aria-controls="forge-navigation" onClick={()=>setOpen(!open)}><Icon name={open?"close":"menu"}/>{open?"Close studio menu":"FORGE Studio menu"}</button>{open&&<button className="seller-nav-backdrop" aria-label="Close studio menu" onClick={()=>setOpen(false)}/>}
    <aside id="forge-navigation" className={`seller-sidebar ${open?"is-open":""}`} aria-label="FORGE Studio"><div className="seller-sidebar__identity"><span>FORGE</span><strong>{role==="publisher"?"Publisher Studio":"Solver Studio"}</strong></div><nav>{forgeStudioGroups(role).map(group=><section key={group.label}><h2>{group.label}</h2>{group.items.map(([label,href])=><Link key={href} href={href} className={selected(href)?"is-active":""} aria-current={selected(href)?"page":undefined} onClick={()=>setOpen(false)}><Icon name={label.includes("Profile")?"user":label.includes("Task")?"package":"arrow"}/><span>{label}</span></Link>)}</section>)}<section><h2>Switch studio</h2><Link href={`/dashboard/tasks/${role==="publisher"?"solver":"publisher"}`} onClick={()=>{setWorkRole(role==="publisher"?"solver":"publisher");setOpen(false);}}><Icon name="arrow"/>{role==="publisher"?"Solver Studio":"Publisher Studio"}</Link><Link href="/tasks">FORGE marketplace</Link></section></nav></aside><div className="seller-workspace__content">{children}</div></div>;
}
