"""Bounded shared notification API acceptance. Fixture IDs are supplied by the maintainer;
no payments, marketplace mutations or credentials are printed. Fixture cleanup is separate.
"""
import json, os, sys, uuid
from pathlib import Path
sys.path.insert(0,str(Path(os.environ['CONFLUMIX_DEMO_DIR'])/'scripts'))
from conflumix_demo import Client, ApiError

def main():
 a=Client();a.api_base=os.environ.get('CONFLUMIX_API_BASE','http://localhost:5000');a.login()
 credentials=json.loads((Path(os.environ['CONFLUMIX_DEMO_DIR'])/'relay/credentials.local.json').read_text())
 b=Client(env={**a.env,**credentials});b.api_base=a.api_base;b.login()
 ids=[f'a1a10000-0000-4000-8000-{n:012d}' for n in range(1,4)]
 def call(c,p,body=None): return c.api_ok('/api/notifications'+p,method='POST' if body is not None else 'GET',json_body=body)
 def denied(c,p,status,body=None):
  try: call(c,p,body)
  except ApiError as e: assert e.status==status,(p,e.status)
  else: raise AssertionError(p)
 before=call(a,'/counts');assert before['unseenCount']>=2
 rows=call(a,'?pageSize=50')['items']; own={r['id']:r for r in rows}
 assert ids[0] in own and ids[1] in own and ids[2] not in own
 assert own[ids[0]]['mode']=='forge' and own[ids[1]]['mode']=='haven'
 assert call(b,'/seen',{'ids':[ids[0]]})['updated']==0
 denied(b,'/'+ids[0]+'/read',404,{})
 assert call(a,'/seen',{'ids':[ids[0]]})['updated']==1
 assert call(a,'/seen',{'ids':[ids[0]]})['updated']==0
 after=call(a,'/counts');assert after['unseenCount']==before['unseenCount']-1 and after['unreadCount']==before['unreadCount']
 rows={r['id']:r for r in call(a,'?pageSize=50')['items']}
 assert rows[ids[0]]['seenAt'] and not rows[ids[0]]['readAt'];assert rows[ids[1]]['seenAt'] is None
 call(a,'/'+ids[0]+'/read',{});call(a,'/'+ids[0]+'/read',{})
 result=call(a,'/read-all',{});assert result['updated']>=1 and result['cutoff']
 assert call(a,'/read-all',{})['updated']==0
 a.login(); rows={r['id']:r for r in call(a,'?pageSize=50')['items']}
 assert all(rows[i]['seenAt'] and rows[i]['readAt'] for i in ids[:2])
 assert ids[0] not in {r['id'] for r in call(a,'?unread=true')['items']}
 assert ids[0] in {r['id'] for r in call(a,'?mode=forge&pageSize=50')['items']}
 assert ids[1] in {r['id'] for r in call(a,'?mode=haven')['items']}
 other={r['id']:r for r in call(b,'?pageSize=50')['items']};assert other[ids[2]]['readAt'] is None and other[ids[2]]['seenAt'] is None
 denied(a,'/seen',400,{'ids':[]});denied(a,'/seen',400,{'ids':[str(uuid.uuid4())]*51});denied(a,'?mode=unknown',400);denied(a,'?unread=invalid',400)
 print('PASS: two-account isolation; unseen/unread distinction; ID-batch isolation; idempotent seen/read/all; persisted reauthentication; FORGE legacy and explicit classification; filters; bounded validation; retained read history.')
if __name__=='__main__': main()
