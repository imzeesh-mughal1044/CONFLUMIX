"""Authenticated read-only checks using the sibling CONFLUMIX-DEMO CSV fixtures."""
from __future__ import annotations

import csv
import sys
import uuid
from pathlib import Path

DEMO = Path(__file__).resolve().parents[2].with_name("CONFLUMIX-DEMO")
sys.path.insert(0, str(DEMO / "scripts"))
from conflumix_demo import Client, flatten_taxonomy  # noqa: E402


def rows(name: str) -> list[dict[str, str]]:
    with (DEMO / "imports" / name).open(encoding="utf-8-sig", newline="") as handle:
        return list(csv.DictReader(handle))


def main() -> None:
    client = Client().login()
    assert client.me()["sellerAccess"]["hasSellerWorkspace"]
    catalogue = client.api_ok("/api/seller/trove/products?pageSize=100")
    history = client.api_ok("/api/seller/trove/products/bulk/history")
    print(f"PASS authenticated catalogue={len(catalogue)} history={len(history)}")

    title = rows("06_minimal_draft_products.csv")[0]["Product Name"]
    minimal = {"operationId": str(uuid.uuid4()), "rows": [{"rowNumber": 2,
        "title": title, "description": "", "price": None, "quantity": None,
        "sku": None, "categoryId": None, "attributes": []}]}
    result = client.api_ok("/api/seller/trove/transfers/imports/preview",
                           method="POST", json_body=minimal)
    assert result["ready"] == 1 and result["invalid"] == 0, result
    print("PASS title-only CSV preview with absent price, quantity and category")

    taxonomy = flatten_taxonomy(client.category_configuration()["taxonomy"])
    category_ids = {item["name"]: item["id"] for item in taxonomy}
    smartphone = category_ids["Smartphones"]
    feature_phone = category_ids["Feature Phones"]
    brand = next(item for item in client.effective_attributes(smartphone)
                 if item["label"] == "Brand" and item["source"] == "standard")
    source = rows("03_missing_values_products.csv")
    first, missing = source[0], source[6]
    mapped = {"operationId": str(uuid.uuid4()), "imputeMissingPrice": True,
        "imputeMissingQuantity": True, "rows": [
            {"rowNumber": 2, "title": first["Title"], "description": first["Description"],
             "price": int(first["Price"]), "quantity": int(first["Quantity"]),
             "sku": first["SKU"], "categoryId": smartphone,
             "attributes": [{"standardAttributeId": brand["id"],
                             "customAttributeId": None, "value": first["Brand"]}]},
            {"rowNumber": 8, "title": missing["Title"], "description": missing["Description"],
             "price": None, "quantity": None, "sku": missing["SKU"],
             "categoryId": feature_phone, "attributes": []}]}
    result = client.api_ok("/api/seller/trove/transfers/imports/preview",
                           method="POST", json_body=mapped)
    assert result["ready"] == 2 and {item["field"] for item in result["imputation"]} == {
        "price", "quantity"}, result
    print("PASS mapped Brand and authorized median imputation preview")

    invalid = rows("04_invalid_values_products.csv")[0]
    bad = {"operationId": str(uuid.uuid4()), "rows": [{"rowNumber": 2,
        "title": invalid["Title"], "description": invalid["Description"],
        "price": int(invalid["Price"]), "quantity": int(invalid["Quantity"]),
        "sku": invalid["SKU"], "categoryId": smartphone, "attributes": []}]}
    assert client.api_ok("/api/seller/trove/transfers/imports/preview",
                         method="POST", json_body=bad)["invalid"] == 1
    duplicate = rows("05_duplicate_products.csv")
    dup = {"operationId": str(uuid.uuid4()), "rows": [
        {"rowNumber": index + 2, "title": row["Title"], "description": row["Description"],
         "price": int(row["Price"]), "quantity": int(row["Quantity"]),
         "sku": row["SKU"], "categoryId": feature_phone, "attributes": []}
        for index, row in enumerate(duplicate[:3])]}
    assert client.api_ok("/api/seller/trove/transfers/imports/preview",
                         method="POST", json_body=dup)["duplicates"] == 1
    print("PASS invalid and duplicate CSV previews")

    demo = [item for item in catalogue if (item.get("sku") or "").startswith("DEMO-TROVE-")
            and item["status"] == "published" and item["price"] is not None]
    assert len(demo) >= 2
    selected = demo[:2]
    bulk = {"operation": "set_price", "productIds": [item["id"] for item in selected],
            "value": 1, "adjustment": "increase_percent",
            "versions": {item["id"]: item["version"] for item in selected}}
    result = client.api_ok("/api/seller/trove/products/bulk/preview",
                           method="POST", json_body=bulk)
    assert result["eligible"] == 2 and result["readOnly"]
    print("PASS multi-product relative-price bulk preview")

    status, csv_bytes, _ = client.api("/api/seller/trove/transfers/exports/products.csv?status=published")
    assert status == 200
    exported = list(csv.DictReader(csv_bytes.decode("utf-8-sig").splitlines()))
    assert exported and all(row["Status"] == "published" for row in exported)
    print(f"PASS owner-scoped CSV export rows={len(exported)}")
    print("BE_NPM_05_READ_ONLY_PASS")


if __name__ == "__main__":
    main()
