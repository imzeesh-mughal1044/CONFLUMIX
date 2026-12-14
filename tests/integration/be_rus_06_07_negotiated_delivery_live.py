"""Bounded negotiated RELAY checkout and COD delivery test, with no financial operation."""
from __future__ import annotations

import json
import os
import sys
import uuid
from pathlib import Path
from urllib.parse import urlencode

root = Path(__file__).resolve().parents[2]
demo = Path(os.environ["CONFLUMIX_DEMO_DIR"])
manifest = root / ".tmp" / "be-rus-06-07-records.json"
sys.path.insert(0, str(demo / "scripts"))
from conflumix_demo import Client  # noqa: E402
from be_rus_06_07_commercial_live import create_item, rejected, save  # noqa: E402


def main() -> None:
    buyer = Client().login()
    creds = json.loads((demo / "relay" / "credentials.local.json").read_text(encoding="utf-8"))
    seller = Client(env={**buyer.env, **creds}).login()
    template = next(item for item in seller.api_ok("/api/seller/reuse/listings")
                    if item["status"] == "active" and item["categoryId"] and item["media"])
    previous = json.loads(manifest.read_text(encoding="utf-8"))
    listing = previous.get("listing_negotiated") or create_item(seller, template, "negotiated")
    thread_id = previous.get("negotiation") or str(uuid.uuid4())
    if "negotiation" not in previous:
        save(negotiation=thread_id)
        buyer.api_ok(f"/api/reuse/offers/listings/{listing}", method="POST",
                     json_body={"clientId": thread_id, "amount": 1000, "message": "Bounded offer"})
        counter = seller.api_ok(f"/api/reuse/offers/{thread_id}/counter", method="POST",
                                json_body={"expectedVersion": 1, "clientId": str(uuid.uuid4()),
                                           "amount": 1050, "message": "Bounded counter"})
        assert counter["version"] == 2
        accepted = buyer.api_ok(f"/api/reuse/offers/{thread_id}/accept", method="POST",
                                json_body={"expectedVersion": 2})
        assert accepted["agreedAmount"] == 1050
    thread = buyer.api_ok(f"/api/reuse/offers/{thread_id}")
    assert thread["professionalCheckout"] and thread["reservationId"]
    save(reservation_negotiated=thread["reservationId"])
    assert seller.api_ok(f"/api/reuse/reservations/{thread['reservationId']}")["role"] == "seller"
    quote = buyer.api_ok("/api/reuse/checkout/quote?" + urlencode({
        "reservationId": thread["reservationId"], "fulfillment": "local_collection", "city": "Lahore"}))
    assert quote["price"] == 1050 and quote["originalAskingPrice"] == 1200
    order = buyer.api_ok("/api/reuse/checkout/orders", method="POST", json_body=dict(
        checkoutKey=str(uuid.uuid4()), reservationId=thread["reservationId"],
        expectedTotal=quote["total"], fulfillment="local_collection",
        paymentMethod="cash_handover", shippingVersion=0,
        recipientName="Bounded Buyer", contactEmail=buyer.email, contactPhone="03001234567"))
    save(order_negotiated=order["orderId"])
    detail = seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}")["order"]
    assert detail["agreedPrice"] == 1050 and detail["originalAskingPrice"] == 1200
    seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/cancel", method="POST",
                  json_body={"version": detail["version"], "reason": "Bounded order cancellation"})
    assert buyer.api_ok(f"/api/reuse/orders/{order['orderId']}")["order"]["status"] == "cancelled"
    assert seller.api_ok(f"/api/seller/reuse/listings/{listing}")["quantity"] == 1
    print("negotiated_price_reservation_checkout_cancel_restock=passed", flush=True)

    policy = seller.api_ok("/api/seller/reuse/shipping")
    assert not policy["configured"], "Do not overwrite the demo seller's existing delivery policy"
    store = seller.api_ok("/api/seller/reuse/store")
    save(temporary_shipping_store=store["id"])
    saved = seller.api_ok("/api/seller/reuse/shipping", method="PUT", json_body=dict(
        method="seller_delivery", coverage="pakistan", selectedCityIds=[],
        processingMinDays=1, processingMaxDays=2, transitMinDays=1, transitMaxDays=3,
        deliveryCharge=100, freeDelivery=False, version=0))
    assert saved["version"] == 1
    shipping_listing = create_item(seller, template, "delivery", ["delivery"], ["cod"])
    hold = buyer.api_ok("/api/reuse/reservations/direct", method="POST",
                        json_body={"listingId": shipping_listing, "quantity": 1})
    save(reservation_delivery=hold["id"])
    quote = buyer.api_ok("/api/reuse/checkout/quote?" + urlencode({
        "reservationId": hold["id"], "fulfillment": "delivery", "city": "Lahore"}))
    assert quote["eligible"] and quote["deliveryCharge"] == 100 and quote["total"] == 1300
    assert "cod" in quote["paymentMethods"]
    order = buyer.api_ok("/api/reuse/checkout/orders", method="POST", json_body=dict(
        checkoutKey=str(uuid.uuid4()), reservationId=hold["id"], expectedTotal=quote["total"],
        fulfillment="delivery", paymentMethod="cod", shippingVersion=quote["shippingVersion"],
        recipientName="Bounded Buyer", contactEmail=buyer.email, contactPhone="03001234567",
        addressLine1="Public test address 123", area="DHA Phase 6", city="Lahore", province="Punjab",
        country="Pakistan"))
    save(order_delivery=order["orderId"])
    tracking = seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/tracking")
    assert tracking["shipment"]["status"] == "placed"
    for next_status in ("confirmed", "processing", "dispatched", "out_for_delivery", "delivered"):
        state = tracking["shipment"]
        seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/tracking", method="POST",
                      json_body={"expectedStatus": state["status"], "nextStatus": next_status,
                                 "version": state["version"], "note": "Bounded manual milestone"})
        tracking = seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/tracking")
        assert tracking["shipment"]["status"] == next_status
    assert buyer.api_ok(f"/api/reuse/orders/{order['orderId']}/tracking")["shipment"]["status"] == "delivered"
    finished = buyer.api_ok(f"/api/reuse/orders/{order['orderId']}")["order"]
    assert finished["status"] == "completed" and finished["paymentState"] == "not_collected"
    assert len(seller.api_ok(f"/api/seller/reuse/orders/{order['orderId']}/tracking")["events"]) == 6
    print("delivery_cod_quote_tracking_completion_uncollected_cash=passed", flush=True)


if __name__ == "__main__":
    main()
