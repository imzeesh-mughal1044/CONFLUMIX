# Shared review semantics ? 19 December 2026

## Cause and correction

The shared account review read model supplied a generic `Participant feedback` title for every FORGE review, omitted the associated task title and assignment roles, and masked names using public-profile visibility even for authorized private assignment participants. The shared card rendered that generic title and only a numerical rating. The TROVE management link was unconditional.

`AccountReviewReadModels` now wraps the existing review/pending eligibility projections. FORGE roles come from the persisted review author/subject and matching task assignment owner/solver, with the task owner checked against that assignment. Authorized counterpart display names follow the existing private FORGE feedback/workroom boundary; public-profile opt-out does not hide those already authorized assignment names. Unrelated participants, unfinished assignments and unpublished recipient feedback remain excluded. No full name, contact, credentials or new participant identifiers are returned.

TROVE and professional RELAY use their actual order/transaction buyer and seller relationships, purchased-item title snapshots and store identities. Private buyer display names remain masked; authorized public names remain available. Existing product-review versus participant-reputation distinctions remain. TROVE original-record links now target the existing buyer/seller order detail route. Pending RELAY titles prefer the persisted purchase snapshot.

The dedicated themed review card shows marketplace, relationship heading, associated task/purchased item, explicitly labeled reviewer or recipient role/name, accessible stars plus numerical score, provided feedback text, date, status and original-record link. Missing authorized metadata is explicitly unavailable. Pending eligibility has no fabricated score/comment and preserves the publisher-required/solver-optional distinction. The four FORGE headings are Review Given to Solver, Review Given to Publisher, Review Received from Solver and Review Received from Publisher. Commerce cards use buyer/seller product-review language. TROVE management links appear for the TROVE filter or an all-marketplaces result containing TROVE, not FORGE/RELAY filters.

## Changed implementation and tests

- `apps/api/AccountReviewReadModels.cs` ? new presentation-only authorized projections.
- `apps/api/AccountHistoryEndpoints.cs` ? review GET uses the new projections; activity/summary/analytics sources unchanged.
- `apps/web/src/services/account-api.ts` ? nullable context/name metadata and typed relationship roles.
- `apps/web/src/components/account/account-review-card.tsx` ? new shared review presentation.
- `apps/web/src/components/account/account-history-page.tsx` ? review card integration and contextual TROVE link.
- `apps/web/src/components/account/shared-account-layout.css` ? review-page-scoped typography, metadata, rating and comment styles using existing tokens.
- `tests/backend/SharedAccount.Tests/ReviewProjectionChecks.cs` and `Program.cs` ? read-only SQL/relationship/privacy checks.
- `tests/frontend/shared-review-semantics.cjs` ? populated Given/Received/Pending semantics, missing-data and responsive evidence.

Related flow, structure, security, database, Data Science and handover notes are synchronized. All earlier uncommitted work is retained.

## Verification

- Fresh API/test build: zero errors and warnings.
- 70 cumulative backend checks passed, including hosted SQL EXPLAIN, virtual SELECT-only fixtures for all four FORGE directions, moderation visibility, unrelated-account exclusion, commerce privacy, pending eligibility and purchased-title snapshots. No records inserted or updated.
- 60 populated controlled review layouts passed: Given/Received/Pending ? all/FORGE/TROVE/RELAY ? 1920/1440/1024/768/390. Includes names/roles, task titles, star accessibility, comments, dates, status, destinations, contextual management links and overflow/clipping checks. Mobile FORGE screenshot was visually inspected.
- Seven shared pages: 35 populated controlled layout cases passed, plus five profile-edit captures.
- Existing account states: 13 render cases passed. Shared profile/settings/public-profile/avatar interactions: 11 groups passed. Shared navigation: 576 checks and notification/navigation regression passed.
- Frontend typecheck passed; full lint zero errors/four pre-existing warnings.
- Updated live API: 22 anonymous/read-only checks passed, including private-route denial and existing TROVE/RELAY/HAVEN public endpoints.
- No new frontend production build was run for this review-only follow-up; the earlier isolated build predates these card changes.

Artifacts: `tmp/shared-review-semantics/results.json` and 60 screenshots, including `received-forge-390.png`, `submitted-forge-1440.png` and `pending-all-390.png`. These are controlled populated real-component captures, not screenshots of genuine signed-in persisted datasets. No historical before-image for this specific semantic correction is asserted.

## Boundaries and handover

No review creation, eligibility, required/optional rules, moderation, payment, DB schema, migration, grant or Python aggregation changed. FR-COM-007 / USER-08 relationship attribution is corrected; USER-10 personal analytical definitions and distinct marketplace ratings are preserved. The separately named Data Science Enhancement document remains unavailable in this checkout; the available implementation checklist is the traceability source. No new analytical computation or academic completion is claimed.

Genuine authenticated Given/Received/Pending acceptance against approved persisted accounts remains unavailable because the approved demo-account configuration is unavailable. Database fixtures run in a read-only transaction and shadow all operational relations. Browser services/auth/outer shell are controlled. Existing real accounts were not substituted or modified.

HAVEN remains unchanged: all 83 frozen files retain SHA-256 `1cbe647bd6c0d42a3e0540274dffa34da699d36b1dbcb0a4ca4e8137140cc529`. The inherited three-link Organization Studio sidebar and its restoration proposal remain deferred to Zeeshan for approval/implementation. No sidebar restoration was made. Prepared address-archive SQL remains unapplied for project-lead review; this correction needs no migration. Git operations remained read-only; changes are uncommitted.

## Final services and navigation recovery

The identified old API (19084) was refreshed under standing development authorization after fresh compilation; current API is PID2308, launcher18836. The earlier web PID1916 disappeared during the test run. Its verified-free port was restored; Next.js exited once with a one-time security-upgrade recommendation, and an unchanged startup retry succeeded. No upgrade, dependency change, worktree or Git operation was performed. Current web is PID1728, launcher10784. Analytics PID15364 was reused unchanged. Ports3000/5000/8000 each returned HTTP200 on /privacy, /health and /health respectively. Latest healthy services are left available for manual acceptance. Test browsers/build workers completed.

The navigation fixture initially failed because web3000 was absent. After restoration, all12 controlled desktop/mobile navigation groups passed. It loads existing styles from the public HAVEN page but replaces its document for the controlled shell fixture; dev hydration diagnostics during that replacement are not evidence of a HAVEN product change. No genuine authenticated HAVEN acceptance is claimed. Final changed-file ESLint, frontend typecheck and diff whitespace check passed. The final60 responsive review captures were repeated after the last card fallback adjustment.
