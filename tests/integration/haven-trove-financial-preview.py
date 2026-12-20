"""Exact real eligible TROVE reference previews; zero confirmation must create nothing."""
import importlib.util,pathlib,uuid
from decimal import Decimal,ROUND_HALF_UP
spec=importlib.util.spec_from_file_location('resources',pathlib.Path(__file__).with_name('haven-resources.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
token=m.login(m.credentials)
status,options=m.request('/api/haven/trove/contributions/financial/options',token=token);m.check('TROVE financial options',status,200)
assert options['sources'],'An existing eligible completed TROVE reference is required; never create a sale for this test.'
source=options['sources'][0]
status,ops=m.request('/api/haven/trove/opportunities',token=token);m.check('owned opportunity',status,200)
need=next(o['needId'] for o in ops['items'] if o['fresh'] and o['eligibility']=='eligible' and o['decision']!='declined')
status,before=m.request('/api/haven/trove/contributions/financial',token=token);m.check('financial count before',status,200)
base=dict(workspace='trove',needId=need,mechanism='trove_seller',sourceId=source['id'])
for rate in [0,1,2,2.25,3]:
 status,preview=m.request('/api/haven/trove/contributions/financial/preview','POST',{**base,'percentage':rate},token);m.check('valid TROVE rate '+str(rate),status,200)
 expected=int((Decimal(source['basisMinor'])*Decimal(str(rate))/100).quantize(Decimal('1'),rounding=ROUND_HALF_UP))
 m.check('exact reference amount '+str(rate),preview['summary']['amountMinor'],expected)
 m.check('reference remains independent '+str(rate),'not evidence of seller income' in preview['summary']['basisDefinition'],True)
 if rate==0:
  m.check('zero cannot initiate contribution',preview['canConfirm'],False)
  m.check('zero confirmation creates no intent',m.request('/api/haven/trove/contributions/financial','POST',{**base,'percentage':0,'clientRequestId':str(uuid.uuid4()),'consentDigest':preview['consentDigest']},token)[0],409)
for rate in [-.01,.99,3.01,1.001]:m.check('invalid TROVE rate '+str(rate),m.request('/api/haven/trove/contributions/financial/preview','POST',{**base,'percentage':rate},token)[0],409)
status,after=m.request('/api/haven/trove/contributions/financial',token=token);m.check('financial count after',status,200);m.check('no financial record created',len(after['items']),len(before['items']))
print('TROVE real-reference financial preview assertions:',len(m.results))
