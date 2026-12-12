"""Protect FORGE analytical routes while shared analytics registrations evolve."""
from fastapi.testclient import TestClient
from src.main import app


def test_existing_marketplace_routes_remain_registered():
    paths = {route.path for route in app.routes}
    assert {
        "/forge/publisher-summary", "/forge/discovery-summary",
        "/forge/insights", "/forge/proposal-summary",
        "/v1/trove/browse-analysis", "/v1/trove/product-analysis",
        "/v1/trove/seller-dashboard-analysis", "/v1/trove/import-quality",
        "/v1/trove/promotion-analysis",
    } <= paths


def test_forge_empty_contracts():
    with TestClient(app) as client:
        publisher = client.post("/forge/publisher-summary", json={"tasks": []})
        discovery = client.post("/forge/discovery-summary", json={"tasks": []})
        marketplace = client.post("/forge/insights", json={"tasks": []})
        proposals = client.post("/forge/proposal-summary", json={"proposals": []})
    assert publisher.status_code == 200
    assert publisher.json()["cohortSize"] == 0
    assert publisher.json()["metrics"]["completionRate"] is None
    assert discovery.status_code == 200
    assert marketplace.status_code == proposals.status_code == 200
    assert marketplace.json()["cohortSize"] == 0
    assert proposals.json()["acceptanceRate"] is None


def test_new_routes_reject_oversized_datasets():
    with TestClient(app) as client:
        assert client.post("/forge/insights", json={"tasks": [{}]*10001}).status_code == 422
        assert client.post("/forge/proposal-summary", json={"proposals": [{}]*10001}).status_code == 422
