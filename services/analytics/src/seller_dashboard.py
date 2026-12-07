"""Seller-scoped TROVE dashboard analytics over API-authorized records."""

from __future__ import annotations

import base64
from io import BytesIO
from typing import Any

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd
import seaborn as sns
from pydantic import BaseModel, Field


class DashboardOrder(BaseModel):
    id: str
    status: str
    total: Any = None
    placed_at: Any = None


class DashboardItem(BaseModel):
    id: str
    order_id: str
    listing_id: str | None = None
    category: str | None = None
    quantity: Any = None


class DashboardProduct(BaseModel):
    id: str
    status: str
    stock_quantity: Any = None
    category: str | None = None


class DashboardReturn(BaseModel):
    id: str
    order_id: str
    status: str


class SellerDashboardRequest(BaseModel):
    orders: list[DashboardOrder] = Field(default_factory=list, max_length=20000)
    items: list[DashboardItem] = Field(default_factory=list, max_length=100000)
    products: list[DashboardProduct] = Field(default_factory=list, max_length=20000)
    returns: list[DashboardReturn] = Field(default_factory=list, max_length=50000)
    filters: dict[str, str | None] = Field(default_factory=dict)


COMPLETED_OUTCOMES = {"completed", "return_requested", "return_approved", "return_rejected", "returned"}
ORDER_STATUSES = {
    "pending", "confirmed", "processing", "completed", "cancelled",
    "return_requested", "return_approved", "return_rejected", "returned",
}
ACTIVE_PRODUCT_STATUSES = {"published", "sold_out"}


def _chart(figure: plt.Figure) -> str:
    output = BytesIO()
    figure.savefig(output, format="png", dpi=130, bbox_inches="tight", metadata={"Software": "CONFLUMIX Analytics"})
    plt.close(figure)
    return "data:image/png;base64," + base64.b64encode(output.getvalue()).decode("ascii")


def _number(value: Any) -> float | None:
    if value is None or not np.isfinite(value):
        return None
    return float(value)


def _percent(numerator: int | float, denominator: int | float) -> float | None:
    return None if denominator == 0 else float(np.divide(numerator, denominator) * 100)


def seller_dashboard_analytics(payload: SellerDashboardRequest) -> dict[str, Any]:
    raw = {"orders": len(payload.orders), "items": len(payload.items), "products": len(payload.products), "returns": len(payload.returns)}
    orders = pd.DataFrame([record.model_dump() for record in payload.orders])
    items = pd.DataFrame([record.model_dump() for record in payload.items])
    products = pd.DataFrame([record.model_dump() for record in payload.products])
    returns = pd.DataFrame([record.model_dump() for record in payload.returns])

    duplicate_counts = {
        "orders": 0 if orders.empty else len(orders) - len(orders.drop_duplicates(subset=["id"], keep="last")),
        "items": 0 if items.empty else len(items) - len(items.drop_duplicates(subset=["id"], keep="last")),
        "products": 0 if products.empty else len(products) - len(products.drop_duplicates(subset=["id"], keep="last")),
        "returns": 0 if returns.empty else len(returns) - len(returns.drop_duplicates(subset=["id"], keep="last")),
    }
    if not orders.empty: orders = orders.drop_duplicates(subset=["id"], keep="last")
    if not items.empty: items = items.drop_duplicates(subset=["id"], keep="last")
    if not products.empty: products = products.drop_duplicates(subset=["id"], keep="last")
    if not returns.empty: returns = returns.drop_duplicates(subset=["id"], keep="last")

    invalid_dates = invalid_amounts = invalid_quantities = invalid_references = invalid_statuses = 0
    if not orders.empty:
        orders["status"] = orders["status"].astype(str).str.strip().str.lower()
        invalid_status = ~orders["status"].isin(ORDER_STATUSES)
        invalid_statuses = int(invalid_status.sum())
        orders = orders.loc[~invalid_status].copy()
        orders["total_numeric"] = pd.to_numeric(orders["total"], errors="coerce")
        valid_amount = orders["total_numeric"].notna() & np.isfinite(orders["total_numeric"]) & (orders["total_numeric"] >= 0)
        invalid_amounts = int((~valid_amount).sum())
        orders["amount_valid"] = valid_amount
        orders["placed_datetime"] = pd.to_datetime(orders["placed_at"], errors="coerce", utc=True)
        invalid_dates = int(orders["placed_datetime"].isna().sum())
        orders["completed_outcome"] = orders["status"].isin(COMPLETED_OUTCOMES)

    if not items.empty:
        items["quantity_numeric"] = pd.to_numeric(items["quantity"], errors="coerce")
        valid_quantity = items["quantity_numeric"].notna() & np.isfinite(items["quantity_numeric"]) & (items["quantity_numeric"] > 0)
        invalid_quantities = int((~valid_quantity).sum())
        items = items.loc[valid_quantity].copy()
        valid_order_ids = set() if orders.empty else set(orders["id"])
        valid_reference = items["order_id"].isin(valid_order_ids)
        invalid_references += int((~valid_reference).sum())
        items = items.loc[valid_reference].copy()
        items["category"] = items["category"].fillna("Unknown").astype(str).str.strip().replace("", "Unknown")

    if not products.empty:
        products["status"] = products["status"].astype(str).str.strip().str.lower()
        products["stock_numeric"] = pd.to_numeric(products["stock_quantity"], errors="coerce")
        products["category"] = products["category"].fillna("Unknown").astype(str).str.strip().replace("", "Unknown")
        products["out_of_stock"] = (products["status"] == "sold_out") | (products["stock_numeric"] == 0)

    if not returns.empty:
        valid_order_ids = set() if orders.empty else set(orders["id"])
        valid_reference = returns["order_id"].isin(valid_order_ids)
        invalid_references += int((~valid_reference).sum())
        returns = returns.loc[valid_reference].copy()
        returns["status"] = returns["status"].astype(str).str.strip().str.lower()

    eligible_count = len(orders)
    completed = orders.loc[orders["completed_outcome"]].copy() if not orders.empty else pd.DataFrame()
    completed_valid = completed.loc[completed["amount_valid"]].copy() if not completed.empty else pd.DataFrame()
    completed_values = completed_valid["total_numeric"].astype(float) if not completed_valid.empty else pd.Series(dtype=float)
    completed_count = len(completed)
    cancelled_count = int((orders["status"] == "cancelled").sum()) if not orders.empty else 0
    returned_order_ids = set(returns.loc[returns["status"].isin(["approved", "completed"]), "order_id"]) if not returns.empty else set()

    active_products = products.loc[products["status"].isin(ACTIVE_PRODUCT_STATUSES)].copy() if not products.empty else pd.DataFrame()
    out_of_stock = active_products.loc[(active_products["status"] == "sold_out") | (active_products["stock_numeric"] == 0)] if not active_products.empty else pd.DataFrame()

    completed_ids = set() if completed.empty else set(completed["id"])
    completed_items = items.loc[items["order_id"].isin(completed_ids)].copy() if not items.empty else pd.DataFrame()
    category_quantity = completed_items.groupby("category", dropna=False)["quantity_numeric"].sum().sort_values(ascending=False) if not completed_items.empty else pd.Series(dtype=float)
    category_order_frequency = completed_items.groupby("category", dropna=False)["order_id"].nunique().sort_values(ascending=False) if not completed_items.empty else pd.Series(dtype=int)
    best_categories: list[str] = []
    if not category_quantity.empty:
        best_categories = [str(value) for value in category_quantity[category_quantity == category_quantity.iloc[0]].index]

    dated_orders = orders.dropna(subset=["placed_datetime"]).set_index("placed_datetime") if not orders.empty else pd.DataFrame()
    weekly_activity = dated_orders.resample("W-MON", label="left", closed="left")["id"].count() if not dated_orders.empty else pd.Series(dtype=int)
    dated_completed = completed_valid.dropna(subset=["placed_datetime"]).set_index("placed_datetime") if not completed_valid.empty else pd.DataFrame()
    weekly_value = dated_completed.resample("W-MON", label="left", closed="left")["total_numeric"].sum() if not dated_completed.empty else pd.Series(dtype=float)

    order_quantities = completed_items.groupby("order_id")["quantity_numeric"].sum().astype(float) if not completed_items.empty else pd.Series(dtype=float)
    status_counts = orders["status"].value_counts() if not orders.empty else pd.Series(dtype=int)
    availability = []
    if not active_products.empty:
        product_summary = active_products.groupby("category").agg(
            activeProducts=("id", "count"),
            outOfStockProducts=("out_of_stock", "sum"),
        )
        ordered = category_quantity.rename("completedOrderQuantity")
        comparison = product_summary.merge(ordered, left_index=True, right_index=True, how="outer").fillna(0)
        availability = [{"category": str(index), "activeProducts": int(row.activeProducts),
                         "outOfStockProducts": int(row.outOfStockProducts),
                         "completedOrderQuantity": float(row.completedOrderQuantity)}
                        for index, row in comparison.iterrows()]

    charts: dict[str, str | None] = {"weeklyOrderValue": None, "orderStatus": None, "categorySales": None, "orderValueHistogram": None}
    if not weekly_value.empty:
        figure, axis = plt.subplots(figsize=(7.2, 3.4)); axis.plot(weekly_value.index, weekly_value.values, marker="o", color="#0B5D63")
        axis.set(title="Weekly recorded completed-order value", xlabel="Week", ylabel="Value (PKR)"); figure.autofmt_xdate(); figure.tight_layout()
        charts["weeklyOrderValue"] = _chart(figure)
    if not status_counts.empty:
        figure, axis = plt.subplots(figsize=(5.2, 3.8)); axis.pie(status_counts.values, labels=status_counts.index, autopct="%1.0f%%", startangle=90, wedgeprops={"width": .42})
        axis.set_title("Order status distribution"); figure.tight_layout(); charts["orderStatus"] = _chart(figure)
    if not category_quantity.empty:
        figure, axis = plt.subplots(figsize=(7.2, 3.8)); category_quantity.sort_values().plot.barh(ax=axis, color="#FF6B2C")
        axis.set(title="Completed-order quantity by category", xlabel="Quantity", ylabel="Category"); figure.tight_layout(); charts["categorySales"] = _chart(figure)
    if not completed_values.empty:
        figure, axis = plt.subplots(figsize=(6.4, 3.4)); sns.histplot(completed_values, bins=min(10, max(1, int(np.sqrt(len(completed_values))))), ax=axis, color="#0B5D63")
        axis.set(title="Completed-order value distribution", xlabel="Order value (PKR)", ylabel="Orders"); figure.tight_layout(); charts["orderValueHistogram"] = _chart(figure)

    kpis = {
        "totalCompletedOrderValue": _number(completed_values.sum()) if len(completed_values) else None,
        "averageOrderValue": _number(np.mean(completed_values)) if len(completed_values) else None,
        "medianOrderValue": _number(np.median(completed_values)) if len(completed_values) else None,
        "orderCompletionRate": _percent(completed_count, eligible_count),
        "orderCancellationRate": _percent(cancelled_count, eligible_count),
        "returnRate": _percent(len(returned_order_ids & completed_ids), completed_count),
        "outOfStockPercentage": _percent(len(out_of_stock), len(active_products)),
        "bestSellingCategories": best_categories,
        "weeklyOrderActivity": [{"week": index.isoformat(), "orderCount": int(value)} for index, value in weekly_activity.items()],
    }
    statistics = {
        "minimumCompletedOrderValue": _number(np.min(completed_values)) if len(completed_values) else None,
        "maximumCompletedOrderValue": _number(np.max(completed_values)) if len(completed_values) else None,
        "completedOrderValueRange": _number(np.max(completed_values) - np.min(completed_values)) if len(completed_values) else None,
        "meanOrderQuantity": _number(np.mean(order_quantities)) if len(order_quantities) else None,
        "medianOrderQuantity": _number(np.median(order_quantities)) if len(order_quantities) else None,
        "completedOrderValuePopulationStdDev": _number(np.std(completed_values, ddof=0)) if len(completed_values) else None,
        "categoryOrderFrequency": [{"category": str(index), "orderCount": int(value)} for index, value in category_order_frequency.items()],
        "availabilityComparison": availability,
    }
    quality = {
        "sourceRecords": raw, "duplicatesRemoved": duplicate_counts, "invalidAmounts": invalid_amounts,
        "invalidQuantities": invalid_quantities, "invalidDates": invalid_dates, "invalidReferences": invalid_references,
        "invalidStatuses": invalid_statuses,
        "eligibleOrders": eligible_count, "completedOrders": completed_count, "completedOrdersWithValidAmounts": len(completed_values),
    }
    return {"status": "available" if eligible_count or len(active_products) else "no_data", "filters": payload.filters,
            "kpis": kpis, "statistics": statistics, "orderStatusCounts": {str(k): int(v) for k, v in status_counts.items()},
            "charts": charts, "dataQuality": quality,
            "definitions": {"completedOutcomeStatuses": sorted(COMPLETED_OUTCOMES), "standardDeviation": "population",
                            "valueMeaning": "Recorded order amounts; not verified revenue or received payments."}}
