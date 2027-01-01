"""Print aggregate-only owner intelligence using an existing approved test account.
No account creation, event submission, database credentials or token output.
"""
import argparse
import json
import pathlib
import sys
import urllib.error
import urllib.request
import uuid

parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('entity_type',choices=['product','reuse_listing','task','need','resource'])
parser.add_argument('entity_id',type=uuid.UUID)
parser.add_argument('--accounts-directory',type=pathlib.Path,required=True)
parser.add_argument('--account',choices=['owner','visitor'],default='owner')
parser.add_argument('--credentials-file',type=pathlib.Path,help='Existing approved non-secret role manifest; plaintext passwords are not accepted.')
parser.add_argument('--api',default='http://localhost:5000')
args=parser.parse_args()
sys.path.insert(0,str(args.accounts_directory/'scripts'))
from conflumix_demo import Client, load_env  # Existing authorized local toolkit.
env=load_env(str(args.accounts_directory/'.env'))
if args.account=='visitor':
    env.update(__import__("conflumix_demo").load_demo_credentials("professional"))
if args.credentials_file:
    manifest=json.loads(args.credentials_file.read_text())
    if 'DEMO_PASSWORD' in manifest:
        raise SystemExit('Plaintext credentials are retired; use an approved role manifest.')
    env.update(__import__("conflumix_demo").load_demo_credentials(manifest.get('credentialRole','professional')))
client=Client(env=env,min_interval=0)
try:
    client.login()
    request=urllib.request.Request(f'{args.api}/api/intelligence/entities/{args.entity_type}/{args.entity_id}',
        headers={'Authorization':'Bearer '+client.access_token})
    with urllib.request.urlopen(request,timeout=40) as response:
        data=json.load(response)
        print(json.dumps({k:data[k] for k in ['status','period','totals','associatedClicks','ctr','uniqueIdentifiableViewers','comparison']},indent=2))
except urllib.error.HTTPError as error:
    print(f'HTTP {error.code}: owner-only summary unavailable for this account.')
    sys.exit(1)
except Exception:
    print('Account sign-in or analytical service unavailable; no zero-activity result inferred.')
    sys.exit(1)
