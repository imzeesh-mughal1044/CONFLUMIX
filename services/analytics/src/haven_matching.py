from .geography import geographic_labels
"""DON-11 B.1: descriptive availability, never an allocation or matching decision."""
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class MatchingRequest(BaseModel):
    items: list[dict] = Field(default_factory=list, max_length=10000)
    needs: list[dict] = Field(default_factory=list, max_length=1000)
    resources: list[dict] = Field(default_factory=list, max_length=10000)
    nativeMatches: list[dict] = Field(default_factory=list, max_length=10000)


def matching_analysis(payload: MatchingRequest) -> dict:
    quality = {"duplicateNeeds": 0, "duplicateOpportunities": 0, "invalidQuantities": 0, "unknownUnits": 0}
    needs = pd.DataFrame(payload.needs).reindex(columns=["id", "category", "categoryName", "unit", "requested", "received", "remaining", "urgency", "locality", "localityId", "locationId", "locationContext", "requirements", "acceptedModes"])
    needs["locality"] = geographic_labels(needs)
    def geographic_identity(row):
        geo, legacy = row.get("locationId"), row.get("localityId")
        return "geo:"+str(geo) if geo is not None and not pd.isna(geo) and str(geo) else "legacy:"+str(legacy) if legacy is not None and not pd.isna(legacy) and str(legacy) else None
    needs["geographicKey"] = needs.apply(geographic_identity,axis=1) if len(needs) else pd.Series(dtype="object")
    quality["duplicateNeeds"] = int(needs.id.duplicated().sum())
    needs = needs[needs.id.notna()].drop_duplicates("id")
    opportunities = {str(x.get("id")): x for x in payload.items if x.get("id")}
    quality["duplicateOpportunities"] = len(payload.items) - len(opportunities)
    valid = [x for x in opportunities.values() if x.get("eligibility") == "eligible" and x.get("decision") != "declined"]
    # Same underlying item across modes/listings is one potential stock pool, even across needs.
    def stock_key(x):
        e = x.get("evidence", {})
        return str(e.get("itemId") or (str(x.get("mode"))+":"+str(e.get("listingId"))))

    def quantity(x):
        try:
            v = float(x)
            return v if np.isfinite(v) and v >= 0 else None
        except (TypeError, ValueError):
            return None

    groups = []
    valid_needs = []
    for n in needs.to_dict("records"):
        requested, received, remaining = [quantity(n[k]) for k in ["requested", "received", "remaining"]]
        if None in (requested, received, remaining) or received > requested or not np.isclose(requested-received, remaining, rtol=0, atol=0.0000005):
            quality["invalidQuantities"] += 1
            continue
        if not isinstance(n["unit"], str) or not n["unit"].strip():
            quality["unknownUnits"] += 1
            continue
        valid_needs.append(n)
    frame = pd.DataFrame(valid_needs).reindex(columns=needs.columns)
    resources = {str(r.get("id")): r for r in payload.resources if r.get("id")}
    matched_ids = {str(x["needId"]) for x in valid} | {str(x.get("needId")) for x in payload.nativeMatches if x.get("eligibility") == "eligible"}
    def donation_supply(category, unit, ids, locality=None):
        # Explicit eligible native evidence may relate a TROVE/RELAY taxonomy resource
        # to a HAVEN reporting category. Never infer a category mapping; dedupe pools.
        linked = {str(x.get("resourceId")) for x in payload.nativeMatches
                  if x.get("eligibility") == "eligible" and str(x.get("needId")) in ids}
        geographic_linked = {str(x.get("resourceId")) for x in payload.nativeMatches
                             if x.get("eligibility") == "eligible" and str(x.get("needId")) in ids
                             and x.get("locality") == "compatible"}
        return sum(quantity(r.get("available")) or 0 for rid, r in resources.items()
                   if (r.get("category") == category or rid in linked) and r.get("unit") == unit
                   and (locality is None or geographic_identity(r) == locality or rid in geographic_linked))
    for (category, unit), group in frame.groupby(["category", "unit"], dropna=False):
        ids = set(group.id.astype(str))
        cohort = [x for x in valid if str(x.get("needId")) in ids]
        pools = {}
        for x in cohort:
            q = quantity(x.get("availableQuantity"))
            if q is not None:
                pools[stock_key(x)] = max(pools.get(stock_key(x), 0), q)
        supply = donation_supply(category, unit, ids)
        demand = float(pd.to_numeric(group.remaining).sum())
        requested = float(pd.to_numeric(group.requested).sum())
        groups.append({"category": str(category), "label": str(group.iloc[0].categoryName), "unit": unit, "requested": requested,
                       "demand": demand, "donationSupply": supply, "potentialStock": sum(pools.values()),
                       "gap": supply-demand, "coverageRatio": supply/demand if demand > 0 else None,
                       "potentialCoverageRatio": sum(pools.values())/demand if demand > 0 else None,
                       "unmetPercentage": demand/requested*100 if requested > 0 else None,
                       "unmatchedNeeds": int(sum(str(i) not in matched_ids for i in group.id))})
    scores = [quantity(x.get("score")) for x in valid]
    scores = [s for s in scores if s is not None and s <= 1]
    hist, edges = np.histogram(scores, bins=[0, .2, .4, .6, .8, 1])
    specs = [s for x in opportunities.values() for s in x.get("evidence", {}).get("result", {}).get("specifications", [])]
    def cells(index, column, unmatched=False):
        if needs.empty:
            return []
        clean = needs[needs[index].notna() & needs[column].notna()]
        if unmatched:
            clean = clean[~clean.id.astype(str).isin(matched_ids)]
        return [{"row": str(a), "column": str(b), "value": int(n)} for (a, b), n in clean.groupby([index, column]).size().items()]
    funding = []
    for n in valid_needs:
        requirements = n.get("requirements")
        if not isinstance(requirements, dict):
            continue
        for mode in ["trove", "reuse"]:
            if isinstance(n.get("acceptedModes"), list) and mode not in n["acceptedModes"]:
                continue
            r = requirements.get(mode)
            if not isinstance(r, dict):
                continue
            price = quantity(r.get("estimatedUnitPrice"))
            if price is not None:
                funding.append({"needId": n["id"], "mode": mode, "unitPrice": price, "quantity": n["requested"], "estimatedTotal": round(price*float(n["requested"]), 2)})
    locality_gaps = []
    for (locality, category, unit), group in frame[frame.geographicKey.notna()].groupby(["geographicKey", "category", "unit"]):
        supply = donation_supply(category, unit, set(group.id.astype(str)), locality)
        demand = float(pd.to_numeric(group.remaining).sum())
        locality_gaps.append({"locality": str(group.iloc[0].locality), "category": str(group.iloc[0].categoryName), "unit": unit, "supply": supply, "demand": demand, "gap": supply-demand})
    by_mode = [{"mode": mode, "listings": len({x.get("evidence", {}).get("listingId") for x in valid if x.get("mode") == mode}),
                "unconfirmed": sum(x.get("mode") == mode and x.get("eligibility") == "unconfirmed" for x in opportunities.values())} for mode in ["trove", "reuse"]]
    return {"state": "ready" if len(needs) else "zero_activity", "activeNeeds": len(needs), "groups": groups,
            "urgencyCategory": cells("urgency", "categoryName"), "localityCategory": cells("locality", "categoryName", unmatched=True), "localityGaps": locality_gaps,
            "urgencyFrequency": [{"label": str(k), "value": int(v)} for k, v in needs.urgency.value_counts().items()],
            "unmatchedNeeds": sum(str(i) not in matched_ids for i in needs.id), "marketplaces": by_mode,
            "scoreDistribution": [{"label": f"{int(edges[i]*100)}–{int(edges[i+1]*100)}%", "value": int(v)} for i, v in enumerate(hist)],
            "attributeCoverage": [{"label": state, "value": sum(s.get("state") == state for s in specs)} for state in ["pass", "fail", "unconfirmed"]],
            "fundingScenarios": funding, "quality": quality,
            "definition": "Donation supply and potential commercial stock are separate. Category/unit groups cannot be added. An item stock pool is counted once per cohort; stock is not promised to every need. Funding scenarios are alternatives, never summed across marketplaces.",
            "conversion": None, "conversionDefinition": "Interested/declined decisions are not donations. Contribution conversion requires BE-DON-07 records; fulfilled quantities remain DON-07's authoritative handover calculation."}
