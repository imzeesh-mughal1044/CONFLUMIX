"""Filtered public cohort statistics; currencies and fixed/hourly budgets stay separate."""
import numpy as np
import pandas as pd
from pydantic import BaseModel, ConfigDict, Field, StrictStr


class DiscoveryTaskRecord(BaseModel):
    """Existing discovery record shape; optional observations stay optional."""

    model_config = ConfigDict(extra="allow")
    id: StrictStr = Field(min_length=1)
    budget: float | None = Field(default=None, allow_inf_nan=False)
    budgetType: StrictStr | None = None
    currency: StrictStr | None = None
    category: StrictStr | None = None
    skills: list[StrictStr] | None = None


class DiscoverySummaryRequest(BaseModel):
    tasks: list[DiscoveryTaskRecord] = Field(default_factory=list)


def discovery_summary(records: list[dict]) -> dict:
    df = pd.DataFrame(records, columns=["id", "budget", "budgetType", "currency", "category", "skills"]).drop_duplicates("id")
    df["budget"] = pd.to_numeric(df["budget"], errors="coerce")
    valid = df[df.budget.notna() & (df.budget >= 0)]
    budgets = []
    for (kind, currency), group in valid.groupby(["budgetType", "currency"]):
        values = group.budget.to_numpy()
        counts, edges = np.histogram(values, bins=min(8, len(values)), range=(0, max(1., float(values.max()))))
        budgets.append({"budgetType": kind, "currency": currency, "count": len(values), "mean": float(np.mean(values)), "median": float(np.median(values)), "minimum": float(np.min(values)), "maximum": float(np.max(values)), "range": float(np.ptp(values)), "q1": float(np.quantile(values, .25)), "q3": float(np.quantile(values, .75)), "histogram": [{"label": f"{edges[i]:.2f}–{edges[i+1]:.2f}", "value": int(value)} for i, value in enumerate(counts)]})
    # Direct callers can bypass HTTP validation; missing DataFrame cells are NaN,
    # not empty lists. Normalize before iteration and filter before deduplication.
    skill_rows = (row if isinstance(row, list) else [] for row in df.skills)
    skills = pd.Series([skill for row in skill_rows for skill in set(value for value in row if isinstance(value, str))], dtype="str").value_counts()
    return {"sampleSize": len(df), "budgets": budgets, "skills": [{"label": str(name), "value": int(count)} for name, count in skills.items()], "categories": [{"label": str(name), "value": int(count)} for name, count in df.category.dropna().value_counts().items()]}
