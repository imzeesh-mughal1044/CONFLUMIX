from datetime import datetime, timezone
from src.public_mode_insights import PublicInsightsRequest, public_insights
import pytest
from pydantic import ValidationError

AS_OF = datetime(2026, 12, 20, 12, tzinfo=timezone.utc)


def calculate(mode="reuse", records=None, **filters):
    return public_insights(PublicInsightsRequest(mode=mode, records=records or [], filters=filters, asOf=AS_OF))


def listing(id, price, **extra):
    return dict(id=id, kind="reuse", category="custom-category", categoryName="Custom category", locality="Karachi", createdAt="2026-12-18T10:00:00Z", status="active", availability="available", condition="good", classification="pre_owned", price=price, **extra)


def test_empty_is_structured_and_not_estimated():
    for mode in ["reuse", "donations"]:
        result = calculate(mode)
        assert result["state"] == "empty"
        assert result["facets"]["categories"] == []
    assert calculate()["metrics"]["medianPrice"] is None
    assert calculate("donations")["metrics"]["unmatched"] is None


def test_even_median_and_category_median_are_actual_midpoint():
    result = calculate(records=[listing("a", 10), listing("b", 30)])
    assert result["metrics"]["medianPrice"] == 20
    assert result["charts"]["categoryPrices"] == [{"label": "Custom category", "value": 20}]
    assert result["facets"]["categories"][0]["id"] == "custom-category"


def test_duplicate_and_invalid_dates_do_not_inflate_metrics():
    a = listing("a", 10)
    result = calculate(records=[a, a, {**listing("bad", 20), "createdAt": "invalid"}, {**listing("future", 30), "createdAt": "2027-01-01T00:00:00Z"}])
    assert result["metrics"]["published"] == 1
    assert result["quality"] == {"duplicates": 1, "invalidDates": 2}


def test_custom_dates_are_inclusive_pakistan_days():
    rows = [{**listing("before", 5), "createdAt": "2026-12-17T18:59:59Z"}, {**listing("inside", 10), "createdAt": "2026-12-17T19:00:00Z"}, {**listing("after", 20), "createdAt": "2026-12-18T19:00:00Z"}]
    result = calculate(records=rows, range="custom", start="2026-12-18", end="2026-12-18")
    assert result["metrics"]["published"] == 1
    assert result["metrics"]["medianPrice"] == 10


def test_real_filters_and_unavailable_prices():
    rows = [listing("a", 10), {**listing("b", 30), "condition": "fair"}]
    assert calculate(records=rows, condition="fair", minPrice="20")["metrics"]["published"] == 1
    assert calculate(records=rows, status="sold")["state"] == "empty"
    assert calculate(records=[listing("a", float("nan"))])["metrics"]["medianPrice"] is None


def test_haven_roles_statuses_and_priority_remain_distinct():
    base = dict(category="actual-id", categoryName="Education", locality="Lahore", createdAt="2026-12-18T10:00:00Z")
    rows = [{**base, "id": "same-id", "kind": "resource", "availability": "limited", "urgency": "none", "status": "active"}, {**base, "id": "same-id", "kind": "need", "status": "published", "urgency": "urgent"}]
    result = calculate("donations", rows)
    assert result["metrics"] == dict(resourceRecords=1, needRecords=1, unmatched=None, limited=1)
    assert calculate("donations", rows, recordType="needs")["metrics"]["resourceRecords"] == 0
    assert calculate("donations", rows, urgency="priority")["metrics"]["needRecords"] == 1
    assert calculate("donations", rows, urgency="none")["metrics"]["needRecords"] == 0


@pytest.mark.parametrize("filters", [{"range": "invalid"}, {"range": "custom", "start": "bad", "end": "2026-12-20"}, {"minPrice": "nan"}, {"minPrice": "20", "maxPrice": "10"}])
def test_invalid_filters_are_validation_errors(filters):
    with pytest.raises(ValidationError):
        calculate(**filters)
