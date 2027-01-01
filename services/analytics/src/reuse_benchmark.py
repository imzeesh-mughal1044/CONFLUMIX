"""Descriptive RELAY asking and completed merchandise price evidence."""

import math
import os
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class BenchmarkObservation(BaseModel):
    price: float | None = None
    condition: str = ""
    locality: str = ""
    date: str = ""
    attributes: dict[str, str] = Field(default_factory=dict)
    originalAskingPrice: float | None = None
    negotiated: bool | None = None


class HistoricalObservation(BaseModel):
    listingId: str
    price: float | None = None
    date: str


class BenchmarkRequest(BaseModel):
    askingPrice: float = Field(ge=0)
    source: str = "asking"
    controlledModel: bool = True
    observations: list[BenchmarkObservation] = Field(default_factory=list, max_length=1000)
    historyObservations: list[HistoricalObservation] = Field(default_factory=list, max_length=5000)


def minimum_count(source: str) -> int:
    floor = 10 if source == "completed" else 5
    key = "REUSE_BENCHMARK_MIN_COMPLETED" if source == "completed" else "REUSE_BENCHMARK_MIN_ASKING"
    try:
        return max(floor, min(100, int(os.getenv(key, str(floor)))))
    except ValueError:
        return floor


def analyze_reuse_benchmark(payload: BenchmarkRequest) -> dict:
    """Never equate asking evidence with completed sales; return finite aggregates only."""
    if payload.source not in ("asking", "completed"):
        raise ValueError("Invalid price evidence source")
    minimum = minimum_count(payload.source)
    frame = pd.DataFrame([item.model_dump() for item in payload.observations])
    if frame.empty:
        return {"status": "insufficient", "count": 0, "minimumCount": minimum,
                "reason": "No comparable price observations are available."}
    prices = pd.to_numeric(frame.price, errors="coerce")
    valid = np.isfinite(prices) & (prices > 0)
    frame = frame.loc[valid].copy()
    if len(frame) < minimum:
        return {"status": "insufficient", "count": int(len(frame)), "minimumCount": minimum,
                "reason": f"Fewer than {minimum} valid comparable prices are available."}
    values = frame.price.to_numpy(dtype=float)
    q1, median, q3 = np.percentile(values, [25, 50, 75])
    iqr = q3 - q1
    # Valid unusual prices remain observations. Screening flags are descriptive,
    # never a license to remove genuine prices or narrow a displayed range.
    unusual = values[(values < q1 - 1.5 * iqr) | (values > q3 + 1.5 * iqr)] if len(values) >= 8 else []
    inliers = values  # Retain the established response fields for existing callers.
    lower, middle, upper = [float(x) for x in np.percentile(inliers, [25, 50, 75])]
    counts, edges = np.histogram(inliers, bins=min(8, max(3, int(math.sqrt(len(inliers))))))
    dates = pd.to_datetime(frame.date, errors="coerce", utc=True).dropna()
    group_minimum = minimum

    def grouped(field):
        groups = frame[frame[field].astype(str).str.strip() != ""].groupby(field)
        return [{"label": str(label), "count": int(len(group)),
                 "median": float(np.median(group.price.to_numpy(dtype=float)))}
                for label, group in groups if len(group) >= group_minimum]

    specification_heatmap = None
    if payload.source == "asking" and payload.controlledModel:
        spec_rows = []
        for row in frame.itertuples():
            for label, value in row.attributes.items():
                label = " ".join(label.casefold().split())
                value = " ".join(value.casefold().split())
                if label and value and row.condition:
                    # The other specifications form a fixed comparison stratum.
                    remaining = tuple(sorted((str(k), str(v)) for k, v in row.attributes.items() if str(k).casefold().strip() != label))
                    spec_rows.append((label, value, row.condition, row.price, remaining))
        if spec_rows:
            specs = pd.DataFrame(spec_rows, columns=["attribute", "specification", "condition", "price", "controls"])
            candidates = []
            for (attribute, controls), subset in specs.groupby(["attribute", "controls"]):
                if subset.specification.nunique() < 2 or subset.condition.nunique() < 2:
                    continue
                cells = [{"specification": str(spec), "condition": str(condition),
                          "count": int(len(group)), "median": float(np.median(group.price))}
                         for (spec, condition), group in subset.groupby(["specification", "condition"])
                         if len(group) >= minimum]
                if len(cells) >= 2:
                    candidates.append((sum(cell["count"] for cell in cells), str(attribute), cells))
            if candidates:
                _, attribute, cells = sorted(candidates, key=lambda item: (-item[0], item[1]))[0]
                specification_heatmap = {"attribute": attribute, "cells": cells}

    historical_trend = []
    if payload.source == "asking" and payload.historyObservations:
        history = pd.DataFrame([item.model_dump() for item in payload.historyObservations])
        history["date"] = pd.to_datetime(history.date, errors="coerce", utc=True)
        history["price"] = pd.to_numeric(history.price, errors="coerce")
        history = history[history.date.notna() & np.isfinite(history.price) & (history.price > 0)].copy()
        if not history.empty:
            history["month"] = history.date.dt.strftime("%Y-%m")
            history = history.sort_values("date").drop_duplicates(["listingId", "month"], keep="last")
            historical_trend = [{"month": str(month), "count": int(len(group)),
                                 "q1": float(np.percentile(group.price, 25)),
                                 "median": float(np.median(group.price)),
                                 "q3": float(np.percentile(group.price, 75))}
                                for month, group in history.groupby("month", sort=True)
                                if len(group) >= minimum]

    paired_comparison = []
    correlation = None
    if payload.source == "completed":
        paired = frame.copy()
        paired["originalAskingPrice"] = pd.to_numeric(paired.originalAskingPrice, errors="coerce")
        paired = paired[np.isfinite(paired.originalAskingPrice) & (paired.originalAskingPrice > 0) &
                        paired.negotiated.notna()].copy()
        if not paired.empty:
            paired["difference"] = paired.originalAskingPrice - paired.price
            paired["percentageDifference"] = paired.difference / paired.originalAskingPrice * 100
            for negotiated, group in paired.groupby("negotiated"):
                if len(group) >= minimum:
                    paired_comparison.append({"kind": "negotiated" if negotiated else "direct",
                                              "count": int(len(group)),
                                              "medianOriginalAsking": float(np.median(group.originalAskingPrice)),
                                              "medianCompletedPrice": float(np.median(group.price)),
                                              "medianDifference": float(np.median(group.difference)),
                                              "medianPercentageDifference": float(np.median(group.percentageDifference))})
            if len(paired) >= 20 and paired.originalAskingPrice.std() > 0 and paired.price.std() > 0:
                correlation = round(float(np.corrcoef(paired.originalAskingPrice, paired.price)[0, 1]), 3)

    return {"status": "available", "source": payload.source, "currency": "PKR",
            "count": int(len(inliers)), "rawCount": int(len(values)), "minimumCount": minimum,
            "adequacy": "adequate" if len(inliers) >= (30 if payload.source == "completed" else 20) else "limited",
            "excludedOutliers": 0, "unusualPriceCount": len(unusual),
            "outlierPolicy": "All valid observations retained; 1.5 IQR flags require at least eight observations.",
            "percentiles": {str(p): float(np.percentile(values, p, method="linear")) for p in (5, 25, 50, 75, 95)},
            "min": float(np.min(inliers)), "max": float(np.max(inliers)),
            "mean": round(float(np.mean(inliers)), 2), "median": middle,
            "q1": lower, "q3": upper, "iqr": upper - lower,
            "standardDeviation": round(float(np.std(inliers)), 2),
            "askingDifferenceFromMedian": round(payload.askingPrice - middle, 2),
            "askingPercentageDifferenceFromMedian": round((payload.askingPrice - middle) / middle * 100, 2) if middle else None,
            "coverageStart": dates.min().date().isoformat() if len(dates) else None,
            "coverageEnd": dates.max().date().isoformat() if len(dates) else None,
            "position": "below" if payload.askingPrice < lower else "above" if payload.askingPrice > upper else "within",
            "histogram": [{"from": float(edges[i]), "to": float(edges[i+1]), "count": int(n)}
                          for i, n in enumerate(counts)] if payload.source == "asking" else [],
            "conditionGroups": grouped("condition"), "locationGroups": grouped("locality"),
            "specificationHeatmap": specification_heatmap,
            "historicalTrend": historical_trend,
            "pairedComparison": paired_comparison, "pairedCorrelation": correlation}
