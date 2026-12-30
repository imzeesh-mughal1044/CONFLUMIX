"""Bounded resource acceptance. Credentials stay in memory; exact fixture IDs recorded for guarded cleanup."""
import sys as __credential_sys, os as __credential_os
__credential_sys.path.insert(0,__credential_os.path.join(__credential_os.environ.get("CONFLUMIX_DEMO_DIR","F:/CONFLUMIX-DEMO"),"scripts"))
import base64, json, os, pathlib, time, urllib.request, urllib.error, uuid

ROOT=pathlib.Path(__file__).resolve().parents[2]
def env(path):
    return dict((k.strip(),v.strip().strip('"').strip("'")) for line in path.read_text(encoding='utf-8-sig').splitlines() if line.strip() and not line.lstrip().startswith('#') and '=' in line for k,v in [line.split('=',1)])
web=env(ROOT/'apps/web/.env.local'); credentials=__import__("conflumix_demo").load_env()
other={**credentials,**__import__("conflumix_demo").load_demo_credentials("professional")}
api=os.environ.get('HAVEN_TEST_API','http://localhost:5001'); sb=web['NEXT_PUBLIC_SUPABASE_URL'].rstrip('/'); key=web['NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY']
results=[]; manifest={'prefix':'HAVEN Task1 acceptance '+str(uuid.uuid4()),'resources':[],'images':[]}
manifest_path=ROOT/'.tmp/haven-task1-live.json'
def remember():manifest_path.write_text(json.dumps(manifest,indent=2))
def request(path,method='GET',body=None,token=None,headers=None,raw=None):
    hdr={'Content-Type':'application/json',**(headers or {})}
    if token:hdr['Authorization']='Bearer '+token
    data=raw if raw is not None else json.dumps(body).encode() if body is not None else None
    url=path if path.startswith('https://') else api+path
    try:
        with urllib.request.urlopen(urllib.request.Request(url,data=data,method=method,headers=hdr),timeout=45) as r:
            value=r.read();return r.status,json.loads(value) if 'application/json' in r.headers.get('Content-Type','') else value
    except urllib.error.HTTPError as e:
        value=e.read()
        try:value=json.loads(value)
        except ValueError: value='non-json error'
        return e.code,value
def check(label,actual,expected):
    assert actual==expected,(label,actual,expected)
    results.append(label)
    print('PASS',label,flush=True)
def login(creds):
    status,data=request(sb+'/auth/v1/token?grant_type=password','POST',{'email':creds['DEMO_EMAIL'],'password':creds['DEMO_PASSWORD']},headers={'apikey':key})
    assert status==200,('authentication',status)
    return data['access_token']
if __name__ == "__main__":
    a=login(credentials);b=login(other)
    status,options=request('/api/haven/needs/options');check('taxonomy options',status,200)
    category=next(c for c in options['categories'] if c['mode']=='haven');locality=options['localities'][0]
    p=dict(title=manifest['prefix']+' books',categoryId=category['id'],localityId=locality['id'],description='Controlled usable books for community education acceptance testing.',condition='good_functional',quantity=4,unit='items',availability='available',handoverMethod='Collection by arrangement',availabilityWindow='Weekdays',handoverInstructions='Public meeting point by arrangement',handlingConstraints='Keep dry',attributes={})
    check('anonymous create blocked',request('/api/haven/my/resources','POST',{'resource':p,'clientRequestId':str(uuid.uuid4())})[0],401)
    key1=str(uuid.uuid4());payload=dict(resource=p,clientRequestId=key1,publish=False,version=0)
    status,data=request('/api/haven/my/resources','POST',payload,a);check('draft create',status,200);rid=data['id'];manifest['resources'].append(rid);remember();version=data['version']
    check('idempotent repeated create',request('/api/haven/my/resources','POST',payload,a)[1]['id'],rid)
    check('private draft public exclusion',request('/api/haven/resources/'+rid)[0],404)
    check('cross-account draft exclusion',request('/api/haven/my/resources/'+rid,token=b)[0],404)
    status,detail=request('/api/haven/my/resources/'+rid,token=a);check('draft persisted',detail['resource']['title'],p['title'])
    check('cross-account edit blocked',request('/api/haven/my/resources/'+rid,'PUT',{**payload,'version':version},b)[0],404)
    check('negative quantity rejected',request('/api/haven/my/resources/'+rid,'PUT',{**payload,'resource':{**p,'quantity':-1},'version':version},a)[0],400)
    check('unknown category rejected',request('/api/haven/my/resources/'+rid,'PUT',{**payload,'resource':{**p,'categoryId':str(uuid.uuid4())},'version':version},a)[0],400)
    png=base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jFPkAAAAASUVORK5CYII=')
    boundary='haven'+uuid.uuid4().hex
    def multipart(content,mime):return (f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="test.png"\r\nContent-Type: {mime}\r\n\r\n'.encode()+content+f'\r\n--{boundary}--\r\n'.encode())
    headers={'Content-Type':'multipart/form-data; boundary='+boundary,'If-Match':str(version)}
    check('spoofed photo rejected',request('/api/haven/my/resources/'+rid+'/images','POST',token=a,headers=headers,raw=multipart(b'not an image','image/png'))[0],400)
    status,uploaded=request('/api/haven/my/resources/'+rid+'/images','POST',token=a,headers=headers,raw=multipart(png,'image/png'));check('private photo upload',status,200);image=uploaded['id'];version=uploaded['version'];manifest['images'].append({'resource':rid,'id':image});remember()
    check('private photo public exclusion',request(f'/api/haven/resources/{rid}/images/{image}')[0],404)
    check('private photo owner retrieval',request(f'/api/haven/my/resources/{rid}/images/{image}',token=a)[0],200)
    check('private photo cross-account exclusion',request(f'/api/haven/my/resources/{rid}/images/{image}',token=b)[0],404)
    status,data=request('/api/haven/my/resources/'+rid,'PUT',{**payload,'version':version,'publish':True},a);check('resource publication',status,200);version=data['version']
    status,public=request('/api/haven/resources/'+rid);check('public resource detail',status,200)
    check('public identity whitelist',any(k in json.dumps(public).lower() for k in ['@','object_path','owner_user_id','phone','authuserid']),False)
    check('public photo proxy',request(f'/api/haven/resources/{rid}/images/{image}')[0],200)
    check('stale write rejected',request('/api/haven/my/resources/'+rid,'PUT',{**payload,'version':version-1,'publish':True},a)[0],409)
    for query in ['search='+urllib.parse.quote(manifest['prefix']),'categoryId='+category['id'],'localityId='+locality['id'],'condition=good_functional&minimumQuantity=4&unit=items','sort=title&pageSize=1','page=9999&pageSize=1']:
        status,data=request('/api/haven/resources?'+query);check('browse '+query.split('=')[0],status,200)
        if 'page=9999' in query:check('empty page retains total',data['total']>=1,True)
    status,analysis=request('/api/haven/resources/analytics?search='+urllib.parse.quote(manifest['prefix']));check('Python persisted resource analysis',status,200);check('analytics listing denominator',analysis['total'],1)
    bulk={'rows':[{'id':rid,'version':version,'resource':{**p,'quantity':3},'publish':False,'withdraw':False}],'confirm':False}
    status,preview=request('/api/haven/my/resources/bulk','POST',bulk,a);check('bulk preview',status,200);check('bulk eligible',preview['eligible'],True)
    check('preview has no write',request('/api/haven/my/resources/'+rid,token=a)[1]['resource']['version'],version)
    status,report=request('/api/haven/my/resources/bulk','POST',{**bulk,'confirm':True},a);check('bulk confirm',report['confirmed'],True);version+=1
    imp={'rows':[{'clientRequestId':str(uuid.uuid4()),'resource':{**p,'title':manifest['prefix']+' imported'}}],'confirm':False}
    check('import validation',request('/api/haven/my/resources/import','POST',imp,a)[1]['eligible'],True)
    status,imported=request('/api/haven/my/resources/import','POST',{**imp,'confirm':True},a);check('import confirms draft',status,200);manifest['resources']+=imported['ids'];remember()
    check('import retry idempotent',request('/api/haven/my/resources/import','POST',{**imp,'confirm':True},a)[1]['ids'],imported['ids'])
    check('imported draft private',request('/api/haven/resources/'+imported['ids'][0])[0],404)
    check('owner export',request('/api/haven/my/resources/export',token=a)[0],200)
    check('cross-account withdrawal blocked',request('/api/haven/my/resources/'+rid+'/withdraw','POST',{'version':version},b)[0],409)
    check('owner withdrawal',request('/api/haven/my/resources/'+rid+'/withdraw','POST',{'version':version},a)[0],200)
    check('withdrawn public exclusion',request('/api/haven/resources/'+rid)[0],404)
    check('withdrawn photo public exclusion',request(f'/api/haven/resources/{rid}/images/{image}')[0],404)
    check('retained private history',len(request('/api/haven/my/resources/'+rid+'/history',token=a)[1]['items'])>=4,True)
    for route in ['/api/haven/organization/me','/api/haven/organization/needs','/api/haven/matching?role=organization']:
        status,_=request(route,token=a);check('preserved '+route,status in [200,409,403],True)
    for query in ['sort=newest','marketplace=trove','cause=Education','resourceRequirement=laptop','sort=required_date&page=9999']:
        check('need discovery '+query,request('/api/haven/needs?'+query)[0],200)
    manifest['results']=results;remember();print(json.dumps({'passed':len(results),'cleanupManifest':str(manifest_path)}))
