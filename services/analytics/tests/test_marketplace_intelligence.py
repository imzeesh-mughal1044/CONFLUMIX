import json
import math
import pytest
from datetime import datetime, timezone
from pydantic import ValidationError
from src.intelligence_statistics import (describe, ratio, period_change, correlation, temporal,
    funnel, segment, frequencies, crosstab, histogram, clean_records)
from src.marketplace_intelligence import IntelligenceRequest, analyze_intelligence, generate_insights
from src.geography import regional_distribution


def test_summary_missing_invalid_and_population_statistics():
    result = describe([1, 2, 2, 3, None, "invalid", float("inf"), True])
    assert result["count"] == 4 and result["excluded"] == 4
    assert result["mean"] == 2 and result["median"] == 2
    assert result["modes"] == [2] and result["variance"] == .5
    assert result["quartiles"] == [1.75, 2, 2.25]
    assert describe([])["mean"] is None
    assert describe([7])["variance"] == 0
    assert describe([1, 1, 2, 2])["modes"] == [1, 2]
    assert describe([3] * 10)["iqr"] == 0
    assert describe([1] * 9 + [100])["unusual"]["values"] == [100]
    json.dumps(describe([1e308, -1e308]), allow_nan=False)


@pytest.mark.parametrize("a,b,status,value", [(0,0,"not_applicable",None),(1,0,"not_applicable",None),(2,4,"available",50),(-1,2,"invalid_source",None),(float("inf"),3,"invalid_source",None)])
def test_ratios(a,b,status,value):
    assert ratio(a,b) == {"status": status, "value": value}


def test_growth_and_incompatible_cohorts():
    assert period_change(3,0)["percentage"] is None
    assert period_change(3,0)["label"] == "New activity recorded"
    assert period_change(2,4)["percentage"] == -50
    assert ratio(10,2,subset=True)["status"] == "invalid_source"
    assert funnel([{"label":"Views","count":3},{"label":"Actions","count":4}],linked=True,cohort="a",unit="visitors")["status"] == "invalid_source"
    assert funnel([{"label":"Views","count":3},{"label":"Actions","count":4}],linked=False,cohort=None,unit="actions")["kind"] == "activity_comparison"
    valid = funnel([{"label":"Views","count":4},{"label":"Actions","count":2}],linked=True,cohort="a",unit="visitors")
    assert valid["overall"]["value"] == 50 and valid["stages"][1]["dropoff"] == 2


def test_correlation_distributions_and_segmentation():
    assert correlation([(1,2)] * 10)["status"] == "not_applicable"
    assert correlation([(1,2)])["status"] == "insufficient_data"
    assert math.isclose(correlation([(i,2*i) for i in range(10)])["value"],1)
    assert frequencies(["a","a","b"])["groups"][-1]["cumulativePercentage"] == 100
    assert histogram([1,2,3,None],bins=2)["bins"][1]["count"] == 2
    assert crosstab([{"a":"x","b":"y"}]*3,"a","b") == [{"left":"x","right":"y","count":3}]
    assert segment(29,2)["status"] == "insufficient_data"
    assert "High exposure" in segment(100,1)["label"]


def test_timezone_missing_rolling_windows_and_empty_coverage():
    rows = [{"occurredAt":"2026-12-23T19:15:00Z"}]
    result = temporal(rows,"2026-12-23T19:00:00Z","2026-12-26T19:00:00Z",rolling=2)
    assert [p["count"] for p in result["points"]] == [1,0,0]
    assert result["points"][0]["label"] == "2026-12-24"
    assert result["points"][0]["rollingAverage"] is None
    assert result["points"][1]["rollingAverage"] == .5
    assert next(c for c in result["heatmap"] if c["day"]==3 and c["hour"]==0)["count"] == 1
    assert temporal([],"2026-12-23T19:00:00Z","2026-12-24T19:00:00Z")["points"][0]["count"] == 0
    with pytest.raises(ValueError): temporal([],"2026-01-01","2026-01-02")


def payload(events=(), **overrides):
    return IntelligenceRequest(marketplace="trove", entityType="product", entityId="owned-listing",
        start="2026-12-24T00:00:00+05:00",end="2026-12-25T00:00:00+05:00",
        observedThrough=overrides.pop("observedThrough","2026-12-25T00:00:00+05:00"),
        collectionStartedAt=overrides.pop("collectionStartedAt","2026-12-01T00:00:00+05:00"),events=events,**overrides)


def event(id,type,visitor="test-browser-identity-secret",**values):
    return {"id":id,"type":type,"visitor":visitor,"source":"search","occurredAt":"2026-12-24T10:00:00Z",**values}


def test_ctr_requires_same_visitor_source_period_and_attribution():
    events=[event("i","impression"),event("c","listing_click",impressionId="i"),
        event("duplicate-click","listing_click",impressionId="i"),event("other-browser","listing_click",visitor="other",impressionId="i"),
        event("direct","detail_view",visitor="direct",source="direct"),event("v","detail_view"),event("v","detail_view")]
    result=analyze_intelligence(payload(events))
    assert result["ctr"]["value"] == 100 and result["associatedClicks"] == 1
    assert result["totals"]["detail_view"] == 2
    assert result["uniqueIdentifiableViewers"] == 2
    assert result["quality"]["excluded"] == 1
    assert "test-browser-identity-secret" not in json.dumps(result)
    json.dumps(result,allow_nan=False)
    wrong=analyze_intelligence(payload([event("i","impression"),event("c","listing_click",impressionId="i",source="related")]))
    assert wrong["ctr"]["value"] == 0


def test_empty_incomplete_and_no_historical_backfill():
    result=analyze_intelligence(payload())
    assert result["status"] == "zero_activity" and result["ctr"]["value"] is None
    incomplete=analyze_intelligence(payload(observedThrough="2026-12-24T10:00:00+05:00",collectionStartedAt="2026-12-24T09:00:00+05:00"))
    assert incomplete["period"]["incomplete"] is True
    assert incomplete["period"]["comparisonAvailable"] is False
    assert incomplete["comparison"]["impression"]["percentage"] is None
    assert len(incomplete["timeSeries"]["points"]) == 1


def test_insight_minimums_and_determinism():
    scope={"marketplace":"trove","entityType":"product","entityId":"a"}
    assert generate_insights(scope,{}, {"impression":29},{},True)[0]["category"] == "insufficient_data"
    assert generate_insights(scope,{}, {"impression":60},{"impression":30},True)[0]["ruleId"] == "exposure-change-20-v1"
    assert generate_insights(scope,{}, {"impression":60},{"impression":30},False) == []


def test_cleaning_and_private_regional_suppression():
    result=clean_records([{"id":"1","occurredAt":"bad","status":"active"},{"id":"2","occurredAt":"2026-12-24T00:00Z","price":None,"categoryId":"invalid","unit":"kg","status":"active"}],numeric=("price",),categories={"real"},units={"kg"},eligible_statuses={"active"})
    assert result["quality"]["invalid_timestamp"] == 1
    assert result["records"][0]["price"] is None and result["records"][0]["categoryId"] is None
    regions=regional_distribution([{"locationId":"a","level":"city","label":"City"}]*5+[{"locationId":"b","level":"city","label":"Private cell"}],location_kind="listing")
    assert regions["suppressionApplied"] and len(regions["regions"]) == 1
    assert "Private cell" not in json.dumps(regions)
    assert regional_distribution([{"locationId":"a","level":"city","subjectId":"one-browser"}]*10,location_kind="audience")["regions"] == []
    with pytest.raises(ValueError): regional_distribution([],location_kind="listing",minimum=1)


def test_strict_internal_contract():
    with pytest.raises(ValidationError):
        IntelligenceRequest(marketplace="relay",entityType="product",entityId="x",start="2026-12-24",end="2026-12-25",observedThrough=datetime.now(timezone.utc),collectionStartedAt=datetime.now(timezone.utc))
    from fastapi.testclient import TestClient
    from src.main import app
    response=TestClient(app).post("/v1/shared/engagement-analysis",json=payload().model_dump(mode="json"))
    assert response.status_code == 200
