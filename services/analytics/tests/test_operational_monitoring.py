"""Isolated monitoring/privacy/alert tests. No database or external notification."""
import concurrent.futures
import json
import logging
import runpy
from datetime import datetime, timedelta, timezone
from pathlib import Path

import pytest
from src.retention import RetentionRecord, retention_preview
from src.telemetry import SafeLibraryFormatter
from src.result_cache import AnalyticalResultCache

MODULE = runpy.run_path(str(Path(__file__).resolve().parents[3] / "scripts/Review-OperationalSignals.py"))
summarize, Evaluator = MODULE["summarize"], MODULE["LocalAlertEvaluator"]
NOW = datetime(2026, 12, 31, tzinfo=timezone.utc)


def test_library_formatter_never_renders_args_exception_or_private_url():
    error = ValueError("password=secret\r\nforged")
    record = logging.LogRecord("uvicorn.error", logging.ERROR, "private-path", 1,
                               "secret URL=%s", ("/auth?token=secret",), (ValueError, error, None))
    rendered = SafeLibraryFormatter().format(record)
    value = json.loads(rendered)
    assert value["error_category"] == "ValueError"
    assert "secret" not in rendered and "private-path" not in rendered and "forged" not in rendered


def test_separate_service_counts_and_minimum_sample_security_thresholds():
    sample = {"event": "analytics_request", "status": 401, "elapsed_ms": 2}
    assert summarize([sample])["active_reviews"] == []
    result = summarize([sample] * 20)
    assert result["service_status_counts"] == {"api": {}, "analytics": {401: 20}}
    assert result["active_reviews"] == ["security_rejection_review"]


def test_alert_cooldown_recovery_missing_data_and_failed_sink():
    clock = [0]
    evaluator = Evaluator(clock=lambda: clock[0])
    failing = summarize([{"Checks": [{"Status": 503}]}])
    def broken(_):
        raise RuntimeError("private destination/token")
    event = evaluator.evaluate(failing, broken)[0]
    assert event["delivery"] == "local_sink_failed" and event["transition"] == "opened"
    assert evaluator.evaluate(failing) == []
    clock[0] = 300
    assert evaluator.evaluate(failing)[0]["transition"] == "reminder"
    assert evaluator.evaluate(summarize([])) == []
    recovered = evaluator.evaluate(summarize([{"Checks": [{"Status": 200}]}]))
    assert recovered[0]["transition"] == "recovered"
    assert evaluator.evaluate(summarize([{"Checks": [{"Status": 200}]}])) == []
    assert "private" not in json.dumps(list(evaluator.history))


def test_concurrent_deduplication_and_bounded_history():
    clock = [0]
    evaluator = Evaluator(clock=lambda: clock[0])
    bad = summarize([{"Checks": [{"Status": 503}]}])
    good = summarize([{"Checks": [{"Status": 200}]}])
    with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
        results = list(pool.map(lambda _: evaluator.evaluate(bad), range(64)))
    assert sum(map(len, results)) == 1
    for _ in range(100):
        evaluator.evaluate(good)
        clock[0] += 300
        evaluator.evaluate(bad)
    assert len(evaluator.history) == 64 and len(evaluator.states) == 1


def test_fixed_matching_freshness_and_bounded_signal_dimensions():
    record = {"Category": "Conflumix.Api.HavenMatchingWorker", "State": {"Report": json.dumps({
        "outcome": "committed", "snapshotStartedAt": (NOW-timedelta(seconds=121)).isoformat(),
        "source": "worker", "private": "must-not-escape"})}}
    result = summarize([record], now=NOW)
    assert result["last_observed_snapshot_age_seconds"] == 121
    assert result["active_reviews"] == ["matching_staleness_review"]
    assert "must-not-escape" not in json.dumps(result)
    record["State"]["Report"] = json.dumps({"outcome": "committed", "snapshotStartedAt": (NOW-timedelta(seconds=120)).isoformat()})
    assert summarize([record], now=NOW)["active_reviews"] == ["matching_staleness_review"]
    record["State"]["Report"] = json.dumps({"outcome": "committed", "snapshotStartedAt": (NOW-timedelta(seconds=119.999)).isoformat()})
    assert summarize([record], now=NOW)["active_reviews"] == []
    with pytest.raises(ValueError):
        summarize([], thresholds={"minimum_requests": float("nan")})
    with pytest.raises(ValueError):
        summarize([], thresholds={"new_unbounded_dimension": 1})


def test_retention_preview_preserves_holds_references_unknowns_and_business_history():
    records = [RetentionRecord("private-key", "application_log", NOW-timedelta(days=7), size_bytes=42),
               RetentionRecord("other-private", "payment_record", NOW-timedelta(days=3650), size_bytes=99),
               RetentionRecord("held", "temporary_file", NOW-timedelta(days=2), legal_hold=True),
               RetentionRecord("active", "temporary_file", NOW-timedelta(days=2), referenced=True)]
    records += [RetentionRecord(str(i), "untrusted-kind-"+str(i), NOW) for i in range(100)]
    result = retention_preview(records, now=NOW)
    assert len(result["groups"]) == 4 and result["cleanup_authorized"] is False
    assert result["groups"]["application_log"]["eligible_for_review"] == 1
    assert result["groups"]["application_log"]["known_bytes"] == 42
    assert result["groups"]["payment_record"]["eligible_for_review"] == 0
    assert result["groups"]["temporary_file"]["held_or_referenced"] == 2
    assert "private" not in json.dumps(result) and "untrusted-kind-" not in json.dumps(result)


def test_failed_cache_operation_is_observed_without_swallowing_exception():
    scope = {}
    def failing():
        raise ValueError("private-cache-error")
    with pytest.raises(ValueError):
        AnalyticalResultCache._observed_cache_call(scope, failing)
    assert scope == {"conflumix.computation_cache_failure": True}
    assert summarize([{"event": "analytics_request", "status": 200, "elapsed_ms": 1,
                       "computation_cache_failure": scope["conflumix.computation_cache_failure"]}])["analytics_cache_observations"] == {"failure": 1}


def test_malformed_records_and_missing_data_do_not_trigger_recovery_or_echo_input():
    records = [None, {"Category": []}, {"Category": "Conflumix.Api.HavenMatchingWorker", "State": {"Report": {"outcome": []}}, "LogLevel": {}},
               {"event": "analytics_request", "computation_cache": {}}, {"Checks": [None, {}]}]
    result = summarize(records, previous=["availability_review", "private-token"])
    assert result["active_reviews"] == [] and result["recovered_reviews"] == []
    assert "private-token" not in json.dumps(result)


def test_scanner_worker_webhook_conditions_are_observed_reviews_not_attack_verdicts():
    scanner = {"Category": "Conflumix.Api.UploadScanMiddleware", "State": {"Verdict": "Unavailable"}}
    worker = {"Category": "Conflumix.Api.SafepayEventWorker", "LogLevel": "Error"}
    signature = {"Category": "Conflumix.Api.SafepayWebhook", "State": {"SecurityEvent": "invalid_webhook_signature"}}
    assert summarize([scanner])["active_reviews"] == []
    summary = summarize([scanner]*3 + [worker]*3 + [signature]*5)
    assert set(summary["active_reviews"]) == {"scanner_failure_review", "worker_failure_review", "payment_reconciliation_review", "invalid_signature_review"}
    lookup = {"Category": "Conflumix.Api.SafepayEventWorker", "LogLevel": "Warning", "State": {"OperationalEvent": "payment_reporter_lookup_failed"}}
    assert summarize([lookup]*3)["active_reviews"] == ["payment_reconciliation_review"]
