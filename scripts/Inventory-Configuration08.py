"""Static token-dependency graph: paths/line numbers only; no source or secrets.

Includes direct SDK/token sites and reverse import dependencies. Dynamic/computed
imports and runtime integrations still require the companion manual audit.
"""
import csv
import json
import re
from collections import Counter
from pathlib import Path

root=Path(__file__).resolve().parents[1]
source=root/'apps/web/src'
files={p.resolve():p.read_text(encoding='utf-8-sig') for p in source.rglob('*') if p.suffix in {'.ts','.tsx'}}
patterns={
 'browser_session_sdk':r'getAuthClient\(|getBrowserClient\(|createBrowserClient\(',
 'session_or_jwt':r'getSession\(|access_token|refresh_token',
 'storage_sdk':r'\.storage\s*\.|\.storage\s*\n',
 'auth_events_or_mfa':r'\.auth\.(?:onAuthStateChange|mfa|signOut|signIn|signUp|resetPassword|exchangeCode)',
 'cookie_ownership':r'document\.cookie|sessionCookieOptions|createSupabaseRequestClient|createSupabaseServerClient',
}
imports={}
def resolve(path):
 for candidate in (path,path.with_suffix('.ts'),path.with_suffix('.tsx'),path/'index.ts',path/'index.tsx'):
  if candidate.resolve() in files:return candidate.resolve()
 return None
for path,text in files.items():
 deps=[]
 for match in re.finditer(r'''(?:\bfrom\s*|\bimport\s*\(\s*)["']([^"']+)["']''',text):
  name=match[1]
  target=resolve(source/name[2:]) if name.startswith('@/') else resolve(path.parent/name) if name.startswith('.') else None
  if target:deps.append(target)
 imports[path]=set(deps)
direct={}
for path,text in files.items():
 hits={label:[text.count('\n',0,m.start())+1 for m in re.finditer(pattern,text)] for label,pattern in patterns.items()}
 if any(hits.values()):direct[path]={k:v for k,v in hits.items() if v}
dependent=set(direct)
while True:
 extra={p for p,deps in imports.items() if deps&dependent}
 if extra<=dependent:break
 dependent|=extra
rows=[]
for path in sorted(dependent):
 relative=path.relative_to(root).as_posix()
 server='/lib/bff/' in relative or '/app/api/' in relative or relative.endswith('/route.ts') or relative.endswith('/server.ts') or relative.endswith('/proxy.ts') or relative.endswith('/request.ts')
 rows.append({'file':relative,'dependency':'server_boundary' if server and path in direct else 'direct_sdk_or_token' if path in direct else 'transitive_import',
              'sites':json.dumps(direct.get(path,{}),separators=(',',':')),
              'imports_requiring_auth':';'.join(sorted(p.relative_to(root).as_posix() for p in imports[path]&dependent)),
              'migration_status':'New isolated default-off boundary' if '/lib/bff/' in relative or '/api/bff-pilot/' in relative else 'Existing path preserved; not migrated by Configuration08'})
target=root/'docs/security/evidence/CONFIGURATION_08_TOKEN_DEPENDENCIES.csv'
with target.open('w',encoding='utf-8',newline='') as f:
 writer=csv.DictWriter(f,fieldnames=rows[0]);writer.writeheader();writer.writerows(rows)
summary={'source_files':len(files),'direct_sites_files':len(direct),'transitive_inventory_files':len(rows),'classification':dict(Counter(r['dependency'] for r in rows)),
 'limitation':'Static import/reference graph; not proof every dynamic/runtime path is accepted. Existing browser-token path remains active.'}
(target.parent/'CONFIGURATION_08_TOKEN_DEPENDENCIES.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
print(json.dumps(summary))
