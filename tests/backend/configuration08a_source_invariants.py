"""Read-only Git/source comparison against the pre-08 baseline; never stages changes."""
import json
import re
import subprocess
from pathlib import Path

checks=[]
def before(path):
    return subprocess.check_output(['git','show','410c2ec:'+path]).decode('utf-8-sig').replace('\r\n','\n')
def after(path):
    return Path(path).read_text(encoding='utf-8-sig')
def unchanged(label,path,pattern):
    checks.append({'name':label+' unchanged','passed':re.search(pattern,before(path)).group()==re.search(pattern,after(path)).group()})

unchanged('opportunity upsert SQL','apps/api/HavenMatchingService.cs',r'INSERT INTO app\.haven_listing_opportunity[\s\S]+?RETURNING id,decision')
unchanged('native upsert SQL','apps/api/HavenNativeMatching.cs',r'INSERT INTO app\.donation_match[\s\S]+?RETURNING id')
for path in ('apps/api/HavenMatchingRules.cs','apps/api/HavenMatchingSource.cs','apps/api/GeographicMatching.cs','apps/api/HavenRequirementValidation.cs'):
    checks.append({'name':path+' unchanged','passed':before(path)==after(path)})
for name,pattern in (
    ('base fingerprint',r'var fingerprint=Convert[\s\S]+?var baseFingerprint=fingerprint;'),
    ('decline preservation',r'// Enrich legacy evidence[\s\S]+?\n     }'),
    ('deactivation and transaction stamp',r'await using\(var stale=[\s\S]+?return true;'),
):
    unchanged(name,'apps/api/HavenMatchingService.cs',pattern)
checks.append({'name':'120-second SQL gate unchanged','passed':"completed_at>now()-interval '2 minutes'" in after('apps/api/HavenMatchingFreshness.cs')})
Path('docs/security/evidence/CONFIGURATION_08A_SOURCE_INVARIANTS.json').write_text(json.dumps(checks,indent=2),encoding='utf-8')
print(json.dumps({'checks':len(checks),'passed':sum(c['passed'] for c in checks)}))
assert all(c['passed'] for c in checks)
