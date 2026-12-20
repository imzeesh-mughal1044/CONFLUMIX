"""Actual public analytical pipelines + private-route authentication denials.
Does not impersonate signed-in users or claim seller-workspace acceptance.
"""
import json
import urllib.request
import urllib.error
from pathlib import Path

BASE = "http://127.0.0.1:5000"
results = []


def read(path, expected=(200,)):
    try:
        with urllib.request.urlopen(BASE + path, timeout=35) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    assert status in expected, (path, status)
    payload = json.loads(raw) if raw else {}
    state = payload.get("state", payload.get("status")) if isinstance(payload, dict) else None
    assert state not in ("service_unavailable", "unavailable"), (path, state)
    results.append({"path": path, "status": status, "state": state})
    return payload


read("/api/analytics/trove/browse")
products = read("/api/trove/discovery?pageSize=1")
if products["items"]:
    read("/api/analytics/trove/products/" + products["items"][0]["id"])
reuse = read("/api/reuse/discovery?pageSize=1")
assert reuse["analysis"].get("status") not in ("service_unavailable", "unavailable")
if reuse["items"]:
    benchmark = read("/api/reuse/listings/" + reuse["items"][0]["id"] + "/benchmark")
    assert benchmark.get("analysis", {}).get("status") not in ("service_unavailable", "unavailable")
read("/api/tasks/discovery/analytics")
read("/api/haven/resources/analytics")
progress = read("/api/haven/needs/6af9ff68-1c1d-446c-adfd-f617d98b70fc/analytics", (200, 404))
if progress.get("state") == "ready":
    assert isinstance(progress.get("receiptCount"), int)
    assert progress.get("completedHandoverCount") is None
for path in (
    "/api/account/analytics",
    "/api/seller/trove/dashboard/analytics",
    "/api/seller/trove/orders/analytics",
    "/api/seller/trove/returns/analytics",
    "/api/seller/trove/insights",
    "/api/seller/reuse/listings/analytics",
    "/api/tasks/analytics/marketplace",
    "/api/tasks/analytics/proposals",
    "/api/tasks/analytics/payments",
    "/api/tasks/mine/analytics",
    "/api/haven/organization/analytics",
    "/api/haven/organization/needs/6af9ff68-1c1d-446c-adfd-f617d98b70fc/analytics",
    "/api/haven/matching/analytics",
    "/api/haven/contributions/claims/analytics",
):
    read(path, (401,))
out = Path(__file__).resolve().parents[2] / "tmp/system-analytics-verification-20261220/public-route-results.json"
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(json.dumps({"boundary": "Actual public HTTP analytical reads and anonymous private-route denials; not authenticated seller tests", "results": results}, indent=2), encoding="utf-8")
print(f"PASS {len(results)} analytical HTTP/public/privacy cases; no business writes")
