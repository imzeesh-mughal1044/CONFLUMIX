# Shared discovery/lifecycle and HAVEN content reconciliation

## Scope and result

Reconciled all 36 conflicted working-tree files on `feature/shared-discovery-lifecycle` against the existing `origin/main` merge stages. Read both complete index-stage versions and retained their diffs under ignored `tmp/merge-content-review`. No fetch, merge command, index update, staging, commit, push or database operation was performed. Git intentionally continues to report the 36 index entries as unmerged until the project lead stages the reviewed resolutions.

The latest incoming Organization Studio shell, expanded navigation, mobile behavior and workspace styling remain intact. `organization-shell.tsx` is byte-identical to its incoming staged version. No marketplace sidebar was recreated. Historical implementation evidence from both branches is retained in the documentation; dated pending/unapplied statements are historical, superseded by the later applied-migration evidence.

## Reconciliation decisions

- Account API: retain persisted exchanges, lifecycle activity, reusable SQL and restricted handover read functions rather than restoring direct legacy-table reads. Retain shared-account chart, photo, address confirmation, pagination, scoped CSS and readable clickable event-card fixes.
- HAVEN: retain incoming management layouts, contributor embedding, contribution actions, public impact and configurable chart timezone. Keep initial category selection, refined category tiles, abort/retry/detail handling, receipt provenance and scoped analytical styling. Public Insights retains persisted discovery analysis and adds incoming recorded impact and authorized analytics destinations.
- API startup: combine new TROVE/RELAY HAVEN registrations with shared discovery/lifecycle registrations. Integration review also found missing FORGE HAVEN and fulfillment registrations; restore them so incoming workspace destinations have their existing handlers.
- Python: preserve public mode Insights and HAVEN FORGE analytics together; import the existing impact calculation and remove the duplicate need-progress route. Tests verify application import and route uniqueness.
- Need progress retains authorized physical receipt evidence and the `physical_receipts` contract. It does not reintroduce a legacy-table fallback that can fail restricted runtime permissions or mislabel receipts as completed handovers.
- Lifecycle mutations explicitly default to disabled in `appsettings.json`; existing server guards remain. No applied or prepared migration content changed (all migration files compared to index, ignoring checkout line endings). Revised applied lifecycle SHA256 remains `38a7e05f9318b42bd7124854fcad357922dc914cc4d78692edfac9e9c306b408`.

## Resolved files

API:

- `apps/api/AccountHistoryEndpoints.cs`
- `apps/api/AccountReadModels.cs`
- `apps/api/HavenNeedEndpoints.cs`
- `apps/api/Program.cs`

Frontend:

- `apps/web/src/components/account/account-analytics.tsx`
- `apps/web/src/components/account/account-history-page.tsx`
- `apps/web/src/components/account/exchange-activity-page.tsx`
- `apps/web/src/components/account/exchange-activity.css`
- `apps/web/src/components/account/profile-page.tsx`
- `apps/web/src/components/account/saved-addresses.tsx`
- `apps/web/src/components/account/shared-account-layout.css`
- `apps/web/src/components/donations/donation-landing.tsx`
- `apps/web/src/components/donations/haven-matching.tsx`
- `apps/web/src/components/donations/haven-needs.tsx`
- `apps/web/src/components/donations/organization-analytics.tsx`
- `apps/web/src/components/insights/donation-insights-page.tsx`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/services/haven-matching.ts`

Analytics and tests:

- `services/analytics/src/haven_needs.py`
- `services/analytics/src/main.py`
- `tests/backend/SharedAccount.Tests/Program.cs`
- `tests/frontend/account-navigation-browser.cjs`
- `tests/frontend/haven-chart-layout.cjs`
- `tests/frontend/marketplace-integration-smoke.cjs`
- `tests/frontend/shared-account-layout.cjs`

Documentation:

- `docs/CONFLUMIX_SECURITY.md`
- `docs/DEVELOPMENT.md`
- `docs/DSA_IMPLEMENTATION.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/SHARED_ACCOUNT_VERIFICATION.md`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `workflow.md`

Additional focused configuration edit: `apps/api/appsettings.json` explicitly sets `SharedLifecycle:EnableTransitions=false`.

## Verification

- API build: PASS, zero warnings/errors.
- Shared-account checks: 44 PASS; no authenticated writes executed.
- Analytics tests: 203 PASS, two dependency deprecation warnings.
- Merged FastAPI import, required analytics paths and unique route registration: PASS.
- Restricted-role HAVEN workspace routes, predicates, filters and read-only PostgreSQL checks: 36 PASS. Initial sandbox socket denial resolved through approved execution permission; no database mutation.
- Generic HAVEN SVG chart geometry and loading/error/empty frames: PASS.
- Matching analytics error/detail/retry recovery and populated layouts: five widths PASS (1920, 1440, 1024, 768, 390).
- Shared-account populated layout harness: 50 captures PASS, including confirmation/actions/pagination/event sizing. These are controlled fixtures, not authenticated acceptance.
- Frontend typecheck: PASS after archiving obsolete generated `.next/dev/types` under ignored `tmp/merge-content-review/stale-dev-types`. Initial failure was stale development versus production route declarations; no application route or TypeScript rule was removed.
- Conflict marker scan: zero remaining markers in the 36 files. `git diff --check`: PASS.

- Production build: PASS, exit 0, 119 prerendered pages. Existing multiple-lockfile workspace-root warning remains.
- Navbar commerce presentation/interaction: 81 checks PASS with controlled services.
- Shared payment transport/return contracts: 21 PASS; all provider HTTP intercepted, no payment or database write. Missing local test assets first required restore; sandbox network denial was resolved through approved execution permission.
- Final existing services: web 3000 PID8292, API 5000 PID16712 and analytics 8000 PID16388 remain listening; web root, API database health and analytics health each returned HTTP 200. An earlier web probe timed out during concurrent build work; final independent probes passed. These existing processes were not restarted and their health is not evidence that they serve the merged backend build.
- No migrations were applied or edited. All migration content matches the index after ignoring CRLF checkout conversion.

## Remaining boundaries

Authenticated lifecycle mutation/cross-account HTTP/UI acceptance is still pending; lifecycle writes remain disabled. This merge does not establish that acceptance. No merged authenticated HAVEN visual acceptance is claimed; genuine-account acceptance should use the approved latest workspace after lead review/restart. Existing services are preserved rather than restarted into an unstaged merge.

Content resolution is complete; merge/index completion belongs to the project lead. Full BE-SHR-05 sign-off remains NOT READY until the outstanding authenticated lifecycle gate passes.

Final additional preservation checks: 13 controlled role-aware navigation cases PASS; 20 category matrices PASS across all 232 taxonomy IDs, including real icons, zero/unavailable/custom states, focus, long names and overflow checks. Final git diff --check PASS.
