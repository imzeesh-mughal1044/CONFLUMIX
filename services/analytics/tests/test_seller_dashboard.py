from fastapi.testclient import TestClient

from src.main import app

client = TestClient(app)


def test_dashboard_calculations_deduplicate_and_do_not_repeat_order_totals() -> None:
    payload = {
        "orders": [
            {"id": "o1", "status": "completed", "total": "100", "placed_at": "2026-11-03T10:00:00Z"},
            {"id": "o1", "status": "completed", "total": "100", "placed_at": "2026-11-03T10:00:00Z"},
            {"id": "o2", "status": "cancelled", "total": "80", "placed_at": "2026-11-04T10:00:00Z"},
            {"id": "o3", "status": "returned", "total": "300", "placed_at": "2026-11-10T10:00:00Z"},
            {"id": "o4", "status": "pending", "total": "bad", "placed_at": "bad-date"},
        ],
        "items": [
            {"id": "i1", "order_id": "o1", "listing_id": "p1", "category": "Audio", "quantity": 2},
            {"id": "i2", "order_id": "o1", "listing_id": "p2", "category": "Home", "quantity": 1},
            {"id": "i3", "order_id": "o3", "listing_id": "p3", "category": "Audio", "quantity": 3},
        ],
        "products": [
            {"id": "p1", "status": "published", "stock_quantity": 5, "category": "Audio"},
            {"id": "p2", "status": "sold_out", "stock_quantity": 0, "category": "Home"},
        ],
        "returns": [
            {"id": "r1", "order_id": "o3", "status": "approved"},
            {"id": "r2", "order_id": "o3", "status": "completed"},
        ],
    }
    body = client.post("/v1/trove/seller-dashboard-analysis", json=payload).json()
    assert body["status"] == "available"
    assert body["kpis"]["totalCompletedOrderValue"] == 400
    assert body["kpis"]["averageOrderValue"] == 200
    assert body["kpis"]["medianOrderValue"] == 200
    assert body["kpis"]["orderCompletionRate"] == 50
    assert body["kpis"]["orderCancellationRate"] == 25
    assert body["kpis"]["returnRate"] == 50
    assert body["kpis"]["outOfStockPercentage"] == 50
    assert body["kpis"]["bestSellingCategories"] == ["Audio"]
    assert body["statistics"]["completedOrderValuePopulationStdDev"] == 100
    assert body["statistics"]["meanOrderQuantity"] == 3
    assert body["statistics"]["medianOrderQuantity"] == 3
    assert body["statistics"]["categoryOrderFrequency"] == [
        {"category": "Audio", "orderCount": 2},
        {"category": "Home", "orderCount": 1},
    ]
    assert body["dataQuality"]["duplicatesRemoved"]["orders"] == 1
    assert body["dataQuality"]["invalidAmounts"] == 1
    assert body["dataQuality"]["invalidDates"] == 1
    assert body["charts"]["weeklyOrderValue"].startswith("data:image/png;base64,")
    assert body["charts"]["orderStatus"].startswith("data:image/png;base64,")
    assert body["charts"]["categorySales"].startswith("data:image/png;base64,")
    assert body["charts"]["orderValueHistogram"].startswith("data:image/png;base64,")


def test_dashboard_empty_and_single_record_are_safe() -> None:
    empty = client.post("/v1/trove/seller-dashboard-analysis", json={}).json()
    assert empty["status"] == "no_data"
    assert empty["kpis"]["averageOrderValue"] is None
    assert empty["kpis"]["orderCompletionRate"] is None
    assert empty["kpis"]["outOfStockPercentage"] is None

    single = client.post("/v1/trove/seller-dashboard-analysis", json={
        "orders": [{"id": "o1", "status": "completed", "total": 25, "placed_at": "2026-12-01T00:00:00Z"}],
        "items": [{"id": "i1", "order_id": "o1", "category": "Other", "quantity": 1}],
    }).json()
    assert single["statistics"]["completedOrderValuePopulationStdDev"] == 0
    assert single["kpis"]["returnRate"] == 0


def test_dashboard_reports_invalid_references_and_tied_categories() -> None:
    body = client.post("/v1/trove/seller-dashboard-analysis", json={
        "orders": [{"id": "o1", "status": "completed", "total": 10, "placed_at": "2026-12-01"}],
        "items": [
            {"id": "i1", "order_id": "o1", "category": "A", "quantity": 2},
            {"id": "i2", "order_id": "o1", "category": "B", "quantity": 2},
            {"id": "i3", "order_id": "missing", "category": "A", "quantity": 99},
            {"id": "i4", "order_id": "o1", "category": "A", "quantity": 0},
        ],
    }).json()
    assert body["kpis"]["bestSellingCategories"] == ["A", "B"]
    assert body["dataQuality"]["invalidReferences"] == 1
    assert body["dataQuality"]["invalidQuantities"] == 1
