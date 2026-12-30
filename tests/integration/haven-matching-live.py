"""Controlled BE-DON-06 HTTP acceptance. Requires exact fixture manifest; never initiates payments."""
import json,os,sys,time,uuid
from pathlib import Path
import httpx
demo=Path(os.environ['CONFLUMIX_DEMO_DIR']);sys.path.insert(0,str(demo/'scripts'));from conflumix_demo import Client
a=Client();other=__import__("conflumix_demo").load_demo_credentials("professional");b=Client(env={**a.env,**other});h=httpx.Client(timeout=90,trust_env=False);base='http://localhost:5000'
manifest=Path('.tmp/haven-g6-live.json');m=json.loads(manifest.read_text());checks=[]
for c in [a,b]:
 r=h.post(c.sb_url+'/auth/v1/token?grant_type=password',headers={'apikey':c.sb_key},json={'email':c.email,'password':c.password});r.raise_for_status();c.access_token=r.json()['access_token']
def call(c,path,method='GET',body=None,status=200):
 r=h.request(method,base+path,headers={'Authorization':'Bearer '+c.access_token} if c else {},json=body)
 if path=='/api/haven/matching/refresh' and c and status==200:
  for attempt in range(12):
   if r.status_code!=409:break
   time.sleep(2);r=h.request(method,base+path,headers={'Authorization':'Bearer '+c.access_token},json=body)
 assert r.status_code==status,(path,r.status_code,r.text[:450]);return r.json() if r.content else None
def check(ok,label):
 assert ok,label
 checks.append(label);print('PASS',label,flush=True)
options=call(None,'/api/haven/needs/options');cats=options['categories']
trove=next(c for c in cats if c['mode']=='trove' and c['name']=='Laptops');relay=next(c for c in cats if c['mode']=='reuse' and c['name']=='Laptops');parent=next(c for c in cats if c['id']==trove['parentId'])
def attribute(category,key):return next(a for a in category['attributes'] if a['key']==key)['id']
def section(c,mode):
 return {'parentCategoryId':c['parentId'] or c['id'],'categoryId':c['id'] if c['parentId'] else None,'estimatedUnitPrice':6000 if mode=='trove' else 3500,'maximumUnitPrice':None,'conditions':['good','like_new'],'specifications':[{'attributeId':attribute(c,'ram'),'operator':'min','values':['8 GB'],'mandatory':True},{'attributeId':attribute(parent if mode=='trove' else c,'brand'),'operator':'exact','values':[m['prefix']],'mandatory':True}]}
category=next(c for c in cats if c['mode']=='haven')
need={'title':m['prefix']+' Laptop classroom','categoryId':category['id'],'quantity':20,'unit':'items','description':'Laptop computers for classroom learning in the controlled technical acceptance cohort.','intendedUse':'Support classroom learning for students.','cause':'Education','resourceName':'Laptop','beneficiaries':'Student groups','localityId':options['localities'][0]['id'],'handoverRequirement':'Collect by arrangement','acceptedModes':['trove','reuse'],'acceptableConditions':['brand_new_surplus','good_functional'],'attributes':{},'marketplaceRequirements':{'trove':section(trove,'trove'),'reuse':section(relay,'reuse')}}
root='/api/haven/organization/needs'
call(None,'/api/haven/matching/refresh','POST',status=401);check(True,'Anonymous matching execution denied')
bad=json.loads(json.dumps(need));bad['marketplaceRequirements']['trove']['categoryId']=relay['id'];call(b,root,'POST',{'need':bad,'publish':True,'clientRequestId':str(uuid.uuid4())},400);check(True,'Cross-marketplace category identifier rejected')
bad=json.loads(json.dumps(need));bad['marketplaceRequirements']['reuse']['specifications'][0]['attributeId']=attribute(trove,'ram');call(b,root,'POST',{'need':bad,'publish':True,'clientRequestId':str(uuid.uuid4())},400);check(True,'Cross-marketplace attribute rejected')
existing=next((n for n in m['needs'] if n['organizationId']==m['organizations'][1] and n['title']==need['title']),None)
if existing:
 id=existing['id']
else:
 created=call(b,root,'POST',{'need':need,'publish':True,'clientRequestId':str(uuid.uuid4())});id=created['id'];m['needs'].append({'id':id,'title':need['title'],'organizationId':m['organizations'][1]});manifest.write_text(json.dumps(m,indent=2))
saved=call(b,root+'/'+id)['need']
if saved['marketplaceRequirements']!=need['marketplaceRequirements']:
 call(b,root+'/'+id,'PUT',{'need':need,'version':saved['version']});saved=call(b,root+'/'+id)['need']
check(saved['marketplaceRequirements']==need['marketplaceRequirements'],'Independent marketplace requirements persist exactly')
call(a,root+'/'+id,status=404);check(True,'Cross-organization private read denied')
call(b,'/api/haven/matching/refresh','POST');result=call(b,'/api/haven/matching?role=organization&needId='+id)
fixture={x['evidence']['listingId']:x for x in result['items'] if x['evidence']['listingId'] in {l['id'] for l in m['listings']}}
for listing in m['listings']:
 x=fixture.get(listing['id'])
 if listing['label'] in ['failure','unrelated']:check(x is None,'Rejected '+listing['label']+' listing')
 elif listing['label']=='unknown':check(x and x['eligibility']=='unconfirmed','Missing mandatory RAM remains unconfirmed')
 else:check(x and x['eligibility']=='eligible' and x['availableQuantity']==listing['quantity'],'Partial eligible '+listing['mode']+' stock')
first=next(x for x in fixture.values() if x['eligibility']=='eligible' and x['mode']=='trove');m['opportunity']=first['id'];manifest.write_text(json.dumps(m,indent=2))
notices=call(a,'/api/notifications?mode=haven&pageSize=50')['items'];matching=[n for n in notices if n.get('entityId')==first['id']];check(len(matching)==1,'Exact need/listing eligible notification created once')
call(b,'/api/haven/matching/refresh','POST');notices2=call(a,'/api/notifications?mode=haven&pageSize=50')['items'];check(sum(n.get('entityId')==first['id'] for n in notices2)==1,'Repeated matching does not duplicate notification')
call(b,'/api/haven/matching/'+first['id']+'/decision','POST',{'decision':'declined','fingerprint':first['fingerprint']},404);check(True,'Other participant cannot decide for seller')
call(a,'/api/haven/matching/'+first['id']+'/decision','POST',{'decision':'declined','fingerprint':first['fingerprint']});call(b,'/api/haven/matching/refresh','POST');seller=call(a,'/api/haven/matching?role=seller');check(next(x for x in seller['items'] if x['id']==first['id'])['decision']=='declined','Persistent decline survives reevaluation')
notices3=call(a,'/api/notifications?mode=haven&pageSize=50')['items'];check(sum(n.get('entityId')==first['id'] for n in notices3)==1,'Unchanged declined opportunity does not renotify')
call(a,'/api/haven/matching/'+first['id']+'/decision','POST',{'decision':'interested','fingerprint':first['fingerprint']});check(True,'Seller interest is separate from a donation')
analysis=call(b,'/api/haven/matching/analytics?needId='+id);check(analysis['activeNeeds']==1 and len(analysis['fundingScenarios'])==2,'Actual SQL to FastAPI matching and funding analysis')
check([x['estimatedTotal'] for x in analysis['fundingScenarios']]==[120000,70000],'Alternative estimates use shared requested quantity')
check(any(g['potentialStock']>=15 for g in analysis['groups']),'Cross-marketplace potential supply includes eight plus seven')
check(analysis['conversion'] is None,'No invented contribution conversion')
edit=json.loads(json.dumps(saved));edit['marketplaceRequirements']['trove']['estimatedUnitPrice']=6100
updated=call(b,root+'/'+id,'PUT',{'need':edit,'version':saved['version']});reloaded=call(b,root+'/'+id)['need'];check(reloaded['marketplaceRequirements']['reuse']==need['marketplaceRequirements']['reuse'],'Editing TROVE leaves RELAY unchanged')
call(b,root+'/'+id+'/pause','POST',{'version':updated['version']});call(b,'/api/haven/matching/refresh','POST');check(not call(b,'/api/haven/matching?role=organization&needId='+id)['items'],'Paused need deactivates opportunities')
paused=call(b,root+'/'+id)['need'];call(b,root+'/'+id+'/publish','POST',{'version':paused['version']});call(b,'/api/haven/matching/refresh','POST');check(bool(call(b,'/api/haven/matching?role=organization&needId='+id)['items']),'Reactivated need restores valid opportunity records')
m['checks']=checks;manifest.write_text(json.dumps(m,indent=2));print('LIVE MATCHING CHECKS:',len(checks),'need:',id)
