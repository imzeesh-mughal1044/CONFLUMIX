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
closed=m['needs'][0]['id']
for client,expected in [(a,200),(b,404),(None,401)]:
 r=call(client,root+'/'+closed+'/analytics');check(r[0]==expected,'Owner historical analytics access '+str(expected))
 if expected==200:check(r[1]['state']=='ready' and r[1]['unmet']==20 and r[1]['fulfilled']==0,'Closed need retains true progress analysis')
check(call(None,'/api/haven/needs/'+closed+'/analytics')[0]==404,'Closed need analytics stays private')
check(call(a,root+'/'+id+'/analytics')[0]==200,'Current need private progress available')
check(call(None,'/api/haven/needs/'+id+'/analytics')[0]==200,'Current need safe public progress available')
print('Historical/current analytics checks:',len(checks))
