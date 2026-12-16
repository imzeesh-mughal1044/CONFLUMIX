# Shared notification infrastructure handover — 2026-12-12

## Source and contract

`app.notification` remains the single private notification table. `recipient_user_id` references `app.app_user(id)`; `type_code` references `ref.notification_type(code)`. `read_at` is the durable read marker. `mode`, `deep_link`, `entity_type`, `entity_id`, `dedupe_key` and `created_at` are existing columns. Existing indexes cover recipient plus creation time, unread recipient rows and recipient plus mode; a partial unique index covers `(recipient_user_id,dedupe_key)` when the key is present. No schema migration or browser table grant was added in this integration.

`apps/api/NotificationEndpoints.cs` is the shared ASP.NET service. All routes require a valid bearer identity and active profile, resolve the recipient on the server, use parameterized SQL and never accept a recipient ID from the client:

| Route | Request | Response |
| --- | --- | --- |
| `GET /api/notifications` | Optional `page` 1–10000, `pageSize` 1–50, `mode` `trove`, `reuse`, `forge`, `haven`, `account` | `{items,total,page,pageSize}`; each item has `id,mode,type,title,body,entityType,entityId,href,readAt,createdAt` |
| `GET /api/notifications/unread-count` | None | `{count}` across all modes |
| `POST /api/notifications/{id}/read` | GUID path ID, no body | 204 for an owned notification, including an already-read one; 404 otherwise |
| `POST /api/notifications/read-all` | No body | `{updated}` unread rows changed for this recipient only |

The list orders by `(created_at DESC,id DESC)` and uses bounded offset pagination. Query cost depends on PostgreSQL's index plan and offset; the API caps page and size. The unread query uses the partial unread index. Read updates are idempotent; SQL scopes each mutation to `recipient_user_id`.

Historical FORGE events with `mode = NULL` are classified from `task`, `task_proposal`, `task_assignment`, `task_submission` or `task_completion`. The approved 2026-12-13 correction includes submission/completion in both list projection and `mode=forge` filtering, without updating historical rows. Explicit marketplace modes always take precedence; other null modes display as `account`. Read-only tests of the source SQL classify all 15 saved historical rows correctly and preserve 42 explicit/null-mode combinations. This is controlled SQL evidence, not authenticated retrieval certification. The API returns only internal relative links and discards unsafe stored destinations.

## Frontend integration

`apps/web/src/services/notifications.ts` holds a single account-scoped unread snapshot and one 25-second polling timer shared by subscribers. Polling pauses in hidden tabs and resumes on focus/visibility; a generation guard prevents an old account request from publishing into a new account. `public-shell.tsx` sets/clears the account identity. `notification-bell.tsx` renders the real unread badge and a persistent recent-items dropdown. `notifications-page.tsx` renders the paginated API records and persistent individual/all read actions. `personal-dashboard-page.tsx` uses the same persisted list for its recent notification summary. The Seller Center sidebar consumes the shared unread snapshot. Browser activity is no longer an authoritative notification feed. There is no conversion of historic local activity into persisted notifications.

## Producer instructions for FORGE and other modes

Use `app.notification` in the same business transaction when the event must be durable. Required fields: server-resolved `recipient_user_id`, approved `type_code`, concise `title` and `body`, approved `entity_type` and `entity_id`, and safe internal `deep_link`. Set `mode` to `forge`, `trove`, `reuse`, `haven` or `account` for new events. Preserve existing event codes and source relationships. For a repeatable domain event, set a deterministic recipient/event/source `dedupe_key` and use the existing unique index to prevent duplicates. A retry must not create a second notice or replace an existing read state. Verify `ref.notification_type` contains the type before relying on delivery. FORGE's `proposal_rejected` and `proposal_withdrawn` reference migration remains subject to its separate hosted-history preflight; absence of these codes means those notices are skipped by the existing producer. Do not reinterpret a proposal as completed work.

## Verification and limits

The API built with zero warnings in isolated output. Authenticated demo account requests to the new build on port 5001 returned 200 for list (7 TROVE rows), unread count (3), and empty FORGE filter; malformed mode returned 400. Anonymous list and count returned 401. Reading an already-read owned row twice returned 204 both times without changing unread state; an unknown ID returned 404. No demo notification was marked newly read and no synthetic business data was added. A headless authenticated Chrome check showed 7 persisted page rows, unread badge 3, five recent dropdown items, no page errors and no horizontal overflow at 1440px desktop or 390px mobile. The demo account has no FORGE notifications, so authenticated FORGE recipient retrieval, recipient isolation across two accounts, newly-read persistence after reauthentication and mark-all persistence still require a separate authorized account/session test. Existing hosted FORGE event records are documented in `BE_TSM_04_05_NOTIFICATION_VERIFICATION.md`; their producer was not edited here.

Port 5000 initially held an older CONFLUMIX API process. After verifying its executable path, it was stopped with the approved elevated process control and replaced by this build. Authenticated list/count reads on the restarted port 5000 returned 200 with 7 records and 3 unread. The temporary port 5001 test instance was stopped. No migration, privilege change or marketplace producer rewrite was performed.

Final service check: Next.js `localhost:3000/account/notifications` 200, ASP.NET Core `localhost:5000/health` 200, FastAPI `localhost:8000/health` 200. Ports 3000, 5000 and 8000 are listening; 5001 is free. Frontend typecheck and production build passed; lint passed with four pre-existing warnings outside this integration.

## Approved FORGE price-event contract and recovery - 2026-12-13

The previous shared fallback/navbar approval blockers were explicitly authorized for correction. `PublicShell` restores its existing FORGE navigation imports and missing completed-role mobile drawer links using the same backend-derived policy. No navigation module, authentication service or notification UI was duplicated. The manifest/lock-declared Recharts 3.11.3 installation was restored; manifests/lockfiles and unrelated user next-env changes are preserved. Separate shared error-page base styling remains outside this approval and was not changed.

Approved price events use the existing shared writer and `mode='forge'`:

| Type | Persisted trigger / recipient | Contextual destination |
| --- | --- | --- |
| task_price_proposed | Publisher creates a pending confirmation; recipient is that proposal's solver | `/dashboard/tasks/proposals?status=pending_confirmation` |
| task_price_confirmed | Solver accepts current confirmation and final assignment exists; recipient is task publisher | `/dashboard/tasks/work/{taskId}` |
| task_price_declined | Solver declines current confirmation and proposal is withdrawn; recipient is publisher | `/dashboard/tasks/posted/{taskId}/proposals` |

`TaskProposalPricingEndpoints.NotifyPrice` reads the persisted confirmation amount, proposal currency, task, owner and solver inside the domain transaction; it validates the expected confirmation/proposal state. Confirmed notices require the assignment's exact confirmation reference. Bodies show the stored currency and two decimal places. Sources use `entity_type='task_price_confirmation'` and the existing confirmation UUID. Keys are `forge:<event-type>:task_price_confirmation:<confirmation-UUID>` under existing recipient/key uniqueness. Retries preserve one event; a later genuine confirmation identity gets a distinct key. Only successful domain transitions commit notices. A pending offer does not produce an assignment notice. The existing selected-solver assignment notice remains distinct from the new publisher-facing confirmation notice. The existing withdrawal notice on decline is preserved alongside the dedicated price-decline event; no historical notices are replayed.

Database restriction: `app.notification.type_code` has an FK to `ref.notification_type(code)`, not a free-form code field. Restricted-role preflight found all three new codes absent. The minimum additive reference migration is prepared as `20261213000000_forge_price_notification_types.sql`: three `(code,label)` inserts with ON CONFLICT DO NOTHING; no table/enum/constraint/grant/history changes. **The user explicitly instructed not to apply it yet. It has not been applied.** Supabase MCP currently fails OAuth refresh with `Failed to parse server response`; ordinary restricted DB reads remain operational.

The price-event source implementation is therefore **deployment-blocked**, not certified persistent. Until reference deployment, the new hooks fail closed before committing negotiation changes rather than bypassing the FK or silently pretending delivery. The running port-5000 API is intentionally not replaced with this reference-dependent build while deployment is withheld, preserving the existing negotiation runtime. Activate the new API only after migration approval/preflight/apply/postflight. Do not infer new-code live API acceptance from checks of the older running process.

Pure production payload tests, source-SQL classification tests and rollback producer checks are separate from valid-session acceptance. Browser initialization remains blocked by `codex/sandbox-state-meta: missing field sandboxPolicy`; no dedicated FORGE test credentials exist. The full recovery results, manual two-account/read-state checklist and latest readiness are in [FORGE integration report](FORGE_NOTIFICATION_INTEGRATION_20261213.md). No new price event, payment or refund was initiated on genuine hosted records.


## Approved deployment checkpoint ? 14 December 2026

Zeeshan Ahmad has now explicitly approved the prepared three-code price-event reference migration, superseding the earlier withheld-approval note. Deployment itself has **not occurred**: both MCP project/history calls return `MCP authentication required. Reconnect to continue using this server.` The existing connection needs reauthentication; no replacement configuration or credentials were used. Hosted history/project identity and local/hosted version alignment remain unverified, so no migration was applied and port-5000 API was not restarted. Restricted read-only preflight confirms the three codes absent and all 15 historical task notification rows/read states retain fingerprint `afc93d105616b109b1dc0f80dcba1a54`. Source classification, 25 payload contracts, 16 rollback producer assertions, API builds and 86 Python tests pass. New negotiated-price persistence/activation remains BLOCKED, not passed. Complete results and the authorized resume sequence are in the latest activation-attempt section of FORGE_NOTIFICATION_INTEGRATION_20261213.md. Retain authorization; resume preflight after reconnect without asking again for migration approval.


### Codex restart checkpoint ? 14 December 2026

CLI OAuth registration is visible for the correct project, but this conversation's MCP SQL/project/history calls still require authentication. User will restart Codex; all database deployment/updated API activation is paused until successful read-only MCP connectivity. Existing approval and prepared migration are preserved; no migration/history repair/API restart occurred. Latest restricted read-only check confirms all three codes absent and the 15 historical notifications/read states unchanged. All three services remain healthy. Resume from the restart handover in FORGE_NOTIFICATION_INTEGRATION_20261213.md without repeating approval or applying any unrelated migration.


### Restart recheck ? 15 December 2026

This session exposes no Supabase MCP tools, although read-only CLI/config metadata still shows the correct enabled OAuth registration. Current project/SQL/history/migration access is unverified; no current initialization error is available. Approved migration and all implementation work remain preserved, with no database changes or updated API activation. Current 3000/5000/8000 service probes failed and no listeners were found; previous healthy-service evidence is historical. Latest source matches the passing frontend/API candidates. See the restart recheck in FORGE_NOTIFICATION_INTEGRATION_20261213.md for the required /mcp-status next step and unchanged deployment gates.

### FORGE hosted activation � 15 December 2026 (supersedes deployment blockers)
Approved three-code migration deployed via MCP as 20261215171445_forge_price_notification_types; local SQL renamed to match hosted version, no remote-history rewrite. All codes/defaults verified. Historical 15 notifications remain unread and full-row fingerprint afc93d105616b109b1dc0f80dcba1a54 unchanged after deployment/rollback tests. Price persistence 12, producer 16, payload 25 and classification 42 checks pass; seven frontend suites and 86 Python tests pass. Updated web/API/analytics running on 3000/5000/8000 for manual acceptance; health/database health 200. Anonymous notification routes 401; public marketplace pages 200. Browser sandboxPolicy connection failure and unavailable dedicated FORGE sessions leave signed-in cross-account/read-state/visual acceptance manual. TROVE public script is partial due Windows PowerShell unsupported SkipHttpErrorCheck; discovery/categories and negative-price probes passed separately. No academic completion inferred from manual gaps; analytical source/computation unchanged. Full evidence, current migration path, service PIDs and exact acceptance URLs: [FORGE integration report](FORGE_NOTIFICATION_INTEGRATION_20261213.md), latest approved hosted activation section (resolve from repository root).
