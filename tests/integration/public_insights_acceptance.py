"""Real public persisted-reader → API → Python checks. No mutations/auth claims."""
import json
import urllib.error
import urllib.request
from pathlib import Path

results=[]
def read(path,expected=200):
    try:
        with urllib.request.urlopen('http://127.0.0.1:5000'+path,timeout=45) as response:
            status,raw=response.status,response.read()
    except urllib.error.HTTPError as error:
        status,raw=error.code,error.read()
    assert status==expected,(path,status,raw[:200])
    data=json.loads(raw) if raw else None
    results.append(dict(path=path,status=status))
    return data

for mode in ['reuse','donations']:
    data=read('/api/insights/'+mode+'?range=year')
    assert data['state'] in ['ready','empty']
    assert set(data)=={'state','metrics','charts','facets','asOf','quality','definition'}
    assert 'NaN' not in json.dumps(data)
    if mode=='reuse':
        assert sum(r['value'] for r in data['charts']['categories'])==data['metrics']['published']
    else:
        assert data['metrics']['unmatched'] is None
        assert sum(r['value'] for r in data['charts']['resources'])==data['metrics']['resourceRecords']
        assert sum(r['value'] for r in data['charts']['needs'])==data['metrics']['needRecords']
    empty=read('/api/insights/'+mode+'?category=unmatched-public-insights-category')
    assert empty['state']=='empty'
    read('/api/insights/'+mode+'?range=custom&start=2026-12-20&end=2026-12-19',400)
    read('/api/insights/'+mode+'?actor=other-account',400)
read('/api/insights/reuse?minPrice=20&maxPrice=1',400)
read('/api/insights/reuse?condition=fair&range=90')
read('/api/insights/donations?recordType=resources&urgency=none')
read('/api/insights/donations?recordType=needs&urgency=priority')
read('/api/insights/forge',400)
Path('tmp/public-insights-acceptance.json').write_text(json.dumps({'boundary':'Actual anonymous public analytics; no private records or business writes','results':results},indent=2))
print('PASS',len(results),'actual public Insights HTTP/contract cases')
