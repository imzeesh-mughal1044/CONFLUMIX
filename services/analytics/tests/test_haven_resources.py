from src.haven_resources import ResourceAnalysisRequest, resource_analysis


def test_empty_retains_chart_contract():
    result = resource_analysis(ResourceAnalysisRequest())
    assert result["state"] == "zero_observations"
    assert result["categories"] == []
    assert result["heatmapState"] == "insufficient_data"


def test_dedup_ties_units_and_unknown():
    rows = [dict(id="a", category="Books", locality=None, quantity=2, unit="books"), dict(id="a", category="Books", quantity=2, unit="books"), dict(id="b", category="Food", locality="Gulberg", quantity=3, unit="kg"), dict(id="bad", category="Food", quantity=-1, unit="kg")]
    result = resource_analysis(ResourceAnalysisRequest(resources=rows))
    assert result["total"] == 2
    assert result["mostFrequentCategories"] == ["Books", "Food"]
    assert [x["percentage"] for x in result["categories"]] == [50, 50]
    assert result["quality"] == dict(duplicateIds=1, invalidRows=1, unknownLocalities=1)
    assert len(result["quantities"]) == 2


def test_heatmap_explicit_threshold_and_case_normalization():
    rows = [dict(id="a", category="Books", locality="A", quantity=1, unit="items"), dict(id="b", category=" books ", locality="B", quantity=1, unit="items"), dict(id="c", category="Food", locality="B", quantity=1, unit="kg")]
    result = resource_analysis(ResourceAnalysisRequest(resources=rows))
    assert result["mostFrequentCategories"] == ["Books"]
    assert result["heatmapState"] == "available"
    assert sum(x["count"] for x in result["heatmap"]) == 3


def test_explicit_native_supply_deduplicated_without_inferred_mapping():
    from src.haven_matching import MatchingRequest, matching_analysis
    needs = [dict(id=i, category="haven-books", categoryName="Education", unit="items", requested=10, received=0, remaining=10, urgency="standard", locality="Central", localityId="l") for i in ["n1", "n2"]]
    resources = [dict(id="r", category="trove-laptops", unit="items", available=4, localityId="l")]
    matches = [dict(id=i, resourceId="r", needId=i, eligibility="eligible") for i in ["n1", "n2"]]
    result = matching_analysis(MatchingRequest(needs=needs, resources=resources, nativeMatches=matches))
    assert result["groups"][0]["donationSupply"] == 4
    assert result["localityGaps"][0]["supply"] == 4
    assert result["unmatchedNeeds"] == 0
    missing = matching_analysis(MatchingRequest(needs=needs, resources=resources))
    assert missing["groups"][0]["donationSupply"] == 0
