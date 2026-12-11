from src.return_analysis import (
    CompletedOrder, ReturnAnalysisRequest, ReturnObservation, analyze_returns,
)


def test_return_frequency_and_completed_rate_are_distinct():
    payload = ReturnAnalysisRequest(
        completed_orders=[
            CompletedOrder(order_id="a", category="Phones"),
            CompletedOrder(order_id="b", category="Phones"),
        ],
        returns=[
            ReturnObservation(id="1", order_id="a", item_id="x", reason="damaged_product",
                              status="requested", requested_at="2026-12-01T12:00:00Z",
                              category="Phones"),
            ReturnObservation(id="2", order_id="b", item_id="y", reason="damaged_product",
                              status="approved", requested_at="2026-12-02T12:00:00Z",
                              category="Phones"),
            ReturnObservation(id="3", order_id="b", item_id="z", reason="other",
                              status="completed", requested_at="2026-12-03T12:00:00Z",
                              category="Phones"),
        ],
    )
    result = analyze_returns(payload)
    assert result["requestCount"] == 3
    assert result["returnedOrderCount"] == 1
    assert result["returnRate"] == 50.0
    assert result["reasonFrequency"][0] == {"reason": "damaged_product", "count": 2}
    assert sum(row["count"] for row in result["reasonFrequency"]) == 3


def test_empty_returns_are_not_inferred_as_failed_analytics():
    result = analyze_returns(ReturnAnalysisRequest(completed_orders=[
        CompletedOrder(order_id="a", category="Phones")]))
    assert result["status"] == "no_data"
    assert result["returnRate"] is None


def test_return_outside_completed_order_cohort_does_not_inflate_rate():
    result = analyze_returns(ReturnAnalysisRequest(
        completed_orders=[CompletedOrder(order_id="a", category="Phones")],
        returns=[ReturnObservation(id="1", order_id="older", item_id="x",
                                   reason="quality_issue", status="completed",
                                   requested_at="2026-12-03T12:00:00Z", category="Phones")],
    ))
    assert result["requestCount"] == 1
    assert result["returnedOrderCount"] == 0
    assert result["returnRate"] == 0.0
