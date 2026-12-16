"""Filtered public cohort statistics; currencies and fixed/hourly budgets stay separate."""
import numpy as np
import pandas as pd
from pydantic import BaseModel, ConfigDict, Field, StrictStr
from collections import Counter
from .forge_skill_identity import skill_declarations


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
    df = pd.DataFrame(records, columns=["id", "budget", "budgetType", "currency", "category", "skills", "skillDeclarations"]).drop_duplicates("id")
    df["budget"] = pd.to_numeric(df["budget"], errors="coerce")
    valid = df[df.budget.notna() & (df.budget >= 0)]
    budgets = []
    for (kind, currency), group in valid.groupby(["budgetType", "currency"]):
        values = group.budget.to_numpy()
        counts, edges = np.histogram(values, bins=min(8, len(values)), range=(0, max(1., float(values.max()))))
        budgets.append({"budgetType": kind, "currency": currency, "count": len(values), "mean": float(np.mean(values)), "median": float(np.median(values)), "minimum": float(np.min(values)), "maximum": float(np.max(values)), "range": float(np.ptp(values)), "q1": float(np.quantile(values, .25)), "q3": float(np.quantile(values, .75)), "histogram": [{"label": f"{edges[i]:.2f}–{edges[i+1]:.2f}", "value": int(value)} for i, value in enumerate(counts)]})
    counts, labels = Counter(), {}
    for row in df.to_dict("records"):
        for key, label in skill_declarations(row).items():
            counts[key] += 1
            labels.setdefault(key, label)
    skills = [{"label": labels[key], "value": count} for key, count in counts.most_common()]
    return {"sampleSize": len(df), "budgets": budgets, "skills": skills, "categories": [{"label": str(name), "value": int(count)} for name, count in df.category.dropna().value_counts().items()]}
