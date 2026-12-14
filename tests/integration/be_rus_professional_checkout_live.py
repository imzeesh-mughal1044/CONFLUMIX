"""Read-only accepted-reservation checkout checks; no order or payment is created."""
from __future__ import annotations

import json
import os
import sys
import uuid
from pathlib import Path
from urllib.parse import urlencode

demo_dir = Path(os.environ["CONFLUMIX_DEMO_DIR"])
sys.path.insert(0, str(demo_dir / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402

reservation_id = "0ae0a195-bdc3-4f5d-8902-adc6a310cad6"
listing_id = "cfc9b3d6-356b-4c2a-b620-9a14d8699365"


def expect_status(call, status: int) -> None:
    try:
        call()
    except ApiError as error:
        assert error.status == status, f"Expected {status}, received {error.status}"
    else:
        raise AssertionError(f"Expected HTTP {status}")


def main() -> None:
    buyer = Client().login()
    credentials = json.loads((demo_dir / "relay" / "credentials.local.json").read_text(encoding="utf-8"))
    seller = Client(env={**buyer.env, **credentials}).login()
    assert buyer.auth_user_id() != seller.auth_user_id()
    before = {order["id"] for order in buyer.api_ok("/api/reuse/orders")["items"]}

    listing = seller.api_ok(f"/api/seller/reuse/listings/{listing_id}")
    assert listing["status"] == "reserved" and listing["handoverMethods"] == ["delivery"]
    assert set(listing["paymentMethods"]) == {"cod", "safepay"}
    management = seller.api_ok("/api/seller/reuse/listings/management?page=1&pageSize=6")
    assert management["commercialSetup"]["shippingConfigured"]
    assert management["commercialSetup"]["checkoutSetupNeeded"] == 0
    assert buyer.api_ok(f"/api/reuse/listings/{listing_id}")["commercialReady"]

    quote_path = "/api/reuse/checkout/quote?" + urlencode({
        "reservationId": reservation_id, "city": "Lahore", "fulfillment": "delivery"})
    quote = buyer.api_ok(quote_path)
    assert quote["eligible"] and quote["fulfillment"] == "delivery"
    assert quote["availableFulfillmentMethods"] == ["delivery"]
    assert set(quote["paymentMethods"]) == {"cod", "safepay_sandbox"}
    assert quote["price"] == quote["originalAskingPrice"] == 12000
    assert quote["deliveryCharge"] == 0 and quote["total"] == 12000
    assert quote["shippingVersion"] >= 1
    expect_status(lambda: seller.api_ok(quote_path), 404)
    expect_status(lambda: buyer.api_ok(quote_path.replace("fulfillment=delivery", "fulfillment=local_collection")), 400)

    invalid_purchase = dict(checkoutKey=str(uuid.uuid4()), reservationId=reservation_id,
                            expectedTotal=quote["total"], fulfillment="local_collection",
                            paymentMethod="cash_handover", shippingVersion=0,
                            recipientName="Test Buyer", contactEmail=buyer.email,
                            contactPhone="03001234567")
    expect_status(lambda: buyer.api_ok("/api/reuse/checkout/orders", method="POST",
                                       json_body=invalid_purchase), 400)
    accepted = [hold for hold in buyer.api_ok("/api/reuse/reservations")["items"]
                if hold["source"] == "accepted_offer" and hold["status"] == "active"
                and hold["canCheckout"]]
    if accepted:
        negotiated = buyer.api_ok("/api/reuse/checkout/quote?" + urlencode({
            "reservationId": accepted[0]["id"], "city": "Lahore", "fulfillment": "delivery"}))
        assert negotiated["price"] == accepted[0]["price"]
        assert negotiated["originalAskingPrice"] == accepted[0]["originalPrice"]
        assert negotiated["eligible"] and set(negotiated["paymentMethods"]) == {"cod", "safepay_sandbox"}
        print("Accepted-offer reservation uses the agreed merchandise price and the same COD/Safepay checkout.")
    after = {order["id"] for order in buyer.api_ok("/api/reuse/orders")["items"]}
    assert before == after
    print("Professional delivery quote, COD/Safepay choices, seller scope and local-cash rejection passed.")
    print("Existing reservation and buyer orders were not changed.")


if __name__ == "__main__":
    main()
