"""FORGE adapter for server-scoped persisted records. No DB, business writes or people ranking."""
from collections import Counter, defaultdict
from datetime import datetime
from decimal import Decimal
import json
from typing import Any, Literal
import numpy as np
import pandas as pd
from pydantic import BaseModel, ConfigDict, Field, model_validator
from .forge_skill_identity import skill_declarations
from .intelligence_statistics import describe, histogram, frequencies, finite, ratio, funnel, correlation, period_change
from .marketplace_intelligence import IntelligenceRequest, analyze_intelligence
from .reuse_resale import series as covered_series, duration
from .trove_commercial import stamp, unique
from .geography import regional_distribution


class ForgeIntelligenceRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")
    role: Literal["publisher", "solver"]
    start: datetime
    end: datetime
    observedThrough: datetime
    frequency: Literal["daily", "weekly", "monthly"] = "daily"
    mySkills: bool = False
    tasks: list[dict[str, Any]] = Field(default_factory=list, max_length=2000)
    events: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    assignments: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    personalProposals: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    reviews: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    ownSkills: list[dict[str, str]] = Field(default_factory=list, max_length=200)
    collection: list[dict[str, Any]] = Field(min_length=1, max_length=1)

    @model_validator(mode="after")
    def bounds(self):
        if any(x.tzinfo is None for x in [self.start, self.end, self.observedThrough]) or not 0 < (self.end-self.start).total_seconds() <= 366*86400:
            raise ValueError("Timezone-aware bounded reporting period required")
        if self.role == "solver" and self.events:
            raise ValueError("Solver opportunities cannot consume private publisher engagement")
        if sum(len(t.get("proposals") or []) for t in self.tasks) > 20000:
            raise ValueError("Bounded complete proposal source required")
        if stamp(self.collection[0].get("startedAt")) is None:
            raise ValueError("Actual shared collection start required")
        return self


def distribution(values):
    return {"statistics": describe(values), "histogram": histogram(values)}


def positive(value):
    value = finite(value)
    return value if value is not None and value > 0 else None


def comparable_key(t):
    """Exact known structured cohort; no text inference, mixing units, or missing-as-match."""
    dimensions = [t.get(k) for k in ("categoryId", "currency", "budgetType", "arrangement", "experience", "duration")]
    skills = sorted(skill_declarations({"skillDeclarations": t.get("skills", [])}))
    if not all(isinstance(v, str) and v.strip() for v in dimensions) or not skills or t.get("budgetType") not in {"fixed", "hourly"} or not isinstance(t.get("scope",{}),dict):
        return None
    # Remote tasks do not acquire an arbitrary location; local/hybrid comparables require it.
    location = None if t["arrangement"] == "remote" else t.get("locationId")
    if t["arrangement"] != "remote" and not location:
        return None
    return json.dumps([dimensions, skills, location, t.get("scope", {})], sort_keys=True, ensure_ascii=False)


def analyze_forge_intelligence(p: ForgeIntelligenceRequest):
    start, end, observed = p.start, p.end, min(p.end, p.observedThrough)
    collection = stamp(p.collection[0]["startedAt"])
    within = lambda value: (d := stamp(value)) is not None and start <= d < observed
    known = [t for t in unique(p.tasks) if stamp(t.get("publishedAt")) and stamp(t["publishedAt"]) < observed]
    own_skills = skill_declarations({"skillDeclarations": p.ownSkills})
    declarations = {str(t["id"]): skill_declarations({"skillDeclarations": t.get("skills", [])}) for t in known}
    if p.mySkills and p.role == "solver":
        known = [t for t in known if own_skills.keys() & declarations[str(t["id"])].keys()]
    # Private participant tasks never become marketplace opportunities or public statistics.
    tasks = known if p.role == "publisher" else [t for t in known if t.get("isPublic") and not t.get("isOwner")]
    ids = {str(t["id"]) for t in tasks}
    known_ids = {str(t["id"]) for t in known}
    cohort = [t for t in tasks if within(t.get("publishedAt"))]
    cohort_ids = {str(t["id"]) for t in cohort}
    open_tasks = [t for t in cohort if t.get("status") in {"published", "receiving_proposals"} and not t.get("assignedAt") and (not t.get("deadline") or (stamp(t["deadline"]) and stamp(t["deadline"]) > p.observedThrough))]
    clean_proposals = {}
    for t in tasks:
        clean_proposals[str(t["id"])] = [r for r in unique(t.get("proposals") or []) if stamp(r.get("at")) and stamp(r["at"]) >= stamp(t["publishedAt"]) and stamp(r["at"]) < observed and r.get("status") in {"pending", "pending_confirmation", "accepted", "rejected", "withdrawn", "completed"}]
    proposals = [r | {"task_id": tid} for tid, rows in clean_proposals.items() for r in rows if within(r.get("at"))]
    by_task_events = defaultdict(list)
    for e in unique(p.events):
        if str(e.get("task_id")) in ids:
            by_task_events[str(e["task_id"])].append(e)

    def engagement(events, identifier="aggregate"):
        return analyze_intelligence(IntelligenceRequest(marketplace="forge", entityType="task", entityId=identifier,
            start=start, end=end, observedThrough=p.observedThrough, collectionStartedAt=collection, frequency=p.frequency,
            events=[{k:v for k,v in e.items() if k != "task_id"} for e in events]), include_temporal=False)

    events = [r for rows in by_task_events.values() for r in rows]
    audience = engagement(events) if p.role == "publisher" else None
    current_events = [e for e in events if within(e.get("occurredAt")) and stamp(e["occurredAt"]) >= collection]
    trends = {}
    if audience:
        for metric in ["impression", "listing_click", "detail_view"]:
            selected_events = [e for e in current_events if e["type"] == metric]
            trends[metric] = covered_series(selected_events, max(start, collection), observed, p.frequency)
            if audience["period"]["comparisonAvailable"] and p.frequency == "daily":
                previous = covered_series([e for e in events if e["type"] == metric], start-(end-start), start, "daily")["points"]
                for i, point in enumerate(trends[metric]["points"]):
                    point["previous"] = previous[i]["count"] if i < len(previous) else None
    labels = {}
    skill_rows = []
    for t in cohort:
        for key, label in declarations[str(t["id"])].items():
            labels.setdefault(key, label)
            skill_rows.append({"key":key,"category":t.get("category") or "Uncategorised", "id":str(t["id"])})
    label_counts=Counter(labels.values())
    labels={key:(f"{label} · {key}" if label_counts[label]>1 else label) for key,label in labels.items()}
    counts = Counter(r["key"] for r in skill_rows)
    top = sorted(counts, key=lambda k:(-counts[k], k))[:10]
    skill_counts = [{"key":k,"label":labels[k],"count":counts[k],"percentage":ratio(counts[k],len(cohort),subset=True)["value"]} for k in sorted(counts,key=lambda k:(-counts[k],k))]
    multi = [t for t in cohort if len(declarations[str(t["id"])]) >= 2]
    pair_matrix = np.zeros((len(top),len(top)), dtype=int)
    for t in cohort:
        present = np.array([k in declarations[str(t["id"])] for k in top],dtype=int)
        pair_matrix += np.outer(present,present)
    cooccurrence = {"status":"available" if len(multi)>=3 and len(top)>=2 else "insufficient_data", "labels":[labels[k] for k in top],
        "keys":top,"values":pair_matrix.tolist() if len(multi)>=3 else [],"taskCount":len(cohort),"multiSkillTasks":len(multi),"minimumMultiSkillTasks":3,
        "definition":"Distinct declared skill keys once per task; unordered pairs; symmetric counts; diagonal = tasks requesting that skill. Top ten skills only."}
    cross = pd.crosstab(pd.Series([r["key"] for r in skill_rows if r["key"] in top],dtype="object",name="skill"),
                        pd.Series([r["category"] for r in skill_rows if r["key"] in top],dtype="object",name="category"))
    category_order=[name for name,_ in Counter(r["category"] for r in skill_rows).most_common(10)]
    cross = cross.reindex(index=[key for key in top if key in cross.index],columns=[name for name in category_order if name in cross.columns],fill_value=0)
    skills = {"frequencies":skill_counts,"cooccurrence":cooccurrence,"categories":{"labels":[labels[key] for key in cross.index],"keys":list(cross.index),"columns":list(cross.columns),"values":cross.values.tolist()},
        "trend":covered_series([{"occurredAt":t["publishedAt"]} for t in cohort if declarations[str(t["id"])]],start,observed,p.frequency),
        "supply":{"status":"unavailable","reason":"Declared profile skills and free-text availability do not establish eligible currently available workforce capacity."}}

    # Descriptive advertised distributions are deliberately distinct from strict comparable cohorts.
    budget_groups = defaultdict(list)
    for t in cohort:
        if positive(t.get("budget")) is not None and t.get("budgetType") in {"fixed","hourly"} and isinstance(t.get("currency"),str) and len(t["currency"])==3:
            budget_groups[(t["currency"],t["budgetType"])].append(t)
    budgets = []
    for (currency,basis), group in sorted(budget_groups.items()):
        by_category=defaultdict(list)
        for t in group:by_category[t.get("category") or "Uncategorised"].append(t["budget"])
        budgets.append({"label":f"{currency} · {basis}","currency":currency,"basis":basis,**distribution([t["budget"] for t in group]),
            "categories":[{"label":k,"statistics":describe(v),"status":"available" if len(v)>=5 else "insufficient_data"} for k,v in sorted(by_category.items())]})
    strict = defaultdict(list)
    for t in cohort:
        key=comparable_key(t)
        if key and positive(t.get("budget")) is not None:strict[key].append(t)
    table=[]
    task_stats={}
    for t in tasks:
        tid=str(t["id"]); prs=clean_proposals[tid]
        current=[r for r in prs if within(r.get("at"))]
        key=comparable_key(t)
        peers=[r for r in strict.get(key,[]) if str(r["id"])!=tid] if key else []
        stats=describe([r["budget"] for r in peers])
        a=engagement(by_task_events[tid],tid) if audience else None
        count=len(current)
        task_stats[tid]={"engagement":a,"proposalCount":count}
        table.append({"id":tid,"title":t.get("title"),"status":t.get("status"),"categoryId":t.get("categoryId"),"category":t.get("category"),
            "skills":[{"key":k,"label":v} for k,v in declarations[tid].items()],"publishedAt":t.get("publishedAt"),"deadline":t.get("deadline"),
            "budget":finite(t.get("budget")),"currency":t.get("currency"),"basis":t.get("budgetType"),"arrangement":t.get("arrangement"),
            "ageDays":duration(t.get("publishedAt"),p.observedThrough.isoformat()),"isOpen":tid in {str(x["id"]) for x in open_tasks},
            "proposals":count,"allRecordedProposals":len(prs),"uniqueApplicants":len({r["applicant"] for r in current if r.get("applicant")}),
            "engagement":None if a is None else {k:a[k] for k in ["totals","uniqueIdentifiableViewers","associatedClicks","ctr"]},
            "proposalViewRatio":ratio(count,a["totals"]["detail_view"]) if a else None,
            "benchmark":{"status":"available" if len(peers)>=5 else "insufficient_data","minimum":5,"statistics":stats,"definition":"Other publication-cohort tasks with exact category, full declared skill set, scope fields, arrangement, experience, duration, currency and compensation basis; local/hybrid also exact recorded location."}})
    resolved=[r for r in proposals if r["status"] in {"accepted","completed","rejected"}]
    selected=[r for r in resolved if r["status"] in {"accepted","completed"}]
    progression = funnel([{"label":"Published tasks","count":len(cohort)},
        {"label":"Received a proposal","count":sum(bool(clean_proposals[str(t['id'])]) for t in cohort)},
        {"label":"Assigned","count":sum(bool(t.get("assignedAt")) for t in cohort)},
        {"label":"Work submitted","count":sum(bool(t.get("firstSubmission")) for t in cohort)},
        {"label":"Completed","count":sum(bool(t.get("completedAt")) for t in cohort)}],linked=True,cohort="selected publication-cohort task IDs",unit="tasks")
    proposal_summary={"submitted":len(proposals),"uniqueApplicants":len({r["applicant"] for r in proposals if r.get("applicant")}),"active":sum(r["status"] in {"pending","pending_confirmation"} for r in proposals),
        "selected":len(selected),"resolved":len(resolved),"selectionRate":ratio(len(selected),len(resolved),subset=True),"statuses":frequencies([r["status"] for r in proposals])["groups"],
        "activity":covered_series([{"occurredAt":r["at"]} for r in proposals],start,observed,p.frequency),"progression":progression,
        "definition":"Distinct submitted proposal records in the event period. Selected=accepted/completed; resolved=selected+rejected; pending and withdrawn excluded from selection-rate denominator. Progression uses separate linked publication-cohort task IDs."}
    durations=defaultdict(list)
    duration_categories=defaultdict(list)
    for t in tasks:
        prs=clean_proposals[str(t["id"])];first=min((stamp(r["at"]) for r in prs),default=None)
        for name,begin,finish in [("Publication to first proposal",t.get("publishedAt"),first.isoformat() if first else None),
            ("Publication to assignment",t.get("publishedAt"),t.get("assignedAt")),("Assignment to completion",t.get("assignedAt"),t.get("completedAt")),("Publication to completion",t.get("publishedAt"),t.get("completedAt"))]:
            value=duration(begin,finish)
            if value is not None and within(finish):
                durations[name].append(value)
                if name=="Publication to completion":duration_categories[t.get("category") or "Uncategorised"].append(value)
        if not t.get("completedAt") and t.get("status") not in {"completed","cancelled","closed","expired"}:
            value=duration(t.get("publishedAt"),p.observedThrough.isoformat())
            if value is not None:durations["Current unresolved task age"].append(value)
    duration_names=["Publication to first proposal","Publication to assignment","Assignment to completion","Publication to completion","Current unresolved task age"]
    duration_output={"groups":[{"label":n,**distribution(durations[n])} for n in duration_names],"categories":[{"label":k,"statistics":describe(v)} for k,v in sorted(duration_categories.items())],
        "definition":"Days; event-ending timestamps in the selected period. Completion requires persisted completed task/assignment/outcome. Missing endpoints excluded, never replaced with today. Current unresolved age is a separate current snapshot. Completed durations exclude unresolved tasks (selection bias)."}
    matrix_points=[]
    if audience:
        categories=defaultdict(list)
        for t in table:
            views=t["engagement"]["totals"]["detail_view"]
            if views>=30 and t["proposalViewRatio"]["value"] is not None:
                categories[t["categoryId"]].append(t)
        for group in categories.values():
            if len(group)<4 or len({t["proposalViewRatio"]["value"] for t in group})<2 or len({t["engagement"]["totals"]["detail_view"] for t in group})<2:continue
            mx=float(np.median([t["engagement"]["totals"]["detail_view"] for t in group]));my=float(np.median([t["proposalViewRatio"]["value"] for t in group]))
            for t in group:
                x=t["engagement"]["totals"]["detail_view"];y=t["proposalViewRatio"]["value"]
                matrix_points.append({"id":t["id"],"label":t["title"],"x":x,"y":y,"size":t["uniqueApplicants"],"segment":f"{'High' if x>=mx else 'Low'} visibility / {'high' if y>=my else 'low'} response activity","xMedian":mx,"yMedian":my})
    paired=[]
    for (currency,basis), group in sorted(budget_groups.items()):
        categories=defaultdict(list)
        for t in group:categories[t.get("categoryId")].append(t)
        for category,grouped in categories.items():
            for name,xy in [("Budget / proposal activity",[(t["budget"],len(clean_proposals[str(t["id"])])) for t in grouped]),
                ("Publication age / proposal activity",[(duration(t["publishedAt"],observed.isoformat()),len(clean_proposals[str(t["id"])])) for t in grouped])]:
                result=correlation(xy) if len(xy)>=20 else {"status":"insufficient_data","count":len(xy),"value":None}
                paired.append({"label":f"{currency} · {basis} · {grouped[0].get('category')} · {name}","statistics":result,"points":[{"x":finite(x),"y":finite(y)} for x,y in xy] if result["status"]=="available" else [],"minimum":20})
    if audience:
        xy=[(t["engagement"]["totals"]["detail_view"],t["proposals"]) for t in table]
        result=correlation(xy) if len(xy)>=20 else {"status":"insufficient_data","count":len(xy),"value":None}
        paired.append({"label":"Visibility / proposal activity (selected tasks)","statistics":result,"points":[{"x":x,"y":y} for x,y in xy] if result["status"]=="available" else [],"minimum":20})
    # Canonical task location only; remote opportunities are not assigned to publisher/visitor cities.
    def geography(rows):
        return regional_distribution([{"locationId":t.get("locationId"),"label":t.get("location"),"level":"city"} for t in rows if t.get("arrangement")!="remote"],location_kind="task",minimum=5)
    geography_output={"published":geography(cohort),"open":geography(open_tasks),"completed":geography([t for t in tasks if within(t.get("completedAt"))]),
        "remoteTasks":sum(t.get("arrangement")=="remote" for t in cohort),"definition":"Recorded task location, not publisher residence or visitor geography. Remote tasks shown separately; city cells below five withheld."}
    assignments=[a for a in unique(p.assignments) if str(a.get("task_id")) in known_ids]
    personal_proposals=[r for r in unique(p.personalProposals) if str(r.get("task_id")) in known_ids and within(r.get("at"))]
    pr_resolved=[r for r in personal_proposals if r.get("status") in {"accepted","completed","rejected"}]
    pr_selected=[r for r in pr_resolved if r["status"] in {"accepted","completed"}]
    task_lookup={str(t["id"]):t for t in known}
    completed=[a for a in assignments if a.get("status")=="completed" and task_lookup[str(a["task_id"])].get("status")=="completed" and within(a.get("completedAt")) and duration(a.get("assignedAt"),a.get("completedAt")) is not None]
    compensation=[]
    for currency,basis in sorted({(a.get("currency"),task_lookup[str(a["task_id"])].get("budgetType")) for a in assignments if isinstance(a.get("currency"),str) and task_lookup[str(a["task_id"])].get("budgetType") in {"fixed","hourly"}}):
        matching=[a for a in assignments if a.get("currency")==currency and task_lookup[str(a["task_id"])].get("budgetType")==basis]
        agreed=[a["agreed"] for a in matching if within(a.get("assignedAt")) and positive(a.get("agreed")) is not None]
        confirmed=[a for a in completed if a in matching and a.get("paymentState")=="sandbox_confirmed" and a.get("paymentCurrency")==currency and positive(a.get("agreed")) is not None and finite(a.get("paymentMinor")) is not None and Decimal(str(a["agreed"]))*100==Decimal(str(a["paymentMinor"]))]
        compensation.append({"label":f"{currency} · {basis}","agreed":describe(agreed),"agreedTotal":float(sum((Decimal(str(v)) for v in agreed),Decimal(0))),"confirmedCount":len(confirmed),"sandboxConfirmedAmount":float(sum((Decimal(str(a["paymentMinor"])) for a in confirmed),Decimal(0))/100)})
    ratings=[r["rating"] for r in unique(p.reviews) if str(r.get("task_id")) in known_ids and within(r.get("at")) and finite(r.get("rating")) in {1,2,3,4,5}]
    personal={"submitted":len(personal_proposals),"resolved":len(pr_resolved),"selected":len(pr_selected),"selectionRate":ratio(len(pr_selected),len(pr_resolved),subset=True),
        "statuses":frequencies([r["status"] for r in personal_proposals])["groups"],"assigned":sum(within(a.get("assignedAt")) for a in assignments),"completed":len(completed),
        "activeAssignments":sum(a.get("status")=="active" for a in assignments),"compensation":compensation,"ratings":{"count":len(ratings),"average":float(np.mean(ratings)) if ratings else None,"distribution":[{"label":str(i),"count":ratings.count(i)} for i in range(1,6)]},
        "proposalTrend":covered_series([{"occurredAt":r["at"]} for r in personal_proposals],start,observed,p.frequency),
        "completionTrend":covered_series([{"occurredAt":a["completedAt"]} for a in completed],start,observed,p.frequency),
        "definition":"Only this authenticated participant. Selection denominator=accepted/completed/rejected submitted proposals; pending and withdrawn excluded. Assignment events use assignedAt, completions use completedAt. Confirmed amounts use the completion cohort and current matching Sandbox payment state; no payout, transfer or live settlement claim."}
    observations=[]
    def insight(rule,title,message,n,minimum,calculation):
        observations.append({"ruleId":rule,"title":title,"message":message,"observationCount":n,"minimum":minimum,"period":{"start":start.isoformat(),"endExclusive":end.isoformat()},"scope":p.role,"calculation":calculation})
    if len(cohort)>=5 and skill_counts:
        top_skill=skill_counts[0]
        insight("forge.requested-skill-v1","Most frequently requested declared skill",f"{top_skill['label']} occurs in {top_skill['count']} of {len(cohort)} publication-cohort tasks. This does not measure available workforce or guarantee work.",len(cohort),5,"Distinct task count per canonical declared skill key; descending frequency.")
    if len(open_tasks)>=5:
        insight("forge.open-opportunities-v1","Recorded open opportunities",f"{len(open_tasks)} tasks in this publication cohort currently accept proposals. Budgets and requirements remain task-specific.",len(open_tasks),5,"Published/receiving_proposals; deadline not passed; no assignment.")
    if audience:observations.extend(audience["insights"])
    if not observations:insight("forge.minimum-v1","More observations needed","The selected population is too small for additional descriptive recommendations.",len(cohort),5,"At least five eligible publication-cohort tasks for supply/skill observations.")
    previous_count=sum(start-(end-start)<=stamp(t["publishedAt"])<start for t in tasks)
    return {"role":p.role,"period":{"start":start.isoformat(),"endExclusive":end.isoformat(),"timezone":"Asia/Karachi","incomplete":p.observedThrough<end},
        "historyStartedAt":min((stamp(t["publishedAt"]) for t in known),default=start).isoformat(),"collectionStartedAt":collection.isoformat(),
        "scope":{"publicationTasks":len(cohort),"selectedTasks":len(tasks),"openTasks":len(open_tasks),"previousPublicationTasks":previous_count,"publicationComparison":period_change(len(cohort),previous_count),"definition":"Skills/budgets/competition/opportunities use tasks published in the selected period. Publisher audience uses selected owned tasks and event dates, including older publications. Durations use their ending event date. Task status and opportunity availability are current snapshots."},
        "options":[{"id":t["id"],"title":t.get("title"),"categoryId":t.get("categoryId"),"category":t.get("category"),"skills":t.get("skills") or [],"locationId":t.get("locationId"),"location":t.get("location")} for t in tasks],
        "ownSkills":[{"key":k,"label":v} for k,v in own_skills.items()],"audience":audience,"trends":trends,
        "sources":{k:frequencies([e["source"] for e in current_events if e["type"]==k])["groups"] for k in ["impression","listing_click","detail_view"]} if audience else None,
        "saveMetrics":{"status":"unavailable","events":None,"current":None,"reason":"FORGE saved tasks use browser-local account storage. No durable save/unsave event or authoritative saved-task count exists; no migration approved."},
        "proposalViewRatio":ratio(len(proposals),audience["totals"]["detail_view"]) if audience else None,
        "attributedProposalConversion":{"status":"unavailable","value":None,"reason":"No reliable proposal-to-shared-visitor linkage is persisted; independent proposal/view activity can exceed 100%."},
        "tasks":table,"skills":skills,"budgets":budgets,"proposals":proposal_summary if audience else None,"duration":duration_output,
        "competition":{"statistics":describe([len(clean_proposals[str(t["id"])]) for t in open_tasks]),"histogram":histogram([len(clean_proposals[str(t["id"])]) for t in open_tasks]),"zeroProposalTasks":sum(not clean_proposals[str(t["id"])] for t in open_tasks),"definition":"Current eligible open tasks in the publication cohort; all recorded eligible submissions through observation time, including withdrawn separately from active. Age shown per task; exposure periods differ; this is not workforce supply or selection probability."},
        "matrix":{"status":"available" if matrix_points else "insufficient_data","points":matrix_points,"definition":"At least four same-category owned tasks, each with30views and varied view counts/activity ratios; category median boundaries. Y=independent proposal/view activity, not attributed conversion; bubble=unique observed applicants in period. No causal classification."},
        "correlations":paired,"geography":geography_output,"personal":personal,"insights":observations}
