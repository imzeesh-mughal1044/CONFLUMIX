"""Read-only pre-migration acceptance. Uses approved existing demo credentials; never prints them."""
import sys as __credential_sys, os as __credential_os
__credential_sys.path.insert(0,__credential_os.path.join(__credential_os.environ.get("CONFLUMIX_DEMO_DIR","F:/CONFLUMIX-DEMO"),"scripts"))
import json
import os
from pathlib import Path
import urllib.error
import urllib.request
import uuid

base = os.environ.get("CONFLUMIX_API_URL", "http://localhost:5000").rstrip("/")
demo = Path(os.environ["CONFLUMIX_DEMO_DIR"])
env = __import__("conflumix_demo").load_env()
checks = 0


def request(path, method="GET", body=None, token=None, content_type="application/json"):
    headers = {"Content-Type": content_type}
    if token:
        headers["Authorization"] = "Bearer " + token
    raw = body if isinstance(body, bytes) else json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(base + path, data=raw, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=40) as r:
            return r.status, r.read()
    except urllib.error.HTTPError as e:
        return e.code, e.read()


def check(condition, label):
    global checks
    assert condition, label
    checks += 1


for path, method in [("/me", "GET"), ("/analytics", "GET"), ("/documents/" + str(uuid.uuid4()), "GET"), ("/documents/" + str(uuid.uuid4()), "DELETE")]:
    check(request("/api/haven/organization" + path, method)[0] == 401, "Anonymous route must reject")

accounts = [env, {**env, **__import__("conflumix_demo").load_demo_credentials("professional")}]
for credentials in accounts:
    req = urllib.request.Request(env["SUPABASE_URL"].rstrip("/") + "/auth/v1/token?grant_type=password",
                                 data=json.dumps({"email": credentials["DEMO_EMAIL"], "password": credentials["DEMO_PASSWORD"]}).encode(),
                                 headers={"apikey": env["SUPABASE_PUBLISHABLE_KEY"], "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=40) as r:
        token = json.load(r)["access_token"]
    status, body = request("/api/haven/organization/me", token=token)
    check(status == 503 and b"not ready" in body, "Migration absence must be explicit, never empty profile success")
    check(request("/api/haven/organization/me", "PUT", {"profile": {"name": "x"}}, token)[0] == 400, "Server draft-name validation")
    check(request("/api/haven/organization/me", "PUT", {"profile": {"name": "Test"}, "complete": True}, token)[0] == 400, "Server completion validation")
    boundary = "haven-test-boundary"
    raw = (f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="invalid.png"\r\nContent-Type: image/png\r\n\r\nNOT AN IMAGE\r\n--{boundary}--\r\n').encode()
    check(request("/api/haven/organization/documents/registration", "POST", raw, token, f"multipart/form-data; boundary={boundary}")[0] == 400, "Signature validation precedes storage")
    check(request("/api/notifications/counts", token=token)[0] == 200, "Existing notification read regression")

check(request("/health")[0] == 200, "API health")
check(request("/health/db")[0] == 200, "Database health")
print(f"HAVEN pre-migration HTTP: {checks} checks passed; no organization/document/payment write performed.")
