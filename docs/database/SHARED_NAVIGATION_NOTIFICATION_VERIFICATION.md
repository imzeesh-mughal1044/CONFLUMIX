# Shared notifications and navigation verification

Implementation window: 2026-12-16–17 (Asia/Karachi). Scope: BE-SHR-02 notification integration and navigation portions of BE-SHR-01/03/04. This does **not** complete those entire groups.

## Inspection and traceability

Read `AGENTS.md`, `CONTEXT.md`, structure, frontend/backend flow, security blueprint/tracker, PRD, TRD, UI brief, development guide, database migrations/handover, DSA and Data Science checklists. Local ignored `FOR AGENT` contains the SRS and Blueprints PDFs and Data Science Enhancement DOCX; Blueprint UI-COM-001 and USER-01/05/06/07 and existing marketplace/management pages apply. The enhancement document assigns no notification analytics requirement. Notification counts are operational state, not sales, demand, work completion or impact. Existing Python analytical responsibilities remain unchanged.

## Root cause and implemented state

The old bell consumed `read_at IS NULL`; opening it retrieved five displayed records but saved no acknowledgement. Unread history therefore kept appearing as a badge.

The private, existing `app.notification` now has nullable `seen_at`. New records start unseen/unread. Displaying a retrieved batch acknowledges its explicit IDs with server timestamps. Reading sets both timestamps; repeated updates preserve the first timestamps. Historical read records were backfilled from their unchanged `read_at`; historical unread rows remain unseen until presented. A CHECK prevents read-without-seen and a partial recipient index supports unseen retrieval. No new table/service, browser grant, runtime role expansion, Storage policy or producer rewrite was introduced.

Hosted migration `20261216184408_shared_notification_seen_state` was applied through the configured Supabase MCP, whose URL was verified as project `ddjwwkhvtcmuwkjjukbk`. Hosted history, notification columns/constraints/indexes/grants, default privileges and Storage policy inventory were inspected first. `product-media` remains private. Postflight found no read-without-seen records, no duplicate deterministic keys, and no notification SELECT privilege for `anon` or `authenticated`. The API retains its existing SELECT/INSERT/UPDATE privileges.

## API contract

All routes require bearer identity, an active server-resolved account and the existing `seller` rate limit. No recipient is accepted from clients. All SQL parameters are bound.

| Method/path | Input | Result |
| --- | --- | --- |
| GET `/api/notifications` | `page` 1–10000, `pageSize` 1–50, optional `mode` trove/reuse/forge/haven/account and `unread=true/false` | `{items,total,page,pageSize}` ordered by createdAt descending, ID descending |
| GET `/api/notifications/counts` | None | `{count,unreadCount,unseenCount}`; count remains an unread compatibility alias |
| GET `/api/notifications/unread-count` | None | Same counts response; old count semantics preserved |
| POST `/api/notifications/seen` | `{ids: UUID[]}` (1–50) | `{updated}`; recipient-scoped idempotent acknowledgement |
| POST `/api/notifications/{id}/read` | No required body | 204 for owned row, 404 for other/missing row |
| POST `/api/notifications/read-all` | No body; no recipient or filter input | `{updated,cutoff}` for all existing unread records owned by the authenticated recipient |

Items contain `id,mode,type,title,body,entityType,entityId,href,createdAt,seenAt,readAt`. The browser displays 30 recent rows; history uses 30-row pages. **Mark All as Read covers all existing unread notifications across every marketplace and page**, independent of the displayed filter/page. The bell and history buttons use the shared account-wide unread count. `POST /read-all` takes no body. Seen acknowledgement remains an explicit 1–50-ID batch. There is no separate displayed-only read action.

One atomic statement uses a materialized server `statement_timestamp()` cutoff and PostgreSQL MVCC snapshot. The UPDATE requires the authenticated recipient, `read_at IS NULL` and `created_at <= cutoff`; it sets read_at to the cutoff and fills seen_at only when absent. Already-read rows and existing seen timestamps are preserved. Inserts/commits after that snapshot are excluded even if their transaction-start timestamp is older. Later arrivals remain unread/unseen; a later explicit Mark All operation may include them. Read records stay in All history; the Unread filter naturally excludes them.

Explicit marketplace values always win. Null-mode historical task/proposal/assignment/submission/completion/price-confirmation records derive FORGE on read. Safe internal links reject external/protocol-relative, backslash, encoded separator and control-character destinations. Destination APIs continue to enforce their own record authorization.

## Synchronization

One `useSyncExternalStore` snapshot per tab/session supplies recent records, unread and unseen counts to the bell, dashboard and Seller Center. A single 25-second timer pauses in hidden tabs; focus/visibility resumes retrieval. Requests coalesce, and account-generation checks discard old responses. Account switching and logout clear records before the next user's state is displayed. BroadcastChannel carries invalidation only, never private data; each other tab independently retrieves its authenticated state. Devices synchronize through persisted state and polling.

Acknowledgement is not optimistic. Failed writes show retry and retain the backend badge. Individual selection waits for persistence before navigation. The dropdown renders all retrieved rows, marks them seen separately from read, identifies marketplaces/events, shows timestamps and loading/empty/failure states, and keeps history accessible. History requests use generation/cleanup guards against stale account/filter responses.

## Producer audit and boundaries

| Mode | Existing genuine producers preserved | Remaining boundary |
| --- | --- | --- |
| TROVE | Checkout/order placement; fulfillment/payment confirmed; provider-failure worker; order updates/cancellation; shipment/delivery; return/refund records; stock/engagement alerts | No payment/refund action exercised in this task; source audit does not claim every business event was replayed |
| Professional RELAY | Offer/counter/accept/reject; reservation creation/renewal/cancellation/expiry; order placement/status; payment lifecycle; shipment/handover; return/review | Existing state/price/payment boundaries retained |
| Community RELAY | Direct-contact listings retain their existing model | No invented WhatsApp/call/email enquiry events; no community commercial notifications added; moderation production integration remains dependent on real moderation workflow |
| FORGE | Proposal receipt/rejection/withdrawal/selection; price negotiation; assignment; submission/revision/completion | Existing transactional lifecycle guards retained; historic producers without dedupe keys are not claimed to use the shared unique-key mechanism |
| HAVEN | Shared reader accepts explicit `haven` and provides the stable contract | No persisted HAVEN event producer found in current API. Existing donor/need/claim/handover pages remain local/demo. Faria must connect genuine approved events transactionally |

The shared writer retains its partial unique `(recipient_user_id,dedupe_key)` ON CONFLICT behavior. It never resets read/seen timestamps on a duplicate. FORGE producers were not rewritten: their locked lifecycle transitions prevent repeated state changes; this is distinct from claiming every historical notification has a deterministic key.

## Navigation

`PublicShell` owns the global header, one bell, shared profile menu, marketplace identity and contextual navigation. `services/shared-navigation.ts` provides route-segment matching, contextual link definitions and personal-account destinations. RELAY seller category/account routes now retain RELAY identity instead of being classified as TROVE. More-specific contextual links win over parent prefixes (e.g. Post an Item vs My Listings).

Global actions preserve search/location, saved items, shared cart, genuine commercial orders and persisted seller eligibility. Shared profile/account navigation exposes dashboard, profile, orders, saved items, personal listings, offers, reservations, exchange activity, notifications, insights and settings. FORGE Studios retain the existing completed-role checks and workroom access through proposal/Studio records. No task/donation role is granted by navigation. The shared Orders page now explicitly links to professional RELAY order history; legacy task records remain separately labelled.

RELAY community has prominent Post an Item and My Listings actions plus the shared contextual links. Seller sidebar retains mode-specific management and adds return-to-marketplace; reservation detail links preserve the seller context. HAVEN contextual links now target implemented needs/resources/publication/dashboard/claims/matching routes. `DonationNav` is a compatibility adapter: PublicShell supplies the single contextual menu. Nonexistent `/dashboard/donations/requests`, `/handovers`, `/organization` links were removed, not replaced with invented pages.

The [140-route matrix](../SHARED_NAVIGATION_ROUTE_MATRIX.md) distinguishes literal/manual source evidence, dynamic record actions, unavailable administrative boundaries, legacy/development aliases and the HAVEN owned-resource-edit dependency. `scripts/audit_shared_navigation.py` regenerates it. Static references are not a claim of end-to-end workflow completion. No route was renamed or deleted.

## Verification evidence

- API build: passed, zero warnings/errors.
- Frontend production build: passed after correcting a file encoding issue. A typecheck attempted during build hit transient generated-file removal; rerunning after build passed.
- Frontend lint: zero errors; existing unrelated warnings are recorded in final results.
- Python: 107 tests passed, with existing Starlette/cache warnings.
- `tests/frontend/shared-notification-navigation.cjs`: passed route validity, prefix boundaries, cross-account stale-response rejection, refresh coalescing, failure preservation, hidden-tab pause, broadcast invalidation and logout clearing.
- Existing FORGE role/pricing/acceptance suites: passed, including 360 shared-header render combinations. The harness now resolves the shared navigation module and checks leaf exclusion within the Studio dropdown, allowing the newly requested contextual navigation.
- `tests/integration/shared_notifications.py`: genuine two-account API tests passed for recipient isolation, seen/unread distinction, ID-batch exclusion, idempotent seen/read/all, persisted reauthentication, legacy/explicit classification, filters, input bounds and retained history. Bounded technical fixtures were used, not fabricated production business activity.
- Authenticated Chrome initial run passed opening/reopening/refresh, new arrival, failed acknowledgement/retry and two-tab badge synchronization. Protected history was initially blocked by the sandbox's outbound Auth restriction; the task-owned frontend was restarted with authorized network access. Final browser result and cleanup postflight are recorded below.

## Faria handover and remaining dependencies

Use the existing shared writer in the domain transaction, with server-resolved recipient, approved type, explicit mode, stable event-instance dedupe key and safe internal destination. Never derive a key solely from entity ID when distinct later events are valid. Leave seen/read creation fields null. Consumer acknowledgement belongs to the shared API, not marketplace producers. Preserve task-price event codes and explicit mode values.

HAVEN still needs persisted approved event producers, real organization registration/verification and management routes, and an authorized owned-resource editing entry point once its ownership integration is ready. No claim is made that prototype donation activity is durable or physically fulfilled. Admin routes intentionally remain unavailable boundaries. No outbound message was sent to Faria; this file is the reviewable handover.

Full four-marketplace business-mutation regression is not claimed: no new payments/refunds, proposals, assignments, orders, contributions or handovers were initiated. Existing rule suites and read-only flow checks are the regression evidence. Unrelated BE-SHR work, producer redesign and payment/geographic infrastructure are out of scope.

## Manual acceptance

1. Sign in; open the bell. Its unseen badge clears for the presented batch while unread styling remains.
2. Select an update, refresh and sign in again; it stays read in All history. Try marketplace/Unread filters and page actions.
3. Keep a second tab open; a successful seen/read change refreshes it. A newly created genuine business event should increase the badge again.
4. At desktop and 390px, switch marketplaces and open account/mobile menus; find Saved Items, Cart, Orders, Notifications and Shop Manager/Start Selling.
5. In RELAY Community, open My Listings and Post an Item. Check FORGE Studios/workrooms and HAVEN's implemented destinations without assuming unfinished workflows exist.

No Git/GitHub mutation, application deployment, new payment or refund was performed. The approved hosted database migration is recorded above. Changes remain uncommitted.


## Final acceptance evidence (2026-12-17)

Authenticated Chrome completed 22 checks: persisted open/reopen/refresh and marketplace switching; new arrival; forced HTTP 503 acknowledgement with badge retained and successful retry; two-tab synchronization; individual read followed by preserved history; and four marketplaces at all five specified widths (20 route/viewport combinations). There were zero browser page errors and no horizontal document overflow. Dropdown bounds and Escape were checked at every width; screenshots were inspected at 1920px and 390px. Temporary artifacts remain ignored under `.tmp/shared-nav-*.png` and `.tmp/shared-browser-results.json`.

The rapid multi-page run plus an independent diagnostic initially exhausted the existing 60-request/minute seller budget and correctly produced error states, not zero notifications. No rate limit was weakened. Account-summary fetching now depends on the account email rather than profile-object replacement, and notification focus/mount refreshes have a five-second coalescing window; mutation/broadcast invalidation bypasses that window. Final state tests pass after this refinement.

Read-only authenticated regression returned successful responses for auth/profile, shared notification counts/history, TROVE and RELAY carts/orders, RELAY negotiations/reservations/personal listing management and FORGE owned tasks/proposals. Anonymous notification list/count returned 401. A mistyped test path `/api/tasks/proposals/mine` returned 404; the actual `/api/tasks/proposals` route was then checked. These checks performed no new purchase/payment/refund or domain lifecycle mutations.

The shared unique-key replay test returned inserted=0, retained=1 and preserved_state=true. Guarded cleanup removed the first four technical fixtures; postflight returned zero remaining fixture rows. A final dropdown-open arrival probe has its own cleanup postflight below.

API final build: zero errors/warnings. Python: 107 passed. Frontend lint: zero errors and four existing warnings in reviews-page, resource-preview, seller-dashboard-page and listing-management. Existing C# publisher/execution rules passed (13 lifecycle states; 13×4×2 execution combinations, pricing/feedback and simulated Storage safety cases). The two C# runners briefly contended for a generated build artifact and succeeded after the standard copy retry; no teammate service was stopped.

Supabase advisor findings were pre-existing/outside this slice: promotion function mutable search_path, pg_trgm in public, leaked-password protection disabled. No notification-table exposure finding was introduced. All mutations remain server-recipient-scoped.

Services are intentionally left available for the requested manual acceptance: frontend localhost:3000 (Next dev parent 12056/listener 22408), API localhost:5000 (final build PID 14608), analytics localhost:8000 (PID 19552). Web, API health, API database health and analytics health returned HTTP 200. Only task-owned service instances were started/replaced. No duplicate listeners or temporary alternate-port instances remain.


The final focused Chrome pass also verified persisted seller Shop Manager visibility, mobile Saved Items/Cart/Orders/Notifications/My Listings reachability, account-menu and drawer Escape/focus restoration, arrival while the dropdown stays open, and retained read history under FORGE/All filters. The drawer initially failed Escape when focus remained on its external trigger; a document-level Escape handler and initial drawer focus fixed it. The rerun passed all three groups. The last temporary notification was removed with exact ID/key/title guards; final hosted postflight found **zero** technical fixture notifications. Existing user notification records were never deleted or reset.

The personal dashboard now uses the shared snapshot, distinguishes unavailable notifications from empty activity and persists individual reading before following the validated destination. It no longer duplicates its own notification polling list. Existing unrelated browser-prototype dashboard metrics remain outside this integration and are not claimed to be authoritative backend analytics.

### Changed files

- `AGENTS.md`
- `apps/api/NotificationEndpoints.cs`
- `apps/web/src/app/public.css`
- `apps/web/src/components/account/notification-bell.tsx`
- `apps/web/src/components/account/notifications-page.tsx`
- `apps/web/src/components/account/orders-transactions-page.tsx`
- `apps/web/src/components/donations/donation-nav.tsx`
- `apps/web/src/components/public/personal-dashboard-page.tsx`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/components/reuse/reuse-browser.tsx`
- `apps/web/src/components/reuse/reuse-reservations-page.tsx`
- `apps/web/src/components/seller/seller-sidebar.tsx`
- `apps/web/src/services/notifications.ts`
- `apps/web/src/services/trove-commerce-api.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/TRD.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/SHARED_NOTIFICATION_HANDOVER.md`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/requirements/PRD.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `tests/frontend/forge-acceptance-regressions.cjs`
- `workflow.md`
- `apps/web/src/services/shared-navigation.ts`
- `docs/SHARED_NAVIGATION_ROUTE_MATRIX.md`
- `docs/database/SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md`
- `scripts/audit_shared_navigation.py`
- `supabase/migrations/20261216184408_shared_notification_seen_state.sql`
- `tests/frontend/shared-navigation-browser.mjs`
- `tests/frontend/shared-notification-navigation.cjs`
- `tests/integration/shared_notifications.py`

Final source production build passed after the mobile focus/Escape correction; focused lint for all changed shared components/services passed without warnings. Full lint retains only the four unrelated warnings listed above. `git diff --check` passed and documentation link targets were verified. Build-generated next-env imports were restored to the existing development configuration; no dependency/configuration change is included.

Final standalone `npm run typecheck` passed after the completed production build and development-import restoration. Final service probes again returned 200 for web, API, API database and analytics. Ports 3000/5000/8000 remain occupied only by the intended CONFLUMIX services for manual acceptance.


## Account-wide Mark All refinement — 2026-12-17

This refinement supersedes the initial displayed-batch behavior. Both buttons now invoke the bodyless global `POST /api/notifications/read-all`; there is no retained batch-specific read action. Explicit ID batches remain only for seen acknowledgement. The returned `{updated,cutoff}` describes one atomic statement, not a browser-provided list/cutoff. Global unread count controls button availability even on an empty/already-read marketplace filter or older page.

The materialized boundary evaluates `statement_timestamp()` once; the conditional UPDATE and returned count run in the same PostgreSQL snapshot. Existing unread rows for the server-resolved recipient, with `created_at <= cutoff`, become read and seen. Existing seen timestamps and already-read rows remain unchanged. Later commits/inserts are excluded by MVCC, including a transaction that started before the cutoff and commits its notification afterward. No table lock, new migration, grant, producer change, payment action or navigation change is required.

Successful actions retain the existing snapshot refresh and BroadcastChannel invalidation. Other tabs refetch under their own authenticated identity. The history filters and pagination keep their existing meaning; read records remain available. A repeated operation with no intervening arrival updates zero rows. A later explicit click creates a fresh cutoff and includes any intervening unread arrivals.

The focused authenticated test is `tests/backend/NotificationReadAllChecks`. It uses 65 bounded technical fixtures split across FORGE/HAVEN plus a different-recipient fixture. It observes a real API UPDATE blocked on a fixture row, inserts two notifications after the snapshot (one from an earlier-started producer transaction), then releases the lock. This verifies the actual HTTP endpoint and database behavior, including the case that a timestamp-only design would mishandle. Existing demo unread records are intentionally acknowledged by the global action; no historical read state is reset. Fixture rows are removed with exact prefix/ID/recipient guards after acceptance. Browser verification is `tests/frontend/notification-read-all-browser.mjs`.

Authenticated API/database result: **passed**. The global operation updated **80** existing unread rows (65 bounded fixtures plus 15 existing demo unread records), across more than two pages and both marketplace fixture classifications. The controlled overlapping inserts remained unread/unseen, including the late commit with an older created_at. Existing read timestamps remained unchanged; the other recipient’s complete notification state remained unchanged. Reauthentication preserved counts and older-page read states. No previous read state was reset.

Authenticated Chrome result: **passed**, zero page errors. From a HAVEN filter containing no unread rows, the enabled global action marked the two unread FORGE arrivals elsewhere in history. Another tab’s open bell synchronized read styling and cleared its badge. Read records survived page changes and refresh. A fresh post-action notification remained unread; the bell’s own global action then marked it read and synchronized both history and the other tab. The test verifies both UI entry points send a bodyless global request.

Later arrivals are excluded from the bulk read operation. Their existing independent presentation/seen acknowledgement still applies if the open dropdown or history subsequently displays them; being displayed does not mark them read.

Final API postflight passed: two consecutive no-arrival requests each returned updated=0; reauthentication retained zero unread/unseen; an empty unread marketplace filter and a retained older history page were correct. The complete second-recipient ID/read/seen snapshot was unchanged after both browser actions. Cleanup removed all **69** technical fixtures with exact ID/recipient/title/key guards; hosted postflight found **zero** remaining fixtures and **zero** read-without-seen rows. Account A’s 15 pre-existing unread demo records remain intentionally read; account B’s 15 original unread records remain unread. No existing notification was deleted or reset.

Refinement checks: API build passed with zero warnings/errors; frontend standalone typecheck and production build passed; full frontend lint passed with the same four unrelated warnings. Shared notification/navigation state tests passed. The new C# test project built and ran successfully; its restore reported an unavailable NuGet vulnerability-data feed in the sandbox (NU1900), rather than an application build/test failure. The initial test harness database-command assignment was corrected before the successful run. No Python analytics or navigation implementation changed in this refinement. No Git commands, payments or refunds were executed.

Final refinement service handoff: localhost:3000 (PID 22408), localhost:5000 (updated API PID 20008) and localhost:8000 (PID 19552) are listening and healthy. Web, API health, API database health and analytics health each returned HTTP 200. The earlier API PID in the initial acceptance section is historical. Existing healthy web/analytics services were reused; only the identified CONFLUMIX API was restarted. Services remain available for the project lead’s manual acceptance.

## FORGE payment integration regression — 2026-12-17

The existing workroom receives payment controls without new global navigation entries. The 140-route audit, notification/navigation store regression and FORGE lifecycle/feedback/navigation/download checks passed, including 360 navbar context/session cases. Technical provider reconciliation produced exactly one verified notice for each participant; repeated/stale results did not duplicate or downgrade. Temporary technical notices were removed. This does not claim genuine provider-originated FORGE payment delivery. [Payment evidence](FORGE_SHARED_PAYMENT_VERIFICATION.md).

