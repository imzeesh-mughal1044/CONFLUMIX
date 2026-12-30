import json
import runpy
from pathlib import Path

summarize = runpy.run_path(str(Path(__file__).resolve().parents[2] / "scripts/Review-OperationalSignals.py"))["summarize"]
sample = {"event": "analytics_request", "status": 503, "elapsed_ms": 2500, "password": "fixture-must-not-appear"}
result = summarize([sample] * 20)
assert result["error_rate"] == 1 and result["p95_ms"] == 2500
assert result["active_reviews"] == ["sustained_error_rate_review", "sustained_latency_review"]
assert "fixture-must-not-appear" not in json.dumps(result)
assert summarize([sample])["active_reviews"] == []  # Do not mislabel one timing as sustained.
assert summarize([])["error_rate"] is None
healthy = {"event": "analytics_request", "status": 200, "elapsed_ms": 10}
assert len(summarize([healthy] * 20, result["active_reviews"])["recovered_reviews"]) == 2
assert summarize([{"Checks": [{"Status": "Unavailable"}]}])["active_reviews"] == ["availability_review"]
assert summarize([{"Category": "Conflumix.Api.Database"}])["database_failure_events"] == 1
assert summarize([{"Category": "Conflumix.Api.Requests", "State": {"StatusCode": 429, "ElapsedMs": 2}}])["status_counts"] == {429: 1}
try:
    summarize([sample] * 10001)
    raise AssertionError("Unbounded review accepted")
except ValueError:
    pass
observed = summarize([
    {"Category":"Conflumix.Api.DatabasePoolTelemetry","State":{"PoolTimeouts":2,"Used":4,"Maximum":4,"WorkingSetBytes":1234,"CpuSeconds":5,"Password":"must-not-escape"}},
    {"Category":"Conflumix.Api.DatabasePoolTelemetry","State":{"PoolTimeouts":3,"PendingRentals":1,"QueryCount":5,"QuerySeconds":0.5,"AcquisitionCount":6,"AcquireSeconds":1}},
    {"Category":"Conflumix.Api.Requests","State":{"StatusCode":413,"ElapsedMs":3,"Method":"POST","Route":"/api/account/profile/photo"}},
    {"event":"analytics_request","status":200,"elapsed_ms":1,"computation_cache":"hit"},
    {"event":"analytics_request","status":200,"elapsed_ms":2,"computation_cache":"miss"},
])
assert observed["active_reviews"] == ["pool_pressure_review"]
assert observed["analytics_cache_observations"] == {"hit":1,"miss":1}
assert observed["database_latest_cumulative_observations"]["QueryCount"] == 5
assert observed["database_latest_cumulative_observations"]["AcquireSeconds"] == 1
assert observed["upload_failure_events"] == 1 and observed["process_latest_observations"]["WorkingSetBytes"] == 1234
assert "must-not-escape" not in json.dumps(observed)
assert summarize([])["database_latest_cumulative_observations"] is None
assert summarize([{"Category":"Conflumix.Api.DatabasePoolTelemetry","State":{"PoolTimeouts":100}}])["active_reviews"] == []
print("PASS:18 bounded operational aggregation, threshold, pool, query/acquisition, cache, recovery and privacy assertions; no external alert sent.")
