"""Read controlled matching-fixture changes; closure affects only the exact labelled test need."""
import json,os,sys,time
from pathlib import Path
import httpx
demo=Path(os.environ['CONFLUMIX_DEMO_DIR']);sys.path.insert(0,str(demo/'scripts'));from conflumix_demo import Client
a=Client();other=__import__("conflumix_demo").load_demo_credentials("professional");b=Client(env={**a.env,**other});h=httpx.Client(timeout=90,trust_env=False)
m=json.loads(Path('.tmp/haven-g6-live.json').read_text());need=next(n['id'] for n in m['needs'] if n['organizationId']==m['organizations'][1]);listing=next(l['id'] for l in m['listings'] if l['mode']=='trove' and l['label']=='eligible')
for c in [a,b]:
 r=h.post(c.sb_url+'/auth/v1/token?grant_type=password',headers={'apikey':c.sb_key},json={'email':c.email,'password':c.password});r.raise_for_status();c.token=r.json()['access_token']
def call(c,path,method='GET',body=None):
 r=h.request(method,'http://localhost:5000'+path,headers={'Authorization':'Bearer '+c.token},json=body)
 for _ in range(18):
  if r.status_code!=429:break
  time.sleep(5);r=h.request(method,'http://localhost:5000'+path,headers={'Authorization':'Bearer '+c.token},json=body)
 r.raise_for_status();return r.json()
def refresh():
 for _ in range(15):
  r=h.post('http://localhost:5000/api/haven/matching/refresh',headers={'Authorization':'Bearer '+b.token})
  if r.status_code!=409:r.raise_for_status();return
  time.sleep(2)
 raise AssertionError('Matching evaluation remained busy')
if '--close' in sys.argv:
 n=call(b,'/api/haven/organization/needs/'+need)['need'];assert n['title'].startswith(m['prefix'])
 if n['status']!='closed':call(b,'/api/haven/organization/needs/'+need+'/close','POST',{'version':n['version']})
 refresh();assert not call(b,'/api/haven/matching?needId='+need)['items'];assert not call(a,'/api/haven/matching?role=seller&needId='+need)['items'];closed=call(b,'/api/haven/organization/needs/'+need)['need'];assert closed['status']=='closed' and closed['received']==0;assert call(b,'/api/haven/organization/needs/'+need+'/analytics')['fulfilled']==0;print('PASS closed need hides organization/seller opportunities; history/progress retained; receipts unchanged (5 checks).')
else:
 refresh();rows=call(b,'/api/haven/matching?needId='+need)['items'];found=next((x for x in rows if x['evidence']['listingId']==listing),None)
 if '--unavailable' in sys.argv:
  assert found is None;assert any(x['mode']=='reuse' and x['eligibility']=='eligible' for x in rows);print('PASS listing deactivation removes stale opportunity and preserves other-market supply (2 checks).')
 else:
  assert found and found['id']==m['opportunity'] and found['decision']=='interested';notices=call(a,'/api/notifications?mode=haven&pageSize=50')['items'];assert sum(n.get('entityId')==found['id'] for n in notices)==1;print('PASS restored listing retains opportunity identity, seller choice and one notification (3 checks).')
