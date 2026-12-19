# TROVE–RELAY–HAVEN contribution merge resolution

Date: 2026-12-19 (Asia/Karachi). Branch: `feature/trove-relay-haven-contribution-refinement`.

## Merge evidence and boundaries

Resolved the contents of all **53** conflicted files. Compared current `0fae743`, incoming `d526d34`, and common ancestor `560ce6a82b56686de24be642b05e7649d7307251`. Incoming main includes the earlier HAVEN work through squash lineage (`840a405`, #37) and shared-account integration (#38); many contribution modules consequently appear as add/add despite sharing an earlier implementation. The current refinement extends that earlier copy. No history rewrite or blanket side selection was performed. Local ancestor/side snapshots and per-file decisions are retained under ignored `.tmp/contribution-merge/` for review.

Only read-only Git inspection was used. The index remains intentionally unmerged: **the lead must stage the reviewed resolutions and complete the merge**. No commit, fetch, merge, checkout, reset, staging, push or deployment was performed. No FORGE–HAVEN development was started; its existing regression tests remain intact.

## Semantic integration

- `Program.cs` retains incoming shared account profile/address/history registrations and maps HAVEN matching, contributions, TROVE and RELAY once each. Existing payment workers, authentication, domain endpoints and service configuration remain.
- Contribution source/history/financial/physical/sponsorship/scope handlers retain current fixed marketplace aliases, server ownership and professional/community predicates, selected opportunity/fingerprint/version checks, declared-condition and ownership attestations, private immutable snapshots, partial atomic allocation and exact release.
- Completed TROVE six-tab and professional/community RELAY components remain behind their existing route adapters. Community remains physical-only. Independent donor activity, recipient Studio, seller sponsored sales and financial return destinations remain separate. Existing consent caps, current eligibility, optional percentage ranges/zero default, trusted returns and precise historical notification targeting are retained.
- Incoming PublicShell, grouped account menus, avatar account binding, direct official logos, shared account services and role-gated workspace links are retained. Existing HAVEN Studio navigation enables completed contributions and claims; it does not falsely mark receipt implemented. Incoming scoped table-overflow correction remains.
- Need pages combine current owner/management and TROVE/RELAY public sponsorship sections with incoming abortable/refreshable/focus-recoverable analytics. Main's request deadlines, caller cancellation and error-versus-zero behavior remain; mutations gain no automatic retry. Current matching-specific chart/management UI is retained, with no global CSS replacement.
- FastAPI keeps incoming account analysis and dashboard `needSummary`, current detailed claim analytics, and exactly one claim-analysis/need-progress route. Removed duplicate need-progress decorators discovered in the incoming/automatic merge. All 24 analytical route method/path pairs are unique.
- Automatically merged shared identity, saved address version/locking, profile photo rules, checkout profile-prefill, private media bucket allowlist, need transport and legacy layout boundaries were reviewed. Shared Safepay/checkout/payment engines retain their established contracts; no new provider workflow was added.
- Both documentation histories and permanent security/UI/Git checkpoints are retained. A stale organization-analytics sentence was corrected to reflect available contribution/allocation management while keeping receipt deferred.

## Resolved files

### Guidance

- `AGENTS.md`

### API

- `apps/api/HavenContributionHistory.cs`
- `apps/api/HavenContributionSource.cs`
- `apps/api/HavenFinancialEndpoints.cs`
- `apps/api/HavenNotificationDestinations.cs`
- `apps/api/HavenPaymentLifecycle.cs`
- `apps/api/HavenPhysicalContributionEndpoints.cs`
- `apps/api/HavenSponsorshipEndpoints.cs`
- `apps/api/HavenWorkspaceScope.cs`
- `apps/api/Program.cs`

### Frontend

- `apps/web/src/app/account/donations/contributions/page.tsx`
- `apps/web/src/app/account/reuse/listings/haven/page.tsx`
- `apps/web/src/app/dashboard/new-products/haven/page.tsx`
- `apps/web/src/app/dashboard/reuse/haven/page.tsx`
- `apps/web/src/app/donations/contribute/page.tsx`
- `apps/web/src/components/donations/haven-claim-analytics.tsx`
- `apps/web/src/components/donations/haven-claims.tsx`
- `apps/web/src/components/donations/haven-contribute.tsx`
- `apps/web/src/components/donations/haven-contribution-activity.tsx`
- `apps/web/src/components/donations/haven-contribution-history.tsx`
- `apps/web/src/components/donations/haven-management.css`
- `apps/web/src/components/donations/haven-resources.tsx`
- `apps/web/src/services/haven-contributions.ts`
- `apps/web/src/services/haven-workspace.ts`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/services/shared-navigation.ts`
- `apps/web/src/services/haven-matching.ts`
- `apps/web/src/services/haven-organization.ts`
- `apps/web/src/components/donations/organization-shell.tsx`
- `apps/web/src/components/donations/organization-studio.tsx`
- `apps/web/src/components/donations/organization-analytics.tsx`
- `apps/web/src/components/donations/haven-needs.tsx`
- `apps/web/src/components/donations/haven-matching.tsx`

### Analytics and tests

- `services/analytics/src/haven_claims.py`
- `services/analytics/tests/test_haven_claims.py`
- `tests/backend/HavenContributionRules.Tests/Program.cs`
- `tests/backend/HavenContributionRuntimeChecks/Program.cs`
- `tests/backend/HavenWorkspaceChecks/Program.cs`
- `tests/frontend/haven-contributor-workspaces.mjs`
- `services/analytics/src/haven.py`
- `services/analytics/src/main.py`

### Project documentation

- `docs/CONFLUMIX_SECURITY.md`
- `docs/DSA_IMPLEMENTATION.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/BE_DON_07_08_VERIFICATION.md`
- `docs/database/CONFLUMIX_PAYMENTS_HANDOVER.md`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/requirements/PRD.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `workflow.md`

## Verification on the reconciled source

| Check | Result |
|---|---|
| API isolated Release build | Passed, zero warnings/errors |
| Frontend typecheck | Passed |
| Frontend lint | Passed: zero errors, same four existing warnings |
| Frontend production build | Passed, 118 static pages |
| Full Python analytics | 175 passed; existing Starlette/httpx and pytest cache warnings |
| Contribution policy | 62 assertions passed |
| Shared payment transport/return | 21 passed; every provider HTTP call intercepted |
| TROVE rollback | Passed consent/cap/private projection, physical partial allocation/release, commercial order/need hold, simulated funding and independent financial guards |
| Professional/community RELAY rollback | Passed partial professional and quantity-one community allocation, ownership/reviewer isolation, duplicate rejection and exact restoration |
| RELAY sponsorship rollback | Passed consent/ref/cap/actor guards, redacted seller history, disclosure invalidation, reservation/order/need hold and simulated funding |
| Shared account rules and restricted-role SQL | 76 passed, including privacy, existing grants, review relationships and exact financial reconciliation |
| Workspace isolation, return policy and source-row locks | 36 passed; no genuine row modified by lock probe |
| Notification/navigation/auth-state | Passed destination/segment/account isolation, stale-response rejection, coalescing, failures, broadcasts and logout |
| Account navigation | 576 controlled role/destination/markup/anchor checks passed |
| Read deadline recovery | 19 groups passed, including stalled sessions/network/body, cancellation, 503 versus zero, mutation timing and recovery |
| FORGE regression | 84 role/lifecycle, 360 shared-navbar render contexts, feedback/sidebar/download checks passed; no new FORGE functionality |
| Controlled shared UI | 13 render states, 13 browser navigation groups, 11 account interaction groups and 60 populated review layouts passed |
| Public marketplaces | 20 live guest route/viewport cases across all four modes passed; no API failures or runtime exceptions, writes intercepted |
| HAVEN analytical browser | Real sign-in plus controlled ready/empty/failure; six matching charts, exact values, accessible tables, quality/funding sections and four widths passed, no operational writes |
| Applied migration preservation | All 84 existing feature migration/review SQL files unchanged after normalizing Git CRLF/LF; approved TROVE/RELAY copies retained, no migration applied |
| Markers/registrations | Project source/docs/tests/migrations contain no conflict markers; required API mappings and analytical method/path pairs unique |
| Git whitespace | `git diff --check` passed; line-ending notices only |

Final authenticated read matrix: **Partial: 45 authenticated assertions passed, plus 5 independent anonymous denials (50 passes).** Both accounts passed TROVE/professional/community opportunity/claim/financial ownership and forced-alias rejection. Account 1 passed both seller histories and all incoming profile/activity/summary/analytics/notifications reads (summary and notifications needed retries). Account 2 passed both seller histories, then its `/api/account/profile` returned 503 on all three bounded attempts. Its remaining four shared reads were not run after that failure. Logs identify Npgsql timeout during connection authentication/`ProfileStore.EnsureAsync`, before profile query execution. This is an outstanding live hosted-transport acceptance blocker; the complete 55-check matrix is **not passed**. No application retry, authorization or failure handling was weakened..

The initial read-only shared SQL attempt hit a connection timeout, then the unchanged suite passed all 76 checks. One shared-account summary HTTP read also returned 503 during a database connection timeout; final read outcome is recorded above. These failures were investigated rather than hidden or interpreted as zero activity. New test projects initially needed package restore; restores succeeded, while NuGet vulnerability-feed lookup remained unavailable (NU1900). No dependency upgrade was introduced.

The FORGE shell harness initially resolved `account-navigation.css` instead of the sibling TSX because of its Node extension order. The only additional test edit explicitly resolves the real `account-navigation.tsx`; all role assertions remain. Runtime browser tests also exercise the real shared menu. No application workaround was introduced for this harness defect.

## Data, payments and acceptance limits

All transactional contribution fixtures were cloned and rolled back. No genuine needs, listings, inventory, consent, orders, payments, refunds, notifications or receipts were intentionally changed by acceptance. No provider card flow or refund was initiated. Simulated database funding and intercepted HTTP contracts do not prove a genuine payment or physical receipt. Authenticated read tests use existing approved accounts privately and never print credentials.

Existing negotiated-reservation-to-sponsorship conversion remains unsupported by the shared commercial contract; normal negotiated checkout is preserved. BE-DON-09 receipt and the separately pending shared-address archive migration remain outside this resolution. Restricted notification metadata checks cannot read hosted migration history (42501); this task preserves migration source and does not reapply or certify hosted history.

Final service state: web `3000` PID `10488`, current merged API `5000` PID `17456`, analytics `8000` PID `20284` (venv launcher `14148`). Web login, API health/database health and analytics health initially returned HTTP 200. The final probe returned 200 for web login/API health/analytics health, while `/health/db` was unavailable during the same hosted connection outage. Current compiled services are left available for lead review. No unrelated service was stopped.

All source/build/controlled and transactional rollback checks pass, but full live authenticated acceptance remains incomplete because of the hosted transport failure above. The resolved contents are ready for lead review; do not describe this as unrestricted end-to-end integration acceptance. Git will continue listing the 53 paths as unmerged until the lead stages them; this is intentional, not remaining conflict text.
