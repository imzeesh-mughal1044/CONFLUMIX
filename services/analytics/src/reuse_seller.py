"""Descriptive RELAY seller listing analysis over API-authorized records."""

from __future__ import annotations

from collections import Counter
from decimal import Decimal, InvalidOperation
from typing import Any

import pandas as pd
from pydantic import BaseModel, Field


class ReuseSellerRequest(BaseModel):
    listings: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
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
    }
