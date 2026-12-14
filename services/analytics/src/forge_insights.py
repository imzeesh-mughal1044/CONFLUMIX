"""FORGE descriptive analysis of API-scoped records; never ranks people or writes data."""
import numpy as np
import pandas as pd
from .publisher import publisher_summary


def numbers(values):
    return pd.to_numeric(pd.Series(values, dtype="object"), errors="coerce").replace([np.inf, -np.inf], np.nan).dropna()


def describe(values):
    values = numbers(values)
    if values.empty:
        return {"count": 0, **{key: None for key in ("mean", "median", "minimum", "maximum", "range", "variance", "stdDev", "q1", "q3", "iqr", "p10", "p90", "skewness")}}
    q1, q3 = np.quantile(values, [.25, .75])
    return {"count": len(values), "mean": float(np.mean(values)), "median": float(np.median(values)),
            "minimum": float(values.min()), "maximum": float(values.max()), "range": float(np.ptp(values)),
            "variance": float(np.var(values)), "stdDev": float(np.std(values)), "q1": float(q1), "q3": float(q3),
            "iqr": float(q3-q1), "p10": float(np.quantile(values, .1)), "p90": float(np.quantile(values, .9)),
            "skewness": float(values.skew()) if len(values) >= 3 and values.nunique() > 1 else None}


def histogram(values):
    values = numbers(values)
    if values.empty:
        return []
    counts, edges = np.histogram(values, bins=min(10, max(1, len(values))), range=(0, max(1., float(values.max()))))
    return [{"label": f"{edges[i]:.2f}–{edges[i+1]:.2f}", "value": int(count)} for i, count in enumerate(counts)]


def box(values):
    values = numbers(values)
    if len(values) < 4:
        return {"available": False, "reason": "At least four comparable observations are required.", "statistics": describe(values), "outliers": []}
    stats = describe(values)
    lower, upper = stats["q1"]-1.5*stats["iqr"], stats["q3"]+1.5*stats["iqr"]
    inside = values[(values >= lower) & (values <= upper)]
    return {"available": True, "statistics": stats, "lowerWhisker": float(inside.min()), "upperWhisker": float(inside.max()),
            "outliers": [float(v) for v in values[(values < lower) | (values > upper)]]}


def frequency(values):
    counts = pd.Series(values, dtype="object").dropna().value_counts()
    return [{"label": str(label), "value": int(count)} for label, count in counts.items()]


def weekly(values):
    dates = pd.to_datetime(pd.Series(values, dtype="object"), errors="coerce", utc=True).dropna()
    return [{"label": str(label), "value": int(count)} for label, count in dates.dt.strftime("%G-W%V").value_counts().sort_index().items()]


def proposal_summary(records, include_comparison=False):
    df = pd.DataFrame(records, columns=["id", "status", "proposedCompensation", "currency", "budgetType", "submittedAt", "assignmentId"]).drop_duplicates("id")
    df = df[pd.to_datetime(df.submittedAt, errors="coerce", utc=True).notna() & (df.status != "draft")]
    accepted = (df.status.isin(["accepted", "completed"]) | df.assignmentId.notna())
    rejected = (df.status == "rejected") & ~accepted
    decisions = int(accepted.sum()+rejected.sum())
    groups = []
    for (currency, basis), group in df.groupby(["currency", "budgetType"], dropna=False):
        values = numbers(group.proposedCompensation)
        values = values[values >= 0]
        groups.append({"label": f"{currency} · {basis}", "statistics": describe(values), "box": box(values)})
    result = {"totalSubmitted": len(df), "decidedCount": decisions,
            "acceptanceRate": float(accepted.sum()/decisions*100) if decisions else None,
            "rejectionRate": float(rejected.sum()/decisions*100) if decisions else None,
            "pendingPercentage": float(df.status.isin(["pending", "pending_confirmation"]).sum()/len(df)*100) if len(df) else None,
            "statuses": frequency(df.status), "activity": weekly(df.submittedAt), "compensationGroups": groups,
            "negotiation": negotiation_summary(records, set(df.id))}
    if include_comparison:
        # Source order is stable (submission time, UUID). No participant identity
        # is needed for descriptive proposal labels. Never infer legacy snapshots.
        eligible_ids = set(df.id)
        source = {row["id"]: row for row in records if row.get("id") in eligible_ids}
        comparison = []
        for index, proposal_id in enumerate(df.id):
            row = source[proposal_id]
            def amount(key):
                value = numbers([row.get(key)])
                return float(value.iloc[0]) if len(value) and value.iloc[0] > 0 else None
            comparison.append({"label": f"Proposal {index + 1}", "proposalId": str(proposal_id),
                "currency": row.get("currency"), "budgetType": row.get("budgetType"),
                "status": row.get("status"), "pricingMode": row.get("pricingMode", "legacy"),
                "confirmationStatus": row.get("confirmationStatus"),
                "offered": amount("offeredAmount"), "requested": amount("proposedCompensation"),
                "minimum": amount("minimumAmount"), "preferred": amount("preferredAmount"), "maximum": amount("maximumAmount"),
                "negotiated": amount("finalPrice"),
                "agreed": amount("agreedAmount") if row.get("assignmentId") else None})
        result["compensationComparison"] = comparison
    return result


def insights(records, availability=None):
    df = pd.DataFrame(records, columns=["id", "status", "publishedAt", "completedAt", "deadline", "proposalCount", "assignmentId", "budget", "budgetType", "currency", "category", "skills", "skillDeclarations", "proposalDates"]).drop_duplicates("id")
    publication = pd.to_datetime(df.publishedAt, errors="coerce", utc=True)
    df = df[(df.status != "draft") & publication.notna()].copy()
    for column in ("skills", "proposalDates"):
        df[column] = df[column].map(lambda value: value if isinstance(value, list) else [])
    df["budget"] = pd.to_numeric(df.budget, errors="coerce").replace([np.inf, -np.inf], np.nan)
    df.loc[df.budget < 0, "budget"] = np.nan
    df["proposalCount"] = pd.to_numeric(df.proposalCount, errors="coerce")
    df.loc[df.proposalCount < 0, "proposalCount"] = np.nan
    start = pd.to_datetime(df.publishedAt, errors="coerce", utc=True)
    end = pd.to_datetime(df.completedAt, errors="coerce", utc=True)
    df["duration"] = (end-start).dt.total_seconds()/86400
    df.loc[(df.status != "completed") | (df.duration < 0), "duration"] = np.nan
    df["deadlineDays"] = (pd.to_datetime(df.deadline, errors="coerce", utc=True)-start).dt.total_seconds()/86400
    df.loc[df.deadlineDays < 0, "deadlineDays"] = np.nan
    summary = publisher_summary(df.to_dict("records"))
    budgets = []
    correlations = []
    for (currency, basis), group in df.groupby(["currency", "budgetType"], dropna=False):
        values = numbers(group.budget)
        kde = []
        if len(values) >= 3 and values.nunique() > 1:
            bandwidth = 1.06*float(values.std(ddof=0))*len(values)**(-.2)
            x = np.linspace(max(0., float(values.min())-3*bandwidth), float(values.max())+3*bandwidth, 60)
            density = np.exp(-.5*((x[:, None]-values.to_numpy()[None, :])/bandwidth)**2).mean(axis=1)/(bandwidth*np.sqrt(2*np.pi))
            kde = [{"x": float(a), "y": float(b)} for a, b in zip(x, density)]
        categories = [{"label": str(category), "box": box(items.budget)} for category, items in group.groupby("category")]
        scatter = [{"x": float(row.budget), "y": float(row.proposalCount), "category": str(row.category)} for row in group.itertuples() if pd.notna(row.budget) and pd.notna(row.proposalCount)]
        budgets.append({"label": f"{currency} · {basis}", "statistics": describe(values), "histogram": histogram(values), "box": box(values), "kde": kde, "categories": categories, "scatter": scatter})
        for cohort, eligible, variables in (("published", group, ["budget", "proposalCount", "deadlineDays"]), ("completed", group[group.duration.notna()], ["budget", "proposalCount", "duration"])):
            numeric = eligible[variables].apply(pd.to_numeric, errors="coerce").replace([np.inf, -np.inf], np.nan)
            matrix = numeric.corr(min_periods=3)
            correlations.append({"label": f"{currency} · {basis} · {cohort}", "variables": variables,
                "matrix": [[None if pd.isna(value) else float(value) for value in row] for row in matrix.to_numpy()],
                "pairCounts": [[int(numeric[[a,b]].notna().all(axis=1).sum()) for b in variables] for a in variables]})
    skill_rows = [{"category": row.category, "skill": skill, "status": row.status, "period": str(pd.Timestamp(row.publishedAt).strftime("%G-W%V"))} for row in df.itertuples() for skill in set(row.skills or [])]
    skill_frequency = frequency([row["skill"] for row in skill_rows])
    heat = pd.crosstab(pd.Series([r["category"] for r in skill_rows], name="category"), pd.Series([r["skill"] for r in skill_rows], name="skill"))
    outcomes = pd.crosstab(df.category, df.status)
    multivariate = []
    if skill_rows:
        expanded = pd.DataFrame(skill_rows)
        for column, title in (("status", "Category, requested skill and lifecycle status"), ("period", "Category, requested skill and publication week")):
            if len(expanded[["category", "skill"]].drop_duplicates()) * expanded[column].nunique() > 10000:
                continue
            table = pd.crosstab([expanded.category, expanded.skill], expanded[column])
            if table.size <= 10000:
                multivariate.append({"title": title, "matrix": {"rows": [" · ".join(map(str, label)) for label in table.index], "columns": list(table.columns), "values": table.values.tolist()}})
    # UUID reference keys prevent similarly named skills merging. Legacy service
    # callers retain exact-label keys; custom keys are normalized by SQL and never
    # implicitly mapped to a reference UUID or stripped of punctuation.
    counts, labels = {}, {}
    for row in df.itertuples():
        declarations = row.skillDeclarations if isinstance(row.skillDeclarations, list) else [
            {"key": label, "label": label} for label in row.skills]
        for key, label in {str(item["key"]): str(item["label"]) for item in declarations}.items():
            counts[key] = counts.get(key, 0) + 1
            labels[key] = label
    availability_counts = {}
    for row in availability or []:
        key = str(row.get("key", row["skill"]))
        availability_counts[key] = int(row["profiles"])
        labels.setdefault(key, str(row["skill"]))
    demand = []
    for key in sorted(labels, key=lambda key: (labels[key], key)):
        count = counts.get(key, 0)
        profiles = availability_counts.get(key, 0) if availability is not None else None
        demand.append({"key": key, "label": labels[key], "value": count,
            "percentage": count/len(df)*100 if len(df) else None, "profiles": profiles,
            "demandToProfileRatio": count/profiles if profiles is not None and profiles > 0 else None})
    return {"cohortSize": len(df), "publisherSummary": summary, "budgets": budgets,
        "proposalStatistics": describe(df.proposalCount), "completionStatistics": describe(df.duration),
        "completionHistogram": histogram(df.duration), "completionBox": box(df.duration),
        "categoryDurations": [{"label": str(category), "box": box(rows.duration)} for category, rows in df.groupby("category")],
        "categories": [{**row, "percentage": row["value"]/len(df)*100 if len(df) else None} for row in frequency(df.category)],
        "skills": demand, "skillAvailabilityState": "available" if availability is not None else "unavailable",
        "skillHeatmap": {"rows": list(heat.index), "columns": list(heat.columns), "values": heat.values.tolist()},
        "categoryOutcomes": {"rows": list(outcomes.index), "columns": list(outcomes.columns), "values": outcomes.values.tolist()},
        "proposalActivity": weekly([date for dates in df.proposalDates for date in dates or []]),
        "correlations": correlations, "multivariate": multivariate, "dataQuality": {"missingBudgets": int(df.budget.isna().sum()), "validDurationCount": int(df.duration.notna().sum())},
        "definitions": {"cohort": "Distinct published tasks in the API-authorized publication-date scope; drafts excluded; ongoing tasks retained in rate denominators.",
            "activity": "Events for the publication cohort are grouped by their own recorded UTC timestamps. Proposal/completion weeks can fall outside the publication-date filter.",
            "duration": "Publication to recorded completion, in days; completed tasks with valid nonnegative timestamps only.",
            "rates": "Receipt/completion/expiration denominator: eligible published tasks. Selection denominator: eligible published tasks receiving proposals. Zero denominators return null.",
            "comparison": "Budgets and compensation are separated by currency and fixed/hourly basis. Correlation requires at least three paired observations; box plots require at least four comparable observations. Outliers are retained.",
            "skills": "Each skill counts once per task; percentages can sum above 100%. Profile counts describe listed skills, not available workers or qualifications."}}


def negotiation_summary(records, included):
    """Only actual submitted proposals; legacy records have no invented price snapshot."""
    frame = pd.DataFrame(records, columns=["id", "pricingMode", "status", "offeredAmount", "agreedAmount", "confirmationStatus"]).drop_duplicates("id")
    frame = frame[frame.id.isin(included)]
    comparable = frame[(frame.pricingMode != "legacy") & frame.agreedAmount.notna() & frame.offeredAmount.notna()].copy()
    comparable["difference"] = pd.to_numeric(comparable.agreedAmount, errors="coerce") - pd.to_numeric(comparable.offeredAmount, errors="coerce")
    return {"pricingModes": frequency(frame.pricingMode.astype("object").fillna("legacy")),
            "confirmationOutcomes": frequency(frame.confirmationStatus),
            "pendingConfirmations": int((frame.status == "pending_confirmation").sum()),
            "agreedDifference": describe(comparable.difference),
            "definition": "Agreed minus original offered PKR per task; includes only assignments with both persisted snapshots. Confirmation outcomes use the latest recorded offer per submitted proposal. Legacy amounts are not reconstructed."}
