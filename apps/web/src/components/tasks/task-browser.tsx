"use client";
import "./task-discovery.css";
import { FormEvent, useEffect, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { discoverTasks, discoveryReferences, publicTaskView, type DiscoveryPage, type DiscoveryReferences } from "@/services/task-discovery";
import { TaskDiscoveryInsights } from "./task-discovery-insights";
import {
  type TaskQuery,
  type TaskSort,
} from "@/types/tasks";
import { Breadcrumb, PublicShell } from "@/components/public/public-shell";
import { Icon } from "@/components/public/icons";
import {EmptyState} from "@/components/system/async-state";
import { TaskCard } from "./task-card";

const sorts: TaskSort[] = ["newest", "deadline", "budget-high", "budget-low"];
export function TaskBrowser() {
  const params = useSearchParams(), pathname=usePathname(), router=useRouter(), closeRef=useRef<HTMLButtonElement>(null);
  const queryString=params.toString();
  const [search,setSearch]=useState(params.get("q")??"");
  const [filtersOpen,setFiltersOpen]=useState(false);
  const [result,setResult]=useState<DiscoveryPage|null>(null);
  const [references,setReferences]=useState<DiscoveryReferences>({categories:[],skills:[],localities:[]});
  const [error,setError]=useState("");
  const [loading,setLoading]=useState(true);
  const [retry,setRetry]=useState(0);
  useEffect(()=>{void discoveryReferences().then(setReferences).catch((cause:unknown)=>setError(cause instanceof Error?cause.message:"Filters could not be loaded."));},[]);
  useEffect(()=>{
    const controller=new AbortController();
    queueMicrotask(()=>{setLoading(true);setError("");});
    void discoverTasks(new URLSearchParams(queryString),controller.signal).then(setResult).catch((cause:unknown)=>{if(!controller.signal.aborted)setError(cause instanceof Error?cause.message:"Tasks could not be loaded.");}).finally(()=>{if(!controller.signal.aborted)setLoading(false);});
    return()=>controller.abort();
  },[queryString,retry]);
  const category=params.get("category")??undefined, status=params.get("status")??undefined,
    sort=sorts.includes(params.get("sort") as TaskSort)?params.get("sort") as TaskSort:"newest",
    skills=(params.get("skills")??"").split(",").filter(Boolean),
    budget=params.get("budget") as TaskQuery["budget"]||undefined,
    deadline=params.get("deadline") as TaskQuery["deadline"]||undefined,
    arrangement=params.get("arrangement")??undefined,locality=params.get("locality")??undefined;
  const items=(result?.items??[]).map(publicTaskView);
  const activeCount=[category,status,budget,params.get("minBudget"),params.get("maxBudget"),deadline,arrangement,locality,...skills].filter(Boolean).length;
  useEffect(() => {
    if (!filtersOpen) return;
    document.body.style.overflow = "hidden";
    closeRef.current?.focus();
    const close = (event: KeyboardEvent) =>
      event.key === "Escape" && setFiltersOpen(false);
    window.addEventListener("keydown", close);
    return () => {
      document.body.style.overflow = "";
      window.removeEventListener("keydown", close);
    };
  }, [filtersOpen]);
  function update(changes: Record<string, string | undefined>) {
    const next = new URLSearchParams(params.toString());
    Object.entries(changes).forEach(([key, value]) =>
      value ? next.set(key, value) : next.delete(key),
    );
    if (!Object.prototype.hasOwnProperty.call(changes, "page")) next.delete("page");
    router.push(`${pathname}${next.size ? `?${next}` : ""}`);
  }
  function submit(event: FormEvent) {
    event.preventDefault();
    update({ q: search.trim() || undefined });
  }
  function clearAll() {
    setSearch("");
    router.push(pathname);
    setFiltersOpen(false);
  }
  function toggleSkill(skill: string) {
    const next = skills.includes(skill)
      ? skills.filter((value) => value !== skill)
      : [...skills, skill];
    update({ skills: next.length ? next.join(",") : undefined });
  }
  return (
    <PublicShell>
      <div className="task-browse">
        <div className="page-container">
          <Breadcrumb current="Browse Tasks" />
          <header className="task-browse__header">
            <p className="section-kicker">Task &amp; Soft Skills Marketplace</p>
            <h1>Browse Tasks</h1>
            <p>
              Compare focused problems by required skills, compensation,
              deadline, and availability.
            </p>
          </header>
          <form className="task-search task-search--browse" onSubmit={submit}>
            <label className="sr-only" htmlFor="browse-task-search">
              Search tasks
            </label>
            <Icon name="search" />
            <input
              id="browse-task-search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Search tasks, skills, or problems"
            />
            <button type="submit">Search</button>
          </form>
          <div className="task-toolbar">
            <button
              className="task-filter-trigger"
              type="button"
              aria-expanded={filtersOpen}
              onClick={() => setFiltersOpen(true)}
            >
              Filters{activeCount ? ` (${activeCount})` : ""}
            </button>
            <p aria-live="polite">
              <strong>{loading||error?"—":result?.total??0}</strong>{" "}
              {result?.total === 1 ? "task" : "tasks"}
            </p>
            <label>
              Sort by
              <select
                value={sort}
                onChange={(event) =>
                  update({
                    sort:
                      event.target.value === "newest"
                        ? undefined
                        : event.target.value,
                  })
                }
              >
                <option value="newest">Newest</option>
                <option value="deadline">Deadline</option>
                <option value="budget-high">Budget: High to Low</option>
                <option value="budget-low">Budget: Low to High</option>
              </select>
            </label>
          </div>
          <TaskDiscoveryInsights query={queryString}/>
          {activeCount > 0 && (
            <div className="task-active-filters">
              <span>Active filters</span>
              {category && (
                <Chip
                  label={references.categories.find(item=>item.slug===category||item.id===category)?.name??category}
                  remove={() => update({ category: undefined })}
                />
              )}{" "}
              {status && (
                <Chip
                  label={status.replaceAll("-", " ")}
                  remove={() => update({ status: undefined })}
                />
              )}{" "}
              {skills.map((skill) => (
                <Chip
                  key={skill}
                  label={references.skills.find(item=>item.slug===skill||item.id===skill)?.name??skill}
                  remove={() => toggleSkill(skill)}
                />
              ))}
              {budget && (
                <Chip
                  label={budget.replaceAll("-", " ")}
                  remove={() => update({ budget: undefined })}
                />
              )}{" "}
              {deadline && (
                <Chip
                  label={deadline.replaceAll("-", " ")}
                  remove={() => update({ deadline: undefined })}
                />
              )}{" "}
              {arrangement && (
                <Chip
                  label="Remote"
                  remove={() => update({ arrangement: undefined })}
                />
              )}{" "}
              {locality && (
                <Chip
                  label={locality}
                  remove={() => update({ locality: undefined })}
                />
              )}
              <button type="button" onClick={clearAll}>
                Clear all
              </button>
            </div>
          )}
          <div className="task-browse__layout">
            <button
              className={`task-filter-scrim${filtersOpen ? " is-open" : ""}`}
              type="button"
              aria-label="Close filters"
              onClick={() => setFiltersOpen(false)}
            />
            <aside
              className={`task-filters${filtersOpen ? " is-open" : ""}`}
              aria-label="Task filters"
            >
              <div className="task-filters__title">
                <h2>Refine tasks</h2>
                <button
                  ref={closeRef}
                  type="button"
                  aria-label="Close filters"
                  onClick={() => setFiltersOpen(false)}
                >
                  <Icon name="close" />
                </button>
              </div>
              <label>
                Category
                <select
                  value={category ?? ""}
                  onChange={(event) =>
                    update({ category: event.target.value || undefined })
                  }
                >
                  <option value="">All categories</option>
                  {references.categories.map((value) => (
                    <option
                      key={value.id}
                      value={value.slug}
                    >
                      {value.parentId ? "— " : ""}{value.name}
                    </option>
                  ))}
                </select>
              </label>
              <fieldset>
                <legend>Required skills</legend>
                <div className="task-skill-options">
                  {references.skills.map((skill) => (
                    <label key={skill.id}>
                      <input
                        type="checkbox"
                        checked={skills.includes(skill.id)}
                        onChange={() => toggleSkill(skill.id)}
                      />
                      <span>{skill.name}</span>
                    </label>
                  ))}
                </div>
              </fieldset>
              <label>
                Task status
                <select
                  value={status ?? ""}
                  onChange={(event) =>
                    update({ status: event.target.value || undefined })
                  }
                >
                  <option value="">All public statuses</option>
                  <option value="open">Open</option>
                  <option value="reviewing">Under review</option>
                  <option value="in-progress">In progress</option>
                  <option value="closed">Closed</option>
                  <option value="expired">Expired</option>
                </select>
              </label>
              <label>
                Budget range
                <select
                  value={budget ?? ""}
                  onChange={(event) =>
                    update({ budget: event.target.value || undefined })
                  }
                >
                  <option value="">Any budget</option>
                  <option value="under-5000">Under PKR 5,000</option>
                  <option value="5000-10000">PKR 5,000–10,000</option>
                  <option value="over-10000">Over PKR 10,000</option>
                </select>
              </label>
              <label>Minimum budget (PKR)
                <input key={`min-${queryString}`} type="number" min="0" step="0.01" defaultValue={params.get("minBudget")??""} onBlur={event=>{if(event.target.value!==(params.get("minBudget")??""))update({minBudget:event.target.value||undefined});}}/>
              </label>
              <label>Maximum budget (PKR)
                <input key={`max-${queryString}`} type="number" min="0" step="0.01" defaultValue={params.get("maxBudget")??""} onBlur={event=>{if(event.target.value!==(params.get("maxBudget")??""))update({maxBudget:event.target.value||undefined});}}/>
              </label>
              <label>
                Deadline
                <span className="sr-only">Filter by deadline range</span>
                <select
                  value={deadline ?? ""}
                  onChange={(event) =>
                    update({ deadline: event.target.value || undefined })
                  }
                >
                  <option value="">Any deadline</option>
                  <option value="7-days">Within 7 days</option>
                  <option value="30-days">Within 30 days</option>
                  <option value="later">Later than 30 days</option>
                </select>
              </label>
              <label>
                Work arrangement
                <select
                  value={arrangement ?? ""}
                  onChange={(event) =>
                    update({ arrangement: event.target.value || undefined })
                  }
                >
                  <option value="">All arrangements</option>
                  <option value="remote">Remote</option><option value="local">Local</option><option value="hybrid">Hybrid</option>
                </select>
              </label>
              <label>
                Owner locality
                <select
                  value={locality ?? ""}
                  onChange={(event) =>
                    update({
                      locality: event.target.value.toLowerCase() || undefined,
                    })
                  }
                >
                  <option value="">All localities</option>
                  {references.localities.map((value) => (
                    <option key={value.id} value={value.slug}>{value.name}</option>
                  ))}
                </select>
              </label>
              <div className="task-filter-actions">
                <button
                  className="button button--secondary"
                  type="button"
                  onClick={clearAll}
                >
                  Clear filters
                </button>
                <button
                  className="button button--primary"
                  type="button"
                  onClick={() => setFiltersOpen(false)}
                >
                  Apply filters
                </button>
              </div>
            </aside>
            <main className="task-results">
              {loading ? <p role="status">Loading tasks…</p> : error ? <div role="alert"><p>{error}</p><button type="button" onClick={()=>setRetry(value=>value+1)}>Retry</button></div> : items.length ? (
                <>
                  <div className="task-list">
                    {items.map((task) => (
                      <TaskCard key={task.id} task={task} />
                    ))}
                  </div>
                  <nav aria-label="Task result pages">
                    {(result?.page??1)>1&&<button className="button button--secondary" type="button" onClick={()=>update({page:String((result?.page??1)-1)})}>Previous</button>}
                    <span> Page {result?.page??1} </span>
                    {result?.hasMore&&<button className="button button--secondary task-load-more" type="button" onClick={()=>update({page:String((result?.page??1)+1)})}>Next tasks</button>}
                  </nav>
                </>
              ) : (
                <EmptyState title="No Tasks Found" description="No tasks currently match your selected filters. Try changing your search criteria." actions={[{label:"Clear Filters",onClick:clearAll,variant:"primary"},{label:"Explore Other Tasks",href:"/tasks",variant:"secondary"}]} />
              )}
            </main>
          </div>
        </div>
      </div>
    </PublicShell>
  );
}
function Chip({ label, remove }: { label: string; remove: () => void }) {
  return (
    <span>
      {label}
      <button
        type="button"
        aria-label={`Remove ${label} filter`}
        onClick={remove}
      >
        ×
      </button>
    </span>
  );
}
