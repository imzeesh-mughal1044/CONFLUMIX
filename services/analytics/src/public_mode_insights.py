from .geography import geographic_labels
"""Public RELAY/HAVEN summaries from existing API-authorized discovery readers."""
from datetime import datetime
from typing import Literal
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field, field_validator


class PublicInsightsRequest(BaseModel):
    mode: Literal["reuse", "donations"]
    records: list[dict] = Field(default_factory=list, max_length=2000)
    filters: dict[str, str] = Field(default_factory=dict)
    asOf: datetime

    @field_validator("filters")
    @classmethod
    def valid_filters(cls, values):
        if values.get("range", "") not in ("", "7", "30", "90", "year", "custom"):
            raise ValueError("Invalid date range")
        if values.get("range") == "custom":
            dates = pd.to_datetime([values.get("start"), values.get("end")], errors="coerce", format="%Y-%m-%d")
            if dates.isna().any() or dates[0] > dates[1]:
                raise ValueError("Invalid custom dates")
        bounds = []
        for key in ("minPrice", "maxPrice"):
            n = float(values[key]) if values.get(key) else None
            if n is not None and (not np.isfinite(n) or n < 0):
                raise ValueError("Invalid price")
            bounds.append(n)
        if all(n is not None for n in bounds) and bounds[0] > bounds[1]:
            raise ValueError("Inverted price bounds")
        return values


def public_insights(payload: PublicInsightsRequest) -> dict:
    f = payload.filters
    now = pd.Timestamp(payload.asOf)
    now = now.tz_localize("UTC") if now.tzinfo is None else now.tz_convert("UTC")
    local = now.tz_convert("Asia/Karachi")
    period = f.get("range") or "90"
    end = now
    if period == "custom":
        start = pd.Timestamp(f["start"]).tz_localize("Asia/Karachi").tz_convert("UTC")
        end = (pd.Timestamp(f["end"]) + pd.Timedelta(days=1)).tz_localize("Asia/Karachi").tz_convert("UTC")
    elif period == "year":
        start = pd.Timestamp(year=local.year, month=1, day=1, tz="Asia/Karachi").tz_convert("UTC")
    else:
        start = now - pd.Timedelta(days=int(period))
    frame = pd.DataFrame(payload.records).reindex(columns=["id", "kind", "category", "categoryName", "locality", "locationId", "localityId", "locationContext", "createdAt", "status", "availability", "condition", "classification", "price", "urgency"])
    frame["locality"] = geographic_labels(frame)
    duplicates = int(frame.duplicated(["kind", "id"]).sum())
    frame = frame[frame.id.notna()].drop_duplicates(["kind", "id"]).copy()
    dates = pd.to_datetime(frame.createdAt, utc=True, errors="coerce", format="mixed")
    invalid_dates = int((dates.isna() | dates.gt(now)).sum())
    facets = {"categories": [{"id": str(k), "name": str(g.categoryName.iloc[0])} for k, g in frame[frame.category.notna()].groupby("category", sort=True)],
              "localities": sorted(frame.locality.dropna().loc[lambda x: x.ne("")].astype(str).unique().tolist())}
    mask = dates.notna() & dates.ge(start) & dates.le(now) & (dates.lt(end) if period == "custom" else dates.le(end))
    for key in ("category", "locality", "condition", "status"):
        if f.get(key):
            mask &= frame[key].eq(f[key])
    if payload.mode == "reuse":
        prices = pd.to_numeric(frame.price, errors="coerce")
        for key, op in (("minPrice", prices.ge), ("maxPrice", prices.le)):
            if f.get(key):
                mask &= op(float(f[key]))
    else:
        if (f.get("recordType") or "all") != "all":
            mask &= frame.kind.eq("resource" if f["recordType"] == "resources" else "need")
        if f.get("urgency"):
            mask &= frame.urgency.eq({"priority": "urgent", "none": "none"}.get(f["urgency"], f["urgency"]))
    rows = frame[mask].copy()
    def frequency(data, column):
        return [{"label": str(k), "value": int(v)} for k, v in data[column].fillna("Unknown").value_counts().sort_index().items()]
    charts, metrics = {}, {}
    if payload.mode == "reuse":
        numbers = pd.to_numeric(rows.price, errors="coerce")
        valid = numbers.notna() & np.isfinite(numbers) & numbers.ge(0)
        prices = numbers[valid]
        ages = ((now - dates[mask]).dt.total_seconds() / 86400).apply(np.floor)
        metric = lambda value: round(float(value), 2) if len(prices) else None
        metrics = {"published": len(rows), "available": int(rows.availability.eq("available").sum()),
                   "averageDays": round(float(ages.mean()), 2) if len(ages) else None,
                   "medianDays": float(ages.median()) if len(ages) else None,
                   "averagePrice": metric(prices.mean()), "medianPrice": metric(prices.median()),
                   "minimumPrice": metric(prices.min()), "maximumPrice": metric(prices.max())}
        charts = {"categories": frequency(rows, "categoryName"), "conditions": frequency(rows, "condition"),
                  "classifications": frequency(rows, "classification"), "statuses": frequency(rows, "status")}
        bins = pd.cut(ages, [-1, 7, 30, 60, 90, np.inf], labels=["0–7 days", "8–30 days", "31–60 days", "61–90 days", "More than 90 days"])
        charts["ages"] = [{"label": str(k), "value": int(v)} for k, v in bins.value_counts(sort=False).items() if v]
        with_prices = rows[valid].copy()
        with_prices["price"] = prices
        charts["categoryPrices"] = [{"label": str(k), "value": float(v)} for k, v in with_prices.groupby("categoryName").price.median().items()]
    else:
        resources, needs = rows[rows.kind.eq("resource")], rows[rows.kind.eq("need")]
        metrics = {"resourceRecords": len(resources), "needRecords": len(needs), "unmatched": None,
                   "limited": int(resources.availability.eq("limited").sum())}
        charts = {"resources": frequency(resources, "categoryName"), "needs": frequency(needs, "categoryName"),
                  "availability": frequency(resources, "availability"), "statuses": frequency(needs, "status")}
        labels = rows.assign(label=rows.locality.fillna("Unknown").astype(str) + " · " + rows.kind.fillna("record").astype(str))
        charts["localities"] = frequency(labels, "label")
        months = rows.assign(month=dates[mask].dt.tz_convert("Asia/Karachi").dt.strftime("%Y-%m"))
        charts["months"] = frequency(months, "month")
    return {"state": "ready" if len(rows) else "empty", "metrics": metrics, "charts": charts, "facets": facets,
            "asOf": now.isoformat(), "quality": {"duplicates": duplicates, "invalidDates": invalid_dates},
            "definition": "Existing public-reader eligibility only. Creation dates filtered in Asia/Karachi; current states are observations, not historical snapshots. No private offers, matching decisions, delivery outcomes or estimated impact."}
