# Manual authenticated acceptance — shared platform

Latest pre-commit status: [final verification](FINAL_PRECOMMIT_VERIFICATION_20261220.md). Public landing/navigation checks pass; authenticated cases below remain pending.

## Navbar Saved Items and Shopping Cart acceptance

- At all five widths on all five landing pages, confirm heart/cart icons are visible, equal44px targets with20px icons, no visible text labels, correct hover/focus states and tooltips. Tab/Enter on heart opens `/account/saved`; cart opens `/cart`. Guests must use the existing sign-in boundary.
- With an existing account, save/remove a genuine eligible TROVE product and RELAY listing; refresh Saved Items and confirm the owner record and badge update. Restore the original saved state afterward. Confirm a different account has its own records and no stale counter.
- Choose a valid TROVE variant where required, add an authorized disposable quantity to cart, verify the correct variant/quantity in Shopping Cart and its navbar count after refresh, then remove only the test addition. Repeat for eligible professional RELAY fixed-price stock. Preserve existing cart contents. Community negotiations and FORGE/HAVEN records must retain their existing eligibility rules; do not introduce a universal purchase action.
- A real empty cart hides its badge and has a zero-item accessible label. Failed retrieval must not display a partial/fabricated total. Test recovery without checkout, payment or refund. Controlled transport tests do not prove this persisted acceptance.

Status: **NOT RUN**. These are acceptance instructions, not successful results. Use existing approved test accounts in separate browser profiles; never share credentials, session cookies or tokens. Record route, account role (no secrets), viewport, expected/actual result and screenshot for every case. Use disposable authorized data. Do not change genuine orders/refunds or make new payments merely to populate a graph.

## Latest corrective checkpoint

The lead reported genuine authenticated failures and later confirmed43 exchange events were loading. Shared history/analytics SQL permission failure and acquisition connection exhaustion have since been corrected; do not treat this as blanket authenticated acceptance. Current exact results and changed files: [corrective report](SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md).

Database-role lifecycle verification is now PASS47 assertions, including eight competing-writer schedules; fixtures were cleaned. Do not rerun these successful tests unless relevant rules/source change. All18 actual persisted read-query cases now pass, but they are not signed-in HTTP tests. The API running on5000 includes the authorized handover reader and local eight-connection pool budget. Lifecycle mutations remain disabled while authenticated acceptance is outstanding.

**Retest the reported defects against the latest running services:**

1. `/account/exchange-activity`: inspect the independent `/api/account/exchanges` and `/api/account/owned-items` GET responses in browser Network. Both should return200; a genuine empty acquisition list is allowed, a500/503 is not a passing result. FORGE/HAVEN events stay visible with no physical-acquisition fabrication. Titles must span the card content area at all five widths; test mode/date changes, pagination and Clear filters. If a request fails, record its status/reference without sharing tokens.
2. `/account/orders` and `#account-insights`: GET `/api/account/analytics` should return200 with real activity data or a valid empty financial series. This account's diagnostic data has3 activity groups and0 confirmed/recorded payment months; do not expect invented payment points. Failure must remain explicit. Check chart labels, legend and Retry styling.
3. `/account/reviews`: received/given/pending, marketplace/date filtering, one-record grammar, count/page labels, equal Previous/Next buttons, disabled state and spacing. The real read model currently finds1 received,3 given and0 pending for the supplied organization account; actual data may change with real activity.
4. `/account/profile`: choose/cancel a valid photo, upload/change/remove and reload; use a disposable address to POST(create201), PUT(edit/default204), DELETE(archive204 with version), then refresh GET and verify retained edits/default or absence after archival. Cancel removal/Escape must not send DELETE. Another approved account must not read/alter these records. No genuine address or historical order snapshot should be changed merely for this test.
5. Saved Items/Notifications/account switching: verify private state clears immediately on identity change, relevant original-record destinations work and notification pagination is consistent. Verify Personal Insights separately from public Marketplace Insights. No existing marketplace workflow or approved Studio should change.

Record each step PASS/FAIL/BLOCKED. Until fresh actual results exist, the above remain RETEST REQUIRED, not automatically accepted from screenshots or health checks.

## Gates

1. Read [current corrective/runtime status](SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md). Both migrations are applied; do not replay either SQL file. The restricted database harness has passed; its earlier execution blockers in the historical hosted report are superseded. Resolve any new failure before mutation acceptance.
2. Lifecycle writes remain disabled. Enable `SharedLifecycle:EnableTransitions` (environment equivalent `SharedLifecycle__EnableTransitions=true`) only for controlled acceptance after the runtime/security gates pass. Identify existing services before a restart; do not start duplicates. Never bypass a disabled write by direct privileged database insertion.
3. Use an owner account A and a different approved account B. Identify existing eligible completed/delivered/settled acquisitions. A listing ID is not an acquisition: use the purchase-line or RELAY transaction returned by owned items. Do not manufacture settlement, delivery or a completed transaction. If fixtures are unavailable, mark the case BLOCKED.
4. Any payment/refund or return mutation must use separately authorized disposable test transactions and the established sandbox/offline workflow. No real financial action is authorized by this checklist. Clean up test drafts/addresses/cart changes through their normal supported flows; retain genuine audit history.

## BE-SHR-01 / BE-SHR-03 regression

| Page/workflow | Expected result |
|---|---|
| `/dashboard`, populated recent activity | Titles wrap at word boundaries, compact rows, aligned dates/statuses and correct marketplace destinations; no single-character columns. |
| `/account/profile`, `/users/[userId]` | Correct persisted identity and privacy; edits survive refresh; unauthorized/private fields absent in another account's public view. |
| `/account/activity` | All four marketplaces and HAVEN publication events appear only for applicable participation. Marketplace/date filters and original-record links work; unknown history is not invented. |
| `/account/orders` | Correct owned transactions, persisted amounts and sandbox labels. Analytics reach ready/real empty or explicit failure; outage never becomes zero activity. |
| `/account/reviews`: Given/Received/Pending | FORGE role-aware heading, real authorized author/recipient name, task title, stars/number/comment/date/status and original link. TROVE/RELAY use their own buyer/seller relationships. Contextual management links respect selected mode. No unrelated participant data. |
| `/account/settings`: disposable saved address | Archive nondefault address, refresh and confirm hidden from selectors; archive default with supported replacement/clearing behavior. Historical order snapshots unchanged. Account B cannot alter A's address. Use normal UI only. |
| Account menu and switching A→B→A | Universal links stay marketplace-neutral, Exchange Activity directly accessible, only eligible Your Workspaces links visible. No cached personal records leak after switching/sign-out. Existing marketplace destinations remain reachable. |

## BE-SHR-04 discovery / variants

- On `/`, `/marketplace`, `/new-products`, `/reuse`, `/tasks`, `/donations`, exercise search, mode, category, locality, compatible condition/status/price filters, clear, sort, pagination and back/forward. URL state and displayed results agree. No duplicate IDs or fabricated counts. Private/unpublished records stay absent, including via detail/media URLs.
- Category tiles: meaningful icons, centered names, initial8/9/12 selection by available width, populated-first ordering, View all/Show fewer, every zero/custom category still accessible; selection applies the matching browse filter. Specifically retest the combined navigation sequence ending with a HAVEN category, which previously timed out.
- TROVE variant product: select each actual active option; price/stock/image and cart option agree. Verify a sold-out item and inactive/unavailable option cannot be purchased. Do not place an order/payment during this read/cart check. Clear disposable cart changes afterward.
- Verify real product/reuse/resource images and header/footer logos load across marketplace, public detail, account and workspace routes. Record any API500/blocked image request; a fallback is not proof that media delivery passed.

## BE-SHR-05 lifecycle

| Scenario | Acceptance condition |
|---|---|
| Owned list/detail | Only A's eligible acquisitions visible, source order/reference and remaining eligible quantity correct. B and signed-out access denied without leaking snapshots. |
| Allowed directions | TROVE→RELAY, TROVE→HAVEN, RELAY→HAVEN work; unsupported directions rejected. Personal RELAY drafts retain the existing one-item rule and require no professional onboarding. |
| Quantity inputs | Reject zero/negative/excess quantity and source exhausted by another active transition. Distinct acquisitions of the same listing retain separate quantities. |
| Retry/idempotency | Double submit and retry the identical request ID: one journal/destination only, replay resolves consistently. Reusing the ID with changed payload conflicts. Refresh/back must not duplicate records. |
| Draft linking | Existing authoring workflow creates a private owned destination in the same transaction. Required category/condition/contact/media rules retained; failure leaves no orphan linked draft or consumed quantity. |
| Destination editing/publication | Allowed descriptive edits work. Changing committed quantity/owner is rejected atomically. Valid publication preserves provenance; missing required fields never publish. |
| Pending cancellation | Cancels only the owner's pending request and releases its quantity. Linked provenance cannot be erased through the generic cancel action. |
| Withdrawal/deletion | Supported private-draft deletion or HAVEN withdrawal releases only uncommitted stock and retains journal destination identity. Existing claims/allocation restrictions remain. Released destination cannot be republished to consume stock twice. |
| Source return/refund | With committed provenance, incompatible source return/refund/restoration must fail atomically or follow an explicitly approved reconciliation workflow. After valid destination release, applicable source workflow works under existing rules. Do not interpret a blocked return as a completed refund. |
| Concurrency | Using authorized disposable fixtures, race two requests whose sum exceeds acquisition quantity; at most allowable quantity commits. Race duplicate request IDs; only one record/destination. Race publication/edit/withdrawal with source return/refund. Check database invariants after both responses, including any conflict retry; no lost updates, negative availability or leaked partial transaction. Separate-session fence assertions alone are insufficient for this case. |
| Shared history | `/account/exchange-activity` and lifecycle detail reflect persisted pending/linked/cancelled provenance, correct original-record links and filters; draft linking is not shown as physical delivery/fulfillment. |

## Responsive and marketplace preservation

Inspect the seven shared pages, public discovery/category sections and affected authenticated destinations at **1920,1440,1024,768,390 px**. Check long names/descriptions, compact rows/cards, images, chart labels, keyboard focus, dropdown positioning/scrolling/Escape/Tab and mobile menus. No horizontal document overflow or clipped controls.

Verify TROVE Seller Center, RELAY personal/professional contexts, FORGE publisher/solver workspaces and the **approved HAVEN Organization Studio**. Manage Needs must remain directly accessible; persistent sidebar, active selection, mobile drawer, forms and workspace spacing must match the approved design. Do not recreate the obsolete three-link sidebar. Preserve all existing marketplace business rules.

For analytics, verify populated, genuine empty and service-failure states separately. Use an approved service-control window for outage testing; never terminate another developer's process. Restore and record service health afterward. Record every unavailable case as BLOCKED/UNVERIFIED. Attach actual evidence and unresolved defects before changing the commit-readiness verdict.


## System analytics corrective checkpoint — 20 December 2026

See [system analytics verification](SYSTEM_ANALYTICS_VERIFICATION_20261220.md) in docs/testing for exact scope: restricted-role HAVEN readers corrected without grants; receipt versus handover evidence distinguished;174 Python tests and22 public/privacy HTTP checks passed. Authenticated browser acceptance, legacy RELAY/HAVEN public Insights integration and intermittent database TLS connectivity remain blockers. Lifecycle writes remain disabled; migrations were not replayed. Current services:3000/web8292,5000/API17168,8000/analytics14724.


## HAVEN card and analytics presentation follow-up — 20 December 2026

See docs/testing/HAVEN_PRESENTATION_CORRECTIONS_20261220.md. Native linked exchange event cards and public HAVEN cards preserve source routes; owner management actions remain independent. Organization analytics now owns scoped responsive methodology/quality styling. Approved Studio shell/sidebar and backend rules remain unchanged. Controlled five-width presentation/navigation and50 shared account layout captures passed; authenticated browser acceptance remains pending.
