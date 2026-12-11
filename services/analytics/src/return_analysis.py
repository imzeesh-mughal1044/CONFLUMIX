"""NPM-15 descriptive return analysis from seller-authorized persisted records."""
from __future__ import annotations

from typing import Any

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class CompletedOrder(BaseModel):
    order_id: str
    category: str


class ReturnObservation(BaseModel):
    id: str
    order_id: str
    item_id: str
    reason: str
    status: str
    requested_at: str
    category: str
    product_id: str | None = None


class ReturnAnalysisRequest(BaseModel):
    completed_orders: list[CompletedOrder] = Field(default_factory=list, max_length=20000)
    returns: list[ReturnObservation] = Field(default_factory=list, max_length=20000)


REASONS = (
    "wrong_size", "compatibility_problem", "description_mismatch",
    "wrong_product", "damaged_product", "quality_issue",
    "missing_feature", "changed_mind", "other",
)


def analyze_returns(payload: ReturnAnalysisRequest) -> dict[str, Any]:
    cohort = pd.DataFrame([row.model_dump() for row in payload.completed_orders])
    source = pd.DataFrame([row.model_dump() for row in payload.returns])
    empty = {"status": "no_data", "source": "authorized_persisted_trove_returns",
             "requestCount": 0, "returnedOrderCount": 0,
             "completedOrderCount": int(cohort["order_id"].nunique()) if not cohort.empty else 0,
             "returnRate": None, "reasonFrequency": [], "pareto": [],
             "categoryReason": [], "monthlyTrend": [], "categoryRates": [],
             "mostFrequentReason": None, "quality": {"input": len(source), "duplicatesRemoved": 0, "invalidRows": 0}}
    if source.empty:
        return {**empty, "returnRate": 0.0 if empty["completedOrderCount"] else None}
    source = source.drop_duplicates(subset=["id"], keep="last").copy()
    duplicates = len(payload.returns) - len(source)
    source["date"] = pd.to_datetime(source["requested_at"], errors="coerce", utc=True)
    source["reason"] = source["reason"].astype(str).str.strip().str.lower()
    source["category"] = source["category"].astype(str).str.strip().replace("", "Uncategorized")
    valid = (source["date"].notna() & source["reason"].isin(REASONS)
             & source["status"].isin(["requested", "approved", "rejected", "received", "completed", "cancelled"]))
    invalid = int((~valid).sum())
    source = source.loc[valid].copy()
    if source.empty:
        return {**empty, "status": "insufficient_data",
                "quality": {"input": len(payload.returns), "duplicatesRemoved": duplicates, "invalidRows": invalid}}
    frequency = source["reason"].value_counts().sort_values(ascending=False)
    total = int(frequency.sum())
    percentages = np.divide(frequency.to_numpy(dtype=float) * 100, total).round(1)
    cumulative = np.minimum(100, np.cumsum(percentages)).round(1)
    pareto = [{"reason": str(reason), "count": int(count),
               "percentage": float(percentages[index]), "cumulativePercentage": float(cumulative[index])}
              for index, (reason, count) in enumerate(frequency.items())]
    cross = pd.crosstab(source["category"], source["reason"])
    heatmap = [{"category": str(category), "reason": str(reason), "count": int(cross.loc[category, reason])}
               for category in cross.index for reason in cross.columns]
    monthly = source.set_index("date").resample("MS").size()
    trend = [{"period": month.strftime("%Y-%m"), "count": int(count)} for month, count in monthly.items()]
    denominator = int(cohort["order_id"].nunique()) if not cohort.empty else 0
    cohort_ids = set(cohort["order_id"]) if not cohort.empty else set()
    completed_returns = source.loc[(source["status"] == "completed") &
                                   source["order_id"].isin(cohort_ids)]
    returned = int(completed_returns["order_id"].nunique())
    rate = float(np.round(returned / denominator * 100, 1)) if denominator else None
    category_rates: list[dict[str, Any]] = []
    if not cohort.empty:
        for category, records in cohort.groupby("category"):
            count = int(records["order_id"].nunique())
            category_ids = set(records["order_id"])
            affected = int(completed_returns.loc[
                (completed_returns["category"] == category) &
                completed_returns["order_id"].isin(category_ids), "order_id"].nunique())
            category_rates.append({"category": str(category), "completedOrders": count,
                                   "returnedOrders": affected,
                                   "returnRate": float(np.round(affected / count * 100, 1)) if count else None})
    return {"status": "available", "source": "authorized_persisted_trove_returns",
            "requestCount": total, "returnedOrderCount": returned,
            "completedOrderCount": denominator, "returnRate": rate,
            "reasonFrequency": [{"reason": str(reason), "count": int(count)} for reason, count in frequency.items()],
            "pareto": pareto, "categoryReason": heatmap, "monthlyTrend": trend,
            "categoryRates": category_rates, "mostFrequentReason": str(frequency.index[0]),
            "quality": {"input": len(payload.returns), "duplicatesRemoved": duplicates, "invalidRows": invalid}}
