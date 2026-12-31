"""One approved optimized evaluation. NEVER run --approved without the lead's explicit gate approval.
Requires a newly loaded API with verified scheduler-off startup and one registered worker.
No retry, cookie export, logout, payment, decision or manual database mutation.
"""
import argparse
import json
import subprocess
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

parser=argparse.ArgumentParser()
parser.add_argument('--approved',action='store_true')
parser.add_argument('--api-process-id',type=int,required=True)
parser.add_argument('--api-log',type=Path,required=True)
args=parser.parse_args()
if not args.approved:
    parser.error('Explicit lead approval is required. No matching request was sent.')

def runtime_identity():
    command="@{owners=@(Get-NetTCPConnection -State Listen -LocalPort 5000 | Select-Object -ExpandProperty OwningProcess -Unique);startedUtc=([DateTimeOffset](Get-Process -Id "+str(args.api_process_id)+").StartTime).ToUniversalTime().ToString('O')}|ConvertTo-Json -Compress"
    return json.loads(subprocess.check_output(['powershell.exe','-NoProfile','-NonInteractive','-Command',command],text=True))
runtime=runtime_identity()
if runtime['owners']!=[args.api_process_id]:
    raise RuntimeError('API listener ownership changed; no matching request sent.')
started=datetime.fromisoformat(runtime['startedUtc'])
scheduled=None
registrations=None
for line in args.api_log.read_text(encoding='utf-8-sig',errors='replace').splitlines():
    try:
        record=json.loads(line[line.index('{'):])
        state=record.get('State',{})
        if state.get('ProcessId')!=args.api_process_id:
            continue
        if datetime.fromisoformat(record['Timestamp'])<started:
            continue
        if 'ScheduledEnabled' in state:
            scheduled=state['ScheduledEnabled']
        if record.get('Message','').startswith('HAVEN worker registration count '):
            registrations=state.get('Count')
    except (ValueError,KeyError):
        continue
if scheduled is not False or registrations!=1:
    raise RuntimeError('Scheduler-off/one-worker startup is not verified for this API; no matching request sent.')

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*_args,**_kwargs):
        return None
opener=urllib.request.build_opener(NoRedirect())
def get(path,token):
    request=urllib.request.Request('http://localhost:5000'+path,headers={'Authorization':'Bearer '+token})
    with opener.open(request,timeout=25) as response:
        return json.load(response)

sys.path.insert(0,'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client,load_env,load_demo_credentials
configuration=load_env('F:/CONFLUMIX-DEMO/.env')|load_demo_credentials('haven')
client=Client(env=configuration,min_interval=0)
client.login()
identity=get('/api/auth/me',client.access_token)
organization=get('/api/haven/organization/me',client.access_token)
if identity.get('email','').lower()!=configuration['DEMO_EMAIL'].lower() or organization.get('organization') is None:
    raise RuntimeError('Approved identity/organization ownership preflight failed; no matching request sent.')

marker=Path('.tmp/config08b-refresh-attempted.json')
if runtime_identity()!=runtime:
    raise RuntimeError('API process identity changed during authentication; no matching request sent.')
marker.parent.mkdir(exist_ok=True)
with marker.open('x',encoding='utf-8') as output:
    json.dump({'attemptClaimedAt':datetime.now(timezone.utc).isoformat(),'maximumAttempts':1},output)
result={'attempts':1,'retried':False,'apiProcessId':args.api_process_id,'scheduledWorkerEnabled':False,'registeredWorkers':1,'identityAndOwnershipVerified':True}
started=time.perf_counter()
request=urllib.request.Request('http://localhost:5000/api/haven/matching/refresh',method='POST',headers={'Authorization':'Bearer '+client.access_token})
try:
    with opener.open(request,timeout=125) as response:
        # Never export a response body, token or provider session.
        response.read(65536)
        result['status']=response.status
except urllib.error.HTTPError as error:
    result['status']=error.code
except Exception as error:
    result['errorCategory']=type(error).__name__
result['wallMs']=(time.perf_counter()-started)*1000
Path('docs/security/evidence/CONFIGURATION_08B_CONTROLLED.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print(json.dumps(result))
