"""Approved-account read-only snapshot/restart verification. No event submissions.

Run before/after a controlled service restart. Stored evidence contains only
aggregate totals, no credentials, customer details or visitor identifiers.
"""
import json
from pathlib import Path
import sys
import urllib.request

phase=sys.argv[1] if len(sys.argv)>1 else 'before'
if phase not in {'before','after'}:raise SystemExit('Use before or after')
sys.path.insert(0,'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client, load_env

client=Client(env=load_env('F:/CONFLUMIX-DEMO/.env'),min_interval=0)
client.login()
request=urllib.request.Request('http://localhost:5000/api/seller/trove/intelligence',headers={'Authorization':'Bearer '+client.access_token})
with urllib.request.urlopen(request,timeout=45) as response:
    data=json.load(response)
    assert response.status==200
    assert response.headers.get('Cache-Control')=='private,no-store'
snapshot={'audience':data['audience']['totals'],'uniqueViewers':data['audience']['uniqueIdentifiableViewers'],'associatedClicks':data['audience']['associatedClicks'],'sales':data['sales'],'products':len(data['products']),'currentSaves':data['currentSaves'],'currentCartLines':data['currentCartLines'],'collectionStartedAt':data['period']['collectionStartedAt']}
directory=Path('.tmp/trove-intelligence');directory.mkdir(parents=True,exist_ok=True)
summary={'period':data['period'],'productStates':{status:sum(p['status']==status for p in data['products']) for status in sorted({p['status'] for p in data['products']})},
    'geography':data['geography'],'pareto':[{'product':p['label'],'revenue':p['count'],'classification':p['abc']} for p in data['pareto']],
    'matrixEligibleProducts':sum(p['segment']!='Insufficient data' for p in data['products']),'categories':data['categories']}
(directory/'manual-summary.json').write_text(json.dumps(summary,indent=2))
target=directory/'restart-before.json'
if phase=='before':
    checks=[]
    def check(name,condition):
        checks.append({'name':name,'pass':condition})
        if not condition:raise AssertionError(name)
    for status in ('published','sold_out','archived'):
        scoped_request=urllib.request.Request('http://localhost:5000/api/seller/trove/intelligence?status='+status,headers={'Authorization':'Bearer '+client.access_token})
        with urllib.request.urlopen(scoped_request,timeout=45) as response:scoped=json.load(response)
        check('Actual status filter '+status,{p['id'] for p in scoped['products']}=={p['id'] for p in data['products'] if p['status']==status})
    check('Current active-cart snapshot reconciles',data['currentCartLines']==sum(p['currentCartLines'] for p in data['products']))
    check('Current save snapshot reconciles',data['currentSaves']==sum(p['currentSaves'] for p in data['products']))
    check('Product merchandise minor units reconcile',round(data['sales']['revenue']*100)==sum(round(p['revenue']*100) for p in data['products']))
    check('Category engagement reconciles',sum(c['count'] for c in data['categories'])==data['audience']['totals']['detail_view'])
    check('Geographic suppression respected',all(g['count']>=5 for g in data['geography']['regions']))
    check('Only aggregate visitor information returned',not any(key in json.dumps(data) for key in ('visitor_key','"visitor":','address_snapshot','access_token')))
    (directory/'contract-results.json').write_text(json.dumps({'checks':checks},indent=2))
    target.write_text(json.dumps(snapshot,indent=2))
    print(f'{len(checks)} read-only contract checks passed; aggregate snapshot saved, no event or business write.')
else:
    before=json.loads(target.read_text())
    checks=[{'name':key,'pass':before[key]==snapshot[key]} for key in snapshot]
    result={'checks':checks,'before':before,'after':snapshot,'passed':all(c['pass'] for c in checks)}
    (directory/'restart-results.json').write_text(json.dumps(result,indent=2))
    print(json.dumps({'checks':len(checks),'passed':result['passed']}))
    if not result['passed']:raise SystemExit(1)
