"""Six-minute authenticated GET-only observation; never refreshes matching."""
import argparse
import json
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument('--api-log', type=Path, required=True)
parser.add_argument('--baseline-snapshot', required=True)
args = parser.parse_args()
sys.path.insert(0, 'F:/CONFLUMIX-DEMO/scripts')
from conflumix_demo import Client, load_env, load_demo_credentials
configuration = load_env('F:/CONFLUMIX-DEMO/.env') | load_demo_credentials('haven')
client = Client(env=configuration, min_interval=0)
client.login()

def get(path):
    started = time.perf_counter()
    request = urllib.request.Request('http://localhost:5000' + path,
        headers={'Authorization': 'Bearer ' + client.access_token})
    try:
        with urllib.request.urlopen(request, timeout=25) as response:
            return response.status, json.load(response), round((time.perf_counter()-started)*1000, 3)
    except urllib.error.HTTPError as error:
        try:
            body = json.loads(error.read())
        except ValueError:
            body = {}
        return error.code, body, round((time.perf_counter()-started)*1000, 3)
    except Exception as error:
        return None, {'errorCategory': type(error).__name__}, round((time.perf_counter()-started)*1000, 3)

status, identity, _ = get('/api/auth/me')
if status != 200 or identity.get('email', '').lower() != configuration['DEMO_EMAIL'].lower():
    raise RuntimeError('Owner identity verification failed.')
status, organization, _ = get('/api/haven/organization/me')
if status != 200 or organization.get('organization') is None:
    raise RuntimeError('Organization ownership verification failed.')

def latest_commit():
    latest = None
    for line in args.api_log.read_text(encoding='utf-8-sig', errors='replace').splitlines():
        try:
            record = json.loads(line)
            if record.get('Message', '').startswith('HAVEN matching cycle '):
                cycle = json.loads(record['State']['Report'])
                if cycle['outcome'] == 'committed':
                    latest = cycle
        except (ValueError, KeyError):
            continue
    return latest

target = Path('docs/security/evidence/CONFIGURATION_08B_OBSERVATION.json')
samples = []
start = time.monotonic()
for index in range(19):
    remaining = start + index*20 - time.monotonic()
    if remaining > 0:
        time.sleep(remaining)
    sample = {'observedAt': datetime.now(timezone.utc).isoformat(),
              'elapsedSeconds': round(time.monotonic()-start, 3)}
    for label, path in [('matching', '/api/haven/matching?role=organization'),
                        ('analytics', '/api/haven/matching/analytics')]:
        status, body, ms = get(path)
        cycle = latest_commit()
        stamp = cycle.get('snapshotStartedAt') if cycle else args.baseline_snapshot
        age = (datetime.now(timezone.utc)-datetime.fromisoformat(stamp.replace('Z', '+00:00'))).total_seconds() if stamp else None
        sample[label] = {'status': status, 'durationMs': ms,
            'errorCode': body.get('errorCode') if isinstance(body, dict) else None,
            'errorCategory': body.get('errorCategory') if isinstance(body, dict) else None,
            'latestConfirmedWorkerSnapshot': stamp,
            'estimatedSnapshotAgeSeconds': round(age, 3) if age is not None else None,
            'ageScope': 'Client UTC estimate from latest committed local worker telemetry; exact server-age companion samples recorded separately. Startup baseline may be absent.'}
    samples.append(sample)
    target.write_text(json.dumps({'durationSeconds': round(time.monotonic()-start, 3),
        'requiredWindowSeconds': 360, 'forcedRefreshAttempts': 0, 'samples': samples}, indent=2), encoding='utf-8')
    print(json.dumps({'sample': index, **sample}), flush=True)
