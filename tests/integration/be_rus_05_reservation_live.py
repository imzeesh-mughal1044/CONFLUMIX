"""Bounded personal listing and 24-hour reservation acceptance.

Prints IDs for guarded hosted cleanup. Run only with CONFLUMIX_DEMO_DIR set.
"""

from __future__ import annotations

import json
import os
import sys
import uuid
from pathlib import Path

demo_dir = Path(os.environ["CONFLUMIX_DEMO_DIR"])
sys.path.insert(0, str(demo_dir / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402


def main() -> None:
    seller = Client().login()
    relay_credentials = json.loads((demo_dir / "relay" / "credentials.local.json").read_text(encoding="utf-8"))
    buyer = Client(env={**seller.env, **relay_credentials}).login()
    categories = seller.api_ok("/api/account/reuse/listings/categories")
    category = next(item for item in categories if not any(field["required"] for field in item["attributes"]))
    listing_id = str(uuid.uuid4())
    thread_id = str(uuid.uuid4())
    object_path = f"{seller.auth_user_id()}/{uuid.uuid4()}.jpg"
    print(f"temporary_listing_id={listing_id}", flush=True)
    print(f"temporary_negotiation_id={thread_id}", flush=True)
    print(f"temporary_object_path={object_path}", flush=True)
    body = dict(clientId=listing_id, version=1, categoryId=category["id"], customCategoryId=None,
                title="BE-RUS-05 temporary personal reservation item",
                description="Temporary RELAY acceptance item for private offer and reservation verification.",
                askingPrice=1500, condition="good", classification="pre_owned", brand=None, model=None,
                purchaseDate=None, usageDuration=None, reasonForSelling=None, warrantyStatus=None,
                accessories=[], defects=[], attributes={}, sellerNotes=None, quantity=1, negotiable=True,
                handoverMethods=["meetup"], paymentMethods=["cash_handover"], locality="DHA Phase 6", repairs=[])
    draft = seller.api_ok("/api/account/reuse/listings", method="POST", json_body=body)
    assert draft["status"] == "draft" and draft["sellerType"] == "individual"
    try:
        buyer.api_ok(f"/api/account/reuse/listings/{listing_id}")
    except ApiError as error:
        assert error.status == 404
    else:
        raise AssertionError("Other account accessed personal draft")
    image = (demo_dir / "relay" / "images" / "RELAY-DEMO-001-1.jpg").read_bytes()
    seller.storage_upload("product-media", object_path, image, "image/jpeg")
    seller.api_ok(f"/api/account/reuse/listings/{listing_id}/media", method="POST",
                  json_body={"objectPath": object_path, "originalFilename": "bounded-test.jpg"})
    current = seller.api_ok(f"/api/account/reuse/listings/{listing_id}")
    published = seller.api_ok(f"/api/account/reuse/listings/{listing_id}/publish", method="POST",
                              json_body={"version": current["version"]})
    assert published["status"] == "active"
    public = buyer.api_ok(f"/api/reuse/listings/{listing_id}")
    assert public["sellerPathway"] == "personal" and public["sellerType"] == "individual"
    offer = buyer.api_ok(f"/api/reuse/offers/listings/{listing_id}", method="POST",
                         json_body={"clientId": thread_id, "amount": 1300, "message": "Bounded reservation test"})
    assert offer["version"] == 1
    accepted = seller.api_ok(f"/api/reuse/offers/{thread_id}/accept", method="POST",
                             json_body={"expectedVersion": 1})
    assert accepted["status"] == "accepted" and accepted["agreedAmount"] == 1300
    thread = buyer.api_ok(f"/api/reuse/offers/{thread_id}")
    assert thread["reservationStatus"] == "active" and thread["reservationExpiresAt"]
    assert seller.api_ok(f"/api/account/reuse/listings/{listing_id}")["status"] == "reserved"
    print("personal_publish_offer_accept_reservation=passed", flush=True)


if __name__ == "__main__":
    main()
