"""DON-09 B.6: descriptive, participant-authorized claims and contribution observations.

Operational decisions remain in ASP.NET/PostgreSQL. No inferred receipts or disbursements.
"""
from collections import Counter
import math
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field

class ClaimAnalysisRequest(BaseModel):
    claims: list[dict] = Field(default_factory=list, max_length=10000)
    contributions: list[dict] = Field(default_factory=list, max_length=10000)
    opportunities: list[dict] = Field(default_factory=list, max_length=10000)
    matchingFresh: bool | None = None

def positive(value):
    try:
        result = float(value)
        return result if math.isfinite(result) and result > 0 else None
    except (ValueError, TypeError, OverflowError):
        return None

def distinct(records):
    # Newest snapshot wins; API rows already have one row per identity.
    result = {}
    for record in records:
        key = str(record.get("id") or "").strip()
        if key:
            result[key] = record
    return list(result.values())

def histogram(values):
    if not values:
        return []
    counts, edges = np.histogram(np.asarray(values, dtype=float), bins=min(10, max(1, int(math.sqrt(len(values))))))
    return [{"from": float(edges[i]), "to": float(edges[i+1]), "count": int(count)} for i, count in enumerate(counts)]

def claim_analysis(payload: ClaimAnalysisRequest):
    claims = distinct(payload.claims)
    money = distinct(payload.contributions)
    opportunities = distinct(payload.opportunities)
    opportunity_ids = {str(o['id']) for o in opportunities}
    linked = {str((c.get('summary') or {}).get('opportunityId')) for c in claims}
    converted = len(opportunity_ids & linked)
    condition_groups = Counter()
    category_counts = Counter()
    weekly_physical = Counter()
    for c in claims:
        summary = c.get('summary') or {}
        condition = str(summary.get('condition') or 'unknown')
        # Conditions and categories count recorded offers; never infer physical receipt.
        condition_groups[condition] += 1
        category_counts[str(c.get('categoryName') or c.get('category') or 'unknown')] += 1
        date = pd.to_datetime(c.get('createdAt'), utc=True, errors='coerce')
        if not pd.isna(date):
            weekly_physical[(date - pd.Timedelta(days=date.weekday())).strftime('%Y-%m-%d')] += 1
    statuses = Counter(str(c.get("status", "unknown")) for c in claims)
    decided = [c for c in claims if (c.get("reviewOutcome") or c.get("status")) in ("approved", "rejected")]
    approved = [c for c in decided if (c.get("reviewOutcome") or c.get("status")) == "approved"]
    rejected = len(decided) - len(approved)
    partial = sum(1 for c in approved if positive(c.get("approvedQuantity")) is not None and positive(c.get("requestedQuantity")) is not None and positive(c["approvedQuantity"]) < positive(c["requestedQuantity"]))
    comparable = {}
    invalid_quantities = 0
    duration = []
    invalid_durations = 0
    physical_trends = Counter()
    allocation_groups = {}
    for c in claims:
        quantity = positive(c.get("requestedQuantity"))
        category, unit = str(c.get("category") or "").strip(), str(c.get("unit") or "").strip()
        if quantity is None or not category or not unit:
            invalid_quantities += 1
        else:
            comparable.setdefault((category, unit), []).append(quantity)
            date = pd.to_datetime(c.get("createdAt"), utc=True, errors="coerce")
            if not pd.isna(date):
                physical_trends[(date.strftime("%Y-%m"), category, unit)] += quantity
            group = allocation_groups.setdefault((category, unit), {"offered": 0.0, "approved": 0.0, "allocated": 0.0, "received": None})
            group["offered"] += quantity
            group["approved"] += positive(c.get("approvedQuantity")) or 0
            group["allocated"] += positive(c.get("allocatedQuantity")) or 0
            # Only explicit recorded receipt observations contribute. Missing is not zero.
            received = c.get("receivedQuantity")
            if isinstance(received, (float, int)) and math.isfinite(received) and received >= 0:
                group["received"] = (group["received"] or 0) + received
    for c in decided:
        start = pd.to_datetime(c.get("createdAt"), utc=True, errors="coerce")
        end = pd.to_datetime(c.get("decidedAt"), utc=True, errors="coerce")
        if pd.isna(start) or pd.isna(end) or end < start:
            invalid_durations += 1
        else:
            duration.append(float((end-start).total_seconds()/3600))
    amounts = {}
    percentages = {}
    mechanisms = Counter()
    trends = Counter()
    invalid_contribution_dates = 0
    for c in money:
        mechanism = str(c.get("mechanism") or "unknown")
        mechanisms[mechanism] += 1
        date = pd.to_datetime(c.get("createdAt"), utc=True, errors="coerce")
        if pd.isna(date):
            invalid_contribution_dates += 1
        else:
            trends[(date.strftime("%Y-%m"), mechanism)] += 1
        # Provider-confirmed Sandbox contributions are not organization receipts.
        value = positive(c.get("amountMinor"))
        if c.get("paymentState") == "sandbox_confirmed" and value is not None and value == int(value):
            amounts.setdefault(mechanism, []).append(value/100)
        percentage = positive(c.get("percentage"))
        if percentage is not None:
            percentages.setdefault(mechanism, []).append(percentage)
    return {
        "state": "zero_observations" if not claims and not money else "available",
        "matchingConversion": {"state": "available" if payload.matchingFresh and opportunities else "zero_opportunities" if payload.matchingFresh else "unavailable", "eligibleOpportunities": len(opportunities) if payload.matchingFresh else None, "withRecordedOffer": converted if payload.matchingFresh else None, "percentage": converted / len(opportunities) * 100 if payload.matchingFresh and opportunities else None},
        "conditionCounts": [{"label": label, "value": value} for label, value in sorted(condition_groups.items())],
        "categoryCounts": [{"label": label, "value": value} for label, value in sorted(category_counts.items())],
        "weeklyPhysicalOffers": [{"label": label, "value": value} for label, value in sorted(weekly_physical.items())],
        "claimCount": len(claims), "decidedCount": len(decided), "approvedCount": len(approved),
        "rejectedCount": rejected, "pendingCount": statuses.get("pending", 0), "partialApprovalCount": partial,
        "approvalRate": float(len(approved)/len(decided)*100) if decided else None,
        "rejectionRate": float(rejected/len(decided)*100) if decided else None,
        "partialApprovalRate": float(partial/len(approved)*100) if approved else None,
        "statuses": [{"label": key, "value": count} for key, count in sorted(statuses.items())],
        "quantityGroups": [{"category": category, "categoryName": next((str(c.get("categoryName")) for c in claims if str(c.get("category")) == category and c.get("categoryName")), category), "unit": unit, "count": len(values), "mean": float(np.mean(values)), "median": float(np.median(values)), "histogram": histogram(values)} for (category, unit), values in sorted(comparable.items())],
        "physicalQuantityTrends": [{"month": month, "category": category, "unit": unit, "offered": quantity} for (month, category, unit), quantity in sorted(physical_trends.items())],
        "allocationGroups": [{"category": category, "unit": unit, **values} for (category, unit), values in sorted(allocation_groups.items())],
        "processing": {"sampleCount": len(duration), "meanHours": float(np.mean(duration)) if duration else None, "medianHours": float(np.median(duration)) if duration else None},
        "mechanisms": [{"label": key, "value": count} for key, count in sorted(mechanisms.items())],
        "monthlyTrends": [{"month": month, "mechanism": mechanism, "count": count} for (month, mechanism), count in sorted(trends.items())],
        "confirmedAmountGroups": [{"mechanism": key, "unit": "PKR (Sandbox)", "count": len(values), "total": float(np.sum(values)), "histogram": histogram(values)} for key, values in sorted(amounts.items())],
        "percentageGroups": [{"mechanism": key, "count": len(values), "state": "available" if len(values) >= 4 else "insufficient_data", "fiveNumberSummary": [float(x) for x in np.percentile(values, [0,25,50,75,100])] if len(values) >= 4 else None} for key, values in sorted(percentages.items())],
        "quality": {"duplicateClaims": len(payload.claims)-len(claims), "duplicateContributions": len(payload.contributions)-len(money), "invalidQuantityGroups": invalid_quantities, "invalidDecisionDurations": invalid_durations, "invalidContributionDates": invalid_contribution_dates},
        "definitions": {"denominator": "Approval/rejection use recorded decisions only; pending, withdrawn and unreviewed cancelled requests are excluded. A later cancellation preserves its recorded decision outcome.", "quantities": "Requested quantities grouped only by exact reporting category and unit; allocated is not received.", "processing": "Submission to recorded approval/rejection in hours; absent, invalid or reversed timestamps excluded without imputation.", "money": "Provider-confirmed Sandbox payments grouped by distinct mechanism; no disbursement, seller income, solver payout or physical receipt inferred.", "percentage": "Four observations required for five-number distribution; the selected rate is historical, never an automatic deduction."}
    }
