import json
from src.forge_payments import payment_summary


def test_only_matching_completed_verified_sandbox_records_count():
    base = {"currency": "PKR", "agreedAmount": 100, "amountMinor": 10000, "status": "completed"}
    rows = [{**base, "id": key, "paymentState": state} for key, state in
            [("paid", "sandbox_confirmed"), ("pending", "pending_sandbox"), ("failed", "sandbox_failed"), ("unpaid", None)]]
    rows += [rows[0], {**base, "id": "mismatch", "amountMinor": 1, "paymentState": "sandbox_confirmed"},
             {**base, "id": "cancelled", "status": "cancelled", "paymentState": "sandbox_confirmed"}]
    result = payment_summary(rows)
    assert result["assignmentCount"] == 6
    assert result["verifiedSandboxCount"] == 1
    assert result["verifiedSandboxValue"] == 100
    assert result["completedAgreedValue"] == 500
    json.dumps(result, allow_nan=False)


def test_no_payments_is_distinct_from_failed_service():
    result = payment_summary([])
    assert result["assignmentCount"] == 0
    assert result["verifiedSandboxValue"] == 0
    assert result["paymentStates"] == []
