# BE-TSM-04/05 notification investigation - 2026-12-10

> **2026-12-12 integration update:** The historical missing shared-consumer finding below is superseded by the [shared notification handover](SHARED_NOTIFICATION_HANDOVER.md). Existing FORGE null-mode rows are now classified as `forge` on read, and the shared header/page use the persistent API. The hosted reference-code limitation and the need for authenticated FORGE recipient acceptance remain.

## Migration completion follow-up

The user authorized completing the two reference codes through the approved migration workflow. Inspection of `supabase/README.md` and `docs/database/MIGRATION_PLAN.md` requires reviewed migrations, hosted-history preflight and migration-capable access; the API role is not the migration role. This machine has no authenticated Supabase migration connector, installed/authenticated CLI, linked CLI metadata, migration credential, or configured Supabase access-token environment variable. The existing local User Secrets contain API runtime configuration only. Existing optional WSL tooling is unavailable here. Do not change the API login or grant it migration access.

Deployment remains blocked by access, not by missing user authorization. Local migration `20261209120000_forge_proposal_notification_types.sql` remains unchanged and untracked; it is a non-destructive two-code seed with a unique-code conflict guard. No hosted apply, reapply, migration repair or backfill has been performed.

### Maintainer deployment decision

Zeeshan or the configured migrator must inspect hosted history for version `20261209120000`, its name/statements where available, and the two reference rows before taking action:

| History / rows | Required next action |
| --- | --- |
| Version absent, both rows absent | Review and test the exact local migration, then apply it once through the approved migration runner; verify history and both rows afterward. |
| Version present, both rows present | Do not reapply; run postflight only. |
| Version present, one or both rows missing | Investigate drift; use a separately reviewed forward repair migration with a new version, rather than rerunning/rewriting the recorded migration. |
| Version absent, rows already present | Reconcile provenance with the maintainer; do not blindly record or replay the migration. |
| History inaccessible | Stop deployment until migration-capable access is available. |

Do not run a blanket `db push` if its preflight includes unrelated migrations. Preserve all existing code/label rows; do not delete reference types or rewrite notification history. Historical missed notifications have not been backfilled and need a separately agreed replay/deduplication policy.

### Reusable read-only pre/postflight

Actual rerun: runtime role `conflumix_api_login`; `proposal_received=2` (both unread), `proposal_selected=1` (unread); duplicate groups=0; invalid recipient/source rows=0; reference list still contains only receipt/selection; migration history denied with `42501`. Result: reference postflight BLOCKED. The verifier built and ran using isolated output without restarting the API. No new rejection/withdrawal event was triggered or verified as persisted.

`tests/backend/ForgeNotificationChecks` loads existing API User Secrets/environment configuration without printing credentials. It opens a READ ONLY transaction, reports reference codes, persisted event counts/unread counts, invalid recipient/source links and duplicate groups. It attempts history read without changing grants; `42501` is reported as blocked. Exit 2 means required reference types are still absent, not a successful postflight. It creates no business data and is not an event-generation or authenticated API isolation test.

Run from the repository root:

```powershell
dotnet run --project tests/backend/ForgeNotificationChecks/ForgeNotificationChecks.csproj
```

### Required event acceptance after deployment

Use approved publisher/solver test sessions and separate eligible test proposals. Submission must create one `proposal_received` to the task owner with a proposal source. Explicit rejection must create one `proposal_rejected` to that proposal's solver. Withdrawal must create one `proposal_withdrawn` to the task owner. Selection/acceptance must create one `proposal_selected` to the chosen solver with an assignment source, plus one rejection notice to each other pending proposal's solver. Repeated/unauthorized transition requests must fail without increasing counts. An induced notification/assignment failure should roll back the enclosing transaction in the approved isolated test environment. These mutation/concurrency tests remain pending migration access and approved authenticated test sessions; they have not been represented as passes.

The shared list/unread/mark-read dependency remains assigned for Zeeshan's coordination as described below. No external coordination channel is configured; the handoff is documented, not claimed delivered.

Branch: `feature/forge-ui-api-restoration`. Existing development preserved. Read-only hosted queries used `conflumix_api_login`; no migrations, backfills, selection replays or notification writes were performed.

## Requirements and sources

No SRS or Blueprint file was found in the repository by filename search. Their exact approved event wording cannot be independently certified from this checkout. Current references: draft TRD sections 15.4 and 27.1 describe shared in-app notifications, receipt/selection events, list/unread badge, mark-read and source links; UI/UX brief 18.4 requires meaningful read/unread presentation without false badges. Treat draft TRD as proposed guidance, not a replacement for unavailable approved specifications. Existing FORGE source additionally emits rejection and withdrawal types, and the local migration explicitly defines those reference codes. Acceptance and solver selection are one action/event here: `proposal_selected`, not two duplicate notices.

## Verified hosted records

Dashboard: https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor . Choose schema `app`, table `notification`, and filter by `id`.

| Notification ID | `type_code` | `recipient_user_id` | `entity_type` / `entity_id` |
| --- | --- | --- | --- |
| `d109a754-e77e-4727-b411-5bf0d2510821` | `proposal_received` | `a74e0f4d-b28f-43a4-bf30-7eebc2461f64` | `task_proposal` / `2834bcaf-54a5-4e35-9145-58c86bf63931` |
| `a62a426c-8da0-4f3b-828f-40b50c788c9c` | `proposal_selected` | `7edeca35-128b-401f-a2c6-92ea3259e8d9` | `task_assignment` / `ce551b4e-74cc-471d-871f-f70757fd14d4` |
| `5ff730fd-d48d-4fc3-b1cd-b841f8ec4471` | `proposal_received` | `a74e0f4d-b28f-43a4-bf30-7eebc2461f64` | `task_proposal` / `7e85a059-6076-4489-84d2-7868ed3e4ef0` |

All three `read_at` values are null. Publisher receipt links point to task-specific `/dashboard/tasks/posted/{task_id}/proposals`; the selected solver link points to `/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f`. Join checks verified each recipient against task owner or assignment solver as appropriate. Grouping by recipient/type/entity found zero duplicates in the existing proposal notification population.

Related `app.task_proposal` records: `2834bcaf-54a5-4e35-9145-58c86bf63931` is accepted for task `d8259d74-df89-4764-bb35-75e852f4744f`; `7e85a059-6076-4489-84d2-7868ed3e4ef0` is withdrawn for task `38933c64-b67e-4219-921e-5443723daa19`. Both belong to solver `7edeca35-128b-401f-a2c6-92ea3259e8d9`; both task owners are `a74e0f4d-b28f-43a4-bf30-7eebc2461f64`. There is no withdrawal notification for the withdrawn proposal and no rejected proposal in the inspected population.

## Migration and persistence findings

Local `supabase/migrations/20261209120000_forge_proposal_notification_types.sql` is an untracked development file. It inserts `proposal_withdrawn` and `proposal_rejected` into `ref.notification_type(code,label)` with `ON CONFLICT DO NOTHING`.

Hosted lookup currently contains `proposal_received` and `proposal_selected` only among `proposal_%` codes. Both new types are absent. A read of `supabase_migrations.schema_migrations` was denied with SQLSTATE `42501`, so hosted migration-history status is unknown; absence of reference rows does not prove a particular migration-history entry is absent. No migration was applied or reapplied. Zeeshan must inspect history using authorized maintainer access and reconcile reference data through the existing deployment process.

`Notify` uses a reference-type `EXISTS` guard. Missing types skip the informational notification without rolling back proposal changes. This explains missing withdrawal/rejection records separately from the frontend delivery problem. Missing-type skips currently have no retry/backfill mechanism. This limitation remains explicit; no alternate event type is substituted.

## Root causes and scoped correction

1. Receipt and selection generation/persistence work for the inspected records. The shared `services/notifications.ts` instead derives notifications from browser-local `account-activity.ts`; read markers also use localStorage. `NotificationsPage` and `PublicShell` bell both consume this service. No shared notification retrieval/mark-read API or registration was found. Therefore stored FORGE notifications never reach the page or unread badge.
2. Rejection/withdrawal reference types are absent in the hosted lookup, preventing their guarded notification inserts.
3. Selection previously rejected other pending proposals with a bulk UPDATE but generated no rejection notices. `TaskProposalEndpoints.RejectOtherPendingProposals` now uses `UPDATE ... RETURNING` in a CTE to insert one notification per changed proposal, when `proposal_rejected` exists. It uses the returned solver ID as recipient and proposal ID as source, in the existing selection transaction. Task locking and pending-only transition predicates prevent the same selection replay from re-notifying those proposals. Explicit rejection, receipt and selection still retain their existing ownership/state checks. No historic records were backfilled.

## Shared handoff for Zeeshan

Use the existing `app.notification` and `ref.notification_type` infrastructure. Implement/reconcile one shared authenticated list/unread/mark-read API, scoped exclusively to `ProfileStore.AccountId` via `recipient_user_id`. Connect the current shared notification service, page and bell to that API; derive unread from persisted `read_at`, validate local deep links and retain UI styling. Confirm the approved SRS/Blueprint contract, deployment history and missing reference codes before deployment. Test publisher/solver isolation, cross-account mark-read, repeated mark-read and event replay. No separate FORGE inbox was created. This document is a handoff; no message was sent to Zeeshan through an external service.

## Verification and limits

API build to isolated output passed with zero warnings/errors. PostgreSQL EXPLAIN (without ANALYZE) successfully planned the corrected rejection-notification CTE through the restricted role without executing writes. Live read-only checks verified record persistence, correct recipients/references, unread state, missing reference types and zero existing duplicate groups. Source inspection verified shared retrieval is absent, ownership/state checks and transaction coupling. No new event was triggered. Authenticated notification list isolation cannot be runtime-tested until the shared API exists; SQL recipient correctness alone is not an authorization test. UI delivery, mark-read persistence and rejection insertion after reference deployment remain pending. The running API was not restarted; the code correction requires the normal build/restart workflow after integration review.

## Current producer integration and compatibility - 13 December 2026

This supersedes historical missing-consumer/migration claims above. The shared retrieval API and persisted frontend are merged; all seven existing FORGE reference types are hosted. Proposal and execution producers now use explicit forge mode and deterministic source keys in their existing domain transactions. New real-helper rollback tests pass 16 assertions; controlled shared store/bell tests pass 21. No migration or historical replay was performed.

The prior broad statement that all null-mode FORGE rows classify correctly is incomplete: task_submission (6) and task_completion (2) are omitted by both shared CASE expressions. Seven proposal/assignment rows classify forge; eight execution rows classify account. The complete 15-row fingerprint is unchanged. The user explicitly withheld approval to change shared retrieval. Current shared PublicShell missing imports and local missing recharts block frontend acceptance. Full source/event/recipient/key matrix, tests, permissions and manual acceptance: [integration report](FORGE_NOTIFICATION_INTEGRATION_20261213.md). Valid-session two-account/read-state tests remain BLOCKED, not passed from SQL or markup evidence.

## Approved recovery continuation - 13 December 2026

The former no-approval/shared frontend blockers are superseded by approved source corrections: PublicShell dependencies/mobile role links restored; Recharts locked package restored; both shared fallback CASE expressions now include submissions/completions. All 15 historical rows/read states unchanged, all classify forge under the corrected source SQL; 42 mode combinations pass. Builds/typecheck/lint now pass (five prior warnings). New approved price codes are source-integrated, with 25 pure payload assertions, but the exact ref.notification_type FK blocks persistence until the prepared three-row migration is separately approved. User explicitly said not to apply it yet. No schema/history change, no unsafe alternate event type. Existing 5000 API preserved until approved deployment; new build tested only on temporary 5001. Full current event matrix/manual instructions: `FORGE_NOTIFICATION_INTEGRATION_20261213.md`, approved recovery continuation. Authenticated browser/two-account/read-state acceptance remains BLOCKED.

### FORGE hosted activation — 15 December 2026 (supersedes deployment blockers)
Approved three-code migration deployed via MCP as 20261215171445_forge_price_notification_types; local SQL renamed to match hosted version, no remote-history rewrite. All codes/defaults verified. Historical 15 notifications remain unread and full-row fingerprint afc93d105616b109b1dc0f80dcba1a54 unchanged after deployment/rollback tests. Price persistence 12, producer 16, payload 25 and classification 42 checks pass; seven frontend suites and 86 Python tests pass. Updated web/API/analytics running on 3000/5000/8000 for manual acceptance; health/database health 200. Anonymous notification routes 401; public marketplace pages 200. Browser sandboxPolicy connection failure and unavailable dedicated FORGE sessions leave signed-in cross-account/read-state/visual acceptance manual. TROVE public script is partial due Windows PowerShell unsupported SkipHttpErrorCheck; discovery/categories and negative-price probes passed separately. No academic completion inferred from manual gaps; analytical source/computation unchanged. Full evidence, current migration path, service PIDs and exact acceptance URLs: [FORGE integration report](FORGE_NOTIFICATION_INTEGRATION_20261213.md), latest approved hosted activation section (resolve from repository root).
