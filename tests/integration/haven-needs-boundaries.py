import json,os,sys,uuid
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import httpx
mfile=Path('.tmp/haven-g2-live.json');m=json.loads(mfile.read_text());assert m['prefix'].startswith('HAVEN G2 acceptance ')
demo=Path(os.environ['CONFLUMIX_DEMO_DIR']);sys.path.insert(0,str(demo/'scripts'));from conflumix_demo import Client
a=Client();b=Client(env={**a.env,**__import__("conflumix_demo").load_demo_credentials("professional")});http=httpx.Client(timeout=60,trust_env=False)
for c in [a,b]:
 r=http.post(c.sb_url+'/auth/v1/token?grant_type=password',headers={'apikey':c.sb_key},json={'email':c.email,'password':c.password});r.raise_for_status();c.access_token=r.json()['access_token'];c.auth_user=r.json()['user']
root='/api/haven/organization/needs';id=[n['id'] for n in m['needs'] if n['title'].endswith('browser desks')][-1];path=root+'/'+id;checks=[]
def call(c,url,method='GET',body=None):
 r=http.request(method,'http://localhost:5000'+url,headers={'Authorization':'Bearer '+c.access_token} if c else {},json=body)
 return r.status_code,r.json() if r.content and r.headers.get('content-type','').startswith('application/') else None
def check(ok,label):assert ok,label;checks.append(label);print('PASS:',label,flush=True)
if '--suspended' in sys.argv or '--incomplete' in sys.argv:
 state=call(a,'/api/haven/organization/me')[1];check(not state['eligible'],'Current profile eligibility revoked')
 for url,status in [(path,403),(root,409),('/api/haven/organization/analytics',409)]:check(call(a,url)[0]==status,'Restricted '+url.split('/')[-1])
 check(call(None,'/api/haven/needs/'+id)[0]==404,'Ineligible organization excluded from public detail')
 check(not any(n['id']==id for n in call(None,'/api/haven/needs')[1]['items']),'Ineligible organization excluded from discovery')
 check(call(a,path+'/pause','POST',{'version':1})[0]==403,'Ineligible mutation denied')
else:
 current=call(a,path)[1]['need'];version=current['version']
 with ThreadPoolExecutor(max_workers=2) as pool:
  results=list(pool.map(lambda index:call(a,path,'PUT',{'need':{**current,'description':f'Concurrent controlled description version {index} remains persisted.'},'version':version}),range(2)))
 check(sorted(r[0] for r in results)==[200,409],'Concurrent edits cannot lose an update')
 current=call(a,path)[1]['need'];check(current['version']==version+1,'One durable version increment')
 check(call(a,path,'PUT',{'need':{**current,'received':999,'organizationId':m['organizations'][1]},'version':current['version']})[0]==200,'Unknown receipt/organization body fields do not select ownership')
 current=call(a,path)[1]['need'];check(current['received']==0 and current['organizationId']==m['organizations'][0],'No client-written receipt or organization reassignment')
 check(call(a,path+'/receive','POST',{'version':current['version']})[0]==409,'No manual receipt transition')
 check(call(a,path,'PUT',{'need':{**current,'acceptedModes':['trove'],'acceptableConditions':['like_new']},'version':current['version']})[0]==400,'TROVE source requires accepting new product condition')
 check(call(a,path,'PUT',{'need':{**current,'urgency':'urgent','urgencyContext':''},'version':current['version']})[0]==400,'Reported urgency requires context')
 check(call(a,path,'PUT',{'need':{**current,'quantity':1000000000},'version':current['version']})[0]==400,'Numeric boundary rejected before database overflow')
 draft={**current,'title':m['prefix']+' cancellation'}
 status,created=call(b,root,'POST',{'need':draft,'clientRequestId':str(uuid.uuid4())});check(status==200,'Independent second-organization draft')
 m=json.loads(mfile.read_text());m['needs'].append({'id':created['id'],'title':draft['title'],'organizationId':m['organizations'][1]});mfile.write_text(json.dumps(m,indent=2))
 check(call(b,root+'/'+created['id']+'/cancel','POST',{'version':1})[0]==200,'Draft cancellation')
 check(call(b,root+'/'+created['id'])[1]['need']['status']=='cancelled','Cancelled need retained in previous needs')
 check(call(a,root+'/'+created['id'])[0]==404,'Second organization remains isolated')
 for doc in m['documents']:
  url=a.sb_url+'/storage/v1/object/haven-need-documents/'+a.auth_user['id']+'/'+doc['id']
  for token in [None,a.access_token]:
   headers={'apikey':a.sb_key};headers.update({'Authorization':'Bearer '+token} if token else {})
   r=http.get(url,headers=headers);check(r.status_code in [400,401,403,404],'Direct browser-role private Storage denied')
print('Boundary checks:',len(checks),flush=True)
