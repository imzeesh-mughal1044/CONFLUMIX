from src.seller_insights import SellerInsightsRequest, analyze_seller_insights
from fastapi.testclient import TestClient
from src.main import app


def _case():
    return SellerInsightsRequest(
        products=[{"id": "p1", "category": "Phones", "price": "200.00", "stock": 0, "status": "published"},
                  {"id": "p2", "category": "Phones", "price": "400.00", "stock": 3, "status": "published"}],
        orders=[{"id": "o1", "status": "completed", "placed_at": "2026-12-01T20:00:00Z", "completed_at": "2026-12-02T00:00:00Z", "total": "300.00", "subtotal": "290.00", "discount": "0", "shipping": "10", "payment_state": "sandbox_confirmed", "payment_record_state": "sandbox_confirmed", "amount_minor": 30000, "currency": "PKR", "payment_currency": "PKR"},
                {"id": "o2", "status": "cancelled", "placed_at": "2026-12-02T00:00:00Z", "total": "200.00", "subtotal": "200.00", "discount": "0", "shipping": "0", "payment_state": "not_collected", "payment_record_state": None, "amount_minor": None}],
        items=[{"id": "i1", "order_id": "o1", "product_id": "p1", "category": "Phones", "quantity": 2, "unit_price": "145.00"}],
        returns=[{"id": "r1", "order_id": "o1", "reason": "damaged_product", "category": "Phones", "status": "requested"}],
        reviews=[{"id": "v1", "rating": 5}, {"id": "v2", "rating": 3}],
        refunds=[{"id": "f1", "order_id": "o1", "state": "pending_provider", "amount_minor": 5000}],
        current_reserved_units=4,
    )


def test_empty_is_distinct_from_unavailable():
    result = analyze_seller_insights(SellerInsightsRequest())
    assert result["status"] == "no_data"
    assert result["finance"]["grossCollected"] == "0.00"
    assert result["rates"]["completion"] is None


def test_settlement_refund_and_deduplication():
    case = _case()
    case.items.append(dict(case.items[0]))
    result = analyze_seller_insights(case)
    assert result["counts"]["completedOrders"] == 1
    assert result["counts"]["returnedOrders"] == 0
    assert result["counts"]["productStates"] == {"sold_out": 1, "published": 1}
    assert result["counts"]["currentReservedUnits"] == 4
    assert result["counts"]["completedUnits"] == 2
    assert result["rates"]["completion"] == 50
    assert result["rates"]["return"] == 0
    assert result["finance"]["grossCollected"] == "300.00"
    assert result["finance"]["settledMerchandise"] == "290.00"
    assert result["finance"]["cancelledOrderValue"] == "200.00"
    assert result["finance"]["pendingRefunds"] == "50.00"
    assert result["finance"]["netCollected"] == "300.00"
    assert result["feedback"]["average"] == 4
    assert result["series"]["categoryQuantity"] == [{"category": "Phones", "quantity": 2}]
    assert result["quality"]["duplicatesRemoved"]["items"] == 1


def test_completed_refund_and_private_product_finance_scope():
    case = _case()
    case.refunds[0]["state"] = "provider_confirmed"
    case.returns[0]["status"] = "completed"
    case.returns[0]["quantity"] = 2
    case.returns[0]["restock_quantity"] = 1
    result = analyze_seller_insights(case)
    assert result["finance"]["netCollected"] == "250.00"
    assert result["rates"]["return"] == 100
    assert result["counts"]["receivedReturnUnits"] == 2
    assert result["counts"]["restockedReturnUnits"] == 1
    assert result["counts"]["nonRestockedReturnUnits"] == 1
    case.filters["productId"] = "p1"
    assert analyze_seller_insights(case)["finance"] is None


def test_fastapi_contract_returns_structured_aggregates():
    response = TestClient(app).post("/v1/trove/seller-insights", json=_case().model_dump())
    assert response.status_code == 200
    body = response.json()
    assert body["status"] == "available"
    assert body["counts"]["products"] == 2
    assert body["finance"]["grossCollected"] == "300.00"


def test_approved_return_is_not_completed_or_restocked():
    case = _case()
    case.returns[0].update({"status": "approved", "quantity": 2, "restock_quantity": 2})
    result = analyze_seller_insights(case)
    assert result["rates"]["return"] == 0
    assert result["counts"]["receivedReturnUnits"] == 0
    assert result["counts"]["restockedReturnUnits"] == 0


def test_currency_or_amount_mismatch_cannot_count_as_collected():
    case = _case()
    case.orders[0]["payment_currency"] = "USD"
    assert analyze_seller_insights(case)["finance"]["grossCollected"] == "0.00"
    case.orders[0]["payment_currency"] = "PKR"
    case.orders[0]["amount_minor"] = 29999
    result = analyze_seller_insights(case)
    assert result["finance"]["grossCollected"] == "0.00"
    assert result["finance"]["pendingRefunds"] == "0.00"
    assert result["quality"]["invalid"]["payments"] == 1


def test_incomplete_draft_is_counted_without_inventing_price_or_stock():
    case = _case()
    case.products.append({"id": "draft", "category": "Phones", "price": None,
                          "stock": None, "status": "draft"})
    result = analyze_seller_insights(case)
    assert result["counts"]["products"] == 3
    assert result["counts"]["productStates"]["draft"] == 1
    assert result["statistics"]["productPrice"]["count"] == 2
    assert result["counts"]["availableUnits"] == 3
