"""Every registered route/method, using the application's actual middleware.

Local ASGI only. Invalid credentials must be rejected before body/model/cache
work; no provider network, database, account, or analytical computation runs.
"""
from fastapi import FastAPI
from fastapi.testclient import TestClient

from src.access import AnalyticsAccess
from src.main import app


def test_registered_route_methods_are_unique():
    registered = [(route.path, method) for route in app.routes
                  for method in (getattr(route, "methods", None) or ())]
    assert len(registered) == len(set(registered)), "Duplicate analytical route registration"


def test_complete_registered_route_access_inventory(monkeypatch):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", "production")
    monkeypatch.setenv("ANALYTICS_API_KEY", "isolated-endpoint-fixture-key-32-bytes")
    isolated = FastAPI()
    isolated.router.routes = list(app.router.routes)
    isolated.user_middleware = list(app.user_middleware)
    assert any(item.cls is AnalyticsAccess for item in isolated.user_middleware)
    protected = [(route.path, method) for route in app.routes
                 for method in (getattr(route, "methods", None) or ())
                 if not (route.path == "/health" and method == "GET")]
    assert len(protected) >= 32
    with TestClient(isolated) as client:
        assert client.get("/health").status_code == 200
        for path, method in protected:
            for supplied in [None, "incorrect-fixture-key"]:
                headers = {"content-length": str(17 * 1024 * 1024)}
                if supplied:
                    headers["X-Conflumix-Analytics-Key"] = supplied
                response = client.request(method, path, headers=headers, content=b"{")
                assert response.status_code == 401, (method, path)
                assert response.headers["cache-control"] == "no-store"
                assert response.headers["x-content-type-options"] == "nosniff"
