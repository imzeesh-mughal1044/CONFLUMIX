"""Descriptive RELAY seller listing analysis over API-authorized records."""

from __future__ import annotations

from collections import Counter
from decimal import Decimal, InvalidOperation
from typing import Any

import pandas as pd
from pydantic import BaseModel, Field


class ReuseSellerRequest(BaseModel):
    listings: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    offers: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    transactions: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    from_date: str | None = None
    to_date: str | None = None


STATUSES = ("active", "draft", "reserved", "sold", "removed", "expired", "transitioned")
CONDITIONS = ("new", "like_new", "good", "fair", "needs_repair", "refurbished")


def _price(value: Any) -> Decimal | None:
    try:
        number = Decimal(str(value))
        return number if number.is_finite() and number >= 0 else None
    except (InvalidOperation, TypeError, ValueError):
        return None


def analyze_reuse_seller(request: ReuseSellerRequest) -> dict[str, Any]:
    seen: set[str] = set()
    rows: list[dict[str, Any]] = []
    invalid = 0
    for row in request.listings:
        identifier = str(row.get("id", ""))
        if not identifier or identifier in seen:
            invalid += 1
            continue
        seen.add(identifier)
        status = str(row.get("status", ""))
        if status not in STATUSES or (status == "removed" and not row.get("published_at")):
            invalid += 1
            continue
        rows.append(row)

    status_counts = Counter(str(row["status"]) for row in rows)
    current = [row for row in rows if row["status"] == "active"]
    available = sum(row.get("availability") == "available" for row in current)
    category_counts = Counter(str(row.get("category") or "Uncategorized") for row in current)
    condition_counts = Counter(str(row.get("condition")) for row in current if row.get("condition") in CONDITIONS)
    prices = sorted(price for row in current if (price := _price(row.get("asking_price"))) is not None)
    mean = sum(prices, Decimal(0)) / len(prices) if prices else None
    median = (prices[(len(prices) - 1) // 2] + prices[len(prices) // 2]) / 2 if prices else None

    activity = pd.DataFrame([{"created_at": row.get("created_at")} for row in rows])
    weeks: list[dict[str, Any]] = []
    if not activity.empty:
        dates = pd.to_datetime(activity["created_at"], utc=True, errors="coerce").dt.tz_convert("Asia/Karachi")
        valid = dates.dropna()
        if request.from_date:
            valid = valid[valid.dt.date >= pd.Timestamp(request.from_date).date()]
        if request.to_date:
            valid = valid[valid.dt.date <= pd.Timestamp(request.to_date).date()]
        if not valid.empty:
            # Monday starts; a listing contributes exactly once to its creation week.
            days = valid.dt.date.map(lambda day: day - pd.Timedelta(days=day.weekday()))
            counts = days.value_counts().sort_index()
            weeks = [{"week": day.isoformat(), "count": int(count)} for day, count in counts.items()]

    # The API sends only negotiations for this seller. Each thread contributes
    # once to the denominator, even when it contains multiple counteroffers.
    threads: dict[str, dict[str, Any]] = {}
    valid_proposals: list[Decimal] = []
    for offer in request.offers:
        identifier = str(offer.get("negotiation_id", ""))
        if not identifier or offer.get("status") not in {"open", "accepted", "rejected", "withdrawn", "expired", "cancelled"}:
            continue
        threads.setdefault(identifier, offer)
        amount = _price(offer.get("amount"))
        if amount is not None and amount > 0:
            valid_proposals.append(amount)
    offer_statuses = Counter(str(thread["status"]) for thread in threads.values())
    ever_accepted = sum(bool(thread.get("ever_accepted")) for thread in threads.values())
    submitted = len(threads)
    # Acceptance is an agreement, not payment or a completed sale.
    acceptance_rate = round(100 * ever_accepted / submitted, 1) if submitted else None
    proposal_median = None
    if valid_proposals:
        ordered = sorted(valid_proposals)
        midpoint = len(ordered) // 2
        proposal_median = (ordered[midpoint] if len(ordered) % 2 else
                           (ordered[midpoint - 1] + ordered[midpoint]) / 2).quantize(Decimal("0.01"))

    completed: list[dict[str, Any]] = []
    completed_ids: set[str] = set()
    for transaction in request.transactions:
        identifier = str(transaction.get("id", ""))
        if not identifier or identifier in completed_ids:
            continue
        completed_ids.add(identifier)
        completed_at = pd.to_datetime(transaction.get("completed_at"), utc=True, errors="coerce")
        if pd.isna(completed_at):
            continue
        local_day = completed_at.tz_convert("Asia/Karachi").date()
        if request.from_date and local_day < pd.Timestamp(request.from_date).date():
            continue
        if request.to_date and local_day > pd.Timestamp(request.to_date).date():
            continue
        completed.append(transaction)
    totals = sorted(amount for transaction in completed
                    if (amount := _price(transaction.get("order_total"))) is not None)
    completed_median = ((totals[(len(totals) - 1) // 2] + totals[len(totals) // 2]) / 2
                        if totals else None)
    sale_days = []
    for transaction in completed:
        published = pd.to_datetime(transaction.get("published_at"), utc=True, errors="coerce")
        finished = pd.to_datetime(transaction.get("completed_at"), utc=True, errors="coerce")
        if not pd.isna(published) and not pd.isna(finished) and finished >= published:
            sale_days.append((finished - published).total_seconds() / 86400)
    sale_days.sort()
    sale_median = ((sale_days[(len(sale_days) - 1) // 2] + sale_days[len(sale_days) // 2]) / 2
                   if sale_days else None)

    return {
        "status": "available" if rows else "no_data",
        "snapshot": {
            "total": len(rows), "published": status_counts["active"],
            "drafts": status_counts["draft"], "reserved": status_counts["reserved"],
            "sold": status_counts["sold"], "deactivated": status_counts["removed"],
            "available": available,
            "averageAskingPrice": str(mean.quantize(Decimal("0.01"))) if mean is not None else None,
            "medianAskingPrice": str(median.quantize(Decimal("0.01"))) if median is not None else None,
            "askingPriceSample": len(prices),
        },
        "charts": {
            "weeklyListingActivity": weeks,
            "statusDistribution": [{"label": {"active": "Published", "removed": "Deactivated"}.get(name, name.title()), "count": status_counts[name]} for name in STATUSES],
            "categoryDistribution": [{"label": name, "count": count} for name, count in sorted(category_counts.items(), key=lambda pair: (-pair[1], pair[0]))],
            "conditionDistribution": [{"label": name.replace("_", " ").title(), "count": condition_counts[name]} for name in CONDITIONS],
        },
        "definitions": {
            "snapshot": "Current seller-owned RELAY listing states; never-published removed drafts are excluded.",
            "askingPrice": "Arithmetic mean and median of valid nonnegative current asking prices on active listings; this is not sale value or revenue.",
            "activity": "Listings created per Pakistan-local Monday week. Date range applies only to this activity series, not current snapshot measures.",
            "categoryAndCondition": "Current active listings only. A listing contributes once to each distribution.",
        },
        "dataQuality": {"excludedRows": invalid, "askingPriceSample": len(prices)},
        "offerAnalysis": {
            "submittedNegotiations": submitted,
            "everAccepted": ever_accepted,
            "acceptanceRatePercent": acceptance_rate,
            "proposalCount": len(valid_proposals),
            "medianProposedAmount": str(proposal_median) if proposal_median is not None else None,
            "statusDistribution": [{"label": status.title(), "count": offer_statuses[status]}
                                   for status in ("open", "accepted", "rejected", "withdrawn", "expired", "cancelled")],
            "definition": "Accepted at least once / all submitted seller negotiations. Accepted offers are agreements, not sales. Proposal amounts include counteroffers and are not realized prices.",
        },
        "completedTransactions": {
            "count": len(completed),
            "orderValueSample": len(totals),
            "medianOrderValue": str(completed_median.quantize(Decimal("0.01"))) if completed_median is not None else None,
            "returnRequestCount": sum(bool(transaction.get("has_return")) for transaction in completed),
            "medianDaysFromPublication": round(sale_median, 1) if sale_median is not None else None,
            "timeToSaleSample": len(sale_days),
            "definition": "Completed seller-owned RELAY orders by Pakistan-local completion date. Order value includes delivery charge; it is not settled payment or realized revenue. Return requests remain separate. Time to sale is publication to completed handover or delivery, for valid timestamps only.",
        },
    }
