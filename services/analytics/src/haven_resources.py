from .geography import geographic_labels
"""DON-02: available listing frequency, never donations delivered or impact."""
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class ResourceAnalysisRequest(BaseModel):
    resources: list[dict] = Field(default_factory=list, max_length=10000)


def resource_analysis(payload: ResourceAnalysisRequest) -> dict:
    frame = pd.DataFrame(payload.resources)
    quality = {"duplicateIds": 0, "invalidRows": 0, "unknownLocalities": 0}
    if frame.empty:
        frame = pd.DataFrame(columns=["id", "category", "locality", "quantity", "unit", "condition"])
    else:
        for key in ["id", "category", "locality", "quantity", "unit", "condition"]:
            if key not in frame:
                frame[key] = None
        frame["quantity"] = pd.to_numeric(frame["quantity"], errors="coerce")
        valid = frame["id"].notna() & frame["quantity"].gt(0) & np.isfinite(frame["quantity"])
        quality["invalidRows"] = int((~valid).sum())
        frame = frame[valid].copy()
        quality["duplicateIds"] = int(frame.duplicated("id").sum())
        frame = frame.drop_duplicates("id")
    for key, fallback in [("category", "Uncategorized"), ("locality", "Unknown"), ("unit", "unknown"), ("condition", "unknown")]:
        frame[key] = frame[key].fillna("").astype(str).str.strip().str.replace(r"\s+", " ", regex=True).replace("", fallback)
    frame["locality"] = geographic_labels(frame)
    quality["unknownLocalities"] = int(frame["locality"].eq("Unknown").sum())
    total = len(frame)
    # Normalize casing for grouping, while preserving the first recorded display label.
    frame["categoryKey"] = frame["category"].str.casefold()
    labels = frame.drop_duplicates("categoryKey").set_index("categoryKey")["category"].to_dict()
    counts = frame["categoryKey"].value_counts().sort_index()
    categories = [{"label": labels[k], "value": int(v), "percentage": round(float(np.divide(v, total) * 100), 2)} for k, v in counts.items()]
    maximum = max((row["value"] for row in categories), default=0)
    modes = [row["label"] for row in categories if row["value"] == maximum]
    localities = [{"label": k, "value": int(v)} for k, v in frame["locality"].value_counts().sort_index().items()]
    quantities = [{"category": labels[k], "unit": unit, "quantity": float(q)} for (k, unit), q in frame.groupby(["categoryKey", "unit"])["quantity"].sum().items()]
    known = frame[frame["locality"].ne("Unknown")]
    # Explicit presentation threshold: at least two known localities and two categories.
    enough = known["locality"].nunique() >= 2 and known["categoryKey"].nunique() >= 2
    heatmap = [{"locality": loc, "category": labels[cat], "count": int(value)} for loc, row in pd.crosstab(known["locality"], known["categoryKey"]).iterrows() for cat, value in row.items()] if enough else []
    return {"state": "zero_observations" if not total else "available", "total": total, "categories": categories, "mostFrequentCategories": modes, "localities": localities, "quantities": quantities, "heatmap": heatmap, "heatmapState": "available" if enough else "insufficient_data", "quality": quality, "definition": "Available published resource listings matching current filters; each resource counted once. Quantities grouped only within category and unit. Not completed donations."}
