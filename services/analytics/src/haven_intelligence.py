"""HAVEN natural-grain descriptive intelligence. No database, business writes or inferred impact."""
from collections import defaultdict
from datetime import datetime
from decimal import Decimal, InvalidOperation
from typing import Any, Literal
import numpy as np
import pandas as pd
from pydantic import BaseModel, ConfigDict, Field, model_validator
from .intelligence_statistics import describe, histogram, frequencies, finite, ratio, correlation, period_change
from .marketplace_intelligence import IntelligenceRequest, analyze_intelligence
from .reuse_resale import series
from .trove_commercial import stamp, unique
from .geography import regional_distribution


class HavenIntelligenceRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")
    role: Literal["organization", "resource"]
    start: datetime
    end: datetime
    observedThrough: datetime
    collectionStartedAt: datetime
    matchingEvaluatedAt: datetime | None = None
    frequency: Literal["daily", "weekly", "monthly"] = "daily"
    filters: dict[str, str] = Field(default_factory=dict)
    entities: list[dict[str, Any]] = Field(default_factory=list, max_length=2000)
    events: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    observations: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    matches: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    commercial: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)

    @model_validator(mode="after")
    def bounds(self):
        if any(d.tzinfo is None for d in (self.start, self.end, self.observedThrough, self.collectionStartedAt)) or not 0 < (self.end-self.start).total_seconds() <= 366*86400:
            raise ValueError("Timezone-aware period of at most 366 days required")
        if self.role == "resource" and (self.matches or self.commercial):
            raise ValueError("Resource reports cannot consume private organization matching populations")
        return self


ACTIVE = {"published", "approved", "matched", "allocated"}


def distribution(values):
    return {"statistics": describe(values), "histogram": histogram(values)}


def minor(value):
    """Money is integral minor units; never round invalid amounts into validity."""
    if isinstance(value, bool) or value is None:
        return None
    try:
        amount = Decimal(str(value))
        return int(amount) if amount.is_finite() and amount >= 0 and amount == amount.to_integral_value() else None
    except (InvalidOperation, ValueError, OverflowError):
        return None


def analyze_haven_intelligence(p: HavenIntelligenceRequest):
    start, end, observed = p.start, p.end, min(p.end, p.observedThrough)
    f = p.filters
    entities = unique(p.entities)
    options = [{k:e.get(k) for k in ("id", "title", "categoryId", "category", "unit", "locationId", "location")} for e in entities]
    def selected(e):
        return all(not f.get(k) or f[k] == "all" and k == "status" or str(e.get(field) or "") == f[k]
                   for k, field in (("entityId", "id"), ("category", "categoryId"), ("status", "status"), ("locationId", "locationId"), ("unit", "unit")))
    cohort = [e for e in entities if selected(e)]
    ids = {str(e["id"]) for e in cohort}
    def within(value):
        d = stamp(value)
        return d is not None and start <= d < observed
    # Identity keys never leave the protected analytical service.
    events = [e for e in unique(p.events) if str(e.get("entityId")) in ids]
    entity_type = "need" if p.role == "organization" else "resource"
    def engagement(rows, identifier="aggregate", temporal=False):
        return analyze_intelligence(IntelligenceRequest(marketplace="haven",entityType=entity_type,entityId=identifier,
            start=start,end=end,observedThrough=p.observedThrough,collectionStartedAt=p.collectionStartedAt,frequency=p.frequency,
            events=[{k:v for k,v in e.items() if k != "entityId"} for e in rows]), include_temporal=temporal)
    audience = engagement(events)
    current_events = [e for e in events if within(e.get("occurredAt")) and stamp(e["occurredAt"]) >= p.collectionStartedAt]
    trends = {}
    for metric in ("impression", "listing_click", "detail_view"):
        trends[metric] = series([e for e in current_events if e["type"] == metric],max(start,p.collectionStartedAt),observed,p.frequency)
        if audience["period"]["comparisonAvailable"] and p.frequency == "daily":
            previous = series([e for e in events if e["type"] == metric],start-(end-start),start,"daily")["points"]
            for i, point in enumerate(trends[metric]["points"]):
                point["previous"] = previous[i]["count"] if i < len(previous) else None
    records = {}
    for r in p.observations:
        if r.get("id") and r.get("kind"):
            records.setdefault((r["kind"],str(r["id"])),r)
    # Resource reports retain only the current participant's supplied observations;
    # selecting a resource narrows physical records by its actual resourceId.
    all_rows = [r for r in records.values() if (str(r.get("needId")) in ids if p.role == "organization" else
        not f.get("entityId") or str(r.get("resourceId")) == f["entityId"])]
    mechanism = f.get("mechanism")
    rows = [r for r in all_rows if within(r.get("confirmedAt") if r.get("kind") in ("financial","sponsorship") and r.get("state") == "sandbox_confirmed" else r.get("at"))
            and (not mechanism or r.get("mechanism") == mechanism)]
    def kind(name):
        return [r for r in rows if r["kind"] == name]
    claims, receipts = kind("contribution"), kind("receipt")
    finances, sponsors = kind("financial"), kind("sponsorship")
    confirmed = [r for r in finances if r.get("state") == "sandbox_confirmed" and minor(r.get("amountMinor")) is not None]
    funded = [r for r in sponsors if r.get("state") == "sandbox_confirmed" and minor(r.get("amountMinor")) is not None]
    def fresh(row):
        d = stamp(row.get("evaluatedAt"))
        return d is not None and 0 <= (p.observedThrough-d).total_seconds() <= 120
    matches = [m for m in unique(p.matches) if str(m.get("entityId")) in ids]
    commercial = [m for m in unique(p.commercial) if str(m.get("entityId")) in ids]
    live_native = [m for m in matches if fresh(m) and m.get("eligible") is True and m.get("pool") and m.get("unit") == m.get("needUnit") and finite(m.get("quantity")) is not None and finite(m["quantity"]) > 0]
    live_commercial = [m for m in commercial if fresh(m) and m.get("eligible") is True and finite(m.get("score")) is not None and 0 <= finite(m["score"]) <= 1]
    matching_fresh = p.matchingEvaluatedAt is not None and p.matchingEvaluatedAt.tzinfo is not None and 0 <= (p.observedThrough-p.matchingEvaluatedAt).total_seconds() <= 120 and all(fresh(m) for m in matches+commercial)
    groups = defaultdict(lambda:{"requested":0.,"received":0.,"allocated":0.,"needs":0})
    details, ages, invalid_quantities = [], [], 0
    for e in cohort:
        identifier = str(e["id"])
        published = stamp(e.get("publishedAt"))
        age = (p.observedThrough-published).total_seconds()/86400 if published and published <= p.observedThrough else None
        own_events = [x for x in events if str(x["entityId"]) == identifier]
        business = [r for r in rows if str(r.get("needId")) == identifier]
        native_pools = {}
        for m in live_native:
            if str(m["entityId"]) == identifier:
                native_pools[str(m["pool"])] = max(native_pools.get(str(m["pool"]),0),finite(m["quantity"]))
        native_supply = sum(native_pools.values()) if matching_fresh else None
        detail = {k:e.get(k) for k in ("id","title","categoryId","category","unit","status","priority","publishedAt","specifications","location")}
        detail.update(ageDays=age,engagement=engagement(own_events,identifier),contributions=sum(r["kind"]=="contribution" for r in business),
                      accepted=sum(r["kind"]=="contribution" and r.get("state") in ("approved","completed") for r in business),
                      nativeAvailable=native_supply,matchingPools=len(native_pools) if matching_fresh else None)
        if p.role == "organization":
            requested,received,allocated = [finite(e.get(k)) for k in ("requested","received","allocated")]
            valid = bool(e.get("categoryId") and str(e.get("unit") or "").strip() and None not in (requested,received,allocated) and 0 <= received <= allocated <= requested and requested > 0)
            if valid:
                outstanding = requested-received
                detail.update(requested=requested,received=received,allocated=allocated,outstanding=outstanding,
                    fulfillment=ratio(received,requested,subset=True),availabilityGap=None if native_supply is None else outstanding-native_supply,
                    coverage=None if native_supply is None else ratio(native_supply,outstanding),
                    flow=[{"label":"Confirmed received","count":received},{"label":"Outstanding allocation","count":allocated-received},{"label":"Unallocated","count":requested-allocated}])
                if published is not None and e.get("status") in ACTIVE | {"fulfilled"}:
                    g = groups[(str(e["categoryId"]),str(e["unit"]).strip().lower())]
                    g.update(category=e.get("category"),categoryId=e["categoryId"],unit=str(e["unit"]).strip().lower())
                    for key,value in (("requested",requested),("received",received),("allocated",allocated),("needs",1)):
                        g[key] += value
                if outstanding > 0 and e.get("status") in ACTIVE and age is not None:
                    ages.append(age)
                detail["segmentation"] = "Partially fulfilled" if 0 < received < requested else "Fully received" if received == requested else "Unresolved"
            else:
                invalid_quantities += 1
                detail.update(requested=None,received=None,allocated=None,outstanding=None,fulfillment={"status":"invalid_source","value":None},availabilityGap=None,coverage=None,flow=[])
        else:
            detail["available"] = finite(e.get("available"))
        details.append(detail)
    for g in groups.values():
        g.update(outstanding=g["requested"]-g["received"],fulfillment=ratio(g["received"],g["requested"],subset=True))
    def days(a,b):
        x,y = stamp(a),stamp(b)
        return (y-x).total_seconds()/86400 if x and y and y >= x else None
    durations = [d for r in receipts if (d:=days(r.get("startAt"),r.get("at"))) is not None]
    first_contribution = []
    for e in cohort:
        related = [stamp(r.get("at")) for r in all_rows if r["kind"] == "contribution" and str(r.get("needId")) == str(e["id"]) and stamp(r.get("at"))]
        first = min(related) if related else None
        if first is not None and within(first) and (d:=days(e.get("publishedAt"),first)) is not None:
            first_contribution.append(d)
    scores = [float(m["score"])*100 for m in live_commercial] if matching_fresh else []
    available_ids = {str(m["entityId"]) for m in live_native+live_commercial}
    publication = [e for e in cohort if within(e.get("publishedAt"))]
    prior_publication = [e for e in cohort if stamp(e.get("publishedAt")) and start-(end-start) <= stamp(e["publishedAt"]) < start]
    amounts = [minor(r["amountMinor"]) for r in confirmed]
    # Exact totals remain integer minor units; descriptive floats are explicitly analytical.
    financial_groups = []
    for name in sorted({r.get("mechanism") or "Unknown" for r in confirmed}):
        values = [minor(r["amountMinor"]) for r in confirmed if (r.get("mechanism") or "Unknown") == name]
        financial_groups.append({"label":name,"count":len(values),"amountMinor":sum(values)})
    physical_groups = {}
    for r in claims:
        key=(r.get("categoryId"),str(r.get("unit") or "").strip().lower(),r.get("source"))
        proposed,accepted,received=[finite(r.get(k)) for k in ("requested","approved","received")]
        if not key[0] or not key[1] or proposed is None or proposed <= 0:
            continue
        group=physical_groups.setdefault(key,{"categoryId":key[0],"category":r.get("category") or key[0],"unit":key[1],"source":key[2] or "Unknown","submissions":0,"proposed":0.,"accepted":0.,"received":0.})
        group["submissions"]+=1;group["proposed"]+=proposed
        if accepted is not None and 0 <= accepted <= proposed and r.get("state") in ("approved","completed"):
            group["accepted"]+=accepted
        if received is not None and 0 <= received <= proposed:
            group["received"]+=received
    def timeline(records, timestamp="at", coverage=None):
        return series([{"occurredAt":r[timestamp]} for r in records if stamp(r.get(timestamp))], coverage or start, observed,p.frequency)
    pairs = [(d["ageDays"],d["engagement"]["totals"]["detail_view"]) for d in details if d["ageDays"] is not None]
    comparable = len({(e.get("categoryId"),e.get("unit")) for e in cohort}) <= 1
    relationships = correlation(pairs) if len(pairs) >= 20 and comparable else {"status":"insufficient_data","count":len(pairs),"value":None}
    geo = regional_distribution([{"locationId":e.get("locationId"),"label":e.get("location"),"level":"city"} for e in cohort],location_kind="need" if p.role=="organization" else "listing",minimum=5)
    def need_geography(records):
        lookup={str(e["id"]):e for e in cohort}
        places=[lookup[str(r.get("needId"))] for r in records if str(r.get("needId")) in lookup]
        return regional_distribution([{"locationId":e.get("locationId"),"label":e.get("location"),"level":"city"} for e in places],location_kind="need",minimum=5)
    geography_activity={"contributions":need_geography(claims+finances+sponsors),"receipts":need_geography(receipts)} if p.role=="organization" else None
    # Cross-tab is record counts, never mixed resource quantities.
    frame = pd.DataFrame(cohort).reindex(columns=["category","priority"])
    cross = pd.crosstab(frame.category.fillna("Unknown"),frame.priority.fillna("Unavailable"))
    insights = list(audience["insights"])
    if len(ages) >= 5:
        median = float(np.median(ages))
        older = sum(x > median for x in ages)
        insights.append({"id":"haven.age","ruleId":"haven-age-median-v1","title":"Unresolved need ages",
            "message":f"{older} of {len(ages)} active unresolved needs are older than the observed median of {median:.1f} days. Age alone does not establish social urgency.",
            "observationCount":len(ages),"reportingPeriod":audience["period"],"suggestion":None})
    history = [stamp(e.get("publishedAt")) for e in entities if stamp(e.get("publishedAt"))]
    score_distribution=distribution(scores)
    eligible_details=[e for e in details if e.get("requested") is not None and e.get("publishedAt") is not None and e.get("status") in ACTIVE | {"fulfilled"}]
    fully_received=sum(e["requested"]==e["received"] for e in eligible_details)
    if not matching_fresh:
        score_distribution["statistics"]["status"]="unavailable"
        score_distribution["histogram"]["status"]="unavailable"
    return {"role":p.role,"period":audience["period"],"historyStartedAt":min(history).isoformat() if history else p.collectionStartedAt.isoformat(),
        "options":options,"audience":audience,"trends":trends,
        "sources":{k:frequencies([e.get("source") for e in current_events if e["type"]==k])["groups"] for k in trends},
        "saveMetrics":{"status":"unavailable","events":None,"current":None,"reason":"Persisted HAVEN need/resource saves are not provided by the current saved_item schema."},
        "attribution":{"status":"unavailable","value":None,"reason":"No shared-visitor linkage to submitted contributions; activity ratio is independent."},
        "contributionViewRatio":ratio(len(claims),audience["totals"]["detail_view"]),
        "scope":{"selected":len(cohort),"publishedInPeriod":len(publication),"publicationComparison":period_change(len(publication),len(prior_publication)),
            "active":sum(e.get("publishedAt") is not None and e.get("status") in ACTIVE for e in cohort),"fullyReceived":fully_received,"eligibleNeeds":len(eligible_details),"fullyReceivedRate":ratio(fully_received,len(eligible_details),subset=True),
            "definition":"Current owned snapshots; aggregate quantities include published active/fulfilled needs only. Event period filters apply to activity, not cumulative quantities. Mechanism narrows business activity only."},
        "entities":details,"quantities":list(groups.values()),"priority":frequencies([e.get("priority") for e in cohort])["groups"],
        "categoryPriority":{"rows":list(cross.index),"columns":list(cross.columns),"values":cross.values.tolist()},
        "durations":{"unresolvedAge":distribution(ages),"publicationToFirstContribution":distribution(first_contribution),"allocationToReceipt":distribution(durations),
            "fullFulfillment":{"status":"unavailable","reason":"No immutable full-fulfillment timestamp reconciled to historical quantity changes."},
            "firstAcceptance":{"status":"unavailable","reason":"The authorized observation contract does not expose first acceptance time."}},
        "matching":{"fresh":matching_fresh,"needsWithObservedMatches":len(available_ids) if matching_fresh else None,
            "needsWithoutObservedMatches":sum(e.get("status") in ACTIVE and str(e["id"]) not in available_ids for e in cohort) if matching_fresh else None,
            "scores":score_distribution,"sources":[{"label":{"trove":"TROVE","professional":"RELAY Professional","community":"RELAY Community"}[name],"count":len({m.get("pool") for m in live_commercial if m.get("source")==name}),
                "consentedPools":len({m.get("pool") for m in live_commercial if m.get("source")==name and m.get("consented") is True})} for name in ("trove","professional","community")],
            "nativePools":len({m["pool"] for m in live_native}),"attributedConversion":None,
            "definition":"Current evaluations only, freshness ≤2 minutes. Suitability is not probability. Commercial eligible compatibility and explicit sponsorship consent are separate. No historical score trend or inferred conversion. Gaps use native compatible pools per need; overlapping pools prevent aggregate gap totals."},
        "contributions":{"submittedPhysical":len(claims),"acceptedPhysical":sum(r.get("state") in ("approved","completed") for r in claims),
            "physicalQuantities":list(physical_groups.values()),
            "mechanisms":frequencies([r.get("mechanism") for r in claims+finances+sponsors])["groups"],"states":frequencies([r.get("state") for r in claims])["groups"],
            "activity":timeline(claims+finances+sponsors),"confirmedFinancialCount":len(confirmed),"confirmedFinancialMinor":sum(amounts),
            "financialDistribution":distribution([v/100 for v in amounts]),"financialMechanisms":financial_groups,"financialTrend":timeline(confirmed,"confirmedAt"),
            "confirmedSponsorshipCount":len(funded),"confirmedSponsorshipMinor":sum(minor(r["amountMinor"]) for r in funded),
            "receipts":len(receipts),"completedHandovers":sum(r.get("started") is True and r.get("state")=="completed" for r in kind("handover")),
            "receiptActivity":timeline(receipts),"definition":"Submission, acceptance, allocation, partial receipt and completed handover are distinct. PKR Sandbox confirmations are not production donations or organization payouts. Financial contributions and sponsored purchase totals are separate; no duplicated payment sum."},
        "geography":geo,"geographyActivity":geography_activity,"relationship":{"label":"Current need age versus period detail views; descriptive, not causal","statistics":relationships,"minimum":20},
        "insights":insights,"quality":{"duplicateObservations":len(p.observations)-len(records),"invalidQuantities":invalid_quantities},
        "definitions":{"gap":"Outstanding=requested−confirmed received. Native availability gap=outstanding−deduplicated eligible native availability, within each need/category/unit only. Negative means observed surplus, not allocation.",
            "flow":"Current requested quantity splits into received, outstanding allocation, unallocated. Allocated includes receipts; no double subtraction. Stacked bars replace an unsupported historical Sankey.",
            "duration":"Days. Receipt duration starts at handover creation, not assumed allocation time. Unresolved ages and completed receipt durations are separate; completed observations have selection bias.",
            "geography":"Canonical need/resource location, never visitor or beneficiary address. Groups below five are suppressed. Marketplace records do not measure regional deprivation.",
            "history":"No historical engagement before shared collection; no backfill. Quantity snapshots are current even when reporting earlier activity. No beneficiary count, environmental estimate or predicted impact."}}
