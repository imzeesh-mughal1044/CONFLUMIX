"""Fresh HTTP/CORS/auth-boundary audit; no valid credentials or database writes."""
import base64
import json
import re
import struct
import zlib
from pathlib import Path

import httpx

ROOT = Path(__file__).resolve().parents[2]
API = "http://localhost:5000"
WEB = "http://localhost:3000"
EMPTY = "00000000-0000-0000-0000-000000000000"


def verify_logo_png(data):
    """PNG container/CRC verification formerly supplied by Image.verify().

    The fixed shared logo is PNG; this is not a general image-upload validator.
    Actual pixel decoding is verified separately in the browser acceptance run.
    """
    assert data[:8] == b"\x89PNG\r\n\x1a\n" and len(data) <= 6 * 1024 * 1024
    assert all(0 < v <= 8192 for v in struct.unpack(">II", data[16:24]))
    offset, kinds = 8, []
    while offset < len(data):
        length = int.from_bytes(data[offset:offset + 4], "big")
        assert offset + length + 12 <= len(data)
        chunk = data[offset + 4:offset + 8 + length]
        assert zlib.crc32(chunk) == int.from_bytes(data[offset + 8 + length:offset + 12 + length], "big")
        kinds.append(chunk[:4])
        offset += length + 12
    assert kinds[0] == b"IHDR" and b"IDAT" in kinds and kinds[-1] == b"IEND"


def mapped_routes():
    sources = list((ROOT / "apps/api").glob("Task*Endpoints.cs")) + [ROOT / "apps/api/TaskExecutionAttachments.cs", ROOT / "apps/api/ForgeProfileEndpoints.cs"]
    routes = []
    for source in sources:
        text = source.read_text(encoding="utf-8-sig")
        groups = dict(re.findall(r'var\s+(\w+)\s*=\s*app\.MapGroup\("([^"]*)"\)', text))
        if source.name == "TaskExecutionAttachments.cs":
            groups["group"] = "/api/tasks/{taskId:guid}/workroom"
        for obj, method, route in re.findall(r'(\w+)\.Map(Get|Post|Put|Patch|Delete)\("([^"]*)"', text):
            routes.append((method.upper(), ("" if obj == "app" else groups[obj]) + route))
    return routes


def main():
    count = 0
    def check(condition, message):
        nonlocal count
        assert condition, message
        count += 1

    public = {"/api/tasks/categories", "/api/tasks/skills", "/api/tasks/discovery", "/api/tasks/discovery/analytics", "/api/tasks/discovery/references", "/api/tasks/public/{identifier}"}
    private = [(method, path) for method, path in mapped_routes() if path not in public]
    # This deliberately invalid/unsigned expired fixture tests rejection, not the expiry of a valid signed credential.
    encode = lambda value: base64.urlsafe_b64encode(json.dumps(value).encode()).decode().rstrip("=")
    invalid = encode({"alg": "none"}) + "." + encode({"sub": "not-a-uuid", "exp": 1, "aud": "authenticated"}) + "."
    with httpx.Client(timeout=60, follow_redirects=False) as client:
        for method, template in private:
            path = re.sub(r"\{\w+:guid\}", EMPTY, template).replace("{role}", "publisher").replace("{operation}", "start")
            for headers in ({}, {"Authorization": "Bearer " + invalid}):
                upload = method == "POST" and (path.endswith("/attachments") or path.endswith("/profiles/photo"))
                # Match the actual file endpoint contract so content-type rejection cannot mask authentication.
                body = {"files": {"file": ("audit.png", b"invalid-file-never-store", "image/png")}} if upload else ({"json": {}} if method != "GET" else {})
                response = client.request(method, API + path, headers=headers, **body)
                check(response.status_code == 401, f"{method} {template}: expected 401, got {response.status_code}")
        for operation in ("note", "submit", "revision", "complete", "cancel", "review"):
            check(client.post(f"{API}/api/tasks/{EMPTY}/workroom/{operation}", json={}).status_code == 401, operation)
        for path in (f"/api/tasks/not-a-uuid/workroom", f"/api/tasks/not-a-uuid/edit"):
            check(client.get(API + path).status_code == 404, "Malformed constrained UUID must not resolve")
        all_tasks = client.get(API + "/api/tasks/discovery?pageSize=48").json()
        check(len({t["id"] for t in all_tasks["items"]}) == len(all_tasks["items"]), "Duplicate public tasks")
        check(all(t["status"] != "draft" and not t["isOwner"] and not t["canEdit"] and not t["canClose"] for t in all_tasks["items"]), "Guest owner/draft exposure")
        check(all(not any(k in t for k in ("ownerEmail", "phone", "whatsapp", "solverEmail")) for t in all_tasks["items"]), "Private contact fields exposed")
        page_ids = []
        for page in range(1, all_tasks["total"] + 1):
            response = client.get(f"{API}/api/tasks/discovery?page={page}&pageSize=1").json()
            page_ids.extend(t["id"] for t in response["items"])
        check(len(page_ids) == all_tasks["total"] and len(set(page_ids)) == len(page_ids), "Pagination omission/duplication")
        for query in ("?status=open", "?sort=deadline", "?q=Website", "?category=web-development", "?skill=web-development", "?q=%27%3BSELECT%201%3B--"):
            check(client.get(API + "/api/tasks/discovery" + query).status_code == 200, "Public filter/search failed")
        check(client.get(API + "/api/tasks/public/" + EMPTY).status_code == 404, "Missing task should be 404")
        for origin, expected in ((WEB, WEB), ("https://untrusted.example.invalid", None)):
            response = client.options(API + "/api/tasks/profiles/me", headers={"Origin": origin, "Access-Control-Request-Method": "GET"})
            check(response.headers.get("access-control-allow-origin") == expected, "CORS origin isolation")
        for path in ("/tasks", "/tasks/browse", "/new-products", "/reuse", "/donations", "/auth/login"):
            check(client.get(WEB + path).status_code == 200, f"Public frontend {path}")
        for path in ("/dashboard", "/account/reviews", "/dashboard/tasks/posted", "/dashboard/tasks/proposals", "/dashboard/tasks/publisher", "/dashboard/tasks/solver"):
            response = client.get(WEB + path)
            check(response.status_code == 307 and "/auth/" in response.headers.get("location", ""), f"Guest protection {path}")
        response = client.get(WEB + "/CONFLUMIX_nav.png", headers={"Cache-Control": "no-cache"})
        check(response.status_code == 200, "Shared raw logo unavailable")
        verify_logo_png(response.content)
        print(json.dumps({"assertions": count, "mapped_forge_routes": len(mapped_routes()), "private_route_templates": len(private), "persisted_public_tasks": all_tasks["total"], "status": "PASS"}))
        print("READ ONLY/no valid sessions. Invalid unsigned expired fixture rejection does not independently certify expiry handling of a valid signed token. Cross-account HTTP/browser acceptance remains separate.")


if __name__ == "__main__":
    main()
