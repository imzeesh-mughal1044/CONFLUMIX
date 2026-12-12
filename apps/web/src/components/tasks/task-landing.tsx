"use client";
import "./task-discovery.css";
import Link from "next/link";
import {useRouter} from "next/navigation";
import {useEffect,useState,type FormEvent} from "react";
import {discoverTasks,discoveryReferences,publicTaskView,type DiscoveryReferences} from "@/services/task-discovery";
import type {TaskDetail} from "@/types/tasks";
import {Icon} from "@/components/public/icons";
import {PublicShell} from "@/components/public/public-shell";
import {TaskCard} from "./task-card";
import {ForgeLandingActions} from "./forge-landing-actions";

export function TaskLanding() {
  const router=useRouter(),[query,setQuery]=useState("");
  const [recent,setRecent]=useState<TaskDetail[]>([]),[open,setOpen]=useState<TaskDetail[]>([]),[local,setLocal]=useState<TaskDetail[]>([]);
  const [references,setReferences]=useState<DiscoveryReferences>({categories:[],skills:[],localities:[]});
  const [locality,setLocality]=useState(""),[localLoading,setLocalLoading]=useState(false),[error,setError]=useState(""),[loading,setLoading]=useState(true),[retry,setRetry]=useState(0);
  useEffect(()=>{let active=true;void Promise.all([discoveryReferences(),discoverTasks(new URLSearchParams({pageSize:"3"})),discoverTasks(new URLSearchParams({status:"open",sort:"deadline",pageSize:"3"}))]).then(([refs,newest,available])=>{if(active){setReferences(refs);setRecent(newest.items.map(publicTaskView));setOpen(available.items.map(publicTaskView));setError("");}}).catch((cause:unknown)=>{if(active)setError(cause instanceof Error?cause.message:"Task discovery could not be loaded.");}).finally(()=>{if(active)setLoading(false);});return()=>{active=false};},[retry]);
  useEffect(()=>{const controller=new AbortController();queueMicrotask(()=>setLocalLoading(Boolean(locality)));if(locality)void discoverTasks(new URLSearchParams({status:"open",locality,pageSize:"2"}),controller.signal).then(page=>setLocal(page.items.map(publicTaskView))).catch((cause:unknown)=>{if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Local task results unavailable.");}).finally(()=>{if(!controller.signal.aborted)setLocalLoading(false);});return()=>controller.abort();},[locality]);
  const groups=references.categories.filter(category=>references.categories.some(child=>child.parentId===category.id));
  function submit(event:FormEvent){event.preventDefault();router.push(`/tasks/browse${query.trim()?`?q=${encodeURIComponent(query.trim())}`:""}`);}
  return <PublicShell><div className="task-page">
    <section className="task-hero"><div className="page-container task-hero__grid"><div><p className="section-kicker">FORGE · Task &amp; Skill Marketplace</p><h1>Find Help for Small, Specific Problems.</h1><p>Post a focused digital task, or discover practical opportunities you can solve with the skills you already have.</p>
      <form className="task-search" onSubmit={submit}><label className="sr-only" htmlFor="task-landing-search">Search tasks, skills, or problems</label><Icon name="search"/><input id="task-landing-search" value={query} onChange={event=>setQuery(event.target.value)} placeholder="Search tasks, skills, or problems"/><button type="submit">Search tasks</button></form>
      <ForgeLandingActions/>
    </div><aside className="task-hero__preview" aria-label="Open opportunity preview"><span>Open opportunities</span>{open.slice(0,2).map(task=><Link key={task.id} href={`/tasks/${task.id}`}><strong>{task.title}</strong><small>{task.skills.join(" · ")} · {Number.isFinite(task.budget)?`PKR ${task.budget.toLocaleString("en-PK")}`:"Budget not specified"}</small><Icon name="arrow" size={18}/></Link>)}{!loading&&!error&&!open.length&&<p>No open opportunities are recorded.</p>}<Link href="/tasks/browse?sort=deadline&amp;status=open">See deadline-first results</Link></aside></div></section>
    {loading&&<p className="page-container" role="status">Loading marketplace tasks…</p>}
    {error&&<div className="page-container" role="alert"><p>{error}</p><button type="button" onClick={()=>setRetry(value=>value+1)}>Retry</button></div>}
    <section className="task-category-section"><div className="page-container"><div className="task-section-heading"><div><p className="section-kicker">Explore by expertise</p><h2>Start with a task category</h2></div><Link href="/tasks/browse">View all tasks <Icon name="arrow" size={17}/></Link></div><div className="task-category-grid">{groups.map(category=><Link key={category.id} href={`/tasks/browse?category=${category.slug}`}><strong>{category.name}</strong><span>Browse tasks</span><Icon name="chevron" size={18}/></Link>)}</div></div></section>
    <TaskSection kicker="New opportunities" title="Recently posted tasks" href="/tasks/browse" tasks={recent} showEmpty={!loading&&!error}/>
    <section className="task-split-section"><div className="page-container"><div className="task-split__intro"><p className="section-kicker">Available now</p><h2>Open opportunities</h2><p>Specific outcomes, clear compensation, and a deadline you can evaluate before opening the full task.</p><Link className="button button--primary" href="/tasks/browse?status=open">Browse open tasks</Link></div><div className="task-list">{open.map(task=><TaskCard key={task.id} task={task} compact/>)}{!loading&&!error&&!open.length&&<p>No open opportunities are recorded.</p>}</div></div></section>
    <section className="task-local-section"><div className="page-container"><div className="task-section-heading"><div><p className="section-kicker">Recorded locality</p><h2>Tasks by locality</h2><p>Select a recorded locality. No location or distance is inferred.</p><label>Locality <select value={locality} onChange={event=>{setLocality(event.target.value);setLocal([]);}}><option value="">Choose locality</option>{references.localities.map(item=><option key={item.id} value={item.id}>{item.name}</option>)}</select></label></div>{locality&&<Link href={`/tasks/browse?status=open&locality=${locality}`}>See matching tasks</Link>}</div><div className="task-grid task-grid--two">{local.map(task=><TaskCard key={task.id} task={task}/>)}{localLoading?<p role="status">Loading locality tasks…</p>:!locality?<p>No locality selected.</p>:!local.length&&<p>No matching recorded opportunities.</p>}</div></div></section>
    <section className="task-owner-cta"><div className="page-container"><div><p className="section-kicker">Need a useful outcome?</p><h2>Have a specific problem to solve?</h2><p>Post a focused task and describe what a successful result should look like.</p></div><ForgeLandingActions publisherOnly/></div></section>
  </div></PublicShell>;
}
function TaskSection({kicker,title,href,tasks,showEmpty}:{kicker:string;title:string;href:string;tasks:TaskDetail[];showEmpty:boolean}){return <section className="task-content-section"><div className="page-container"><div className="task-section-heading"><div><p className="section-kicker">{kicker}</p><h2>{title}</h2></div><Link href={href}>View all <Icon name="arrow" size={17}/></Link></div><div className="task-grid">{tasks.map(task=><TaskCard key={task.id} task={task}/>)}{showEmpty&&!tasks.length&&<p>No published tasks are available.</p>}</div></div></section>;}
