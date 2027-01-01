"""Actual two-account read-only acceptance; only replays genuine browser IDs.

Run after intelligence-persistence-browser.cjs. Credentials stay in ignored local
evidence. Artificial requests are invalid and must be rejected before storage.
"""
import concurrent.futures
import copy
import json
import pathlib
import sys
import urllib.error
import urllib.request
import uuid

ROOT = pathlib.Path(__file__).resolve().parents[2]
DIRECTORY = ROOT / '.tmp/intelligence-persistence'
private = json.loads((DIRECTORY / 'browser.private.json').read_text())
browser = json.loads((DIRECTORY / 'browser-results.json').read_text())
checks = []
coverage_gaps = []
database = json.loads((DIRECTORY / 'database-browser-results.json').read_text())
def check(name, condition, detail=None):
    checks.append(dict(name=name, passed=bool(condition), detail=detail))
def request(path, identity=None, body=None, token=None, base='http://localhost:5000'):
    headers = {'Content-Type': 'application/json'}
    if token or identity:
        headers['Authorization'] = token or private['tokens'][identity]
    req = urllib.request.Request(base + path, headers=headers,
          data=json.dumps(body).encode() if body is not None else None)
    try:
        with urllib.request.urlopen(req, timeout=35) as response:
            raw = response.read()
            return response.status, json.loads(raw) if raw else None, dict(response.headers)
    except urllib.error.HTTPError as error:
        return error.code, None, dict(error.headers)

event_path = '/api/intelligence/engagement/events'
summaries = {}
entities = {(s['entityType'], s['entityId']): s for s in browser['surfaces']}
for (kind, ident), surface in entities.items():
    path = f'/api/intelligence/entities/{kind}/{ident}'
    statuses = {}
    for identity in ['owner', 'visitor']:
        status, data, headers = request(path, identity)
        statuses[identity] = status
        if status == 200:
            summaries[f'{kind}/{ident}'] = dict(identity=identity, totals=data['totals'],
                associatedClicks=data['associatedClicks'], uniqueIdentifiableViewers=data['uniqueIdentifiableViewers'])
            check(f"{surface['name']} owner aggregate", data['period']['comparisonAvailable'] is False and data['period']['incomplete'] is True, data['totals'])
            check(f"{surface['name']} private no-store", 'no-store' in headers.get('Cache-Control',''))
            serialized = json.dumps(data)
            check(f"{surface['name']} no raw visitor history", 'visitor_key' not in serialized and '"visitor"' not in serialized and 'browserId' not in serialized)
    expected = {}
    for identity in ['owner','visitor']:
        ownership = next(c for c in database['checks'] if c['name'].startswith(identity+' '+surface['name']+' ') and isinstance(c.get('detail'),dict) and 'owned' in c['detail'])
        expected[identity] = 200 if ownership['detail']['owned'] else 404
    check(f"{surface['name']} two-account isolation", statuses == expected, {'actual':statuses,'expected':expected})
    if 200 not in expected.values():
        coverage_gaps.append(f"{surface['name']}: no configured account owns this entity; genuine owner-summary/self-visit browser acceptance needs the existing publisher account.")
    check(f"{surface['name']} anonymous summary denied", request(path)[0] == 401)

phase = sys.argv[1] if len(sys.argv)>1 else 'before'
if phase == 'before':
    # This is an exact retransmission of a genuine UI request, not a new observation.
    captured = next(b for b in reversed(private['batches']) if b['identity']=='visitor')
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
        statuses = list(pool.map(lambda _:request(event_path,'visitor',captured['body'])[0],range(4)))
    check('Concurrent retry of genuine browser IDs', statuses == [204]*4, statuses)
    bad = copy.deepcopy(captured['body'])
    bad['events'] = [bad['events'][0]]
    bad['events'][0]['id'] = str(uuid.uuid4())
    bad['events'][0]['type'] = 'purchase'
    check('Invalid business event rejected before persistence',request(event_path,'visitor',bad)[0] == 400)
    bad['events'][0]['type'] = 'detail_view'
    bad['events'][0]['occurredAt'] = '2000-01-01T00:00:00Z'
    check('Backdated artificial event rejected',request(event_path,'visitor',bad)[0] == 400)
    check('Empty batch rejected',request(event_path,body={'browserId':str(uuid.uuid4()),'events':[]})[0] == 400)
    check('Expired/invalid bearer cannot downgrade to anonymous',request(event_path,body=captured['body'],token='Bearer invalid-test-token')[0] == 401)
    bad = copy.deepcopy(captured['body']);bad['accountId'] = str(uuid.uuid4())
    check('Client-supplied identity rejected',request(event_path,'visitor',bad)[0] == 400)
    bad = copy.deepcopy(captured['body']);bad['browserId'] = None
    check('Anonymous identity required',request(event_path,body=bad)[0] == 400)
    check('Python endpoint requires server-only credential',request('/v1/shared/engagement-analysis',body={},base='http://127.0.0.1:8000')[0] == 401)
else:
    previous=json.loads((DIRECTORY/'http-before.json').read_text())
    check('Persisted owner totals survive API service restart', summaries == previous['summaries'])
result=dict(phase=phase,checks=checks,summaries=summaries,coverageGaps=coverage_gaps)
(DIRECTORY/f'http-{phase}.json').write_text(json.dumps(result,indent=2))
print(json.dumps(dict(phase=phase,passed=sum(c['passed'] for c in checks),failed=[c for c in checks if not c['passed']])))
sys.exit(1 if any(not c['passed'] for c in checks) else 0)
