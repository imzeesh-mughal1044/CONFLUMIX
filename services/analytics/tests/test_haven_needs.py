import json
import pytest
from src.haven_needs import NeedProgressRequest, need_progress, need_summary


def payload(**changes):
    values = dict(need={"id":"n","quantity":20,"received":5,"unit":"items","categoryId":"c"}, handovers=[{"id":"h","quantity":5,"unit":"items","categoryId":"c"}], history=[{"version":1,"toStatus":"draft","createdAt":"2026-12-01T00:00:00Z"},{"version":2,"toStatus":"published","createdAt":"2026-12-02T00:00:00Z"},{"version":3,"toStatus":"published","createdAt":"2026-12-03T00:00:00Z"}],asOf="2026-12-04T00:00:00Z")
    values.update(changes)
    return NeedProgressRequest(**values)


def test_partial_and_no_double_count():
    p=payload();p.handovers*=2
    r=need_progress(p)
    assert (r["requested"],r["fulfilled"],r["unmet"],r["fulfilmentPercentage"])==(20,5,15,25)
    assert r["quality"]["duplicateHandovers"]==1
    assert [d["hours"] for d in r["statusDurations"]]==[24,48]


def test_authorized_partial_receipts_are_not_completed_handovers():
    result=need_progress(payload(evidenceKind="physical_receipts"))
    assert result["state"]=="ready" and result["fulfilled"]==5
    assert result["receiptCount"]==1 and result["completedHandoverCount"] is None
    assert "partial receipts" in result["definition"]


def test_legacy_completed_handover_contract_remains_compatible():
    result=need_progress(payload())
    assert result["completedHandoverCount"]==1 and result["receiptCount"] is None


@pytest.mark.parametrize("changes",[{"unit":"kg"},{"categoryId":"other"},{"quantity":-1},{"quantity":None},{"id":None}])
def test_bad_handover_evidence_suppresses_progress(changes):
    p=payload();p.handovers[0].update(changes)
    r=need_progress(p)
    assert r["state"]=="unavailable" and r["fulfilmentPercentage"] is None
    json.dumps(r,allow_nan=False)


@pytest.mark.parametrize("requested,received",[(0,0),(None,0),(20,None),(20,21),(-1,0)])
def test_invalid_authoritative_denominators(requested,received):
    p=payload();p.need.update(quantity=requested,received=received)
    assert need_progress(p)["fulfilmentPercentage"] is None


def test_zero_receipts_are_not_unavailable():
    p=payload(handovers=[]);p.need["received"]=0
    r=need_progress(p)
    assert r["state"]=="ready" and r["fulfilled"]==0 and r["unmet"]==20


def test_reconcile_authoritative_receipt():
    p=payload();p.need["received"]=6
    assert need_progress(p)["state"]=="unavailable"


def test_duration_invalid_and_empty():
    p=payload(history=[{"version":1,"toStatus":"published","createdAt":"invalid"}])
    r=need_progress(p)
    assert not r["statusDurations"] and r["quality"]["invalidStatusDates"]==1
    p=payload(history=[])
    assert need_progress(p)["statusDurations"]==[]


def test_summary_unit_separation_and_first_publication_week():
    a={"id":"a","categoryName":"Desks","unit":"items","required":20,"fulfilled":5,"status":"published","urgency":"urgent","locality":"Karachi","publishedAt":"2026-12-06T20:00:00Z"}
    b={**a,"id":"b","unit":"kg","required":10,"fulfilled":0,"publishedAt":None}
    r=need_summary([a,a,b])
    assert r["total"]==2 and len(r["quantities"])==2
    assert r["publicationWeeks"]==[{"label":"2026-12-07","value":1}]
    assert {q["unit"]:q["remaining"] for q in r["quantities"]}=={"items":15,"kg":10}
    assert r["urgencies"]==[{"label":"urgent","value":2}]


def test_empty_summary_and_progress_strict_json():
    json.dumps(need_summary([]),allow_nan=False)
    p=payload(handovers=[],history=[]);p.need={}
    json.dumps(need_progress(p),allow_nan=False)


def test_truncated_edit_history_does_not_invent_status_start():
    p=payload(history=[{"version":50,"fromStatus":"published","toStatus":"published","createdAt":"2026-12-03T00:00:00Z"}])
    r=need_progress(p)
    assert r["statusDurations"]==[] and r["quality"]["invalidStatusDates"]==1


def test_large_quantity_does_not_hide_receipt_mismatch_with_relative_tolerance():
    p=payload();p.need.update(quantity=100000000,received=5000000);p.handovers[0]["quantity"]=4999999
    assert need_progress(p)["fulfilmentPercentage"] is None
