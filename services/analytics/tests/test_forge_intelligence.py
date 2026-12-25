"""Isolated numerical fixtures only. No HTTP, database or marketplace submissions."""
import copy
import json
from datetime import datetime, timezone
import numpy as np
import pytest
from pydantic import ValidationError
from src.forge_intelligence import ForgeIntelligenceRequest, analyze_forge_intelligence, comparable_key


def task(i=1, **changes):
    return dict(id=f"task-{i}", title=f"ISOLATED TEST task {i}", status="published", categoryId="cat", category="Test category",
        budget=1000, budgetType="fixed", currency="PKR", arrangement="remote", duration="One day", experience="beginner", scope={},
        publishedAt="2026-12-05T00:00:00Z", deadline="2027-01-05T00:00:00Z", isPublic=True, isOwner=False,
        skills=[{"key":"ref:a","label":"Skill A"}], proposals=[], assignedAt=None, completedAt=None, firstSubmission=None,
        **{}) | changes


def proposal(i=1, **changes):
    return dict(id=f"proposal-{i}",status="pending",at="2026-12-10T00:00:00Z",applicant=f"PRIVATE-APPLICANT-{i}",amount=1000) | changes


def event(i=1, **changes):
    return dict(id=f"event-{i}",task_id="task-1",type="detail_view",occurredAt="2026-12-25T05:00:00Z",visitor=f"PRIVATE-VISITOR-{i}",source="direct",impressionId=None) | changes


def payload(**changes):
    return dict(role="publisher",start="2026-12-01T19:00:00Z",end="2026-12-31T19:00:00Z",observedThrough="2026-12-25T10:00:00Z",collection=[{"startedAt":"2026-12-24T17:30:00Z"}],tasks=[],events=[]) | changes


def analyze(**changes):
    return analyze_forge_intelligence(ForgeIntelligenceRequest(**payload(**changes)))


def test_empty_is_distinct_from_unavailable():
    r=analyze()
    assert r["scope"]["publicationTasks"]==0 and r["audience"]["totals"]["detail_view"]==0
    assert r["saveMetrics"]["events"] is None and r["saveMetrics"]["current"] is None
    assert r["attributedProposalConversion"]["value"] is None
    assert r["matrix"]["status"]=="insufficient_data" and not r["budgets"]


@pytest.mark.parametrize("value",[None,True,"bad",float("nan"),float("inf"),-1,0])
def test_invalid_budgets_never_become_zero_or_distribution(value):
    r=analyze(tasks=[task(budget=value)])
    assert r["budgets"]==[]


def test_shared_distribution_quartiles_percentiles_sd():
    r=analyze(tasks=[task(i,budget=i*10) for i in range(1,9)])
    s=r["budgets"][0]["statistics"]
    assert s["count"]==8 and s["mean"]==45 and s["median"]==45
    assert s["quartiles"]==[27.5,45,62.5] and s["iqr"]==35
    assert s["percentiles"]["5"]==pytest.approx(13.5)
    assert s["standardDeviation"]==pytest.approx(np.std(np.arange(10,81,10)))
    assert sum(b["count"] for b in r["budgets"][0]["histogram"]["bins"])==8


def test_unusual_genuine_amount_retained():
    s=analyze(tasks=[task(i,budget=100+i) for i in range(8)]+[task(9,budget=99999)])["budgets"][0]["statistics"]
    assert s["count"]==9 and s["maximum"]==99999 and 99999 in s["unusual"]["values"]


def test_currency_basis_and_exact_cohorts_separate():
    r=analyze(tasks=[task(i) for i in range(1,8)]+[task(8,budgetType="hourly"),task(9,currency="USD")])
    assert len(r["budgets"])==3
    assert r["tasks"][0]["benchmark"]["statistics"]["count"]==6
    assert r["tasks"][0]["benchmark"]["status"]=="available"
    assert r["tasks"][7]["benchmark"]["status"]=="insufficient_data"


@pytest.mark.parametrize("field,value",[("categoryId","other"),("skills",[{"key":"ref:b","label":"Skill B"}]),("scope",{"pages":2}),("duration","Two days"),("experience","expert"),("arrangement","local"),("budgetType","hourly"),("currency","USD")])
def test_strict_cohort_dimensions(field,value):
    a=task();b=task(2,**{field:value})
    assert comparable_key(a)!=comparable_key(b)


def test_local_missing_location_has_no_comparable_key():
    assert comparable_key(task(arrangement="local")) is None
    assert comparable_key(task(skills=[])) is None
    assert comparable_key(task(duration=None)) is None


def test_skill_identity_dedup_cooccurrence_symmetric_and_diagonal():
    skills=[{"key":"ref:a","label":"Skill A"},{"key":"ref:a","label":"Duplicate label"},{"key":"custom:skill b","label":"Skill B"}]
    r=analyze(tasks=[task(i,skills=skills) for i in range(3)])
    assert [f["count"] for f in r["skills"]["frequencies"]]==[3,3]
    m=r["skills"]["cooccurrence"]
    assert m["status"]=="available" and m["values"]==[[3,3],[3,3]]
    assert r["skills"]["categories"]["values"]==[[3],[3]]


def test_comma_custom_label_not_inferred_as_multiple_skills():
    r=analyze(tasks=[task(skills=[{"key":"custom:research, analysis","label":"Research, Analysis"}])])
    assert len(r["skills"]["frequencies"])==1
    assert r["skills"]["cooccurrence"]["status"]=="insufficient_data"


def test_distinct_reference_keys_with_same_label_never_merge():
    skills=[{"key":"ref:first","label":"Same name"},{"key":"ref:second","label":"Same name"}]
    r=analyze(tasks=[task(i,skills=skills) for i in range(3)])
    assert len(r["skills"]["frequencies"])==2
    assert len(set(r["skills"]["categories"]["labels"]))==2
    assert r["skills"]["categories"]["values"]==[[3],[3]]
    assert r["skills"]["cooccurrence"]["values"]==[[3,3],[3,3]]


def test_duplicate_task_proposal_and_event_records_do_not_inflate():
    t=task(proposals=[proposal(),proposal()]);e=event()
    r=analyze(tasks=[t,copy.deepcopy(t)],events=[e,e])
    assert r["scope"]["publicationTasks"]==1 and r["proposals"]["submitted"]==1
    assert r["audience"]["totals"]["detail_view"]==1


def test_linked_ctr_vs_independent_proposal_view_ratio():
    impression=event(1,type="impression",source="search")
    click=event(2,type="listing_click",source="search",impressionId="event-1",visitor=impression["visitor"])
    r=analyze(tasks=[task(proposals=[proposal(i) for i in range(3)])],events=[impression,click,event(3)])
    assert r["audience"]["ctr"]["value"]==100
    assert r["proposalViewRatio"]["value"]==300
    assert r["attributedProposalConversion"]["value"] is None


def test_direct_views_do_not_create_impressions_or_clicks():
    r=analyze(tasks=[task()],events=[event()])
    assert r["audience"]["associatedClicks"]==0 and r["audience"]["ctr"]["value"] is None


def test_unique_identifiers_and_event_specific_sources():
    r=analyze(tasks=[task()],events=[event(),event(2,visitor="PRIVATE-VISITOR-1"),event(3,type="impression",source="search")])
    assert r["audience"]["uniqueIdentifiableViewers"]==1
    assert r["sources"]["detail_view"][0]["label"]=="direct" and r["sources"]["impression"][0]["label"]=="search"
    encoded=json.dumps(r)
    assert "PRIVATE-VISITOR" not in encoded and "PRIVATE-APPLICANT" not in encoded


def test_period_and_skill_filter_apply_before_analysis():
    r=analyze(role="solver",tasks=[task(1),task(2,publishedAt="2026-10-01T00:00:00Z"),task(3,skills=[{"key":"ref:b","label":"B"}])],mySkills=True,ownSkills=[{"key":"ref:a","label":"A"}])
    assert r["scope"]["publicationTasks"]==1 and len(r["tasks"])==2


def test_open_opportunities_exclude_deadline_assignment_and_nonpublic():
    r=analyze(role="solver",tasks=[task(1),task(2,deadline="2026-12-20T00:00:00Z"),task(3,assignedAt="2026-12-10T00:00:00Z"),task(4,isPublic=False),task(5,isOwner=True)])
    assert r["scope"]["openTasks"]==1 and len(r["tasks"])==3
    assert all(t["id"] not in {"task-4","task-5"} for t in r["tasks"])


def test_personal_resolved_denominator_excludes_pending_withdrawn():
    rows=[proposal(i,status=s,task_id="task-1") for i,s in enumerate(["accepted","completed","rejected","pending","withdrawn"])]
    r=analyze(role="solver",tasks=[task()],personalProposals=rows)
    assert r["personal"]["submitted"]==5 and r["personal"]["resolved"]==3
    assert r["personal"]["selectionRate"]["value"]==pytest.approx(200/3)
    assert r["proposals"] is None and r["audience"] is None


def test_private_personal_task_not_leaked_to_opportunity_population():
    r=analyze(role="solver",tasks=[task(isPublic=False)],personalProposals=[proposal(task_id="task-1")])
    assert not r["tasks"] and not r["budgets"] and r["personal"]["submitted"]==1


def test_durations_use_authoritative_endpoints_not_now():
    r=analyze(tasks=[task(1,proposals=[proposal()],assignedAt="2026-12-11T00:00:00Z",firstSubmission="2026-12-12T00:00:00Z",completedAt="2026-12-15T00:00:00Z",status="completed"),task(2)])
    durations={d["label"]:d["statistics"] for d in r["duration"]["groups"]}
    assert durations["Publication to first proposal"]["median"]==5
    assert durations["Publication to completion"]["median"]==10 and durations["Publication to completion"]["count"]==1
    assert durations["Current unresolved task age"]["count"]==1


def test_prepublication_proposal_and_negative_duration_excluded():
    r=analyze(tasks=[task(proposals=[proposal(at="2026-12-01T00:00:00Z")],assignedAt="2026-12-01T00:00:00Z")])
    assert r["proposals"]["submitted"]==0
    assert next(x for x in r["duration"]["groups"] if x["label"]=="Publication to assignment")["statistics"]["count"]==0


def test_current_age_remains_current_for_historical_reporting_window():
    r=analyze(tasks=[task()],end="2026-12-15T19:00:00Z")
    assert r["tasks"][0]["ageDays"]==pytest.approx(20+10/24)
    age=next(x for x in r["duration"]["groups"] if x["label"]=="Current unresolved task age")
    assert age["statistics"]["median"]==pytest.approx(20+10/24)


def test_matching_sandbox_amount_distinct_from_agreed_and_payout():
    t=task(status="completed",completedAt="2026-12-15T00:00:00Z")
    assignment=dict(id="a",task_id="task-1",status="completed",assignedAt="2026-12-10T00:00:00Z",completedAt=t["completedAt"],agreed=1200,currency="PKR",paymentState="sandbox_confirmed",paymentCurrency="PKR",paymentMinor=120000)
    r=analyze(role="solver",tasks=[t],assignments=[assignment])
    c=r["personal"]["compensation"][0]
    assert c["agreedTotal"]==1200 and c["sandboxConfirmedAmount"]==1200 and c["confirmedCount"]==1
    assignment["paymentMinor"]=120001
    assert analyze(role="solver",tasks=[t],assignments=[assignment])["personal"]["compensation"][0]["sandboxConfirmedAmount"]==0


@pytest.mark.parametrize("state",["pending","not_started","failed","refunded",None])
def test_unconfirmed_payment_does_not_become_confirmed_earnings(state):
    t=task(status="completed",completedAt="2026-12-15T00:00:00Z")
    a=dict(id="a",task_id="task-1",status="completed",assignedAt="2026-12-10T00:00:00Z",completedAt=t["completedAt"],agreed=1000,currency="PKR",paymentState=state,paymentCurrency="PKR",paymentMinor=100000)
    assert analyze(role="solver",tasks=[t],assignments=[a])["personal"]["compensation"][0]["confirmedCount"]==0


def test_remote_and_small_city_cells_not_exposed_as_geography():
    r=analyze(tasks=[task(i,arrangement="local",locationId="city",location="Test city") for i in range(4)]+[task(5,locationId="city",location="Test city")])
    assert not r["geography"]["published"]["regions"] and r["geography"]["remoteTasks"]==1


def test_correlation_constant_and_sample_thresholds():
    r=analyze(tasks=[task(i) for i in range(20)])
    assert all(c["statistics"]["value"] is None for c in r["correlations"])
    assert any(c["statistics"]["status"]=="not_applicable" for c in r["correlations"])


def test_correlation_varied_twenty_pairs():
    r=analyze(tasks=[task(i,budget=1000+i,proposals=[proposal(f"{i}-{j}") for j in range(i)]) for i in range(20)])
    c=next(c for c in r["correlations"] if "Budget /" in c["label"])
    assert c["statistics"]["value"]==pytest.approx(1)


def test_matrix_requires_four_varied_category_peers():
    tasks=[task(i,proposals=[proposal(f"{i}-{j}") for j in range(i+1)]) for i in range(4)]
    events=[event(f"{i}-{j}",task_id=f"task-{i}") for i in range(4) for j in range(30+i)]
    r=analyze(tasks=tasks,events=events)
    assert len(r["matrix"]["points"])==4 and r["matrix"]["points"][0]["size"]==1
    assert analyze(tasks=tasks[:3],events=events)["matrix"]["status"]=="insufficient_data"


def test_complete_daily_rolling_only_and_heatmap_coverage():
    r=analyze(tasks=[task()],events=[event()])
    assert all(x["rollingAverage"] is None for x in r["trends"]["detail_view"]["points"])
    assert any(x["count"] is None for x in r["trends"]["detail_view"]["heatmap"])
    r=analyze(tasks=[task()],collection=[{"startedAt":"2026-11-01T00:00:00Z"}],end="2026-12-15T19:00:00Z")
    assert any(x["rollingAverage"] is not None for x in r["trends"]["detail_view"]["points"])
    assert r["audience"]["period"]["comparisonAvailable"]


@pytest.mark.parametrize("frequency",["daily","weekly","monthly"])
def test_reporting_series_frequencies(frequency):
    r=analyze(tasks=[task()],frequency=frequency)
    assert r["skills"]["trend"]["points"] and sum(p["count"] for p in r["skills"]["trend"]["points"])==1


def test_insight_threshold_and_scope_evidence():
    assert analyze(tasks=[task()])["insights"][0]["category"]=="insufficient_data"
    r=analyze(tasks=[task(i) for i in range(5)])
    assert any(i["ruleId"]=="forge.requested-skill-v1" and i["minimum"]==5 and i["scope"]=="publisher" for i in r["insights"])


@pytest.mark.parametrize("changes",[{"frequency":"hourly"},{"role":"buyer"},{"start":"2020-01-01T00:00:00Z"},{"start":"2026-12-01T00:00:00"},{"role":"solver","events":[event()]}])
def test_private_contract_rejects_invalid_scope(changes):
    with pytest.raises(ValidationError):ForgeIntelligenceRequest(**payload(**changes))
