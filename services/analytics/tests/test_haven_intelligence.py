"""Isolated fixtures: never submitted to marketplace persistence."""
import json
import copy
import pytest
from pydantic import ValidationError
from src.haven_intelligence import HavenIntelligenceRequest, analyze_haven_intelligence, minor


def entity(i=1, **changes):
    return dict(id=f"need-{i}",title=f"ISOLATED need {i}",categoryId="books",category="Books",unit="items",status="published",publishedAt="2026-12-01T00:00:00Z",createdAt="2026-12-01T00:00:00Z",requested=10,received=2,allocated=5,priority="standard",locationId="city-1",location="Isolated city") | changes


def payload(**changes):
    return dict(role="organization",start="2026-12-01T19:00:00Z",end="2026-12-31T19:00:00Z",observedThrough="2026-12-25T10:00:00Z",collectionStartedAt="2026-12-24T17:30:00Z",matchingEvaluatedAt="2026-12-25T09:59:30Z",entities=[],events=[]) | changes


def run(**changes):
    return analyze_haven_intelligence(HavenIntelligenceRequest(**payload(**changes)))


def match(i=1, **changes):
    return dict(id=f"match-{i}",entityId="need-1",pool="pool-1",quantity=3,unit="items",needUnit="items",eligible=True,evaluatedAt="2026-12-25T09:59:30Z") | changes


def event(i=1, **changes):
    return dict(id=f"event-{i}",entityId="need-1",type="detail_view",occurredAt="2026-12-25T05:00:00Z",visitor="PRIVATE-VISITOR",source="direct",impressionId=None) | changes


def test_empty_has_real_zero_and_unavailable_denominators():
    r=run()
    assert r["scope"]["selected"] == 0
    assert r["audience"]["totals"]["detail_view"] == 0
    assert r["audience"]["ctr"]["value"] is None
    assert r["durations"]["unresolvedAge"]["statistics"]["median"] is None
    assert r["matching"]["scores"]["statistics"]["count"] == 0


def test_partial_flow_conserves_requested_and_does_not_subtract_receipts_twice():
    r=run(entities=[entity()],matches=[match()])
    e=r["entities"][0]
    assert e["outstanding"] == 8
    assert e["availabilityGap"] == 5
    assert e["coverage"]["value"] == 37.5
    assert e["fulfillment"]["value"] == 20
    assert sum(row["count"] for row in e["flow"]) == 10
    assert [row["count"] for row in e["flow"]] == [2,3,5]


def test_same_pool_is_deduplicated_within_need_and_never_summed_across_needs():
    r=run(entities=[entity(),entity(2)],matches=[match(),match(2),match(3,entityId="need-2")])
    assert [e["nativeAvailable"] for e in r["entities"]] == [3,3]
    assert r["matching"]["nativePools"] == 1
    assert "availabilityGap" not in r["quantities"][0]


@pytest.mark.parametrize("changes",[{"unit":"kg"},{"eligible":False},{"quantity":-1},{"quantity":float("nan")},{"evaluatedAt":"2026-12-24T09:00:00Z"}])
def test_invalid_incompatible_or_stale_supply_never_becomes_available(changes):
    r=run(entities=[entity()],matches=[match(**changes)])
    assert r["entities"][0]["nativeAvailable"] in (0,None)


def test_missing_matching_evaluation_is_unavailable_even_without_rows():
    r=run(entities=[entity()],matchingEvaluatedAt=None)
    assert r["matching"]["fresh"] is False
    assert r["entities"][0]["nativeAvailable"] is None
    assert r["matching"]["needsWithoutObservedMatches"] is None


def test_category_unit_identity_is_preserved():
    r=run(entities=[entity(),entity(2,categoryId="laptops",category="Laptops"),entity(3,unit="kg")])
    assert len(r["quantities"]) == 3
    assert all(g["requested"]==10 for g in r["quantities"])


@pytest.mark.parametrize("changes",[{"requested":0},{"requested":None},{"received":-1},{"received":11},{"allocated":11},{"allocated":1},{"unit":""},{"categoryId":None},{"requested":float("inf")}])
def test_invalid_quantities_are_not_imputed(changes):
    r=run(entities=[entity(**changes)])
    assert r["quality"]["invalidQuantities"] == 1
    assert r["entities"][0]["requested"] is None
    assert r["quantities"] == []


def test_event_dedup_privacy_and_independent_ratio():
    r=run(entities=[entity()],events=[event(),event()],observations=[dict(id="claim-1",kind="contribution",needId="need-1",state="pending",mechanism="physical_donation",at="2026-12-25T05:00:00Z",contributor="PRIVATE-CONTRIBUTOR")])
    assert r["audience"]["totals"]["detail_view"] == 1
    assert r["contributionViewRatio"]["value"] == 100
    assert r["attribution"]["status"] == "unavailable" and r["attribution"]["value"] is None
    assert "PRIVATE-VISITOR" not in json.dumps(r)
    assert "PRIVATE-CONTRIBUTOR" not in json.dumps(r)
    assert r["saveMetrics"]["status"] == "unavailable"


def test_linked_ctr_and_direct_view_remain_separate():
    r=run(entities=[entity()],events=[event(1,type="impression",source="search"),event(2,type="listing_click",source="search",impressionId="event-1"),event(3)])
    assert r["audience"]["ctr"]["value"] == 100
    assert r["audience"]["totals"]["detail_view"] == 1
    assert r["sources"]["detail_view"][0]["label"] == "direct"


def test_snapshot_not_filtered_by_event_period():
    r=run(entities=[entity()],start="2026-12-24T19:00:00Z")
    assert r["scope"]["selected"] == 1
    assert r["scope"]["publishedInPeriod"] == 0
    assert r["quantities"][0]["received"] == 2


@pytest.mark.parametrize("value,expected",[(None,None),(True,None),(-1,None),("2.1",None),("NaN",None),("Infinity",None),("100.0",100),(0,0),(10001,10001)])
def test_money_minor_units_are_exact(value,expected):
    assert minor(value) == expected


def test_money_pending_confirmed_sponsored_and_physical_are_separate():
    base=dict(needId="need-1",at="2026-12-25T05:00:00Z",confirmedAt="2026-12-25T06:00:00Z",amountMinor=10001,mechanism="direct_money")
    obs=[base|dict(id="f1",kind="financial",state="pending"),base|dict(id="f2",kind="financial",state="sandbox_confirmed"),base|dict(id="s1",kind="sponsorship",state="sandbox_confirmed",mechanism="sponsored_purchase")]
    r=run(entities=[entity()],observations=obs+obs)
    assert r["contributions"]["confirmedFinancialMinor"] == 10001
    assert r["contributions"]["confirmedSponsorshipMinor"] == 10001
    assert r["contributions"]["receipts"] == 0
    assert r["quality"]["duplicateObservations"] == 3


def test_duration_validates_chronology_and_reports_actual_start_semantics():
    base=dict(kind="receipt",needId="need-1",at="2026-12-25T05:00:00Z",startAt="2026-12-24T05:00:00Z")
    r=run(entities=[entity()],observations=[base|dict(id="r1"),base|dict(id="r2",startAt="2026-12-26T05:00:00Z")])
    stats=r["durations"]["allocationToReceipt"]["statistics"]
    assert stats["count"] == 1 and stats["median"] == 1
    assert r["durations"]["fullFulfillment"]["status"] == "unavailable"


def test_filters_scope_every_engagement_and_quantity_record():
    r=run(entities=[entity(),entity(2)],events=[event(),event(2,entityId="need-2")],filters={"entityId":"need-2"})
    assert len(r["entities"]) == 1 and r["entities"][0]["id"]=="need-2"
    assert r["audience"]["totals"]["detail_view"] == 1
    assert r["quantities"][0]["requested"] == 10


def test_geographic_cells_suppressed_until_five():
    assert run(entities=[entity(i) for i in range(4)])["geography"]["regions"] == []
    assert run(entities=[entity(i) for i in range(5)])["geography"]["regions"][0]["count"] == 5


def test_source_not_mutated():
    source=payload(entities=[entity()],events=[event()]);before=copy.deepcopy(source)
    analyze_haven_intelligence(HavenIntelligenceRequest(**source))
    assert source == before


@pytest.mark.parametrize("change",[{"role":"stranger"},{"start":"2026-12-01T00:00:00"},{"end":"2026-11-01T00:00:00Z"},{"role":"resource","matches":[match()]},{"unknown":True}])
def test_contract_rejects_invalid_inputs(change):
    with pytest.raises(ValidationError):
        HavenIntelligenceRequest(**payload(**change))


def test_resource_report_has_own_engagement_without_organization_quantities():
    r=run(role="resource",entities=[entity(requested=None,received=None,allocated=None,available=3)],events=[event()])
    assert r["audience"]["totals"]["detail_view"] == 1
    assert r["quantities"] == []
    assert r["entities"][0]["available"] == 3


def test_eligibility_excludes_draft_closed_and_unpublished_aggregate_quantities():
    r=run(entities=[entity(),entity(2,status="draft",publishedAt=None),entity(3,status="closed"),entity(4,publishedAt=None)])
    assert r["scope"]["selected"] == 4
    assert r["quantities"][0]["requested"] == 10


def test_full_receipt_has_zero_outstanding_without_invented_coverage():
    e=run(entities=[entity(received=10,allocated=10,status="fulfilled")])["entities"][0]
    assert e["outstanding"] == 0 and e["fulfillment"]["value"] == 100
    assert e["coverage"]["value"] is None


def test_age_statistics_and_insight_use_actual_current_age_not_completion():
    entities=[entity(i,publishedAt=f"2026-12-{day:02}T10:00:00Z") for i,day in enumerate([5,10,15,20,25])]
    r=run(entities=entities)
    stats=r["durations"]["unresolvedAge"]["statistics"]
    assert stats["median"] == 10 and stats["mean"] == 10
    assert stats["quartiles"] == [5,10,15] and stats["iqr"] == 10
    assert any(i["ruleId"]=="haven-age-median-v1" for i in r["insights"])
    assert r["durations"]["allocationToReceipt"]["statistics"]["count"] == 0


def test_priority_category_cross_tab_is_need_count_not_quantity():
    r=run(entities=[entity(requested=100),entity(2,priority="urgent"),entity(3,priority="urgent")])
    assert sum(sum(row) for row in r["categoryPriority"]["values"]) == 3
    assert r["quantities"][0]["requested"] == 120


def test_local_midnight_half_open_boundary():
    r=run(start="2026-12-24T19:00:00Z",end="2026-12-25T19:00:00Z",observedThrough="2026-12-26T10:00:00Z",entities=[entity()],
          events=[event(1,occurredAt="2026-12-24T18:59:59Z"),event(2,occurredAt="2026-12-24T19:00:00Z"),event(3,occurredAt="2026-12-25T19:00:00Z")])
    assert r["audience"]["totals"]["detail_view"] == 1


def test_foreign_need_records_excluded_from_every_private_population():
    r=run(entities=[entity()],events=[event(entityId="foreign")],observations=[dict(id="private",kind="financial",needId="foreign",state="sandbox_confirmed",amountMinor=100,confirmedAt="2026-12-25T05:00:00Z")])
    assert r["contributions"]["confirmedFinancialCount"] == 0
    assert r["audience"]["totals"]["detail_view"] == 0


def test_missing_global_matching_freshness_never_presents_a_score_distribution():
    r=run(entities=[entity()],matchingEvaluatedAt=None,commercial=[dict(id="opportunity",entityId="need-1",eligible=True,source="trove",score=.9,evaluatedAt="2026-12-25T09:59:30Z")])
    assert r["matching"]["scores"]["statistics"]["status"] == "unavailable"


def test_physical_mechanisms_keep_categories_units_sources_separate():
    base=dict(kind="contribution",needId="need-1",mechanism="physical_donation",state="approved",requested=5,approved=3,received=1,categoryId="books",unit="items",at="2026-12-25T05:00:00Z")
    r=run(entities=[entity()],observations=[base|dict(id="a",source="community"),base|dict(id="b",source="professional"),base|dict(id="c",source="haven",unit="kg")])
    assert len(r["contributions"]["physicalQuantities"]) == 3
    assert all(g["proposed"]==5 and g["accepted"]==3 and g["received"]==1 for g in r["contributions"]["physicalQuantities"])


def test_resource_mode_rejects_private_matching_sources():
    with pytest.raises(ValidationError):
        HavenIntelligenceRequest(**payload(role="resource",commercial=[dict(id="private")]))


def test_history_before_collection_does_not_invent_rolling_observations():
    r=run(entities=[entity()],end="2026-12-20T19:00:00Z")
    assert r["audience"]["period"]["comparisonAvailable"] is False
    assert all(point.get("rollingAverage") is None for point in r["trends"]["detail_view"]["points"])


def test_fully_received_need_share_is_distinct_from_quantity_weighted_fulfillment():
    r=run(entities=[entity(requested=100,received=100,allocated=100,status="fulfilled"),entity(2,requested=10,received=0,allocated=0)])
    assert r["scope"]["fullyReceivedRate"]["value"] == 50
    assert r["quantities"][0]["fulfillment"]["value"] == pytest.approx(100/110*100)


def test_incomplete_or_closed_needs_do_not_enter_fully_received_denominator():
    r=run(entities=[entity(status="draft",publishedAt=None),entity(2,status="closed")])
    assert r["scope"]["eligibleNeeds"] == 0
    assert r["scope"]["fullyReceivedRate"]["value"] is None
