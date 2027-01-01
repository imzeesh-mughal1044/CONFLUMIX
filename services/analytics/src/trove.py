"""Validated descriptive analytics for TROVE records supplied by the API."""

from __future__ import annotations

import base64
from collections import Counter
from io import BytesIO
from typing import Any

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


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


def _figure_data_uri(figure: plt.Figure) -> str:
    output = BytesIO()
    figure.savefig(output, format="png", dpi=130, bbox_inches="tight", metadata={"Software": "CONFLUMIX Analytics"})
    plt.close(figure)
    return "data:image/png;base64," + base64.b64encode(output.getvalue()).decode("ascii")


def browse_analytics(payload: BrowseRequest) -> dict[str, Any]:
    raw_count = len(payload.records)
    frame = pd.DataFrame([record.model_dump() for record in payload.records])
    if frame.empty:
        return {"status": "no_data", "totalObservations": 0, "validObservations": 0,
                "excludedObservations": 0, "filters": payload.filters, "statistics": None,
                "charts": None, "histogramBins": [], "categoryAvailabilityRows": []}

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
    histogram_bins = []
    availability_rows = []
    if not prices.empty:
        figure, axis = plt.subplots(figsize=(6.4, 3.2))
        counts, edges, _ = axis.hist(prices, bins=min(10, max(3, int(np.sqrt(len(prices))))), color="#0B5D63", edgecolor="white")
        # Expose the exact existing plotted bins for semantic frontend rendering.
        histogram_bins = [{"from": float(edges[i]), "to": float(edges[i + 1]), "count": int(count)}
                          for i, count in enumerate(counts)]
        axis.set(title="Product price distribution", xlabel="Price (PKR)", ylabel="Products")
        figure.tight_layout()
        histogram = _figure_data_uri(figure)
    if not category_counts.empty:
        chart_frame = frame.assign(category=categories).loc[categories.ne("")].groupby("category", sort=True)["available"].mean().mul(100)
        availability_rows = [{"label": str(label), "value": float(value)} for label, value in chart_frame.items()]
        figure, axis = plt.subplots(figsize=(6.4, 3.4))
        chart_frame.plot.bar(ax=axis, color="#FF6B2C")
        axis.set(title="Availability by category", xlabel="", ylabel="Available (%)", ylim=(0, 100))
        axis.tick_params(axis="x", labelrotation=35)
        figure.tight_layout()
        availability_chart = _figure_data_uri(figure)

    return {"status": "available" if statistics else "insufficient_data", "totalObservations": total,
            "validObservations": int(valid_price.sum()),
            "excludedObservations": int((~valid_price).sum()) + duplicate_count,
            "filters": payload.filters, "statistics": statistics,
            "charts": {"priceHistogram": histogram, "categoryAvailability": availability_chart},
            "histogramBins": histogram_bins, "categoryAvailabilityRows": availability_rows}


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
        figure, axis = plt.subplots(figsize=(5.8, 3.1))
        axis.bar(list(frequency.keys()), list(frequency.values()), color="#0B5D63")
        axis.set(title="Verified rating distribution", xlabel="Rating", ylabel="Reviews")
        figure.tight_layout()
        chart = _figure_data_uri(figure)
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
