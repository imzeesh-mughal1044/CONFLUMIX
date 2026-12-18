from src.haven_matching import MatchingRequest, matching_analysis


def need(id="n", unit="items", **kw):
    return dict(id=id, category="c", categoryName="Furniture", unit=unit, requested=20, received=0, remaining=20, urgency="urgent", locality="local", requirements={"trove": {"estimatedUnitPrice": 6000}, "reuse": {"estimatedUnitPrice": 3500}}, **kw)


def opportunity(id="o", need="n", mode="trove", item="item", quantity=8, **kw):
    return dict(id=id, needId=need, mode=mode, eligibility="eligible", decision="undecided", score=.8, availableQuantity=quantity,
                evidence={"itemId": item, "listingId": id, "result": {"specifications": [{"state": "pass"}]}}, **kw)


def test_empty_retains_all_chart_series():
    a = matching_analysis(MatchingRequest())
    assert a["state"] == "zero_activity"
    assert len(a["scoreDistribution"]) == 5
    assert len(a["attributeCoverage"]) == 3
    assert len(a["marketplaces"]) == 2
    assert a["conversion"] is None


def test_partial_and_cross_mode_deduplication():
    a = matching_analysis(MatchingRequest(needs=[need()], items=[opportunity(), opportunity("o2", mode="reuse", item="item2", quantity=7)]))
    assert a["groups"][0]["potentialStock"] == 15
    assert a["groups"][0]["potentialCoverageRatio"] == .75
    assert a["groups"][0]["donationSupply"] == 0
    assert a["groups"][0]["gap"] == -20


def test_same_underlying_inventory_not_summed_across_needs_or_modes():
    a = matching_analysis(MatchingRequest(needs=[need(), need("n2")], items=[opportunity(), opportunity("o2", need="n2", mode="reuse", quantity=8)]))
    assert a["groups"][0]["potentialStock"] == 8
    assert a["groups"][0]["demand"] == 40


def test_declined_or_unconfirmed_not_potential_stock():
    declined = opportunity(); declined["decision"] = "declined"
    unconfirmed = opportunity("o2"); unconfirmed["eligibility"] = "unconfirmed"
    a = matching_analysis(MatchingRequest(needs=[need()], items=[declined, unconfirmed]))
    assert a["groups"][0]["potentialStock"] == 0
    assert a["unmatchedNeeds"] == 1
    assert a["marketplaces"][0]["unconfirmed"] == 1


def test_funding_is_alternative_not_summed():
    n = need(); n.update(requested=7, remaining=7)
    a = matching_analysis(MatchingRequest(needs=[n]))
    assert [f["estimatedTotal"] for f in a["fundingScenarios"]] == [42000, 24500]
    assert "fundingTotal" not in a


def test_units_stay_separate_and_zero_denominator_null():
    n = need("done"); n.update(received=20, remaining=0)
    a = matching_analysis(MatchingRequest(needs=[n, need("kg", "kg")]))
    assert len(a["groups"]) == 2
    assert next(g for g in a["groups"] if g["unit"] == "items")["coverageRatio"] is None


def test_donation_supply_is_deduplicated_and_unit_compatible():
    r = dict(id="r", category="c", unit="items", available=4)
    a = matching_analysis(MatchingRequest(needs=[need()], resources=[r, r, dict(id="kg", category="c", unit="kg", available=100)]))
    assert a["groups"][0]["donationSupply"] == 4
    assert a["groups"][0]["coverageRatio"] == .2


def test_invalid_quantities_are_not_zero():
    n = need(); n["received"] = 5
    a = matching_analysis(MatchingRequest(needs=[n]))
    assert not a["groups"]
    assert a["quality"]["invalidQuantities"] == 1
    assert a["activeNeeds"] == 1


def test_duration_not_invented_and_native_match_counts():
    a = matching_analysis(MatchingRequest(needs=[need()], nativeMatches=[{"needId": "n", "eligibility": "eligible"}]))
    assert a["unmatchedNeeds"] == 0
    assert "completionRate" not in a


def test_heatmaps_and_deduplication():
    a = matching_analysis(MatchingRequest(needs=[need(), need()], items=[opportunity(), opportunity()]))
    assert a["quality"]["duplicateNeeds"] == 1
    assert a["quality"]["duplicateOpportunities"] == 1
    assert a["urgencyCategory"] == [{"row": "urgent", "column": "Furniture", "value": 1}]
    assert a["localityCategory"] == []


def test_locality_supply_gap_uses_ids_and_compatible_units():
    n = need(); n["localityId"] = "loc-id"
    a = matching_analysis(MatchingRequest(needs=[n], resources=[dict(id="r", category="c", unit="items", available=5, localityId="loc-id"), dict(id="other", category="c", unit="kg", available=100, localityId="loc-id")]))
    assert a["localityGaps"] == [{"locality": "local", "category": "Furniture", "unit": "items", "supply": 5, "demand": 20., "gap": -15.}]
    assert a["localityCategory"] == [{"row": "local", "column": "Furniture", "value": 1}]
