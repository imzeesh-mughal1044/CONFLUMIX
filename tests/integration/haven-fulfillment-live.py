"""Bounded two-account BE-DON-09/10 acceptance; never invokes payments or refunds.

Prepare a temporary organization only when the approved second account has none.
The MCP fixture/cleanup steps use the recorded manifest. No credentials are printed.
"""
import json
import sys
import time
import uuid
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

sys.path.insert(0, "F:/CONFLUMIX-DEMO/scripts")
from conflumix_demo import Client, load_env, ApiError

MANIFEST = Path(".tmp/haven-final/live-manifest.json")
if MANIFEST.exists() and json.loads(MANIFEST.read_text(encoding="utf-8-sig")).get("cleanup", {}).get("completed"):
    raise SystemExit("Acceptance fixtures were cleaned up. Do not replay this completed fixture session.")
base = load_env()
secondary = {**base, **json.loads(Path("F:/CONFLUMIX-DEMO/relay/credentials.local.json").read_text())}


class SafeClient(Client):
    def api(self, path, **kwargs):
        assert not any(part in path for part in ("checkout", "safepay", "refund", "payment")), "No payment operations permitted"
        for attempt in range(3):
            try:
                result = super().api(path, **kwargs)
            except ApiError as error:
                result = (error.status, error.body, {})
            if result[0] != 503 or attempt == 2:
                return result
            print("RETRY transient hosted transport", flush=True)
            time.sleep(1)


donor = SafeClient(base, min_interval=1.1).login()
recipient = SafeClient(secondary, min_interval=1.1).login()


def save(m):
    MANIFEST.write_text(json.dumps(m, indent=2), encoding="utf-8")


if "--prepare" in sys.argv:
    assert not MANIFEST.exists(), "Review existing manifest; never duplicate fixtures"
    existing = recipient.api_ok("/api/haven/organization/me")
    assert existing["organization"] is None, "Existing genuine organization must remain unchanged"
    m = {"prefix": "HAVEN final bounded " + uuid.uuid4().hex[:10], "organization": None,
         "need": str(uuid.uuid4()), "resource": str(uuid.uuid4()), "claim": str(uuid.uuid4()),
         "allocation": str(uuid.uuid4()), "handover": None, "checks": [],
         "donor": "d530592b-28f3-4ac7-8ccf-696046df0bff", "recipient": "e4aaa47d-92e9-4e69-b3fb-4b3666074920"}
    save(m)
    profile = dict(name=m["prefix"], organizationType="ngo", mission="Bounded technical acceptance of receipt quantities",
                   description="Temporary automated acceptance organization, removed after testing.", email="haven-final@example.invalid",
                   phone="+923001234567", address="Synthetic acceptance office", city="Karachi", operationalArea="Karachi",
                   representative="Technical Acceptance", designation="Coordinator", beneficiaryGroups=["Technical test fixture"])
    result = recipient.api_ok("/api/haven/organization/me", method="PUT", json_body={"profile": profile, "version": 0, "complete": True})
    m["organization"] = result["id"]
    save(m)
    print("Temporary organization created; exact cleanup manifest saved. No genuine organization modified.")
    sys.exit(0)

m = json.loads(MANIFEST.read_text())


def check(ok, label):
    assert ok, label
    m["checks"].append(label)
    save(m)
    print("PASS", label, flush=True)


def action(client, scope, record, operation, body, expected=200):
    code, data, _ = client.api(f"/api/haven/fulfillment/{scope}/handovers/{record}/{operation}", method="POST", json_body=body)
    check(code == expected, operation + " HTTP " + str(code))
    return data


org_path = "/api/haven/fulfillment/organization"
donor_path = "/api/haven/fulfillment/donor"
records = recipient.api_ok(org_path + "/handovers")
check(any(r["allocationId"] == m["allocation"] for r in records["items"]), "Persisted approved allocation is participant-visible")
check(not any(r["allocationId"] == m["allocation"] for r in donor.api_ok("/api/haven/fulfillment/trove/handovers")["items"]), "Native resource excluded from TROVE workspace")
answer = action(recipient, "organization", m["allocation"], "start", {})
m["handover"] = answer["id"]
save(m)
h = m["handover"]
action(recipient, "organization", m["allocation"], "start", {})
action(donor, "organization", h, "ready", {"version": 1}, 404)
action(recipient, "organization", h, "propose", dict(version=1, method="organization_collection", scheduledAt="2027-01-25T10:00:00Z", location="Synthetic private acceptance site", contact="Synthetic contact", notes="Temporary test arrangement"))
action(recipient, "organization", h, "confirm", {"version": 2}, 409)
action(donor, "donor", h, "confirm", {"version": 2})
action(donor, "donor", h, "ready", {"version": 3})
action(donor, "donor", h, "dispatch", {"version": 4, "notes": "Synthetic manually recorded transfer"})
receipt = dict(version=5, quantity=8, requestId=str(uuid.uuid4()), confirmed=True, notes="Actual technical receipt fixture", conditionNotes="Synthetic condition accepted")
action(donor, "donor", h, "receive", receipt, 404)
action(recipient, "organization", h, "receive", {**receipt, "quantity": 13}, 409)
action(recipient, "organization", h, "receive", receipt)
with ThreadPoolExecutor(max_workers=4) as pool:
    results = list(pool.map(lambda _: recipient.api(org_path+f"/handovers/{h}/receive", method="POST", json_body=receipt), range(4)))
check(all(code == 200 and body.get("replayed") is True for code, body, _ in results), "Four concurrent receipt retries replay the single persisted event")
action(recipient, "organization", h, "receive", {**receipt, "version": 6, "quantity": 1}, 409)
impact = recipient.api_ok(org_path+"/analytics?needId="+m["need"])
n = next(r for r in impact["needProgress"] if r["id"] == m["need"])
check((n["received"], n["allocated"], n["outstandingAllocated"], n["remainingUnallocated"], n["fulfillmentPercentage"]) == (8, 12, 4, 8, 40), "Authorized SQL to Python analytics reproduce 20/12/8 example")
check(impact["kpis"]["confirmedFinancialMinor"] == 0, "Physical receipt creates no financial support")
own = donor.api_ok(donor_path+"/analytics?needId="+m["need"])
check(sum(r["received"] for r in own["receiptQuantities"]) == 8 and own["kpis"]["publishedNeeds"] == 0, "Contributor receipt analytics exclude organization-owned needs")
action(recipient, "organization", h, "receive", dict(version=6, quantity=4, requestId=str(uuid.uuid4()), confirmed=True, notes="Final technical receipt", conditionNotes="Accepted"))
record = next(r for r in recipient.api_ok(org_path+"/handovers")["items"] if r["id"] == h)
check(record["status"] == "completed" and record["receivedQuantity"] == 12 and record["outstandingQuantity"] == 0 and len(record["receipts"]) == 2, "Full allocation receipt completes once with two genuine persisted events")
action(recipient, "organization", h, "cancel", {"version": 7}, 409)
claim = recipient.api_ok("/api/haven/contributions/claims/"+m["claim"]+"?workspace=organization")
check(claim["claim"]["status"] == "completed" and claim["claim"]["receivedQuantity"] == 12, "Claim history and received quantity agree with handover")
check("Synthetic private" not in json.dumps(recipient.api_ok(org_path+"/analytics")), "Analytical response omits private handover location and contact")
m["verified"] = True
save(m)
print("Live acceptance complete. Fixtures must now be removed using exact guarded MCP cleanup.")
