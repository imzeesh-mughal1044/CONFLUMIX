"""Seller-scoped RELAY commercial, inventory and negotiation summaries.

Only the API supplies records. No buyer identity or raw transaction is returned.
"""

from __future__ import annotations

from collections import Counter, defaultdict
from datetime import datetime, timedelta
from decimal import Decimal, InvalidOperation
from statistics import median
from typing import Any

import pandas as pd


def amount(value: Any) -> Decimal | None:
    try:
        result = Decimal(str(value))
        return result if result.is_finite() and result >= 0 else None
    except (InvalidOperation, TypeError, ValueError):
        return None


def local_day(value: Any):
    timestamp = pd.to_datetime(value, utc=True, errors="coerce")
    return None if pd.isna(timestamp) else timestamp.tz_convert("Asia/Karachi").date()


def in_period(value: Any, start: str | None, end: str | None) -> bool:
    day = local_day(value)
    return day is not None and (not start or day >= datetime.fromisoformat(start).date()) and (not end or day <= datetime.fromisoformat(end).date())


def analyze_advanced(listings: list[dict[str, Any]], offers: list[dict[str, Any]],
                     transactions: list[dict[str, Any]], start: str | None,
                     end: str | None, today: str | None = None,
                     engagement: list[dict[str, Any]] | None = None) -> dict[str, Any]:
    """Aggregate one listing, negotiation and transaction ID once each."""
    by_listing = {str(row.get("id")): row for row in listings if row.get("id")}
    event_counts: Counter[str] = Counter()
    by_product: dict[str, Counter[str]] = defaultdict(Counter)
    by_week: dict[str, Counter[str]] = defaultdict(Counter)
    by_category: dict[str, Counter[str]] = defaultdict(Counter)
    heat: dict[tuple[int, int], int] = defaultdict(int)
    seen_events: set[str] = set()
    for event in engagement or []:
        identifier = str(event.get("id") or "")
        listing_id = str(event.get("listing_id") or "")
        kind = str(event.get("event_type") or "")
        timestamp = pd.to_datetime(event.get("occurred_at"), utc=True, errors="coerce")
        if not identifier or identifier in seen_events or listing_id not in by_listing or kind not in {"view", "cart_add", "checkout_start"} or pd.isna(timestamp):
            continue
        seen_events.add(identifier)
        local = timestamp.tz_convert("Asia/Karachi")
        if not in_period(event.get("occurred_at"), start, end):
            continue
        event_counts[kind] += 1
        by_product[listing_id][kind] += 1
        week = (local.date() - timedelta(days=local.weekday())).isoformat()
        by_week[week][kind] += 1
        by_category[str(by_listing[listing_id].get("category") or "Uncategorized")][kind] += 1
        heat[(local.weekday(), local.hour // 6)] += 1
    today_date = datetime.fromisoformat(today).date() if today else datetime.now().date()
    age_bins = Counter({"0–30 days": 0, "31–90 days": 0, "91–180 days": 0, "181+ days": 0})
    for row in by_listing.values():
        if row.get("status") != "active" or row.get("availability") != "available":
            continue
        published = local_day(row.get("published_at"))
        if published is None or published > today_date:
            continue
        age = (today_date - published).days
        age_bins["0–30 days" if age <= 30 else "31–90 days" if age <= 90 else "91–180 days" if age <= 180 else "181+ days"] += 1

    threads: dict[str, dict[str, Any]] = {}
    proposal_counts: Counter[str] = Counter()
    for offer in offers:
        thread_id = str(offer.get("negotiation_id") or "")
        if not thread_id or thread_id in threads and not in_period(threads[thread_id].get("created_at"), start, end):
            continue
        threads.setdefault(thread_id, offer)
        proposal_counts[thread_id] += 1
    cohort = {key: value for key, value in threads.items() if in_period(value.get("created_at"), start, end)}
    accepted = {key for key, value in cohort.items() if value.get("ever_accepted")}

    seen: set[str] = set()
    settled_all: list[dict[str, Any]] = []
    for row in transactions:
        identifier = str(row.get("id") or "")
        if not identifier or identifier in seen:
            continue
        seen.add(identifier)
        if row.get("payment_state") not in ("sandbox_confirmed", "offline_recorded"):
            continue
        settled_all.append(row)
    completed = [row for row in settled_all if in_period(row.get("completed_at"), start, end)]
    previous_period = None
    if start and end:
        first = datetime.fromisoformat(start).date()
        last = datetime.fromisoformat(end).date()
        span = (last - first).days + 1
        if first <= last and first.toordinal() > span:
            earlier_first = (first - timedelta(days=span)).isoformat()
            earlier_last = (first - timedelta(days=1)).isoformat()
            earlier = [row for row in settled_all if in_period(row.get("completed_at"), earlier_first, earlier_last)]
            earlier_values = [price * row["quantity"] for row in earlier
                              if (price := amount(row.get("agreed_price"))) is not None
                              and isinstance(row.get("quantity"), int) and row["quantity"] > 0]
            earlier_total = sum(earlier_values, Decimal(0))
            previous_period = {"from": earlier_first, "to": earlier_last,
                               "completedOrders": len(earlier_values),
                               "grossMerchandise": str(earlier_total.quantize(Decimal("0.01")))}
    sold_listing_ids = {str(row.get("listing_id")) for row in settled_all if row.get("listing_id")}
    completed_threads_all = {str(row.get("negotiation_id")) for row in settled_all if row.get("negotiation_id")}
    gross = Decimal(0)
    delivery = Decimal(0)
    refunds = Decimal(0)
    merchandise_values: list[Decimal] = []
    weekly: dict[str, dict[str, Any]] = defaultdict(lambda: {"completed": 0, "merchandise": Decimal(0), "delivery": Decimal(0), "refunds": Decimal(0)})
    categories: dict[str, dict[str, Any]] = defaultdict(lambda: {"completed": 0, "merchandise": Decimal(0)})
    payments = Counter()
    purchase_types = {"direct": {"completed": 0, "merchandise": Decimal(0), "values": []},
                      "negotiated": {"completed": 0, "merchandise": Decimal(0), "values": []}}
    completed_by_listing = Counter()
    prices_by_listing: dict[str, list[Decimal]] = defaultdict(list)
    durations_by_listing: dict[str, list[int]] = defaultdict(list)
    sale_observations: list[dict[str, Any]] = []
    negotiated_differences: list[Decimal] = []
    duration_by_condition: dict[str, list[int]] = defaultdict(list)
    resale_by_condition: Counter[str] = Counter()
    for row in completed:
        price = amount(row.get("agreed_price"))
        quantity = row.get("quantity")
        if price is None or not isinstance(quantity, int) or quantity <= 0:
            continue
        merchandise = price * quantity
        shipment = amount(row.get("delivery_charge")) or Decimal(0)
        refund_minor = amount(row.get("refund_minor")) or Decimal(0)
        refund = refund_minor / 100
        gross += merchandise
        delivery += shipment
        refunds += refund
        merchandise_values.append(merchandise)
        day = local_day(row.get("completed_at"))
        week = (day - pd.Timedelta(days=day.weekday())).isoformat()
        weekly[week]["completed"] += 1
        weekly[week]["merchandise"] += merchandise
        weekly[week]["delivery"] += shipment
        weekly[week]["refunds"] += refund
        category = str(row.get("category") or "Uncategorized")
        categories[category]["completed"] += 1
        categories[category]["merchandise"] += merchandise
        payment = str(row.get("payment_method") or "unknown")
        payments[payment] += 1
        kind = "negotiated" if row.get("negotiation_id") else "direct"
        purchase_types[kind]["completed"] += 1
        purchase_types[kind]["merchandise"] += merchandise
        purchase_types[kind]["values"].append(merchandise)
        completed_by_listing[str(row.get("listing_id"))] += 1
        listing_key = str(row.get("listing_id"))
        prices_by_listing[listing_key].append(merchandise)
        resale_by_condition[str(row.get("condition") or "Unspecified")] += 1
        published = local_day(row.get("published_at"))
        duration = (day - published).days if published is not None and day >= published else None
        if duration is not None:
            durations_by_listing[listing_key].append(duration)
            duration_by_condition[str(row.get("condition") or "Unspecified")].append(duration)
            sale_observations.append({"price": float(merchandise), "days": duration,
                                      "condition": str(row.get("condition") or "Unspecified")})
        original = amount(row.get("original_asking_price"))
        if kind == "negotiated" and original is not None:
            negotiated_differences.append(original * quantity - merchandise)

    # Refund records do not allocate the refunded amount between merchandise
    # and delivery. A net merchandise figure would be fabricated when any exist.
    net = gross if refunds == 0 else None
    fmt = lambda value: str(value.quantize(Decimal("0.01")))
    if previous_period is not None:
        earlier_total = Decimal(previous_period["grossMerchandise"])
        previous_period["changePercent"] = round(float((gross - earlier_total) / earlier_total * 100), 1) if earlier_total > 0 else None
    product_rows = []
    for key, row in by_listing.items():
        published = local_day(row.get("published_at"))
        product_rows.append({"id": key, "title": row.get("title"), "imageUrl": row.get("image_url"), "category": row.get("category"),
                             "condition": row.get("condition"), "status": row.get("status"),
                             "askingPrice": row.get("asking_price"),
                             "savedCount": int(row.get("saved_count") or 0),
                             "completedSales": completed_by_listing[key],
                             "medianCompletedSale": fmt(Decimal(str(median(prices_by_listing[key])))) if prices_by_listing[key] else None,
                             "medianDaysToSell": float(median(durations_by_listing[key])) if durations_by_listing[key] else None,
                             "daysListed": (today_date - published).days if published and published <= today_date else None,
                             "views": by_product[key]["view"],
                             "cartAdditions": by_product[key]["cart_add"],
                             "checkoutStarts": by_product[key]["checkout_start"]})
    product_rows.sort(key=lambda row: (-row["completedSales"], -row["savedCount"], str(row["title"] or "")))
    stages = [{"label": "Negotiations started", "count": len(cohort)},
              {"label": "Countered", "count": sum(proposal_counts[key] > 1 for key in cohort)},
              {"label": "Accepted", "count": len(accepted)},
              {"label": "Completed sale", "count": len(completed_threads_all & accepted)}]
    difference_bins: list[dict[str, Any]] = []
    if negotiated_differences:
        lowest, highest = min(negotiated_differences), max(negotiated_differences)
        if lowest == highest:
            difference_bins = [{"label": fmt(lowest), "count": len(negotiated_differences)}]
        else:
            width = (highest - lowest) / 8
            counts = [0] * 8
            for value in negotiated_differences:
                counts[min(7, int((value - lowest) / width))] += 1
            difference_bins = [{"label": f"{fmt(lowest + width * index)} to {fmt(lowest + width * (index + 1))}",
                                "count": count} for index, count in enumerate(counts)]
    return {
        "commercial": {"completedOrders": len(merchandise_values), "grossMerchandise": fmt(gross),
                       "deliveryCharges": fmt(delivery), "recordedRefunds": fmt(refunds),
                       "netMerchandise": fmt(net) if net is not None else None,
                       "averageSale": fmt(gross / len(merchandise_values)) if merchandise_values else None,
                       "medianSale": fmt(Decimal(str(median(merchandise_values)))) if merchandise_values else None,
                       "medianDaysToSell": float(median([point["days"] for point in sale_observations])) if sale_observations else None,
                       "previousPeriod": previous_period,
                       "paymentMethods": [{"label": key, "count": value} for key, value in sorted(payments.items())],
                       "weekly": [{"week": key, "completed": value["completed"],
                                   "merchandise": fmt(value["merchandise"]), "delivery": fmt(value["delivery"]),
                                   "refunds": fmt(value["refunds"])} for key, value in sorted(weekly.items())],
                       "categories": [{"label": key, "completed": value["completed"],
                                       "merchandise": fmt(value["merchandise"])} for key, value in sorted(categories.items())],
                       "purchaseTypes": [{"label": key, "completed": value["completed"],
                                          "merchandise": fmt(value["merchandise"]),
                                          "medianSale": fmt(Decimal(str(median(value["values"])))) if value["values"] else None}
                                         for key, value in purchase_types.items()],
                       "definition": "Completed RELAY orders with confirmed Safepay or recorded offline settlement, grouped by Pakistan-local completion week. Merchandise excludes delivery. Refunds are recorded total refunds; net merchandise is unavailable when refunds cannot be allocated between merchandise and delivery."},
        "inventory": {"ageBuckets": [{"label": key, "count": value} for key, value in age_bins.items()],
                      "sellThroughPercent": round(100 * len(sold_listing_ids & {key for key, row in by_listing.items() if row.get("published_at")}) /
                                                  len({key for key, row in by_listing.items() if row.get("published_at")}), 1)
                      if any(row.get("published_at") for row in by_listing.values()) else None,
                      "definition": "Age of current active available listings since publication. Sell-through is distinct published listings with a settled completed sale divided by ever-published seller listings in this snapshot."},
        "negotiationFunnel": {"stages": stages,
                              "definition": "Threads started in the selected period. Countered and accepted are subsets, not sequential stages. Completed sale requires a settled completed transaction linked to an accepted cohort thread."},
        "products": product_rows,
        "pricing": {"saleObservations": sale_observations,
                    "negotiatedDifference": {"count": len(negotiated_differences),
                                             "median": fmt(Decimal(str(median(negotiated_differences)))) if negotiated_differences else None,
                                             "histogram": difference_bins},
                    "conditionDurations": [{"condition": key, "count": len(values),
                                            "min": min(values), "q1": float(pd.Series(values).quantile(0.25)),
                                            "median": float(median(values)), "q3": float(pd.Series(values).quantile(0.75)),
                                            "max": max(values)} for key, values in sorted(duration_by_condition.items())],
                    "definition": "Completed settled transaction snapshots. Selling duration is Pakistan-local completion date minus publication date; price is merchandise value per transaction. Negotiated difference is original asking price times quantity minus agreed merchandise value. Negative values mean the agreed price exceeded the original ask."},
        "reuse": {"byCondition": [{"label": key, "count": value} for key, value in sorted(resale_by_condition.items())]},
        "engagement": {"savedProducts": sum(int(row.get("saved_count") or 0) for row in by_listing.values()),
                       "productViews": event_counts["view"], "cartAdditions": event_counts["cart_add"],
                       "checkoutStarts": event_counts["checkout_start"], "viewsAvailable": True,
                       "trends": [{"week": week, **{kind: counts[kind] for kind in ("view", "cart_add", "checkout_start")}}
                                  for week, counts in sorted(by_week.items())],
                       "categories": [{"label": label, **{kind: counts[kind] for kind in ("view", "cart_add", "checkout_start")}}
                                      for label, counts in sorted(by_category.items())],
                       "heatmap": [{"weekday": day, "interval": interval, "count": heat[(day, interval)]}
                                   for day in range(7) for interval in range(4)],
                       "definition": "Prospective authenticated events, at most one per account, product, type and UTC day. Views exclude anonymous and seller self-views. Saves are a current snapshot. Checkout starts are eligible quotes, not orders; stages are independent event counts, not a user conversion funnel."},
    }
