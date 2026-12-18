# HAVEN Group 1 merge integration — 2026-12-18

Current branch: `feature/haven-organization-onboarding`. This report concerns file-content resolution only. Git staging, commit, push and history manipulation are reserved to the project lead. No Group 2 implementation or migration was performed.

## Three-way inspection and history

The merge target is local `origin/main` at `b7c1754`; HEAD is `0474f6a`. The merge base is `1da76f9`. All 25 conflicted paths were inspected with their stage 1/2/3 versions. Original stage blobs and 50 base-to-side diffs are retained in ignored `.tmp/haven-merge/` for local review. No side was accepted wholesale.

Read-only `git rev-list --count origin/main..HEAD` confirms 17 branch-only commits. Their ancestry includes earlier TROVE, RELAY and shared implementations. Main contains their corresponding squash-merge milestones (#24–#33), including `f3d9086` for community selling and `b7c1754` for shared navigation/FORGE payments. Different commit IDs explain the inflated PR history; count does not imply 17 independent new features. Content comparison also revealed regressive omissions in those squash results, so squash equivalence was not assumed for every file. No fetch or live PR mutation was performed; findings describe the available local refs. Reducing commit ancestry requires a separate lead-controlled Git operation and was not attempted.

## Resolution decisions

- Keep completion-based HAVEN profile eligibility, private documents, Studio and DON-12. Completeness is information availability, not competency or verified authenticity. Nineteen accepted HAVEN implementation files were compared against HEAD and remain unchanged, including the canonical `20261218054915_haven_organization_profiles.sql`.
- Preserve shared unseen/read separation, unread filtering, recipient isolation and legacy FORGE price-confirmation classification. Retain global account-wide read-all semantics.
- Keep RELAY community locality, personal/professional facet and related-listing separation, consented contacts, private avatar proxy, image-only cover selection, owner-reported sold action and individual authoring/location suggestion. Main's conflicting portions omitted these approved later behaviors.
- Integrate main's `task_required_skill` execution reads and centralized, deduplicated `NotifyExecution` producer while retaining the existing `ForgePaymentEndpoints.Required` completion hook in the same transaction. No payment implementation/adapter was edited.
- Keep shared contextual/account/mobile navigation and stable account dependencies; remove duplicated FORGE imports created by the automatic merge.
- Keep a single FastAPI benchmark route alongside HAVEN dashboard registration; reject the incoming duplicate route.
- Combine distinct current HAVEN/shared/RELAY/payment documentation with main's FORGE notification/skills/category evidence. Remove the duplicate community-rule paragraph.
- The incoming FORGE CSS recovery test exposed approved rules absent from both branch tips. Restore only missing historical rules from `1ac36fe` into existing `forge.css`, without replacing current styles. The 25 stylesheet contracts pass. This recovers approved presentation rather than introducing a redesign.
- Update the incoming notification regression's obsolete mocks/assertions for the current shared snapshot, unseen badge, expected account and safe read-before-navigation button behavior; preserve its lifecycle/isolation checks.

## Conflicted paths resolved in the working tree

- `AGENTS.md`
- `apps/api/NotificationEndpoints.cs`
- `apps/api/ReuseDiscoveryEndpoints.cs`
- `apps/api/ReuseListingEndpoints.cs`
- `apps/api/ReusePublicListingEndpoints.cs`
- `apps/api/TaskExecutionEndpoints.cs`
- `apps/web/src/app/public.css`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/components/reuse/manage-reuse-listings.tsx`
- `apps/web/src/components/reuse/reuse-browser.tsx`
- `apps/web/src/components/reuse/reuse-detail-page.tsx`
- `apps/web/src/components/reuse/reuse-listing-form.tsx`
- `apps/web/src/services/public-reuse-api.ts`
- `apps/web/src/services/reuse-listing-api.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/SHARED_NOTIFICATION_HANDOVER.md`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/requirements/PRD.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `services/analytics/src/main.py`
- `workflow.md`

Additional integration edits: `apps/web/src/app/forge.css`, `tests/frontend/forge-notification-integration.cjs`, `tests/backend/TaskExecutionRules.Tests/ForgeNotificationRecoveryChecks.cs`, this report and a workflow note. Existing clean auto-merged FORGE changes are preserved. Generated next-env changes are restored after verification.

## Verification

Final results and service postflight are appended below. Historical BE-DON-01 persistence tests are not silently reclassified as newly executed tests. Hosted-write and provider-originated acceptance scenarios are excluded by the present restrictions.

### Executed checks

| Check | Result |
| --- | --- |
| ASP.NET Core build, isolated output | Pass, 0 warnings/errors |
| HAVEN profile rules | 25 passed |
| FORGE execution/private Storage rules | Pass: simulated Storage, optional feedback, participant/lifecycle/safe-link matrix |
| FORGE publisher/proposal/pricing rules | Pass across all 13 lifecycle states and boundary cases |
| FORGE price-notice production payload builder | 25 passed |
| FORGE notification classification, READ ONLY | 19 current legacy records correctly classified; 48 explicit/null-mode cases passed |
| Frontend typecheck | Pass after removing duplicate imports |
| Frontend lint | Pass, 0 errors; 4 existing warnings |
| Production build | Pass, repeated after CSS recovery |
| Python analytics suite | 127 passed, including HAVEN/DON-12; existing httpx deprecation warning |
| FORGE frontend suites | Acceptance, category search, publisher skills, pending DS, pricing, role navigation and Studio UI passed |
| Shared notification frontend suite | Pass, including stale-account isolation/refresh/broadcast/logout |
| Incoming FORGE notification consumer test | 22 assertions passed after updating obsolete snapshot/bell mocks |
| Auth cookie persistence | Node test passed |
| FORGE authored/production stylesheet contracts | 25 passed; 147 FORGE selectors present in 7 generated CSS assets |
| HAVEN mocked browser regression | Draft/validation/completion/unverified Studio/reload/sidebar, four empty chart structures, service failure and four widths passed |
| RELAY community browser regression | Existing landing/discovery/authoring/management pages passed at 1920/1440/1024/768/390 |
| Shared authenticated navigation browser subset | 20 route/viewport cases passed across four modes; no page errors; notification mutations intercepted |
| Authenticated read-only API regression | 12 existing auth/notification/marketplace endpoints passed; anonymous notification list/count rejected 401 |
| Existing payment adapter, simulated HTTP only | 11 checks passed, preserving merchandise/FORGE amounts, metadata and return routes; no provider call |
| Two-participant read-only payment/HAVEN API | 8 passed, including final compensation, solver restrictions, missing-assignment rejection, profile reads and both payment analytics roles |

The first category test ran before API startup and returned connection refused; it passed after the merged API started. The incoming notification consumer expected an old snapshot/count contract; its corrected test passes. The classification test hardcoded 15 historical rows although the current read-only cohort has 19; it now validates all available rows and adds task-price-confirmation cases rather than assuming a fixed dataset size. Earlier CSS checks identified missing rules and passed after historical recovery. Overlapping browser tests exhausted the rate limiter; isolated commerce rerun result is recorded in the final postflight.

No HAVEN persistence/Storage write, fixture-creation/RLS mutation, concurrent checkout or webhook-event insertion test was rerun, because this request forbids hosted record changes. Prior Group 1 acceptance remains documented separately. Mocked browser and unit tests are not new persistence/authorization acceptance. No new payment, provider verification, refund, migration or Group 2 work was performed. Existing stored data was used only through read APIs and explicit read-only classification SQL. Authentication uses the existing approved test accounts without displaying credentials.

Warnings retained: four unrelated ESLint warnings, multiple-lockfile Next workspace warning, existing Python Starlette/httpx deprecation and an intermittent NuGet vulnerability-feed warning during the first rules run.

### Final postflight and remaining blocker

The isolated `be-rus-06-07-smoke.mjs` seller-commerce run continued to receive HTTP 429 from `/api/seller/onboarding` and `/api/seller/marketplaces`, with authenticated-profile cancellations in API logs. Both attempts were stopped after repeated retries. The original overlap explanation did not fully account for the isolated failure. `seller-route-guard.tsx`, shared authentication and RELAY order-view implementations are unchanged between the branch tips; no unrelated authentication, rate-limit or payment rewrite was attempted. This browser suite is **blocked/not passed**. Existing authenticated API reads, community browser pages and commerce/payment adapter checks passing do not certify the blocked seller views. This is a remaining manual/runtime diagnostic dependency, so full integration acceptance and push readiness are **not declared**.

The fixture-dependent shared seen/read browser workflow was not rerun because it requires new hosted notices and record mutations. Its read-only responsive subset passed; controlled notification state/bell suites passed. Group 1 write/Storage/concurrency/RLS and populated hosted acceptance were likewise not rerun under the no-record-change restriction; current Python fixtures and mocked profile/Studio/browser contracts passed. Genuine payment/provider-originated acceptance was not initiated.

Final source scan found no conflict markers. Read-only `git diff --check` passed. FastAPI has 23 unique path/method registrations. The original 75 index entries for 25 conflicted paths remain byte-identical to the saved index listing: Git will still display UU until the lead stages the resolved files. No Git staging, commit, push, rebase, branch change, migration or hosted fixture mutation was performed. Payment endpoint/adapter and the applied HAVEN migration are unchanged from accepted HEAD.

Temporary task-owned web/API/analytics services were stopped using their own execution sessions after testing. Final TCP probes found ports **3000, 5000 and 8000 free**. They had returned healthy responses during regression. No pre-existing service was stopped. Generated next-env content was restored to HEAD.

Manual follow-up after lead-owned staging/review: diagnose the seller guard/rate-limit failure with the existing professional test account at `/dashboard/reuse/orders`, `/dashboard/reuse/reservations` and `/dashboard/reuse/reviews`, then rerun the commerce browser suite without concurrent clients. For HAVEN review use `/donations/organization/register`, `/dashboard/donations` and `/dashboard/donations/profile` after restarting local services; creating or editing hosted profiles remains excluded from this merge-only run.
