"""Authenticated read/write guardrail checks on the tagged BE-NPM-06 demo offer."""
import json
import sys
from pathlib import Path

DEMO = Path(__file__).resolve().parents[2].with_name("CONFLUMIX-DEMO")
sys.path.insert(0, str(DEMO / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402

ROOT = "/api/seller/trove/promotions"


def rejected(client, path, body, expected):
    try:
        client.api_ok(path, method="POST", json_body=body)
    except ApiError as error:
        assert error.status == expected, (error.status, error.message)
        return
    raise AssertionError("Expected rejection")


def main():
    client = Client().login()
    promo_id = json.loads((DEMO / "manifest.json").read_text(encoding="utf-8"))["be_npm_06_demonstration_promotions"][0]["id"]
    row = client.api_ok(ROOT + "/" + promo_id)
    base = {key: row[key] for key in ("id", "version", "name", "discountType", "discountValue", "productIds",
                                  "categoryIds", "startDate", "endDate", "enabled")}
    rejected(client, ROOT + "/preview", {**base, "discountValue": -1}, 400)
    rejected(client, ROOT + "/preview", {**base, "productIds": base["productIds"] * 2}, 400)
    rejected(client, ROOT + "/preview", {**base, "endDate": "2020-01-01"}, 400)
    print("PASS invalid discount, duplicate selection and schedule rejected")
    preview = client.api_ok(ROOT + "/preview", method="POST", json_body=base)
    try:
        client.api_ok(ROOT + "/" + promo_id, method="PUT", json_body={**base, "discountValue": 11,
                      "previewToken": preview["previewToken"]})
    except ApiError as error:
        assert error.status == 409, (error.status, error.message)
    else:
        raise AssertionError("Stale preview accepted")
    print("PASS stale preview rejected")
    updated = {**base, "name": "[BE-NPM-06 DEMO] Percentage verified"}
    fresh = client.api_ok(ROOT + "/preview", method="POST", json_body=updated)
    saved = client.api_ok(ROOT + "/" + promo_id, method="PUT", json_body={**updated, "previewToken": fresh["previewToken"]})
    assert saved["version"] == row["version"] + 1 and saved["name"] == updated["name"]
    try:
        client.api_ok(ROOT + "/" + promo_id, method="PUT", json_body={**updated, "previewToken": fresh["previewToken"]})
    except ApiError as error:
        assert error.status == 409, (error.status, error.message)
    else:
        raise AssertionError("Stale version accepted")
    print("PASS edit persisted and stale-version replay rejected")


if __name__ == "__main__":
    main()
