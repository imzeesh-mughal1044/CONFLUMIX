"""Lead-authorized bounded Group 2 fixtures. Exact cleanup manifest; never touches payments."""
import base64
from concurrent.futures import ThreadPoolExecutor
import json,os,sys,time,uuid
from pathlib import Path
import httpx

demo=Path(os.environ["CONFLUMIX_DEMO_DIR"]);sys.path.insert(0,str(demo/"scripts"))
from conflumix_demo import Client
base=os.environ.get("CONFLUMIX_API_URL","http://localhost:5000")
a=Client();other=__import__("conflumix_demo").load_demo_credentials("professional");b=Client(env={**a.env,**other})
manifest_path=Path('.tmp/haven-g2-live.json')
manifest={"prefix":"HAVEN G2 acceptance "+uuid.uuid4().hex[:10],"createdOrganizations":[],"organizations":[],"needs":[],"documents":[],"checks":[]}
transport=httpx.Client(timeout=60,trust_env=False)
def persist():manifest_path.write_text(json.dumps(manifest,indent=2),encoding="utf-8")
def check(value,label):
 assert value,label
 manifest['checks'].append(label);persist();print('PASS:',label,flush=True)
def call(client,path,method="GET",body=None,files=None):
 headers={"Authorization":"Bearer "+client.access_token} if client else {}
 r=transport.request(method,base+path,headers=headers,json=body,files=files)
 try:data=r.json()
 except ValueError:data=r.content
 return r.status_code,data,r

def expect(status,result,label):
 check(result[0]==status,label+f' (HTTP {result[0]})')
 return result[1]
for client in [a,b]:
 r=transport.post(client.sb_url+'/auth/v1/token?grant_type=password',headers={"apikey":client.sb_key},json={"email":client.email,"password":client.password});r.raise_for_status();client.access_token=r.json()['access_token']
orgroot='/api/haven/organization';root=orgroot+'/needs';public='/api/haven/needs'
options=expect(200,call(None,public+'/options'),'Existing reference options')
category=next(c for c in options['categories'] if c['mode']=='haven')
attrs={}
for field in category['attributes']:
 if field['required']:attrs[field['id']]=(field['options'][0] if field['options'] else '1' if field['dataType'] in ['number','integer','decimal'] else 'true' if field['dataType']=='boolean' else 'Acceptance specification')
need={"title":manifest['prefix']+' desks',"categoryId":category['id'],"localityId":options['localities'][0]['id'],"quantity":20,"unit":"items","description":"Twenty desks for a controlled classroom need fixture.","intendedUse":"Provide classroom furniture for learners.","cause":"Education","resourceName":"Desks","beneficiaries":"Student groups","deliveryArea":"Local collection","urgency":"standard","neededBy":None,"urgencyContext":"","handoverRequirement":"Collect by arrangement","handlingConstraints":"","acceptedModes":["trove","reuse"],"acceptableConditions":["brand_new_surplus","like_new","good_functional"],"attributes":attrs}
def complete_profile(name):return {"name":name,"organizationType":"ngo","mission":"Controlled technical acceptance","description":"Temporary organization for approved testing","email":"haven-g2@example.invalid","phone":"+923001234567","address":"Technical fixture office","city":"Karachi","operationalArea":"Karachi","representative":"Acceptance Representative","designation":"Coordinator","beneficiaryGroups":["Test groups"]}
for index,client in enumerate([a,b]):
 state=expect(200,call(client,orgroot+'/me'),'Read existing organization')
 if state['organization'] is None:
  profile=complete_profile(manifest['prefix']+f' org {index}')
  created=expect(200,call(client,orgroot+'/me','PUT',{"profile":{"name":profile['name']},"version":0}),"Create controlled organization draft")
  manifest['createdOrganizations'].append({"id":created['id'],"name":profile['name']});persist()
  expect(403,call(client,root,'POST',{"need":need,"clientRequestId":str(uuid.uuid4())}),"Incomplete profile cannot create need")
  expect(200,call(client,orgroot+'/me','PUT',{"profile":profile,"version":1,"complete":True}),"Complete unverified fixture organization")
  state=expect(200,call(client,orgroot+'/me'),'Reload eligible organization')
 check(state['eligible'],'Organization eligible without manual authenticity approval')
 manifest['organizations'].append(state['organization']['id']);persist()
expect(401,call(None,root,'POST',{}),'Anonymous create denied')
for field,value in [('quantity',0),('categoryId',str(uuid.uuid4())),('unit','')]:
 result=call(a,root,'POST',{"need":{**need,field:value},"clientRequestId":str(uuid.uuid4())})
 expect(400,result,'Reject invalid '+field)
request=str(uuid.uuid4())
with ThreadPoolExecutor(max_workers=3) as pool:
 results=list(pool.map(lambda _:call(a,root,'POST',{"need":need,"clientRequestId":request}),range(3)))
check(sorted(r[0] for r in results)==[200,409,409],'Concurrent duplicate creation yields one durable need')
id=next(r[1]['id'] for r in results if r[0]==200);manifest['needs'].append({"id":id,"title":need['title'],"organizationId":manifest['organizations'][0]});persist()
draft=expect(200,call(a,root+'/'+id),'Draft persistence')['need'];check(draft['status']=='draft' and draft['quantity']==20,'Draft values persisted')
expect(404,call(None,public+'/'+id),'Draft not publicly discoverable')
expect(404,call(b,root+'/'+id),'Cross-organization read denied')
expect(404,call(b,root+'/'+id,'PUT',{"need":need,"version":1}),'Cross-organization edit denied')
expect(404,call(b,root+'/'+id+'/publish','POST',{"version":1}),'Cross-organization publication denied')
expect(400,call(a,root+'/'+id,'PUT',{"need":{**need,"description":""},"version":1,"publish":True}),'Incomplete publication rejected')
expect(200,call(a,root+'/'+id+'/publish','POST',{"version":1}),'Unverified complete organization publishes')
published=expect(200,call(None,public+'/'+id),'Safe public detail')['need']
check(published['status']=='published' and published['received']==0 and published['remaining']==20,'Published authoritative quantities')
check(not any(key in published for key in ['email','phone','address','representative','documents','objectPath']),'Private organization fields excluded')
for query in ['search='+manifest['prefix'].replace(' ','%20'),'categoryId='+need['categoryId'],'localityId='+need['localityId'],'urgency=standard']:
 found=expect(200,call(None,public+'?'+query),'Public filter '+query.split('=')[0]);check(any(n['id']==id for n in found['items']),'Published need present in filtered discovery')
expect(200,call(a,root+'/'+id,'PUT',{"need":{**need,"description":"Edited persisted need description for acceptance."},"version":2}),'Edit published need')
expect(409,call(a,root+'/'+id,'PUT',{"need":need,"version":2}),'Stale update rejected')
check(expect(200,call(a,root+'/'+id),'Reload edited need')['need']['description'].startswith('Edited'),'Edit survives refresh read')
progress=expect(200,call(None,public+'/'+id+'/analytics'),'Real SQL to Python DON-07')
check(progress['state']=='ready' and progress['fulfilled']==0 and progress['unmet']==20 and progress['fulfilmentPercentage']==0,'DON-07 zero receipts are valid, not missing')
check(bool(progress['statusDurations']),'Actual event timestamps drive status durations')
png=base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a0b8AAAAASUVORK5CYII=')
doc=expect(200,call(a,root+'/'+id+'/documents','POST',files={"file":('haven-g2-acceptance.png',png,'image/png')}),'Private supporting document upload')
manifest['documents'].append({"id":doc['id'],"needId":id});persist()
r=call(a,root+'/'+id+'/documents/'+doc['id']);expect(200,r,'Owner private document download');check(r[2].content==png,'Private document bytes match')
expect(404,call(b,root+'/'+id+'/documents/'+doc['id']),'Cross-organization document denied')
check('documents' not in expect(200,call(None,public+'/'+id),'Public detail after upload'),'Private document metadata excluded')
expect(204,call(a,root+'/'+id+'/documents/'+doc['id'],'DELETE'),'Remove document access')
expect(404,call(a,root+'/'+id+'/documents/'+doc['id']),'Removed private document unavailable')
expect(200,call(a,root+'/'+id+'/pause','POST',{"version":3}),'Pause active need')
expect(404,call(None,public+'/'+id),'Paused need excluded publicly')
expect(200,call(a,root+'/'+id+'/publish','POST',{"version":4}),'Resume published need')
expect(200,call(a,root+'/'+id+'/close','POST',{"version":5}),'Close need retaining history')
expect(409,call(a,root+'/'+id+'/publish','POST',{"version":6}),'Terminal state cannot reopen')
closed=expect(200,call(a,root+'/'+id),'Previous need remains readable');check(len(closed['history'])==6,'All creation/edit/status events retained')
expect(404,call(None,public+'/'+id),'Closed need excluded publicly')
summary=expect(200,call(a,orgroot+'/analytics'),'Preserve DON-12 and new need summary')
check(summary['needSummary']['total']>=1 and bool(summary['needSummary']['quantities']),'Real persisted need analytic cohorts')
print('LIVE CHECKS:',len(manifest['checks']),'Manifest:',manifest_path,flush=True)
