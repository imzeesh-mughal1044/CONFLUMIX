"""Source-derived supplementary Next/FastAPI inventory; no requests or secrets."""
import ast
import csv
import re
from pathlib import Path

fields = ["service", "method", "route", "source", "handler", "authentication", "authorization_ownership",
          "validation_bounds", "rate_admission", "classification", "database_operation", "cache_eligibility", "verification", "limitation"]
rows = []
for source in sorted(Path("apps/web/src/app").rglob("route.ts")):
    text = source.read_text(encoding="utf-8-sig")
    route = "/" + source.parent.relative_to("apps/web/src/app").as_posix()
    for match in re.finditer(r"export async function (GET|POST|PUT|PATCH|DELETE|OPTIONS|HEAD)\(", text):
        security = route == "/auth/security"
        callback = route == "/auth/callback"
        rows.append(dict(zip(fields, ["Next", match[1], route, source.as_posix(), match[1],
            "Verified provider user/claims" if security else "Provider PKCE code exchange" if callback else "Development only; production404",
            "Own factor + recent AMR/AAL checks" if security else "Bounded internal next and normal profile sync" if callback else "Exact Origin; no identity mutation",
            "8KiB JSON/action/password validation" if security else "SDK validates exchange; safe return path" if callback else "Allowlisted stage query; no body processing",
            "5/account/min;512 partitions" if security else "Provider/platform limits; no added distributed quota",
            "Private authentication; no response-body/session export", "Provider Auth; normal API profile sync only on callback", "private,no-store",
            "Account security19policy/19browser; callback source review" if security else "Callback source/build; live Google not exercised" if callback else "Source gate reviewed; no production stage logs",
            "No global BFF/session migration or deployed callback certification"])))

source = Path("services/analytics/src/main.py")
tree = ast.parse(source.read_text(encoding="utf-8-sig"))
for function in ast.walk(tree):
    if not isinstance(function, (ast.FunctionDef, ast.AsyncFunctionDef)):
        continue
    for decorator in function.decorator_list:
        if not (isinstance(decorator, ast.Call) and isinstance(decorator.func, ast.Attribute) and
                isinstance(decorator.func.value, ast.Name) and decorator.func.value.id == "app" and
                decorator.func.attr in {"get", "post"} and decorator.args and isinstance(decorator.args[0], ast.Constant)):
            continue
        route = decorator.args[0].value
        public = route == "/health"
        rows.append(dict(zip(fields, ["FastAPI", decorator.func.attr.upper(), route, f"{source.as_posix()}:{function.lineno}", function.name,
            "Public liveness" if public else "Server shared key before body/cache; required outside development",
            "ASP.NET scopes persisted input; Python is not a browser DB authority",
            "16MiB/4096 chunks; typed Pydantic request and domain cleaning" if not public else "No business payload",
            "2 active/non-health/worker;503 Retry-After2", "Private scoped analytical inputs" if not public else "Liveness metadata",
            "None; API supplies authorized records", "Account/endpoint/input digest30s where eligible; otherwise fresh; HTTP no-store",
            "Python413 scoped regression suite; service auth/admission/cache fixtures", "No all-endpoint live ownership or host-capacity certification"])))

# The source uses the framework defaults; list their separate control boundary.
for route in ["/openapi.json", "/docs", "/docs/oauth2-redirect", "/redoc"]:
    rows.append(dict(zip(fields, ["FastAPI", "GET/HEAD", route, source.as_posix(), "FastAPI default documentation",
        "Same shared-key middleware; no public exception", "No account/business authority", "Framework-generated documentation/schema",
        "Same non-health2-active admission", "Schema metadata", "None", "HTTP no-store", "Protected schema fixture/source review", "Source/default registration; recheck installed runtime after framework upgrades"])))

target = Path("docs/security/SUPPLEMENTAL_ENDPOINT_INVENTORY.csv")
with target.open("w", encoding="utf-8", newline="") as handle:
    writer = csv.DictWriter(handle, fieldnames=fields)
    writer.writeheader()
    writer.writerows(rows)
print(f"Supplementary inventory: {len(rows)} Next/FastAPI route rows (framework docs combine GET/HEAD); no live requests.")
