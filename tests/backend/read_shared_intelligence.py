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
parser.add_argument('--credentials-file',type=pathlib.Path,help='Existing approved JSON account configuration; no file is created.')
parser.add_argument('--api',default='http://localhost:5000')
args=parser.parse_args()
sys.path.insert(0,str(args.accounts_directory/'scripts'))
from conflumix_demo import Client, load_env  # Existing authorized local toolkit.
env=load_env(str(args.accounts_directory/'.env'))
if args.account=='visitor':
    env.update(json.loads((args.accounts_directory/'relay/credentials.local.json').read_text()))
if args.credentials_file:
    env.update(json.loads(args.credentials_file.read_text()))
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
