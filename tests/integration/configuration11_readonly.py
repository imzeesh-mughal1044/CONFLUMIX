"""Bounded integrated acceptance using approved DPAPI identities and GET requests.

Normal provider password sign-in is the only POST. No token, cookie, password,
response body or business identifier is written to evidence. No business writes,
refresh evaluation, logout/revocation or provider configuration changes occur.
"""
import argparse
import json
import os
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sibling_demo = Path(__file__).resolve().parents[2].parent / "CONFLUMIX-DEMO"
    parser.add_argument("--demo-root", type=Path, default=Path(os.environ.get("CONFLUMIX_DEMO_DIR", str(sibling_demo))))
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--observe-seconds", type=int, default=360, choices=(0, 360))
    args = parser.parse_args()
    sys.path.insert(0, str(args.demo_root / "scripts"))
    from conflumix_demo import Client, load_env, load_demo_credentials

    evidence = {"startedUtc": datetime.now(timezone.utc).isoformat(), "checks": [], "matchingSamples": [], "businessWrites": 0}
    clients = {}

    def save():
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(json.dumps(evidence, indent=2), encoding="utf-8")

    def get(label, path, role=None, expected=(200,)):
        headers = {"Authorization": "Bearer " + clients[role].access_token} if role else {}
        started = time.perf_counter()
        status, body, response_headers, category = None, None, {}, None
        try:
            with urllib.request.urlopen(urllib.request.Request("http://127.0.0.1:5000" + path, headers=headers), timeout=25) as response:
                status, response_headers = response.status, response.headers
                body = json.load(response) if "json" in response.headers.get("Content-Type", "") else None
        except urllib.error.HTTPError as error:
            status, response_headers = error.code, error.headers
        except Exception as error:
            category = type(error).__name__
        row = {"check": label, "role": role, "status": status, "passed": status in expected,
               "clientMs": round((time.perf_counter() - started) * 1000, 3), "failureCategory": category,
               "privateNoStore": "private" in response_headers.get("Cache-Control", "") and "no-store" in response_headers.get("Cache-Control", ""),
               "correlation32": len(response_headers.get("X-Conflumix-Request-Id", "")) == 32}
        evidence["checks"].append(row)
        save()
        return row, body

    environment = load_env(str(args.demo_root / ".env"))
    for role in ("community", "professional", "haven"):
        try:
            client = Client(env=environment | load_demo_credentials(role), min_interval=0)
            client.login()
            clients[role] = client
            row, identity = get("Normal provider sign-in and API identity", "/api/auth/me", role)
            row["expectedIdentity"] = bool(identity and identity.get("email", "").lower() == client.email.lower())
            row["passed"] = row["passed"] and row["expectedIdentity"]
        except Exception as error:
            evidence["checks"].append({"check": "Normal provider sign-in", "role": role, "passed": False, "failureCategory": type(error).__name__})
        save()

    for label, path in (("API health", "/health"), ("Database readiness", "/health/db"),
                        ("TROVE discovery", "/api/trove/discovery?pageSize=2"),
                        ("RELAY discovery", "/api/reuse/discovery?pageSize=2"),
                        ("FORGE discovery analytics", "/api/tasks/discovery/analytics"),
                        ("HAVEN resource analytics", "/api/haven/resources/analytics"),
                        ("TROVE browse analytics", "/api/analytics/trove/browse")):
        get(label, path)

    for role in clients:
        for path in ("/api/account/profile", "/api/account/analytics"):
            get("Shared account read", path, role)
    cases = (
        ("TROVE owner intelligence", "/api/seller/trove/intelligence", "community"),
        ("Professional RELAY intelligence", "/api/seller/reuse/listings/intelligence", "professional"),
        ("Community RELAY intelligence", "/api/account/reuse/listings/intelligence", "community"),
        ("FORGE publisher intelligence", "/api/tasks/analytics/intelligence?role=publisher", "community"),
        ("FORGE solver intelligence", "/api/tasks/analytics/intelligence?role=solver", "professional"),
        ("HAVEN organization intelligence", "/api/haven/intelligence?role=organization", "haven"),
        ("HAVEN organization needs", "/api/haven/organization/needs", "haven"),
        ("HAVEN resource-owner intelligence", "/api/haven/intelligence?role=resource", "community"),
        ("HAVEN contribution claims", "/api/haven/contributions/claims", "community"),
    )
    for label, path, role in cases:
        if role in clients:
            get(label, path, role)
    organization_owned = False
    if "haven" in clients:
        row, body = get("Organization ownership prerequisite", "/api/haven/organization/me", "haven")
        organization_owned = row["passed"] and bool(body and body.get("organization"))
        _, needs = get("Owned need isolation prerequisites", "/api/haven/organization/needs", "haven")
        if isinstance(needs, dict) and needs.get("items"):
            need = needs["items"][0].get("id")
            if need:
                get("Existing owned need read", "/api/haven/organization/needs/" + need, "haven")
                if "community" in clients:
                    get("Foreign account private need denied", "/api/haven/organization/needs/" + need, "community", expected=(403, 404))
    if "community" in clients and "haven" in clients:
        _, resources = get("Owned resource isolation prerequisites", "/api/haven/my/resources", "community")
        if isinstance(resources, dict) and resources.get("items"):
            resource = resources["items"][0].get("id")
            if resource:
                get("Existing owned resource read", "/api/haven/my/resources/" + resource, "community")
                get("Foreign account private resource denied", "/api/haven/my/resources/" + resource, "haven", expected=(404,))
    for path in ("/api/account/profile", "/api/seller/trove/intelligence", "/api/seller/reuse/listings/intelligence",
                 "/api/tasks/analytics/intelligence?role=publisher", "/api/haven/matching?role=organization"):
        get("Anonymous protected rejection", path, expected=(401,))
    get("No public metrics endpoint", "/metrics", expected=(404,))

    if args.observe_seconds and organization_owned:
        started = time.monotonic()
        for index in range(19):
            delay = started + index * 20 - time.monotonic()
            if delay > 0:
                time.sleep(delay)
            sample = {"utc": datetime.now(timezone.utc).isoformat(), "elapsedSeconds": round(time.monotonic() - started, 3)}
            for name, path in (("matching", "/api/haven/matching?role=organization"), ("analytics", "/api/haven/matching/analytics")):
                row, _ = get("Sustained " + name, path, "haven")
                sample[name] = row
            evidence["matchingSamples"].append(sample)
            save()
        evidence["observationSeconds"] = round(time.monotonic() - started, 3)
    evidence["finishedUtc"] = datetime.now(timezone.utc).isoformat()
    save()
    print(json.dumps({"checks": len(evidence["checks"]), "passed": sum(x["passed"] for x in evidence["checks"]),
                      "failed": [x for x in evidence["checks"] if not x["passed"]], "matchingSamples": len(evidence["matchingSamples"])}))
    return 0 if all(x["passed"] for x in evidence["checks"]) else 1


if __name__ == "__main__":
    raise SystemExit(main())
