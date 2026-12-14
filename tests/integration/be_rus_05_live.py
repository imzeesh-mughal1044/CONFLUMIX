"""Read-only authenticated RELAY acceptance with the approved local demo client.

Set CONFLUMIX_DEMO_DIR to the directory containing scripts/conflumix_demo.py.
Credentials are loaded by that client and never printed by this script.
"""

from __future__ import annotations

import os
import json
import sys
import uuid
from pathlib import Path

demo_dir = Path(os.environ["CONFLUMIX_DEMO_DIR"])
sys.path.insert(0, str(demo_dir / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402


def main() -> None:
    client = Client().login()
    relay_credentials = json.loads((demo_dir / "relay" / "credentials.local.json").read_text(encoding="utf-8"))
    seller = Client(env={**client.env, **relay_credentials}).login()
    assert client.email.lower() != seller.email.lower()
    account = client.api_ok("/api/auth/me")
    assert account["status"] == "active"
    categories = client.api_ok("/api/account/reuse/listings/categories")
    assert categories and all(entry["id"] and entry["name"] for entry in categories)
    professional = seller.api_ok("/api/seller/reuse/listings")
    assert professional
    personal = client.api_ok("/api/account/reuse/listings/management")
    assert personal["counts"]["all"] == 0
    public = client.api_ok("/api/reuse/discovery?pageSize=2")
    assert public["total"] >= 1
    offers = client.api_ok("/api/reuse/offers?role=selling")
    assert offers["total"] >= 0
    analytics = seller.api_ok("/api/seller/reuse/listings/analytics")
    assert analytics["status"] in {"available", "no_data"}
    assert "offerAnalysis" in analytics
    owned = next(item for item in professional if item["status"] == "active" and item["negotiable"])
    try:
        seller.api_ok(f"/api/reuse/offers/listings/{owned['id']}", method="POST", json_body={
            "clientId": str(uuid.uuid4()), "amount": 100, "message": "Self-offer rejection test"
        })
    except ApiError as error:
        assert error.status == 400
    else:
        raise AssertionError("Owner was allowed to offer on their own item")
    try:
        client.api_ok(f"/api/seller/reuse/listings/{owned['id']}")
    except ApiError as error:
        assert error.status in {403, 404}
    else:
        raise AssertionError("Other account accessed seller-owned listing")
    for participant in (client, seller):
        own_id = participant.api_ok("/api/auth/me")["accountId"]
        try:
            public_profile = participant.api_ok(f"/api/reuse/personal-sellers/{own_id}")
            assert public_profile["userId"] == own_id
            print("consent_enabled_profile=200")
        except ApiError as error:
            assert error.status == 404
            print("private_profile=404")
    print("BE-RUS-05 live checks passed: auth, categories, ownership, discovery, analytics, self-offer rejection")


if __name__ == "__main__":
    main()
