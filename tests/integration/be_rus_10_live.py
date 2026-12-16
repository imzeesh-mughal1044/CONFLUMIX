"""Bounded BE-RUS-10 hosted acceptance using the approved local demo accounts.

Set CONFLUMIX_DEMO_DIR and BE_RUS_10_API_BASE. The test prints temporary record
identifiers for guarded cleanup; it never prints credentials or contact values.
"""

from __future__ import annotations

import json
import os
import subprocess
import sys
import urllib.request
import uuid
from pathlib import Path

demo_dir = Path(os.environ["CONFLUMIX_DEMO_DIR"])
sys.path.insert(0, str(demo_dir / "scripts"))
from conflumix_demo import ApiError, Client  # noqa: E402


def rejects(client: Client, path: str, statuses: set[int], *, method: str = "GET", body=None) -> None:
    try:
        client.api_ok(path, method=method, json_body=body)
    except ApiError as error:
        assert error.status in statuses, (path, error.status)
    else:
        raise AssertionError(f"Unexpected success: {method} {path}")


def main() -> None:
    api_base = os.environ["BE_RUS_10_API_BASE"].rstrip("/")
    owner = Client(min_interval=1.2)
    owner.api_base = api_base
    owner.login()
    credentials = json.loads((demo_dir / "relay" / "credentials.local.json").read_text(encoding="utf-8"))
    buyer = Client(env={**owner.env, **credentials}, min_interval=1.2)
    buyer.api_base = api_base
    buyer.login()
    assert owner.auth_user_id() != buyer.auth_user_id()

    categories = owner.api_ok("/api/account/reuse/listings/categories")
    category = next(entry for entry in categories if not any(field["required"] for field in entry["attributes"]))
    assert owner.api_ok("/api/account/reuse/listings/location-suggestion") is not None

    listing_id = str(uuid.uuid4())
    object_path = f"{owner.auth_user_id()}/{uuid.uuid4()}.jpg"
    print(f"temporary_listing_id={listing_id}", flush=True)
    print(f"temporary_object_path={object_path}", flush=True)
    body = dict(clientId=listing_id, version=1, categoryId=category["id"], customCategoryId=None,
                title="BE-RUS-10 bounded community acceptance item",
                description="Temporary personal item for authorized community listing verification only.",
                askingPrice=1850, condition="good", classification="pre_owned", brand=None, model=None,
                purchaseDate=None, usageDuration=None, reasonForSelling=None, warrantyStatus=None,
                accessories=[], defects=[], attributes={}, sellerNotes=None, quantity=1, negotiable=True,
                handoverMethods=[], paymentMethods=[], locality="", repairs=[],
                communityRegion="Punjab", communityCity="Lahore", communityArea="DHA Phase 6",
                contact={"phone": None, "whatsapp": None, "email": None, "consent": False})
    draft = owner.api_ok("/api/account/reuse/listings", method="POST", json_body=body)
    assert draft["status"] == "draft"
    removable_id = str(uuid.uuid4())
    print(f"temporary_removable_draft_id={removable_id}", flush=True)
    removable = owner.api_ok("/api/account/reuse/listings", method="POST",
                             json_body={**body, "clientId": removable_id, "title": "BE-RUS-10 bounded removable draft"})
    assert removable["status"] == "draft"
    assert owner.api_ok(f"/api/account/reuse/listings/{removable_id}")["id"] == removable_id
    rejects(buyer, f"/api/account/reuse/listings/{removable_id}", {404})
    removed = owner.api_ok(f"/api/account/reuse/listings/{removable_id}", method="DELETE",
                           json_body={"version": removable["version"]})
    assert removed["removed"] is True
    rejects(owner, f"/api/account/reuse/listings/{removable_id}/publish", {400, 409},
            method="POST", body={"version": removable["version"]})
    rejects(buyer, f"/api/account/reuse/listings/{listing_id}", {404})
    rejects(owner, f"/api/reuse/listings/{listing_id}", {404})
    rejects(owner, f"/api/seller/reuse/listings/{listing_id}", {403, 404})
    rejects(owner, f"/api/account/reuse/listings/{listing_id}/publish", {400}, method="POST", body={"version": draft["version"]})

    image = (demo_dir / "relay" / "images" / "RELAY-DEMO-001-1.jpg").read_bytes()
    owner.storage_upload("product-media", object_path, image, "image/jpeg")
    owner.api_ok(f"/api/account/reuse/listings/{listing_id}/media", method="POST",
                 json_body={"objectPath": object_path, "originalFilename": "bounded-community-test.jpg"})
    video_fixture = os.environ.get("BE_RUS_10_MP4")
    if video_fixture:
        video_path = f"{owner.auth_user_id()}/{uuid.uuid4()}.mp4"
        print(f"temporary_video_path={video_path}", flush=True)
        owner.storage_upload("product-media", video_path, Path(video_fixture).read_bytes(), "video/mp4")
        owner.api_ok(f"/api/account/reuse/listings/{listing_id}/media", method="POST",
                     json_body={"objectPath": video_path, "originalFilename": "bounded-community-test.mp4"})
    body["contact"] = {"phone": None, "whatsapp": "+923001112233", "email": None, "consent": True}
    current = owner.api_ok(f"/api/account/reuse/listings/{listing_id}")
    body["version"] = current["version"]
    updated = owner.api_ok(f"/api/account/reuse/listings/{listing_id}", method="PUT", json_body=body)
    published = owner.api_ok(f"/api/account/reuse/listings/{listing_id}/publish", method="POST",
                             json_body={"version": updated["version"]})
    assert published["status"] == "active"
    public = buyer.api_ok(f"/api/reuse/listings/{listing_id}")
    assert public["sellerPathway"] == "personal" and public["contact"]["whatsapp"]
    assert public["contact"]["phone"] is None and public["contact"]["email"] is None
    assert public["paymentMethods"] == [] and public["handoverMethods"] == []
    assert owner.api_ok(f"/api/account/reuse/listings/{listing_id}")["status"] == "active"
    if video_fixture:
        video = next(entry for entry in public["media"] if entry["mimeType"] == "video/mp4")
        with urllib.request.urlopen(api_base + video["url"], timeout=30) as response:
            assert response.headers.get_content_type() == "video/mp4"
            assert response.read()[4:8] == b"ftyp"
        print("Public MP4 media proxy passed", flush=True)
        if os.environ.get("BE_RUS_10_BROWSER_VIDEO"):
            subprocess.run(["node", "tests/frontend/be-rus-10-video.mjs"], check=True,
                           env={**os.environ, "BE_RUS_10_LISTING_ID": listing_id})
    assert any(entry["id"] == listing_id for entry in buyer.api_ok("/api/reuse/discovery?pathway=personal&q=BE-RUS-10%20bounded")["items"])
    assert not any(entry["id"] == listing_id for entry in buyer.api_ok("/api/reuse/discovery?pathway=professional&q=BE-RUS-10%20bounded")["items"])

    buyer.api_ok(f"/api/reuse/saved-listings/{listing_id}", method="PUT")
    buyer.api_ok(f"/api/reuse/saved-listings/{listing_id}", method="PUT")
    saved = buyer.api_ok("/api/reuse/saved-listings")["items"]
    assert sum(entry["id"] == listing_id for entry in saved) == 1
    assert next(entry for entry in saved if entry["id"] == listing_id)["sellerPathway"] == "personal"
    assert not any(entry["id"] == listing_id for entry in owner.api_ok("/api/reuse/saved-listings")["items"])
    buyer.api_ok(f"/api/reuse/saved-listings/{listing_id}", method="DELETE")

    rejects(buyer, "/api/reuse/cart/items", {400, 404, 409}, method="POST", body={"listingId": listing_id, "quantity": 1})
    rejects(buyer, "/api/reuse/reservations/direct", {400, 404, 409}, method="POST", body={"listingId": listing_id, "quantity": 1})
    rejects(buyer, f"/api/reuse/offers/listings/{listing_id}", {400, 404, 409}, method="POST",
            body={"clientId": str(uuid.uuid4()), "amount": 1500, "message": "Commercial exclusion test"})
    rejects(buyer, f"/api/account/reuse/listings/{listing_id}/sold", {404, 409}, method="POST", body={"version": published["version"]})
    rejects(buyer, f"/api/account/reuse/listings/{listing_id}/deactivate", {404, 409},
            method="POST", body={"version": published["version"]})
    rejects(buyer, f"/api/account/reuse/listings/{listing_id}", {404}, method="PUT", body=body)

    body["version"] = published["version"]
    body["description"] = "Updated temporary personal item after publication for ownership and version verification."
    edited = owner.api_ok(f"/api/account/reuse/listings/{listing_id}", method="PUT", json_body=body)
    assert edited["description"] == body["description"]
    rejects(owner, f"/api/account/reuse/listings/{listing_id}", {409}, method="PUT", body=body)
    deactivated = owner.api_ok(f"/api/account/reuse/listings/{listing_id}/deactivate", method="POST",
                               json_body={"version": edited["version"]})
    assert deactivated["status"] == "removed"
    rejects(buyer, f"/api/reuse/listings/{listing_id}", {404})
    reactivated = owner.api_ok(f"/api/account/reuse/listings/{listing_id}/reactivate", method="POST",
                               json_body={"version": deactivated["version"]})
    assert reactivated["status"] == "active"
    assert buyer.api_ok(f"/api/reuse/listings/{listing_id}")["description"] == body["description"]

    report = buyer.api_ok(f"/api/reuse/listings/{listing_id}/report", method="POST",
                          json_body={"reason": "other", "details": "Bounded moderation acceptance test"})
    assert report in ({}, None, b"")
    rejects(buyer, f"/api/reuse/listings/{listing_id}/report", {409}, method="POST",
            body={"reason": "other", "details": "Duplicate acceptance test"})

    sold = owner.api_ok(f"/api/account/reuse/listings/{listing_id}/sold", method="POST",
                        json_body={"version": reactivated["version"]})
    assert sold["status"] == "sold"
    assert buyer.api_ok(f"/api/reuse/listings/{listing_id}")["contact"] is None
    assert not any(entry["id"] == listing_id for entry in buyer.api_ok("/api/reuse/discovery?pathway=personal&q=BE-RUS-10%20bounded")["items"])
    print("BE-RUS-10 live acceptance passed; remove the printed bounded records with guarded hosted cleanup.", flush=True)


if __name__ == "__main__":
    main()
