"""Static route inventory with source entry evidence; dynamic records still require runtime authorization."""
from pathlib import Path
import re
root=Path('apps/web/src')
routes=sorted('/'+str(p.relative_to(root/'app').parent).replace('\\','/') for p in (root/'app').rglob('page.tsx'))
routes=['/' if r=='/.' else r for r in routes]
sources=[(p,p.read_text(encoding='utf-8')) for folder in ['components','services','data','app'] for p in (root/folder).rglob('*') if p.suffix in ['.ts','.tsx']]
lines=['# Shared navigation route coverage — 2026-12-17','','Source inventory of every actual App Router page. Evidence is a source reference, not proof of backend readiness. Dynamic record destinations require an eligible record and server authorization. Compatibility and development-only routes are deliberately excluded from ordinary navigation.','','| Actual route | Page purpose | Required role | Existing/new entry evidence | Missing entry / dependency | Placement | Status |','| --- | --- | --- | --- | --- | --- | --- |']
missing=[]
for route in routes:
 pattern=re.escape(route)
 pattern=re.sub(r'\\\[[^]]+\\\]',r'[^/`"\\s?]+',pattern)
 matches=[]
 for p,text in sources:
  if re.search(pattern+r'(?=[`"\'?/#}]|$)',text):matches.append(str(p.relative_to(root)).replace('\\','/'))
 role='Public'
 if route.startswith('/admin'):role='Administrator (existing guards; not newly granted)'
 elif '/dashboard/new-products' in route or '/dashboard/reuse' in route or '/sell/' in route or '/seller-center' in route:role='Eligible professional seller / owner'
 elif route.startswith(('/account','/dashboard','/tasks/new','/donations/new','/donations/needs/new','/reuse/checkout','/new-products/checkout')):role='Authenticated participant; ownership/eligibility per page'
 # Manually traced variable-based destinations and intentional unavailable routes.
 manual={
  '/account/reuse/orders/[orderId]/handover':'components/reuse/reuse-orders-page.tsx',
  '/account/reuse/orders/[orderId]/returns':'components/reuse/reuse-orders-page.tsx',
  '/account/reuse/orders/[orderId]/review':'components/reuse/reuse-orders-page.tsx',
  '/account/reuse/orders/[orderId]/tracking':'components/reuse/reuse-orders-page.tsx',
  '/dashboard/reuse/orders/[orderId]/handover':'components/reuse/reuse-orders-page.tsx',
  '/dashboard/reuse/orders/[orderId]/returns':'components/reuse/reuse-orders-page.tsx',
  '/dashboard/reuse/orders/[orderId]/tracking':'components/reuse/reuse-orders-page.tsx',
  '/dashboard/reuse/reservations/[reservationId]':'components/reuse/reuse-reservations-page.tsx',
  '/donations/[resourceId]/edit':'components/donations/donation-resource-form.tsx (existing route; management entry pending Faria)',
  '/auth/reset-password':'Supabase recovery callback / lib/auth.ts',
  '/auth/verify-email':'Registration / verification auth flow',
  '/access-denied':'System authorization fallback',
  '/new-products/checkout/result/[orderId]':'Checkout redirect / provider return compatibility',
 }
 if route in manual: matches.append(manual[route])
 purpose=route.rsplit('/',1)[-1].replace('-',' ') or 'Homepage'
 if '[' in purpose:purpose='Record detail'
 special=route.startswith('/admin') or route in ['/reuse/handover/[transactionId]','/reuse/start-selling'] or 'test-data' in route or '/dashboard/dashboard/' in route
 evidence=', '.join('`'+m+'`' for m in matches[:3]) or 'No literal source entry found'
 gap='None detected by static reference scan' if matches else 'Review dynamic/conditional entry; not claimed covered'
 status='Source entry found; runtime coverage sampled' if matches else 'Needs review'
 if special:gap='Intentionally not in primary navigation: administrative unavailable boundary, legacy pathway or development alias';status='Unavailable/compatibility/development only'
 if route=='/donations/[resourceId]/edit': gap='Faria: connect authorized owned-resource management action when HAVEN ownership is persisted';status='Existing prototype; integration dependency'
 placement='Record/card action' if '[' in route else ('Management navigation' if '/dashboard/' in route else 'Global/account/context navigation')
 if not matches and not special:missing.append(route)
 lines.append(f'| `{route}` | {purpose} | {role} | {evidence} | {gap} | {placement} | {status} |')
Path('docs/SHARED_NAVIGATION_ROUTE_MATRIX.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
print('Routes:',len(routes),'without source/manual disposition:',missing)
