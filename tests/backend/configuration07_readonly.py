"""Configuration07 bounded read-only acceptance. No provider logout/mutations.

Approved DPAPI credentials are consumed in memory. Evidence contains statuses,
booleans and timings only; never tokens, personal records or object paths.
"""
import json
import math
import statistics
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

sys.path.insert(0, 'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client, load_env, load_demo_credentials

results = []
output = Path(sys.argv[1] if len(sys.argv) > 1 else '.tmp/config07-live.json')
output.parent.mkdir(parents=True, exist_ok=True)

def request(url, token=None, headers=None, binary=False):
    values = dict(headers or {})
    if token:
        values['Authorization'] = 'Bearer ' + token
    started = time.perf_counter()
    try:
        with urllib.request.urlopen(urllib.request.Request(url, headers=values), timeout=90) as response:
            raw = response.read()
            body = None if binary else json.loads(raw) if 'json' in response.headers.get('Content-Type','') else None
            return response.status, body, response.headers, (time.perf_counter()-started)*1000
    except urllib.error.HTTPError as error:
        return error.code, None, error.headers, (time.perf_counter()-started)*1000
    except Exception:
        return 0, None, {}, (time.perf_counter()-started)*1000

def check(name, passed, status=None):
    results.append(dict(name=name, passed=bool(passed), status=status))

def api(name, path, client=None, expected=(200,)):
    code, body, headers, _ = request('http://localhost:5000'+path, client.access_token if client else None)
    check(name, code in expected, code)
    return code, body, headers

base = load_env('F:/CONFLUMIX-DEMO/.env')
clients = {}
for role in ('community', 'professional', 'haven'):
    client = Client(env=base | load_demo_credentials(role), min_interval=0)
    try:
        client.login()  # Normal Supabase password grant; no token persisted or printed.
        clients[role] = client
        code, profile, _ = api(role+' existing identity', '/api/auth/me', client)
        check(role+' verified expected account', code==200 and profile['email'].lower()==client.email.lower())
    except Exception:
        check(role+' existing identity', False)

community, professional, haven = (clients.get(r) for r in ('community','professional','haven'))
if len(clients)==3:
    for name, path, client in [
        ('TROVE owner intelligence','/api/seller/trove/intelligence',community),
        ('Professional RELAY','/api/seller/reuse/listings/intelligence',professional),
        ('Community RELAY','/api/account/reuse/listings/intelligence',community),
        ('FORGE publisher','/api/tasks/analytics/intelligence?role=publisher',community),
        ('FORGE solver','/api/tasks/analytics/intelligence?role=solver',professional),
        ('HAVEN organization intelligence','/api/haven/intelligence?role=organization',haven),
        ('HAVEN organization needs','/api/haven/organization/needs',haven),
        ('HAVEN contributor','/api/haven/intelligence?role=resource',community),
        ('HAVEN contributor claims','/api/haven/contributions/claims',community),
        ('Shared buyer profile','/api/account/profile',community),
    ]:
        code, _, headers = api(name,path,client)
        if 'intelligence' in path:
            check(name+' private cache isolation','no-store' in headers.get('Cache-Control','') and 'private' in headers.get('Cache-Control',''))
    code, org, _ = api('HAVEN ownership-scoped organization profile','/api/haven/organization/me',haven)
    check('HAVEN organization profile exists after owner check',code==200 and org.get('organization') is not None)
    # Known prior operational freshness failure; observe only, never refresh/mutate.
    api('HAVEN matching freshness observation','/api/haven/matching?role=organization',haven)
    for path in ('/api/auth/me','/api/account/profile','/api/haven/organization/needs','/api/haven/intelligence?role=organization'):
        api('Anonymous protected route '+path,path,expected=(401,))
    # No table content requested: every REST request uses limit=0.
    for role, client in [('anonymous',None),('authenticated',community)]:
        for schema, table in [('app','user_setting'),('app','payment'),('ref','category')]:
            code, _, _, _ = request(base['SUPABASE_URL'].rstrip('/')+'/rest/v1/'+table+'?select=*&limit=0',
                client.access_token if client else None,
                {'apikey':base['SUPABASE_PUBLISHABLE_KEY'],'Accept-Profile':schema})
            check(role+' REST schema denied '+schema+'.'+table,code in (400,401,403,404,406),code)
    code, products, _ = api('Public TROVE discovery','/api/trove/products')
    rows = products if isinstance(products,list) else (products or {}).get('items',[])
    image = next((p for p in rows if p.get('imageUrl') and p.get('mediaPath')),None)
    check('Persisted public image candidate exists',image is not None)
    if image:
        code, _, _, _ = request('http://localhost:5000'+image['imageUrl'],binary=True)
        check('Approved server-only public media proxy',code==200,code)
        path = image['mediaPath']
        code, _, _, _ = request(base['SUPABASE_URL'].rstrip('/')+'/storage/v1/object/public/product-media/'+path,binary=True)
        check('Private product bucket not public',code in (400,401,403,404),code)
        foreign = next((c for c in clients.values() if not path.startswith(c.auth_user_id()+'/')),None)
        check('Independent account available for Storage denial',foreign is not None)
        if foreign:
            code, _, _, _ = request(base['SUPABASE_URL'].rstrip('/')+'/storage/v1/object/authenticated/product-media/'+path,
                foreign.access_token,{'apikey':base['SUPABASE_PUBLISHABLE_KEY']},binary=True)
            check('Foreign direct private Storage object denied',code in (400,401,403,404),code)

timings = {}
for route in ('/health','/health/db'):
    values = []
    for _ in range(20):
        code, _, _, elapsed = request('http://localhost:5000'+route)
        if code==200: values.append(elapsed)
    check('Live '+route+'20 bounded samples healthy',len(values)==20)
    if values:
        values.sort()
        timings[route] = {'samples':len(values),'medianMs':statistics.median(values),
                         'p95Ms':values[math.ceil(.95*len(values))-1]}
summary = {'checks':results,'timings':timings,'scope':'Existing API read paths, normal approved-account sign-in; no logout, refresh revocation, business mutation, payment, RLS activation or provider setting change. These are not installed RLS/revocation SQL benchmarks.'}
output.write_text(json.dumps(summary,indent=2),encoding='utf-8')
print(json.dumps({'checks':len(results),'passed':sum(r['passed'] for r in results),
                  'failures':[{'name':r['name'],'status':r['status']} for r in results if not r['passed']], 'timings':timings}))
raise SystemExit(0 if all(r['passed'] for r in results) else 1)
