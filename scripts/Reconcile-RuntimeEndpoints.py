"""Reconcile effective metadata and actual anonymous HTTP results; no Git writes."""
import csv
import json
import sys
from pathlib import Path

runtime = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
acceptance = json.loads(Path(sys.argv[2]).read_text(encoding="utf-8"))
target = Path("docs/security/API_ENDPOINT_INVENTORY.csv")
old = list(csv.DictReader(target.open(encoding="utf-8-sig", newline="")))
lookup = {(row["method"], row["route"].rstrip("/")): row for row in old}
observed = {(row.get("method"), row.get("route")): row for row in acceptance["results"]}
fields = ["method", "route", "marketplace", "source", "handler", "resolution", "authentication_source", "authorization_and_ownership",
          "declared_input_contract",
          "input_validation", "request_size_limit", "rate_limit_source", "classification", "database_operation",
          "cache_eligibility", "existing_tests", "final_verification"]
rows = []
for endpoint in runtime["endpoints"]:
    for method in endpoint["methods"]:
        route = endpoint["route"]
        row = lookup.get((method, route.rstrip("/")), {}).copy()
        result = observed.get((method, route))
        row.update(method=method, route=route, handler=endpoint["handler"],
                   marketplace="TROVE" if "/trove/" in route else "RELAY" if "/reuse/" in route else "FORGE" if "/tasks/" in route or "/forge/" in route else "HAVEN" if "/haven/" in route else "Shared",
                   source=row.get("source") or "apps/api/" + (endpoint["handler"] or "Program").split(".")[-2] + ".cs; inspect handler",
                   resolution="Effective ASP.NET RouteEndpoint metadata; host/workers not started during export",
                   authentication_source=endpoint["authorization"],
                   authorization_and_ownership="Anonymous 401 verified" if result and result["passed"] else "Public handler; review eligibility/signature/state checks",
                   declared_input_contract=json.dumps({"body":endpoint.get("bodyContract"),"parameters":endpoint.get("declaredParameters"),"acceptedTypes":endpoint.get("acceptedTypes")},separators=(",",":")),
                   input_validation=row.get("input_validation") or "Typed handler and domain validators; per-field acceptance not inferred from metadata",
                   request_size_limit=str(endpoint.get("bodyLimitBytes",8388608))+" bytes; JSON maximum depth "+str(endpoint.get("jsonMaximumDepth",32))+"; narrower per-file/domain bounds remain additional",
                   rate_limit_source="Global plus " + str(endpoint["ratePolicy"] or "no named policy"),
                   classification="Private" if endpoint["authorization"] == "required" else "Public metadata; not unconditional data release",
                   database_operation="Inspect handler SQL/transaction; method is not proof of operation or authorization",
                   cache_eligibility="Private/mutation decisions no shared HTTP cache; bounded public reference/computation cache only",
                   existing_tests="tests/integration/endpoint-authorization-readonly.cjs; domain suites/checklists",
                   final_verification="Anonymous 401 over actual HTTP; authenticated ownership/input/CRUD not certified by this sweep" if result and result["passed"] else "Excluded from mutation sweep; public handlers require individual safe fixtures/read-only acceptance")
        rows.append({field: row.get(field, "") for field in fields})
with target.open("w", encoding="utf-8", newline="") as output:
    writer = csv.DictWriter(output, fieldnames=fields)
    writer.writeheader()
    writer.writerows(rows)
print(json.dumps({"runtime_endpoints": runtime["count"], "method_route_rows": len(rows),
                  "anonymous_rejections_verified": sum(row["authorization_and_ownership"] == "Anonymous 401 verified" for row in rows),
                  "public_mutations": [{"method": row["method"], "route": row["route"]} for row in rows if row["classification"] != "Private" and row["method"] not in ["GET", "HEAD", "OPTIONS"]]}))
