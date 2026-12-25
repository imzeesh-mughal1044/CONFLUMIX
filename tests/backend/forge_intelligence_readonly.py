"""Existing-account acceptance; read-only analytics and no artificial event/business submissions."""
import concurrent.futures
import json
import sys
import urllib.error
import urllib.request
from pathlib import Path

sys.path.insert(0, 'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client, load_env

root=Path('.tmp/forge-intelligence');root.mkdir(parents=True,exist_ok=True)
phase=sys.argv[1] if len(sys.argv)>1 else 'probe'
env=load_env('F:/CONFLUMIX-DEMO/.env')
accounts={'publisher':env,'solver':env|json.loads(Path('F:/CONFLUMIX-DEMO/relay/credentials.local.json').read_text())}
checks=[]
def check(name,passed,detail=None):
    checks.append({'name':name,'pass':bool(passed),'detail':detail})
    (root/('http-'+phase+'.json')).write_text(json.dumps({'checks':checks},indent=2))
    if not passed:raise AssertionError(name+': '+str(detail))

def get(path,token=None):
    request=urllib.request.Request('http://localhost:5000'+path,headers={'Authorization':'Bearer '+token} if token else {})
    try:
        with urllib.request.urlopen(request,timeout=120) as r:return r.status,json.load(r),r.headers
    except urllib.error.HTTPError as r:
        return r.code,None,r.headers

def private_fields(value):
    forbidden={'applicant','visitor','approach','solver_user_id','owner_user_id','professional_email','whatsapp','paymentMinor','personalProposals'}
    if isinstance(value,dict):return bool(forbidden & value.keys()) or any(private_fields(v) for v in value.values())
    return isinstance(value,list) and any(private_fields(v) for v in value)

data={};clients={};snapshots={}
for role,settings in accounts.items():
    client=Client(env=settings,min_interval=0);client.login();clients[role]=client
    path='/api/tasks/analytics/intelligence?role='+role
    status,body,headers=get(path,client.access_token)
    print(role,'HTTP',status,flush=True)
    check(role+' owner response',status==200)
    data[role]=body
    (root/(role+'-live.json')).write_text(json.dumps(body,indent=2))
    check(role+' model selected',body['role']==role)
    check(role+' private no-store','private' in headers.get('Cache-Control','') and 'no-store' in headers.get('Cache-Control',''))
    check(role+' no private identifiers/content',not private_fields(body))
    check(role+' saves unavailable honestly',body['saveMetrics']['current'] is None and body['saveMetrics']['events'] is None)
    check(role+' no invented attributed conversion',body['attributedProposalConversion']['value'] is None)
    check(role+' row ownership scope',len(body['tasks'])==body['scope']['selectedTasks'])
    if role=='publisher':
        check('Publisher aggregate detail reconciliation',sum(t['engagement']['totals']['detail_view'] for t in body['tasks'])==body['audience']['totals']['detail_view'])
        check('Publisher proposal reconciliation',sum(t['proposals'] for t in body['tasks'])==body['proposals']['submitted'])
    else:
        check('Solver no private publisher engagement',body['audience'] is None and body['sources'] is None and body['proposals'] is None and all(t['engagement'] is None for t in body['tasks']))
        check('Solver open deadline/assignment qualification',sum(t['isOpen'] for t in body['tasks'])==body['scope']['openTasks'])
    check(role+' suppressed small geography',all(r['count']>=5 for g in ('published','open','completed') for r in body['geography'][g]['regions']))
    snapshots[role]={'taskIds':sorted(t['id'] for t in body['tasks']),'scopeCounts':{k:body['scope'][k] for k in ('publicationTasks','selectedTasks','openTasks')},
        'engagement':None if body['audience'] is None else {k:body['audience'][k] for k in ('totals','uniqueIdentifiableViewers','associatedClicks','ctr')},
        'saves':body['saveMetrics'],'personal':body['personal'],'proposals':body['proposals'],'budgets':body['budgets']}
    if phase!='probe':
        for query in ('&frequency=hourly','&status=paid','&taskId=bad','&category=bad','&from=2027-01-01','&from=2025-01-01','&from=2026-12-20&to=2026-12-01','&frequency=daily&frequency=weekly','&userId=foreign'):
            check(role+' rejects '+query,get(path+query,client.access_token)[0]==400)
        check(role+' anonymous rejected',get(path)[0]==401)
        selected=body['tasks'][0]['id']
        code,one,_=get(path+'&taskId='+selected,client.access_token)
        check(role+' task drill-down',code==200 and len(one['tasks'])==1 and one['tasks'][0]['id']==selected)
        with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
            codes=list(pool.map(lambda _:get(path+'&taskId='+selected,client.access_token)[0],range(3)))
        check(role+' bounded concurrent reads',all(c in (200,503) for c in codes) and 200 in codes,{'statuses':codes,'meaning':'At most two source readers; explicit503 backpressure is allowed, never a partial200.'})

if phase!='probe':
    owned={t['id'] for t in data['publisher']['tasks']}
    foreign=next(t['id'] for t in data['solver']['tasks'] if t['id'] not in owned)
    check('Publisher foreign task analytics denied',get('/api/tasks/analytics/intelligence?role=publisher&taskId='+foreign,clients['publisher'].access_token)[0]==404)
    selected=data['publisher']['tasks'][0]['id']
    check('Other account cannot read publisher task analytics',get('/api/tasks/analytics/intelligence?role=publisher&taskId='+selected,clients['solver'].access_token)[0]==404)
    code,other,_=get('/api/tasks/analytics/intelligence?role=solver',clients['publisher'].access_token)
    check('Other solver personal activity isolated',code==200 and other['personal']['submitted']==0)
    check('Invalid participant model rejected',get('/api/tasks/analytics/intelligence?role=seller',clients['publisher'].access_token)[0]==400)
    if phase=='before':(root/'restart-before.json').write_text(json.dumps(snapshots,indent=2))
    if phase=='after':
        previous=json.loads((root/'restart-before.json').read_text())
        for role in snapshots:
            # Compare stable business/event values; complete zero-filled partial-day series can vary with time.
            for key in ('taskIds','scopeCounts','engagement','saves','budgets'):
                check(role+' restart persisted '+key,previous[role][key]==snapshots[role][key])
            for key in ('submitted','resolved','selected','assigned','completed','activeAssignments','compensation','ratings'):
                check(role+' restart persisted personal '+key,previous[role]['personal'][key]==snapshots[role]['personal'][key])
(root/('http-'+phase+'.json')).write_text(json.dumps({'checks':checks},indent=2))
print(len(checks),'read-only FORGE assertions passed',flush=True)
