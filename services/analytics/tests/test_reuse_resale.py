"""Isolated numerical fixtures only: never submitted as marketplace activity."""
import json
import pytest
from pydantic import ValidationError
from src.reuse_resale import ResaleRequest, analyze_resale
from src.reuse_benchmark import BenchmarkRequest, BenchmarkObservation, analyze_reuse_benchmark


def listing(id="l", **kwargs):
    return dict(id=id, title=f"ISOLATED TEST {id}", category="Laptop", category_id="c", condition="good", status="active", availability="available",
                brand="Acme", model="One", attributes={"ram": {"value": 8, "unit": "GB"}}, asking_price=100, currency="PKR", quantity=3,
                published_at="2026-11-01T00:00:00Z", current_saves=2, **kwargs)


def event(id="e", kind="detail_view", listing_id="l", at="2026-12-10T10:00:00Z", **kwargs):
    return dict(id=id, listing_id=listing_id, type=kind, occurredAt=at, visitor="a:isolated", source="discovery", impressionId=None, **kwargs)


def request(model="community", **kwargs):
    return ResaleRequest(model=model, start="2026-12-01T19:00:00Z", end="2026-12-31T19:00:00Z", observedThrough="2027-01-01T00:00:00Z",
                         collection=[{"startedAt": "2026-11-01T00:00:00Z"}], **kwargs)


def sale(id="t", **kwargs):
    result = dict(id=id, listing_id="l", reservation_id="r", offer_id=None, status="completed", created_at="2026-12-09T10:00:00Z", completed_at="2026-12-10T10:00:00Z",
                  agreed_price=90, original_asking_price=100, quantity=2, currency="PKR", payment_state="offline_recorded", payment_record_state="offline_recorded",
                  payment_currency="PKR", amount_minor=19000, total=190, delivery_charge=10, refund_minor=0, condition_snapshot="good")
    return result | kwargs


def test_community_activity_no_commerce_or_inferred_sold_time():
    l = listing() | {"status": "sold", "updated_at": "2026-12-12T10:00:00Z"}
    result = analyze_resale(request(listings=[l]))
    assert result["ownerReportedSold"] == 1 and result["commercial"] is None and result["negotiation"] is None
    assert result["duration"]["status"] == "unavailable" and result["duration"]["distribution"]["statistics"]["count"] == 0
    assert result["activity"]["kind"] == "activity_comparison" and result["activity"]["overall"] is None


def test_community_rejects_commercial_payloads():
    for key in ("transactions", "negotiations", "reservations"):
        with pytest.raises(ValidationError):
            request(**{key: [{"id": "foreign"}]})


def test_dedup_filter_identity_ctr_and_privacy():
    impression = event("i", "impression")
    click = event("c", "listing_click", at="2026-12-10T10:01:00Z") | {"impressionId": "i"}
    events = [impression, click, event(), event(), event("foreign", listing_id="foreign")]
    result = analyze_resale(request(listings=[listing()], events=events))
    a = result["audience"]
    assert a["totals"] == {"impression": 1, "listing_click": 1, "detail_view": 1, "contact_initiation": 0}
    assert a["ctr"]["value"] == 100 and a["uniqueIdentifiableViewers"] == 1
    assert result["listings"][0]["engagement"]["totals"] == a["totals"]
    assert 'a:isolated' not in json.dumps(result) and '"visitor"' not in json.dumps(result)


def test_contact_ratio_and_sources_are_event_specific():
    events = [event(), event("c1", "contact_initiation"), event("c2", "contact_initiation") | {"source": "direct"}, event("i", "impression") | {"source": "search"}]
    result = analyze_resale(request(listings=[listing()], events=events))
    assert result["contactViewRatio"]["value"] == 200
    assert result["sources"]["impression"]["groups"][0]["label"] == "search"
    assert result["sources"]["detail_view"]["total"] == 1
    assert result["sources"]["contact_initiation"]["total"] == 2


def test_save_snapshot_retained_history_and_scope():
    saves = [{"id": "s", "listing_id": "l", "saved_at": "2026-12-10T00:00:00Z"}, {"id": "foreign", "listing_id": "other", "saved_at": "2026-12-10T00:00:00Z"}]
    result = analyze_resale(request(listings=[listing()], saves=saves))
    assert result["retainedSaves"] == 1 and result["currentSaves"] == 2
    assert sum(p["count"] for p in result["trends"]["retained_saves"]["points"]) == 1
    assert "unsaved history is unavailable" in result["definitions"]["saves"]


def test_prospective_coverage_rolling_and_previous():
    p = request(listings=[listing()], events=[event()])
    p.collection = [{"startedAt": "2026-12-10T12:00:00Z"}]
    p.observedThrough = __import__('datetime').datetime.fromisoformat("2026-12-13T10:00:00+00:00")
    result = analyze_resale(p)
    assert result["audience"]["period"]["comparisonAvailable"] is False
    assert result["audience"]["totals"]["detail_view"] == 0
    points = result["trends"]["detail_view"]["points"]
    assert points[0]["label"] == "2026-12-10" and all(p["rollingAverage"] is None for p in points)
    assert any(c["count"] is None for c in result["trends"]["detail_view"]["heatmap"])


@pytest.mark.parametrize("frequency", ["daily", "weekly", "monthly"])
def test_unique_viewer_bins_and_finite_serialization(frequency):
    result = analyze_resale(request(listings=[listing()], filters={"frequency": frequency}, events=[event(), event("second", at="2026-12-10T11:00:00Z")]))
    assert sum(p["count"] for p in result["trends"]["unique_viewers"]["points"]) == 1
    json.dumps(result, allow_nan=False)


def test_commercial_settlement_currency_refunds_and_delivery():
    transactions = [sale(), sale("refund", refund_minor=100), sale("pending", payment_record_state="pending"), sale("currency", currency="USD"), sale("amount", amount_minor=123)]
    result = analyze_resale(request("professional", listings=[listing()], transactions=transactions))
    c = result["commercial"]
    assert c["completedSettledOrders"] == 2 and c["eligibleOrders"] == 1 and c["excludedRefundOrders"] == 1
    assert c["merchandise"] == 180 and c["units"] == 2 and c["directOrders"] == 1 and c["negotiatedOrders"] == 0
    assert c["pareto"][0]["cumulativePercentage"] == 100


def test_duration_is_first_sale_per_listing_not_every_unit():
    result = analyze_resale(request("professional", listings=[listing()], transactions=[sale(), sale("later", completed_at="2026-12-12T10:00:00Z")]))
    assert result["duration"]["distribution"]["statistics"]["count"] == 1
    assert result["duration"]["distribution"]["statistics"]["median"] == pytest.approx(39+10/24)
    old = sale("old", completed_at="2026-11-20T00:00:00Z")
    result = analyze_resale(request("professional", listings=[listing()], transactions=[old, sale()]))
    assert result["duration"]["distribution"]["statistics"]["count"] == 0


def test_negotiation_snapshots_resolved_denominator_and_durations():
    accepted = dict(id="n", listing_id="l", status="accepted", created_at="2026-12-08T10:00:00Z", asking_price_snapshot=100,
        accepted_amount=80, accepted_offer_id="o", accepted_at="2026-12-10T10:00:00Z", resolved_at="2026-12-10T10:00:00Z",
        proposals=[dict(id="o", kind="offer", status="accepted", amount=80, currency="PKR", created_at="2026-12-08T10:00:00Z", responded_at="2026-12-10T10:00:00Z")])
    pending = dict(id="p", listing_id="l", status="open", created_at="2026-12-10T10:00:00Z", proposals=[])
    result = analyze_resale(request("professional", listings=[listing() | {"asking_price": 999}], negotiations=[accepted, pending],
        reservations=[dict(id="r", listing_id="l", offer_id="o", created_at="2026-12-10T10:00:00Z")], transactions=[sale(offer_id="o")]))
    n = result["negotiation"]
    assert n["threadsStarted"] == 2 and n["resolvedThreads"] == 1 and n["pendingThreads"] == 1
    assert n["resolvedAcceptance"]["value"] == 100 and n["discounts"]["statistics"]["median"] == 20
    assert n["firstResponseDays"]["statistics"]["median"] == 2 and n["acceptedToReservationDays"]["statistics"]["median"] == 0
    assert result["commercial"]["negotiatedOrders"] == 1


def test_missing_original_snapshot_is_not_current_price():
    result = analyze_resale(request("professional", listings=[listing()], negotiations=[dict(id="n", listing_id="l", status="accepted", accepted_amount=80, accepted_at="2026-12-10T00:00:00Z")]))
    assert result["negotiation"]["acceptedAgreements"] == 1
    assert result["negotiation"]["discounts"]["statistics"]["count"] == 0


def test_withdrawal_is_not_a_seller_response_and_single_items_have_no_coverage():
    thread = dict(id="n", listing_id="l", status="withdrawn", created_at="2026-12-08T10:00:00Z", proposals=[
        dict(id="o", kind="offer", status="withdrawn", amount=80, currency="PKR", created_at="2026-12-08T10:00:00Z", responded_at="2026-12-10T10:00:00Z")])
    result = analyze_resale(request("professional", listings=[listing() | {"quantity": 1}], negotiations=[thread], transactions=[sale(quantity=3)]))
    assert result["negotiation"]["firstResponseDays"]["statistics"]["count"] == 0
    assert result["listings"][0]["coverageDays"] is None
    result = analyze_resale(request("professional", listings=[listing()], transactions=[sale(quantity=3)]))
    assert result["listings"][0]["coverageDays"] == 30


def test_matrix_thresholds_geographic_suppression_and_no_condition_score():
    listings = [listing(str(i)) | {"location_id": "city", "region": "Lahore"} for i in range(4)]
    result = analyze_resale(request(listings=listings))
    assert result["matrix"] == [] and result["geography"]["regions"] == []
    assert result["conditions"]["status"] == "insufficient_data"
    listings.append(listing("4") | {"location_id": "city", "region": "Lahore"})
    result = analyze_resale(request(listings=listings))
    assert result["geography"]["regions"][0]["count"] == 5
    assert next(i for i in result["insights"] if i["id"] == "relay.active-supply")["observationCount"] == 5


def test_populated_matrix_uses_category_medians_and_actual_bubble_values():
    listings = [listing(str(i)) | {"asking_price": (i+1)*100} for i in range(4)]
    events = [event(f"v{i}-{j}", listing_id=str(i)) | {"visitor": f"a:{i}-{j}"} for i in range(4) for j in range(30)]
    events += [event(f"c{i}-{j}", kind="contact_initiation", listing_id=str(i)) for i in range(4) for j in range(i*2)]
    result = analyze_resale(request(listings=listings, events=events))
    assert len(result["matrix"]) == 4
    assert [r["size"] for r in result["matrix"]] == [100,200,300,400]
    assert result["matrix"][0]["y"] == 0 and result["matrix"][0]["medianRatio"] == 10
    assert result["matrix"][0]["medianViews"] == 30


def test_benchmark_flags_but_keeps_all_valid_extremes():
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=40, observations=[BenchmarkObservation(price=p) for p in [10,20,30,40,50,60,70,10000]]))
    assert result["count"] == 8 and result["max"] == 10000 and result["unusualPriceCount"] == 1 and result["excludedOutliers"] == 0
    assert result["percentiles"]["50"] == 45


def test_strict_date_and_model_validation():
    with pytest.raises(ValidationError):
        ResaleRequest(model="combined", start="2026-12-01", end="2026-12-03", observedThrough="2026-12-02")
