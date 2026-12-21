from .geography import geographic_labels
"""BE-DON-10: natural-grain, authorized HAVEN observations; no inferred impact."""
from collections import Counter, defaultdict
import math
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field, model_validator


class ImpactRequest(BaseModel):
    observations: list[dict] = Field(default_factory=list, max_length=10000)
    filters: dict[str, str] = Field(default_factory=dict)
    workspace: str
    asOf: str

    @model_validator(mode="after")
    def valid_filters(self):
        for key in ("from", "to"):
            if self.filters.get(key) and pd.isna(pd.to_datetime(self.filters[key], utc=True, errors="coerce")):
                raise ValueError("Invalid date filter")
        if self.filters.get("from") and self.filters.get("to") and pd.Timestamp(self.filters["from"]) > pd.Timestamp(self.filters["to"]):
            raise ValueError("Date range is reversed")
        return self


def number(value):
    try:
        v = float(value)
        return v if math.isfinite(v) and v >= 0 else None
    except (ValueError, TypeError, OverflowError):
        return None


def ratio(a, b):
    return a / b * 100 if b > 0 else None


def counts(rows, key):
    return [{"label": str(k or "Unspecified"), "value": int(v)} for k, v in sorted(Counter(r.get(key) for r in rows).items(), key=lambda pair: str(pair[0]))]


def impact_analysis(payload: ImpactRequest):
    unique = {}
    for row in payload.observations:
        if row.get("kind") and row.get("id"):
            unique[(row["kind"], str(row["id"]))] = row
    all_rows = list(unique.values())
    labels = geographic_labels(pd.DataFrame(all_rows))
    all_rows = [{**row,"locality":labels.iloc[index]} for index,row in enumerate(all_rows)]
    filters = payload.filters
    # Need attributes filter every grain, without joining events into quantity rows.
    rows = []
    excluded_invalid_dates = 0
    lower = pd.to_datetime(filters.get("from"), utc=True) if filters.get("from") else None
    upper = pd.to_datetime(filters.get("to"), utc=True) + pd.Timedelta(days=1) if filters.get("to") else None
    for r in all_rows:
        if any(filters.get(k) and str(r.get(field) or "") != filters[k] for k, field in (("needId", "needId"), ("category", "categoryId"))):
            continue
        # Source/mechanism/payment/fulfillment filters define an associated need cohort,
        # and retain only qualifying event observations within that cohort below.
        if r["kind"] != "need" and filters.get("source") and r.get("source") != filters["source"]:
            continue
        if r["kind"] != "need" and filters.get("mechanism") and r.get("mechanism") != filters["mechanism"]:
            continue
        if filters.get("payment") and r["kind"] in ("financial", "sponsorship") and r.get("state") != filters["payment"]:
            continue
        if filters.get("fulfillment") and r["kind"] == "handover" and r.get("state") != filters["fulfillment"]:
            continue
        # All date filters are UTC half-open days. Confirmed money uses authoritative confirmation time.
        at = pd.to_datetime(r.get("confirmedAt") or r.get("at"), utc=True, errors="coerce")
        if lower is not None or upper is not None:
            if pd.isna(at):
                excluded_invalid_dates += 1
                continue
            if lower is not None and at < lower or upper is not None and at >= upper:
                continue
        rows.append(r)
    if any(filters.get(k) for k in ("source", "mechanism", "payment", "fulfillment")):
        cohort = {str(r.get("needId")) for r in rows if r["kind"] != "need"}
        rows = [r for r in rows if str(r.get("needId")) in cohort]
    buckets = {kind: [r for r in rows if r["kind"] == kind] for kind in ("need", "contribution", "financial", "sponsorship", "handover", "receipt", "opportunity")}
    needs, claims, money, sponsors, handovers, receipts, opportunities = [buckets[k] for k in buckets]
    confirmed = [r for r in money if r.get("state") == "sandbox_confirmed"]
    funded_sponsors = [r for r in sponsors if r.get("state") == "sandbox_confirmed"]
    actual_handovers = [r for r in handovers if r.get("started")]
    completed = [r for r in actual_handovers if r.get("state") == "completed"]
    approved = [r for r in claims if r.get("approved") is not None and (r.get("state") in ("approved", "completed") or (number(r.get("received")) or 0)>0)]
    groups, need_progress = {}, []
    invalid_quantities = 0
    for n in needs:
        requested, allocated, received = [number(n.get(k)) for k in ("requested", "allocated", "received")]
        if None in (requested, allocated, received) or requested <= 0 or received > allocated or allocated > requested or not n.get("unit") or not n.get("categoryId"):
            invalid_quantities += 1
            continue
        g = groups.setdefault((n["categoryId"], n["unit"]), {"label": n.get("category") or n["categoryId"], "categoryId": n["categoryId"], "unit": n["unit"], "requested": 0, "allocated": 0, "received": 0})
        for k, v in (("requested", requested), ("allocated", allocated), ("received", received)):
            g[k] += v
        need_progress.append({"id": n["id"], "label": n.get("title") or n.get("needTitle"), "unit": n["unit"], "requested": requested, "allocated": allocated, "received": received,
                              "outstandingAllocated": allocated-received, "remainingUnallocated": requested-allocated, "fulfillmentPercentage": ratio(received, requested)})
    quantity_groups = list(groups.values())
    for g in quantity_groups:
        g.update(fulfillmentPercentage=ratio(g["received"], g["requested"]), allocationCoverage=ratio(g["allocated"], g["requested"]), allocationCompletion=ratio(g["received"], g["allocated"]))
    durations, invalid_duration = [], 0
    for r in receipts:
        start, end = [pd.to_datetime(r.get(k), utc=True, errors="coerce") for k in ("startAt", "at")]
        if pd.isna(start) or pd.isna(end) or end < start:
            invalid_duration += 1
        else:
            durations.append((end-start).total_seconds()/3600)
    stats = {k: None for k in ("mean", "median", "standardDeviation", "q1", "q3", "minimum", "maximum")}
    if durations:
        a = np.asarray(durations, dtype=float)
        stats.update(mean=float(np.mean(a)), median=float(np.median(a)), q1=float(np.quantile(a, .25)), q3=float(np.quantile(a, .75)), minimum=float(a.min()), maximum=float(a.max()), standardDeviation=float(np.std(a, ddof=1)) if len(a)>1 else None)
    def histogram(values):
        if not values:
            return []
        values, edges = np.histogram(values, bins=min(8, max(1, int(math.sqrt(len(values))))))
        precision = min(12, max(1, 1 - math.floor(math.log10(float(edges[1] - edges[0])))))
        return [{"label": f"{edges[i]:.{precision}f}-{edges[i+1]:.{precision}f}", "value": int(v)} for i, v in enumerate(values)]
    def trend(records, amount=False, timestamp="at"):
        result = defaultdict(float)
        for r in records:
            date = pd.to_datetime(r.get(timestamp), utc=True, errors="coerce")
            if not pd.isna(date):
                week = (date-pd.Timedelta(days=date.weekday())).strftime("%Y-%m-%d")
                result[week] += (number(r.get("amountMinor")) or 0)/100 if amount else 1
        return [{"label": k, "value": v} for k, v in sorted(result.items())]
    eligible = {str(o["id"]) for o in opportunities if o.get("state") == "eligible"}
    qualifying = {str(r.get("opportunityId")) for r in approved+funded_sponsors if r.get("opportunityId")}
    for opportunity in opportunities:
        if opportunity.get("source") == "haven" and opportunity.get("resourceId") and any(c.get("resourceId") == opportunity["resourceId"] and c.get("needId") == opportunity.get("needId") for c in approved):
            qualifying.add(str(opportunity["id"]))
    receipt_groups = {}
    for receipt in receipts:
        quantity = number(receipt.get("quantity"))
        if quantity is not None and receipt.get("categoryId") and receipt.get("unit"):
            key = (receipt["categoryId"], receipt["unit"], receipt.get("source"))
            group = receipt_groups.setdefault(key, {"label": receipt.get("category") or receipt["categoryId"], "unit": receipt["unit"], "source": receipt.get("source"), "received": 0})
            group["received"] += quantity
    as_of = pd.to_datetime(payload.asOf, utc=True, errors="coerce")
    evaluated = [pd.to_datetime(o.get("evaluatedAt"), utc=True, errors="coerce") for o in opportunities]
    fresh = not pd.isna(as_of) and all(not pd.isna(d) and pd.Timedelta(0) <= as_of-d <= pd.Timedelta(minutes=5) for d in evaluated)
    converted = len(eligible & qualifying)
    contributors = {str(r["contributor"]) for r in approved+confirmed+funded_sponsors if r.get("contributor")}
    realized_contributors = {str(r["contributor"]) for r in receipts+confirmed if r.get("contributor")}
    return {"state": "ready" if rows else "empty", "workspace": payload.workspace, "asOf": payload.asOf,
            "kpis": {"publishedNeeds": sum(n.get("published") is True for n in needs), "activeNeeds": sum(n.get("state") in ("published", "approved", "matched", "allocated") for n in needs),
                     "fulfilledNeeds": sum(n.get("requested", 0) == n.get("received") and (number(n.get("requested")) or 0)>0 for n in needs),
                     "partialNeeds": sum(0 < (number(n.get("received")) or 0) < (number(n.get("requested")) or 0) for n in needs),
                     "pendingOffers": sum(c.get("state") == "pending" for c in claims), "approvedContributions": len(approved), "completedHandovers": len(completed),
                     "outstandingHandovers": sum((number(h.get("outstanding")) or 0)>0 and h.get("state") != "cancelled" for h in handovers),
                     "confirmedFinancialCount": len(confirmed), "confirmedFinancialMinor": int(sum(number(r.get("amountMinor")) or 0 for r in confirmed)),
                     "sponsoredPurchases": len(funded_sponsors), "uniqueContributors": len(contributors), "realizedContributors": len(realized_contributors),
                     "organizationsSupported": 1 if payload.workspace == "organization" and (receipts or confirmed) else len({r.get("organizationId") for r in receipts+confirmed if r.get("organizationId")})},
            "quantities": quantity_groups, "needProgress": need_progress, "receiptQuantities": list(receipt_groups.values()),
            "charts": {"needPublication": trend(needs), "needStates": counts(needs, "state"), "causes": counts(needs, "cause"), "localities": counts(needs, "locality"),
                       "contributions": trend(claims+money+sponsors), "mechanisms": counts(claims+money+sponsors, "mechanism"), "sources": counts(claims+money+sponsors, "source"),
                       "contributionStates": counts(claims, "state"), "handoverStates": counts(actual_handovers, "state"), "completedHandovers": trend(completed, timestamp="completedAt"),
                       "receiptCompleteness": [{"label": "Partial receipt", "value": sum(0<(number(h.get("received")) or 0)<(number(h.get("quantity")) or 0) for h in actual_handovers)}, {"label": "Complete receipt", "value": len(completed)}],
                       "financialConfirmed": trend(confirmed, amount=True, timestamp="confirmedAt"), "paymentStates": counts(money, "state"), "financialMechanisms": counts(confirmed, "mechanism"),
                       "financialSources": counts(confirmed, "source"), "forgeRoles": counts([r for r in confirmed if r.get("source") == "forge"], "role"),
                       "sponsorshipStates": counts(sponsors, "state"), "matchingScores": histogram([number(o.get("score")) for o in opportunities if number(o.get("score")) is not None]),
                       "matchingSources": counts(opportunities, "source"), "receiptDuration": histogram(durations), "contributionCoverage": [{"label": "Partial approval", "value": sum((number(c.get("approved")) or 0)<(number(c.get("requested")) or 0) for c in approved)}, {"label": "Full approval", "value": sum(c.get("approved")==c.get("requested") for c in approved)}]},
            "matching": {"fresh": fresh, "eligible": len(eligible) if fresh else None, "converted": converted if fresh else None, "percentage": ratio(converted, len(eligible)) if fresh else None},
            "receiptDurationHours": {**stats, "sampleCount": len(durations)},
            "quality": {"duplicatesRemoved": len(payload.observations)-len(unique), "invalidQuantities": invalid_quantities, "invalidDurations": invalid_duration, "excludedInvalidDates": excluded_invalid_dates},
            "definitions": {"cohort": "Natural-grain authorized records; filters use UTC half-open days. Need progress is current cumulative snapshot for selected needs; event trends use event/confirmation dates.",
                            "quantities": "Received/requested; allocated/requested; received/allocated. Each category and unit is separate. Allocated includes finalized receipts plus outstanding holds, never double-counted.",
                            "duration": "Receipt event time minus handover creation time, hours; partial receipt events are separate observations. Sample standard deviation requires two observations.",
                            "matching": "Distinct current eligible opportunities linked to approved physical contributions or funded sponsorships / distinct eligible opportunities; stale evaluations are unavailable.",
                            "money": "Verified Sandbox financial support, not real charitable transfers or disbursements. Sponsored purchase amounts are separate, excluded from monetary support totals.",
                            "impact": "Recorded receipts and verified Sandbox support only. No beneficiary, carbon, weight, valuation or payout inference."}}
