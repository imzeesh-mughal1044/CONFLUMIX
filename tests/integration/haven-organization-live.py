"""Bounded approved-account HAVEN acceptance. Creates labelled fixtures; exact cleanup is mandatory."""
import base64
from concurrent.futures import ThreadPoolExecutor
import json
import os
from pathlib import Path
import sys
import urllib.error
import urllib.request
import uuid

demo=Path(os.environ["CONFLUMIX_DEMO_DIR"])
sys.path.insert(0,str(demo/"scripts"))
from conflumix_demo import Client

base=os.environ.get("CONFLUMIX_API_URL","http://localhost:5000")
a=Client(min_interval=0);a.api_base=base;a.login()
b=Client(env={**a.env,**__import__("conflumix_demo").load_demo_credentials("professional")},min_interval=0);b.api_base=base;b.login()
clients=[a,b]
manifest_path=Path(os.environ.get("HAVEN_TEST_MANIFEST",".tmp/haven-live-manifest.json"))
manifest={"prefix":"HAVEN acceptance "+uuid.uuid4().hex[:12],"organizations":[],"documents":[],"checks":[]}


def record(label):
    manifest["checks"].append(label);manifest_path.write_text(json.dumps(manifest,indent=2),encoding="utf-8")


def call(client,path="/me",method="GET",body=None,raw=None,mime="application/json"):
    headers={"Authorization":"Bearer "+client.access_token,"Content-Type":mime}
    req=urllib.request.Request(base+"/api/haven/organization"+path,data=raw if raw is not None else json.dumps(body).encode() if body is not None else None,headers=headers,method=method)
    try:
        with urllib.request.urlopen(req,timeout=45) as r:
            data=r.read();return r.status,json.loads(data) if "json" in r.headers.get("Content-Type","") else data,dict(r.headers)
    except urllib.error.HTTPError as e:
        data=e.read();return e.code,json.loads(data) if "json" in e.headers.get("Content-Type","") else data,dict(e.headers)


def expect(status,result,label):
    assert result[0]==status,f"{label}: expected {status}, got {result[0]} {str(result[1])[:250]}"
    record(label);return result[1]


def profile(name):
    return {"name":name,"organizationType":"ngo","mission":"Bounded integration fixture",
            "description":"Temporary labelled acceptance organization; not a real charity.","email":"haven-acceptance@example.org",
            "phone":"+923001234567","address":"Test office","city":"Karachi","operationalArea":"Karachi",
            "representative":"Acceptance representative","designation":"Coordinator","beneficiaryGroups":["Test groups"],
            "socialLinks":[],"registrationNumber":"","whatsapp":"","website":"","previousActivities":"","establishmentYear":None}


for client in clients:
    initial=expect(200,call(client),"Initial owned profile read")
    assert initial["organization"] is None,"Refusing to overwrite an existing organization"

with ThreadPoolExecutor(max_workers=3) as pool:
    results=list(pool.map(lambda _:call(a,method="PUT",body={"profile":{"name":manifest["prefix"]+" A"},"version":0}),range(3)))
assert sorted(r[0] for r in results)==[200,409,409],[(r[0],r[1]) for r in results]
org_a=next(r[1]["id"] for r in results if r[0]==200)
manifest["organizations"].append({"id":org_a,"name":manifest["prefix"]+" A"})
record("Concurrent creation: exactly one success, two version conflicts")
state=expect(200,call(a),"Draft persistence read")
assert not state["eligible"] and state["completeness"]["completed"]==1
expect(409,call(a,"/analytics"),"Incomplete organization denied analytics")
expect(400,call(a,method="PUT",body={"profile":{"name":manifest["prefix"]+" A"},"version":1,"complete":True}),"Incomplete completion rejected")
p=profile(manifest["prefix"]+" A")
expect(200,call(a,method="PUT",body={"profile":p,"version":1,"complete":True,"verificationStatus":"verified"}),"Complete unverified organization")
state=expect(200,call(a),"Complete profile persistence")
assert state["eligible"] and state["organization"]["verificationStatus"]=="unverified" and state["completeness"]["completed"]==12
record("Completion grants Studio eligibility without changing authenticity")
p["mission"]="Edited persisted mission"
expect(200,call(a,method="PUT",body={"profile":p,"version":2}),"Profile editing")
expect(409,call(a,method="PUT",body={"profile":p,"version":2}),"Stale profile write rejected")
assert expect(200,call(a),"Edited profile reload")["organization"]["profile"]["mission"]==p["mission"]
expect(400,call(a,method="PUT",body={"profile":{**p,"phone":""},"version":3}),"Complete profile cannot become incomplete")

pb=profile(manifest["prefix"]+" B")
created=expect(200,call(b,method="PUT",body={"profile":pb,"version":0,"complete":True,"ownerUserId":org_a,"organizationId":org_a}),"Second-account independent organization")
org_b=created["id"];manifest["organizations"].append({"id":org_b,"name":pb["name"]});record("Second fixture recorded")
assert org_b!=org_a
assert expect(200,call(a),"First-account isolation")["organization"]["id"]==org_a
assert expect(200,call(b),"Second-account isolation")["organization"]["id"]==org_b

png=base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a0b8AAAAASUVORK5CYII=")
for kind in ["registration","logo"]:
    boundary="haven-"+uuid.uuid4().hex
    raw=(f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="haven-acceptance.png"\r\nContent-Type: image/png\r\n\r\n').encode()+png+f'\r\n--{boundary}--\r\n'.encode()
    doc=expect(200,call(a,"/documents/"+kind,"POST",raw=raw,mime="multipart/form-data; boundary="+boundary),"Private "+kind+" upload")
    manifest["documents"].append({"id":doc["id"],"organizationId":org_a,"kind":kind});record("Document fixture recorded")
    downloaded=call(a,"/documents/"+doc["id"])
    expect(200,downloaded,"Owner private document download")
    assert downloaded[1]==png and "no-store" in downloaded[2].get("Cache-Control","")
    assert downloaded[2].get("X-Content-Type-Options")=="nosniff"
    expect(404,call(b,"/documents/"+doc["id"]),"Other account document denied")
    expect(404,call(b,"/documents/"+doc["id"],"DELETE"),"Other account document removal denied")

doc=manifest["documents"][0]
expect(204,call(a,"/documents/"+doc["id"],"DELETE"),"Owner document access removal")
expect(404,call(a,"/documents/"+doc["id"]),"Removed document download denied")
for client in clients:
    analytics=expect(200,call(client,"/analytics"),"Authorized SQL to Python dashboard")
    assert analytics["state"]=="empty" and analytics["completionRate"] is None and analytics["resourceCount"]==0
record("Empty persisted dashboard and undefined denominator")
print(f"HAVEN live API: {len(manifest['checks'])} checks passed. Labelled fixtures recorded for required guarded cleanup.")
