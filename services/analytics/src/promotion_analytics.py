"""Read-only TROVE promotion analysis from seller-scoped API input.

These are schedule and price observations, never sales or realized savings.
"""

from collections import Counter, defaultdict
from datetime import date, datetime, timedelta, timezone
from decimal import Decimal, ROUND_HALF_UP
from typing import Any

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class PromotionAnalysisRequest(BaseModel):
    promotions: list[dict[str, Any]] = Field(max_length=500)
    scopes: list[dict[str, Any]] = Field(max_length=5000)
    products: list[dict[str, Any]] = Field(max_length=1000)


def _status(promotion: dict[str, Any], today: date) -> str:
    if not promotion["enabled"]:
        return "disabled"
    if date.fromisoformat(str(promotion["start_date"])[:10]) > today:
        return "scheduled"
    if date.fromisoformat(str(promotion["end_date"])[:10]) < today:
        return "expired"
    return "active"


def _discounted(price: Decimal, discount_type: str, value: Decimal) -> Decimal:
    result = price * (Decimal(1) - value / Decimal(100)) if discount_type == "percentage" else price - value
    return result.quantize(Decimal(1), rounding=ROUND_HALF_UP)


def promotion_analytics(payload: PromotionAnalysisRequest) -> dict[str, Any]:
    today = datetime.now(timezone(timedelta(hours=5))).date()
    promotions = payload.promotions
    products = {str(item["id"]): item for item in payload.products}
    scopes_by_promotion: dict[str, dict[str, set[str]]] = defaultdict(lambda: {"products": set(), "categories": set()})
    for scope in payload.scopes:
        target = scopes_by_promotion[str(scope["promotion_id"])]
        if scope.get("product_id") is not None:
            target["products"].add(str(scope["product_id"]))
        if scope.get("category_id") is not None:
            target["categories"].add(str(scope["category_id"]))

    status_counts = Counter(_status(p, today) for p in promotions)
    observations: list[dict[str, Any]] = []
    promoted_ids: set[str] = set()
    for promotion in promotions:
        if _status(promotion, today) not in ("active", "scheduled"):
            continue
        selected = scopes_by_promotion[str(promotion["id"])]
        discount_value = Decimal(str(promotion["discount_value"]))
        for product_id, product in products.items():
            if product.get("status") != "published" or product.get("price") is None:
                continue
            if product_id not in selected["products"] and str(product.get("category_id")) not in selected["categories"]:
                continue
            original = Decimal(str(product["price"]))
            if original <= 0 or promotion["discount_type"] == "fixed" and discount_value >= original:
                continue
            discounted = _discounted(original, str(promotion["discount_type"]), discount_value)
            if discounted < 0:
                continue
            promoted_ids.add(product_id)
            observations.append({
                "promotionId": str(promotion["id"]), "productId": product_id,
                "product": str(product["title"]), "category": str(product.get("category") or "Uncategorized"),
                "originalPrice": float(original), "discountedPrice": float(discounted),
                "savings": float(original - discounted),
                "effectivePercent": round(float((original - discounted) / original * 100), 2),
            })

    values = np.array([item["effectivePercent"] for item in observations], dtype=float)
    if len(values):
        summary_stats: dict[str, float | None] = {
            "meanPercent": round(float(np.mean(values)), 2),
            "medianPercent": round(float(np.median(values)), 2),
            "minimumPercent": round(float(np.min(values)), 2),
            "maximumPercent": round(float(np.max(values)), 2),
            "firstQuartilePercent": round(float(np.percentile(values, 25)), 2),
            "thirdQuartilePercent": round(float(np.percentile(values, 75)), 2),
        }
    else:
        summary_stats = {key: None for key in ("meanPercent", "medianPercent", "minimumPercent",
                                                   "maximumPercent", "firstQuartilePercent", "thirdQuartilePercent")}

    histogram, edges = np.histogram(values, bins=np.arange(0, 101, 10))
    distribution = [{"label": f"{int(edges[i])}–{int(edges[i + 1])}%", "count": int(count)}
                    for i, count in enumerate(histogram)]
    category_products: dict[str, set[str]] = defaultdict(set)
    for item in observations:
        category_products[item["category"]].add(item["productId"])
    categories = [{"category": name, "productCount": len(ids)} for name, ids in
                  sorted(category_products.items(), key=lambda pair: (-len(pair[1]), pair[0]))]

    created = pd.to_datetime([p["created_at"] for p in promotions], utc=True, errors="coerce")
    created_days = Counter(value.date().isoformat() for value in created if not pd.isna(value))
    activity = []
    calendar = []
    for offset in range(-29, 31):
        day = today + timedelta(days=offset)
        active_count = sum(bool(p["enabled"]) and date.fromisoformat(str(p["start_date"])[:10]) <= day
                           <= date.fromisoformat(str(p["end_date"])[:10]) for p in promotions)
        point = {"date": day.isoformat(), "created": created_days.get(day.isoformat(), 0),
                 "scheduledOrActive": active_count, "future": offset > 0}
        calendar.append(point)
        if offset <= 0:
            activity.append(point)

    return {
        "status": "ok" if promotions else "no_data",
        "summary": {"total": len(promotions), "active": status_counts["active"],
                    "scheduled": status_counts["scheduled"], "expired": status_counts["expired"],
                    "disabled": status_counts["disabled"], "distinctPromotedProducts": len(promoted_ids),
                    "discountObservations": len(observations), **summary_stats},
        "priceComparison": sorted(observations, key=lambda item: (-item["savings"], item["productId"]))[:12],
        "discountDistribution": distribution,
        "activity": activity,
        "calendar": calendar,
        "categoryDistribution": categories,
        "performance": {"status": "unavailable", "reason": "No order-level promotion attribution is implemented; sales and redemption metrics cannot be calculated."},
        "definitions": {"discountUnit": "Current published product × active or scheduled promotion",
                        "savings": "Hypothetical per-unit PKR savings at current base price, not realized sales",
                        "category": "Distinct currently published promoted products per category",
                        "calendar": "Count of enabled promotion schedules overlapping each local calendar day (Asia/Karachi)",
                        "activity": "Promotion creation count and enabled scheduled/active count per day, not sales"},
    }
