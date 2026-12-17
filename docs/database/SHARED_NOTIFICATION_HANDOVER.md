# Shared notification infrastructure handover — 2026-12-12

## Current contract supersedes the historical 2026-12-12 section below (2026-12-17)

See [shared integration verification](SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md) for the applied `20261216184408_shared_notification_seen_state` migration, seen/read semantics, counts, source audit and Faria handover. `POST /seen` accepts `{ids: UUID[]}` (1–50) for the presented batch. **`POST /read-all` takes no body and marks all existing unread notifications for the authenticated recipient as read and seen, across every marketplace and page.** It returns `{updated,cutoff}`. Filters, page numbers, client IDs and recipient identifiers do not constrain or authorize this global operation. Both shared UI actions use the authoritative account-wide unread count, including when the displayed page contains no unread rows. No batch-read action is retained.

The global operation uses one PostgreSQL statement: a materialized `statement_timestamp()` boundary and a recipient-scoped conditional UPDATE over its MVCC snapshot. Only visible unread rows with `created_at <= cutoff` qualify. Notifications inserted or committed after that statement's snapshot remain unread/unseen even if their producer transaction began earlier and their created_at predates the cutoff. Newly read timestamps use the returned server cutoff; prior seen timestamps and already-read rows are preserved. A repeated request with no intervening arrivals updates zero rows. Each later click starts a new operation and can include intervening arrivals.

GET items include seenAt; GET /counts returns unreadCount/unseenCount plus compatibility count. Historical read_at is preserved. Null-mode task submission/completion/price-confirmation records classify as FORGE without overriding explicit modes. Producers leave seen/read null and use a deterministic event-instance key in the existing transaction. No schema migration, privilege expansion or producer change was required for this refinement. Successful mutations refresh the shared snapshot and broadcast invalidation; failed requests retain persisted state and expose retry.

## Source and contract

`app.notification` remains the single private notification table. `recipient_user_id` references `app.app_user(id)`; `type_code` references `ref.notification_type(code)`. `read_at` is the durable read marker. `mode`, `deep_link`, `entity_type`, `entity_id`, `dedupe_key` and `created_at` are existing columns. Existing indexes cover recipient plus creation time, unread recipient rows and recipient plus mode; a partial unique index covers `(recipient_user_id,dedupe_key)` when the key is present. No schema migration or browser table grant was added in this integration.

`apps/api/NotificationEndpoints.cs` is the shared ASP.NET service. All routes require a valid bearer identity and active profile, resolve the recipient on the server, use parameterized SQL and never accept a recipient ID from the client:

| Route | Request | Response |
| --- | --- | --- |
| `GET /api/notifications` | Optional `page` 1–10000, `pageSize` 1–50, `mode` `trove`, `reuse`, `forge`, `haven`, `account` | `{items,total,page,pageSize}`; each item has `id,mode,type,title,body,entityType,entityId,href,readAt,createdAt` |
| `GET /api/notifications/unread-count` | None | `{count}` across all modes |
| `POST /api/notifications/{id}/read` | GUID path ID, no body | 204 for an owned notification, including an already-read one; 404 otherwise |
| `POST /api/notifications/read-all` | No body | `{updated,cutoff}` all existing unread rows changed for this recipient at the statement snapshot |

The list orders by `(created_at DESC,id DESC)` and uses bounded offset pagination. Query cost depends on PostgreSQL's index plan and offset; the API caps page and size. The unread query uses the partial unread index. Read updates are idempotent; SQL scopes each mutation to `recipient_user_id`.

Historical FORGE events have `mode = NULL` and `entity_type` `task`, `task_proposal` or `task_assignment`. The list derives `forge` for those existing rows, including the `mode=forge` filter, without rewriting the producer or historical table data. Other null modes display as `account`. The API returns only internal relative links and discards unsafe stored destinations. Producers should create approved internal application paths, not arbitrary user supplied URLs.

## Frontend integration

`apps/web/src/services/notifications.ts` holds a single account-scoped unread snapshot and one 25-second polling timer shared by subscribers. Polling pauses in hidden tabs and resumes on focus/visibility; a generation guard prevents an old account request from publishing into a new account. `public-shell.tsx` sets/clears the account identity. `notification-bell.tsx` renders the real unread badge and a persistent recent-items dropdown. `notifications-page.tsx` renders the paginated API records and persistent individual/all read actions. `personal-dashboard-page.tsx` uses the same persisted list for its recent notification summary. The Seller Center sidebar consumes the shared unread snapshot. Browser activity is no longer an authoritative notification feed. There is no conversion of historic local activity into persisted notifications.

## Producer instructions for FORGE and other modes

Use `app.notification` in the same business transaction when the event must be durable. Required fields: server-resolved `recipient_user_id`, approved `type_code`, concise `title` and `body`, approved `entity_type` and `entity_id`, and safe internal `deep_link`. Set `mode` to `forge`, `trove`, `reuse`, `haven` or `account` for new events. Preserve existing event codes and source relationships. For a repeatable domain event, set a deterministic recipient/event/source `dedupe_key` and use the existing unique index to prevent duplicates. A retry must not create a second notice or replace an existing read state. Verify `ref.notification_type` contains the type before relying on delivery. FORGE's `proposal_rejected` and `proposal_withdrawn` reference migration remains subject to its separate hosted-history preflight; absence of these codes means those notices are skipped by the existing producer. Do not reinterpret a proposal as completed work.

## Verification and limits

The API built with zero warnings in isolated output. Authenticated demo account requests to the new build on port 5001 returned 200 for list (7 TROVE rows), unread count (3), and empty FORGE filter; malformed mode returned 400. Anonymous list and count returned 401. Reading an already-read owned row twice returned 204 both times without changing unread state; an unknown ID returned 404. No demo notification was marked newly read and no synthetic business data was added. A headless authenticated Chrome check showed 7 persisted page rows, unread badge 3, five recent dropdown items, no page errors and no horizontal overflow at 1440px desktop or 390px mobile. The demo account has no FORGE notifications, so authenticated FORGE recipient retrieval, recipient isolation across two accounts, newly-read persistence after reauthentication and mark-all persistence still require a separate authorized account/session test. Existing hosted FORGE event records are documented in `BE_TSM_04_05_NOTIFICATION_VERIFICATION.md`; their producer was not edited here.

Port 5000 initially held an older CONFLUMIX API process. After verifying its executable path, it was stopped with the approved elevated process control and replaced by this build. Authenticated list/count reads on the restarted port 5000 returned 200 with 7 records and 3 unread. The temporary port 5001 test instance was stopped. No migration, privilege change or marketplace producer rewrite was performed.

Final service check: Next.js `localhost:3000/account/notifications` 200, ASP.NET Core `localhost:5000/health` 200, FastAPI `localhost:8000/health` 200. Ports 3000, 5000 and 8000 are listening; 5001 is free. Frontend typecheck and production build passed; lint passed with four pre-existing warnings outside this integration.

Later arrivals are excluded from the bulk read operation. Their existing independent presentation/seen acknowledgement still applies if the open dropdown or history subsequently displays them; being displayed does not mark them read.

2026-12-17 global-read acceptance passed: three-page/two-marketplace retrieval, full-recipient isolation, blocked-update concurrent arrivals (including late commit from an older transaction), reauthentication, repeat-operation idempotence, both UI entry points and two-tab synchronization. All 69 technical fixtures were removed; no schema migration or privilege change was needed. Detailed evidence is in the shared verification document.

## FORGE payment producers — 2026-12-17

The shared pipeline now accepts explicit FORGE `forge_payment_required`, `forge_payment_verified` and `forge_payment_failed` events. Transactional recipient/event deduplication and existing workroom links are used. Seen/read defaults, account-wide atomic Mark All as Read cutoff, recipient isolation, pagination and cross-tab store are unchanged. Technical payment-test notices were removed; the retained genuine acceptance task has its publisher completion notice. [Payment verification](FORGE_SHARED_PAYMENT_VERIFICATION.md).

