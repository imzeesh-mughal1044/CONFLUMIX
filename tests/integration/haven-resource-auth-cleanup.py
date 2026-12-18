"""Delete only the recorded temporary ordinary Auth account, after app fixture cleanup."""
import json, os, pathlib, urllib.request, urllib.error
root=pathlib.Path(__file__).resolve().parents[2];assert json.loads((root/'.tmp/haven-task1-cleanup-plan.json').read_text()).get('databaseCleaned') is True;fixture=json.loads((root/'.tmp/haven-task1-ordinary.json').read_text());assert fixture['prefix'].startswith('HAVEN Task1 ordinary ')
config=json.loads((pathlib.Path(os.environ['APPDATA'])/'Microsoft/UserSecrets/358379f0-303c-4c1f-93b2-43f9d9d8cb9e/secrets.json').read_text(encoding='utf-8-sig'));key=config.get('Supabase:SecretKey') or config['Supabase']['SecretKey'];base=(config.get('Supabase:Url') or config['Supabase']['Url']).rstrip('/');assert base=='https://ddjwwkhvtcmuwkjjukbk.supabase.co'
headers={'apikey':key}
if not key.startswith('sb_secret_'):headers['Authorization']='Bearer '+key
url=base+'/auth/v1/admin/users/'+fixture['authUserId']
def request(method):
    try:
        with urllib.request.urlopen(urllib.request.Request(url,method=method,headers=headers),timeout=40) as r:return r.status,json.loads(r.read())
    except urllib.error.HTTPError as e:return e.code,None
status,data=request('GET');assert status==200 and data['email'].startswith('haven-task1-') and data['email'].endswith('@example.invalid')
assert request('DELETE')[0] in [200,204]
assert request('GET')[0]==404
print('Exact temporary ordinary Auth account removed; absence verified.')
