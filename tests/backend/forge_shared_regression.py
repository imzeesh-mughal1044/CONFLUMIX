"""Targeted real-account existing FORGE/TROVE/RELAY regression; GET requests only."""
import sys,json,urllib.request,urllib.error
from pathlib import Path
sys.path.insert(0,'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client,load_env
root=Path('.tmp/forge-intelligence');env=load_env('F:/CONFLUMIX-DEMO/.env')
accounts={'rehan':env,'zeeshan':env|json.loads(Path('F:/CONFLUMIX-DEMO/relay/credentials.local.json').read_text())}
checks=[];clients={}
def check(name,passed):
    checks.append({'name':name,'pass':bool(passed)})
    (root/'shared-http.json').write_text(json.dumps({'checks':checks},indent=2))
    if not passed:raise AssertionError(name)
def get(path,token=None):
    req=urllib.request.Request('http://localhost:5000'+path,headers={'Authorization':'Bearer '+token} if token else {})
    try:
        with urllib.request.urlopen(req,timeout=120) as r:return r.status,json.load(r)
    except urllib.error.HTTPError as r:return r.code,None
for name,settings in accounts.items():
    c=Client(env=settings,min_interval=0);c.login();clients[name]=c
publisher=clients['rehan'].access_token;solver=clients['zeeshan'].access_token
for label,path,token in [
    ('Shared engagement config','/api/intelligence/engagement/config',None),
    ('Existing FORGE marketplace','/api/tasks/analytics/marketplace',solver),
    ('Existing FORGE publisher reports','/api/tasks/mine/analytics',publisher),
    ('Existing FORGE personal proposal report','/api/tasks/analytics/proposals',solver),
    ('Existing FORGE publisher received proposal report','/api/tasks/analytics/proposals?taskId=76594c09-7e9a-40fb-ac44-d9ac8a151c7b',publisher),
    ('Existing FORGE publisher payment report','/api/tasks/analytics/payments?role=publisher',publisher),
    ('Existing FORGE solver payment report','/api/tasks/analytics/payments?role=solver',solver),
    ('Existing FORGE discovery','/api/tasks/discovery',None),
    ('Existing public task','/api/tasks/public/aacb111f-9cbd-4d6b-960d-be5d3d4da10a',None),
    ('RELAY Professional audience','/api/seller/reuse/listings/intelligence',solver),
    ('RELAY Community audience','/api/account/reuse/listings/intelligence',publisher),
    ('RELAY Professional benchmark','/api/reuse/listings/2050474c-2857-5167-af6f-8dd2bb0e0cfa/benchmark?scope=exact',None),
    ('RELAY Community benchmark','/api/reuse/listings/3dbcc1fb-d6c0-4e7c-9b75-3e65f569b07a/benchmark?scope=exact',None),
]:
    code,body=get(path,token);check(label+' remains available',code==200)
    if label=='Shared engagement config':check('Persistent collector stays enabled',body['enabled'])
    if label=='Existing FORGE marketplace':check('Existing public FORGE cohort preserved',body['cohortSize']==11)
    if label=='Existing FORGE publisher reports':check('Existing owner FORGE cohort preserved',body['cohortSize']==5)
    if label=='Existing FORGE personal proposal report':check('Existing personal proposal count preserved',body['totalSubmitted']==1)
    if label=='Existing FORGE solver payment report':check('Existing solver confirmation meaning preserved',body['assignmentCount']==1 and body['verifiedSandboxCount']==0)
    if label=='RELAY Professional audience':check('RELAY Professional separation preserved',body['model']=='professional' and body['ownerReportedSold'] is None)
    if label=='RELAY Community audience':check('RELAY Community commerce absent',body['model']=='community' and body['commercial'] is None and body['negotiation'] is None)
code,trove=get('/api/seller/trove/intelligence',publisher);check('TROVE Audience & Engagement available',code==200)
selected=trove['products'][0]['id'];code,one=get('/api/seller/trove/intelligence?productId='+selected,publisher)
check('TROVE individual product scope preserved',code==200 and len(one['products'])==1 and one['products'][0]['id']==selected)
check('Community foreign owner denied',get('/api/account/reuse/listings/intelligence?listingId=3dbcc1fb-d6c0-4e7c-9b75-3e65f569b07a',solver)[0]==404)
check('Professional foreign item denied',get('/api/seller/reuse/listings/intelligence?listingId=3dbcc1fb-d6c0-4e7c-9b75-3e65f569b07a',solver)[0]==404)
check('Existing FORGE foreign received proposals denied',get('/api/tasks/analytics/proposals?taskId=aacb111f-9cbd-4d6b-960d-be5d3d4da10a',solver)[0]==404)
print(len(checks),'read-only FORGE/shared regression assertions passed')
