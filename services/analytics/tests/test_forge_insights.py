from src.forge_insights import insights, proposal_summary, box
import json


def test_pending_confirmation_is_pending_not_a_decision_and_preserves_price_snapshots():
    base = {"submittedAt": "2026-12-12T08:00:00Z", "currency": "PKR", "budgetType": "fixed", "proposedCompensation": 7500, "pricingMode": "range", "offeredAmount": 5000}
    result = proposal_summary([
        {**base, "id": "waiting", "status": "pending_confirmation", "confirmationStatus": "pending"},
        {**base, "id": "agreed", "status": "accepted", "assignmentId": "assignment", "agreedAmount": 7000, "confirmationStatus": "accepted"},
        {**base, "id": "declined", "status": "withdrawn", "confirmationStatus": "declined"},
        {"id": "legacy", "status": "pending", "submittedAt": base["submittedAt"], "proposedCompensation": 42, "currency": "PKR", "budgetType": "fixed"},
    ])
    assert result["decidedCount"] == 1
    assert result["acceptanceRate"] == 100
    assert result["pendingPercentage"] == 50
    assert result["negotiation"]["pendingConfirmations"] == 1
    assert result["negotiation"]["agreedDifference"]["count"] == 1
    assert result["negotiation"]["agreedDifference"]["mean"] == 2000
    assert {x["label"]: x["value"] for x in result["negotiation"]["pricingModes"]} == {"range": 3, "legacy": 1}
    json.dumps(result, allow_nan=False)


def test_empty_negotiation_does_not_fabricate_amounts_or_outcomes():
    result = proposal_summary([])["negotiation"]
    assert result["confirmationOutcomes"] == []
    assert result["pricingModes"] == []
    assert result["agreedDifference"]["count"] == 0
    assert result["agreedDifference"]["mean"] is None


def test_empty_and_insufficient_values_remain_unavailable():
    result = insights([])
    assert result["cohortSize"] == 0
    assert result["publisherSummary"]["metrics"]["completionRate"] is None
    assert result["completionStatistics"]["mean"] is None
    assert result["skillAvailabilityState"] == "unavailable"
    assert not box([1, 2, 3])["available"]


def test_cohort_dedup_zero_proposals_currency_and_duration():
    first = {"id": "a", "status": "published", "publishedAt": "2026-12-01Z", "budget": 100, "budgetType": "fixed", "currency": "PKR", "category": "Design", "skills": ["art", "art"], "proposalCount": 0}
    # Use complete ISO timestamps; malformed publication dates must be excluded.
    first["publishedAt"] = "2026-12-01T00:00:00Z"
    completed = {**first, "id": "b", "status": "completed", "completedAt": "2026-12-03T00:00:00Z", "assignmentId": "assignment", "budgetType": "hourly", "proposalCount": 2}
    bad = {**first, "id": "c", "status": "completed", "completedAt": "2026-11-30T00:00:00Z"}
    result = insights([first, first, completed, bad, {**first, "id": "draft", "status": "draft"}], [{"skill": "art", "profiles": 2}])
    assert result["cohortSize"] == 3
    assert result["completionStatistics"]["count"] == 1
    assert result["completionStatistics"]["mean"] == 2
    assert result["skills"][0]["value"] == 3
    assert result["skills"][0]["demandToProfileRatio"] == 1.5
    assert len(result["budgets"]) == 2
    assert result["proposalStatistics"]["minimum"] == 0


def test_solver_rates_keep_completed_acceptance_and_exclude_pending_withdrawn():
    records = [{"id": str(i), "status": status, "submittedAt": "2026-12-01T00:00:00Z", "currency": "PKR", "budgetType": "fixed", "proposedCompensation": amount, "assignmentId": assignment} for i, (status, amount, assignment) in enumerate([("completed", 100, "a"), ("rejected", 200, None), ("pending", None, None), ("withdrawn", -1, None)])]
    result = proposal_summary(records+records[:1])
    assert result["totalSubmitted"] == 4
    assert result["decidedCount"] == 2
    assert result["acceptanceRate"] == result["rejectionRate"] == 50
    assert result["pendingPercentage"] == 25
    assert result["compensationGroups"][0]["statistics"]["count"] == 2


def test_outliers_retained_and_constant_correlation_unavailable():
    result = box([1, 1, 1, 1, 100])
    assert result["outliers"] == [100]
    assert result["statistics"]["count"] == 5


def test_missing_lists_invalid_numbers_and_constant_pairs_are_strict_json():
    records = [{"id": str(i), "publishedAt": "2026-12-01T00:00:00Z", "status": "published", "budget": float("inf") if i == 0 else 100,
                "budgetType": "fixed", "currency": "PKR", "proposalCount": 0, "category": "Design", "skills": None, "proposalDates": None} for i in range(4)]
    result = insights(records)
    json.dumps(result, allow_nan=False)
    assert result["dataQuality"]["missingBudgets"] == 1
    assert result["correlations"][0]["matrix"][0][1] is None
