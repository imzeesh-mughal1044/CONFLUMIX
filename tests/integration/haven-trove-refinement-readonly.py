"""Real authenticated reads and previews only. No offers, inventory or payments are persisted."""
import importlib.util,pathlib,uuid
spec=importlib.util.spec_from_file_location('resources',pathlib.Path(__file__).with_name('haven-resources.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
accounts=[m.credentials,m.other]
for account in accounts:
 token=m.login(account)
 status,ops=m.request('/api/haven/trove/opportunities',token=token);m.check('rich owned TROVE matching',status,200);m.check('approved participation schema',ops['participationReady'],True)
 status,claims=m.request('/api/haven/trove/contributions/claims',token=token);m.check('alias forces TROVE list without query',status,200)
 m.check('physical ownership and mode',all(c['sourceMode']=='trove' and c['sourceOwnerId']==claims['actorId'] for c in claims['items']),True)
 for family in ['financial','financial/options','claims/analytics','sponsorships']:
  status,data=m.request('/api/haven/trove/contributions/'+family,token=token);m.check('scoped alias '+family,status,200)
  if family=='financial':m.check('TROVE financial records only',all(c['contributor_user_id']==data['actorId'] and(c['mechanism']=='trove_seller' or c['mechanism']=='direct_money' and c['consent_snapshot'].get('workspace')=='trove') for c in data['items']),True)
  if family=='financial/options':m.check('TROVE policy only',[(r['mechanism'],r['minimum'],r['recommended'],r['maximum']) for r in data['rates']],[('trove_seller',1,2,3)])
  m.check('alias query cannot select RELAY '+family,m.request('/api/haven/trove/contributions/'+family+'?workspace=reuse',token=token)[0],400)
 status,sales=m.request('/api/haven/trove/sponsored-sales',token=token);m.check('seller-owned sponsored sales',status,200)
 status,relay=m.request('/api/haven/matching?role=seller&workspace=reuse',token=token);m.check('RELAY matching remains readable',status,200)
 for foreign in relay['items'][:1]:
  m.check('actual RELAY opportunity cannot mutate through TROVE decision',m.request('/api/haven/matching/'+foreign['id']+'/decision?workspace=trove','POST',{'decision':'interested','fingerprint':foreign['fingerprint']},token)[0],404)
  m.check('actual RELAY opportunity cannot enable TROVE sponsorship',m.request('/api/haven/trove/opportunities/'+foreign['id']+'/sponsorship','POST',{'enabled':True,'quantity':1,'fingerprint':foreign['fingerprint'],'consent':True},token)[0],404)
 for o in ops['items']:
  for field in ['listingId','needId','fingerprint','organization','needTitle','description','intendedUse','requested','unallocated','attributes','available','reserved','price','matching','shippingConfigured']:
   m.check('opportunity contract '+field,field in o,True)
  m.check('public sponsored products readable',m.request('/api/haven/needs/'+o['needId']+'/sponsored-products')[0],200)
  if not o['fresh'] or o['eligibility']!='eligible' or o['decision']=='declined':continue
  maximum=min(o['available'],o['unallocated'])
  if maximum<1 or o['variants']:continue
  body=dict(direction='donor_offer',needId=o['needId'],sourceMode='trove',sourceId=o['listingId'],quantity=1,intendedUse='Read-only TROVE preview validation',opportunityId=o['id'],fingerprint=o['fingerprint'])
  for quantity in sorted(set([1,maximum])):
   status,preview=m.request('/api/haven/trove/contributions/physical/preview','POST',{**body,'quantity':quantity},token);m.check('authoritative partial/full preview',status,200);m.check('preview explicit quantity',preview['summary']['quantity'],quantity)
  for quantity in [0,-1,maximum+1,1.5]:
   m.check('invalid physical quantity rejected',m.request('/api/haven/trove/contributions/physical/preview','POST',{**body,'quantity':quantity},token)[0],409)
  m.check('stale fingerprint rejected',m.request('/api/haven/trove/contributions/physical/preview','POST',{**body,'fingerprint':'0'*64},token)[0],409)
  m.check('RELAY source through TROVE rejected',m.request('/api/haven/trove/contributions/physical/preview','POST',{**body,'sourceMode':'reuse'},token)[0],400)
  m.check('missing opportunity rejected',m.request('/api/haven/trove/contributions/physical/preview','POST',{**body,'opportunityId':None},token)[0],400)
  m.check('financial workspace tampering rejected',m.request('/api/haven/trove/contributions/financial/preview','POST',{'workspace':'reuse','needId':o['needId'],'mechanism':'direct_money','amount':100},token)[0],400)
  status,preview=m.request('/api/haven/trove/contributions/financial/preview','POST',{'workspace':'trove','needId':o['needId'],'mechanism':'direct_money','amount':101.25},token);m.check('matching TROVE direct monetary preview',status,200);m.check('exact direct amount snapshot',preview['summary']['amountMinor'],10125)
  break
 for family in ['claims','financial','sponsorships']:
  identifier=str(uuid.uuid4());m.check('unknown/cross-account detail denied '+family,m.request('/api/haven/trove/contributions/'+family+'/'+identifier,token=token)[0],404)
  action='withdraw' if family=='claims' else 'cancel-intent' if family=='financial' else 'cancel'
  m.check('unknown/cross-account mutation denied '+family,m.request('/api/haven/trove/contributions/'+family+'/'+identifier+'/'+action,'POST',{'version':1} if family!='financial' else None,token)[0],404)
m.check('seller cannot create third-party sponsor activity through TROVE alias',m.request('/api/haven/trove/contributions/sponsorships/preview','POST',{'needId':str(uuid.uuid4()),'sourceMode':'trove','sourceId':str(uuid.uuid4()),'quantity':1},m.login(m.credentials))[0],400)
for path in ['/opportunities','/sponsored-sales','/contributions/claims']:
 m.check('anonymous TROVE denied',m.request('/api/haven/trove'+path)[0],401)
print('TROVE refinement read-only assertions:',len(m.results))
