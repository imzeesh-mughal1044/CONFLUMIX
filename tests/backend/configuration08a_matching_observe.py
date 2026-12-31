"""Six-minute scheduled-worker acceptance: authenticated GET only, no forced evaluation."""
import json
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

sys.path.insert(0,'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client,load_env,load_demo_credentials
configuration=load_env('F:/CONFLUMIX-DEMO/.env')|load_demo_credentials('haven')
client=Client(env=configuration,min_interval=0)
client.login()
def get(path):
    started=time.perf_counter()
    request=urllib.request.Request('http://localhost:5000'+path,headers={'Authorization':'Bearer '+client.access_token})
    try:
        with urllib.request.urlopen(request,timeout=25) as response:
            data=json.load(response)
            return response.status,data,round((time.perf_counter()-started)*1000,3)
    except urllib.error.HTTPError as error:
        body=json.loads(error.read())
        return error.code,body,round((time.perf_counter()-started)*1000,3)
    except Exception as error:
        return None,{'errorCategory':type(error).__name__},round((time.perf_counter()-started)*1000,3)

status,identity,_=get('/api/auth/me')
if status!=200 or identity.get('email','').lower()!=configuration['DEMO_EMAIL'].lower():
    raise RuntimeError('Owner identity preflight failed.')
status,organization,_=get('/api/haven/organization/me')
if status!=200 or organization.get('organization') is None:
    raise RuntimeError('Organization ownership preflight failed.')
samples=[]
target=Path('docs/security/evidence/CONFIGURATION_08A_OBSERVATION.json')
start=time.monotonic()
for index in range(19):
    remaining=start+index*20-time.monotonic()
    if remaining>0:time.sleep(remaining)
    sample={'observedAt':datetime.now(timezone.utc).isoformat(),'elapsedSeconds':round(time.monotonic()-start,3)}
    for label,path in [('matching','/api/haven/matching?role=organization'),('analytics','/api/haven/matching/analytics')]:
        status,body,ms=get(path)
        sample[label]={'status':status,'durationMs':ms,'errorCode':body.get('errorCode') if isinstance(body,dict) else None}
    samples.append(sample)
    target.write_text(json.dumps({'scheduledWindowSeconds':360,'forcedRefreshAttempts':0,'samples':samples},indent=2),encoding='utf-8')
    print(json.dumps({'sample':index,**sample}),flush=True)
