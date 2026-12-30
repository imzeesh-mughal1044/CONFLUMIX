"""Bounded local telemetry aggregation. No destination/network/notification."""
import json
import math
from collections import Counter


def summarize(records, previous=()):
    if len(records) > 10000:
        raise ValueError("Review at most10000 telemetry records")
    latency, statuses, database_failures, availability_failures = [], Counter(), 0, 0
    cache, database, resources = Counter(), {}, {}
    timeout_samples, upload_failures = [], 0
    for record in records:
        # Accept only known structured emitters; never return messages/payloads.
        if record.get("Category") == "Conflumix.Api.Requests":
            state = record.get("State", {})
            status, duration = state.get("StatusCode"), state.get("ElapsedMs")
            if (state.get("Method") in {"POST", "PUT", "PATCH"} and isinstance(status, int) and status >= 400
                    and any(part in str(state.get("Route", "")) for part in ["/photo", "/upload", "/media", "/documents", "/attachments"])):
                upload_failures += 1
        elif record.get("event") == "analytics_request":
            status, duration = record.get("status"), record.get("elapsed_ms")
            cache_state = record.get("computation_cache")
            if cache_state in {"hit", "miss", "coalesced", "not_eligible"}:
                cache[cache_state] += 1
        else:
            if record.get("Category") == "Conflumix.Api.DatabasePoolTelemetry":
                state = record.get("State", {})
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
            if record.get("Category") == "Conflumix.Api.UnhandledException" and record.get("State", {}).get("SqlState"):
                database_failures += 1
            elif record.get("State", {}).get("Dependency") == "postgresql":
                database_failures += 1
            availability_failures += sum(check.get("Status") != 200 for check in record.get("Checks", []))
            continue
        if isinstance(status, int) and 100 <= status <= 599:
            statuses[status] += 1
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
    if count >= 20 and errors / count >= .05:
        active.add("sustained_error_rate_review")
    if len(latency) >= 20 and p95 > 2000:
        active.add("sustained_latency_review")
    return {"observed_requests": count, "error_count": errors, "error_rate": errors / count if count else None,
            "p95_ms": p95, "status_counts": dict(statuses), "database_failure_events": database_failures,
            "availability_failures": availability_failures, "active_reviews": sorted(active),
            "authentication_rejections": statuses.get(401, 0), "authorization_rejections": statuses.get(403, 0),
            "upload_failure_events": upload_failures, "analytics_cache_observations": dict(cache),
            "database_latest_cumulative_observations": database or None,
            "process_latest_observations": resources or None,
            "new_reviews": sorted(active - set(previous)), "recovered_reviews": sorted(set(previous) - active),
            "delivery": "Not sent; local review only. Central alert delivery remains unverified."}


if __name__ == "__main__":
    import sys
    from pathlib import Path
    path = Path(sys.argv[1])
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
                records.append(value)
        except json.JSONDecodeError:
            continue
    print(json.dumps(summarize(records), indent=2))
