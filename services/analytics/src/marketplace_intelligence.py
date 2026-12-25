"""Bounded shared engagement analysis, called only by the authenticated API.

The API supplies one authorized entity, complete coverage and previous-period
records. Raw visitor identifiers are never returned. No synthetic history.
"""
from datetime import datetime
from typing import Literal
import pandas as pd
from pydantic import BaseModel, ConfigDict, Field, model_validator
from .intelligence_statistics import MINIMUM, frequencies, period_change, ratio, temporal


class Observation(BaseModel):
    model_config = ConfigDict(extra="forbid")
    id: str = Field(min_length=1, max_length=80)
    type: Literal["impression", "listing_click", "detail_view", "contact_initiation"]
    occurredAt: datetime
    visitor: str = Field(min_length=1, max_length=80)
    source: Literal["search", "category", "homepage", "related", "saved", "discovery", "direct", "other"]
    impressionId: str | None = Field(default=None, max_length=80)


class IntelligenceRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")
    marketplace: Literal["trove", "relay", "forge", "haven"]
    entityType: Literal["product", "reuse_listing", "task", "need", "resource"]
    entityId: str = Field(min_length=1, max_length=80)
    start: datetime
    end: datetime
    observedThrough: datetime
    collectionStartedAt: datetime
    frequency: Literal["daily", "weekly", "monthly"] = "daily"
    events: list[Observation] = Field(default_factory=list, max_length=20000)

    @model_validator(mode="after")
    def valid_scope(self):
        if {"product": "trove", "reuse_listing": "relay", "task": "forge", "need": "haven", "resource": "haven"}[self.entityType] != self.marketplace:
            raise ValueError("Incompatible marketplace/entity")
        dates = (self.start, self.end, self.observedThrough, self.collectionStartedAt)
        if any(d.tzinfo is None for d in dates) or not 0 < (self.end-self.start).total_seconds() <= 366 * 86400:
            raise ValueError("Require timezone-aware, bounded period")
        return self


def generate_insights(scope: dict, period: dict, counts: dict, previous: dict, comparison_available: bool) -> list[dict]:
    n = counts.get("impression", 0)
    base = {"marketplace": scope["marketplace"], "entityType": scope["entityType"], "entityId": scope["entityId"],
            "reportingPeriod": period, "observationCount": n, "severity": "information"}
    if n < MINIMUM["insight"]:
        return [base | {"id": "shared.more-observations", "category": "insufficient_data", "ruleId": "exposure-minimum-v1",
            "title": "More observations needed", "message": f"At least {MINIMUM['insight']} qualified impressions are needed for engagement observations.",
            "supportingMetrics": {"impressions": n, "minimum": MINIMUM["insight"]}, "baseline": None,
            "suggestion": None}]
    result = []
    prior = previous.get("impression", 0)
    if comparison_available and prior >= MINIMUM["insight"]:
        delta = period_change(n, prior)
        if abs(delta["percentage"] or 0) >= 20:
            result.append(base | {"id": "shared.exposure-change", "category": "audience_change", "ruleId": "exposure-change-20-v1",
                "title": "Listing exposure changed", "message": f"Qualified impressions changed by {delta['percentage']:.1f}% against the previous equivalent period.",
                "supportingMetrics": {"impressions": n, "change": delta}, "baseline": prior,
                "suggestion": "Review the traffic-source mix and listing presentation; these observations do not establish a cause."})
    return result


def analyze_intelligence(payload: IntelligenceRequest, *, include_temporal: bool = True) -> dict:
    previous_start = payload.start - (payload.end - payload.start)
    cutoff = min(payload.end, payload.observedThrough)
    seen, clean = set(), []
    excluded = 0
    for event in payload.events:
        if (event.id in seen or event.occurredAt.tzinfo is None or event.occurredAt < max(previous_start, payload.collectionStartedAt)
                or event.occurredAt >= cutoff):
            excluded += 1
            continue
        seen.add(event.id)
        clean.append(event.model_dump())
    current = [r for r in clean if r["occurredAt"] >= payload.start]
    previous = [r for r in clean if r["occurredAt"] < payload.start]
    def counts(rows):
        return {kind: sum(r["type"] == kind for r in rows) for kind in ("impression", "listing_click", "detail_view", "contact_initiation")}
    totals, prior = counts(current), counts(previous)
    impressions = {r["id"]: r for r in current if r["type"] == "impression"}
    attributed = set()
    for row in current:
        impression = impressions.get(row["impressionId"])
        if row["type"] == "listing_click" and impression and impression["visitor"] == row["visitor"] and impression["source"] == row["source"] and 0 <= (row["occurredAt"] - impression["occurredAt"]).total_seconds() <= 1800:
            attributed.add(impression["id"])
    coverage = payload.collectionStartedAt <= previous_start and payload.observedThrough >= payload.end
    previous_impressions = {r["id"]:r for r in previous if r["type"]=="impression"}
    previous_linked = {r["impressionId"] for r in previous if r["type"]=="listing_click" and
        (i:=previous_impressions.get(r["impressionId"])) and i["visitor"]==r["visitor"] and i["source"]==r["source"] and
        0 <= (r["occurredAt"]-i["occurredAt"]).total_seconds() <= 1800}
    current_ctr=ratio(len(attributed),totals["impression"],subset=True)
    previous_ctr=ratio(len(previous_linked),prior["impression"],subset=True)
    ctr_difference=current_ctr["value"]-previous_ctr["value"] if coverage and current_ctr["value"] is not None and previous_ctr["value"] is not None else None
    previous_unique=len({r["visitor"] for r in previous if r["type"]=="detail_view"})
    current_unique=len({r["visitor"] for r in current if r["type"]=="detail_view"})
    scope = {key: getattr(payload, key) for key in ("marketplace", "entityType", "entityId")}
    period = {"start": payload.start.isoformat(), "endExclusive": payload.end.isoformat(), "timezone": "Asia/Karachi",
              "incomplete": payload.observedThrough < payload.end,
              "collectionStartedAt": payload.collectionStartedAt.isoformat(), "comparisonAvailable": coverage}
    observed_start = max(payload.start, payload.collectionStartedAt)
    series = temporal(current, observed_start.isoformat(), cutoff.isoformat(), frequency=payload.frequency) if include_temporal and cutoff > observed_start else {"points": [], "heatmap": [], "timezone": "Asia/Karachi"}
    return {"status": "available" if current else "zero_activity", "scope": scope, "period": period,
            "totals": totals, "associatedClicks": len(attributed),
            "ctr": current_ctr,
            "ctrComparison": {"status":"available" if ctr_difference is not None else "insufficient_data","absolute":ctr_difference,"percentage":None,"unit":"percentage_points"},
            "uniqueComparison": period_change(current_unique,previous_unique) if coverage else {"status":"insufficient_data","absolute":None,"percentage":None},
            "uniqueIdentifiableViewers": current_unique,
            "viewerDefinition": "Distinct authenticated accounts or first-party browser identifiers; not unique humans. Sign-in creates a separate identity; no retroactive stitching.",
            "comparison": {key: period_change(value, prior[key]) if coverage else {"status": "insufficient_data", "absolute": None, "percentage": None} for key, value in totals.items()},
            "sources": frequencies([r["source"] for r in current]), "timeSeries": series,
            "insights": generate_insights(scope, period, totals, prior, coverage),
            "quality": {"excluded": excluded, "accepted": len(clean)},
            "conversion": {"status": "not_applicable", "value": None, "reason": "Use authoritative mode-specific records and linked visitor cohorts; engagement totals alone are not conversions."}}
