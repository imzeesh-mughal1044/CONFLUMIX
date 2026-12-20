"""Read-only public HTTP acceptance. No credentials, fixtures or business writes."""
import json
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

BASE = "http://localhost:5000"
checks = []


def read(path, expected=200):
    try:
        with urllib.request.urlopen(BASE + path, timeout=35) as response:
            status, raw = response.status, response.read()
            headers = dict(response.headers)
    except urllib.error.HTTPError as error:
        status, raw, headers = error.code, error.read(), dict(error.headers)
    assert status == expected, (path, status, expected)
    checks.append({"path": path, "status": status})
    return json.loads(raw) if raw else None, headers


def discovery(**query):
    return read("/api/discovery?" + urllib.parse.urlencode(query))[0]


all_rows = discovery(pageSize=48)
assert len({(row["mode"], row["id"]) for row in all_rows["items"]}) == len(all_rows["items"])
assert all(row["href"].startswith("/") and row["title"] for row in all_rows["items"])
modes = ("new-products", "reuse", "tasks", "donations")
totals = {}
for mode in modes:
    result = discovery(mode=mode, pageSize=48)
    totals[mode] = result["total"]
    assert all(row["mode"] == mode for row in result["items"])
assert sum(totals.values()) == all_rows["total"]
first = discovery(page=1, pageSize=1)
second = discovery(page=2, pageSize=1)
if all_rows["total"] > 1:
    assert (first["items"][0]["mode"], first["items"][0]["id"]) != (second["items"][0]["mode"], second["items"][0]["id"])
    assert first["total"] == second["total"] == all_rows["total"]
low = discovery(sort="price-low", pageSize=48)
prices = [row["price"] if row["price"] is not None else row["budget"] for row in low["items"]]
known = [p for p in prices if p is not None]
assert known == sorted(known)
assert prices == known + [None] * (len(prices) - len(known))
empty = discovery(q="conflumix-unmatched-readonly-acceptance-20261220")
assert empty["total"] == 0 and empty["items"] == []
if all_rows["items"]:
    category = all_rows["items"][0]["category"]
    result = discovery(category=category)
    assert all(row["category"] == category for row in result["items"])
    locality = next((row["locality"] for row in all_rows["items"] if row["locality"]), None)
    if locality:
        result = discovery(locality=locality)
        assert all(row["locality"].casefold() == locality.casefold() for row in result["items"])
read("/api/discovery/references")
for query in ("mode=invalid", "page=0", "pageSize=49", "min=-1", "min=10&max=1", "kind=resource", "q=a&q=b", "unexpected=x"):
    read("/api/discovery?" + query, 400)
for path in ("/api/account/owned-items", "/api/account/items/00000000-0000-0000-0000-000000000001/lifecycle", "/api/account/item-transitions/00000000-0000-0000-0000-000000000001"):
    read(path, 401)
out = Path(__file__).resolve().parents[2] / "tmp/shared-platform-20261220/discovery-acceptance.json"
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(json.dumps({"boundary": "Actual anonymous HTTP reads; no authenticated acceptance", "totals": totals, "checks": checks}, indent=2), encoding="utf-8")
print(f"PASS {len(checks)} public discovery/auth-boundary HTTP checks; no business writes")
