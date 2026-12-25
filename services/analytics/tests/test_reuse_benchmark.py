from src.reuse_benchmark import BenchmarkObservation, BenchmarkRequest, HistoricalObservation, analyze_reuse_benchmark


def observations(values):
    return [BenchmarkObservation(price=value) for value in values]


def test_insufficient_and_invalid_prices():
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=100, observations=observations([0, 10, 20, None])))
    assert result["status"] == "insufficient" and result["count"] == 2


def test_median_range_and_position():
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=35, observations=observations([10, 20, 30, 40, 50])))
    assert result["status"] == "available"
    assert (result["q1"], result["median"], result["q3"]) == (20, 30, 40)
    assert result["position"] == "within" and result["askingDifferenceFromMedian"] == 5
    assert result["mean"] == 30 and result["iqr"] == 20
    assert result["standardDeviation"] == 14.14
    assert sum(item["count"] for item in result["histogram"]) == 5


def test_valid_extreme_price_is_retained():
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=30, observations=observations([10, 20, 30, 40, 50, 10000])))
    assert result["status"] == "available" and result["excludedOutliers"] == 0
    assert result["max"] == 10000 and result["count"] == 6
    assert result["unusualPriceCount"] == 0  # Flagging minimum eight, no deletion.


def test_completed_source_suppresses_small_distribution_cells():
    items = [BenchmarkObservation(price=100 + index, condition="good" if index < 5 else "fair",
                                  locality="Lahore" if index < 5 else "Karachi") for index in range(10)]
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=104, source="completed", observations=items))
    assert result["status"] == "available"
    assert result["histogram"] == [] and result["conditionGroups"] == [] and result["locationGroups"] == []


def test_asking_source_groups_use_genuine_observation_counts():
    items = [BenchmarkObservation(price=100 + index * 10, condition="good" if index < 5 else "fair",
                                  locality="Lahore" if index < 5 else "Karachi") for index in range(10)]
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=130, observations=items))
    assert result["status"] == "available"
    assert {group["label"]: group["count"] for group in result["conditionGroups"]} == {"good": 5, "fair": 5}
    assert {group["label"]: group["median"] for group in result["locationGroups"]} == {"Lahore": 120, "Karachi": 170}


def test_specification_condition_cells_require_real_groups():
    items = [BenchmarkObservation(price=100 + index * 5,
                                  condition="good" if index % 10 < 5 else "fair",
                                  attributes={"RAM": "8 GB" if index < 10 else "16 GB"})
             for index in range(20)]
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=120, observations=items))
    assert result["status"] == "available"
    assert result["specificationHeatmap"]["attribute"] == "ram"
    assert len(result["specificationHeatmap"]["cells"]) == 4
    assert all(cell["count"] == 5 for cell in result["specificationHeatmap"]["cells"])


def test_single_and_identical_prices_remain_finite():
    single = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=100, observations=observations([100])))
    same = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=110, observations=observations([100] * 5)))
    assert single["status"] == "insufficient" and single["count"] == 1
    assert same["status"] == "available" and same["iqr"] == 0
    assert same["standardDeviation"] == 0 and same["askingPercentageDifferenceFromMedian"] == 10


def test_historical_trend_uses_recorded_monthly_prices_per_listing():
    history = [HistoricalObservation(listingId=str(index), price=100 + index * 10 + month * 20,
                                     date=f"2026-0{month + 1}-10")
               for month in (1, 2) for index in range(5)]
    history.append(HistoricalObservation(listingId="0", price=999, date="2026-02-01"))
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=150,
        observations=observations([100, 110, 120, 130, 140]), historyObservations=history))
    assert result["status"] == "available"
    assert [(point["month"], point["count"], point["median"]) for point in result["historicalTrend"]] == [
        ("2026-02", 5, 140), ("2026-03", 5, 160)]


def test_completed_pairs_are_aggregated_only_above_privacy_floor():
    direct = [BenchmarkObservation(price=90, originalAskingPrice=100, negotiated=False) for _ in range(10)]
    result = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=95, source="completed", observations=direct))
    assert result["status"] == "available"
    assert result["pairedComparison"] == [{"kind": "direct", "count": 10,
        "medianOriginalAsking": 100, "medianCompletedPrice": 90,
        "medianDifference": 10, "medianPercentageDifference": 10}]
    assert result["pairedCorrelation"] is None
    mixed = [BenchmarkObservation(price=90, originalAskingPrice=100, negotiated=index % 2 == 0)
             for index in range(10)]
    suppressed = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=95, source="completed", observations=mixed))
    assert suppressed["pairedComparison"] == []
