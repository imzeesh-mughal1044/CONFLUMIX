"""Bounded two-account RELAY commercial acceptance using approved local demo logins.

Synthetic IDs are written to .tmp for guarded cleanup. No credentials are printed.
No Sandbox charge or refund is initiated.
"""
from __future__ import annotations

import json
import os
import sys
import uuid
from pathlib import Path
from urllib.parse import urlencode

root = Path(__file__).resolve().parents[2]
demo_dir = Path(os.environ["CONFLUMIX_DEMO_DIR"])
sys.path.insert(0, str(demo_dir / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402

manifest = root / ".tmp" / "be-rus-06-07-records.json"


def save(**entries: str) -> None:
    previous = json.loads(manifest.read_text(encoding="utf-8")) if manifest.exists() else {}
    previous.update(entries)
    manifest.write_text(json.dumps(previous, indent=2), encoding="utf-8")


def rejected(call, expected: int) -> None:
    try:
        call()
    except ApiError as error:
        assert error.status == expected, f"Expected {expected}, got {error.status}"
    else:
        raise AssertionError(f"Expected HTTP {expected}")


def create_item(seller: Client, template: dict, suffix: str,
                handover_methods: list[str] | None = None,
                payment_methods: list[str] | None = None) -> str:
    listing_id = str(uuid.uuid4())
    path = f"{seller.auth_user_id()}/{uuid.uuid4()}.jpg"
    save(**{f"listing_{suffix}": listing_id, f"object_{suffix}": path})
    body = dict(clientId=listing_id, version=1, categoryId=template["categoryId"],
                customCategoryId=template["customCategoryId"],
                title=f"BE-RUS-06 bounded commercial test item {suffix}",
                description="Temporary commercial RELAY item for authenticated checkout, handover and return verification.",
                askingPrice=1200, condition="good", classification="pre_owned", brand=None,
                model=None, purchaseDate=None, usageDuration=None, reasonForSelling=None,
                warrantyStatus=None, accessories=[], defects=[], attributes=template["attributes"],
                sellerNotes=None, quantity=1, negotiable=True,
                handoverMethods=handover_methods or ["meetup"],
                paymentMethods=payment_methods or ["cash_handover"],
                locality="DHA Phase 6", repairs=[])
    draft = seller.api_ok("/api/seller/reuse/listings", method="POST", json_body=body)
    assert draft["status"] == "draft"
    image = (demo_dir / "relay" / "images" / "RELAY-DEMO-001-1.jpg").read_bytes()
    seller.storage_upload("product-media", path, image, "image/jpeg")
    seller.api_ok(f"/api/seller/reuse/listings/{listing_id}/media", method="POST",
                  json_body={"objectPath": path, "originalFilename": "bounded-test.jpg"})
    current = seller.api_ok(f"/api/seller/reuse/listings/{listing_id}")
    published = seller.api_ok(f"/api/seller/reuse/listings/{listing_id}/publish", method="POST",
                              json_body={"version": current["version"]})
    assert published["status"] == "active"
    return listing_id


def main() -> None:
    previous = json.loads(manifest.read_text(encoding="utf-8")) if manifest.exists() else {}
    assert not previous or set(previous)=={"listing_direct","object_direct","cart_item","reservation_initial"}, \
        "Clean up or complete the prior bounded run before creating more records"
    buyer = Client().login()
    seller_credentials = json.loads((demo_dir / "relay" / "credentials.local.json").read_text(encoding="utf-8"))
    seller = Client(env={**buyer.env, **seller_credentials}).login()
    assert buyer.auth_user_id() != seller.auth_user_id()
    template = next(item for item in seller.api_ok("/api/seller/reuse/listings")
                    if item["status"] == "active" and item["categoryId"] and item["media"])
    listing_id = previous.get("listing_direct") or create_item(seller, template, "direct")
    public = buyer.api_ok(f"/api/reuse/listings/{listing_id}")
    assert public["sellerPathway"] == "professional"

    if not previous:
        cart = buyer.api_ok("/api/reuse/cart/items", method="POST",
                            json_body={"listingId": listing_id, "quantity": 1})
        save(cart_item=cart["itemId"])
    rejected(lambda: buyer.api_ok("/api/reuse/cart/items", method="POST",
                                  json_body={"listingId": listing_id, "quantity": 1}), 409)
    assert any(item["listingId"] == listing_id for item in buyer.api_ok("/api/reuse/cart")["items"])
    assert any(item["listingId"] == listing_id for item in buyer.api_ok("/api/trove/cart")["items"]) is False
    hold = buyer.api_ok(f"/api/reuse/reservations/{previous['reservation_initial']}") if previous else \
        buyer.api_ok("/api/reuse/reservations/direct", method="POST",
                     json_body={"listingId": listing_id, "quantity": 1})
    save(reservation_initial=hold["id"])
    assert hold["source"] == "direct" and hold["canCheckout"]
    rejected(lambda: seller.api_ok("/api/reuse/reservations/direct", method="POST",
                                  json_body={"listingId": listing_id, "quantity": 1}), 400)
    renewed = buyer.api_ok(f"/api/reuse/reservations/{hold['id']}/renew", method="POST",
                           json_body={"version": hold["version"]})
    assert renewed["renewalCount"] == 1
    rejected(lambda: buyer.api_ok(f"/api/reuse/reservations/{hold['id']}/renew", method="POST",
                                  json_body={"version": hold["version"]}), 409)
    cancelled = buyer.api_ok(f"/api/reuse/reservations/{hold['id']}/cancel", method="POST",
                             json_body={"version": renewed["version"], "reason": "Bounded hold reset"})
    assert cancelled["status"] == "cancelled"
    hold = buyer.api_ok("/api/reuse/reservations/direct", method="POST",
                        json_body={"listingId": listing_id, "quantity": 1})
    save(reservation_direct=hold["id"])
    quote = buyer.api_ok("/api/reuse/checkout/quote?" + urlencode({
        "reservationId": hold["id"], "fulfillment": "local_collection", "city": "Lahore"}))
    assert quote["eligible"] and quote["price"] == 1200 and quote["total"] == 1200
    assert quote["paymentMethods"] == ["cash_handover"]
    key = str(uuid.uuid4())
    order_body = dict(checkoutKey=key, reservationId=hold["id"], expectedTotal=quote["total"],
                      fulfillment="local_collection", paymentMethod="cash_handover",
                      shippingVersion=0, recipientName="Bounded Buyer", contactEmail=buyer.email,
                      contactPhone="03001234567")
    order = buyer.api_ok("/api/reuse/checkout/orders", method="POST", json_body=order_body)
    save(order_direct=order["orderId"])
    assert order["paymentState"] == "not_collected"
    repeated = buyer.api_ok("/api/reuse/checkout/orders", method="POST", json_body=order_body)
    assert repeated["orderId"] == order["orderId"] and repeated["alreadyCreated"]
    rejected(lambda: seller.api_ok(f"/api/reuse/orders/{order['orderId']}"), 404)
    assert buyer.api_ok(f"/api/reuse/orders/{order['orderId']}")["order"]["total"] == 1200
    assert seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}")["order"]["total"] == 1200
    assert buyer.api_ok(f"/api/reuse/listings/{listing_id}")["status"] == "sold"
    assert not any(item["listingId"] == listing_id for item in buyer.api_ok("/api/reuse/cart")["items"])

    handover = seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/handover")
    proposed = seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/handover/propose", method="POST",
                             json_body={"version": handover["version"],
                                        "window": "2026-12-20 14:00-16:00 PKT",
                                        "locationGuidance": "Public meeting point at DHA Phase 6"})
    confirmed = buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/handover/confirm-time", method="POST",
                             json_body={"version": proposed["version"]})
    inspected = buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/handover/inspection", method="POST",
                             json_body={"version": confirmed["version"], "outcome": "accepted"})
    first = buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/handover/confirm", method="POST",
                         json_body={"version": inspected["version"]})
    second = seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/handover/confirm", method="POST",
                           json_body={"version": first["version"]})
    assert second["status"] == "completed"
    rejected(lambda: buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/handover/confirm",
                                  method="POST", json_body={"version": first["version"]}), 409)
    review = buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/review", method="POST",
                          json_body={"rating": 4, "comment": "Bounded test review"})
    save(review=review["id"])
    rejected(lambda: buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/review", method="POST",
                                  json_body={"rating": 5}), 409)
    assert buyer.api_ok(f"/api/reuse/listings/{listing_id}/reviews")["summary"]["count"] == 1
    return_record = buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/returns", method="POST",
                                 json_body={"reasonCode": "description_mismatch",
                                            "explanation": "Bounded test request"})
    save(return_direct=return_record["requestId"])
    seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/returns/{return_record['requestId']}/decision",
                  method="POST", json_body={"decision": "approved", "reason": "Bounded test approval",
                                            "instructions": "Bring the item to the agreed public collection point"})
    received = seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/returns/{return_record['requestId']}/receive",
                             method="POST", json_body={"disposition": "damaged",
                                                        "assessmentNote": "Bounded test: do not restock",
                                                        "conditionConfirmed": False})
    assert received["refundState"] is None and received["restocked"] == 0
    seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/returns/{return_record['requestId']}/complete",
                  method="POST")
    assert seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/returns")["request"]["status"] == "completed"
    print("direct_cart_hold_renew_cancel_checkout_handover_review_return=passed", flush=True)


if __name__ == "__main__":
    main()
