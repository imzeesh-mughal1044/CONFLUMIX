"""Bounded two-account RELAY negotiation acceptance; prints only test record UUID.

The created negotiation and its notifications require guarded cleanup by ID.
Set CONFLUMIX_DEMO_DIR as for be_rus_05_live.py.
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


def rejected(call, expected: int) -> None:
    try:
        call()
    except ApiError as error:
        assert error.status == expected, f"Expected {expected}, got {error.status}"
    else:
        raise AssertionError(f"Expected HTTP {expected}")


def main() -> None:
    buyer = Client().login()
    seller_credentials = json.loads((demo_dir / "relay" / "credentials.local.json").read_text(encoding="utf-8"))
    seller = Client(env={**buyer.env, **seller_credentials}).login()
    listing = next(item for item in seller.api_ok("/api/seller/reuse/listings")
                   if item["status"] == "active" and item["availability"] == "available" and item["negotiable"])
    thread_id = os.environ.get("BE_RUS_05_THREAD_ID") or str(uuid.uuid4())
    print(f"temporary_negotiation_id={thread_id}", flush=True)
    amount = max(1, int(listing["askingPrice"]) - 10)
    if not os.environ.get("BE_RUS_05_THREAD_ID"):
        created = buyer.api_ok(f"/api/reuse/offers/listings/{listing['id']}", method="POST", json_body={
            "clientId": thread_id, "amount": amount, "message": "Bounded BE-RUS-05 test offer"
        })
        assert created["id"] == thread_id
    first = seller.api_ok(f"/api/reuse/offers/{thread_id}")
    assert first["status"] == "open" and first["version"] == 1
    assert first["history"][0]["action"] == "submitted"
    assert any(item["id"] == thread_id for item in seller.api_ok("/api/reuse/offers?role=selling")["items"])
    assert any(item["id"] == thread_id for item in buyer.api_ok("/api/reuse/offers?role=buying")["items"])
    rejected(lambda: buyer.api_ok(f"/api/reuse/offers/{thread_id}/accept", method="POST", json_body={"expectedVersion": 1}), 409)
    counter = seller.api_ok(f"/api/reuse/offers/{thread_id}/counter", method="POST", json_body={
        "expectedVersion": 1, "clientId": str(uuid.uuid4()), "amount": amount + 5, "message": "Bounded test counter"
    })
    assert counter["version"] == 2
    rejected(lambda: buyer.api_ok(f"/api/reuse/offers/{thread_id}/accept", method="POST", json_body={"expectedVersion": 1}), 409)
    final = buyer.api_ok(f"/api/reuse/offers/{thread_id}/reject", method="POST", json_body={"expectedVersion": 2})
    assert final["status"] == "rejected"
    history = buyer.api_ok(f"/api/reuse/offers/{thread_id}")["history"]
    assert [event["action"] for event in history] == ["submitted", "countered", "rejected"]
    print("offer_counter_reject_stale_checks=passed", flush=True)


if __name__ == "__main__":
    main()
