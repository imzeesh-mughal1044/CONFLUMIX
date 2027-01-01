"""Authenticated FORGE payment reads/guards; --checkout opens one authorized manual Sandbox session.
Never submits a payment. Uses existing external demo configuration without printing credentials.
"""
import concurrent.futures
import json
import os
import sys
import time
import httpx
from pathlib import Path
from urllib.parse import urlparse, parse_qs

demo=Path(os.environ.get("CONFLUMIX_DEMO_DIR","F:/CONFLUMIX-DEMO"))
sys.path.insert(0,str(demo/"scripts"))
from conflumix_demo import Client,load_env,ApiError

class TestClient(Client):
    def login(self):
        for attempt in range(3):
            try:
                with httpx.Client(timeout=60,trust_env=False) as transport:
                    response=transport.post(self.sb_url+'/auth/v1/token?grant_type=password',headers={'apikey':self.sb_key},json={'email':self.email,'password':self.password})
                    response.raise_for_status();data=response.json();self.access_token=data['access_token'];self.auth_user=data['user'];return self
            except httpx.TransportError:
                if attempt==2:raise
                time.sleep(2)
    def api(self,*args,**kwargs):
        try:return super().api(*args,**kwargs)
        except ApiError as error:return error.status,error.body,{}

base=load_env(str(demo/".env"));other=__import__("conflumix_demo").load_demo_credentials("professional")
a=TestClient(base,min_interval=.2).login();b=TestClient({**base,**other},min_interval=.2).login()
manifest=Path('.tmp/forge-manual-acceptance.json');record=json.loads(manifest.read_text());task=record['taskId']
path=f'/api/tasks/{task}/payment'
checks=[]
def check(ok,label):
    assert ok,label
    checks.append(label);print('PASS:',label)

publisher=a.api_ok(path);solver=b.api_ok(path)
check(publisher['eligible'] and solver['eligible'],'Both participants read accepted assignment payment')
check(publisher['agreedCompensation']==100 and solver['agreedCompensation']==100,'Compensation comes from persisted final agreement')
check(not solver['canPay'] and not solver['canResume'],'Solver has no initiation action')
check(b.api(path+'/checkout',method='POST')[0]==403,'Solver cannot pay for publisher')
check(a.api(path+'/checkout',method='POST',json_body={'amountMinor':1})[0]==400,'Client amount body rejected')
check(a.api(path+'/checkout?amountMinor=1',method='POST')[0]==400,'Client amount query rejected')
missing='/api/tasks/00000000-0000-0000-0000-000000000000/payment'
check(a.api(missing)[0]==404 and a.api(missing+'/checkout',method='POST')[0]==404,'Unrelated or missing assignment cannot be read or paid')
for endpoint in ['/api/trove/orders','/api/reuse/orders']:
    # Existing shared merchandise adapters must remain independently authenticated/scoped.
    status,_,_=a.api(endpoint)
    check(status==200,'Existing merchandise read remains available: '+endpoint)
analysis=a.api_ok('/api/tasks/analytics/payments?role=publisher')
check('verifiedSandboxValue' in analysis and 'completedAgreedValue' in analysis,'Python gateway separates Sandbox payments from contract values')
a.login();again=a.api_ok(path)
check(again['payment']==publisher['payment'],'Payment and attempt history persist after reauthentication')
if '--checkout' in sys.argv:
    # These calls may obtain multiple hosted passports, but must share ONE payable tracker.
    def initiate(_):
        client=TestClient(base,min_interval=.1);client.access_token=a.access_token
        status,body,_=client.api(path+'/checkout',method='POST');return status,body
    with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:results=list(pool.map(initiate,range(3)))
    successes=[body for status,body in results if status==200]
    check(bool(successes) and all(status in (200,409) for status,_ in results),'Concurrent checkout safely creates or resumes one session')
    trackers=set()
    for result in successes:
        parsed=urlparse(result['checkoutUrl']);q=parse_qs(parsed.query);trackers.add(q['tracker'][0])
        check(parsed.scheme=='https' and parsed.netloc=='sandbox.api.getsafepay.com','Hosted checkout uses shared Sandbox provider')
        returned=urlparse(q['redirect_url'][0]);check(returned.path==f'/dashboard/tasks/work/{task}' and parse_qs(returned.query)=={'verifyPayment':['1']} and returned.fragment=='payment','Return URL preserves task identity and verification marker')
    check(len(trackers)==1,'Only one provider tracker across duplicate initiations')
    current=a.api_ok(path);check(len(current['payment']['attempts'])==1 and current['payment']['state']=='pending_sandbox','Exactly one persistent pending attempt; no payment submitted')
    verified=a.api_ok(path+'/verify',method='POST');check(verified['payment']['state']=='pending_sandbox','Actual provider reports unpaid pending checkout')
    record.update({'paymentId':current['payment']['id'],'attemptId':current['payment']['attempts'][0]['id'],'stage':'manual_checkout_ready'})
    manifest.write_text(json.dumps(record,indent=2))
    Path('.tmp/forge-manual-checkout.private.json').write_text(json.dumps(successes[0]))
elif '--unstarted' in sys.argv:
    check(publisher['payment'] is None and publisher['canPay'],'Eligible publisher is ready for manual initiation with no payment created')
    verified=a.api_ok(path+'/verify',method='POST')
    check(verified['payment'] is None,'Verification without an attempt creates no payment')
else:
    check(publisher['payment']['state']=='sandbox_confirmed','Technical provider verification persisted')
    check(a.api(path+'/checkout',method='POST')[0]==409,'Already verified assignment cannot be paid twice')
Path('.tmp/forge-payment-http-results.json').write_text(json.dumps(checks,indent=2))
