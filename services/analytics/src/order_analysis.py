"""NPM-14 descriptive analysis of API-scoped, persisted TROVE orders."""

from __future__ import annotations

from typing import Any

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class OrderObservation(BaseModel):
    id: str
    placed_at: str
    status: str
    total: Any
    quantity: Any


class OrderAnalysisRequest(BaseModel):
    orders: list[OrderObservation] = Field(default_factory=list, max_length=20000)


VALID_STATUSES = {
    "pending", "confirmed", "processing", "completed", "cancelled",
    "return_requested", "return_approved", "return_rejected", "returned",
}
IQR_MINIMUM = 8


def analyze_orders(payload: OrderAnalysisRequest) -> dict[str, Any]:
    rows = pd.DataFrame([order.model_dump() for order in payload.orders])
    raw_count = len(rows)
    if rows.empty:
        return {
            "status": "no_data", "source": "authorized_persisted_trove_orders",
            "count": 0, "statusCounts": {}, "typicalValue": None,
            "outliers": {"status": "insufficient_data", "minimum": IQR_MINIMUM, "count": None},
            "quality": {"input": 0, "duplicatesRemoved": 0, "invalidRows": 0},
        }
    rows = rows.drop_duplicates(subset=["id"], keep="last").copy()
    duplicates = raw_count - len(rows)
    rows["placed"] = pd.to_datetime(rows["placed_at"], errors="coerce", utc=True)
    rows["amount"] = pd.to_numeric(rows["total"], errors="coerce")
    rows["units"] = pd.to_numeric(rows["quantity"], errors="coerce")
    rows["status"] = rows["status"].astype(str).str.strip().str.lower()
    valid = (
        rows["placed"].notna() & rows["amount"].notna() &
        np.isfinite(rows["amount"]) & (rows["amount"] >= 0) &
        rows["units"].notna() & np.isfinite(rows["units"]) &
        (rows["units"] > 0) & (rows["units"] % 1 == 0) &
        rows["status"].isin(VALID_STATUSES)
    )
    invalid = int((~valid).sum())
    rows = rows.loc[valid].copy()
    if rows.empty:
        return {
            "status": "insufficient_data", "source": "authorized_persisted_trove_orders",
            "count": 0, "statusCounts": {}, "typicalValue": None,
            "outliers": {"status": "insufficient_data", "minimum": IQR_MINIMUM, "count": None},
            "quality": {"input": raw_count, "duplicatesRemoved": duplicates, "invalidRows": invalid},
        }
    amounts = rows["amount"].to_numpy(dtype=float)
    status_counts = rows["status"].value_counts()
    outliers: dict[str, Any] = {"status": "insufficient_data", "minimum": IQR_MINIMUM, "count": None}
    if len(rows) >= IQR_MINIMUM:
        q1 = float(rows["amount"].quantile(0.25))
        q3 = float(rows["amount"].quantile(0.75))
        high = q3 + 1.5 * (q3 - q1)
        outliers = {"status": "available", "minimum": IQR_MINIMUM,
                    "count": int((rows["amount"] > high).sum()), "upperFence": high}
    return {
        "status": "available", "source": "authorized_persisted_trove_orders",
        "count": len(rows), "statusCounts": {str(k): int(v) for k, v in status_counts.items()},
        "period": {"from": rows["placed"].min().isoformat(), "to": rows["placed"].max().isoformat()},
        "typicalValue": {"mean": float(np.mean(amounts)), "median": float(np.median(amounts)),
                         "populationStdDev": float(np.std(amounts, ddof=0))},
        "quantity": {"total": int(rows["units"].sum()), "meanPerOrder": float(np.mean(rows["units"]))},
        "outliers": outliers,
        "quality": {"input": raw_count, "duplicatesRemoved": duplicates, "invalidRows": invalid},
        "interpretation": "Order-value outliers are descriptive and do not imply fraud or verified revenue.",
    }
