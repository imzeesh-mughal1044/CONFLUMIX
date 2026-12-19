"""Authenticated FORGE–HAVEN read/preview boundaries. Never creates intents or payments."""
import json, os, sys, time
from pathlib import Path
sys.path.insert(0,str(Path(os.environ.get('CONFLUMIX_DEMO_DIR','F:/CONFLUMIX-DEMO'))/'scripts'))
from conflumix_demo import Client,load_env,ApiError
base=load_env();other={**base,**json.loads(Path('F:/CONFLUMIX-DEMO/relay/credentials.local.json').read_text())}
class SafeClient(Client):
    def api(self,*args,**kw):
        for attempt in range(3):
            try:return super().api(*args,**kw)
            except ApiError as e:
                if e.status!=503 or attempt==2:raise
                print('RETRY transient hosted service failure',flush=True);time.sleep(2)
    def result(self,path,**kw):
        try:return self.api(path,**kw)
        except ApiError as e:return e.status,e.body,{}
checks=[]
def check(ok,label):
    assert ok,label
    checks.append(label);print('PASS',label,flush=True)
assignment='f1113c55-f5ee-4173-baa4-101195d6df46';need='614976da-ae93-4a35-8faf-bba8110136fd'
for role,creds in [('publisher',base),('solver',other)]:
    c=SafeClient(creds,min_interval=1.15).login();root='/api/haven/forge/'+role
    data=c.api_ok(root+'/activity');check(data['role']==role,'Actual '+role+' activity contract')
    activity=next(a for a in data['activity'] if a['id']==assignment)
    check(activity['basisMinor']==10000 and activity['taskId']=='76594c09-7e9a-40fb-ac44-d9ac8a151c7b','Persisted '+role+' eligible compensation')
    check(all(data['rate'][k]==v for k,v in {'minimum':1,'recommended':4 if role=='publisher' else 3,'maximum':5}.items()) and bool(data['rate']['version']),'Central '+role+' rate policy')
    check(all(r['mechanism']=='forge_'+role or r['mechanism']=='direct_money' and r['consent_snapshot']['workspace']=='forge_'+role for r in data['contributions']),'Role-isolated '+role+' contributions')
    analysis=c.api_ok(root+'/analytics');check(analysis['role']==role and 'conversion' in analysis,'Persisted Python '+role+' analysis')
    payload={'needId':need,'mechanism':'forge_'+role,'workspace':'forge_'+role,'sourceId':assignment,'percentage':4 if role=='publisher' else 3}
    status,quote,_=c.result(root+'/contributions/financial/preview',method='POST',json_body=payload)
    check(status==200 and quote['summary']['basisMinor']==10000,'Authenticated '+role+' preview')
    for change in [{'workspace':'trove'},{'mechanism':'trove_seller'},{'sourceId':'00000000-0000-0000-0000-000000000001'},{'percentage':6}]:
        status,_,_=c.result(root+'/contributions/financial/preview',method='POST',json_body={**payload,**change})
        check(status in (400,409),'Reject '+role+' tampering '+next(iter(change))+' status '+str(status))
    status,_,_=c.result(root+'/contributions/financial?workspace=trove');check(status==400,'Reject conflicting '+role+' route scope')
    status,_,_=c.result(root+'/contributions/physical/preview',method='POST',json_body={'direction':'donor_offer','needId':need,'sourceMode':'haven','sourceId':assignment,'quantity':1,'intendedUse':'Boundary validation'})
    check(status==400,'No physical contribution in '+role+' workspace')
    wrong='solver' if role=='publisher' else 'publisher'
    status,_,_=c.result('/api/haven/forge/'+wrong+'/contributions/financial/preview',method='POST',json_body={**payload,'workspace':'forge_'+wrong,'mechanism':'forge_'+wrong})
    check(status in (403,409),'Actual assignment '+wrong+' role required')
    for route in ['/api/trove/orders','/api/reuse/orders','/api/notifications']:
        check(c.result(route)[0]==200,'Preserved '+role+' '+route)
Path('.tmp/forge-haven/authenticated-results.json').write_text(json.dumps(checks,indent=2))
print(len(checks),'authenticated checks passed')
