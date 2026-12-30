# Security hardening branch merge resolution

30 December2026. Active branch `feature/security-and-nonfunctional-hardening`; the lead initiated the merge of origin/main. Resolution uses source-file edits only. The Git index remains unmerged until the lead stages the resolved files. No merge abort, stage, commit, fetch, push, checkout, reset, branch operation, deployment or database mutation was performed.

## A/B. Complete conflict inventory

**26 conflicted files**, including7add/add files with no stage1 ancestor. Exact stage1/2/3 hashes/presence/line counts are retained in [the inventory](evidence/SECURITY_HARDENING_MERGE_INVENTORY.json). Common ancestor/current/incoming versions were inspected using read-only Git operations. The requested publisher path is actually `TaskPublisherEndpoints.cs`, with this exact spelling.

- `AGENTS.md`
- `apps/api/ForgeIntelligenceEndpoints.cs`
- `apps/api/HavenIntelligenceEndpoints.cs`
- `apps/api/TaskPublisherEndpoints.cs`
- `apps/web/src/components/donations/contributor-workspace.tsx`
- `apps/web/src/components/donations/haven-intelligence.tsx`
- `apps/web/src/components/donations/organization-shell.tsx`
- `apps/web/src/components/donations/organization-studio.tsx`
- `apps/web/src/components/tasks/forge-intelligence-page.tsx`
- `apps/web/src/components/tasks/forge-workspace.tsx`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/DEVELOPMENT.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/data-science/MARKETPLACE_INTELLIGENCE_INTEGRATION_CONTRACTS.md`
- `docs/data-science/STATISTICAL_METHODOLOGY.md`
- `docs/database/INDEXING_AND_PERFORMANCE.md`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/requirements/PRD.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `tests/backend/forge_intelligence_readonly.py`
- `tests/backend/forge_shared_regression.py`
- `tests/backend/haven_intelligence_readonly.py`
- `workflow.md`

## C/D. Semantic reconciliation and preserved behavior

- FORGE/HAVEN intelligence and publisher endpoints retain incoming main's complete SQL, filters, source grains, DTO/JSON contracts, participant/ownership boundaries, natural-grain de-duplication, bounds/backpressure and release-before-Python sequencing. A normalized comparison proves all3 endpoint files equal incoming stage3 after replacing only the added observed-connection wrapper name with its original OpenConnectionAsync name. The wrapper retains normal disposal/cancellation and adds redacted pool/acquisition/lease telemetry; it does not change SQL or privileges.
- HAVEN contributor/organization and FORGE workspaces retain incoming analytical routes, query-section selection, marketplace workflows and previous reports alongside typed semantic icons, real workspace identity, keyboard focus/drawer containment, inert background and original white/teal navigation. No palette/layout redesign or shared stylesheet edit.
- HAVEN and FORGE analytical panels retain the incoming chart/method/source contracts and persisted useAnalyticalTheme behavior. Organization Studio keeps dynamic chart imports and disclosure-only legacy analytics. Restoring incoming eager imports too would introduce duplicate identifiers and undo load deferral; dynamic definitions provide the same reports.
- Test harnesses retain incoming read-only marketplace checks but load professional credentials through the established DPAPI adapter rather than obsolete plaintext JSON fields. Existing community/HAVEN protected stores remain unchanged.
- Documentation retains valid branch additions and current security/configuration evidence. workflow.md conflicts are predominantly readable Unicode versus incoming mojibake plus relocated duplicate history. A normalized paragraph comparison proves every substantive incoming workflow paragraph remains; relocation was reconciled without duplicating entire historical sections. Stale raw standalone API/Python startup instructions remain superseded by the established protected launchers.
- Automatically merged analytics main.py registered the same shared engagement POST route/function/import twice. Removed the identical duplicate, retained one implementation and added an actual registered-method uniqueness regression. All other analytical registrations remain.
- The historical shared live fixture assumed11public tasks,5publisher tasks and1personal proposal/assignment. The independent current persisted public analytical population is36. The test now requires an explicit independently verified --expected-public-cohort argument, reconciles publisher/proposal counts with authorized operational APIs, and reconciles payment-state totals while retaining the unconfirmed-Sandbox distinction. Initial failed fixture evidence remains ignored/local; no genuine record was changed to fit a test.

No unresolved semantic incompatibility was found in the resolved application source; the final operational matching503 qualification below remains. Duplicate routing and obsolete credential/count assumptions were integration issues, not reasons to remove either branch's domain/security work.

Preserved unchanged: TROVE commercial intelligence; RELAY community/professional separation; FORGE/HAVEN Python statistical formulas; JWT/ownership enforcement; prospective8Unicode-code-point/72UTF8-byte password policy; optional MFA/recent-auth checks; production nonce CSP; scoped caches/coalescing/private media; external DPAPI credentials; VerifyFull/session5432/pool4; disabled lifecycle writes; existing Configuration01–06 records/limitations. Real hosted MFA/Google/password-recovery, separate pooler/backend TLS observation and operational backup restore limitations remain unaccepted.

## E/F. Verification

Results are reconciled in [sanitized verification evidence](evidence/SECURITY_HARDENING_MERGE_VERIFICATION.json). Raw browser/runtime evidence and screenshots remain under ignored .tmp, with no cookies/storage-state/session export. Historical visual baselines were retained; the workspace harness accepts a separate evidence destination to avoid overwriting them.

- API .NET10build: PASS,0warnings/0errors. Initial isolated build without assets failed NETSDK1004; sandbox restore could not access pinned packages; authorized user-cache/network retry succeeded. No package/version/lockfile change.
- TypeScript check: PASS. Frontend lint: PASS with5existing warnings in reviews-page, resource-preview, product-browser, reuse-browser and listing-management. Production Next16.5.3webpack build: PASS in separate verification distDir; no active .next cache overwrite. Existing multiple-lockfile warning retained.
- Python analytics:416PASS, including four-mode computations, methodological fixtures, request/key/cache isolation and route uniqueness. Existing Starlette/httpx deprecation and sandbox pytest-cache write warning retained; neither affected assertions. No dependency upgrade.
- Backend harnesses: FORGE intelligence28assertions; publisher/proposal/price lifecycle and eligibility assertions; actual JWT14; request protection39; shared intelligence39; RELAY19; HAVEN resource11: PASS, isolated only.
- Frontend isolated checks: account security19, password/reference/header36, identity9, private metadata11, signed-media8 and FORGE Studio markup/CSS checks: PASS. No hosted password/factor writes.
- Normal SDK sign-in/verified identity/refresh/local logout for3approved accounts: PASS;1invalid-credential attempt rejected. No tokens/cookies exported. HAVEN genuine browser identity and organization workspace acceptance passed.
- Live API: HAVEN50; FORGE48; shared TROVE/RELAY/FORGE27read-only assertions PASS, including aggregate privacy, private no-store, foreign-owner denial, original reports and explicit bounded-reader backpressure. The initial obsolete-cohort fixture failure is retained, not counted as a passing run.
- Genuine HAVEN Organization Studio and FORGE Publisher Studio sidebars:20viewport/color observations total,1920/1440/1024/768/390in both OS preferences; semantic distinct icons, white/teal tokens, focus visibility/containment, Escape/menu, image load and no horizontal overflow: PASS;0runtime errors.
- Actual isolated production browser:16checks PASS across login/registration/recovery request pages, strict nonce script-src without unsafe-inline/eval, fresh nonces, nosniff, correct inline nonce hydration and0CSP/runtime violations. This does not claim genuine provider recovery completion.
- Existing synthetic backup/recovery:11PASS. This remains SQLite-only and is not actual DB/Auth/Storage restoration.

Final analytical-page checks, source-marker/security scans and service health are recorded in the verification JSON and final addendum below.

## G/H. Security, database and services

Bounded source-pattern scan initially1640text files:0findings. Completed production browser/static exact-known-value scan323files/6configured private candidates:0findings; no values printed. These bounded guards do not certify all history/logs/unknown secret formats. All appropriate exclusion rules remain; backups, DPAPI files, browser artifacts and local raw evidence stay outside tracked deployment files. No actual backup was created.

Read-only hosted postflight:83migration entries, latest20261224172243;420app/ref indexes including both idx_promotion_store_enabled and ix_promotion_store_schedule;7Auth users,8app users and203Storage metadata entries retained. All83local migration SQL hashes match Configuration06 evidence. The five hosted/local timestamp discrepancies are preserved without repair. No DDL, history repair, role expansion, SSL enforcement or account/payment/marketplace mutation was executed.

Owned normal services were restarted after source compilation using the existing protected npm launcher. Latest ownership manifest remains external under configuration-04-05/continuation-service-owner.json; current port/health evidence is summarized in the verification JSON. A separate owned loopback3100production listener was used only for CSP acceptance and stopped afterwards. Pool4/min0/idle30/pruning5/reset-on-close/session5432 and UserSecrets VerifyFull/root CA remain configured. No global BFF/MFA/provider change. Existing warnings and operational limitations are preserved.

## Compliance preservation

Both complete original requirement bodies were reverified against the user's96-point attachment and original247-control Word document across18sections. Totals unchanged: **23complete /71partial /2blocked**; **5verified /2implemented-unverified /174partial /35blocked /31N/A**. No whole-control upgrade follows from this merge. Configuration06 entitlement/export/encryption/isolated restore/off-machine custody gates remain open; no Configuration07 work started.

## I. Exact remaining manual Git commands — project lead only

Review this report and working-tree changes first. The following are instructions for the lead; the agent has not executed them. Use explicit paths rather than git add . so unrelated/private artifacts cannot be staged accidentally:

```powershell
$resolvedMergeFiles = @(
    'AGENTS.md',
    'apps/api/ForgeIntelligenceEndpoints.cs',
    'apps/api/HavenIntelligenceEndpoints.cs',
    'apps/api/TaskPublisherEndpoints.cs',
    'apps/web/src/components/donations/contributor-workspace.tsx',
    'apps/web/src/components/donations/haven-intelligence.tsx',
    'apps/web/src/components/donations/organization-shell.tsx',
    'apps/web/src/components/donations/organization-studio.tsx',
    'apps/web/src/components/tasks/forge-intelligence-page.tsx',
    'apps/web/src/components/tasks/forge-workspace.tsx',
    'docs/CONFLUMIX_SECURITY.md',
    'docs/DEVELOPMENT.md',
    'docs/backend-flow.md',
    'docs/data-science/IMPLEMENTATION_CHECKLIST.md',
    'docs/data-science/MARKETPLACE_INTELLIGENCE_INTEGRATION_CONTRACTS.md',
    'docs/data-science/STATISTICAL_METHODOLOGY.md',
    'docs/database/INDEXING_AND_PERFORMANCE.md',
    'docs/dsa/IMPLEMENTATION_CHECKLIST.md',
    'docs/frontend-flow.md',
    'docs/requirements/PRD.md',
    'docs/security/SECURITY_IMPLEMENTATION_TRACKER.md',
    'docs/structure.md',
    'tests/backend/forge_intelligence_readonly.py',
    'tests/backend/forge_shared_regression.py',
    'tests/backend/haven_intelligence_readonly.py',
    'workflow.md',
    'services/analytics/src/main.py',
    'services/analytics/tests/test_endpoint_access_inventory.py',
    'tests/frontend/workspace-sidebar.cjs',
    'tests/frontend/security-merge-acceptance.cjs',
    'docs/testing/SECURITY_HARDENING_MERGE_RESOLUTION.md',
    'docs/testing/evidence/SECURITY_HARDENING_MERGE_INVENTORY.json',
    'docs/testing/evidence/SECURITY_HARDENING_MERGE_VERIFICATION.json'
)
git add -- $resolvedMergeFiles
git diff --name-only --diff-filter=U
# Expected: no remaining unmerged paths after the preceding manual staging.
git diff --cached --check
git diff --cached
git status --short
# After reviewing the staged merge, complete the already active merge:
git commit
git push origin feature/security-and-nonfunctional-hardening
```

Before staging, Git still lists26UU/AApaths because editing alone cannot clear index stages. This is expected and must not be confused with remaining conflict markers. Do not initiate another merge, repair migrations or abort the current merge.

## J. Integration readiness

Application conflict resolution and independently executable validation are complete subject to the final evidence addendum. Ready for project-lead review/manual staging once the recorded final checks pass; not a declaration of production security/compliance or genuine MFA/recovery/backup acceptance. Genuine payments/destructive tests were not run.


## Final verification addendum

All4isolated analytical browser cases passed7checks each (**28total**): actual owner/participant responses, persistent dark analytical appearance after reload, restored light appearance,1440x1000/768x1024/375x812/844x390layouts under reduced motion,0runtime errors and0business writes. The earlier failed combined runs remain recorded locally and are not described as passing. HAVEN/FORGE analytical labels remain intentionally distinct; only the test selector was corrected.

Final source/exclusion scan:1676readable files, **0conflict markers**,0sensitive candidate filenames among Git-listed files; ignored local evidence, BACKUPS, secrets and frontend.local environment exclusion checks pass. Exact known-value resolved-source check:31files/10private candidates/**0findings**. Production static scan:323files/6private candidates/**0findings**. These are bounded scans, not a guarantee for all possible secret formats/history. `git diff --check` passes (CRLF normalization notices only), and all original96/247bodies still match. Next's generated next-env.d.ts verification-dist imports were restored to the original development imports, leaving no diff for that generated file.

Final service observation16:53:35UTC: web3000HTTP200/8811ms (PID18020), API5000health200/139ms and DBhealth200/229ms (PID20452), analytics8000health200/2153ms (PID22668). This is point-in-time health, not a performance certification; latency tails remain. Temporary production3100listener and its stopped batch launcher were removed; normal services remain running. No additional temporary service remains.

Visual inspection compared the retained historical1440px HAVEN sidebar baseline with the resolved1440px capture and inspected the375px analytical screen. Navigation identity/icons/white-teal palette and responsive analytical controls are preserved. The baseline had loading placeholders and the resolved sidebar capture included matching-unavailable feedback, so sidebar evidence alone is not treated as complete operational overview acceptance.

**Final verdict:**26working-tree conflicts resolved,0markers, required builds and scoped regressions passed. Ready for lead review and the explicit manual staging/commit/push commands above. The index still contains26unmerged paths by design; the agent performed no Git write. Existing production/Auth/backup/TLS-hop limitations remain separate; no Configuration07 work.


### Genuine operational limitation found by final owner read

A separate real HAVEN organization-owner check returned **needs200/private-no-store** and **matching503/private-no-store**. Bounded read-only MCP confirms the matching schema exists, but the existing freshness predicate is false: the observed evaluation age was **224seconds**, above the unchanged **120second** policy. The matching endpoint/service in HEAD and incoming main are identical after normalizing only the observed-connection wrapper name. Thus this is an existing operational freshness condition, not an unresolved textual merge conflict; worker timing/root performance remains unproven.

No Reevaluate/refresh endpoint, synthetic timestamp update, matching write, policy weakening, privilege change or migration was invoked to conceal this failure. Normal background worker behavior was preserved. A successful health endpoint or intelligence report does not certify fresh matching. **Source merge is ready for lead review/manual staging; full marketplace operational sign-off is NOT READY while this matching503 persists.** This qualification supersedes any broader readiness wording above. It does not change the unchanged96/247acceptance totals or authorize Configuration07.
