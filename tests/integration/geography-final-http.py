"""Read-only live checks. Public records only; not authenticated write acceptance."""
import json
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

results = []
ROOT = 'http://127.0.0.1:'


def check(path, expected=200, port=5000, payload=None, headers=None):
    request = urllib.request.Request(ROOT + str(port) + path, headers=headers or {})
    if payload is not None:
        request.data = json.dumps(payload).encode()
        request.add_header('Content-Type', 'application/json')
    start = time.perf_counter()
    try:
        with urllib.request.urlopen(request, timeout=90) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    body = json.loads(raw) if raw.lstrip().startswith((b'{', b'[')) else raw.decode()[:300]
    results.append({'path': path, 'port': port, 'status': status, 'expected': expected,
                    'milliseconds': round((time.perf_counter()-start)*1000, 2), 'passed': status == expected})
    assert status == expected, f'{path}: {status}: {str(body)[:400]}'
    return body


try:
    check('/health')
    check('/health', port=8000)
    province = 'fe42e978-0a15-5d99-a7d7-416910caa118'
    search = check('/api/v1/locations/search?q=Lahore&limit=20')
    settlement = next(row['id'] for row in search['items'] if row.get('featureCode', '').startswith('PPL'))
    for route in ['/api/trove/discovery', '/api/reuse/discovery', '/api/tasks/discovery',
                  '/api/haven/needs', '/api/haven/resources']:
        check(route + '?pageSize=2')
        check(route + '?locationId=' + province + '&pageSize=2')
    for route in ['/api/trove/discovery/facets', '/api/reuse/discovery/attributes']:
        check(route + '?category=Laptops&locationId=' + province)
    for route in ['/api/analytics/trove/browse', '/api/tasks/discovery/analytics',
                  '/api/haven/resources/analytics', '/api/insights/reuse', '/api/insights/donations']:
        check(route + '?locationId=' + province)
    check('/api/discovery?sort=distance', 400)
    check('/api/discovery?sort=distance&locationId=' + province, 400)
    check('/api/discovery?sort=distance&locationId=' + settlement + '&pageSize=2')
    check('/api/haven/organization/needs/summary', 401)
    check('/api/haven/organization/needs/summary?locationId=' + province, 401,
          headers={'X-User-Id': '00000000-0000-0000-0000-000000000001'})
    summary = check('/v1/haven/need-summary', port=8000, payload={'needs': []})
    assert isinstance(summary, dict), 'Need summary must be a JSON object'
finally:
    Path('tmp/geography-final-http.json').write_text(json.dumps(results, indent=2), encoding='utf8')
    print(json.dumps({'checks': len(results), 'passed': sum(row['passed'] for row in results),
                      'failed': [row for row in results if not row['passed']]}, indent=2))
