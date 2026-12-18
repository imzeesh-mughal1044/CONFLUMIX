"""Existing shared/TROVE/RELAY/FORGE contracts: read-only, no payment or operational writes."""
import importlib.util, pathlib
spec=importlib.util.spec_from_file_location('resource_checks',pathlib.Path(__file__).with_name('haven-resources.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
token=m.login(m.credentials)
for path in ['/api/auth/me','/api/notifications/counts','/api/notifications?mode=forge','/api/trove/cart','/api/reuse/cart','/api/trove/orders','/api/reuse/orders','/api/reuse/offers?role=buying','/api/reuse/reservations','/api/account/reuse/listings','/api/tasks/mine','/api/tasks/proposals','/api/haven/organization/me','/api/haven/my/resources/operations']:
    m.check('read-only '+path,m.request(path,token=token)[0],200)
for path in ['/api/notifications','/api/notifications/counts','/api/haven/my/resources/operations']:
    m.check('anonymous '+path,m.request(path)[0],401)
first=m.request('/api/haven/organization/me',token=token)[1];second=m.request('/api/haven/organization/me',token=token)[1]
m.check('organization unchanged by reads',first.get('organization'),second.get('organization'))
for path in ['/api/haven/organization/needs','/api/haven/matching?role=organization']:
    m.check('organization eligibility '+path,m.request(path,token=token)[0] in ([200,503] if first.get('eligible') else [403,409]),True)
for path in ['/health','/health/db']:
    m.check('API '+path,m.request(path)[0],200)
print('Read-only regression assertions:',len(m.results))
