"""Concurrent API writes, safety validation and atomic failure using exact recorded fixtures."""
import concurrent.futures, importlib.util, json, pathlib, uuid
spec=importlib.util.spec_from_file_location('resource_checks',pathlib.Path(__file__).with_name('haven-resources.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
a=m.login(m.credentials);b=m.login(m.other);file=m.ROOT/'.tmp/haven-task1-live.json';manifest=json.loads(file.read_text());rid=manifest['resources'][1]
status,data=m.request('/api/haven/my/resources/'+rid,token=a);m.check('owned concurrency fixture',status,200);r=data['resource'];version=r['version']
def edit(label):return m.request('/api/haven/my/resources/'+rid,'PUT',{'resource':{**r,'title':manifest['prefix']+' concurrent '+label},'version':version},a)
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:out=list(pool.map(edit,['A','B']))
m.check('two writers produce one winner',sorted(s for s,_ in out),[200,409]);r=m.request('/api/haven/my/resources/'+rid,token=a)[1]['resource'];m.check('exactly one version increment',r['version'],version+1)
request_id=str(uuid.uuid4());payload={'resource':{**r,'title':manifest['prefix']+' concurrent duplicate'},'clientRequestId':request_id}
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:out=list(pool.map(lambda _:m.request('/api/haven/my/resources','POST',payload,a),range(2)))
created=[body['id'] for s,body in out if s==200];assert created
manifest['resources']+=list(set(created));file.write_text(json.dumps(manifest,indent=2));m.check('duplicate concurrent request bounded',all(s in [200,409] for s,_ in out),True)
replay=m.request('/api/haven/my/resources','POST',payload,a);m.check('lost response retry same identifier',replay[1]['id'],created[0]);m.check('no duplicate identifiers',len(set(created)),1)
batch={'rows':[{'id':rid,'version':r['version'],'resource':r,'withdraw':True}],'confirm':True}
status,report=m.request('/api/haven/my/resources/bulk','POST',batch,b);m.check('foreign bulk excluded',report['confirmed'],False);m.check('foreign bulk keeps owner version',m.request('/api/haven/my/resources/'+rid,token=a)[1]['resource']['version'],r['version'])
status,opts=m.request('/api/haven/needs/options');food=next(c for c in opts['categories'] if c['mode']=='haven' and c['name']=='Food and Essential Supplies')
batch={'rows':[{'id':rid,'version':r['version'],'resource':{**r,'categoryId':food['id'],'attributes':{}},'publish':True}],'confirm':False}
m.check('missing category safety blocked',m.request('/api/haven/my/resources/bulk','POST',batch,a)[1]['eligible'],False)
attrs={d['id']:('2020-01-01' if d['dataType']=='date' else 'Sealed packaging; cool dry storage') for d in food['attributes'] if d['required']};batch['rows'][0]['resource']['attributes']=attrs
m.check('expired food blocked',m.request('/api/haven/my/resources/bulk','POST',batch,a)[1]['eligible'],False)
attrs.update({d['id']:'2030-01-01' for d in food['attributes'] if d['dataType']=='date'});m.check('complete safety preview valid',m.request('/api/haven/my/resources/bulk','POST',batch,a)[1]['eligible'],True)
before=m.request('/api/haven/my/resources?search='+m.urllib.parse.quote(manifest['prefix']),token=a)[1]['total']
bad_import={'confirm':True,'rows':[{'clientRequestId':str(uuid.uuid4()),'resource':{**r,'quantity':1}},{'clientRequestId':str(uuid.uuid4()),'resource':{**r,'quantity':-1}}]}
m.check('invalid import atomic rejection',m.request('/api/haven/my/resources/import','POST',bad_import,a)[1]['confirmed'],False)
m.check('invalid import added nothing',m.request('/api/haven/my/resources?search='+m.urllib.parse.quote(manifest['prefix']),token=a)[1]['total'],before)
for q in ['pageSize=500','page=-1','sort=distance','condition=sold','minimumQuantity=-1']:
    m.check('invalid public filter '+q,m.request('/api/haven/resources?'+q)[0],400)
manifest['concurrencyResults']=m.results;file.write_text(json.dumps(manifest,indent=2));print('Extended API assertions:',len(m.results))
