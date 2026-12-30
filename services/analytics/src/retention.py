"""Pure review planner. No database/filesystem deletion or scheduled activation."""
from dataclasses import dataclass
from datetime import datetime, timedelta, timezone


@dataclass(frozen=True)
class RetentionRecord:
    key: str
    kind: str
    created_at: datetime
    referenced: bool = False
    legal_hold: bool = False


# Proposed technical windows, not legal retention advice or activated policy.
REVIEW_AFTER = {
    "application_log": timedelta(days=7),
    "security_audit_log": timedelta(days=30),
    "engagement_event": timedelta(days=90),
    "analytical_snapshot": timedelta(days=7),
    "temporary_file": timedelta(days=1),
}
PROTECTED_HISTORY = frozenset({
    "auth_record", "removed_listing", "uploaded_asset", "financial_record",
    "transaction_history", "payment_record", "donation_history",
})


def retention_review(records: list[RetentionRecord], *, now: datetime, approved: bool = False) -> list[dict]:
    if len(records) > 10000:
        raise ValueError("Retention review population exceeds its bound")
    if now.tzinfo is None:
        raise ValueError("Use an explicit UTC-aware review clock")
    result = []
    for record in records:
        if record.created_at.tzinfo is None or record.created_at > now:
            action, reason = "retain", "invalid_or_future_timestamp"
        elif record.legal_hold or record.referenced:
            action, reason = "retain", "held_or_referenced"
        elif record.kind in PROTECTED_HISTORY:
            action, reason = "retain", "business_or_identity_history_requires_separate_policy"
        elif record.kind not in REVIEW_AFTER:
            action, reason = "retain", "unclassified_data"
        elif now - record.created_at < REVIEW_AFTER[record.kind]:
            action, reason = "retain", "within_review_window"
        else:
            action = "eligible_for_review" if approved else "approval_required"
            reason = "proposed_window_elapsed"
        result.append({"key": record.key, "kind": record.kind, "action": action, "reason": reason})
    return result
