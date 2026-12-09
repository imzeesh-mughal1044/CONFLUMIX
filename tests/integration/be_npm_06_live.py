"""Bounded BE-NPM-06 live acceptance using the private demo account configuration.

Creates at most two clearly tagged promotions on existing demo products. No secrets print.
"""
from __future__ import annotations

import json
import sys
import uuid
from datetime import datetime, timedelta, timezone
from pathlib import Path

DEMO = Path(__file__).resolve().parents[2].with_name("CONFLUMIX-DEMO")
sys.path.insert(0, str(DEMO / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402

ROOT = "/api/seller/trove/promotions"
TODAY = datetime.now(timezone(timedelta(hours=5))).date()


def post(client, path, body):
    return client.api_ok(path, method="POST", json_body=body)


def main():
    client = Client().login()
    products = client.api_ok("/api/seller/trove/products?pageSize=100")
    demos = [p for p in products if (p.get("sku") or "").startswith("DEMO-TROVE-")
             and p["status"] == "published" and p.get("price") and p["price"] > 1000][:2]
    assert len(demos) == 2, "Two existing published demo products required"
    before = {p["id"]: p["price"] for p in demos}
    ids = [str(uuid.uuid5(uuid.NAMESPACE_URL, f"conflumix:be-npm-06:{name}")) for name in ("percent", "fixed")]
    active = {"id": ids[0], "version": 1, "name": "[BE-NPM-06 DEMO] Percentage",
              "discountType": "percentage", "discountValue": 10, "productIds": [demos[0]["id"]],
              "categoryIds": [], "startDate": TODAY.isoformat(),
              "endDate": (TODAY + timedelta(days=7)).isoformat(), "enabled": True}
    scheduled = {"id": ids[1], "version": 1, "name": "[BE-NPM-06 DEMO] Fixed scheduled",
                 "discountType": "fixed", "discountValue": 100, "productIds": [demos[1]["id"]],
                 "categoryIds": [], "startDate": (TODAY + timedelta(days=2)).isoformat(),
                 "endDate": (TODAY + timedelta(days=9)).isoformat(), "enabled": True}
    for value in (active, scheduled):
        preview = post(client, ROOT + "/preview", value)
        assert preview["canConfirm"] and len(preview["items"]) == 1 and not preview["conflicts"]
        item = preview["items"][0]
        expected = round(item["originalPrice"] * .9) if value["discountType"] == "percentage" else round(item["originalPrice"] - 100)
        assert item["discountedPrice"] == expected, (item, expected)
        confirmed = post(client, ROOT, {**value, "previewToken": preview["previewToken"]})
        assert confirmed.get("id") == value["id"] or confirmed.get("promotion", {}).get("id") == value["id"]
        again = post(client, ROOT, {**value, "previewToken": preview["previewToken"]})
        assert again.get("alreadyCreated") is True
        persisted = client.api_ok(ROOT + "/" + value["id"])
        assert persisted["id"] == value["id"]
        print("PASS preview, create, idempotency and persistence:", value["discountType"])

    conflict = {**active, "id": str(uuid.uuid4()), "name": "[BE-NPM-06 DEMO] Rejected overlap"}
    conflict_preview = post(client, ROOT + "/preview", conflict)
    assert conflict_preview["conflicts"] and not conflict_preview["canConfirm"]
    try:
        post(client, ROOT, {**conflict, "previewToken": conflict_preview["previewToken"]})
        raise AssertionError("Overlap was accepted")
    except ApiError as error:
        assert error.status == 409, error
    print("PASS overlapping promotion rejected")

    fixed = client.api_ok(ROOT + "/" + ids[1])
    cancelled = post(client, ROOT + "/" + ids[1] + "/cancel", {"version": fixed["version"]})
    assert cancelled["promotion"]["status"] == "disabled"
    assert post(client, ROOT + "/" + ids[1] + "/cancel", {"version": fixed["version"]})["alreadyCancelled"]
    print("PASS deactivation and replay protection")

    catalogue = client.api_ok("/api/trove/products")
    rows = catalogue.get("items", catalogue) if isinstance(catalogue, dict) else catalogue
    first = next(p for p in rows if p["id"] == demos[0]["id"])
    second = next(p for p in rows if p["id"] == demos[1]["id"])
    assert first["originalPrice"] == before[demos[0]["id"]] and first["price"] < first["originalPrice"]
    assert second["price"] == before[demos[1]["id"]]
    owned = client.api_ok("/api/seller/trove/products?pageSize=100")
    assert {p["id"]: p["price"] for p in owned if p["id"] in before} == before
    analytics = client.api_ok(ROOT + "/analytics")
    assert analytics["summary"]["total"] >= 2 and analytics["summary"]["active"] >= 1
    print("PASS public effective price, unchanged base prices and analytics")

    manifest_path = DEMO / "manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    manifest["be_npm_06_demonstration_promotions"] = [
        {"id": ids[0], "product_id": demos[0]["id"], "type": "percentage", "status": "active"},
        {"id": ids[1], "product_id": demos[1]["id"], "type": "fixed", "status": "disabled"},
    ]
    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print("PASS demo manifest updated")


if __name__ == "__main__":
    main()
