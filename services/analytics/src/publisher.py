"""TSM-07 descriptive analytics. Input is scoped by ASP.NET, never browser IDs."""
import numpy as np
import pandas as pd


def publisher_summary(records: list[dict]) -> dict:
    if not records:
        records = []
    df = pd.DataFrame(records, columns=["id", "status", "publishedAt", "completedAt", "proposalCount", "assignmentId"])
    df = df.drop_duplicates("id")
    for field in ("publishedAt", "completedAt"):
        df[field] = pd.to_datetime(df[field], errors="coerce", utc=True)
    df["proposalCount"] = pd.to_numeric(df["proposalCount"], errors="coerce")
    cohort = df[(df.status != "draft") & df.publishedAt.notna()]
    counts = cohort.proposalCount.dropna()
    counts = counts[counts >= 0]
    durations = (cohort.loc[cohort.status == "completed", "completedAt"] - cohort.loc[cohort.status == "completed", "publishedAt"]).dt.total_seconds() / 86400
    durations = durations.dropna()
    durations = durations[durations >= 0]
    n = len(cohort)
    receiving = cohort[cohort.proposalCount > 0]
    def rate(value, denominator=n):
        return float(value / denominator * 100) if denominator else None
    def stat(values, operation):
        return float(operation(values)) if len(values) else None
    def histogram(values):
        if not len(values):
            return []
        frequencies, edges = np.histogram(values, bins=min(8, max(1, len(values))), range=(0, max(1.0, float(np.max(values)))))
        return [{"label": f"{edges[i]:.2f}–{edges[i+1]:.2f}", "value": int(v)} for i, v in enumerate(frequencies)]
    weekly = {}
    for field, series in (("published", cohort.publishedAt), ("completed", cohort.loc[cohort.status == "completed", "completedAt"])):
        for stamp, value in series.dropna().dt.strftime("%G-W%V").value_counts().items():
            weekly.setdefault(stamp, {"label": stamp, "published": 0, "completed": 0})[field] = int(value)
    return {
        "cohortSize": n, "durationSampleSize": len(durations),
        "metrics": {
            "averageProposals": stat(counts, np.mean), "medianProposals": stat(counts, np.median),
            "minimumProposals": stat(counts, np.min), "maximumProposals": stat(counts, np.max),
            "proposalRange": stat(counts, np.ptp), "proposalStdDev": stat(counts, np.std),
            "proposalReceiptRate": rate(len(receiving)), "completionRate": rate((cohort.status == "completed").sum()),
            "expirationRate": rate((cohort.status == "expired").sum()),
            "solverSelectionRate": rate(receiving.assignmentId.notna().sum(), len(receiving)),
            "averageCompletionDays": stat(durations, np.mean), "medianCompletionDays": stat(durations, np.median),
            "completionQ1Days": stat(durations, lambda x: np.quantile(x, .25)),
            "completionQ3Days": stat(durations, lambda x: np.quantile(x, .75)),
        },
        "statuses": [{"label": str(k), "value": int(v)} for k, v in df.status.value_counts().items()],
        "proposalHistogram": histogram(counts), "durationHistogram": histogram(durations),
        "activity": [weekly[key] for key in sorted(weekly)],
    }
