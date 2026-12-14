from src.reuse_seller import ReuseSellerRequest, analyze_reuse_seller


def test_offer_conversion_counts_threads_once_and_not_as_sales():
    result = analyze_reuse_seller(ReuseSellerRequest(offers=[
        {"negotiation_id": "n1", "status": "accepted", "ever_accepted": True, "amount": "120.00"},
        {"negotiation_id": "n1", "status": "accepted", "ever_accepted": True, "amount": "150.00"},
        {"negotiation_id": "n2", "status": "open", "ever_accepted": False, "amount": "80.00"},
    ]))
    assert result["offerAnalysis"]["submittedNegotiations"] == 2
    assert result["offerAnalysis"]["everAccepted"] == 1
    assert result["offerAnalysis"]["acceptanceRatePercent"] == 50.0
    assert result["offerAnalysis"]["medianProposedAmount"] == "120.00"
    assert result["snapshot"]["sold"] == 0


def listing(identifier, status, price, created="2026-12-07T20:00:00Z", **extra):
    row = {"id": identifier, "status": status, "availability": "available", "asking_price": price,
            "condition": "good", "category": "Laptops", "created_at": created,
            "published_at": "2026-12-08T00:00:00Z" if status != "draft" else None}
    return {**row, **extra}


def test_snapshot_and_period_activity_are_separate():
    result = analyze_reuse_seller(ReuseSellerRequest(listings=[
        listing("a", "active", "100.00"),
        listing("b", "active", "200.00", created="2026-12-15T00:00:00Z"),
        listing("c", "draft", "900.00"),
    ], from_date="2026-12-08", to_date="2026-12-08"))
    assert result["snapshot"]["total"] == 3
    assert result["snapshot"]["averageAskingPrice"] == "150.00"
    assert result["snapshot"]["medianAskingPrice"] == "150.00"
    assert result["charts"]["weeklyListingActivity"] == [{"week": "2026-12-07", "count": 2}]
    assert result["charts"]["categoryDistribution"] == [{"label": "Laptops", "count": 2}]


def test_empty_and_removed_unused_drafts_are_not_fabricated():
    empty = analyze_reuse_seller(ReuseSellerRequest())
    assert empty["status"] == "no_data"
    assert empty["snapshot"]["averageAskingPrice"] is None
    result = analyze_reuse_seller(ReuseSellerRequest(listings=[listing("a", "removed", "50", published_at=None)]))
    assert result["snapshot"]["total"] == 0


def test_completed_transactions_exclude_agreements_and_respect_completion_period():
    result = analyze_reuse_seller(ReuseSellerRequest(
        offers=[{"negotiation_id": "open", "status": "accepted", "ever_accepted": True, "amount": "90"}],
        transactions=[
            {"id": "one", "order_total": "120.00", "published_at": "2026-12-01T00:00:00Z",
             "completed_at": "2026-12-03T00:00:00Z", "has_return": False},
            {"id": "two", "order_total": "200.00", "published_at": "2026-12-02T00:00:00Z",
             "completed_at": "2026-12-04T00:00:00Z", "has_return": True},
            {"id": "three", "order_total": "900.00", "published_at": "2026-12-01T00:00:00Z",
             "completed_at": "2026-12-10T00:00:00Z", "has_return": False},
        ], from_date="2026-12-03", to_date="2026-12-04"))
    assert result["completedTransactions"]["count"] == 2
    assert result["completedTransactions"]["medianOrderValue"] == "160.00"
    assert result["completedTransactions"]["returnRequestCount"] == 1
    assert result["completedTransactions"]["medianDaysFromPublication"] == 2.0
    assert result["offerAnalysis"]["everAccepted"] == 1
