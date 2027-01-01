import pytest
from fastapi import FastAPI
from fastapi.testclient import TestClient
from src.access import AnalyticsAccess


def make_client(monkeypatch, environment="production", key="test-only-key-012345678901234567890123456789"):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", environment)
    monkeypatch.setenv("ANALYTICS_API_KEY", key)
    app = FastAPI()
    app.add_middleware(AnalyticsAccess)
    app.get("/health")(lambda: {"status": "ok"})
    app.post("/calculation")(lambda: {"observations": 0})
    return TestClient(app)


def test_health_stays_public_and_calculations_require_key(monkeypatch):
    with make_client(monkeypatch) as client:
        assert client.get("/health").status_code == 200
        assert client.post("/calculation").status_code == 401
        assert client.post("/calculation", headers={"X-Conflumix-Analytics-Key": "wrong"}).status_code == 401
        assert client.post("/calculation", headers={"X-Conflumix-Analytics-Key": "test-only-key-012345678901234567890123456789"}).json() == {"observations": 0}
        assert client.get("/docs").status_code == 401
        assert client.get("/openapi.json").status_code == 401
        assert "access-control-allow-origin" not in client.options("/calculation", headers={"Origin": "https://example.invalid"}).headers


def test_production_fails_closed_without_key(monkeypatch):
    with pytest.raises(RuntimeError, match="ANALYTICS_API_KEY"):
        with make_client(monkeypatch, key=""):
            pass


def test_unchanged_local_development_needs_no_key(monkeypatch):
    with make_client(monkeypatch, environment="development", key="") as client:
        assert client.post("/calculation").status_code == 200


def test_native_render_also_defaults_to_production(monkeypatch):
    monkeypatch.setenv("RENDER", "true")
    monkeypatch.delenv("CONFLUMIX_ENVIRONMENT", raising=False)
    monkeypatch.delenv("ANALYTICS_API_KEY", raising=False)
    with pytest.raises(RuntimeError, match="ANALYTICS_API_KEY"):
        AnalyticsAccess(FastAPI())
