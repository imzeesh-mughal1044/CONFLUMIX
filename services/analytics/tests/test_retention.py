from datetime import datetime, timedelta, timezone
import pytest
from src.retention import RetentionRecord, retention_review, REVIEW_AFTER, PROTECTED_HISTORY

NOW = datetime(2026, 12, 29, tzinfo=timezone.utc)


@pytest.mark.parametrize("kind", sorted(REVIEW_AFTER))
def test_proposed_windows_require_approval_and_never_execute_deletion(kind):
    record = RetentionRecord("synthetic", kind, NOW - REVIEW_AFTER[kind] - timedelta(seconds=1))
    assert retention_review([record], now=NOW)[0]["action"] == "approval_required"
    assert retention_review([record], now=NOW, approved=True)[0]["action"] == "eligible_for_review"


@pytest.mark.parametrize("kind", sorted(PROTECTED_HISTORY))
def test_history_is_preserved_even_after_long_periods(kind):
    record = RetentionRecord("synthetic", kind, NOW - timedelta(days=3650))
    assert retention_review([record], now=NOW, approved=True)[0]["action"] == "retain"


@pytest.mark.parametrize("held,referenced", [(True, False), (False, True)])
def test_holds_and_live_references_block_expiration(held, referenced):
    record = RetentionRecord("synthetic", "temporary_file", NOW-timedelta(days=10), referenced, held)
    assert retention_review([record], now=NOW, approved=True)[0]["action"] == "retain"


def test_unknown_recent_future_naive_and_excessive_inputs_are_safe():
    records = [RetentionRecord("unknown", "new_kind", NOW-timedelta(days=100)), RetentionRecord("recent", "temporary_file", NOW), RetentionRecord("future", "temporary_file", NOW+timedelta(days=1)), RetentionRecord("naive", "temporary_file", datetime(2020,1,1))]
    assert all(row["action"] == "retain" for row in retention_review(records, now=NOW, approved=True))
    with pytest.raises(ValueError): retention_review(records*3000, now=NOW)
    with pytest.raises(ValueError): retention_review([], now=datetime(2026,1,1))
