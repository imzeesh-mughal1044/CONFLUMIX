"""ISOLATED browser fixtures. No HTTP or database writes."""
import json,sys,uuid
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[2]/'services/analytics'))
from src.reuse_resale import ResaleRequest,analyze_resale
from src.reuse_benchmark import BenchmarkRequest,BenchmarkObservation,analyze_reuse_benchmark
root=Path(__file__).resolve().parents[2]/'.tmp/relay-intelligence'
listings=[];events=[];saves=[];transactions=[]
for i in range(20):
 id=str(uuid.uuid5(uuid.NAMESPACE_URL,f'isolated-relay-analytics-{i}'))
 listings.append(dict(id=id,title=f'ISOLATED TEST Laptop {i:02}',category='Fixture laptops',category_id='fixture-category',brand='Fixture',model='One',attributes={'ram':{'value':8,'unit':'GB'}},condition='good' if i<10 else 'fair',status='active',availability='available',asking_price=50000+i*1000,currency='PKR',quantity=4,published_at='2026-11-01T00:00:00Z',current_saves=i%5,location_id='fixture-city',region='ISOLATED City'))
 for k in range(i%5):saves.append(dict(id=f's{i}-{k}',listing_id=id,saved_at='2026-12-10T10:00:00Z'))
 for j in range(30):
  base=dict(listing_id=id,visitor=f'fixture:{i}-{j}',source='discovery',occurredAt='2026-12-10T10:00:00Z',impressionId=None)
  events.extend([dict(base,id=f'i{i}-{j}',type='impression'),dict(base,id=f'v{i}-{j}',type='detail_view')])
  if j==0:events.append(dict(base,id=f'c{i}',type='listing_click')|{'impressionId':f'i{i}-{j}'})
  if j<i:events.append(dict(base,id=f'contact{i}-{j}',type='contact_initiation'))
 transactions.append(dict(id=f't{i}',listing_id=id,status='completed',created_at='2026-12-09T10:00:00Z',completed_at='2026-12-10T10:00:00Z',agreed_price=45000+i*1000,original_asking_price=50000+i*1000,quantity=3,currency='PKR',payment_state='offline_recorded',payment_record_state='offline_recorded',payment_currency='PKR',total=(45000+i*1000)*3,amount_minor=(45000+i*1000)*300,refund_minor=0,condition_snapshot='good' if i<10 else 'fair',offer_id=None))
for model in ['professional','community']:
 payload=ResaleRequest(model=model,start='2026-12-01T19:00:00Z',end='2026-12-31T19:00:00Z',observedThrough='2027-01-01T00:00:00Z',collection=[{'startedAt':'2026-11-01T00:00:00Z'}],listings=listings,events=events,saves=saves,transactions=transactions if model=='professional' else [])
 (root/f'fixture-{model}.json').write_text(json.dumps(analyze_resale(payload)),encoding='utf-8')
analysis=analyze_reuse_benchmark(BenchmarkRequest(askingPrice=60000,observations=[BenchmarkObservation(price=p,date='2026-12-10',condition='good') for p in [45000,50000,55000,60000,65000,70000,75000,200000]]))
(root/'fixture-benchmark.json').write_text(json.dumps(dict(source='asking',scope='exact',comparableDefinition='ISOLATED TEST full specification cohort',comparableListings=[],analysis=analysis)),encoding='utf-8')
print('Three labeled isolated fixture responses generated; no submissions.')
