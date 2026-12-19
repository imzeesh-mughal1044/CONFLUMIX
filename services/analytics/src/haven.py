"""DON-12 B.2: authorized organization records; completeness is not authenticity."""
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field
from .haven_needs import need_summary


class HavenDashboardRequest(BaseModel):
    resources: list[dict] = Field(default_factory=list, max_length=10000)
    needs: list[dict] = Field(default_factory=list, max_length=10000)
    claims: list[dict] = Field(default_factory=list, max_length=10000)
    handovers: list[dict] = Field(default_factory=list, max_length=10000)
    allocations: list[dict] = Field(default_factory=list, max_length=10000)


def dashboard(payload: HavenDashboardRequest) -> dict:
    quality = {"duplicates": 0, "missingIdentifiers": 0, "invalidDurations": 0,
               "invalidQuantities": 0, "missingUnits": 0, "invalidActivityDates": 0,
               "unlinkedAllocations": 0}

    def frame(rows, columns):
        df = pd.DataFrame(rows).reindex(columns=columns)
        valid = df.id.notna() & df.id.astype(str).str.strip().ne("")
        quality["missingIdentifiers"] += int((~valid).sum())
        df = df[valid]
        quality["duplicates"] += int(df.id.duplicated().sum())
        return df.drop_duplicates("id").copy()

    resources = frame(payload.resources, ["id", "category", "categoryName", "unit", "total", "available", "status", "availability", "createdAt"])
    needs = frame(payload.needs, ["id", "category", "categoryName", "unit", "required", "fulfilled", "status", "matched", "createdAt"])
    claims = frame(payload.claims, ["id", "status", "createdAt", "decidedAt"])
    handovers = frame(payload.handovers, ["id", "status", "category", "categoryName", "startAt", "completedAt", "createdAt"])
    allocations = frame(payload.allocations, ["id", "resourceId", "quantity", "status"])
    active_needs = needs[needs.status.isin(["published", "approved", "matched", "allocated"])]
    available = resources[resources.status.eq("active") & resources.availability.isin(["available", "limited"])]
    eligible = handovers[handovers.status.isin(["pending_scheduling", "time_proposed", "time_confirmed", "ready", "awaiting_confirmation", "completed", "issue_reported"])]
    completed = eligible[eligible.status.eq("completed")]
    start = pd.to_datetime(completed.startAt, utc=True, errors="coerce", format="mixed")
    end = pd.to_datetime(completed.completedAt, utc=True, errors="coerce", format="mixed")
    hours = (end - start).dt.total_seconds() / 3600
    valid = hours.notna() & np.isfinite(hours) & hours.ge(0)
    quality["invalidDurations"] = int((~valid).sum())
    durations = hours[valid].to_numpy(dtype=float)

    activity = []
    for df, event, column in [(resources, "Resources recorded", "createdAt"),
                              (claims[claims.status.isin(["approved", "completed"])], "Claims approved", "decidedAt"),
                              (completed, "Handovers completed", "completedAt")]:
        dates = pd.to_datetime(df[column], utc=True, errors="coerce", format="mixed")
        quality["invalidActivityDates"] += int(dates.isna().sum())
        local = dates.dropna().dt.tz_convert("Asia/Karachi").dt.tz_localize(None)
        weeks = local.dt.to_period("W-SUN").dt.start_time.dt.strftime("%Y-%m-%d")
        activity.extend({"week": week, "event": event, "count": int(count)} for week, count in weeks.value_counts().sort_index().items())

    def frequency(df, column):
        return [{"label": str(label), "value": int(count)} for label, count in df[column].fillna("Unknown").value_counts().sort_index().items()]

    # Quantities are never aggregated across categories or units; missing units stay unavailable.
    allocation_rows = []
    for _, r in resources.iterrows():
        if r.status not in ["active", "claim_requested", "reserved", "handover_completed", "archived"]:
            continue
        if not isinstance(r.unit, str) or not r.unit.strip() or pd.isna(r.category):
            quality["missingUnits"] += 1
            continue
        numbers = pd.to_numeric(pd.Series([r.total, r.available]), errors="coerce")
        if not np.isfinite(numbers).all() or (numbers < 0).any() or numbers.iloc[1] > numbers.iloc[0]:
            quality["invalidQuantities"] += 1
            continue
        selected = allocations[allocations.resourceId.eq(r.id)]
        qty = pd.to_numeric(selected.quantity, errors="coerce")
        good = qty.notna() & np.isfinite(qty) & qty.gt(0)
        quality["invalidQuantities"] += int((~good).sum())
        reserved = float(qty[good & selected.status.eq("reserved")].sum())
        handed = float(qty[good & selected.status.eq("handed_over")].sum())
        free = float(numbers.iloc[1]) if r.availability in ["available", "limited"] and r.status == "active" else 0.0
        if reserved + handed + float(numbers.iloc[1]) > float(numbers.iloc[0]) + 1e-6:
            quality["invalidQuantities"] += 1
            continue
        allocation_rows.append({"category": r.category, "categoryName": r.categoryName, "unit": r.unit.strip().lower(),
                                "available": free, "reserved": reserved, "handedOver": handed})
    quality["unlinkedAllocations"] = int((~allocations.resourceId.isin(resources.id)).sum())
    groups = []
    if allocation_rows:
        grouped = pd.DataFrame(allocation_rows).groupby(["category", "categoryName", "unit"], dropna=False)[["available", "reserved", "handedOver"]].sum().reset_index()
        for row in grouped.to_dict("records"):
            denominator = row["available"] + row["reserved"]
            row["allocationPercentage"] = float(row["reserved"] / denominator * 100) if denominator > 0 else None
            groups.append(row)
    contributions = frequency(completed, "categoryName")
    highest = max((r["value"] for r in contributions), default=0)
    return {
        "needSummary": need_summary(payload.needs),
        "state": "empty" if sum(map(len, [resources, needs, claims, handovers])) == 0 else "ready",
        "resourceCount": len(resources), "availableResourceCount": len(available),
        "activeNeedCount": len(active_needs), "unmatchedNeedCount": int((~active_needs.matched.eq(True)).sum()),
        "pendingClaimCount": int(claims.status.eq("pending").sum()), "completedHandoverCount": len(completed),
        "eligibleHandoverCount": len(eligible), "completionRate": float(len(completed) / len(eligible) * 100) if len(eligible) else None,
        "durationSampleCount": len(durations), "meanFulfilmentHours": float(np.mean(durations)) if len(durations) else None,
        "medianFulfilmentHours": float(np.median(durations)) if len(durations) else None,
        "activity": sorted(activity, key=lambda x: (x["week"], x["event"])),
        "handoverStatuses": frequency(handovers, "status"), "contributionCategories": contributions,
        "mostFrequentCategories": [r["label"] for r in contributions if r["value"] == highest],
        "allocationGroups": groups, "estimatedContributionValue": None, "quality": quality,
        "definitions": {
            "scope": "Owned organization resources, its needs and claims, and handovers where the organization donates or receives.",
            "period": "All persisted records at the API snapshot; weeks start Monday in Asia/Karachi.",
            "completion": "Completed handovers / non-cancelled eligible handovers; claims are excluded from this denominator.",
            "duration": "Elapsed hours from linked claim creation to completed handover; invalid or missing sequences excluded.",
            "allocation": "Reserved / (currently available + reserved) within the same owned-resource category and unit; handed-over quantity shown separately.",
            "unmatched": "Active needs without an active reviewed native donated-resource match, including confirmed locality/handover compatibility. Potential commercial listing opportunities are shown separately on DON-11; they are not donated stock.",
            "value": "Unavailable: no approved unit-value source or estimation method.",
            "dependency": "Need publication, deterministic matching, contributions and reviewed allocations are persisted. Allocation is not receipt; physical handover and final ownership remain their separate later producer contracts."
        }
    }
