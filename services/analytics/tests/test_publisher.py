from src.publisher import publisher_summary


def test_empty_cohort_has_null_rates():
    result = publisher_summary([])
    assert result["cohortSize"] == 0
    assert result["metrics"]["completionRate"] is None
    assert result["durationHistogram"] == []


def test_drafts_excluded_zero_proposals_included_and_duplicates_removed():
    published = {"id": "a", "status": "published", "publishedAt": "2026-12-01T00:00:00Z", "proposalCount": 0}
    result = publisher_summary([published, published, {"id": "b", "status": "completed", "publishedAt": "2026-12-01T00:00:00Z", "completedAt": "2026-12-03T00:00:00Z", "proposalCount": 2, "assignmentId": "assignment"}, {"id": "c", "status": "draft", "proposalCount": 100}])
    assert result["cohortSize"] == 2
    assert result["metrics"]["averageProposals"] == 1
    assert result["metrics"]["completionRate"] == 50
    assert result["metrics"]["solverSelectionRate"] == 100
    assert result["metrics"]["averageCompletionDays"] == 2


def test_invalid_duration_is_not_imputed():
    result = publisher_summary([{"id": "a", "status": "completed", "publishedAt": "2026-12-03T00:00:00Z", "completedAt": "2026-12-01T00:00:00Z", "proposalCount": 0}])
    assert result["durationSampleSize"] == 0
    assert result["metrics"]["averageCompletionDays"] is None
