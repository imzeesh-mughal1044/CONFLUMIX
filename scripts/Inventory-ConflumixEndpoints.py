"""Static route review aid; unresolved expressions are explicit, not guessed.

This does not establish authorization from a hidden button, file name, or
keyword. Runtime metadata and handler review remain necessary for acceptance.
"""
import csv
import re
from pathlib import Path

rows = []
for source in sorted(Path("apps/api").glob("*.cs")):
    text = source.read_text(encoding="utf-8-sig")
    groups = list(re.finditer(r'var\s+(\w+)\s*=\s*(\w+)\.MapGroup\("([^"]*)"\)([^;]*);', text))
    for match in re.finditer(r'(\w+)\.Map(Get|Post|Put|Patch|Delete|Methods)\(\s*"([^"]*)"', text):
        receiver, method, route = match.groups()
        applicable = [g for g in groups if g.start() < match.start() and g[1] == receiver]
        group = applicable[-1] if applicable else None
        group_chain = group[4] if group else ""
        # Route registration suffix only: do not infer auth from a handler body.
        line_end = text.find("\n", match.end())
        registration_line = text[match.start():line_end if line_end >= 0 else len(text)]
        full_route = (group[3] if group else "") + route
        resolution = "literal app route / literal group prefix"
        if not group and receiver not in ("app", "routes", "endpoints"):
            resolution = f"REVIEW receiver {receiver}; prefix may be unresolved"
        line = text.count("\n", 0, match.start()) + 1
        inherited_auth = "RequireAuthorization" in group_chain
        local_auth = "RequireAuthorization" in registration_line
        auth = "RequireAuthorization in literal group" if inherited_auth else "No group authorization inferred"
        if local_auth:
            auth += "; RequireAuthorization appears on registration line (review multiline lambda)"
        rates = re.findall(r'RequireRateLimiting\(([^)]*)\)', group_chain + " " + registration_line)
        rows.append({
            "method": method.upper(), "route": full_route,
            "source": f"{source.as_posix()}:{line}", "resolution": resolution,
            "authentication_source": auth,
            "authorization_and_ownership": "Review handler and called helpers; no whole-endpoint security claim from static extraction",
            "input_validation": "Review typed request model, query/route parser and handler",
            "request_size_limit": "Review endpoint attributes plus host defaults",
            "rate_limit_source": " | ".join(rates) or "No named policy inferred on literal group/registration line; inspect global policy",
            "classification": "Private pending handler review" if inherited_auth or local_auth else "Public/signature/handler authorization requires review",
            "database_operation": "Review actual SQL/transaction; HTTP method alone is not proof",
            "cache_eligibility": "No shared cache for private/payment/auth/availability state; reference routes reviewed separately",
            "existing_tests": "See tests/backend, tests/integration and dated domain verification; not inferred from file name",
            "final_verification": "Static candidate inventory; runtime metadata and complete handler acceptance outstanding",
        })
output = Path("docs/security/API_ENDPOINT_INVENTORY.csv")
output.parent.mkdir(parents=True, exist_ok=True)
with output.open("w", newline="", encoding="utf-8-sig") as stream:
    writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
    writer.writeheader()
    writer.writerows(rows)
print(f"{len(rows)} literal route registrations inventoried; no runtime coverage assertion.")
