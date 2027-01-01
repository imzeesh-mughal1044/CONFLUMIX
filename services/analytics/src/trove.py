"""Validated descriptive analytics for TROVE records supplied by the API."""

from __future__ import annotations

from collections import Counter
from typing import Any

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field
from . import charts


class BrowseRecord(BaseModel):
    id: str
    price: Any = None
    category: str | None = None
    available: bool = False


class BrowseRequest(BaseModel):
    records: list[BrowseRecord] = Field(default_factory=list, max_length=10000)
    filters: dict[str, str | float | None] = Field(default_factory=dict)


class ProductRequest(BaseModel):
    product_id: str
    applicable_fields: dict[str, bool] = Field(default_factory=dict)
    ratings: list[Any] = Field(default_factory=list, max_length=10000)
    return_reasons: list[str | None] = Field(default_factory=list, max_length=10000)


def browse_analytics(payload: BrowseRequest) -> dict[str, Any]:
    raw_count = len(payload.records)
    frame = pd.DataFrame([record.model_dump() for record in payload.records])
    if frame.empty:
        return {"status": "no_data", "totalObservations": 0, "validObservations": 0,
                "excludedObservations": 0, "filters": payload.filters, "statistics": None,
                "charts": None}

    frame = frame.drop_duplicates(subset=["id"], keep="last")
    duplicate_count = raw_count - len(frame)
    frame["price"] = pd.to_numeric(frame["price"], errors="coerce")
    valid_price = frame["price"].notna() & np.isfinite(frame["price"]) & (frame["price"] >= 0)
    prices = frame.loc[valid_price, "price"].astype(float)
    categories = frame["category"].fillna("").astype(str).str.strip()
    category_counts = categories[categories.ne("")].value_counts()
    total = len(frame)
    available = int(frame["available"].fillna(False).astype(bool).sum())
    if prices.empty:
        statistics = None
    else:
        quartiles = prices.quantile([0.25, 0.5, 0.75]) if len(prices) >= 4 else None
        statistics = {
            "meanPrice": float(prices.mean()), "medianPrice": float(prices.median()),
            "minimumPrice": float(prices.min()), "maximumPrice": float(prices.max()),
            "priceRange": float(prices.max() - prices.min()),
            "quartiles": None if quartiles is None else {
                "q1": float(quartiles.loc[0.25]), "q2": float(quartiles.loc[0.5]), "q3": float(quartiles.loc[0.75])},
            "mostFrequentCategory": None if category_counts.empty else str(category_counts.index[0]),
            "availabilityPercentage": float((available / total) * 100) if total else None,
        }

    histogram = None
    availability_chart = None
    if not prices.empty:
        histogram = charts.data_uri(charts.histogram(prices, min(10, max(3, int(np.sqrt(len(prices))))),
            "Product price distribution", "Price (PKR)", "Products", height=416))
    if not category_counts.empty:
        chart_frame = frame.assign(category=categories).loc[categories.ne("")].groupby("category", sort=True)["available"].mean().mul(100)
        availability_chart = charts.data_uri(charts.bars(chart_frame.index, chart_frame.values,
            "Availability by category", "", "Available (%)", color=charts.ORANGE, percentage=True))

    return {"status": "available" if statistics else "insufficient_data", "totalObservations": total,
            "validObservations": int(valid_price.sum()),
            "excludedObservations": int((~valid_price).sum()) + duplicate_count,
            "filters": payload.filters, "statistics": statistics,
            "charts": {"priceHistogram": histogram, "categoryAvailability": availability_chart}}


def product_analytics(payload: ProductRequest) -> dict[str, Any]:
    numeric = pd.to_numeric(pd.Series(payload.ratings, dtype="object"), errors="coerce")
    valid = numeric[numeric.isin([1, 2, 3, 4, 5])].astype(int)
    frequency = {str(value): int((valid == value).sum()) for value in range(1, 6)}
    percentages = {key: (count / len(valid) * 100 if len(valid) else 0.0) for key, count in frequency.items()}
    applicable = len(payload.applicable_fields)
    completed = sum(bool(value) for value in payload.applicable_fields.values())
    reasons = [reason.strip() for reason in payload.return_reasons if reason and reason.strip()]
    reason_counts = Counter(reasons)
    top_reason = reason_counts.most_common(1)[0][0] if reason_counts else None
    chart = None
    if len(valid):
        chart = charts.data_uri(charts.bars(frequency.keys(), frequency.values(),
            "Verified rating distribution", "Rating", "Reviews", width=754, height=403))
    return {
        "status": "available" if len(valid) else "insufficient_data",
        "totalObservations": len(payload.ratings), "validObservations": len(valid),
        "excludedObservations": len(payload.ratings) - len(valid),
        "meanRating": float(valid.mean()) if len(valid) else None,
        "medianRating": float(valid.median()) if len(valid) else None,
        "ratingFrequency": frequency, "ratingPercentages": percentages,
        "listingCompletenessPercentage": (completed / applicable * 100) if applicable else None,
        "mostFrequentReturnReason": top_reason,
        "ratingDistributionChart": chart,
    }
