import json
from fastapi.testclient import TestClient
from src.main import app
from src.forge_insights import insights, proposal_summary


def task(key="ref:a", label="SQL"):
    return {"id": "task", "status": "published", "publishedAt": "2026-12-12T00:00:00Z",
            "skills": [label], "skillDeclarations": [{"key": key, "label": label}] * 2}


def test_distinct_demand_union_profiles_zero_and_custom_namespace():
    result = insights([task(), task()], [
        {"key": "ref:a", "skill": "SQL", "profiles": 2},
        {"key": "custom:sql", "skill": "sql (custom)", "profiles": 1},
        {"key": "custom:c++", "skill": "c++ (custom)", "profiles": 1},
        {"key": "custom:c#", "skill": "c# (custom)", "profiles": 1}])
    rows = {row["key"]: row for row in result["skills"]}
    assert rows["ref:a"]["value"] == 1
    assert rows["ref:a"]["demandToProfileRatio"] == .5
    assert rows["custom:sql"]["value"] == 0
    assert rows["custom:sql"]["demandToProfileRatio"] == 0
    assert len(rows) == 4
    assert all(set(row) == {"key", "label", "value", "percentage", "profiles", "demandToProfileRatio"} for row in rows.values())


def test_zero_denominator_differs_from_unavailable_and_empty():
    zero = insights([task()], [])["skills"][0]
    unavailable = insights([task()])["skills"][0]
    assert zero["profiles"] == 0 and zero["demandToProfileRatio"] is None
    assert unavailable["profiles"] is None
    assert insights([], [])["skillAvailabilityState"] == "available"
    declared = insights([], [{"key": "ref:a", "skill": "SQL", "profiles": 2}])["skills"][0]
    assert declared["value"] == 0 and declared["demandToProfileRatio"] == 0
    assert declared["percentage"] is None


def test_same_labels_different_reference_ids_stay_distinct():
    second = {**task("ref:b"), "id": "second"}
    result = insights([task(), second], [{"key": "ref:a", "skill": "SQL", "profiles": 2}])
    assert len(result["skills"]) == 2
    assert {row["key"]: row["profiles"] for row in result["skills"]} == {"ref:a": 2, "ref:b": 0}


def proposals():
    common = {"submittedAt": "2026-12-12T00:00:00Z", "currency": "PKR", "budgetType": "fixed", "offeredAmount": 2000.25}
    return [{**common, "id": "exact", "pricingMode": "offered", "status": "pending", "proposedCompensation": 2000.25},
            {**common, "id": "range", "pricingMode": "range", "status": "pending_confirmation", "proposedCompensation": 2500.75,
             "minimumAmount": 2200.25, "preferredAmount": 2500.75, "maximumAmount": 3000.99, "finalPrice": 2600.50, "confirmationStatus": "pending"},
            {**common, "id": "accepted", "pricingMode": "range", "status": "accepted", "proposedCompensation": 2500.75,
             "assignmentId": "assignment", "agreedAmount": 2700.55, "finalPrice": 2700.55, "confirmationStatus": "accepted"}]


def test_comparison_requires_explicit_owner_scoped_request_and_preserves_decimals():
    records = proposals()
    assert "compensationComparison" not in proposal_summary(records)
    result = proposal_summary(records + records[:1], include_comparison=True)
    rows = {row["proposalId"]: row for row in result["compensationComparison"]}
    assert len(rows) == 3
    assert rows["exact"]["offered"] == rows["exact"]["requested"] == 2000.25
    assert rows["range"]["minimum"] == 2200.25
    assert rows["range"]["preferred"] == 2500.75
    assert rows["range"]["maximum"] == 3000.99
    assert rows["range"]["negotiated"] == 2600.50
    assert rows["range"]["agreed"] is None
    assert rows["accepted"]["agreed"] == 2700.55
    json.dumps(result, allow_nan=False)


def test_legacy_missing_snapshots_and_unassigned_amounts_are_not_invented():
    row = {"id": "legacy", "status": "pending", "submittedAt": "2026-12-12T00:00:00Z", "proposedCompensation": 100.25, "agreedAmount": 123}
    comparison = proposal_summary([row], True)["compensationComparison"][0]
    assert comparison["requested"] == 100.25
    assert comparison["offered"] is comparison["agreed"] is None
    assert proposal_summary([], True)["compensationComparison"] == []


def test_live_contract_endpoints_accept_both_additions():
    client = TestClient(app)
    response = client.post("/forge/insights", json={"tasks": [task()], "availability": []})
    assert response.status_code == 200 and response.json()["skills"][0]["profiles"] == 0
    response = client.post("/forge/proposal-summary", json={"proposals": proposals(), "includeComparison": True})
    assert response.status_code == 200 and len(response.json()["compensationComparison"]) == 3
    response = client.post("/forge/proposal-summary", json={"proposals": proposals()})
    assert response.status_code == 200 and "compensationComparison" not in response.json()
