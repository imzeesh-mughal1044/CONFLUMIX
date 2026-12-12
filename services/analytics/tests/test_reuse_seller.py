from src.reuse_seller import ReuseSellerRequest, analyze_reuse_seller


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
