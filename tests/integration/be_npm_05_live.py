"""Bounded, authenticated BE-NPM-05 acceptance test; retains up to three demo drafts."""
from __future__ import annotations

import csv
import sys
import uuid
from pathlib import Path

DEMO = Path(__file__).resolve().parents[2].with_name("CONFLUMIX-DEMO")
sys.path.insert(0, str(DEMO / "scripts"))
from conflumix_demo import ApiError, Client, flatten_taxonomy  # noqa: E402


def fixture(name):
    with (DEMO / "imports" / name).open(encoding="utf-8-sig", newline="") as handle:
        return list(csv.DictReader(handle))


def stable_id(name):
    return str(uuid.uuid5(uuid.NAMESPACE_URL, "conflumix:be-npm-05:acceptance:" + name))


def call(client, path, body):
    return client.api_ok(path, method="POST", json_body=body)


def main():
    client = Client().login()
    assert client.me()["sellerAccess"]["hasSellerWorkspace"]
    products = client.api_ok("/api/seller/trove/products?pageSize=100")
    assert len(products) >= 2
    print("PASS authenticated seller and catalogue")

    minimal_row = fixture("06_minimal_draft_products.csv")[0]
    minimal = {"operationId": stable_id("minimal"), "rows": [{"rowNumber": 2,
        "title": "[BE-NPM-05 DEMO] " + minimal_row["Product Name"], "description": "",
        "price": None, "quantity": None, "sku": None, "categoryId": None, "attributes": []}]}

    taxonomy = flatten_taxonomy(client.category_configuration()["taxonomy"])
    categories = {item["name"]: item["id"] for item in taxonomy}
    smartphone, feature = categories["Smartphones"], categories["Feature Phones"]
    brand = next(item for item in client.effective_attributes(smartphone)
                 if item["label"] == "Brand" and item["source"] == "standard")
    source = fixture("03_missing_values_products.csv")
    first, missing = source[0], source[6]
    mapped = {"operationId": stable_id("imputed-mapped"), "imputeMissingPrice": True,
        "imputeMissingQuantity": True, "rows": [
            {"rowNumber": 2, "title": "[BE-NPM-05 DEMO] " + first["Title"],
             "description": first["Description"], "price": int(first["Price"]),
             "quantity": int(first["Quantity"]), "sku": first["SKU"],
             "categoryId": smartphone, "attributes": [{"standardAttributeId": brand["id"],
                 "customAttributeId": None, "value": first["Brand"]}]},
            {"rowNumber": 8, "title": "[BE-NPM-05 DEMO] " + missing["Title"],
             "description": missing["Description"], "price": None, "quantity": None,
             "sku": missing["SKU"], "categoryId": feature, "attributes": []}]}

    created = []
    for request, expected in ((minimal, 1), (mapped, 2)):
        preview = call(client, "/api/seller/trove/transfers/imports/preview", request)
        assert preview["ready"] == expected or preview["duplicates"] == expected, preview
        result = call(client, "/api/seller/trove/transfers/imports/execute", request)
        assert len(result["createdIds"]) == expected and not result["skipped"], result
        replay = call(client, "/api/seller/trove/transfers/imports/execute", request)
        assert replay["alreadyExecuted"] and replay["createdIds"] == result["createdIds"], replay
        created.extend(result["createdIds"])
    assert len(set(created)) == 3
    print("PASS three persistent drafts, import replay/idempotency and no duplicate creation")

    detail = [client.api_ok(f"/api/seller/trove/products/{item}") for item in created]
    assert all(item["status"] == "draft" for item in detail)
    assert detail[0]["price"] is None and detail[0]["quantity"] is None
    assert detail[1]["price"] is not None and detail[2]["price"] is not None
    assert detail[2]["quantity"] is not None
    assert any(attr["label"] == "Brand" for attr in detail[1]["attributes"])
    print("PASS nullable fields, authorized imputation and typed Brand persisted")

    demo = [item for item in products if (item.get("sku") or "").startswith("DEMO-TROVE-")
            and item["status"] == "published" and item["price"] is not None][:2]
    assert len(demo) == 2
    before = {item["id"]: item["price"] for item in demo}
    bulk_id, rollback_id = stable_id("relative-price"), stable_id("relative-price-rollback")
    bulk = {"operationId": bulk_id, "operation": "set_price", "adjustment": "increase_percent",
            "value": 1, "productIds": list(before),
            "versions": {item["id"]: item["version"] for item in demo}}
    history_path = "/api/seller/trove/products/bulk/history"
    history = client.api_ok(history_path)
    executed = any(item["operationId"] == bulk_id for item in history)
    previously_rolled_back = any(item["operationId"] == bulk_id and item["rolledBack"] for item in history)
    if not executed:
        preview = call(client, "/api/seller/trove/products/bulk/preview", bulk)
        assert preview["eligible"] == 2, preview
        outcome = call(client, "/api/seller/trove/products/bulk/execute", bulk)
        assert outcome["changed"] == 2 and not outcome["alreadyExecuted"], outcome
    try:
        replay = call(client, "/api/seller/trove/products/bulk/execute", bulk)
        assert replay["alreadyExecuted"] and replay["changed"] == 0, replay
        after = {item: client.api_ok(f"/api/seller/trove/products/{item}")["price"] for item in before}
        if not previously_rolled_back:
            assert all(after[item] > before[item] for item in before), (before, after)
        history = client.api_ok(history_path)
        assert any(item["operationId"] == bulk_id and item["changed"] == 2 for item in history)
        print("PASS relative-price execution, history and duplicate execution protection")
    finally:
        rollback = call(client, f"/api/seller/trove/products/bulk/{bulk_id}/rollback",
                        {"rollbackOperationId": rollback_id})
        assert rollback["restored"] == 2, rollback
    replay = call(client, f"/api/seller/trove/products/bulk/{bulk_id}/rollback",
                  {"rollbackOperationId": rollback_id})
    assert replay["alreadyExecuted"] and replay["restored"] == 2, replay
    try:
        call(client, f"/api/seller/trove/products/bulk/{bulk_id}/rollback",
             {"rollbackOperationId": stable_id("second-rollback")})
    except ApiError as error:
        assert error.status == 409, error.status
    else:
        raise AssertionError("A second rollback must be rejected")
    restored = {item: client.api_ok(f"/api/seller/trove/products/{item}")["price"] for item in before}
    assert restored == before, (before, restored)
    print("PASS rollback, exact price restoration and duplicate rollback protection")

    status, content, _ = client.api("/api/seller/trove/transfers/exports/products.csv?status=draft")
    assert status == 200
    exported = list(csv.DictReader(content.decode("utf-8-sig").splitlines()))
    assert set(created).issubset({row["ID"] for row in exported})
    print("PASS persisted draft CSV export")
    print("CREATED_IDS=" + ",".join(created))
    print("IMPORT_OPERATION_IDS=" + minimal["operationId"] + "," + mapped["operationId"])
    print("BULK_OPERATION_ID=" + bulk_id)
    print("ROLLBACK_OPERATION_ID=" + rollback_id)
    print("BE_NPM_05_LIVE_PASS")


if __name__ == "__main__":
    main()
