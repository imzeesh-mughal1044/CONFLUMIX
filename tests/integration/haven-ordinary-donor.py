"""Create one confirmed temporary ordinary account, exercise donor paths, retain guarded cleanup IDs."""
import sys as __credential_sys, os as __credential_os
__credential_sys.path.insert(0,__credential_os.path.join(__credential_os.environ.get("CONFLUMIX_DEMO_DIR","F:/CONFLUMIX-DEMO"),"scripts"))
import json, os, pathlib, secrets, urllib.request, urllib.error, uuid
root=pathlib.Path(__file__).resolve().parents[2]
env=__import__("conflumix_demo").load_env()
config=json.loads((pathlib.Path(os.environ['APPDATA'])/'Microsoft/UserSecrets/358379f0-303c-4c1f-93b2-43f9d9d8cb9e/secrets.json').read_text(encoding='utf-8-sig'))
secret=config.get('Supabase:SecretKey') or config['Supabase']['SecretKey'];sb=env['NEXT_PUBLIC_SUPABASE_URL'].strip('"').rstrip('/');key=env['NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY'].strip('"');api=os.environ.get('HAVEN_TEST_API','http://localhost:5001')
manifest={'prefix':'HAVEN Task1 ordinary '+uuid.uuid4().hex,'resources':[]};file=root/'.tmp/haven-task1-ordinary.json'
def remember():file.write_text(json.dumps(manifest,indent=2))
def req(url,method='GET',body=None,headers=None):
    if url.startswith('/'):url=api+url
    with urllib.request.urlopen(urllib.request.Request(url,method=method,data=json.dumps(body).encode() if body is not None else None,headers={'Content-Type':'application/json',**(headers or {})}),timeout=40) as r:return json.loads(r.read())
admin={'apikey':secret}
if not secret.startswith('sb_secret_'):admin['Authorization']='Bearer '+secret
email='haven-task1-'+uuid.uuid4().hex+'@example.invalid';password=secrets.token_urlsafe(26)
account=req(sb+'/auth/v1/admin/users','POST',{'email':email,'password':password,'email_confirm':True},admin);manifest['authUserId']=account['id'];remember()
session=req(sb+'/auth/v1/token?grant_type=password','POST',{'email':email,'password':password},{'apikey':key});auth={'Authorization':'Bearer '+session['access_token']}
profile=req('/api/auth/me',headers=auth);manifest['accountId']=profile['accountId'];remember();assert not profile['sellerAccess']['hasSellerProfile']
organization=req('/api/haven/organization/me',headers=auth);assert organization['organization'] is None
options=req('/api/haven/needs/options');category=next(c for c in options['categories'] if c['mode']=='haven' and c['name']=='Education and Books')
p=dict(title=manifest['prefix']+' books',description='Usable education books for an ordinary donor publication test.',categoryId=category['id'],localityId=options['localities'][0]['id'],condition='good_functional',quantity=2,unit='books',availability='available',handoverMethod='Collection by arrangement',attributes={})
write={'resource':p,'publish':False,'clientRequestId':str(uuid.uuid4())};draft=req('/api/haven/my/resources','POST',write,auth);manifest['resources'].append(draft['id']);remember()
published=req('/api/haven/my/resources/'+draft['id'],'PUT',{**write,'publish':True,'version':draft['version']},auth)
assert req('/api/haven/resources/'+draft['id'])['resource']['status']=='active'
req('/api/haven/my/resources/'+draft['id']+'/withdraw','POST',{'version':published['version']},auth)
manifest['passed']=4;remember();print('PASS: ordinary account has no seller profile or organization; draft, publish, public discovery and withdrawal succeeded.')
