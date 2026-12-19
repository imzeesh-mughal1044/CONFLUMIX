from src.haven_impact import ImpactRequest, impact_analysis
import pytest
from pydantic import ValidationError

NOW = "2026-12-19T12:00:00Z"


def analyze(rows, filters=None):
    return impact_analysis(ImpactRequest(observations=rows, filters=filters or {}, workspace="organization", asOf=NOW))


def need(**kw):
    return dict(kind="need", id="n", needId="n", categoryId="cat", category="Computers", unit="items", requested=20, allocated=12, received=8, published=True, state="published", at=NOW, **kw)


def test_partial_progress_without_double_counting():
    result = analyze([need()])
    n = result["needProgress"][0]
    assert n["fulfillmentPercentage"] == 40
    assert n["outstandingAllocated"] == 4
    assert n["remainingUnallocated"] == 8
    g = result["quantities"][0]
    assert g["allocationCoverage"] == 60
    assert g["allocationCompletion"] == pytest.approx(200/3)
    assert result["kpis"]["partialNeeds"] == 1


def test_different_units_and_categories_never_added():
    other = need()
    other.update(id="other", needId="other", categoryId="food", category="Food", unit="kg", requested=5, allocated=0, received=0)
    r = analyze([need(), other])
    assert len(r["quantities"]) == 2
    assert r["quantities"][0]["unit"] == "items"
    assert r["quantities"][1]["allocationCompletion"] is None


def test_empty_keeps_chart_contract_and_zero_denominator_null():
    r = analyze([])
    assert r["state"] == "empty"
    assert r["kpis"]["confirmedFinancialMinor"] == 0
    assert r["matching"]["percentage"] is None
    assert r["receiptDurationHours"]["mean"] is None
    assert r["charts"]["financialConfirmed"] == []


def test_duplicate_identity_and_grains():
    r = analyze([need(), need(), dict(kind="contribution", id="n", needId="n", state="pending", source="haven", mechanism="physical_donation", at=NOW)])
    assert r["quality"]["duplicatesRemoved"] == 1
    assert r["kpis"]["pendingOffers"] == 1
    assert len(r["needProgress"]) == 1


def test_sponsored_payments_not_counted_as_financial_support_or_receipt():
    rows = [dict(kind="financial", id="money", state="sandbox_confirmed", amountMinor=1234, confirmedAt=NOW, at=NOW, source="forge", mechanism="forge_solver", role="forge_solver"),
            dict(kind="sponsorship", id="purchase", state="sandbox_confirmed", amountMinor=99999, at=NOW, mechanism="sponsored_purchase")]
    r = analyze(rows)
    assert r["kpis"]["confirmedFinancialMinor"] == 1234
    assert r["kpis"]["sponsoredPurchases"] == 1
    assert r["kpis"]["completedHandovers"] == 0
    assert r["charts"]["financialConfirmed"][0]["value"] == 12.34


def test_stale_matching_is_unavailable_and_conversion_is_distinct():
    o = dict(kind="opportunity", id="match", needId="n", state="eligible", evaluatedAt=NOW, at=NOW)
    c = dict(kind="contribution", id="c", needId="n", state="approved", approved=1, requested=2, opportunityId="match", at=NOW)
    r = analyze([o, c, {**c, "id": "c2"}])
    assert r["matching"] == dict(fresh=True, eligible=1, converted=1, percentage=100)
    assert analyze([{**o, "evaluatedAt": "2026-12-18T12:00:00Z"}, c])["matching"]["percentage"] is None


def test_receipt_duration_statistics_and_invalid_sequences():
    def receipt(i, hour):
        return dict(kind="receipt", id=str(i), at=f"2026-12-19T{hour:02}:00:00Z", startAt="2026-12-19T00:00:00Z")
    r = analyze([receipt(1, 2), receipt(2, 4), receipt(3, 6), {**receipt(4, 1), "startAt": NOW}])
    s = r["receiptDurationHours"]
    assert (s["mean"], s["median"], s["standardDeviation"], s["q1"], s["q3"]) == (4, 4, 2, 3, 5)
    assert r["quality"]["invalidDurations"] == 1
    assert analyze([receipt(1, 2)])["receiptDurationHours"]["standardDeviation"] is None


def test_date_and_category_cohort_filters():
    old = need()
    old.update(id="old", at="2026-12-18T23:59:59Z")
    assert len(analyze([need(), old], {"from": "2026-12-19", "to": "2026-12-19"})["needProgress"]) == 1
    assert analyze([need()], {"category": "other"})["state"] == "empty"
    assert analyze([need()], {"category": "cat"})["kpis"]["partialNeeds"] == 1


def test_invalid_quantity_never_produces_fulfillment_ratio():
    row = need()
    row["received"] = 21
    r = analyze([row])
    assert r["quantities"] == []
    assert r["quality"]["invalidQuantities"] == 1


def test_reversed_or_invalid_date_filter_rejected():
    with pytest.raises(ValidationError):
        analyze([], {"from": "2026-12-20", "to": "2026-12-19"})
    with pytest.raises(ValidationError):
        analyze([], {"from": "bad"})


def test_short_duration_histogram_keeps_distinct_bounds():
    rows = [dict(kind="receipt", id=str(i), needId="n", categoryId="cat", unit="items", quantity=1,
                 startAt="2026-12-19T11:57:30Z", at=f"2026-12-19T12:00:0{i}Z") for i in range(2)]
    result = analyze(rows)
    label = result["charts"]["receiptDuration"][0]["label"]
    lower, upper = label.split("-")
    assert float(lower) < float(upper)
    assert sum(r["value"] for r in result["charts"]["receiptDuration"]) == 2
