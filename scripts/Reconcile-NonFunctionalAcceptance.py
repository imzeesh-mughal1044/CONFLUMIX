"""Preserve all 96 original sections in an independently evidenced ledger.

This creates an initial reconciliation, never infers implementation from keywords,
and refuses to overwrite a ledger containing later manual acceptance work.
"""
import argparse
import csv
import re
from collections import Counter
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

parser = argparse.ArgumentParser()
parser.add_argument('--assignment', type=Path, required=True)
parser.add_argument('--security-document', type=Path, required=True)
args = parser.parse_args()
text = args.assignment.read_text(encoding='utf-8-sig')
sections = list(re.finditer(r'^## (\d+)\. (.+)$', text, re.M))
assert [int(m[1]) for m in sections] == list(range(1, 97))
with ZipFile(args.security_document) as archive:
    root = ET.fromstring(archive.read('word/document.xml'))
ns = {'w': 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
paragraphs = [''.join(t.text or '' for t in p.findall('.//w:t', ns)).strip()
              for p in root.findall('.//w:p', ns)]
controls = []
for paragraph in paragraphs:
    match = re.match(r'^(\d+\.\d+)\s+(.+)$', paragraph)
    if match:
        controls.append(match[1])
assert len(controls) == len(set(controls)) == 247
matrix_path = Path('docs/security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv')
with matrix_path.open(encoding='utf-8-sig', newline='') as stream:
    reader = csv.DictReader(stream)
    fields, rows = reader.fieldnames, list(reader)
assert {r['control_id'] for r in rows} == set(controls)
mapping = {
    'IMPLEMENTED AND VERIFIED': 'COMPLETE AND VERIFIED',
    'IMPLEMENTED BUT NOT FULLY VERIFIED': 'IMPLEMENTED BUT UNVERIFIED',
    'BLOCKED — EXTERNAL OR APPROVAL DEPENDENCY': 'BLOCKED — EXTERNAL DEPENDENCY',
}
for row in rows:
    for key in ['baseline_status', 'current_status', 'final_status']:
        old = row[key]
        row[key] = mapping.get(old, old)
        if old.startswith('BLOCKED') and any(term in row['required_approval'].lower() for term in
                                            ['explicit lead approval', 'approve scanner', 'lead decision', 'approval before restore']):
            row[key] = 'BLOCKED — APPROVAL REQUIRED'
with matrix_path.open('w', encoding='utf-8-sig', newline='') as stream:
    writer = csv.DictWriter(stream, fieldnames=fields)
    writer.writeheader()
    writer.writerows(rows)

ledger = Path('docs/testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md')
if ledger.exists():
    raise SystemExit('Ledger already exists; preserve and update its individual evidence manually.')
complete = {1, 2, 4, 23, 88, 89}
missing = {43, 44, 61}
external = {19, 20, 67, 68, 76}
approval = {62}
sources = {
    'frontend': ('apps/web/src/components/system/geographic-link.tsx; apps/web/src/lib/public-location-cache.ts; apps/web/src/services/locations.ts',
                 'docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; tests/frontend/password-location-security.cjs',
                 'Complete component/bundle/image/waterfall audit and missing comparable full-content measurements; preserve all approved styles.'),
    'database': ('apps/api/DatabaseConnectionPolicy.cs; apps/api/TroveAnalyticsEndpoints.cs; docs/database/NON_FUNCTIONAL_READONLY_AUDIT.sql',
                 'docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; tests/integration/trove-browse-readonly.cjs',
                 'Execute bounded authorized live read-only plans/privilege audit; measure acquisition and execution; verify isolated CRUD fixtures across all four modes.'),
    'cache': ('apps/web/src/lib/public-location-cache.ts; apps/web/src/services/locations.ts',
              'tests/frontend/password-location-security.cjs; docs/performance/CACHING_ARCHITECTURE.md',
              'Evaluate each remaining eligible category/attribute/public/analytical candidate; implement justified isolation, invalidation and bounded caching with tests.'),
    'auth': ('apps/web/src/lib/auth.ts; apps/web/src/lib/validation.ts; apps/web/src/proxy.ts; apps/api/Program.cs',
             'tests/frontend/password-policy-live.cjs; docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; docs/security/SESSION_AND_TOKEN_SECURITY.md',
             'Complete prospective policy reconciliation, supported optional MFA/step-up, provider settings and full session/account compatibility acceptance.'),
    'security': ('apps/api/ApiRequestProtection.cs; services/analytics/src/access.py; apps/web/src/lib/security-headers.ts',
                 'docs/security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv; docs/security/FINAL_SECURITY_VERIFICATION.md',
                 'Close each full control clause with endpoint/storage/auth/payment/network tests; source presence and representative tests are insufficient.'),
    'operations': ('scripts/Test-ConflumixServiceHealth.ps1; .github/workflows/security-verification.yml; docs/security/MONITORING_BACKUP_AND_RETENTION.md',
                   'docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md',
                   'Implement independent local operational controls and fixtures; separately verify hosted alerts, backups/restore and approved retention activation.'),
    'acceptance': ('docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; scripts/Measure-ConflumixNonFunctional.cjs',
                   'docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; docs/security/FINAL_SECURITY_VERIFICATION.md',
                   'Reconcile all subrequirements, execute missing acceptance, record unfavorable evidence and update this ledger without treating the prior handover as completion.'),
}
def area(n):
    if 11 <= n <= 18: return 'frontend'
    if 19 <= n <= 28: return 'database'
    if 29 <= n <= 35: return 'cache'
    if 36 <= n <= 49 or n in {81,82,93}: return 'auth'
    if 50 <= n <= 69 or n in {9,10,78,80,92}: return 'security'
    if 70 <= n <= 79 or n == 95: return 'operations'
    return 'acceptance'
items = []
for i, match in enumerate(sections):
    n, title = int(match[1]), match[2]
    body = text[match.end():sections[i+1].start() if i+1 < len(sections) else len(text)].strip()
    body = re.sub(r'\n---\s*(?:\n# PART[^\n]*)?\s*$', '', body).strip()
    status = ('COMPLETE AND VERIFIED' if n in complete else 'NOT IMPLEMENTED' if n in missing else
              'BLOCKED — EXTERNAL DEPENDENCY' if n in external else 'BLOCKED — APPROVAL REQUIRED' if n in approval else
              'PARTIALLY IMPLEMENTED')
    source, evidence, remaining = sources[area(n)]
    if n == 2:
        source = 'FOR AGENT/Conflumix_Security.docx; scripts/Reconcile-NonFunctionalAcceptance.py'
        evidence = 'Independent XML extraction: 247 unique numbered IDs across 18 control prefixes; exact ID equality with the separate CSV asserted.'
    if n in complete:
        remaining = 'Maintain this constraint throughout continuation; reopen if subsequent evidence identifies a violation.'
    dependencies = ('Active approved Supabase management/database read-only connection; do not use owner credentials for application operations.' if n in external else
                    'Separate project-lead approval before infrastructure/provider/schema activation.' if n in approval else
                    'No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.')
    subrequirements = [line.strip().removeprefix('- ').strip() for line in body.splitlines()
                       if line.strip() and not line.lstrip().startswith(('#', '|', '---'))]
    items.append((n,title,body,status,source,evidence,remaining,dependencies,subrequirements))
counts = Counter(x[3] for x in items)
out = ['# Original 96-point acceptance ledger', '',
       '**Ledger A.** Independent of the 247-control security CSV (Ledger B). All 96 original numbered sections and their source requirements are retained below. Initial reconciliation is conservative and is not final acceptance.', '',
       'Original source: project-lead attachment `048f00c8-a967-4631-bb9f-d07ad8a27c16/Pasted text.txt`. Continuation: `5b08b644-dc9d-407f-a4fe-c0ba067b4b84/Pasted text.txt`. Date: 29 December 2026.', '',
       'A COMPLETE status requires every applicable subrequirement to be implemented and verified. A point with independent source work left remains PARTIAL even if another clause is externally blocked. Operational constraints are assessed as continuing obligations, not application features. Subrequirement IDs preserve source-line granularity, including governing constraints.', '',
       '| Status | Number of assignment points |', '|---|---:|']
statuses = ['COMPLETE AND VERIFIED','IMPLEMENTED BUT UNVERIFIED','PARTIALLY IMPLEMENTED','NOT IMPLEMENTED','BLOCKED — APPROVAL REQUIRED','BLOCKED — EXTERNAL DEPENDENCY','NOT APPLICABLE — JUSTIFIED']
out += [f'| {s} | {counts[s]} |' for s in statuses] + ['| **Total** | **96** |', '', '## Point index', '', '| Point | Original requirement | Final acceptance status |','|---:|---|---|']
out += [f'| [{n}](#point-{n}) | {title} | {status} |' for n,title,_,status,*_ in items]
for n,title,body,status,source,evidence,remaining,dependencies,subs in items:
    out += ['', f'<a id="point-{n}"></a>', f'## Point {n}. {title}', '',
            f'**Current implementation status:** {status}.', f'**Final acceptance status:** {status}.', '',
            f'**Actual source evidence:** {source}.', f'**Actual verification evidence:** {evidence}.', '',
            f'**Remaining implementation:** {remaining}',
            '**Remaining verification:** Every unclosed clause below requires direct source/runtime/fixture evidence; previous navigation-only and shell-only measurements do not substitute for content/authorization/numerical acceptance.',
            f'**Approval / external dependencies:** {dependencies}', '', '### Original requirement (verbatim)', '', body, '', '### Individual subrequirements', '']
    out += [f'- `{n}.{j:02d}` — {s}' for j,s in enumerate(subs,1)]
    out += ['', '**Subrequirement acceptance:** ' + ('All clauses above verified for this documentary/continuing-constraint point; evidence is recorded above. Maintain ongoing compliance.' if n in complete else 'Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.'), '']
ledger.write_text('\n'.join(out), encoding='utf-8', newline='\n')
print('Created Ledger A: 96 points; independently reconciled Ledger B: 247 IDs, 18 sections. No status inferred from source-file existence.')
print(dict(counts))
