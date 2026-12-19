"""Bounded two-account HAVEN claims/intent acceptance. Never calls checkout/provider.
Exact fixture identifiers are recorded for guarded lead-authorized MCP cleanup.
"""
import importlib.util,json,pathlib,uuid
from concurrent.futures import ThreadPoolExecutor
spec=importlib.util.spec_from_file_location('haven_resources',pathlib.Path(__file__).with_name('haven-resources.py'))
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
manifest={'prefix':'HAVEN Task2 '+uuid.uuid4().hex[:12],'organizations':[],'needs':[],'resources':[],'claims':[],'financial':[],'checks':[]}
file=m.ROOT/'.tmp/haven-task2-live.json'
def save():file.write_text(json.dumps(manifest,indent=2))
def check(ok,label):
 assert ok,label
 manifest['checks'].append(label);save();print('PASS',label,flush=True)
def call(path,method='GET',body=None,token=None):return m.request('/api/haven/'+path,method,body,token)
def expect(expected,result,label):
 check(result[0]==expected,label+' HTTP '+str(result[0]))
 return result[1]
a=m.login(m.credentials);b=m.login(m.other)
state=expect(200,call('organization/me',token=a),'Read existing organization without overwriting')
if state['organization'] is None:
 p=dict(name=manifest['prefix']+' recipient',organizationType='ngo',mission='Controlled contribution acceptance',description='Temporary approved technical acceptance organization',email='haven-task2@example.invalid',phone='+923001234567',address='Technical fixture office',city='Karachi',operationalArea='Karachi',representative='Acceptance Representative',designation='Coordinator',beneficiaryGroups=['Test group'])
 org=expect(200,call('organization/me','PUT',{'profile':p,'version':0,'complete':True},a),'Complete temporary organization without verification')
 manifest['organizations'].append({'id':org['id'],'name':p['name']});save()
 state=expect(200,call('organization/me',token=a),'Reload completed profile')
check(state['eligible'],'Profile completion grants participation without authenticity approval')
options=expect(200,call('needs/options'),'Read categories')
category=next(c for c in options['categories'] if c['mode']=='haven' and not any(x['required'] for x in c['attributes']))
common=dict(title=manifest['prefix']+' school books',categoryId=category['id'],localityId=options['localities'][0]['id'],quantity=5,unit='items',description='Usable school books for a controlled community education acceptance fixture.',attributes={})
n={**common,'intendedUse':'Support a controlled classroom education fixture.','cause':'Education','resourceName':'School books','beneficiaries':'Test student group','deliveryArea':'Local collection','urgency':'standard','handoverRequirement':'Collection by arrangement','acceptedModes':['trove','reuse'],'acceptableConditions':['brand_new_surplus','like_new','good_functional']}
need=expect(200,call('organization/needs','POST',{'need':n,'publish':True,'clientRequestId':str(uuid.uuid4())},a),'Publish genuine fixture need');nid=need['id'];manifest['needs'].append({'id':nid,'title':n['title']});save()
resource={**common,'condition':'good_functional','availability':'available','handoverMethod':'Collection by arrangement'}
ids=[]
for i in range(2):
 result=expect(200,call('my/resources','POST',{'resource':{**resource,'title':common['title']+f' supply {i}'},'publish':True,'clientRequestId':str(uuid.uuid4())},b),'Publish donor-owned resource');ids.append(result['id']);manifest['resources'].append(result['id']);save()
expect(401,call('contributions/claims'),'Anonymous claims denied')
expect(401,call('contributions/physical/preview','POST',{}),'Anonymous preview denied')
claims=[]
for rid in ids:
 body={'direction':'donor_offer','needId':nid,'sourceMode':'haven','sourceId':rid,'quantity':4,'intendedUse':'Donate usable books to the classroom fixture.','clientRequestId':str(uuid.uuid4())}
 expect(409,call('contributions/physical/preview','POST',body,a),'Nonowner cannot offer donor resource')
 quote=expect(200,call('contributions/physical/preview','POST',body,b),'Authoritative physical preview')
 expect(409,call('contributions/physical','POST',{**body,'consentDigest':'0'*64},b),'Altered consent rejected')
 result=expect(201,call('contributions/physical','POST',{**body,'consentDigest':quote['consentDigest']},b),'Explicit confirmed donation offer')
 cid=result['id'];claims.append(cid);manifest['claims'].append(cid);save()
 replay=expect(200,call('contributions/physical','POST',{**body,'consentDigest':quote['consentDigest']},b),'Offer replay idempotent');check(replay['id']==cid,'Replay keeps claim identity')
 qty=expect(200,call('resources/'+rid),'Read published source')['resource']['quantity'];check(qty==5,'Pending offer reserves no inventory')
 expect(403,call(f'contributions/claims/{cid}/approve','POST',{'version':1,'quantity':3},b),'Donor cannot approve own offer')
with ThreadPoolExecutor(max_workers=2) as pool:decisions=list(pool.map(lambda cid:call(f'contributions/claims/{cid}/approve','POST',{'version':1,'quantity':3},a),claims))
check(sorted(x[0] for x in decisions)==[200,409],'Concurrent partial approvals cannot exceed remaining need')
winner=next(claims[i] for i,x in enumerate(decisions) if x[0]==200)
detail=expect(200,call('needs/'+nid),'Read held need')['need'];check(detail['reserved']==3 and detail['received']==0 and detail['remaining']==5,'Allocated and received quantities stay separate')
expect(409,call(f'contributions/claims/{winner}/approve','POST',{'version':1,'quantity':3},a),'Stale review version rejected')
expect(200,call(f'contributions/claims/{winner}/cancel','POST',{'version':2},b),'Donor cancels before handover')
expect(409,call(f'contributions/claims/{winner}/cancel','POST',{'version':3},b),'Duplicate release rejected')
for rid in ids:check(expect(200,call('resources/'+rid),'Read restored resource')['resource']['quantity']==5,'Exact inventory restoration')
body={'needId':nid,'mechanism':'direct_money','amount':100.01,'clientRequestId':str(uuid.uuid4())}
quote=expect(200,call('contributions/financial/preview','POST',body,b),'Direct money preview')
check(quote['summary']['amountMinor']==10001,'Exact authoritative PKR minor amount')
intent=expect(201,call('contributions/financial','POST',{**body,'consentDigest':quote['consentDigest']},b),'Explicit monetary intent without provider call');manifest['financial'].append(intent['id']);save()
check(expect(200,call('contributions/financial','POST',{**body,'consentDigest':quote['consentDigest']},b),'Money replay idempotent')['id']==intent['id'],'Money replay keeps identity')
expect(403,call(f"contributions/financial/{intent['id']}/checkout",'POST',token=a),'Recipient cannot initiate contributor payment')
expect(400,call(f"contributions/financial/{intent['id']}/checkout",'POST',{'amount':1},b),'Payment overrides rejected before provider')
policy=expect(200,call('contributions/financial/options',token=b),'Centralized rate policy')
check({x['mechanism']:(x['minimum'],x['recommended'],x['maximum']) for x in policy['rates']}=={'trove_seller':(1,2,3),'reuse_seller':(.5,1,2),'forge_publisher':(1,4,5),'forge_solver':(1,3,5)},'All approved policy ranges exposed without preselection')
analysis=expect(200,call('contributions/claims/analytics',token=a),'Authorized persisted Python claim analysis');check(analysis['claimCount']>=2 and analysis['processing']['sampleCount']>=1,'Persisted decisions reach real Python analysis')
check(expect(200,call('needs/'+nid),'Final need')['need']['received']==0,'Money intent does not imply physical receipt')
print('Completed',len(manifest['checks']),'checks. Exact fixture cleanup is required. No checkout or provider operation was executed.')
