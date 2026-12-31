"""Approved accounts, aggregate evidence only. Refresh is opt-in, one attempt, no retry.
No logout, payment, decision, allocation, fixture write or credential export.
"""
import argparse
import json
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

sys.path.insert(0, 'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client, load_env, load_demo_credentials

parser = argparse.ArgumentParser()
parser.add_argument('--refresh-once', action='store_true')
parser.add_argument('--label', default='baseline')
args = parser.parse_args()
root = Path('docs/security/evidence')
evidence = {'checks': [], 'refresh': None}

def request(path, token=None, post=False):
    start = time.perf_counter()
    req = urllib.request.Request('http://localhost:5000'+path, method='POST' if post else 'GET',
        headers={'Authorization': 'Bearer '+token} if token else {})
    try:
        with urllib.request.urlopen(req, timeout=150 if post else 30) as response:
            return response.status, json.load(response), dict(response.headers), (time.perf_counter()-start)*1000
    except urllib.error.HTTPError as error:
        return error.code, None, dict(error.headers), (time.perf_counter()-start)*1000

def check(name, passed, **metadata):
    evidence['checks'].append({'name': name, 'passed': bool(passed), **metadata})

environment = load_env('F:/CONFLUMIX-DEMO/.env')
clients = {}
for role in ('haven', 'community', 'professional'):
    configuration = environment | load_demo_credentials(role)
    client = Client(env=configuration, min_interval=0)
    client.login()
    clients[role] = client
    status, body, _, ms = request('/api/auth/me', client.access_token)
    check(role+' authenticated identity', status == 200 and body['email'].lower() == configuration['DEMO_EMAIL'].lower(), status=status, durationMs=ms)

owner = clients['haven'].access_token
status, body, _, _ = request('/api/haven/organization/me', owner)
owned = status == 200 and isinstance(body, dict) and body.get('organization') is not None
check('HAVEN server-verified organization ownership', owned, status=status)
if args.refresh_once:
    if not owned or not all(c['passed'] for c in evidence['checks']):
        raise RuntimeError('Identity/ownership preflight failed; refresh not attempted.')
    marker = Path('.tmp/config08a-refresh-attempted.json')
    marker.parent.mkdir(exist_ok=True)
    # Exclusive create prevents accidental retries, including after HTTP409 or interruption.
    with marker.open('x', encoding='utf-8') as file:
        json.dump({'attemptClaimedAt': time.time(), 'maximumAttempts': 1}, file)
    try:
        status, _, _, ms = request('/api/haven/matching/refresh', owner, post=True)
        evidence['refresh'] = {'attempts': 1, 'status': status, 'wallMs': ms, 'retried': False}
    except Exception as error:
        evidence['refresh'] = {'attempts': 1, 'errorCategory': type(error).__name__, 'retried': False}

check('Anonymous matching denial', request('/api/haven/matching')[0] == 401)
check('Anonymous analytics denial', request('/api/haven/matching/analytics')[0] == 401)
responses = {}
for role, path in (
    ('haven', '/api/haven/matching?role=organization'),
    ('haven', '/api/haven/matching/analytics'),
    ('community', '/api/haven/matching?role=seller&workspace=community'),
    ('professional', '/api/haven/matching?role=seller&workspace=reuse'),
    ('community', '/api/haven/matching?role=seller&workspace=trove'),
):
    status, body, headers, ms = request(path, clients[role].access_token)
    check(role+' '+path, status == 200, status=status, durationMs=ms)
    check(role+' matching cache isolation '+path, all(value in headers.get('Cache-Control', '') for value in ('private','no-store')), status=status)
    if status == 200 and 'workspace=' in path:
        responses[(role,path.split('workspace=')[1])] = {row['id'] for row in body.get('items',[])}

left=responses.get(('community','community'))
right=responses.get(('professional','reuse'))
if left is not None and right is not None:
    check('Community and professional seller matches remain disjoint',not left.intersection(right),communityCount=len(left),professionalCount=len(right))

for role in ('community', 'professional'):
    status, body, _, _ = request('/api/haven/organization/me', clients[role].access_token)
    if status == 200 and body.get('organization') is None:
        status, _, _, _ = request('/api/haven/matching?role=organization', clients[role].access_token)
        check(role+' cannot read foreign organization matches', status == 409, status=status)

target = root / ('CONFIGURATION_08A_HTTP_'+args.label.upper()+'.json')
target.write_text(json.dumps(evidence, indent=2), encoding='utf-8')
print(json.dumps({'checks': len(evidence['checks']), 'passed': sum(c['passed'] for c in evidence['checks']), 'refresh': evidence['refresh']}))
