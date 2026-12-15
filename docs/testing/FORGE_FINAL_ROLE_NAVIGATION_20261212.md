# FORGE final role-aware navigation correction - 12 December 2026

## Cause and fix

The header and landing page shared one mixed-purpose link policy. It replaced marketplace entry actions with completed-role Studio links, so partially onboarded users also saw Browse Tasks/Post a Task in My Dashboard. Its dual-role landing order also differed from the final approval.

Two explicit policies now consume the same existing backend-derived role state:

- `forgeLandingLinks`: solver/browse action first, publisher/post action second, for all four role combinations.
- `forgeStudioLinks`: completed Publisher Studio first, completed Solver Studio second; no marketplace entry or dashboard leaf-page links.

PublicShell renders My Dashboard only when an authenticated FORGE session has at least one completed role. Desktop/mobile use the same Studio-only list. Unresolved/error states have no dropdown; landing loading/error/retry controls remain. The existing role loader, completion predicate, successful-save invalidation, focus/session revalidation, abort protections and authorization were not changed.

Studio sidebars, routes and all business/analytics components remain untouched. No database, migration, shared notification, academic-document, dependency or Git/GitHub change was made.

## Exact changed files

Implementation:

- `apps/web/src/services/forge-navigation-policy.ts`
- `apps/web/src/components/tasks/forge-landing-actions.tsx`
- `apps/web/src/components/public/public-shell.tsx`

Tests:

- `tests/frontend/forge-role-navigation.cjs`: exact landing sequence plus separate Studio-only expectations.
- `tests/frontend/forge-acceptance-regressions.cjs`: desktop/mobile dropdown visibility, exact ordering and exclusion of all four prohibited destinations across 360 contexts.

Technical documentation:

- `docs/testing/FORGE_FINAL_ROLE_NAVIGATION_20261212.md` (new report)
- `docs/testing/FORGE_FINAL_COMPREHENSIVE_TESTING_CRITERIA.md` (new final acceptance checklist)
- `docs/testing/FORGE_ROLE_NAVIGATION_20261212.md` (updated superseded navigation rules)
- `docs/structure.md`
- `docs/frontend-flow.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/database/BE_TSM_06_08_DELIVERY_REPORT.md`
- `workflow.md`

Targeted pre-change copies/hashes: ignored `tmp/forge-final-navigation-20261212/`. No index/Git inspection was used.

## Results

| Verification | Actual result |
|---|---|
| Role navigation tests | Passed: exact sequences for neither/publisher/solver/both, incomplete fields, loading/error and existing controlled onboarding/session lifecycle tests |
| Shared navbar regressions | Passed: 360 guest/authenticated/context/role/loading/error/drawer cases; exact desktop/mobile Studio link order and prohibited-link absence |
| Existing Studio UI regressions | Passed, including removed horizontal rows, headings, private-file control markup/CSS and direct logo props |
| Frontend typecheck | Passed |
| ESLint on all three implementation files | Passed, no errors/warnings |
| Production build | Passed: 81 static pages generated; existing dynamic routes retained; no source drift between candidate and current frontend |
| Signed-in browser/viewport verification | Not claimed; current browser initialization limitation remains |

Tests use controlled backend profile responses and React markup/effect scheduling; they do not create test accounts, alter hosted onboarding, or constitute real signed-in acceptance. The final comprehensive audit has not been started by this correction; its criteria were updated explicitly for the subsequent audit.

The first build preflight stopped before compilation because only 0.83 GiB was free. A later check found 2.6 GiB free and the existing 2 GiB build margin was met. No files were deleted. The isolated build uses the established single worker, cache-disabled temporary webpack configuration and 1536 MiB Node heap, without modifying application configuration.

## Manual checks / remaining limitations

Use the exact five-state matrix in [final comprehensive testing criteria](FORGE_FINAL_COMPREHENSIVE_TESTING_CRITERIA.md) at [FORGE](http://localhost:3000/tasks). Verify both desktop dropdown and mobile drawer, successful independent onboarding, refresh/logout/login/account switches and Studio sidebar preservation. Guest and authenticated no-role states both have Browse Tasks/Post a Task on the landing, but neither has My Dashboard. Dual-role landing order is Solver then Publisher; dual-role dropdown order is Publisher then Solver.

Actual authenticated desktop/mobile acceptance remains open because the browser tool cannot initialize (`codex/sandbox-state-meta: missing field sandboxPolicy`). No credentials, cookies, forged sessions or authentication bypass were used. No new browser acceptance is inferred from earlier screenshots or current automated tests.


## Final service status

No services were started, stopped or restarted by this correction. Existing developer-owned ports remain web3000 PID1164, API5000 PID7912 and analytics8000 PID8888. Existing API/analytics `/health` responses returned200. No database health/write/migration action was performed. The existing multiple-lockfile workspace-root build warning remains; application configuration was not changed to suppress it.
