"""Shared descriptive methods. No database access, inference, or invented observations.

Population variance (ddof=0); NumPy linear percentiles; finite numeric observations
only. Missing/invalid values are counted, never imputed. IQR flags retain observations.
Thresholds are display safeguards, not statistical confidence guarantees.
"""
from __future__ import annotations

from collections import Counter
from typing import Any
import math
import numpy as np
import pandas as pd

MINIMUM = {"distribution": 8, "correlation": 10, "insight": 30, "region": 5}


def finite(value: Any) -> float | None:
    if value is None or isinstance(value, (bool, dict, list)):
        return None
    try:
        number = float(value)
        return number if math.isfinite(number) else None
    except (ValueError, TypeError, OverflowError):
        return None


def ratio(numerator: float, denominator: float, *, subset: bool = False) -> dict:
    a, b = finite(numerator), finite(denominator)
    if a is None or b is None or a < 0 or b < 0 or subset and a > b:
        return {"status": "invalid_source", "value": None}
    if b == 0:
        return {"status": "not_applicable", "value": None}
    value = 100 * (a / b)
    return {"status": "available" if math.isfinite(value) else "invalid_source",
            "value": value if math.isfinite(value) else None}


def period_change(current: float, previous: float) -> dict:
    a, b = finite(current), finite(previous)
    if a is None or b is None or a < 0 or b < 0:
        return {"status": "invalid_source", "absolute": None, "percentage": None}
    difference = a - b
    percent = ratio(abs(difference), b)["value"]
    return {"status": "available", "absolute": difference,
            "percentage": None if percent is None else percent * (1 if difference >= 0 else -1),
            "label": "New activity recorded" if b == 0 and a > 0 else "No previous activity" if b == 0 else "Period comparison"}


def describe(values: list, percentiles: tuple = (5, 25, 50, 75, 95)) -> dict:
    clean = [n for value in values if (n := finite(value)) is not None]
    base = {"count": len(clean), "excluded": len(values) - len(clean), "varianceMethod": "population",
            "percentileMethod": "linear", "status": "available" if clean else "missing_observations"}
    if not clean:
        return base | {key: None for key in ("mean", "median", "minimum", "maximum", "variance", "standardDeviation", "quartiles", "iqr")}
    array = np.array(clean, dtype=float)
    with np.errstate(over="ignore", invalid="ignore"):
        q1, median, q3 = np.percentile(array, [25, 50, 75], method="linear")
        counts = Counter(clean)
        maximum_frequency = max(counts.values())
        iqr = q3 - q1
        result = base | {"mean": finite(np.mean(array)), "median": finite(median),
            "modes": sorted(k for k, v in counts.items() if v == maximum_frequency),
            "modeFrequency": maximum_frequency, "minimum": min(clean), "maximum": max(clean),
            "variance": finite(np.var(array, ddof=0)), "standardDeviation": finite(np.std(array, ddof=0)),
            "quartiles": [finite(q1), finite(median), finite(q3)], "iqr": finite(iqr),
            "percentiles": {str(p): finite(np.percentile(array, p, method="linear")) for p in percentiles},
            "unusual": {"status": "available" if len(clean) >= MINIMUM["distribution"] else "insufficient_data",
                "minimum": MINIMUM["distribution"],
                "values": [x for x in clean if x < q1 - 1.5 * iqr or x > q3 + 1.5 * iqr] if len(clean) >= MINIMUM["distribution"] else []}}
    result["nonFiniteResults"] = any(result[k] is None for k in ("mean", "variance", "standardDeviation", "iqr"))
    if result["nonFiniteResults"]:
        result["status"] = "invalid_source"
    return result


def frequencies(values: list, *, limit: int = 50) -> dict:
    counts = Counter(str(v) if v is not None and str(v).strip() else "Unknown" for v in values)
    ordered = sorted(counts.items(), key=lambda pair: (-pair[1], pair[0]))
    # Overflow is an explicit combined remainder, never a silently truncated total.
    selected = ordered[:limit]
    if len(ordered) > limit:
        selected.append(("Other groups (combined)", sum(v for _, v in ordered[limit:])))
    cumulative = 0
    result = []
    for name, count in selected:
        cumulative += count
        result.append({"label": name, "count": count, "percentage": ratio(count, len(values))["value"],
                       "cumulativePercentage": ratio(cumulative, len(values))["value"]})
    return {"status": "available" if values else "zero_activity", "total": len(values), "groups": result}


def correlation(pairs: list[tuple]) -> dict:
    clean = [(a, b) for x, y in pairs if (a := finite(x)) is not None and (b := finite(y)) is not None]
    if len(clean) < MINIMUM["correlation"]:
        return {"status": "insufficient_data", "count": len(clean), "value": None}
    array = np.array(clean)
    if np.ptp(array[:, 0]) == 0 or np.ptp(array[:, 1]) == 0:
        return {"status": "not_applicable", "count": len(clean), "value": None}
    with np.errstate(over="ignore", invalid="ignore", divide="ignore"):
        value = finite(np.corrcoef(array.T)[0, 1])
    return {"status": "available" if value is not None else "invalid_source", "count": len(clean),
            "value": value, "method": "Pearson; descriptive association, not causation"}


def temporal(rows: list[dict], start: str, end: str, *, frequency: str = "daily", rolling: int = 7) -> dict:
    """Explicit complete coverage required by caller; [start,end), reporting timezone.

    Empty known-covered bins are zero activity; partial rolling windows stay null.
    No values outside source coverage are synthesized.
    """
    if frequency not in {"daily", "weekly", "monthly"} or not 1 <= rolling <= 90:
        raise ValueError("Unsupported time-series options")
    begin, finish = pd.Timestamp(start), pd.Timestamp(end)
    if begin.tzinfo is None or finish.tzinfo is None or finish <= begin or finish - begin > pd.Timedelta(days=3660):
        raise ValueError("Require bounded timezone-aware period")
    zone = "Asia/Karachi"
    index = pd.date_range(begin.tz_convert(zone).normalize(), (finish - pd.Timedelta(nanoseconds=1)).tz_convert(zone).normalize(), freq="D")
    timestamps = pd.to_datetime([r.get("occurredAt") for r in rows], utc=True, errors="coerce", format="mixed")
    valid = timestamps[(timestamps >= begin) & (timestamps < finish)].tz_convert(zone)
    daily = pd.Series(1, index=valid, dtype="int64").resample("D").sum().reindex(index, fill_value=0)
    rule = {"daily": "D", "weekly": "W-MON", "monthly": "MS"}[frequency]
    series = daily if frequency == "daily" else daily.resample(rule, label="left", closed="left").sum()
    means = series.rolling(rolling, min_periods=rolling).mean()
    return {"timezone": zone, "frequency": frequency, "rollingWindow": rolling,
            "points": [{"label": ts.date().isoformat(), "count": int(value), "rollingAverage": finite(means.loc[ts])}
                       for ts, value in series.items()],
            "heatmap": [{"day": day, "hour": hour, "count": int(sum((valid.day_of_week == day) & (valid.hour == hour)))}
                        for day in range(7) for hour in range(24)]}


def crosstab(rows: list[dict], left: str, right: str) -> list[dict]:
    if not rows:
        return []
    frame = pd.DataFrame(rows).reindex(columns=[left, right]).fillna("Unknown").astype(str)
    return [{"left": str(a), "right": str(b), "count": int(n)}
            for (a, b), n in frame.groupby([left, right], dropna=False).size().items()]


def histogram(values: list, *, bins: int = 10) -> dict:
    if not 1 <= bins <= 50:
        raise ValueError("Use 1–50 bins")
    clean = [n for v in values if (n := finite(v)) is not None]
    if not clean:
        return {"status": "missing_observations", "bins": []}
    counts, edges = np.histogram(clean, bins=bins)
    return {"status": "available", "definition": "Left-inclusive, right-exclusive bins; last bin includes maximum.",
            "bins": [{"lower": float(edges[i]), "upper": float(edges[i+1]), "count": int(count),
                      "label": f"{edges[i]:g}–{edges[i+1]:g}"} for i, count in enumerate(counts)]}


def clean_records(rows: list[dict], *, numeric: tuple = (), categories: set | None = None,
                  units: set | None = None, eligible_statuses: set | None = None) -> dict:
    """Adapters declare domain eligibility/units. No currency/unit/name guessing.

    Missing numbers become null with quality evidence, never zero. Invalid timestamps
    cannot enter time cohorts. Genuine unusual numerical observations are retained.
    """
    seen, cleaned, rejected = set(), [], Counter()
    for row in rows:
        identifier = row.get("id")
        if not identifier or str(identifier) in seen:
            rejected["duplicate_or_missing_id"] += 1
            continue
        seen.add(str(identifier))
        if eligible_statuses is not None and row.get("status") not in eligible_statuses:
            rejected["ineligible_status"] += 1
            continue
        timestamp = pd.to_datetime(row.get("occurredAt"), utc=True, errors="coerce")
        if pd.isna(timestamp):
            rejected["invalid_timestamp"] += 1
            continue
        if units is not None and row.get("unit") not in units:
            rejected["incompatible_unit"] += 1
            continue
        result = row | {"occurredAt": timestamp.isoformat()}
        for key in numeric:
            result[key] = finite(row.get(key))
            if result[key] is None:
                rejected[f"missing_or_invalid_{key}"] += 1
        if categories is not None and row.get("categoryId") not in categories:
            result["categoryId"] = None
            rejected["unknown_category"] += 1
        cleaned.append(result)
    return {"records": cleaned, "quality": dict(rejected)}


def segment(impressions: int, associated_clicks: int, *, exposure: int = 100, ctr: float = 2) -> dict:
    rate = ratio(associated_clicks, impressions, subset=True)
    if rate["status"] != "available" or impressions < MINIMUM["insight"]:
        return {"status": "insufficient_data", "label": "More observations needed"}
    return {"status": "available", "label": ("High" if impressions >= exposure else "Limited") +
            " exposure / " + ("higher" if rate["value"] >= ctr else "lower") + " click-through",
            "thresholds": {"exposure": exposure, "ctr": ctr}, "method": "configured descriptive thresholds"}


def funnel(stages: list[dict], *, linked: bool, cohort: str | None, unit: str) -> dict:
    counts = [finite(s.get("count")) for s in stages]
    valid = bool(counts) and all(n is not None and n >= 0 and n.is_integer() for n in counts)
    sequential = valid and linked and bool(cohort) and all(b <= a for a, b in zip(counts, counts[1:]))
    if not valid or linked and not sequential:
        return {"status": "invalid_source", "stages": []}
    return {"status": "available", "kind": "cohort_funnel" if sequential else "activity_comparison",
            "cohort": cohort, "unit": unit,
            "overall": ratio(counts[-1], counts[0], subset=True) if sequential else None,
            "stages": [s | {"rate": ratio(counts[i], counts[i-1], subset=True) if sequential and i else None,
                             "dropoff": counts[i-1] - counts[i] if sequential and i else None}
                       for i, s in enumerate(stages)]}
