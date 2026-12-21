from .geography import geographic_labels
"""BE-DON-02: DON-07 B.5, including the DOCX status-duration and graph tables."""
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field
from typing import Literal


class NeedSummaryRequest(BaseModel):
    needs: list[dict] = Field(default_factory=list, max_length=1000)


class NeedProgressRequest(BaseModel):
    need: dict
    handovers: list[dict] = Field(default_factory=list, max_length=10000)
    history: list[dict] = Field(default_factory=list, max_length=100)
    asOf: str
    evidenceKind: Literal["completed_handovers", "physical_receipts"] = "completed_handovers"


def need_progress(payload: NeedProgressRequest) -> dict:
    n = payload.need
    quality = {"duplicateHandovers": 0, "incompatibleHandovers": 0, "invalidQuantities": 0, "invalidStatusDates": 0}
    unit = str(n.get("unit") or "").strip().lower()
    requested, authoritative = pd.to_numeric(pd.Series([n.get("quantity"), n.get("received")]), errors="coerce")
    rows = pd.DataFrame(payload.handovers).reindex(columns=["id", "quantity", "unit", "categoryId"])
    quality["duplicateHandovers"] = int(rows.id.duplicated().sum())
    rows = rows.drop_duplicates("id")
    numbers = pd.to_numeric(rows.quantity, errors="coerce")
    compatible = rows.unit.fillna("").astype(str).str.strip().str.lower().eq(unit) & rows.categoryId.eq(n.get("categoryId"))
    valid = rows.id.notna() & numbers.notna() & np.isfinite(numbers) & numbers.gt(0)
    quality["incompatibleHandovers"] = int((~compatible).sum())
    quality["invalidQuantities"] = int((~valid).sum())
    completed = float(np.round(numbers[compatible & valid].sum(), 3))
    reliable = bool(unit and np.isfinite(requested) and requested > 0 and np.isfinite(authoritative)
                    and 0 <= authoritative <= requested and not quality["incompatibleHandovers"]
                    and not quality["invalidQuantities"] and np.isclose(completed, authoritative, rtol=0, atol=0.0000005))
    events = pd.DataFrame(payload.history).reindex(columns=["version", "fromStatus", "toStatus", "createdAt"])
    events = events.drop_duplicates("version").sort_values("version")
    times = pd.to_datetime(events.createdAt, utc=True, errors="coerce", format="mixed")
    as_of = pd.to_datetime(payload.asOf, utc=True, errors="coerce")
    durations = []
    for index in range(len(events)):
        start = times.iloc[index]
        if index == 0 and events.version.iloc[index] > 1 and events.fromStatus.iloc[index] == events.toStatus.iloc[index]:
            quality["invalidStatusDates"] += 1
            continue
        end = times.iloc[index + 1] if index + 1 < len(events) else as_of
        # Edits are events too; only actual status changes reset current status duration.
        if index and events.toStatus.iloc[index] == events.toStatus.iloc[index - 1]:
            continue
        next_index = next((j for j in range(index + 1, len(events)) if events.toStatus.iloc[j] != events.toStatus.iloc[index]), None)
        end = times.iloc[next_index] if next_index is not None else as_of
        if pd.isna(start) or pd.isna(end) or end < start:
            quality["invalidStatusDates"] += 1
            continue
        durations.append({"status": str(events.toStatus.iloc[index]), "hours": float((end-start).total_seconds()/3600), "current": next_index is None})
    return {"state": "ready" if reliable else "unavailable", "unit": unit or None,
            "requested": float(requested) if np.isfinite(requested) and requested > 0 else None,
            "fulfilled": completed if reliable else None, "unmet": float(requested-completed) if reliable else None,
            "fulfilmentPercentage": float(completed/requested*100) if reliable else None,
            "completedHandoverCount": int(len(rows[compatible & valid])) if payload.evidenceKind == "completed_handovers" else None,
            "receiptCount": int(len(rows[compatible & valid])) if payload.evidenceKind == "physical_receipts" else None,
            "statusDurations": durations,
            "quality": quality,
            "definition": ("Distinct authorized physical receipts, including partial receipts" if payload.evidenceKind == "physical_receipts" else "Distinct linked completed handovers only") + ", same category/unit; reconciled to authoritative received quantity. Matched, pledged, approved and scheduled resources are not receipts.",
            "durationDefinition": "Hours between actual status changes; edits do not reset duration. Current status is measured to the API snapshot time. Invalid dates excluded; history may be bounded to 100 events."}


def need_summary(rows: list[dict]) -> dict:
    frame = pd.DataFrame(rows).reindex(columns=["id", "categoryName", "unit", "required", "fulfilled", "status", "urgency", "locality", "locationId", "localityId", "locationContext", "publishedAt"])
    frame = frame[frame.id.notna()].drop_duplicates("id")
    frame["locality"] = geographic_labels(frame)
    def counts(column):
        return [{"label": str(k), "value": int(v)} for k, v in frame[column].astype("object").fillna("Unknown").value_counts().sort_index().items()]
    dates = pd.to_datetime(frame.publishedAt, utc=True, errors="coerce", format="mixed").dropna()
    weeks = dates.dt.tz_convert("Asia/Karachi").dt.tz_localize(None).dt.to_period("W-SUN").dt.start_time.dt.strftime("%Y-%m-%d")
    quantities = []
    for (category, unit), group in frame.groupby(["categoryName", "unit"], dropna=False):
        req = pd.to_numeric(group.required, errors="coerce")
        rec = pd.to_numeric(group.fulfilled, errors="coerce")
        valid = req.notna() & np.isfinite(req) & req.gt(0) & rec.notna() & np.isfinite(rec) & rec.ge(0) & rec.le(req)
        if not isinstance(unit, str) or not unit.strip() or not valid.any():
            continue
        quantities.append({"category": str(category), "unit": unit, "requested": float(req[valid].sum()), "received": float(rec[valid].sum()), "remaining": float((req[valid]-rec[valid]).sum())})
    return {"total": len(frame), "categories": counts("categoryName"), "statuses": counts("status"), "urgencies": counts("urgency"), "localities": counts("locality"),
            "publicationWeeks": [{"label": k, "value": int(v)} for k, v in weeks.value_counts().sort_index().items()], "quantities": quantities,
            "definition": "All owned persisted needs, deduplicated by ID; publication weeks use first publication in Asia/Karachi. Quantities remain separate by category/unit. Owner-recorded beneficiary groups are not independently verified impact."}
