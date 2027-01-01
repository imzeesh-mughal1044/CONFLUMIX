"""Bounded local telemetry aggregation. No destination/network/notification."""
import json
import math
from collections import Counter
from collections import deque
from datetime import datetime, timezone
from threading import Lock
import time


DEFAULT_THRESHOLDS = {"minimum_requests": 20, "error_rate": .05, "p95_ms": 2000,
                      "security_rejections": 5, "upload_failures": 3, "scanner_failures": 3,
                      "worker_failures": 3, "memory_bytes": 512 * 1024 * 1024, "cooldown_seconds": 300}


def policy(overrides=None):
    values = {**DEFAULT_THRESHOLDS, **(overrides or {})}
    if set(values) != set(DEFAULT_THRESHOLDS):
        raise ValueError("Unknown operational threshold")
    for name, value in values.items():
        if isinstance(value, bool) or not isinstance(value, (int, float)) or not math.isfinite(value):
            raise ValueError("Finite numeric thresholds required")
        if not (0 < value <= (1 if name == "error_rate" else 2**40)):
            raise ValueError("Threshold outside supported range")
        if name in {"minimum_requests", "security_rejections", "upload_failures", "scanner_failures", "worker_failures"} and (not isinstance(value, int) or value > 10000):
            raise ValueError("Count thresholds must be integers within the10000-record window")
        if name == "cooldown_seconds" and value > 86400:
            raise ValueError("Cooldown may not exceed24hours")
    return values


def summarize(records, previous=(), thresholds=None, now=None):
    if len(records) > 10000:
        raise ValueError("Review at most10000 telemetry records")
    limits = policy(thresholds)
    now = now or datetime.now(timezone.utc)
    if now.tzinfo is None:
        raise ValueError("UTC-aware observation clock required")
    latency, statuses, database_failures, availability_failures = [], Counter(), 0, 0
    service_statuses = {"api": Counter(), "analytics": Counter()}
    domains, cycles = set(), Counter()
    scanner_failures = worker_failures = invalid_signatures = matching_unavailable = payment_failures = 0
    scanner_state = "not_observed"
    snapshot_age = None
    cache, database, resources = Counter(), {}, {}
    timeout_samples, upload_failures = [], 0
    for record in records:
        if not isinstance(record, dict):
            continue
        state = record.get("State", {})
        state = state if isinstance(state, dict) else {}
        category = record.get("Category", "")
        category = category if isinstance(category, str) else ""
        if category == "Conflumix.Api.DatabasePoolTelemetry":
            domains.add("database")
        if isinstance(state.get("ScannerEnabled"), bool):
            scanner_state = "enabled_unverified" if state["ScannerEnabled"] else "disabled"
        if category == "Conflumix.Api.UploadScanMiddleware":
            domains.add("scanner")
            scanner_failures += isinstance(state.get("Verdict"), str) and state["Verdict"] in {"Unavailable", "Failed", "Pending"}
            if isinstance(state.get("Verdict"), str) and state["Verdict"] in {"Unavailable", "Failed", "Pending", "Clean", "Infected"}:
                scanner_state = state["Verdict"].lower() + "_observed"
        invalid_signatures += state.get("SecurityEvent") == "invalid_webhook_signature"
        level = record.get("LogLevel")
        level = level if isinstance(level, str) else ""
        if category in {"Conflumix.Api.HavenMatchingWorker", "Conflumix.Api.SafepayEventWorker", "Conflumix.Api.ReuseReservationExpiryService"}:
            domains.add("worker")
            worker_failures += level in {"Error", "Critical"}
        if category == "Conflumix.Api.SafepayEventWorker" and level in {"Error", "Critical"}:
            payment_failures += 1
        elif category == "Conflumix.Api.SafepayEventWorker" and state.get("OperationalEvent") == "payment_reporter_lookup_failed":
            payment_failures += 1
        if category == "HavenFinancialPayment" and level in {"Warning", "Error", "Critical"}:
            payment_failures += 1
        if category in {"Conflumix.Api.HavenMatchingWorker", "HavenMatchingRefresh"}:
            domains.add("worker")
            report = state.get("Report", {})
            if isinstance(report, str) and len(report) <= 1024 * 1024:
                try:
                    report = json.loads(report)
                except (ValueError, TypeError):
                    report = {}
            if isinstance(report, dict):
                outcome = report.get("outcome")
                if isinstance(outcome, str) and outcome in {"committed", "lock_busy", "cancelled", "failed", "participant_denied", "not_committed_or_unconfirmed"}:
                    cycles[outcome] += 1
                if outcome == "committed" and isinstance(report.get("snapshotStartedAt"), str):
                    try:
                        stamp = datetime.fromisoformat(report["snapshotStartedAt"].replace("Z", "+00:00"))
                        age = (now - stamp).total_seconds()
                        if stamp.tzinfo is not None and age >= 0:
                            snapshot_age = min(snapshot_age, age) if snapshot_age is not None else age
                            domains.add("matching")
                    except (ValueError, TypeError):
                        pass
        # Accept only known structured emitters; never return messages/payloads.
        if record.get("Category") == "Conflumix.Api.Requests":
            status, duration = state.get("StatusCode"), state.get("ElapsedMs")
            service = "api"
            matching_unavailable += status == 503 and "/haven/matching" in str(state.get("Route", ""))
            if (state.get("Method") in {"POST", "PUT", "PATCH"} and isinstance(status, int) and status >= 400
                    and any(part in str(state.get("Route", "")) for part in ["/photo", "/upload", "/media", "/documents", "/attachments"])):
                upload_failures += 1
        elif record.get("event") == "analytics_request":
            status, duration = record.get("status"), record.get("elapsed_ms")
            service = "analytics"
            cache_state = record.get("computation_cache")
            if isinstance(cache_state, str) and cache_state in {"hit", "miss", "coalesced", "not_eligible"}:
                cache[cache_state] += 1
            if record.get("computation_cache_failure") is True:
                cache["failure"] += 1
        else:
            if record.get("Category") == "Conflumix.Api.DatabasePoolTelemetry":
                for field in ["Used", "Idle", "Maximum", "QueryCount", "QuerySeconds", "QueryMax", "AcquisitionCount", "AcquireSeconds", "AcquireMax", "FailedCommands", "FailedAcquisitions", "PoolTimeouts", "PendingRentals"]:
                    value = state.get(field)
                    if isinstance(value, (int, float)) and math.isfinite(value) and value >= 0:
                        database[field] = value
                for field in ["WorkingSetBytes", "CpuSeconds"]:
                    value = state.get(field)
                    if isinstance(value, (int, float)) and math.isfinite(value) and value >= 0:
                        resources[field] = value
                value = state.get("PoolTimeouts")
                if isinstance(value, (int, float)) and math.isfinite(value) and value >= 0:
                    timeout_samples.append(value)
            database_failures += record.get("Category") == "Conflumix.Api.Database"
            if record.get("Category") == "Conflumix.Api.UnhandledException" and state.get("SqlState"):
                database_failures += 1
            elif state.get("Dependency") == "postgresql":
                database_failures += 1
            checks = record.get("Checks", [])
            checks = [check for check in checks if isinstance(check, dict) and "Status" in check] if isinstance(checks, list) else []
            if checks:
                domains.add("availability")
                availability_failures += sum(check.get("Status") != 200 for check in checks if isinstance(check, dict))
            continue
        if isinstance(status, int) and 100 <= status <= 599:
            statuses[status] += 1
            service_statuses[service][status] += 1
        if isinstance(duration, (int, float)) and math.isfinite(duration) and 0 <= duration <= 3600000:
            latency.append(duration)
    count = sum(statuses.values())
    errors = sum(value for status, value in statuses.items() if status >= 500)
    p95 = sorted(latency)[math.ceil(len(latency) * .95) - 1] if latency else None
    active = set()
    if availability_failures:
        active.add("availability_review")
    if database_failures:
        active.add("database_failure_review")
    if ((len(timeout_samples) > 1 and timeout_samples[-1] > timeout_samples[0]) or
            (database.get("Maximum", 0) > 0 and database.get("Used", 0) >= database["Maximum"] and database.get("PendingRentals", 0) > 0)):
        active.add("pool_pressure_review")
    if count >= limits["minimum_requests"]:
        domains.add("http")
    if count >= limits["minimum_requests"] and errors / count >= limits["error_rate"]:
        active.add("sustained_error_rate_review")
    if len(latency) >= limits["minimum_requests"] and p95 > limits["p95_ms"]:
        active.add("sustained_latency_review")
    if count >= limits["minimum_requests"] and sum(statuses[s] for s in (401, 403, 429)) >= limits["security_rejections"]:
        active.add("security_rejection_review")
    if invalid_signatures >= limits["security_rejections"]:
        domains.add("http")
        active.add("invalid_signature_review")
    if upload_failures >= limits["upload_failures"]:
        active.add("upload_failure_review")
    if scanner_failures >= limits["scanner_failures"]:
        active.add("scanner_failure_review")
    if worker_failures >= limits["worker_failures"]:
        active.add("worker_failure_review")
    if payment_failures >= limits["worker_failures"]:
        active.add("payment_reconciliation_review")
    if resources.get("WorkingSetBytes", 0) >= limits["memory_bytes"]:
        domains.add("resources")
        active.add("memory_pressure_review")
    elif "WorkingSetBytes" in resources:
        domains.add("resources")
    # Existing SQL requires completed_at > now()-120seconds: equality is stale.
    if snapshot_age is not None and snapshot_age >= 120:
        active.add("matching_staleness_review")
    if matching_unavailable:
        active.add("matching_unavailable_review")
    return {"observed_requests": count, "error_count": errors, "error_rate": errors / count if count else None,
            "p95_ms": p95, "status_counts": dict(statuses), "database_failure_events": database_failures,
            "availability_failures": availability_failures, "active_reviews": sorted(active),
            "authentication_rejections": statuses.get(401, 0), "authorization_rejections": statuses.get(403, 0),
            "upload_failure_events": upload_failures, "analytics_cache_observations": dict(cache),
            "service_status_counts": {name: dict(values) for name, values in service_statuses.items()},
            "observed_domains": sorted(domains), "matching_cycle_outcomes": dict(cycles),
            "last_observed_snapshot_age_seconds": snapshot_age, "matching_503_observations": matching_unavailable,
            "scanner_failure_events": scanner_failures, "worker_failure_events": worker_failures,
            "scanner_state": scanner_state,
            "invalid_signature_events": invalid_signatures,
            "payment_failure_events": payment_failures,
            "count_scope": "Service request observations, not unique user actions; snapshot age uses the last observed committed cycle, not a fresh database read.",
            "database_latest_cumulative_observations": database or None,
            "process_latest_observations": resources or None,
            "new_reviews": sorted(active - (set(previous) & RULES.keys())),
            "recovered_reviews": sorted(condition for condition in (set(previous) & RULES.keys()) - active if RULES[condition][1] in domains),
            "delivery": "Not sent; local review only. Central alert delivery remains unverified."}


RULES = {
    "availability_review": ("critical", "availability"), "database_failure_review": ("critical", "database"),
    "pool_pressure_review": ("warning", "database"), "sustained_error_rate_review": ("critical", "http"),
    "sustained_latency_review": ("warning", "http"), "security_rejection_review": ("warning", "http"),
    "invalid_signature_review": ("warning", "http"), "upload_failure_review": ("warning", "http"),
    "scanner_failure_review": ("critical", "scanner"), "worker_failure_review": ("critical", "worker"),
    "payment_reconciliation_review": ("critical", "worker"),
    "matching_staleness_review": ("critical", "matching"), "matching_unavailable_review": ("warning", "http"),
    "memory_pressure_review": ("warning", "resources"),
}


class LocalAlertEvaluator:
    """Process-local, thread-safe bounded state. No sender, poller or database queries.

    A supplied sink is a local operator-owned callable; external integrations need
    separate approval. Sink errors cannot crash evaluation or expose their text.
    """
    def __init__(self, thresholds=None, clock=time.monotonic):
        self.thresholds = policy(thresholds)
        self.clock = clock
        self.lock = Lock()
        self.states = {}
        self.history = deque(maxlen=64)
        self.last_clock = None

    def evaluate(self, summary, sink=None):
        events = []
        with self.lock:
            now = self.clock()
            if not isinstance(now, (int, float)) or not math.isfinite(now) or now < 0 or (self.last_clock is not None and now < self.last_clock):
                raise ValueError("Finite monotonic alert clock required")
            self.last_clock = now
            active = set(summary.get("active_reviews", ())) & RULES.keys()
            observed = set(summary.get("observed_domains", ()))
            for condition, (severity, domain) in RULES.items():
                previous = self.states.get(condition)
                triggered = condition in active
                if not triggered and domain not in observed:
                    continue  # Missing evidence is not a recovery.
                transition = ("opened" if previous is None or not previous[0] else "reminder") if triggered else "recovered"
                if not triggered and (previous is None or not previous[0]):
                    continue
                if triggered and previous is not None and now - previous[1] < self.thresholds["cooldown_seconds"]:
                    continue
                self.states[condition] = (triggered, now)
                event = {"condition": condition, "severity": severity, "transition": transition, "at_monotonic_seconds": now,
                         "delivery": "local_only" if sink is None else "pending"}
                self.history.append(event)
                events.append(event)
        for event in events:
            if sink is not None:
                try:
                    sink(dict(event))
                    outcome = "local_sink_accepted"
                except Exception:  # Notification failure is telemetry, never an application failure.
                    outcome = "local_sink_failed"
                with self.lock:
                    event["delivery"] = outcome
        return [dict(event) for event in events]


if __name__ == "__main__":
    import argparse
    from pathlib import Path
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("log")
    parser.add_argument("--thresholds", help="Optional <=16KiB JSON object of documented provisional thresholds")
    args = parser.parse_args()
    overrides = None
    if args.thresholds:
        config = Path(args.thresholds)
        if config.stat().st_size > 16384:
            raise SystemExit("Threshold configuration exceeds16KiB")
        overrides = json.loads(config.read_text(encoding="utf-8-sig"))
        if not isinstance(overrides, dict):
            raise SystemExit("Threshold object required")
        policy(overrides)
    path = Path(args.log)
    if path.stat().st_size > 16 * 1024 * 1024:
        raise SystemExit("Input log exceeds16MiB; export a bounded window")
    records = []
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        offset = line.find("{")
        if offset < 0:
            continue
        try:
            value = json.loads(line[offset:])
            if isinstance(value, dict):
                if len(records) >= 10000:
                    raise SystemExit("Review at most10000 telemetry records")
                records.append(value)
        except json.JSONDecodeError:
            continue
    summary = summarize(records, thresholds=overrides)
    summary["local_alert_events"] = LocalAlertEvaluator(overrides).evaluate(summary)
    print(json.dumps(summary, indent=2))
