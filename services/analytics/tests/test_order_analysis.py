from src.order_analysis import OrderAnalysisRequest, analyze_orders


def observation(index: int, amount: int, status: str = "completed") -> dict:
    return {
        "id": str(index), "placed_at": f"2026-12-{index + 1:02d}T10:00:00Z",
        "status": status, "total": amount, "quantity": 1,
    }


def test_order_analysis_distinguishes_empty_and_insufficient_data():
    assert analyze_orders(OrderAnalysisRequest())["status"] == "no_data"
    result = analyze_orders(OrderAnalysisRequest(orders=[observation(1, 100)]))
    assert result["count"] == 1
    assert result["outliers"]["status"] == "insufficient_data"
    assert result["outliers"]["count"] is None


def test_order_analysis_cleans_records_and_uses_iqr_only_with_enough_orders():
    rows = [observation(index, 100) for index in range(7)] + [observation(7, 1000)]
    rows += [observation(7, 1000), observation(8, -10)]
    result = analyze_orders(OrderAnalysisRequest(orders=rows))
    assert result["count"] == 8
    assert result["quality"] == {"input": 10, "duplicatesRemoved": 1, "invalidRows": 1}
    assert result["outliers"]["status"] == "available"
    assert result["outliers"]["count"] == 1
    assert result["statusCounts"] == {"completed": 8}
