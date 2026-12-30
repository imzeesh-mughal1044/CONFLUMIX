import sys as __credential_sys, os as __credential_os
__credential_sys.path.insert(0,__credential_os.path.join(__credential_os.environ.get("CONFLUMIX_DEMO_DIR","F:/CONFLUMIX-DEMO"),"scripts"))
# Read-only HAVEN acceptance against existing approved accounts. No operational writes.
import json, os, pathlib, urllib.request, urllib.error

def env_file(path):
    out={}
    for line in pathlib.Path(path).read_text(encoding='utf-8-sig').splitlines():
        if line.strip() and not line.lstrip().startswith('#') and '=' in line:
            k,v=line.split('=',1);out[k.strip()]=v.strip().strip('"').strip("'")
    return out

def request(url,headers=None,body=None):
    try:
        with urllib.request.urlopen(urllib.request.Request(url,data=body,headers=headers or {}),timeout=30) as r:
            return r.status,json.loads(r.read())
    except urllib.error.HTTPError as e:
        return e.code,None

web=env_file('apps/web/.env.local');creds=__import__("conflumix_demo").load_env();api=web['NEXT_PUBLIC_API_BASE_URL'].rstrip('/');url=web['NEXT_PUBLIC_SUPABASE_URL'].rstrip('/');key=web.get('NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY') or web.get('NEXT_PUBLIC_SUPABASE_ANON_KEY');results=[]
for path in ['/api/haven/organization/me','/api/haven/organization/needs']:
    status,_=request(api+path);assert status==401,(path,status);results.append({'check':'anonymous '+path,'status':status})
other={**creds,**__import__("conflumix_demo").load_demo_credentials("professional")}
for label,account in [('approved-account-A',creds),('approved-account-B',other)]:
    status,session=request(url+'/auth/v1/token?grant_type=password',{'apikey':key,'Content-Type':'application/json'},json.dumps({'email':account['DEMO_EMAIL'],'password':account['DEMO_PASSWORD']}).encode());assert status==200,(label,'authentication',status)
    headers={'Authorization':'Bearer '+session['access_token']}
    first_status,first=request(api+'/api/haven/organization/me',headers);second_status,second=request(api+'/api/haven/organization/me',headers)
    results.append({'check':label+' repeated organization read','statuses':[first_status,second_status]})
    assert first_status==second_status==200,(label,'organization read',first_status,second_status)
    assert (first.get('organization') or {}).get('id')==(second.get('organization') or {}).get('id')
    assert (first.get('organization') or {}).get('version')==(second.get('organization') or {}).get('version')
    for path in ['/api/haven/organization/needs','/api/haven/matching?role=organization']:
        status,_=request(api+path,headers);expected=[200,503] if first.get('eligible') else [403,409]
        results.append({'check':label+' '+path,'status':status});assert status in expected,(label,path,status)
print(json.dumps({'mode':'Existing accounts, read-only operational API, no profile/need mutations','results':results},indent=2))
pathlib.Path('.tmp/haven-studio-readonly-results.json').write_text(json.dumps(results,indent=2))
