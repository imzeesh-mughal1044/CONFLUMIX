# HAVEN needs/matching analytics and layout recovery ? 19 December 2026

## Findings and fixes

At investigation time web3000 and API5000 were listening, but analytics8000 was not running and its health request failed. The existing HAVEN organization/needs/matching transports awaited session lookup and fetch without a deadline, so a stalled dependency could leave loading states unresolved. The resource-matching page also lacked the classes used by its authored scoped stylesheet, and the needs list did not activate the existing management layout selectors. This produced the compressed text and oversized filter button shown in the lead's screenshots.

The free analytics port was checked before restoring only that service. Existing web/API processes were reused and not restarted or terminated. No backend/Python calculations, source datasets, matching rules or database records were changed.

- New `apps/web/src/lib/request-deadline.ts` bounds read work even when session/network promises ignore cancellation. HAVEN read operations have a25-second deadline; dashboard/list/matching reads also bound JSON-body consumption. Non-GET/HEAD operations retain their prior timing: no new mutation deadline, retry or replay is introduced.
- `apps/web/src/services/haven-organization.ts`, `haven-needs.ts`, `haven-matching.ts` retain their URLs, bearer identity, no-store behavior, error status/field contracts and domain payloads while using bounded reads. HTTP503 remains failure, not zero activity.
- `apps/web/src/components/donations/haven-needs.tsx` clears old need-summary values on refresh/failure, offers Refresh need analytics and refreshes on window focus. Aborted/unmounted work cannot restore its chart state. Its management header/cards/filters use the existing authored management styles.
- `apps/web/src/components/donations/organization-analytics.tsx` adds refresh/focus recovery and clears failed chart state. Empty chart frames, missing-data labels and service-failure messages remain distinct.
- `apps/web/src/components/donations/haven-matching.tsx` activates the existing `haven-matching.css` under `.haven-matching-page`, groups controls/availability/need quantities/marketplace results, sizes the reevaluation button consistently and removes the internal DON-11 badge. Shell/roles/destinations/actions and matching algorithms are unchanged.
- `apps/web/src/components/donations/haven-management.css` keeps analytical table labels readable with internal horizontal scrolling on narrow screens, rather than clipping or forcing page overflow.

Approved `organization-shell.tsx`, `organization-workspace.css` and `haven-navigation-state.tsx` still match HEAD after line-ending normalization. The sidebar, Manage Needs destination, mobile drawer and active highlighting are unchanged. Shared-account source and marketplace business logic are untouched. No new layout system, theme, package or global override was added.

## Verification

-19 controlled request groups pass: session/header/body stalls, cancellation,503 failure, recovery across organization/needs/matching and preservation of untimed existing mutation behavior. Test: `tests/frontend/haven-request-recovery.cjs`.
-55 populated controlled HAVEN route/viewport cases pass at1920/1440/1024/768/390. The existing integration harness now loads the matching stylesheet and includes populated matching-chart data, seven failure/recovery/empty cases and mobile table behavior. Test: `tests/frontend/shared-haven-integration.cjs`.
-20 live guest marketplace route/viewport cases pass without API5xx/browser exceptions/business writes. Shared13 render cases, HAVEN navigation/account-isolation and chart geometry/accessibility regression tests pass.
-Python172 cumulative tests pass, with two existing dependency deprecation warnings. No Python calculation was changed.
-TypeScript passes. Full lint has zero errors and six existing warnings; final changed-file check is recorded in completion evidence.
-Final isolated production build passes, exit0:118 static pages,510 matching current frontend source files. Webpack filesystem cache is disabled only in the ignored build copy; source next.config and live development .next are not used by that build. The expected multiple-lockfile warning remains. Preliminary builds were cancelled while the read-only timeout scope was refined; only the final current-source build counts.
-A read-only diagnostic of the previously supplied need6af9ff68-1c1d-446c-adfd-f617d98b70fc extracted one actual need and received HTTP200/state ready/activeNeedCount1/needSummary.total1/one publication-week group from the restored service. It did not edit, publish or close anything.

Before evidence is the lead's supplied screenshots. After screenshots are controlled populated real-component captures, not authenticated production screenshots: `tmp/shared-haven-integration/visual/matching-1440.png`, `matching-390.png`, `needs-390.png`, `needs-failure-390.png`, `needs-empty-390.png`. Desktop matching and mobile needs were visually inspected. Request/viewport outputs are in the existing visual results JSON and `tmp/haven-analytics-recovery/final-verification.json`.

**Authenticated automated browser acceptance remains UNVERIFIED**, as previously directed by the lead: no approved test-account configuration exists on the laptop, and the lead will use the existing account manually. Actual database/processing reads and guest page checks do not replace that acceptance. No credentials were requested or exposed.

Manual acceptance: hard-refresh the existing signed-in page, open Manage Needs and Analytics, use Refresh need analytics/Refresh analytics, check the existing need and publication group, then open Matched Listings. Genuine absent opportunities remain empty; they are not populated artificially. Check filters, card alignment, table scrolling and the unchanged Studio drawer at the five widths. No payment, donation, edit or close is needed for this acceptance.

For local development, API health alone does not establish analytics availability. Check8000/health as well. The existing root `npm run dev` starts web/API/analytics together when those ports are free; do not launch a duplicate stack over running services.

## Services and boundaries

Existing web3000 PID14156 and API5000 PID18408 were preserved. Restored analytics8000 PID9836 (launcher8536) is left available for manual acceptance. No database migration, privilege/Storage change, durable fixture, payment, dependency upgrade or Git write occurred. The existing Git index state remains project-lead owned. Final health and source-preservation evidence are recorded below.

Final completion checks: all three health endpoints returned HTTP200. Source snapshot equality and approved sidebar/CSS/navigation preservation passed. Final changed-file lint has zero errors/two pre-existing matching warnings; whitespace check passed.
