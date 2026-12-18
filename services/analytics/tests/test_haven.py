import pytest
from fastapi.testclient import TestClient
from src.haven import HavenDashboardRequest, dashboard
from src.main import app


def analyze(**records):
    return dashboard(HavenDashboardRequest(**records))


def handover(id="h1", **extra):
    return {"id": id, "category": "c1", "categoryName": "Books", "status": "completed",
            "startAt": "2026-12-01T00:00:00Z", "completedAt": "2026-12-02T00:00:00Z",
            "createdAt": "2026-12-01T00:00:00Z", **extra}


def resource(id="r1", **extra):
    return {"id": id, "category": "c1", "categoryName": "Books", "unit": "item",
            "total": 10, "available": 6, "status": "active", "availability": "available",
            "createdAt": "2026-12-01T00:00:00Z", **extra}


def test_empty_retains_structure_and_undefined_denominators():
    result = analyze()
    assert result["state"] == "empty"
    assert result["completionRate"] is None
    assert result["meanFulfilmentHours"] is None
    assert result["activity"] == result["handoverStatuses"] == result["allocationGroups"] == []
    assert result["estimatedContributionValue"] is None


def test_completion_uses_handovers_not_claims_and_deduplicates():
    h = handover()
    result = analyze(handovers=[h, h, handover("h2", status="ready"), handover("h3", status="cancelled")],
                     claims=[{"id": "cl1", "status": "pending"}, {"id": "cl2", "status": "rejected"}])
    assert result["eligibleHandoverCount"] == 2
    assert result["completionRate"] == 50
    assert result["quality"]["duplicates"] == 1
    assert result["completedHandoverCount"] == 1


def test_duration_excludes_missing_and_reversed_sequences():
    result = analyze(handovers=[handover(), handover("h2", completedAt="2026-12-04T00:00:00Z"),
                                handover("h3", startAt=None), handover("h4", completedAt="2026-11-01T00:00:00Z")])
    assert result["durationSampleCount"] == 2
    assert result["meanFulfilmentHours"] == result["medianFulfilmentHours"] == 48
    assert result["quality"]["invalidDurations"] == 2


def test_week_timezone_and_completed_event_date():
    result = analyze(resources=[resource(createdAt="2026-12-06T20:00:00Z")],
                     handovers=[handover(completedAt="2026-12-06T20:00:00Z")])
    assert {r["week"] for r in result["activity"]} == {"2026-12-07"}
    assert sum(r["count"] for r in result["activity"]) == 2


def test_allocation_preserves_compatible_units_and_deduplicates():
    allocations = [{"id": "a1", "resourceId": "r1", "quantity": 2, "status": "reserved"},
                   {"id": "a2", "resourceId": "r1", "quantity": 2, "status": "handed_over"}]
    result = analyze(resources=[resource(), resource("r2", unit="kg", total=50, available=50)],
                     allocations=allocations + allocations[:1])
    groups = {r["unit"]: r for r in result["allocationGroups"]}
    assert groups["item"]["reserved"] == 2
    assert groups["item"]["allocationPercentage"] == 25
    assert groups["item"]["handedOver"] == 2
    assert groups["kg"]["available"] == 50


def test_bad_quantities_missing_units_and_overallocation_excluded():
    result = analyze(resources=[resource(unit=None), resource("r2", available=-1), resource("r3", available=11), resource("r4")],
                     allocations=[{"id": "a", "resourceId": "r4", "quantity": 9, "status": "reserved"}])
    assert result["allocationGroups"] == []
    assert result["quality"]["missingUnits"] == 1
    assert result["quality"]["invalidQuantities"] == 3


def test_unmatched_only_counts_active_needs():
    result = analyze(needs=[{"id": "n1", "status": "approved", "matched": False},
                            {"id": "n2", "status": "allocated", "matched": True},
                            {"id": "n3", "status": "fulfilled", "matched": False}])
    assert result["activeNeedCount"] == 2
    assert result["unmatchedNeedCount"] == 1


def test_private_identifiers_and_contacts_never_returned():
    result = analyze(resources=[resource(id="PRIVATE-ID", email="private@example.com", address="PRIVATE-ADDRESS")])
    assert "PRIVATE-ID" not in str(result)
    assert "private@example.com" not in str(result)
    assert "PRIVATE-ADDRESS" not in str(result)


def test_approved_claim_activity_uses_decision_not_creation_date():
    result = analyze(claims=[{"id": "cl", "status": "approved", "createdAt": "2026-11-01T00:00:00Z", "decidedAt": "2026-12-08T00:00:00Z"}])
    assert result["activity"] == [{"week": "2026-12-07", "event": "Claims approved", "count": 1}]


def test_completed_resources_keep_handed_over_quantities_visible():
    result = analyze(resources=[resource(status="handover_completed", available=0)],
                     allocations=[{"id": "a", "resourceId": "r1", "quantity": 10, "status": "handed_over"}])
    assert result["allocationGroups"][0]["handedOver"] == 10
    assert result["allocationGroups"][0]["allocationPercentage"] is None


def test_category_frequency_reports_ties():
    result = analyze(handovers=[handover(), handover("h2", category="c2", categoryName="Clothing")])
    assert result["mostFrequentCategories"] == ["Books", "Clothing"]


def test_missing_ids_are_excluded_instead_of_merged():
    result = analyze(claims=[{"status": "pending"}, {"id": "", "status": "pending"}])
    assert result["pendingClaimCount"] == 0
    assert result["quality"]["missingIdentifiers"] == 2


def test_internal_route_and_payload_bound():
    client = TestClient(app)
    assert client.post("/v1/haven/organization-dashboard", json={}).json()["state"] == "empty"
    assert client.post("/v1/haven/organization-dashboard", json={"needs": [{}] * 10001}).status_code == 422
