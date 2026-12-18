import json,os,sys
from pathlib import Path
import httpx
demo=Path(os.environ['CONFLUMIX_DEMO_DIR']);sys.path.insert(0,str(demo/'scripts'));from conflumix_demo import Client
c=Client();base=os.environ.get('CONFLUMIX_API_URL','http://localhost:5000');http=httpx.Client(timeout=60,trust_env=False)
r=http.post(c.sb_url+'/auth/v1/token?grant_type=password',headers={'apikey':c.sb_key},json={'email':c.email,'password':c.password});r.raise_for_status();token=r.json()['access_token'];headers={'Authorization':'Bearer '+token}
paths=['/api/auth/me','/api/notifications/counts','/api/notifications?mode=forge','/api/trove/cart','/api/reuse/cart','/api/trove/orders','/api/reuse/orders','/api/reuse/offers?role=buying','/api/reuse/reservations','/api/account/reuse/listings','/api/tasks/mine','/api/tasks/proposals']
for path in paths:
 r=http.get(base+path,headers=headers);assert r.status_code==200,(path,r.status_code);print('PASS read',path,flush=True)
for path in ['/api/notifications','/api/notifications/counts']:
 assert http.get(base+path).status_code==401;print('PASS anonymous rejection',path,flush=True)
for url in ['http://localhost:3000','http://localhost:5000/health','http://localhost:5000/health/db','http://localhost:8000/health']:
 assert http.get(url).status_code==200;print('PASS health',url,flush=True)
print('Read-only marketplace/auth/notification and health checks: 18')
