"""Read-only CSV preview/quality and private-service checks. Never executes an import."""
import json,sys,uuid,urllib.request,urllib.error
from pathlib import Path
import os
demo_root=Path(os.environ.get('CONFLUMIX_DEMO_ROOT',str(Path(__file__).resolve().parents[3]/'CONFLUMIX-DEMO')))
sys.path.insert(0,str(demo_root/'scripts'))
from conflumix_demo import Client,load_env
env=load_env(str(demo_root/'.env'));client=Client(env=env,min_interval=0);client.login()
checks=[]
def check(name,passed):
    checks.append(dict(name=name,passed=bool(passed)))
    Path('.tmp/haven-intelligence/csv-private.json').write_text(json.dumps(checks,indent=2))
    if not passed:raise AssertionError(name)
def post(url,body,headers=None):
    r=urllib.request.Request(url,method='POST',data=json.dumps(body).encode(),headers={'Content-Type':'application/json',**(headers or {})})
    try:
        with urllib.request.urlopen(r,timeout=90) as response:return response.status,json.load(response)
    except urllib.error.HTTPError as response:return response.code,None
auth={'Authorization':'Bearer '+client.access_token};sku='ISOLATED-PREVIEW-'+str(uuid.uuid4())
rows=[dict(rowNumber=i+2,title='ISOLATED preview only',description='Not saved or published',price=100,quantity=1,sku=sku+str(i),categoryId=None,attributes=[]) for i in range(4)]
rows[1]['price']=-1;rows[2]['sku']=rows[0]['sku'];rows[3]['title']=''
url='http://localhost:5000/api/seller/trove/transfers/imports/preview'
code,data=post(url,dict(operationId=str(uuid.uuid4()),rows=rows),auth)
check('Existing TROVE preview authorized',code==200)
check('CSV server preview keeps valid/invalid/duplicate populations separate',data['ready']==1 and data['invalid']==2 and data['duplicates']==1)
check('Preview returns no created listing IDs','createdIds' not in data)
check('Anonymous import preview denied',post(url,dict(operationId=str(uuid.uuid4()),rows=rows))[0]==401)
code,quality=post('http://localhost:5000/api/seller/trove/import-quality',dict(rows=[{'SKU':'a','Price':'100'},{'SKU':'a','Price':'bad'},{'SKU':'b','Price':''}],identifierColumn='SKU',validationStatuses=['valid','duplicate','invalid'],numericColumns=['Price']),auth)
check('Protected gateway computes actual Pandas import quality',code==200)
check('Quality duplicates retained as a separate count',quality['duplicateCount']==1)
check('Quality numeric conversion flags malformed value',any(x['column']=='Price' and x['count']==1 for x in quality['typeErrors']))
for route in ['/v1/haven/resource-social-intelligence','/v1/shared/engagement-analysis','/v1/trove/commercial-intelligence','/v1/reuse/resale-intelligence','/v1/forge/skill-opportunity-intelligence']:
    check('Private Python missing-key denied '+route,post('http://localhost:8000'+route,{})[0]==401)
    check('Private Python wrong-key denied '+route,post('http://localhost:8000'+route,{}, {'X-Conflumix-Analytics-Key':'incorrect-isolated-test-key'})[0]==401)
print(f'{len(checks)} CSV preview/quality and private analytical boundary assertions passed. No import execution.')
