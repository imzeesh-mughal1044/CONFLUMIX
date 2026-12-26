"""Authenticated GET-only acceptance with existing authorized accounts. No artificial activity."""
import concurrent.futures
import json
import sys
import urllib.error
import urllib.request
from pathlib import Path
import os

demo_root=Path(os.environ.get('CONFLUMIX_DEMO_ROOT',str(Path(__file__).resolve().parents[3]/'CONFLUMIX-DEMO')))
sys.path.insert(0,str(demo_root/'scripts'))
from conflumix_demo import Client,load_env

root=Path('.tmp/haven-intelligence');root.mkdir(parents=True,exist_ok=True)
phase=sys.argv[1] if len(sys.argv)>1 else 'before'
checks=[]
def check(name,passed,detail=None):
    checks.append(dict(name=name,passed=bool(passed),detail=detail))
    (root/f'http-{phase}.json').write_text(json.dumps(checks,indent=2))
    if not passed:raise AssertionError(name+': '+str(detail))
def get(path,token=None):
    request=urllib.request.Request('http://localhost:5000'+path,headers={'Authorization':'Bearer '+token} if token else {})
    try:
        with urllib.request.urlopen(request,timeout=90) as response:return response.status,json.load(response),dict(response.headers)
    except urllib.error.HTTPError as e:return e.code,None,dict(e.headers)
def private(value):
    forbidden={'visitor','visitor_key','contributor','donor_user_id','beneficiaries','paymentReference','events','observations'}
    return any(k in forbidden and v is not None for k,v in value.items()) or any(private(v) for v in value.values()) if isinstance(value,dict) else any(private(v) for v in value) if isinstance(value,list) else False
env=load_env(str(demo_root/'.env'))
settings={'rehan':env,'zeeshan':env|json.loads((demo_root/'relay/credentials.local.json').read_text())}
data={};clients={}
for name,configuration in settings.items():
    client=Client(env=configuration,min_interval=0);client.login();clients[name]=client
    code,profile,_=get('/api/auth/me',client.access_token)
    check(name+' actual account identity',code==200 and profile['email'].lower()==configuration['DEMO_EMAIL'].lower())
    code,org,_=get('/api/haven/organization/me',client.access_token)
    check(name+' current organization ownership checked',code==200)
    code,body,headers=get('/api/haven/intelligence?role=resource',client.access_token)
    check(name+' own resource report',code==200,code)
    check(name+' private no-store','no-store' in headers.get('Cache-Control','') and 'private' in headers.get('Cache-Control',''))
    check(name+' aggregate privacy',not private(body))
    check(name+' no invented attribution',body['attribution']['value'] is None and body['saveMetrics']['status']=='unavailable')
    check(name+' need quantities absent from resource report',body['quantities']==[])
    check(name+' per-resource engagement reconciliation',sum(e['engagement']['totals']['detail_view'] for e in body['entities'])==body['audience']['totals']['detail_view'])
    data[name]=body
    if org.get('organization') is None:
        check(name+' no organization authorization',get('/api/haven/intelligence?role=organization',client.access_token)[0]==409)
    for suffix in ('&role=organization','&frequency=hourly','&status=paid','&entityId=bad','&category=bad','&locationId=bad','&from=2027-01-01','&from=2025-01-01','&from=2026-12-20&to=2026-12-01','&frequency=daily&frequency=weekly','&owner=foreign','&mechanism=automatic_deduction'):
        check(name+' rejects '+suffix,get('/api/haven/intelligence?role=resource'+suffix,client.access_token)[0]==400)
    check(name+' unknown owned resource denied',get('/api/haven/intelligence?role=resource&entityId=00000000-0000-0000-0000-000000000001',client.access_token)[0]==404)
for name,other in (('rehan','zeeshan'),('zeeshan','rehan')):
    if data[name]['entities']:
        record=data[name]['entities'][0]['id']
        code,one,_=get('/api/haven/intelligence?role=resource&entityId='+record,clients[name].access_token)
        check(name+' individual resource drill',code==200 and len(one['entities'])==1)
        check(other+' foreign resource denied',get('/api/haven/intelligence?role=resource&entityId='+record,clients[other].access_token)[0]==404)
check('Anonymous organization denied',get('/api/haven/intelligence?role=organization')[0]==401)
check('Anonymous resource denied',get('/api/haven/intelligence?role=resource')[0]==401)
with concurrent.futures.ThreadPoolExecutor(max_workers=5) as pool:
    responses=list(pool.map(lambda _:get('/api/haven/intelligence?role=resource',clients['zeeshan'].access_token),range(5)))
check('Bounded concurrent source reads',all(c in (200,503) for c,_,_ in responses) and any(c==200 for c,_,_ in responses),[c for c,_,_ in responses])
pressured=[h for c,_,h in responses if c==503]
check('Source admission rejects explicitly with retry guidance',bool(pressured) and all(h.get('Retry-After')=='2' for h in pressured),[h.get('Retry-After') for h in pressured])
snapshots={name:{'ids':sorted(e['id'] for e in body['entities']),'totals':body['audience']['totals'],'ctr':body['audience']['ctr'],'financialMinor':body['contributions']['confirmedFinancialMinor'],'receipts':body['contributions']['receipts']} for name,body in data.items()}
if phase=='after':
    before=json.loads((root/'snapshot-before.json').read_text())
    for name in snapshots:
        for key,value in snapshots[name].items():check(name+' restart persistence '+key,value==before[name][key])
(root/f'snapshot-{phase}.json').write_text(json.dumps(snapshots,indent=2))
print(f'{len(checks)} HAVEN authenticated read-only assertions passed; no business or event submissions.')
