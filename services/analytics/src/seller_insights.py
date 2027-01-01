"""BE-NPM-10: descriptive TROVE seller insights from API-authorized records.

Money is kept as Decimal throughout. The API scopes every source to one store;
this service never accepts a seller ID or connects to private business tables.
"""
from __future__ import annotations

from collections import Counter, defaultdict
from decimal import Decimal, InvalidOperation
from typing import Any

import numpy as np
import pandas as pd
from pydantic import BaseModel, Field
from .intelligence_statistics import describe


class SellerInsightsRequest(BaseModel):
    products: list[dict[str, Any]] = Field(default_factory=list, max_length=10000)
    orders: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    items: list[dict[str, Any]] = Field(default_factory=list, max_length=50000)
    returns: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    reviews: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    refunds: list[dict[str, Any]] = Field(default_factory=list, max_length=20000)
    current_reserved_units: int = Field(default=0, ge=0)
    filters: dict[str, str | None] = Field(default_factory=dict)


COMPLETED = {"completed", "return_requested", "return_approved", "return_rejected", "returned"}
ORDER_STATES = COMPLETED | {"pending", "confirmed", "processing", "cancelled"}
PRODUCT_STATES = {"published", "sold_out", "draft", "deactivated", "archived"}
RETURN_REASONS = {"wrong_size", "compatibility_problem", "description_mismatch",
                  "wrong_product", "damaged_product", "quality_issue",
                  "missing_feature", "changed_mind", "other"}
SETTLED = {"sandbox_confirmed", "offline_recorded"}
FINISHED_REFUNDS = {"offline_recorded", "provider_confirmed"}
PENDING_REFUNDS = {"pending_offline", "pending_provider"}


def _money(value: Any) -> Decimal | None:
    try:
        amount = Decimal(str(value))
        return amount if amount.is_finite() and amount >= 0 else None
    except (InvalidOperation, TypeError, ValueError):
        return None


def _amount(value: Decimal) -> str:
    return str(value.quantize(Decimal("0.01")))


def _dedupe(rows: list[dict[str, Any]]) -> tuple[list[dict[str, Any]], int]:
    seen: set[str] = set()
    unique: list[dict[str, Any]] = []
    for row in rows:
        identifier = str(row.get("id", ""))
        if not identifier or identifier in seen:
            continue
        seen.add(identifier)
        unique.append(row)
    return unique, len(rows) - len(unique)


def _series(values: list[float], minimum: int = 1) -> dict[str, Any]:
    if len(values) < minimum:
        return {"status": "insufficient_data", "count": len(values)}
    summary = describe(values)
    return {"status": "available", "count": summary["count"],
            "mean": summary["mean"], "median": summary["median"],
            "minimum": summary["minimum"], "maximum": summary["maximum"],
            "populationStdDev": summary["standardDeviation"]}


def _iqr(values: list[float], minimum: int = 8) -> dict[str, Any]:
    if len(values) < minimum:
        return {"status": "insufficient_data", "minimum": minimum, "count": len(values)}
    q1, q3 = np.quantile(np.asarray(values, dtype=float), [.25, .75])
    low, high = float(q1 - 1.5 * (q3 - q1)), float(q3 + 1.5 * (q3 - q1))
    return {"status": "available", "minimum": minimum, "count": len(values),
            "q1": float(q1), "q3": float(q3), "lowerFence": low, "upperFence": high,
            "outlierCount": sum(value < low or value > high for value in values)}


def analyze_seller_insights(payload: SellerInsightsRequest) -> dict[str, Any]:
    source = {}
    duplicates = {}
    for name in ("products", "orders", "items", "returns", "reviews", "refunds"):
        source[name], duplicates[name] = _dedupe(getattr(payload, name))
    invalid = Counter()
    products: dict[str, dict[str, Any]] = {}
    for row in source["products"]:
        price = _money(row.get("price"))
        try:
            stock = int(row.get("stock")) if row.get("stock") is not None else None
        except (TypeError, ValueError):
            stock = None
        status = str(row.get("status", "")).lower()
        if status not in PRODUCT_STATES or (stock is not None and stock < 0) or (
                status in {"published", "sold_out"} and (price is None or stock is None)):
            invalid["products"] += 1
            continue
        category = str(row.get("category") or "Uncategorized").strip() or "Uncategorized"
        products[str(row["id"])] = {"category": category, "title": str(row.get("title") or "Untitled product"), "price": price,
                                    "stock": stock, "status": status}
    orders: dict[str, dict[str, Any]] = {}
    for row in source["orders"]:
        status = str(row.get("status", "")).lower()
        placed = pd.to_datetime(row.get("placed_at"), errors="coerce", utc=True)
        total = _money(row.get("total"))
        subtotal = _money(row.get("subtotal"))
        discount = _money(row.get("discount"))
        shipping = _money(row.get("shipping"))
        if status not in ORDER_STATES or pd.isna(placed) or any(
                value is None for value in (total, subtotal, discount, shipping)):
            invalid["orders"] += 1
            continue
        completed_at = pd.to_datetime(row.get("completed_at"), errors="coerce", utc=True)
        orders[str(row["id"])] = {**row, "status": status, "placed": placed,
                                  "completed": completed_at, "total": total,
                                  "subtotal": subtotal, "discount": discount,
                                  "shipping": shipping}
    items: list[dict[str, Any]] = []
    for row in source["items"]:
        try:
            quantity = int(row.get("quantity"))
        except (TypeError, ValueError):
            quantity = 0
        unit_price = _money(row.get("unit_price"))
        if str(row.get("order_id")) not in orders or quantity <= 0 or unit_price is None:
            invalid["items"] += 1
            continue
        items.append({**row, "quantity": quantity, "unit_price": unit_price,
                      "category": str(row.get("category") or "Uncategorized")})
    completed_ids = {key for key, row in orders.items() if row["status"] in COMPLETED}
    completed_items = [item for item in items if str(item["order_id"]) in completed_ids]
    completed_orders = [orders[key] for key in completed_ids]
    settled_orders = []
    for row in orders.values():
        if row.get("payment_state") not in SETTLED:
            continue
        if (row.get("payment_record_state") != row.get("payment_state")
                or row.get("currency") != "PKR" or row.get("payment_currency") != "PKR"
                or row.get("amount_minor") is None):
            invalid["payments"] += 1
            continue
        settled_orders.append(row)
    collected_minor = 0
    valid_settled_orders = []
    for row in settled_orders:
        try:
            amount = int(row["amount_minor"])
            if amount < 0 or Decimal(amount) != row["total"] * 100:
                raise ValueError
            collected_minor += amount
            valid_settled_orders.append(row)
        except (TypeError, ValueError):
            invalid["payments"] += 1
    settled_orders = valid_settled_orders
    settled_ids = {str(row["id"]) for row in settled_orders}
    completed_refund_minor = pending_refund_minor = 0
    for row in source["refunds"]:
        if str(row.get("order_id")) not in settled_ids:
            continue
        try:
            amount = int(row.get("amount_minor"))
            if amount < 0:
                raise ValueError
        except (TypeError, ValueError):
            invalid["refunds"] += 1
            continue
        if row.get("state") in FINISHED_REFUNDS:
            completed_refund_minor += amount
        elif row.get("state") in PENDING_REFUNDS:
            pending_refund_minor += amount
    review_rows = []
    for row in source["reviews"]:
        try:
            rating = int(row.get("rating"))
        except (TypeError, ValueError):
            rating = 0
        if rating not in range(1, 6):
            invalid["reviews"] += 1
            continue
        review_rows.append({**row, "rating": rating})
    distribution = {str(star): sum(x["rating"] == star for x in review_rows) for star in range(1, 6)}
    return_rows = []
    for row in source["returns"]:
        if str(row.get("order_id")) not in orders or row.get("reason") not in RETURN_REASONS:
            invalid["returns"] += 1
            continue
        return_rows.append(row)
    received_units = restocked_units = 0
    for row in return_rows:
        if row.get("status") not in {"received", "completed"}:
            continue
        try:
            quantity = int(row.get("quantity"))
            restocked = int(row.get("restock_quantity") or 0)
        except (TypeError, ValueError):
            invalid["returnQuantities"] += 1
            continue
        if quantity < 0 or restocked < 0 or restocked > quantity:
            invalid["returnQuantities"] += 1
            continue
        received_units += quantity
        restocked_units += restocked
    returned_order_ids = {str(row["order_id"]) for row in return_rows
                          if row.get("status") == "completed"}
    category_quantity = Counter()
    product_quantity = Counter()
    for item in completed_items:
        category_quantity[item["category"]] += item["quantity"]
        if item.get("product_id"):
            product_quantity[str(item["product_id"])] += item["quantity"]
    category_counts = Counter(product["category"] for product in products.values())
    stock_class = Counter()
    for product in products.values():
        state = product["status"]
        if state in {"published", "sold_out"}:
            state = "sold_out" if product["stock"] == 0 else "published"
        stock_class[state] += 1
    prices = [float(row["price"]) for row in products.values() if row["price"] is not None]
    order_values = [float(row["total"]) for row in completed_orders]
    order_quantities = Counter()
    for item in completed_items:
        order_quantities[str(item["order_id"])] += item["quantity"]
    quantities = [order_quantities[key] for key in completed_ids]
    # Weekly order activity uses Pakistan calendar boundaries and placement time.
    weekly: list[dict[str, Any]] = []
    if orders:
        frame = pd.DataFrame({"placed": [row["placed"].tz_convert("Asia/Karachi")
                                         for row in orders.values()],
                              "id": list(orders)})
        frame["week"] = frame["placed"].dt.tz_localize(None).dt.to_period("W-SUN").apply(lambda x: x.start_time.strftime("%Y-%m-%d"))
        weekly = [{"week": str(week), "orderCount": int(count)}
                  for week, count in frame.groupby("week")["id"].nunique().items()]
    reasons = Counter(row["reason"] for row in return_rows)
    reason_total = sum(reasons.values())
    cumulative = 0
    pareto = []
    for reason, count in sorted(reasons.items(), key=lambda pair: (-pair[1], pair[0])):
        cumulative += count
        pareto.append({"reason": reason, "count": count,
                       "share": round(count * 100 / reason_total, 1),
                       "cumulativeShare": round(cumulative * 100 / reason_total, 1)})
    category_reason = Counter((row.get("category") or "Uncategorized", row["reason"])
                              for row in return_rows)
    product_rows = [{"id": key, "title": row["title"], "category": row["category"], "price": float(row["price"]),
                     "stock": row["stock"], "completedQuantity": product_quantity[key]}
                    for key, row in products.items() if row["price"] is not None and row["stock"] is not None]
    correlations = {"status": "insufficient_data", "minimum": 3, "count": len(product_rows)}
    if len(product_rows) >= 3:
        numerical = pd.DataFrame(product_rows)[["price", "stock", "completedQuantity"]]
        matrix = numerical.corr()
        correlations = {"status": "available", "count": len(product_rows),
                        "labels": list(matrix.columns),
                        "values": [[None if pd.isna(value) else round(float(value), 3)
                                    for value in row] for row in matrix.to_numpy()]}
    scoped_finance = not payload.filters.get("category") and not payload.filters.get("productId")
    gross = Decimal(collected_minor) / 100
    refunded = Decimal(completed_refund_minor) / 100
    pending = Decimal(pending_refund_minor) / 100
    return {"status": "available" if products or orders or return_rows or review_rows else "no_data",
            "scope": "seller_private", "filters": payload.filters,
            "definitions": {"timezone": "Asia/Karachi",
                "orderPeriod": "Order placement date in Pakistan time; inclusive dates.",
                "inventory": "Current stock; date filters do not reconstruct historical inventory.",
                "finance": "Whole-store only. Settled payment records; pending refunds excluded from net.",
                "completedValue": "Recorded order total for completed orders, not received revenue."},
            "counts": {"products": len(products), "productStates": dict(stock_class),
                "orders": len(orders), "completedOrders": len(completed_ids),
                "cancelledOrders": sum(row["status"] == "cancelled" for row in orders.values()),
                "returnedOrders": len(returned_order_ids & completed_ids),
                "activeSellers": 1 if stock_class["published"] else 0,
                "availableUnits": sum(row["stock"] for row in products.values()
                                      if row["status"] in {"published", "sold_out"}),
                "currentReservedUnits": payload.current_reserved_units,
                "completedUnits": sum(item["quantity"] for item in completed_items),
                "receivedReturnUnits": received_units,
                "restockedReturnUnits": restocked_units,
                "nonRestockedReturnUnits": received_units - restocked_units},
            "rates": {"availability": round(stock_class["published"] * 100 /
                                            (stock_class["published"] + stock_class["sold_out"]), 1)
                      if stock_class["published"] + stock_class["sold_out"] else None,
                "completion": round(len(completed_ids) * 100 / len(orders), 1) if orders else None,
                "cancellation": round(sum(row["status"] == "cancelled" for row in orders.values())
                                      * 100 / len(orders), 1) if orders else None,
                "return": round(len(returned_order_ids & completed_ids) * 100 /
                                len(completed_ids), 1) if completed_ids else None},
            "finance": None if not scoped_finance else {
                "orderedMerchandise": _amount(sum((row["subtotal"] for row in orders.values()), Decimal(0))),
                "completedOrderValue": _amount(sum((row["total"] for row in completed_orders), Decimal(0))),
                "discounts": _amount(sum((row["discount"] for row in orders.values()), Decimal(0))),
                "shipping": _amount(sum((row["shipping"] for row in orders.values()), Decimal(0))),
                "grossCollected": _amount(gross), "completedRefunds": _amount(refunded),
                "pendingRefunds": _amount(pending), "netCollected": _amount(gross-refunded),
                "settledMerchandise": _amount(sum((row["subtotal"]-row["discount"] for row in settled_orders), Decimal(0))),
                "cancelledOrderValue": _amount(sum((row["total"] for row in orders.values() if row["status"] == "cancelled"), Decimal(0))),
                "settledOrderCount": len(settled_ids)},
            "statistics": {"productPrice": _series(prices), "completedOrderValue": _series(order_values),
                "completedOrderQuantity": _series(quantities),
                "productPriceOutliers": _iqr(prices), "completedOrderOutliers": _iqr(order_values),
                "correlation": correlations},
            "feedback": {"count": len(review_rows),
                "average": round(sum(x["rating"] for x in review_rows) / len(review_rows), 2)
                           if review_rows else None,
                "distribution": distribution},
            "series": {"productCategories": [{"category": key, "count": count}
                                            for key, count in sorted(category_counts.items())],
                "categoryQuantity": [{"category": key, "quantity": value}
                                     for key, value in sorted(category_quantity.items())],
                "weeklyOrders": weekly,
                "orderStatuses": [{"status": key, "count": value}
                                  for key, value in sorted(Counter(x["status"] for x in orders.values()).items())],
                "returnPareto": pareto,
                "categoryReasons": [{"category": category, "reason": reason, "count": count}
                                    for (category, reason), count in sorted(category_reason.items())],
                "productPerformance": product_rows},
            "quality": {"source": {key: len(getattr(payload, key)) for key in source},
                "duplicatesRemoved": duplicates, "invalid": dict(invalid)}}
