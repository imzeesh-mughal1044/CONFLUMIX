"""Filtered public cohort statistics; currencies and fixed/hourly budgets stay separate."""
import numpy as np
import pandas as pd


def discovery_summary(records: list[dict]) -> dict:
    df = pd.DataFrame(records, columns=["id", "budget", "budgetType", "currency", "category", "skills"]).drop_duplicates("id")
    df["budget"] = pd.to_numeric(df["budget"], errors="coerce")
    valid = df[df.budget.notna() & (df.budget >= 0)]
    budgets = []
    for (kind, currency), group in valid.groupby(["budgetType", "currency"]):
        values = group.budget.to_numpy()
        counts, edges = np.histogram(values, bins=min(8, len(values)), range=(0, max(1., float(values.max()))))
        budgets.append({"budgetType": kind, "currency": currency, "count": len(values), "mean": float(np.mean(values)), "median": float(np.median(values)), "minimum": float(np.min(values)), "maximum": float(np.max(values)), "range": float(np.ptp(values)), "q1": float(np.quantile(values, .25)), "q3": float(np.quantile(values, .75)), "histogram": [{"label": f"{edges[i]:.2f}–{edges[i+1]:.2f}", "value": int(value)} for i, value in enumerate(counts)]})
    skills = pd.Series([skill for row in df.skills for skill in set(row or [])], dtype="str").value_counts()
    return {"sampleSize": len(df), "budgets": budgets, "skills": [{"label": str(name), "value": int(count)} for name, count in skills.items()], "categories": [{"label": str(name), "value": int(count)} for name, count in df.category.dropna().value_counts().items()]}
