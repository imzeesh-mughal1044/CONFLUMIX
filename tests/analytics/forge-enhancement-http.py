"""Local service smoke checks. No credentials, authenticated sessions or database writes."""
import json
import httpx


def main():
    results = {}
    with httpx.Client(timeout=90, follow_redirects=False) as client:
        for route, payload in {
            "/forge/publisher-summary": {"tasks": []},
            "/forge/discovery-summary": {"tasks": []},
            "/forge/insights": {"tasks": []},
            "/forge/proposal-summary": {"proposals": []},
            "/v1/trove/browse-analysis": {"records": []},
            "/v1/trove/product-analysis": {"product_id": "verification-only"},
            "/v1/trove/seller-dashboard-analysis": {},
            "/v1/trove/import-quality": {"rows": []},
            "/v1/trove/promotion-analysis": {"promotions": [], "scopes": [], "products": []},
        }.items():
            response = client.post("http://127.0.0.1:8000" + route, json=payload)
            results[route] = response.status_code
            assert response.status_code == 200, (route, response.status_code)
            json.dumps(response.json(), allow_nan=False)
        response = client.post("http://127.0.0.1:8000/forge/discovery-summary", json={"tasks": [{}]})
        results["malformed discovery"] = response.status_code
        assert response.status_code == 422
        for route in ("/health", "/health/db"):
            response = client.get("http://localhost:5000" + route)
            results["API " + route] = response.status_code
            assert response.status_code == 200
        for route in ("/api/tasks/profiles/me", "/api/tasks/profiles/studio/publisher", "/api/tasks/profiles/studio/solver", "/api/tasks/proposals", "/api/tasks/analytics/proposals", "/api/tasks/feedback"):
            response = client.get("http://localhost:5000" + route)
            results["unauthenticated " + route] = response.status_code
            assert response.status_code == 401
        response = client.get("http://localhost:3000/tasks")
        results["frontend /tasks"] = response.status_code
        assert response.status_code == 200
        assert "Loading FORGE actions" in response.text  # SSR waits for shared auth/profile resolution; no completed-role guess.
        for route in ("/dashboard/tasks/publisher", "/dashboard/tasks/solver", "/dashboard/tasks/publisher/profile", "/dashboard/tasks/solver/profile", "/dashboard/tasks/proposals", "/dashboard/tasks/posted"):
            response = client.get("http://localhost:3000" + route)
            results["guest frontend " + route] = response.status_code
            assert response.status_code in (200, 307), (route, response.status_code)
    print(json.dumps(results, indent=2))
    print("PASS: service responses, analytics contracts, API authentication gates and guest route availability. This does not verify browser layout or authenticated acceptance.")


if __name__ == "__main__":
    main()
