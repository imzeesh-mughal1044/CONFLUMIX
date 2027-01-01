from fastapi.testclient import TestClient

from src.main import app

client = TestClient(app)


def test_browse_statistics_clean_duplicates_and_invalid_prices() -> None:
    response = client.post("/v1/trove/browse-analysis", json={"records": [
        {"id": "a", "price": 10, "category": "Audio", "available": True},
        {"id": "b", "price": 20, "category": "Audio", "available": False},
        {"id": "c", "price": 30, "category": "Home", "available": True},
        {"id": "d", "price": 40, "category": "Home", "available": True},
        {"id": "d", "price": 40, "category": "Home", "available": True},
        {"id": "bad", "price": "invalid", "category": "Home", "available": False},
    ], "filters": {"category": None}})
    assert response.status_code == 200
    body = response.json()
    assert body["totalObservations"] == 5
    assert body["validObservations"] == 4
    assert body["excludedObservations"] == 2
    assert body["statistics"]["meanPrice"] == 25
    assert body["statistics"]["medianPrice"] == 25
    assert body["statistics"]["minimumPrice"] == 10
    assert body["statistics"]["maximumPrice"] == 40
    assert body["statistics"]["priceRange"] == 30
    assert body["statistics"]["availabilityPercentage"] == 60
    assert body["charts"]["priceHistogram"].startswith("data:image/png;base64,")
    assert sum(row["count"] for row in body["histogramBins"]) == body["validObservations"]
    assert body["histogramBins"][0]["from"] == 10
    assert body["histogramBins"][-1]["to"] == 40
    assert {row["label"]: row["value"] for row in body["categoryAvailabilityRows"]} == {"Audio": 50, "Home": 2 / 3 * 100}


def test_product_rating_and_completeness_statistics() -> None:
    response = client.post("/v1/trove/product-analysis", json={
        "product_id": "p1", "ratings": [1, 3, 5, 5, 7, None],
        "applicable_fields": {"title": True, "description": True, "image": False, "price": True},
        "return_reasons": ["damaged", "damaged", "wrong_item"]})
    assert response.status_code == 200
    body = response.json()
    assert body["meanRating"] == 3.5
    assert body["medianRating"] == 4
    assert body["ratingFrequency"]["5"] == 2
    assert body["ratingPercentages"]["5"] == 50
    assert body["listingCompletenessPercentage"] == 75
    assert body["mostFrequentReturnReason"] == "damaged"
    assert body["excludedObservations"] == 2


def test_empty_datasets_are_explicitly_unavailable() -> None:
    browse = client.post("/v1/trove/browse-analysis", json={"records": []}).json()
    product = client.post("/v1/trove/product-analysis", json={"product_id": "p1"}).json()
    assert browse["status"] == "no_data"
    assert browse["statistics"] is None
    assert product["status"] == "insufficient_data"
    assert product["meanRating"] is None
    assert product["listingCompletenessPercentage"] is None
