"""Authenticated RELAY read/preview checks. No contribution/order/payment writes."""
import importlib.util, pathlib, uuid, time
spec=importlib.util.spec_from_file_location('resources',pathlib.Path(__file__).with_name('haven-resources.py'))
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
for account in [m.credentials,m.other]:
    token=m.login(account)
    refresh=m.request('/api/haven/matching/refresh','POST',token=token)[0]
    m.check('derived matching refresh or concurrent evaluation',refresh in (200,409),True)
    if refresh==409:time.sleep(5)
    for scope,root in [('reuse','relay'),('community','community')]:
        prefix='/api/haven/'+root
        status,data=m.request(prefix+'/opportunities',token=token)
        m.check(scope+' owned rich opportunities',status,200)
        ids={o['listingId'] for o in data['items']}
        for o in data['items']:
            m.check(scope+' declared condition present',isinstance(o['condition'],str),True)
            m.check(scope+' disclosed defects shape',isinstance(o['defects'],list),True)
            payload=dict(direction='donor_offer',needId=o['needId'],sourceMode='reuse',sourceId=o['listingId'],quantity=1,intendedUse='Read-only acceptance preview',opportunityId=o['id'],fingerprint=o['fingerprint'],ownershipConfirmed=True,conditionConfirmed=True)
            if o['fresh'] and o['available']>=1 and o['unallocated']>=1 and o['eligibility']=='eligible' and o['decision']!='declined':
                status,preview=m.request(prefix+'/contributions/physical/preview','POST',payload,token)
                m.check(scope+' authoritative physical preview',status,200)
                m.check(scope+' immutable declared selling mode',preview['summary']['relayDetails']['sellingMode'],'professional' if scope=='reuse' else 'community')
                m.check(scope+' immutable declared condition',preview['summary']['condition'],o['condition'])
                m.check(scope+' ownership attestation required',m.request(prefix+'/contributions/physical/preview','POST',{**payload,'ownershipConfirmed':False},token)[0],400)
                m.check(scope+' condition confirmation required',m.request(prefix+'/contributions/physical/preview','POST',{**payload,'conditionConfirmed':False},token)[0],400)
                m.check(scope+' excessive quantity rejected',m.request(prefix+'/contributions/physical/preview','POST',{**payload,'quantity':max(o['available'],o['unallocated'])+1},token)[0],409)
                m.check(scope+' stale evidence rejected',m.request(prefix+'/contributions/physical/preview','POST',{**payload,'fingerprint':'0'*64},token)[0],409)
                other_root='community' if scope=='reuse' else 'relay'
                m.check(scope+' cross-selling-mode preview rejected',m.request('/api/haven/'+other_root+'/contributions/physical/preview','POST',payload,token)[0],404)
                break
        for family in ['claims','financial','financial/options','sponsorships']:
            status,rows=m.request(prefix+'/contributions/'+family,token=token)
            m.check(scope+' scoped '+family,status,200)
            if family=='claims':
                for row in rows['items']:m.check(scope+' no foreign marketplace',row['sourceMode'],'reuse')
            if scope=='community' and family in ['financial','sponsorships']:m.check(scope+' no commercial activity',rows['items'],[])
        m.check(scope+' fixed alias cannot change workspace',m.request(prefix+'/contributions/claims?workspace=trove',token=token)[0],400)
        m.check(scope+' no seller-side sponsorship requests',m.request(prefix+'/contributions/sponsorships/preview','POST',dict(needId=str(uuid.uuid4()),sourceMode='reuse',sourceId=str(uuid.uuid4()),quantity=1),token)[0],400)
        m.check(scope+' anonymous blocked',m.request(prefix+'/opportunities')[0],401)
    time.sleep(5)
    status,professional=m.request('/api/haven/relay/opportunities',token=token)
    status,community=m.request('/api/haven/community/opportunities',token=token)
    m.check('professional/community listing sets disjoint',bool({o['listingId'] for o in professional['items']}&{o['listingId'] for o in community['items']}),False)
    status,options=m.request('/api/haven/relay/contributions/financial/options',token=token)
    rate=options['rates'][0];m.check('RELAY centralized minimum',rate['minimum'],0.5);m.check('RELAY recommended',rate['recommended'],1);m.check('RELAY maximum',rate['maximum'],2)
    need='65ffed46-0a7c-4a0d-b708-d74b0507f118'
    status,preview=m.request('/api/haven/relay/contributions/financial/preview','POST',dict(workspace='reuse',needId=need,amount=101.25),token)
    m.check('professional direct-money preview',status,200);m.check('exact independent amount',preview['summary']['amountMinor'],10125)
    m.check('community financial mutation forbidden',m.request('/api/haven/community/contributions/financial/preview','POST',dict(workspace='community',needId=need,amount=101.25),token)[0],400)
    for endpoint in ['/api/haven/relay/sponsored-sales','/api/haven/relay/contributions/claims/analytics','/api/haven/community/contributions/claims/analytics','/api/haven/needs/'+need+'/sponsored-relay']:
        m.check('applied schema '+endpoint,m.request(endpoint,token=token)[0],200)
print('PASS',len(m.results),'RELAY refinement assertions. No operational writes; only existing derived matching refresh.')
