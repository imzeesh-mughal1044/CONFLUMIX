"""Authenticated read-only contributor isolation checks; never creates needs or payments."""
import importlib.util,pathlib,os,uuid
spec=importlib.util.spec_from_file_location('resources',pathlib.Path(__file__).with_name('haven-resources.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
scopes=['trove','reuse','community','forge_publisher','forge_solver','donor']
for account in [m.credentials,m.other]:
 token=m.login(account)
 for scope in scopes:
  if scope.startswith('forge_'):
   role=scope.removeprefix('forge_')
   role_status=m.request('/api/haven/forge/'+role+'/activity',token=token)[0]
   m.check(scope+' actual role access is explicit',role_status in (200,403),True)
   if role_status==403:
    for family in ['claims','financial','sponsorships','claims/analytics','financial/options']:
     m.check(scope+' unavailable role remains forbidden '+family,m.request('/api/haven/contributions/'+family+'?workspace='+scope,token=token)[0],403)
    continue
  for family in ['claims','financial','sponsorships','claims/analytics','financial/options']:
   status,data=m.request('/api/haven/contributions/'+family+'?workspace='+scope,token=token)
   m.check(scope+' '+family+' authorized read',status,200)
   if family=='claims':
    for row in data['items']:
     m.check(scope+' source ownership',row['sourceOwnerId'],data['actorId'])
     m.check(scope+' physical marketplace',row['sourceMode'],{'trove':'trove','reuse':'reuse','community':'reuse','donor':'haven'}.get(scope,'no_physical'))
   if family=='financial':
    for row in data['items']:
     m.check(scope+' money contributor',row['contributor_user_id'],data['actorId'])
     if row['mechanism']!='direct_money':m.check(scope+' financial policy',row['mechanism'],{'trove':'trove_seller','reuse':'reuse_seller'}.get(scope,scope))
   if scope=='community' and family in ['financial','sponsorships']:m.check('community no commercial mechanisms',len(data['items']),0)
   if family=='financial/options':
    allowed={'trove':'trove_seller','reuse':'reuse_seller','forge_publisher':'forge_publisher','forge_solver':'forge_solver'}.get(scope)
    m.check(scope+' authoritative scoped rates',all(x['mechanism']==allowed for x in data['rates']),True)
  if not scope.startswith('forge_'):
   status,data=m.request('/api/haven/matching?role=seller&workspace='+scope,token=token);m.check(scope+' matching',status,200)
   for item in data['items']:m.check(scope+' opportunity mode',item['mode'],{'trove':'trove','reuse':'reuse','community':'reuse','donor':'no_marketplace'}[scope])
 for family in ['claims','financial','sponsorships','financial/options','claims/analytics']:
  m.check('invalid workspace '+family,m.request('/api/haven/contributions/'+family+'?workspace=invalid',token=token)[0],400)
  m.check('anonymous '+family,m.request('/api/haven/contributions/'+family+'?workspace=trove')[0],401)
 for family in ['claims','financial','sponsorships']:
  m.check('cross-account/nonexistent detail '+family,m.request('/api/haven/contributions/'+family+'/'+str(uuid.uuid4()),token=token)[0],404)
 status,notices=m.request('/api/notifications?mode=haven&pageSize=50',token=token);m.check('HAVEN notifications',status,200)
 for notice in notices['items']:
  if notice['entityType']=='haven_listing_opportunity':m.check('seller matching avoids Studio',notice['href'].startswith(('/dashboard/new-products/haven','/dashboard/reuse/haven','/account/reuse/listings/haven')),True)
 for family in ['claims','financial','sponsorships']:
  status,data=m.request('/api/haven/contributions/'+family+'?workspace=organization',token=token);m.check('recipient scoped '+family,status,200)
  for row in data['items']:
   m.check('recipient role '+family,row['recipientId'] if family=='claims' else row['recipient_user_id'],data['actorId'])
ids=['9960d274-c954-4a43-bb66-84a13ae7378b','65ffed46-0a7c-4a0d-b708-d74b0507f118','d7a62cb0-b53b-4d86-9a21-8978d7135cf6','614976da-ae93-4a35-8faf-bba8110136fd','8c7a4bfb-d3a1-4078-b636-26fcb7714e3d','f0584a30-9cd2-4470-ac26-be820e3d619a']
for need in ids:m.check('existing demo need retained '+need,m.request('/api/haven/needs/'+need)[0],200)
print('Contributor read-only assertions:',len(m.results))
