"""Two simultaneous confirmations on one demo product; retain only a disabled winner."""
import concurrent.futures
import json
import sys
import uuid
from datetime import datetime, timedelta, timezone
from pathlib import Path

DEMO = Path(__file__).resolve().parents[2].with_name("CONFLUMIX-DEMO")
sys.path.insert(0, str(DEMO / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402

ROOT = "/api/seller/trove/promotions"


def main():
    client = Client().login()
    manifest_path = DEMO / "manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    target = manifest["be_npm_06_demonstration_promotions"][1]["product_id"]
    day = datetime.now(timezone(timedelta(hours=5))).date()
    proposals = []
    for suffix in ("A", "B"):
        body = {"id": str(uuid.uuid5(uuid.NAMESPACE_URL, "conflumix:be-npm-06:concurrent:" + suffix)),
                "version": 1, "name": "[BE-NPM-06 DEMO] Concurrent " + suffix,
                "discountType": "percentage", "discountValue": 5, "productIds": [target],
                "categoryIds": [], "startDate": day.isoformat(),
                "endDate": (day + timedelta(days=2)).isoformat(), "enabled": True}
        preview = client.api_ok(ROOT + "/preview", method="POST", json_body=body)
        assert preview["canConfirm"] and not preview["conflicts"]
        proposals.append({**body, "previewToken": preview["previewToken"]})

    def submit(body):
        worker = Client(client.env, min_interval=0)
        worker.access_token = client.access_token
        try:
            row = worker.api_ok(ROOT, method="POST", json_body=body)
            return "created", row["id"]
        except ApiError as error:
            return "rejected", error.status

    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
        outcomes = list(executor.map(submit, proposals))
    assert sorted(state for state, _ in outcomes) == ["created", "rejected"], outcomes
    assert next(value for state, value in outcomes if state == "rejected") == 409, outcomes
    winner = next(value for state, value in outcomes if state == "created")
    row = client.api_ok(ROOT + "/" + winner)
    cancelled = client.api_ok(ROOT + "/" + winner + "/cancel", method="POST", json_body={"version": row["version"]})
    assert cancelled["promotion"]["status"] == "disabled"
    manifest["be_npm_06_demonstration_promotions"].append(
        {"id": winner, "product_id": target, "type": "percentage", "status": "disabled", "purpose": "concurrent confirmation test"})
    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS concurrent confirmation: one created, one 409; winner deactivated and recorded")


if __name__ == "__main__":
    main()
