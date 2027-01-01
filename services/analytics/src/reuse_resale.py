"""RELAY owner intelligence: isolated business models, shared descriptive methods.

Input is an API-authorized, bounded snapshot. No DB credentials or side effects.
Contact actions and retained saves are activity, never verified transactions.
"""
from collections import Counter, defaultdict
from datetime import datetime
from decimal import Decimal
import json
from typing import Any, Literal

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field, model_validator
from .marketplace_intelligence import IntelligenceRequest, analyze_intelligence
from .intelligence_statistics import describe, histogram, frequencies, ratio, temporal, funnel, correlation
from .geography import regional_distribution
from .trove_commercial import stamp, unique


class ResaleRequest(BaseModel):
    model: Literal["professional", "community"]
    start: datetime
    end: datetime
    observedThrough: datetime
    filters: dict[str, str] = Field(default_factory=dict)
    collection: list[dict[str, Any]] = Field(default_factory=list, max_length=1)
    listings: list[dict[str, Any]] = Field(default_factory=list, max_length=2000)
    events: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    saves: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    negotiations: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    reservations: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    transactions: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)

    @model_validator(mode="after")
    def valid_scope(self):
        if any(d.tzinfo is None for d in (self.start, self.end, self.observedThrough)) or not 0 < (self.end-self.start).total_seconds() <= 366*86400:
            raise ValueError("Require timezone-aware dates and at most 366 days")
        if self.filters.get("frequency", "daily") not in {"daily", "weekly", "monthly"}:
            raise ValueError("Unsupported frequency")
        if self.model == "community" and (self.negotiations or self.reservations or self.transactions):
            raise ValueError("Community analysis cannot consume commercial records")
        if sum(len(r.get("proposals") or []) for r in self.negotiations) > 20000:
            raise ValueError("Proposal source exceeds its safe bound")
        return self


def number(value):
    if isinstance(value, bool):
        return None
    try:
        result = Decimal(str(value))
        return result if result.is_finite() else None
    except Exception:
        return None


def distribution(values):
    clean = [float(n) for v in values if (n := number(v)) is not None]
    return {"statistics": describe(clean), "histogram": histogram(clean, bins=min(8, max(1, int(len(clean)**.5))))["bins"]}


def duration(begin, end):
    a, b = stamp(begin), stamp(end)
    return (b-a).total_seconds()/86400 if a and b and b >= a else None


def series(rows, start, end, frequency):
    result = temporal(rows, start.isoformat(), end.isoformat(), frequency=frequency) if end > start else {"points": [], "heatmap": []}
    for i, point in enumerate(result["points"]):
        date = pd.Timestamp(point["label"], tz="Asia/Karachi")
        if frequency != "daily" or i < 6 or date-pd.Timedelta(days=6) < pd.Timestamp(start) or date+pd.Timedelta(days=1) > pd.Timestamp(end):
            point["rollingAverage"] = None
    # Hours outside actual observed coverage are missing, not measured zero.
    covered = {(d.day_of_week, d.hour) for d in pd.date_range(pd.Timestamp(start).tz_convert("Asia/Karachi").floor("h"),
               (pd.Timestamp(end)-pd.Timedelta(nanoseconds=1)).tz_convert("Asia/Karachi").floor("h"), freq="h")} if end > start else set()
    for cell in result["heatmap"]:
        if (cell["day"], cell["hour"]) not in covered:
            cell["count"] = None
    return result


def analyze_resale(p: ResaleRequest) -> dict:
    start, end, observed = p.start, p.end, min(p.end, p.observedThrough)
    collection = stamp(p.collection[0].get("startedAt")) if p.collection else None
    if collection is None:
        raise ValueError("Actual collection start required")
    frequency = p.filters.get("frequency", "daily")
    all_listings = unique(p.listings)
    selected = [r for r in all_listings if
                (not p.filters.get("listingId") or str(r["id"]) == p.filters["listingId"]) and
                (not p.filters.get("category") or r.get("category") == p.filters["category"]) and
                (p.filters.get("condition", "all") == "all" or r.get("condition") == p.filters["condition"]) and
                (p.filters.get("status", "all") == "all" or r.get("status") == p.filters["status"]) and
                (not p.filters.get("region") or str(r.get("location_id")) == p.filters["region"])]
    ids = {str(r["id"]) for r in selected}
    owned = lambda rows: [r for r in unique(rows) if str(r.get("listing_id")) in ids]
    within = lambda value: (d := stamp(value)) is not None and start <= d < observed
    events = owned(p.events)

    def engagement(rows, identity="aggregate"):
        return analyze_intelligence(IntelligenceRequest(marketplace="relay", entityType="reuse_listing", entityId=identity,
            start=start, end=end, observedThrough=p.observedThrough, collectionStartedAt=collection, frequency=frequency,
            events=[{k: v for k, v in r.items() if k != "listing_id"} for r in rows]), include_temporal=False)

    # Grouping once avoids O(listings * events) scans and cross-listing attribution.
    by_listing = defaultdict(list)
    for event in events:
        by_listing[str(event["listing_id"])].append(event)
    audience = engagement(events)
    current = [r for r in events if within(r.get("occurredAt")) and stamp(r["occurredAt"]) >= collection]
    saves = [r for r in owned(p.saves) if within(r.get("saved_at"))]
    retained_counts = Counter(str(r["listing_id"]) for r in saves)
    trends = {}
    for metric in ("impression", "listing_click", "detail_view", "contact_initiation", "unique_viewers", "retained_saves"):
        rows = [{"occurredAt": r["saved_at"]} for r in saves] if metric == "retained_saves" else [r for r in current if r["type"] == ("detail_view" if metric == "unique_viewers" else metric)]
        begin = start if metric == "retained_saves" else max(start, collection)
        values = series(rows, begin, observed, frequency)
        if metric == "unique_viewers":
            buckets = defaultdict(set)
            for row in rows:
                local = pd.Timestamp(row["occurredAt"]).tz_convert("Asia/Karachi")
                key = local.normalize() if frequency == "daily" else (local-pd.Timedelta(days=local.weekday())).normalize() if frequency == "weekly" else local.normalize().replace(day=1)
                buckets[key.date().isoformat()].add(row["visitor"])
            for point in values["points"]:
                point["count"] = len(buckets[point["label"]])
            rolling = pd.Series([v["count"] for v in values["points"]], dtype=float).rolling(7, min_periods=7).mean()
            for i, point in enumerate(values["points"]):
                if point.get("rollingAverage") is not None:
                    point["rollingAverage"] = float(rolling.iloc[i])
        if audience["period"]["comparisonAvailable"] and metric not in {"retained_saves", "unique_viewers"}:
            prior = [r for r in events if r["type"] == metric and start-(end-start) <= stamp(r["occurredAt"]) < start]
            old = series(prior, start-(end-start), start, frequency)["points"]
            # Daily aligned calendar periods only; week/month edge bins may differ.
            if frequency == "daily":
                for i, point in enumerate(values["points"]):
                    point["previous"] = old[i]["count"] if i < len(old) else None
        trends[metric] = values

    negotiations = owned(p.negotiations)
    reservations = owned(p.reservations)
    transactions = owned(p.transactions)
    settled_states = {"sandbox_confirmed", "offline_recorded"}
    completed = [r for r in transactions if r.get("status") == "completed" and r.get("payment_state") in settled_states and
                 r.get("payment_record_state") == r.get("payment_state") and r.get("currency") == r.get("payment_currency") == "PKR" and
                 (total := number(r.get("total"))) is not None and total > 0 and number(r.get("amount_minor")) == total*100 and
                 (price := number(r.get("agreed_price"))) is not None and price > 0 and
                 (quantity := number(r.get("quantity"))) is not None and quantity > 0 and quantity == int(quantity) and stamp(r.get("completed_at"))]
    completed_now = [r for r in completed if within(r["completed_at"])]
    eligible = [r for r in completed_now if number(r.get("refund_minor")) == 0]
    sales_by_listing = defaultdict(list)
    for row in eligible:
        sales_by_listing[str(row["listing_id"])].append(row)

    listing_rows = []
    for listing in selected:
        identifier = str(listing["id"])
        own = engagement(by_listing[identifier], identifier)
        own = {key: own[key] for key in ("totals", "associatedClicks", "ctr", "uniqueIdentifiableViewers")}
        retained = retained_counts[identifier]
        views, contacts = own["totals"]["detail_view"], own["totals"]["contact_initiation"]
        completed_rows = sales_by_listing[identifier]
        available_quantity = max(0, int(listing.get("quantity") or 0)) if listing.get("status") == "active" and listing.get("availability") == "available" else 0
        elapsed = duration(max(start, stamp(listing["published_at"])) if stamp(listing.get("published_at")) else start, observed)
        sold_units = sum(int(r["quantity"]) for r in completed_rows)
        coverage = available_quantity*elapsed/sold_units if p.model == "professional" and available_quantity >= 2 and elapsed is not None and elapsed >= 7 and sold_units >= 3 else None
        listing_rows.append({"id": identifier, "title": listing.get("title") or "Untitled listing", "category": listing.get("category") or "Uncategorized",
            "condition": listing.get("condition"), "status": listing.get("status"), "price": listing.get("asking_price"), "currency": listing.get("currency"),
            "mediaId": listing.get("media_id") if listing.get("status") in {"active", "reserved", "sold"} else None,
            "currentSaves": int(listing.get("current_saves") or 0), "retainedSaves": retained,
            "availableQuantity": available_quantity if p.model == "professional" else None, "coverageDays": coverage,
            "listingAge": duration(listing.get("published_at"), p.observedThrough) if listing.get("status") == "active" else None,
            "engagement": own, "contactViewRatio": ratio(contacts, views), "saveViewRatio": ratio(retained, views),
            "completedOrders": len(completed_rows) if p.model == "professional" else None,
            "merchandise": float(sum((number(r["agreed_price"])*int(r["quantity"]) for r in completed_rows), Decimal(0))) if p.model == "professional" else None})

    # Current-thread outcomes and created-in-period cohort remain distinct.
    threads = [r for r in negotiations if within(r.get("created_at"))]
    messages = [o for n in negotiations for o in (n.get("proposals") or []) if within(o.get("created_at")) and o.get("currency") == "PKR"]
    resolved = [r for r in threads if r.get("status") in {"accepted", "rejected", "withdrawn", "expired", "cancelled"} and stamp(r.get("resolved_at"))]
    accepted = [r for r in negotiations if r.get("accepted_amount") is not None and within(r.get("accepted_at"))]
    discount_points = []
    for row in accepted:
        original, amount = number(row.get("asking_price_snapshot")), number(row.get("accepted_amount"))
        if original is not None and original > 0 and amount is not None and amount > 0:
            discount_points.append({"original": float(original), "accepted": float(amount), "discount": float((original-amount)/original*100)})
    first_response, resolution, accepted_reservation, reservation_completed = [], [], [], []
    for thread in threads:
        proposals = sorted(thread.get("proposals") or [], key=lambda o: str(o.get("created_at", "")))
        if proposals and proposals[0].get("status") in {"countered", "accepted", "rejected"} and (days := duration(proposals[0].get("created_at"), proposals[0].get("responded_at"))) is not None:
            first_response.append(days)
        if (days := duration(thread.get("created_at"), thread.get("resolved_at"))) is not None:
            resolution.append(days)
    # Accepted proposal IDs are private joins retained only inside Python input.
    proposal_threads = {str(o.get("id")): n for n in negotiations for o in n.get("proposals") or []}
    for reservation in reservations:
        if not within(reservation.get("created_at")):
            continue
        thread = proposal_threads.get(str(reservation.get("offer_id")))
        if thread and thread.get("accepted_offer_id") == reservation.get("offer_id") and thread.get("accepted_amount") is not None:
            if (days := duration(thread.get("accepted_at"), reservation.get("created_at"))) is not None:
                accepted_reservation.append(days)
    reservation_map = {str(r["id"]): r for r in reservations}
    for sale in completed_now:
        reservation = reservation_map.get(str(sale.get("reservation_id")))
        if reservation and (days := duration(reservation.get("created_at"), sale["completed_at"])) is not None:
            reservation_completed.append(days)

    first_sales = {}
    for sale in completed:
        key = str(sale["listing_id"])
        if key not in first_sales or stamp(sale["completed_at"]) < stamp(first_sales[key]["completed_at"]):
            first_sales[key] = sale
    durations, duration_groups = [], defaultdict(list)
    for listing in selected:
        first = first_sales.get(str(listing["id"]))
        if first and within(first["completed_at"]) and (days := duration(listing.get("published_at"), first["completed_at"])) is not None:
            durations.append(days)
            duration_groups[(listing.get("category") or "Uncategorized", first.get("condition_snapshot") or "Unknown")].append(days)

    active = [r for r in selected if r.get("status") == "active" and r.get("availability") == "available"]
    age = [v for r in active if (v := duration(r.get("published_at"), p.observedThrough)) is not None]
    geography = regional_distribution([{"locationId": r.get("location_id"), "label": r.get("region"), "level": "city"} for r in active], location_kind="listing")
    # Model/spec-controlled condition groups; no fabricated ordinal condition score.
    conditions = defaultdict(list)
    for listing in active:
        specification = listing.get("comparison_key") if "comparison_key" in listing else json.dumps(listing.get("attributes"), sort_keys=True) if listing.get("attributes") else None
        if listing.get("category_id") and listing.get("brand") and listing.get("model") and specification and listing.get("currency") == "PKR":
            key = (listing["category_id"], str(listing["brand"]).strip().casefold(), str(listing["model"]).strip().casefold(), specification)
            if (price := number(listing.get("asking_price"))) is not None and price > 0:
                conditions[key].append((listing, float(price)))
    condition_groups = []
    for rows in conditions.values():
        groups = defaultdict(list)
        for listing, price in rows:
            groups[listing.get("condition") or "Unknown"].append(price)
        eligible_groups = {c: values for c, values in groups.items() if len(values) >= 5}
        if len(eligible_groups) >= 2:
            for condition, values in eligible_groups.items():
                condition_groups.append({"label": f"{rows[0][0]['brand']} {rows[0][0]['model']} · {condition}", "count": len(values), "statistics": describe(values)})
    # Matrix compares activity ratios, never unsupported purchase conversion.
    matrix = []
    for category in sorted({r["category"] for r in listing_rows}):
        peers = [r for r in listing_rows if r["category"] == category and r["engagement"]["totals"]["detail_view"] >= 30 and (price := number(r.get("price"))) is not None and price > 0]
        ratios = [r["contactViewRatio" if p.model == "community" else "saveViewRatio"]["value"] for r in peers]
        if len(peers) < 4 or len(set(ratios)) < 2:
            continue
        median_x = float(np.median([r["engagement"]["totals"]["detail_view"] for r in peers])); median_y = float(np.median(ratios))
        for row, y in zip(peers, ratios):
            x = row["engagement"]["totals"]["detail_view"]
            matrix.append({"id": row["id"], "label": row["title"], "x": x, "y": y, "size": row["price"],
                "segment": f"{'Higher' if x >= median_x else 'Lower'} views · {'higher' if y >= median_y else 'lower'} activity ratio", "category": category,
                "medianViews": median_x, "medianRatio": median_y})

    commercial = None
    if p.model == "professional":
        revenue = sum((number(r["agreed_price"])*int(r["quantity"]) for r in eligible), Decimal(0))
        ranked = sorted([r for r in listing_rows if r["merchandise"] > 0], key=lambda r: (-r["merchandise"], r["title"]))
        running = Decimal(0); pareto = []
        for row in ranked:
            running += Decimal(str(row["merchandise"]))
            pareto.append({"label": row["title"], "count": row["merchandise"], "cumulativePercentage": float(running/revenue*100) if revenue else 0})
        commercial = {"completedSettledOrders": len(completed_now), "eligibleOrders": len(eligible), "excludedRefundOrders": len(completed_now)-len(eligible),
            "merchandise": float(revenue), "units": sum(int(r["quantity"]) for r in eligible), "pareto": pareto,
            "directOrders": sum(not r.get("offer_id") for r in eligible), "negotiatedOrders": sum(bool(r.get("offer_id")) for r in eligible),
            "definition": "Completed PKR transactions with matching recorded settlement and payment total; confirmed-refund orders excluded because refund allocation is unknown. Unit price × quantity, excluding delivery and HAVEN. Revenue is not profit."}
    stages = [{"label": "Detail views", "count": audience["totals"]["detail_view"]}]
    if p.model == "community":
        stages += [{"label": "Contact starts", "count": audience["totals"]["contact_initiation"]}]
    else:
        stages += [{"label": "Threads started", "count": len(threads)}, {"label": "Accepted agreements", "count": len(accepted)},
                   {"label": "Reservations created", "count": sum(within(r.get("created_at")) for r in reservations)}, {"label": "Completed settled orders", "count": len(completed_now)}]
    insight = {"id": "relay.observation-coverage", "title": "Collection is prospective", "message": "Visibility covers recorded browsing only. Older listing creation dates do not supply historical impressions.",
        "suggestion": None, "ruleId": "relay-coverage-v1", "observationCount": len(current), "reportingPeriod": audience["period"],
        "supportingMetrics": {"events": len(current), "collectionStartedAt": collection.isoformat()}, "threshold": 1, "baseline": None, "scope": p.model}
    if len(active) >= 5:
        insight = insight | {"id": "relay.active-supply", "title": "Available resale listings", "message": f"{len(active)} owned listings are active and available in the current selection. This is supply, not evidence of demand or sales.",
            "ruleId": "relay-current-supply-min5-v1", "observationCount": len(active), "supportingMetrics": {"activeListings": len(active), "minimum": 5}, "threshold": 5}
    insights = audience["insights"] + [insight]
    old_listings = [r for r in listing_rows if r["listingAge"] is not None and r["listingAge"] >= 90]
    if len(old_listings) >= 5:
        insights.append(insight | {"id": "relay.older-active", "title": "Older active listings", "ruleId": "relay-active-age90-min5-v1",
            "message": f"{len(old_listings)} selected active listings have been published for at least 90 days. Publication age does not explain why they remain available.",
            "suggestion": "Review current availability and listing disclosures before choosing any price change.", "observationCount": len(old_listings),
            "supportingMetrics": {"listings": len(old_listings), "minimum": 5, "ageDays": 90}, "threshold": 90})
    if p.model == "professional" and len(resolved) >= 10:
        accepted_count = sum(r.get("accepted_amount") is not None for r in resolved)
        insights.append(insight | {"id": "relay.resolved-agreements", "title": "Resolved negotiation outcomes", "ruleId": "relay-resolved-min10-v1",
            "message": f"{accepted_count} of {len(resolved)} resolved threads in the creation-period cohort reached an agreement. Pending threads are excluded; agreement is not completed sale.",
            "observationCount": len(resolved), "supportingMetrics": {"resolved": len(resolved), "accepted": accepted_count, "minimum": 10}, "threshold": 10})
    return {"status": "available" if selected else "zero_activity", "model": p.model, "audience": audience, "trends": trends,
        "sources": {metric: frequencies([r["source"] for r in current if r["type"] == metric]) for metric in ("impression", "listing_click", "detail_view", "contact_initiation")},
        "listings": listing_rows, "options": [{"id": str(r["id"]), "title": r.get("title"), "category": r.get("category"), "condition": r.get("condition"), "status": r.get("status"), "regionId": r.get("location_id"), "region": r.get("region")} for r in all_listings],
        "currentSaves": sum(r["currentSaves"] for r in listing_rows), "retainedSaves": len(saves),
        "contactViewRatio": ratio(audience["totals"]["contact_initiation"], audience["totals"]["detail_view"]),
        "ownerReportedSold": sum(r.get("status") == "sold" for r in selected) if p.model == "community" else None,
        "activity": funnel(stages, linked=False, cohort=None, unit="independent recorded activities"), "commercial": commercial,
        "negotiation": None if p.model == "community" else {"threadsStarted": len(threads), "proposals": len(messages), "counteroffers": sum(o.get("kind") == "counteroffer" for o in messages),
            "outcomes": frequencies([r.get("status") for r in threads]), "resolvedThreads": len(resolved), "pendingThreads": sum(r.get("status") == "open" for r in threads),
            "resolvedAcceptance": ratio(sum(r.get("accepted_amount") is not None for r in resolved), len(resolved), subset=True), "acceptedAgreements": len(accepted),
            "acceptedPrices": distribution([r.get("accepted_amount") for r in accepted]), "submittedPrices": distribution([o.get("amount") for o in messages if o.get("kind") == "offer"]),
            "discounts": distribution([r["discount"] for r in discount_points]), "discountPoints": discount_points,
            "pairedCorrelation": correlation([(r["original"], r["accepted"]) for r in discount_points]),
            "firstResponseDays": distribution(first_response), "resolutionDays": distribution(resolution), "acceptedToReservationDays": distribution(accepted_reservation), "reservationToCompletedDays": distribution(reservation_completed)},
        "duration": {"status": "available" if durations else "insufficient_data" if p.model == "professional" else "unavailable", "distribution": distribution(durations),
            "groups": [{"category": c, "condition": k, "statistics": describe(v)} for (c, k), v in duration_groups.items()],
            "definition": "Publication to first completed, settled sale per listing; first completion falls in the selected period. Completed-only selection bias; later units/sold-out time are not measured." if p.model == "professional" else "Owner-reported sold transition has no immutable timestamp in current source. updated_at is not a sold timestamp; no duration or sale price is inferred."},
        "activeAge": distribution(age), "geography": geography, "categories": frequencies([r.get("category") for r in active]),
        "conditions": {"status": "available" if condition_groups else "insufficient_data", "groups": condition_groups,
            "definition": "Current PKR asking prices, same category, brand, model and full recorded specifications; at least 5 observations per condition and 2 conditions. Missing specs excluded. No numeric condition score, correlation or causal claim."},
        "matrix": matrix, "insights": insights,
        "definitions": {"saves": "Current saves are a snapshot. Retained saves are still-existing saved rows dated in the period; unsaved history is unavailable.",
            "sources": "Each source distribution uses exactly the selected event type. Direct is a navigation source, not a viewer location.",
            "legacy": "Legacy daily authenticated views/cart/checkout remain separate in existing Professional reports; they are not added to shared qualified visibility.",
            "contact": "Contact starts measure button actions, not messages or conversations. Channel was not recorded; channel distribution is unavailable. Contact/view is an activity ratio, not attributed conversion.",
            "paths": "Direct and negotiated purchases are alternatives. These independent period counts have no shared visitor cohort or attribution window; no purchase conversion rate is calculated.",
            "matrix": "At least 30 detail views per listing and 4 category peers with varied ratios. Category median axes; Community contact/view or Professional retained-save/view activity ratio. Bubble area uses actual asking price. Sparse listings remain unclassified.",
            "reuse": "Active listings, completed Professional orders and Community owner-reported sold states are separate. No donation receipt, carbon, waste or lifespan estimate is inferred; lifecycle writes remain disabled."}}
