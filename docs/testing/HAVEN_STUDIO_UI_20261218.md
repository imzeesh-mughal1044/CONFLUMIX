# HAVEN Organization Studio UI standardization — 2026-12-18

## Scope and ownership

Lead-approved presentation/navigation work before further HAVEN backend groups. Zeeshan now owns HAVEN; Faria owns shared platform backend groups. No remaining business group, verification-policy change, payment/refund, migration or Git mutation was performed.

## Reused implementation

- Existing `seller-workspace`, `seller-sidebar`, identity/menu/active-state/backdrop/toggle and content geometry used by TROVE/RELAY and FORGE. Desktop sidebar is 288px; at 1100px and below HAVEN uses the existing drawer geometry.
- Shared `Icon`, `PublicShell`, `EmptyState`, `ErrorState`, `PageLoadingState`, buttons and design tokens.
- Existing organization profile/document form and authenticated service; successful save now emits an in-memory invalidation event.
- Existing need authoring/list/detail, matching services and organization/need analytical charts. No analytical API or metric contract changed.

## Final sidebar and routes

| Group | Entry | Actual destination |
|---|---|---|
| Workspace | Overview | `/dashboard/donations` |
| Workspace | Organization Profile | `/dashboard/donations/profile` (registration alias `/donations/organization/register`) |
| Resource needs | Publish Need | `/donations/needs/new` |
| Resource needs | Manage Needs | `/dashboard/donations/needs` (detail/edit children retain this active item) |
| Resource needs | Matched Listings | `/dashboard/donations/matching` |
| Contributions and delivery | Contributions | No link; Not yet available |
| Contributions and delivery | Claims and Allocation | No link; Not yet available |
| Contributions and delivery | Handover and Delivery | No link; Not yet available |
| Insights | Analytics | `/dashboard/donations/analytics` |
| Insights | History | `/dashboard/donations/history` |
| Return | Back to HAVEN | `/donations` |

Analytics and History are presentation adapters over existing authorized data. History currently covers retained closed/cancelled/fulfilled/rejected needs and links to each existing need's event history; it does not invent contribution or handover history. Legacy prototype claim/handover/bulk/import routes remain in source, but are not promoted as implemented Studio operations.

## Backend-driven entry and authorization boundary

`PublicShell` owns one session-scoped HAVEN navigation snapshot, shared through `HavenNavigationContext`. It reads existing `GET /api/haven/organization/me`; no localStorage eligibility, new role, schema field or authorization endpoint exists.

- Guest: Explore Needs plus Register Organization through login with the registration return path.
- Signed in, no organization: Register Organization.
- Incomplete profile: Complete Organization Profile.
- API `eligible: true`: Organization Studio, linking directly to the workspace. The contextual header says My Dashboard.
- Completed but currently ineligible/suspended/rejected: Review Organization Access. A completed timestamp never overrides backend eligibility.
- Loading/failure: explicit checking/retry action, never guessed registration/zero activity.

Successful profile saves and window focus refresh the snapshot. Request aborts, session-object identity and account-keyed workspace content prevent old responses or private component state being reused after account changes. Guest direct Studio routes lead to login. Existing server identity, ownership, membership, suspension and lifecycle checks remain the authorization boundary, including owner need/document endpoints and seller matching participation.

## Overview and analytics

Overview displays the real organization name/authenticity separately, active/saved needs from the existing authorized need list and eligible current matching opportunity records. Each need/listing pair is an opportunity, not deduplicated donated stock or a contribution. Need/matching service failures show Unavailable rather than zero. Existing matching semantics, publication links, private documents and history remain.

The existing four organization charts and six need-summary charts are available on Analytics; matching analysis stays on Matched Listings. No predictive analytics, financial impact or unimplemented contribution/delivery statistics were added.

## Shared-platform coordination

Necessary shared changes are limited to:

1. `components/public/public-shell.tsx`: provide session-backed HAVEN navigation state; render the HAVEN contextual My Dashboard action, account entry and mobile entry.
2. `services/shared-navigation.ts`: HAVEN-only labels/destinations; remove the prototype Claims link from primary contextual navigation and retain matching.

No shared auth implementation, profile schema, notification producer/store, global stylesheet, payment infrastructure, TROVE/RELAY/FORGE component or analytics contract was changed. The profile API gains an additional authenticated read on shared-shell session changes so the account menu can reflect organization access outside HAVEN too; failures are isolated to HAVEN's entry action.

## Changed implementation files

- `apps/web/src/components/donations/organization-shell.tsx`
- `apps/web/src/components/donations/organization-studio.tsx`
- `apps/web/src/components/donations/organization-analytics.tsx` (empty-state wording only)
- `apps/web/src/components/donations/organization-workspace.css` (new, HAVEN-scoped)
- `apps/web/src/components/donations/haven-navigation-state.tsx` (new)
- `apps/web/src/components/donations/haven-entry-action.tsx` (new)
- `apps/web/src/components/donations/donation-landing.tsx`
- `apps/web/src/components/donations/haven-needs.tsx` (existing list reused for history)
- `apps/web/src/services/haven-navigation-policy.ts` (new)
- `apps/web/src/services/haven-organization.ts` (successful-save event only)
- `apps/web/src/services/shared-navigation.ts`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/app/dashboard/donations/analytics/page.tsx` (new)
- `apps/web/src/app/dashboard/donations/history/page.tsx` (new)

Tests: `tests/frontend/haven-navigation.cjs`, `tests/frontend/haven-studio-ui.mjs`, `tests/integration/haven-studio-readonly.py`. Documentation: `AGENTS.md`, `docs/structure.md`, `docs/frontend-flow.md`, `docs/backend-flow.md`, `docs/CONFLUMIX_SECURITY.md`, `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`, `docs/data-science/IMPLEMENTATION_CHECKLIST.md`, `docs/SHARED_NAVIGATION_ROUTE_MATRIX.md`, `workflow.md`, this report, and the three PNG evidence files under `docs/testing/haven-studio-ui/`.

## Verification evidence

Passed:

- Frontend typecheck and full lint (zero errors; four pre-existing warnings).
- Controlled HAVEN policy/markup/lifecycle checks: guest, missing/incomplete/eligible/restricted profiles, loading/error/retry, no guest profile request, successful-save refresh, focus refresh, stale response cancellation, account switching and logout/relogin.
- Existing `forge-role-navigation.cjs`, `shared-notification-navigation.cjs`, `forge-studio-ui.cjs`.
- Authenticated Playwright `haven-studio-ui.mjs`: guest direct-route redirect; all entry states; real form/service completion and refresh against controlled responses; seven implemented sidebar destinations; pending non-links; active highlighting; need publication/detail navigation; matching; analytics outage with all ten chart structures; all implemented Studio destinations at five widths (1920, 1440, 1024, 768, 390); drawer focus trap, Escape and return focus; real sign-out and second approved-account sign-in; other marketplaces' contextual navigation; zero browser exceptions.
- Seventeen existing cross-marketplace read-only checks: shared auth/notifications, TROVE/RELAY carts and orders, RELAY offers/reservations/owned listings, FORGE tasks/proposals, anonymous notification rejection, web/API/database health. Analytics health was explicitly excluded because that service was not running. No payment initiation.
- Real API read-only checks using two approved accounts: repeated organization reads 200 with stable IDs/versions, anonymous organization/need reads 401, ineligible organization need/matching requests 409.

An initial browser run timed out waiting for the post-completion heading while the production build was running; the complete diagnostic rerun passed all acceptance sections.

Browser profile and need mutations were intercepted (one controlled profile save and one controlled need save); no operational writes reached hosted services. This verifies UI/service integration and controlled refresh persistence, not a new hosted profile edit or new publication. Prior BE-DON-01/02/06 hosted acceptance remains the backend evidence. Both existing test accounts lacked eligible organizations in the read-only postflight.

Build and final lint status are recorded in the completion addendum below. An initial isolated build compiled, typechecked and generated 108 pages but exited on the installed Next.js security advisory; no dependency upgrade was performed.

Visual evidence uses controlled organization/need records, not production screenshots:

- [Desktop overview](haven-studio-ui/overview-desktop.png)
- [Mobile overview](haven-studio-ui/overview-mobile.png)
- [Mobile profile editing](haven-studio-ui/profile-mobile.png)
- Full five-width results: `.tmp/haven-studio-ui-results.json` and `.tmp/haven-studio-{width}.png`.
- Read-only API results: `.tmp/haven-studio-readonly-results.json`.

## Limits and remaining dependencies

Contributions, claims/allocation and handover/delivery remain pending business groups. History is need history only. No hosted business records were changed to exercise the completed-profile state. The installed Next.js build reported a security advisory; dependency remediation belongs in a separate lead-reviewed change under the permanent Git restrictions. Existing unrelated lint warnings remain separately reported.


## Completion addendum

- Final frontend typecheck: passed. Full lint: zero errors, four unchanged warnings (reviews-page cleanup ref, resource-preview cleanup ref, unused seller-dashboard variable and unused listing-management parameter).
- Isolated production build: **not passed**. Both attempts compiled successfully, completed TypeScript, prerendered all 108 static pages and completed route/build tracing, then exited 1 with installed Next.js 16.4.2 `SecurityFatalError`. The retry did not clear that advisory. No source/compiler/type/prerender error occurred, but a successful build exit is not claimed.
- The isolated copy used the same application source with temporary two-CPU/non-worker build configuration and its own output-tracing root, leaving the existing dev server untouched. The first compile took 8.8 minutes; the final retry took 6.4 minutes. These long compilation intervals supersede the earlier assumption that the compiler had stalled.
- Necessary shared follow-up is review of the installed Next.js security advisory and a separately approved dependency/security update affecting `apps/web/package.json` and its lockfile, followed by cross-marketplace builds/regressions. No dependency file was changed here. Do not create a worktree or perform Git operations on the basis of the build tool's suggested upgrade workflow; repository restrictions remain in force.
- Seventeen real shared/marketplace read-only regression and health checks passed. No payments, refunds, order transitions or other operational mutations were initiated.

The implementation is ready for lead review in the working tree; production-build acceptance remains blocked by the installed dependency advisory.

Final responsive rerun passed all nine acceptance sections, including every implemented destination at all five requested widths, no overflow, profile editing/completion/refresh, no stale organization entry after a genuine account switch, and zero browser exceptions. There were one controlled profile PUT and one controlled need POST; no real operational writes occurred.

Final services: existing frontend PID 10048 on 3000 and API PID 19680 on 5000 retained; web/API health HTTP 200. Analytics 8000 is not listening. No task-owned application services remain, no staging/commit/push occurred, and working-tree changes are left for lead review.
