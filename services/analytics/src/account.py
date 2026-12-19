"""Account-scoped descriptive summaries over server-aggregated persisted observations."""
from decimal import Decimal, InvalidOperation
import numpy as np
import pandas as pd
from pydantic import BaseModel, Field


class AccountAnalysisRequest(BaseModel):
    months: list[dict] = Field(default_factory=list, max_length=24000)
    activity: list[dict] = Field(default_factory=list, max_length=20)
    ratings: list[dict] = Field(default_factory=list, max_length=100)


def analyze_account(payload: AccountAnalysisRequest) -> dict:
    quality = {"invalidMonthlyRows": 0, "duplicateMonthlyRows": 0}
    rows, seen = [], set()
    for row in payload.months:
        try:
            amount = Decimal(str(row["amount"]))
            month = pd.to_datetime(row["month"], format="%Y-%m", errors="raise").strftime("%Y-%m")
            direction, currency = row["direction"], row["currency"]
            if not amount.is_finite() or amount < 0 or direction not in ("incoming", "outgoing") or currency != "PKR":
                raise ValueError()
            key = month, currency, direction
            if key in seen:
                quality["duplicateMonthlyRows"] += 1
                continue
            seen.add(key)
            rows.append({"month": month, "currency": currency, "direction": direction, "amount": amount})
        except (KeyError, ValueError, TypeError, InvalidOperation):
            quality["invalidMonthlyRows"] += 1
    frame = pd.DataFrame(rows, columns=["month", "currency", "direction", "amount"])
    statistics = []
    for (currency, direction), group in frame.groupby(["currency", "direction"], sort=True):
        values = group.amount.tolist()
        ordered = sorted(values)
        n = len(ordered)
        median = ordered[n // 2] if n % 2 else (ordered[n // 2 - 1] + ordered[n // 2]) / 2
        statistics.append({"currency": currency, "direction": direction, "observedMonths": n,
                           "total": str(sum(values, Decimal(0))),
                           "meanMonthly": str(sum(values, Decimal(0)) / n), "medianMonthly": str(median),
                           "populationStdMonthly": float(np.std([float(v) for v in values]))})
    activity = pd.DataFrame(payload.activity).reindex(columns=["mode", "count"])
    activity["count"] = pd.to_numeric(activity["count"], errors="coerce")
    activity = activity[activity["mode"].isin(["trove", "reuse", "forge", "haven", "account"]) & activity["count"].ge(0)].drop_duplicates("mode")
    denominator = activity["count"].sum()
    distribution = [{"mode": row["mode"], "count": int(row["count"]),
                     "percentage": float(row["count"] / denominator * 100) if denominator else None}
                    for row in activity.to_dict("records")]
    ratings = []
    for row in payload.ratings:
        if row.get("mode") in ("trove", "reuse", "forge", "haven") and row.get("direction") in ("received", "submitted"):
            try:
                stars, count = int(row["rating"]), int(row["count"])
                if 1 <= stars <= 5 and count >= 0:
                    ratings.append({**row, "rating": stars, "count": count})
            except (KeyError, ValueError, TypeError):
                pass
    return {"state": "ready" if rows or len(activity) or ratings else "empty",
            "months": [{**r, "amount": str(r["amount"])} for r in sorted(rows, key=lambda r: (r["month"], r["direction"]))],
            "statistics": statistics, "activity": distribution, "ratings": ratings, "quality": quality,
            "definition": "Lifetime retained records. Financial months use Pakistan time and confirmed Sandbox or recorded offline payments; refunds remain separate. Observed-month statistics exclude months without observations. Incoming FORGE confirmation is not a solver payout. Activity percentages describe retained events, not demand. Ratings stay separated by marketplace and direction."}
