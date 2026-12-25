"""Approved-account read-only RELAY acceptance; no event/business submissions."""
import json,sys,urllib.request,urllib.error,concurrent.futures
from pathlib import Path
sys.path.insert(0,'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client,load_env
root=Path('.tmp/relay-intelligence');root.mkdir(exist_ok=True,parents=True)
phase=sys.argv[1] if len(sys.argv)>1 else 'probe'
env=load_env('F:/CONFLUMIX-DEMO/.env')
accounts={'community':env,'professional':env|json.loads(Path('F:/CONFLUMIX-DEMO/relay/credentials.local.json').read_text())}
checks=[]
def check(name,ok):
 checks.append({'name':name,'pass':bool(ok)})
 if not ok:raise AssertionError(name)
def get(path,token=None):
 req=urllib.request.Request('http://localhost:5000'+path,headers={'Authorization':'Bearer '+token} if token else {})
 try:
  with urllib.request.urlopen(req,timeout=120) as r:return r.status,json.load(r),r.headers
 except urllib.error.HTTPError as r:return r.code,None,r.headers
clients={};data={};snapshots={}
for model,settings in accounts.items():
 c=Client(env=settings,min_interval=0);c.login();clients[model]=c
 path='/api/'+('account' if model=='community' else 'seller')+'/reuse/listings/intelligence'
 code,body,headers=get(path,c.access_token)
 print(model,'HTTP',code)
 check(model+' owner response',code==200)
 data[model]=body
 (root/(model+'-aggregate.json')).write_text(json.dumps(body,indent=2))
 check(model+' model scope',body['model']==model)
 check(model+' private response',headers.get('Cache-Control')=='private,no-store')
 check(model+' no private fields',not any(k in json.dumps(body) for k in ('visitor_key','"visitor":','actor_user_id','buyer_user_id','address_snapshot','access_token','"email":','"phone":')))
 for kind in ('impression','listing_click','detail_view','contact_initiation'):
  check(model+' '+kind+' aggregate reconciles',sum(r['engagement']['totals'][kind] for r in body['listings'])==body['audience']['totals'][kind])
 check(model+' current saves reconcile',sum(r['currentSaves'] for r in body['listings'])==body['currentSaves'])
 check(model+' retained saves reconcile',sum(r['retainedSaves'] for r in body['listings'])==body['retainedSaves'])
 check(model+' geographic suppression',all(r['count']>=5 for r in body['geography']['regions']))
 if model=='community':check('Community commerce absent',body['commercial'] is None and body['negotiation'] is None and body['ownerReportedSold'] is not None)
 else:check('Professional owner sale absent',body['ownerReportedSold'] is None)
 snapshots[model]={'totals':body['audience']['totals'],'unique':body['audience']['uniqueIdentifiableViewers'],'linked':body['audience']['associatedClicks'],'saves':body['currentSaves'],'retained':body['retainedSaves'],'commercial':body['commercial'],'sold':body['ownerReportedSold'],'ids':sorted(r['id'] for r in body['listings'])}
 if phase!='probe':
  for query in ('?frequency=hourly','?status=completed','?listingId=bad','?frequency=daily&frequency=weekly','?from=2025-01-01&to=2026-12-25','?from=2026-12-31&to=2026-12-01','?unknown=1'):
   check(model+' rejects '+query,get(path+query,c.access_token)[0]==400)
  check(model+' anonymous rejected',get(path)[0]==401)
  selected=next((r for r in body['listings'] if r['status']=='active'),body['listings'][0])
  code,one,_=get(path+'?listingId='+selected['id'],c.access_token)
  check(model+' individual listing',code==200 and len(one['listings'])==1 and one['listings'][0]['id']==selected['id'])
  with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
   codes=list(pool.map(lambda _:get(path+'?listingId='+selected['id'],c.access_token)[0],range(3)))
  check(model+' concurrent reads',codes==[200]*3)
if phase!='probe':
 for model in accounts:
  foreign='professional' if model=='community' else 'community'
  own_path='/api/'+('account' if model=='community' else 'seller')+'/reuse/listings/intelligence'
  foreign_id=data[foreign]['listings'][0]['id']
  check(model+' cross-model listing rejected',get(own_path+'?listingId='+foreign_id,clients[model].access_token)[0]==404)
  other_path='/api/'+('account' if foreign=='community' else 'seller')+'/reuse/listings/intelligence?listingId='+foreign_id
  check(model+' cross-account listing rejected',get(other_path,clients[model].access_token)[0] in (403,404))
if phase=='before':(root/'restart-before.json').write_text(json.dumps(snapshots,indent=2))
if phase=='after':
 before=json.loads((root/'restart-before.json').read_text())
 for model in snapshots:
  for field in snapshots[model]:check(model+' restart persisted '+field,before[model][field]==snapshots[model][field])
(root/('http-'+phase+'.json')).write_text(json.dumps({'checks':checks,'snapshots':snapshots},indent=2))
print(len(checks),'read-only checks passed')
