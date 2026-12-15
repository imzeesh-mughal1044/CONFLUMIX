from src.reuse_seller_advanced import analyze_advanced
from src.reuse_seller import ReuseSellerRequest, analyze_reuse_seller


def test_completed_revenue_refund_and_payment_attempts_are_not_double_counted():
    listings = [{"id": "l1", "title": "Laptop", "status": "sold", "published_at": "2026-01-01T00:00:00Z", "saved_count": 2}]
    sale = {"id": "t1", "listing_id": "l1", "completed_at": "2026-01-08T00:00:00Z", "payment_state": "sandbox_confirmed", "payment_method": "safepay_sandbox", "agreed_price": "1000", "quantity": 2, "delivery_charge": "100", "refund_minor": 25000, "category": "Laptops"}
    result = analyze_advanced(listings, [], [sale, sale], None, None, "2026-01-09")
    commercial = result["commercial"]
    assert commercial["completedOrders"] == 1
    assert commercial["grossMerchandise"] == "2000.00"
    assert commercial["deliveryCharges"] == "100.00"
    assert commercial["recordedRefunds"] == "250.00"
    assert commercial["netMerchandise"] is None
    assert commercial["paymentMethods"] == [{"label": "safepay_sandbox", "count": 1}]


def test_inventory_age_and_sell_through_use_publication():
    listings = [{"id": "l1", "status": "active", "availability": "available", "published_at": "2026-01-01T00:00:00Z", "created_at": "2025-01-01T00:00:00Z"},
                {"id": "l2", "status": "draft", "published_at": None}]
    result = analyze_advanced(listings, [], [], None, None, "2026-02-10")
    assert result["inventory"]["ageBuckets"][1]["count"] == 1
    assert result["inventory"]["sellThroughPercent"] == 0


def test_negotiation_cohort_deduplicates_counteroffers_and_completed_sales():
    offers = [{"negotiation_id": "n1", "created_at": "2026-01-03T00:00:00Z", "ever_accepted": True},
              {"negotiation_id": "n1", "created_at": "2026-01-03T00:00:00Z", "ever_accepted": True},
              {"negotiation_id": "n2", "created_at": "2026-01-04T00:00:00Z", "ever_accepted": False}]
    sale = {"id": "t1", "listing_id": "l1", "negotiation_id": "n1", "completed_at": "2026-01-08T00:00:00Z", "payment_state": "offline_recorded", "agreed_price": "500", "quantity": 1}
    result = analyze_advanced([], offers, [sale], "2026-01-01", "2026-01-31", "2026-02-01")
    assert [stage["count"] for stage in result["negotiationFunnel"]["stages"]] == [2, 1, 1, 1]


def test_unsettled_orders_and_missing_views_are_not_reported_as_sales_or_zero_views():
    sale = {"id": "t1", "listing_id": "l1", "completed_at": "2026-01-08T00:00:00Z", "payment_state": "pending_sandbox", "agreed_price": "500", "quantity": 1}
    result = analyze_advanced([{"id": "l1", "saved_count": 0}], [], [sale], None, None)
    assert result["commercial"]["completedOrders"] == 0
    assert result["products"][0]["views"] == 0


def test_engagement_events_are_filtered_deduplicated_and_grouped_in_pakistan_time():
    listings = [{"id": "l1", "status": "active", "category": "Laptops", "saved_count": 2}, {"id": "l2", "status": "active", "category": "Phones"}]
    events = [{"id": "e1", "listing_id": "l1", "event_type": "view", "occurred_at": "2026-01-05T20:00:00Z"},
              {"id": "e2", "listing_id": "l1", "event_type": "cart_add", "occurred_at": "2026-01-05T20:00:00Z"},
              {"id": "e3", "listing_id": "l2", "event_type": "checkout_start", "occurred_at": "2026-01-05T20:00:00Z"}]
    result = analyze_reuse_seller(ReuseSellerRequest(listings=listings, engagement=events + [events[0]], category="Laptops", from_date="2026-01-06", to_date="2026-01-06"))
    assert result["engagement"]["productViews"] == 1
    assert result["engagement"]["cartAdditions"] == 1
    assert result["engagement"]["checkoutStarts"] == 0
    assert result["engagement"]["heatmap"][4]["count"] == 2
    assert result["products"][0]["views"] == 1


def test_confirmed_lifecycle_events_use_selected_seller_listings_once():
    listings = [{"id": "l1", "status": "active", "category": "Laptops"}, {"id": "l2", "status": "active", "category": "Phones"}]
    event = {"id": "x1", "listing_id": "l1", "source_mode": "trove", "target_mode": "reuse", "confirmed_at": "2026-01-05T20:00:00Z"}
    other = {"id": "x2", "listing_id": "l2", "source_mode": "reuse", "target_mode": "haven", "confirmed_at": "2026-01-05T20:00:00Z"}
    result = analyze_reuse_seller(ReuseSellerRequest(listings=listings, lifecycle=[event,event,other], category="Laptops", from_date="2026-01-06", to_date="2026-01-06"))
    assert result["reuse"]["lifecycle"] == [{"label": "trove → reuse", "count": 1}]


def test_conversion_uses_private_api_aggregates_and_selected_product():
    listings = [{"id": "l1", "status": "active"}, {"id": "l2", "status": "active"}]
    cohorts = [{"listing_id": "l1", "viewers": 4, "view_to_cart": 2, "view_cart_checkout": 1},
               {"listing_id": "l2", "viewers": 7, "view_to_cart": 3, "view_cart_checkout": 2}]
    result = analyze_reuse_seller(ReuseSellerRequest(listings=listings, engagement_cohorts=cohorts, product_id="l1"))
    assert result["engagement"]["conversion"]["viewToCartPercent"] == 50.0
    assert result["engagement"]["conversion"]["cartToCheckoutPercent"] == 50.0
    assert result["engagement"]["conversion"]["viewers"] == 4


def test_pricing_uses_completed_settled_snapshots_and_real_publication_dates():
    listings = [{"id": "l1", "title": "Laptop", "published_at": "2026-01-01T20:00:00Z"}]
    sale = {"id": "t1", "listing_id": "l1", "completed_at": "2026-01-10T20:00:00Z",
            "published_at": "2026-01-01T20:00:00Z", "payment_state": "offline_recorded",
            "agreed_price": "800", "original_asking_price": "1000", "quantity": 2,
            "condition": "good", "negotiation_id": "n1"}
    result = analyze_advanced(listings, [], [sale, sale], None, None, "2026-01-11")
    assert result["commercial"]["medianDaysToSell"] == 9
    assert result["pricing"]["saleObservations"] == [{"price": 1600.0, "days": 9, "condition": "good"}]
    assert result["pricing"]["negotiatedDifference"]["histogram"] == [{"label": "400.00", "count": 1}]
    assert result["pricing"]["conditionDurations"][0]["median"] == 9
    assert result["products"][0]["medianCompletedSale"] == "1600.00"
    assert result["products"][0]["medianDaysToSell"] == 9


def test_category_filter_keeps_listings_offers_and_sales_in_one_seller_selection():
    listings = [{"id": "l1", "status": "active", "category": "Laptops", "condition": "good", "created_at": "2026-01-01T00:00:00Z"},
                {"id": "l2", "status": "active", "category": "Phones", "condition": "good", "created_at": "2026-01-01T00:00:00Z"}]
    offers = [{"negotiation_id": "n1", "listing_id": "l1", "status": "open", "created_at": "2026-01-02T00:00:00Z"},
              {"negotiation_id": "n2", "listing_id": "l2", "status": "open", "created_at": "2026-01-02T00:00:00Z"}]
    transactions = [{"id": "t1", "listing_id": "l1", "completed_at": "2026-01-03T00:00:00Z", "payment_state": "offline_recorded", "agreed_price": "100", "quantity": 1},
                    {"id": "t2", "listing_id": "l2", "completed_at": "2026-01-03T00:00:00Z", "payment_state": "offline_recorded", "agreed_price": "200", "quantity": 1}]
    result = analyze_reuse_seller(ReuseSellerRequest(listings=listings, offers=offers, transactions=transactions, category="Laptops"))
    assert result["snapshot"]["total"] == 1
    assert result["offerAnalysis"]["submittedNegotiations"] == 1
    assert result["commercial"]["completedOrders"] == 1
    assert result["commercial"]["grossMerchandise"] == "100.00"


def test_previous_period_uses_equal_length_and_zero_baseline_has_no_growth_percentage():
    earlier = {"id": "a", "listing_id": "l1", "completed_at": "2026-01-04T00:00:00Z", "payment_state": "offline_recorded", "agreed_price": "100", "quantity": 1}
    current = {"id": "b", "listing_id": "l1", "completed_at": "2026-01-14T00:00:00Z", "payment_state": "offline_recorded", "agreed_price": "150", "quantity": 1}
    result = analyze_advanced([], [], [earlier, current], "2026-01-10", "2026-01-19")
    assert result["commercial"]["previousPeriod"] == {"from": "2025-12-31", "to": "2026-01-09", "completedOrders": 1, "grossMerchandise": "100.00", "changePercent": 50.0}
    empty_base = analyze_advanced([], [], [current], "2026-01-10", "2026-01-19")
    assert empty_base["commercial"]["previousPeriod"]["changePercent"] is None
