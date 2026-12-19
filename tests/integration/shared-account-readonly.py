"""Anonymous and read-only acceptance. Never submits credentials, payments or business writes."""
import json
from pathlib import Path
import httpx

client = httpx.Client(base_url="http://localhost:5000", timeout=30, trust_env=False)
checks = []
def check(condition, label):
    assert condition, label
    checks.append(label)
    print("PASS", label, flush=True)

for path in ["/health", "/health/db"]:
    response = client.get(path)
    check(response.status_code == 200, "Healthy " + path)
for path in ["/api/account/profile", "/api/account/profile/photo", "/api/account/addresses", "/api/account/activity", "/api/account/transactions", "/api/account/reviews", "/api/account/summary", "/api/account/analytics", "/api/notifications", "/api/notifications/counts"]:
    check(client.get(path).status_code == 401, "Anonymous denial " + path)
for path in ["/api/account/profile", "/api/account/addresses/00000000-0000-0000-0000-000000000000"]:
    check(client.put(path, json={}).status_code == 401, "Anonymous update denial " + path)
check(client.delete("/api/account/profile/photo").status_code == 401, "Anonymous photograph removal denied")
check(client.post("/api/account/profile/photo", files={"file": ("invalid.svg", b"<svg/>", "image/svg+xml")}).status_code == 401, "Anonymous upload denied before processing")
for path in ["/api/trove/discovery?pageSize=1", "/api/reuse/discovery?pageSize=1", "/api/haven/needs/options", "/api/haven/needs?pageSize=1"]:
    response = client.get(path)
    check(response.status_code == 200, "Existing public API " + path + " HTTP " + str(response.status_code))
response = client.get("/api/users/00000000-0000-0000-0000-000000000000")
check(response.status_code == 404, "Unknown public account is unavailable")
analytics = httpx.get("http://127.0.0.1:8000/health", timeout=10, trust_env=False)
check(analytics.status_code == 200, "Analytics healthy")
Path("tmp/shared-testing").mkdir(parents=True, exist_ok=True)
Path("tmp/shared-testing/readonly-results.json").write_text(json.dumps({"checks": checks, "authenticated": "Unavailable: approved demo directory not available"}, indent=2))
print(f"{len(checks)} anonymous/read-only checks passed; no authenticated write or ownership acceptance claimed.")
