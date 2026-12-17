# FORGE shared notification integration - 13 December 2026

> Latest status: the **Approved recovery continuation** section at the end supersedes the initial shared-source approval and frontend failure findings. Navigation/dependency recovery and source classification are verified. Price-event deployment remains withheld by the user; full authenticated acceptance is still blocked. Earlier sections remain dated evidence, not the current build status.

## 1. Executive summary

**PARTIAL: FORGE-owned producers are integrated and automated producer checks pass; complete acceptance is BLOCKED.** New supported FORGE events use the existing private notification table and shared writer with explicit `mode='forge'` and deterministic deduplication keys. Existing events and domain transactions are preserved. No shared retrieval/frontend implementation, migration, reference code, payment or HAVEN workflow was introduced.

Shared fallback and shared navbar corrections were explicitly withheld by the user pending Zeeshan's approval. The current frontend fails typecheck/lint/build and `/tasks` returns 500. Authenticated acceptance is additionally blocked by browser initialization and unavailable approved test credentials. These results must not be described as a successful full integration.

## 2. Repository and environment

Read-only Git confirmed `feature/forge-notification-integration`; initial working tree had only the user's existing `apps/web/next-env.d.ts` modification. Its original SHA-256 still matches after checks and dev startup. Shared notification API/client/bell/page/PublicShell source hashes also remain unchanged.

Inspected current AGENTS/CONTEXT, structure/flows/DEVELOPMENT/security/DSA records, shared notification/payment handovers, FORGE group reports and the previously extracted approved private SRS/Blueprint/Data Science references. SRS 8.6-8.13 establishes relevant proposal, assignment, execution, delivery, completion and dashboard context; 8.15 preserves shared marketplace identity. No approved specification was modified. An example event in the implementation prompt is not treated as automatic approval for an undefined reference type or future workflow.

Existing local services were absent at the initial ownership check. Updated API, analytics and web were started for verification on 5000, 8000 and 3000. No unrelated process was terminated. Actual health and final status are recorded below. Credentials, access tokens and private participant identifiers are not included in this report.

## 3. Shared infrastructure reused

- `apps/api/NotificationEndpoints.cs`: authenticated recipient-scoped retrieval/read management and transactional `Add` writer.
- `app.notification`: existing recipient/type/source/link/read marker, marketplace mode and partial unique recipient/dedupe index; no parallel table.
- `apps/web/src/services/trove-commerce-api.ts`: persisted notification request/response functions.
- `apps/web/src/services/notifications.ts`: shared account-scoped unread snapshot, single 25-second poller, hidden-tab pause and stale-account generation guard.
- Existing account notification bell/dropdown/page, personal dashboard and Seller Center consumers. These shared files were inspected/tested, not edited.

Actual API contracts:

| Endpoint | Request / response |
| --- | --- |
| `GET /api/notifications` | Optional page 1-10000, pageSize 1-50 and mode; returns `{items,total,page,pageSize}`. Items include id, mode, type, title, body, entityType, entityId, href, readAt and createdAt. |
| `GET /api/notifications/unread-count` | `{count}` for all unread records belonging to the authenticated recipient. |
| `POST /api/notifications/{id}/read` | No body; 204 for owned/already-read record, 404 for an absent or foreign record. |
| `POST /api/notifications/read-all` | No body; `{updated}` for this recipient across modes, not just the displayed filter. |

## 4. Existing FORGE compatibility

Hosted Supabase inspection confirmed all seven current FORGE reference types exist and browser roles have no app schema usage or notification SELECT. The 15 saved FORGE records still have null mode and dedupe keys:

| Entity | Records | Current shared read classification | Status |
| --- | ---: | --- | --- |
| task_proposal | 4 | forge | PASS |
| task_assignment | 3 | forge | PASS |
| task_submission | 6 | account | FAIL |
| task_completion | 2 | account | FAIL |

Both CASE expressions in `NotificationEndpoints.List` currently recognize only task, task_proposal and task_assignment. Eight saved records remain visible in the unfiltered recipient list and contribute to the recipient's unread total when unread, but are omitted by the FORGE filter and labelled Account. Their saved internal workroom destinations remain intact; opening a destination still requires its own marketplace authorization.

Proposed shared correction: add task_submission/task_completion to both existing fallback expressions (or a single equivalent reused expression). This does not require rewriting history. **No approval was given; the shared source is unchanged.** A before/after fingerprint over all 15 complete rows, including read state/content/IDs, matched. No deletion, recreation, replay, backfill or historical read-state update occurred.

## 5. Producer corrections

`TaskProposalEndpoints.Notify` retains the controlled-type existence check and now calls the existing `NotificationEndpoints.Add` with FORGE mode and key `forge:<type>:<entity-type>:<source-UUID>`. The recipient participates in the existing unique index, so the same source event can be delivered once to each intended recipient. Duplicate attempts do not replace IDs, timestamps, content or existing read state.

Automatic competitor rejection remains set-based `UPDATE ... RETURNING` / `INSERT ... SELECT` in the selection transaction. It sets the same mode/key convention and existing partial-index conflict handling. Only proposals actually transitioned from pending/pending_confirmation generate notices. Direct rejection and automatic rejection share a source key rather than creating separate duplicate notices.

`TaskExecutionEndpoints.NotifyExecution` is a FORGE-owned wrapper around the same shared writer, called only after the existing permission/lifecycle/version/domain/activity checks. Submission, resubmission, revision and completion messages now describe the actual action. Distinct submission UUIDs preserve separate revised-deliverable notices. Repeated calls with the same recipient/type/source preserve one notice. Missing optional controlled types retain the previous skip/log behavior without bypassing reference integrity.

All writes remain in the original business transaction. No read endpoint, bell, page, poller or shared notification contract changed.

## 6. Newly completed events and reference limitations

No new event taxonomy was invented. Existing seven reference types and their business triggers were preserved and brought into alignment with shared persistence conventions. Price-decline withdrawal and final assignment confirmation automatically use the corrected existing proposal helper.

There is no distinct approved reference code for a newly proposed final-price confirmation or a separate publisher-facing acceptance confirmation. These are actionable existing operations, but choosing their event taxonomy requires Zeeshan's shared-contract decision and, if new types are selected, a separately approved migration. Existing proposal-selected was not repurposed to falsely claim that a pending offer already created an assignment. Pending offers remain accessible through existing Studio/proposal screens independently of notifications.

## 7. Event coverage matrix

Verification labels: PASS = specifically exercised evidence; PARTIAL = implementation inspected/producer tested but authenticated operation not replayed; BLOCKED = missing approval/authentication; NOT TESTED = no runtime exercise. P = `TaskProposalEndpoints.cs`, F = `TaskProposalPricingEndpoints.cs`, E = `TaskExecutionEndpoints.cs`. Every implemented row below uses mode forge and the deterministic recipient/type/entity/source partial unique index in its domain transaction.

| Event | Genuine trigger | Recipient | Source | Dedupe source | Implementation | Verification |
| --- | --- | --- | --- | --- | --- | --- |
| Proposal submitted/received | Successful submitted proposal insert | Publisher | P Submit/Notify | proposal_received + proposal UUID | Implemented; one owner notice, no invented self-receipt | PASS helper persistence/repeat/recipient; authenticated submit NOT TESTED |
| Proposal rejected | Publisher rejection or another confirmed selection rejects competing pending proposal | Relevant solver | P Resolve/RejectOtherPendingProposals | proposal_rejected + proposal UUID | Implemented | PASS direct-key conflict + production competitor rejection/selection rollback tests |
| Proposal withdrawn | Eligible solver withdrawal | Publisher | P Withdraw/Notify | proposal_withdrawn + proposal UUID | Implemented | PASS writer repeat/rollback; authenticated withdrawal NOT TESTED |
| Final compensation proposed | Pending confirmation is persisted | Intended solver | P Resolve | Dedicated reference contract not defined | BLOCKED shared type decision; no new code | NOT TESTED; existing Studio visibility preserved |
| Final compensation declined | Solver declines current confirmation; proposal becomes withdrawn | Publisher | F ConfirmPrice -> P Notify | proposal_withdrawn + proposal UUID | Existing notice preserved, now mode/key aligned | PARTIAL writer verified; authenticated decline NOT TESTED |
| Final compensation accepted | Solver accepts current confirmation and assignment finalizes | Solver receives existing assignment notice; separate owner receipt undefined | F ConfirmPrice/FinalizeSelection | proposal_selected + assignment UUID | Existing selected-solver notice implemented; additional owner notification BLOCKED pending contract | PASS production finalization helper; authenticated confirmation NOT TESTED |
| Proposal accepted / solver selected / assignment available | Unchanged exact-price selection or accepted final confirmation commits assignment | Selected solver | F FinalizeSelection | proposal_selected + assignment UUID | One existing contextual notice covers the same assignment event | PASS selection source/recipient/mode/key; authenticated flow NOT TESTED |
| Work started / progress / minor collaboration | Successful workroom action/activity | None added | E Change | Not applicable | Recorded activity preserved; no evidence requiring a notice for every minor update | Source inspection; no unsolicited event added |
| Deliverable submitted | New versioned submission | Publisher | E Change/NotifyExecution | submission_received + submission UUID | Implemented | PASS actual writer repeat/mode/key/link; authenticated operation NOT TESTED |
| Revision requested | Submitted work marked revision_requested and revision saved | Solver | E Change/NotifyExecution | revision_requested + reviewed submission UUID | Implemented | PASS actual writer; authenticated operation NOT TESTED |
| Deliverable resubmitted | New submission UUID after revision | Publisher | E Change/NotifyExecution | submission_received + new submission UUID | Implemented, distinct from prior submission | PASS actual writer with distinct source; authenticated operation NOT TESTED |
| Deliverable accepted / task completed | Atomic publisher completion, assignment/proposal updates and feedback | Solver | E Change/NotifyExecution | task_completed + completion UUID | One completion notice covers the accepted delivery | PASS actual writer; full authenticated completion NOT TESTED |
| Cancellation / feedback-specific notice | Existing domain operation; dedicated notification contract undefined | To be approved | E | To be approved | Existing activity/feedback retained; no unsupported type introduced | NOT TESTED / pending requirement disposition |
| Payment updates | No FORGE payment operation enabled | To be defined | Future payment group | Domain payment event | Deferred; no payment work performed | BLOCKED by approved payment-domain dependency |

The helper tests exercise the actual production writers and selection/competitor transition in rolled-back fixtures. They are not proof of HTTP authentication, an entire workroom lifecycle or browser rendering.

## 8. Genuine recipient retrieval

**BLOCKED for authenticated HTTP acceptance.** The user confirmed there is no dedicated approved publisher/solver test-account configuration and normally signs in manually. No passwords/tokens were requested in chat, extracted from browser storage, fabricated or bypassed. Hosted records and recipient relationships were inspected separately; those are SQL evidence, not successful authenticated retrieval.

## 9. Bell, dropdown, page and dashboard

**PASS (controlled regression), BLOCKED (authenticated browser).** Twenty-one assertions exercise the actual shared unread-store and bell rendering with controlled fixtures: one poller for multiple subscribers, no overlapping count request, hidden-tab pause, generation-safe account switching, logout reset, count refresh, persisted-item markup and safe contextual link rendering. No shared component was edited.

Actual browser initialization again failed with `Mcp error -32602: js: codex/sandbox-state-meta: missing field sandboxPolicy`. The current shared navbar source also fails independently: it references useForgeNavigationState, forgeStudioLinks, ForgeNavigationContext and forgeNavigationIsActive without imports. Their existing modules remain present. Required correction is import restoration, not a new navbar; Zeeshan's approval was requested and withheld. No independent change was made.

## 10. Unread and read-state persistence

**PASS:** duplicate producer calls preserve a fixture notification's ID, creation timestamp and previously set read state inside a rolled-back transaction. Controlled store tests reflect count changes without reusing another account's response.

**BLOCKED:** genuine individual read, mark-all, refresh/logout/relogin persistence. Existing users' historical read markers were preserved. Mark-all is intentionally across all modes; do not test it on valuable genuine history merely to obtain a passing result.

## 11. Two-account security

**PASS:** all five anonymous list/count/FORGE-filter/read/read-all probes returned 401; API resolves recipient from validated identity, never a client recipient ID; SQL remains parameterized and browser table grants remain absent. Controlled stale-account response suppression passed.

**BLOCKED:** two signed-in accounts retrieving their own records, foreign read mutation rejection, actual per-recipient counts and mark-all isolation. These require the user's approved manual sessions after shared frontend blockers are fixed. No fake principal was used to label a test authenticated.

## 12. Transactional and persistence verification

`tests/backend/TaskExecutionRules.Tests/ForgeNotificationIntegrationChecks.cs` invokes the real private FORGE notification/finalization helpers using the actual restricted runtime role and three existing active identities, with isolated task/proposal IDs inside one transaction. Sixteen assertions cover receipt dedupe, exact recipient/mode/key, read-state preservation, withdrawal rollback, missing-reference skip, assignment notice, competitor rejection, direct/automatic conflict dedupe, submission/revision/resubmission/completion keys and internal links, unrelated-recipient absence and final cleanup by rollback. Postflight SELECTs verify no fixture task or source notifications remain. No accounts were created and no delete/commit was issued.

**PASS** for these producer/SQL boundaries; unauthorized HTTP probes also produced no notices. The test does not claim to replay every lifecycle validator or real concurrent authenticated request. All 15 genuine FORGE rows remained byte-equivalent under a deterministic aggregate fingerprint.

## 13. HAVEN status

**BLOCKED/DEFERRED by missing authoritative business operations, not a new notification-system requirement.** Current HAVEN services and handover UI use fixture/demo records; no HAVEN backend producer endpoints were found. Resource/need matching, contribution, claims/approval/rejection, allocation, collection, physical handover/tracking/completion and financial updates must emit notifications only when their approved backend operations exist. Existing claim_submitted/approved/rejected reference types can be reused where semantically correct; other event types require shared coordination. Nothing is emitted from demo transitions or analytical reads. Existing physical handover schema is not proof of a completed backend workflow.

## 14. Fresh build and regression results

| Check | Result |
| --- | --- |
| Isolated current API build, `dotnet build tmp/forge-final-audit-20261212/isolated/apps/api/Conflumix.Api.csproj --no-restore -v minimal` | PASS, 0 warnings/errors. Current merged API sources and project copied; existing package cache used. |
| Execution console project `--notifications` | PASS, 16 rollback assertions. A test nullable-context warning was corrected; rerun passed. |
| Existing execution console rules | PASS, 104 task/assignment/role combinations, optional feedback, participant/safe-link rules; simulated private Storage 5 path/key + 2 response + 7 failure/size cases. |
| `node tests/frontend/forge-notification-integration.cjs` | PASS, 21 controlled store/bell assertions. |
| `forge-pricing-regressions.cjs`, `forge-role-navigation.cjs` | PASS, 45 pricing assertions and four-role/save/focus/session controlled cases. |
| `forge-acceptance-regressions.cjs` | PARTIAL/FAIL: initial analytics, workroom and feedback render checks pass; existing PublicShell test loader does not resolve the newly merged notification-bell alias and aborts. No assertions weakened. |
| `npm.cmd --prefix apps/web run typecheck` | FAIL, 16 errors: missing shared navbar symbols plus missing recharts/types and resulting RELAY implicit-any errors. |
| `npm.cmd --prefix apps/web run lint` | FAIL, 1 shared PublicShell jsx-no-undef error and 5 existing unrelated warnings. |
| Isolated current frontend `npm.cmd run build` | FAIL: cannot resolve recharts from RELAY analytics. Manifest/lock already declare 3.11.3; local package is absent. No dependency reinstall, lockfile or shared source changes made. |
| API /health and /health/db | PASS, both 200. |
| Shared notification routes without authentication | PASS, list/count/forge filter and both read POST routes return 401. |
| FastAPI /health | PASS, 200; no analytics implementation changed. |
| Frontend /tasks | FAIL, 500 with the shared navbar blocker. |
| Guest /account/notifications | PASS, 307 authentication redirect; not authenticated page acceptance. |

The production candidate uses isolated one-worker/cache/memory settings; application configuration is unchanged. Free space was checked before verification (approximately 5.28 GiB). No previously successful build result is substituted for this checkout's failures.

## 15. Changed files and purposes

Production (FORGE-owned only):

- `apps/api/TaskProposalEndpoints.cs`: proposal helper and set-based competing rejection mode/key/shared-writer integration.
- `apps/api/TaskExecutionEndpoints.cs`: execution wrapper, mode/key/shared writer and contextual messages.

Tests:

- `tests/backend/TaskExecutionRules.Tests/Program.cs`: --notifications dispatch.
- `tests/backend/TaskExecutionRules.Tests/ForgeNotificationIntegrationChecks.cs`: actual-role production-helper rollback verification.
- `tests/frontend/forge-notification-integration.cjs`: controlled shared-consumer regression without shared source edits.

No `TaskProposalPricingEndpoints.cs` edit was needed: its calls reuse the corrected proposal helper. No frontend production file was changed. The pre-existing next-env.d.ts modification belongs to the user and remains unchanged.

## 16. Technical documentation and academic checkpoints

This report and dated updates in structure/frontend/backend flows, FORGE notification verification, security tracker/document, DSA implementation, Data Science checklist and workflow record the current evidence. Shared handover contracts are not rewritten as if approved changes had occurred.

DSA: deterministic source-key construction and set-based changed-row processing; actual SQL cost depends on indexes/plans, not fabricated ranking. Database: partial uniqueness and transaction rollback. Software Engineering: existing contracts, lifecycle/recipient invariants and regression boundaries. Networks: JWT REST, bounded shared polling and internal service checks. Security: account scoping, safe links, private tables and credential protection. Data Science: no new chart requirement applies to notification transport; existing FORGE analytical calculations were preserved, and no notification count was relabelled as demand, work completion or payment.

## 17. Shared defects requiring Zeeshan

1. Extend the null-mode reader CASE in both SELECT and filter to task_submission/task_completion. Eight saved records are affected. No historical update is required; no approval was given.
2. Restore the missing existing FORGE navigation imports in PublicShell. Current code cannot typecheck or render `/tasks`; no approval was given.
3. Restore the manifest/lock-declared local recharts dependency and recheck RELAY typing/build. No package versions were changed here.
4. Decide reference types/semantics for actionable price-proposal and any separate accepted-price/publisher/cancellation notices before approving additional events or migrations.
5. Refresh the legacy PublicShell regression harness for merged shared notification imports without hiding application source errors.

## 18. Outstanding limitations

No real publisher/solver session is available to the agent; browser sandboxPolicy error persists; shared frontend build/runtime blockers remain. Genuine reads/read-all/logout/relogin/two-account UI/mobile acceptance and authenticated new-event generation are BLOCKED/NOT TESTED. Payment notifications are deferred to implemented payment operations. No migration, shared approval, production deployment or full acceptance is implied by producer tests.

## 19. Readiness

**PARTIAL implementation; NOT READY for complete notification acceptance.** The approved producer correction is reviewable and tested; shared historical classification, frontend build/runtime and authenticated/manual acceptance remain unresolved. The seven supported event types do not certify every optional notification in the prompt as implemented.

## 20. Manual acceptance and next steps

After Zeeshan approves/fixes the shared blockers:

1. Open [FORGE publisher Studio](http://localhost:3000/dashboard/tasks/publisher) and [Solver Studio](http://localhost:3000/dashboard/tasks/solver) in separate normal/Incognito sessions using existing accounts. Open [Notifications](http://localhost:3000/account/notifications) from the header bell. Check only the signed-in recipient's records, matching badge and five recent dropdown items.
2. On the notification page, compare All, FORGE and Account filters. Before the fallback fix, expect the documented eight historical submission/completion records under Account; after the approved read correction, expect them under FORGE without new IDs, changed content or changed read markers.
3. Open a genuine task/workroom link from each notification. A different nonparticipant must still receive the marketplace's denial/unavailable result. Do not bypass guards using a copied URL.
4. Check unread count against that account's actual unread rows using authorized SQL Editor access. Read an already-read owned row twice: both should succeed without count change. For a newly-read persistence check, intentionally choose only an approved expendable notification; refresh, log out and sign back in, then confirm readAt/badge remains correct.
5. Do not use Mark All on important genuine history. With a separately approved bounded test account/history, record both users' initial counts, mark all for A, then verify B's records/count/read states are unchanged after switching sessions. Global Mark All includes every mode for A.
6. In Developer Tools, an authorized request for A must never list B's records. With B's existing test notification ID, A's POST /api/notifications/{id}/read must return 404 and leave B unchanged. Never paste Authorization headers or tokens into chat.
7. Use approved disposable business fixtures or existing safe pending work only: submit, reject/withdraw, confirm/select, submit/revise/resubmit/complete; verify exactly one appropriate recipient notice per successful event, forge mode, deterministic non-null key and correct internal destination. Repeated/stale/unauthorized operations must not add notices. Do not replay terminal historical work just to populate a test matrix.
8. Rerun typecheck, lint, production build, the shared/ FORGE regressions and authenticated acceptance after the shared fixes. Record actual outcomes rather than replacing BLOCKED entries with assumptions.

API reference URLs: [health](http://localhost:5000/health), [database health](http://localhost:5000/health/db), [analytics health](http://localhost:8000/health). Notification APIs require the application's bearer session; typing their URL into an unauthenticated browser address bar does not provide it.

No Git write/remote operation, migration, historical notification modification, payment, credential change, academic specification edit or unrelated marketplace change was performed. The user explicitly declined both shared-source approval requests; those files remain unchanged.

### Final file inventory and service postflight

Documentation changed: `docs/database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`, `docs/database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md`, `docs/structure.md`, `docs/frontend-flow.md`, `docs/backend-flow.md`, `docs/CONFLUMIX_SECURITY.md`, `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`, `docs/DSA_IMPLEMENTATION.md`, `docs/data-science/IMPLEMENTATION_CHECKLIST.md`, `workflow.md`. Together with the two producer files and three test files listed above, this is 15 task-owned files. The separate pre-existing next-env.d.ts change is not part of this task's implementation.

Final protected-source/next-env hash comparison: PASS, no differences. Services left running for manual follow-up: web port 3000 PID 16732 (listener active, /tasks 500 from documented shared source defect), API port 5000 PID 15996 (health/database 200), analytics port 8000 PID 7672 (health 200). No other processes were stopped. Resolve shared frontend blockers before claiming successful visual acceptance.

## Approved recovery continuation - 13 December 2026

### 1. Executive summary

**Frontend recovery: PASS. Historical source classification: PASS. Price-event source implementation: PASS at build/payload level, BLOCKED for deployment and persistent acceptance. Overall: PARTIAL; not full acceptance ready.** Zeeshan's new prompt approved the missing imports, locked dependency restoration, historical fallback and three dedicated price event types. A separate reference migration was prepared, but the user explicitly answered **Do not apply the migration yet**. No migration was applied.

### 2. Previous work preserved

The existing FORGE explicit-mode/shared-writer/deterministic-key producer work remains in TaskProposalEndpoints and TaskExecutionEndpoints. Existing 16 rollback assertions and 21 controlled store/bell assertions still pass. No previous event, Studio, onboarding, task, proposal, workroom, file, feedback or analytical component was replaced. The user's unrelated next-env.d.ts modification is byte-identical to the recovery baseline; its existing working-tree diff is not a new task change.

### 3. Historical classification correction

Both existing shared SQL CASE expressions now recognize null-mode task_submission and task_completion alongside task/task_proposal/task_assignment. Explicit mode remains authoritative. There is no history rewrite, new retrieval route or frontend-specific fallback store. Marketplace filtering and projection use identical expressions.

### 4. Verification of the 15 historical records

A read-only test extracts the actual CASE expressions from NotificationEndpoints.cs and executes them against the existing private records. All 15 saved null-mode/null-key rows classify forge: proposals 4, assignments 3, submissions 6 and completions 2. Forty-two explicit/null-mode and cross-marketplace fixture combinations pass, including preservation of explicit trove/reuse/haven/account values. This is **PASS controlled SQL**, not authenticated recipient API acceptance.

### 5. Historical read-state preservation

Before/after deterministic fingerprints over all 15 complete notification rows match. Count, content, IDs, links, timestamps and read markers were not changed. The corrected reader derives classification without backfill. No old notification was deleted, duplicated, recreated or marked read.

### 6. Approved price events: source implementation

- `task_price_proposed`: after the publisher saves a pending confirmation, notify that proposal's solver. The saved confirmation UUID returned by INSERT supplies the source identity. Read amount/currency from the saved confirmation/proposal; link to pending confirmations in My Proposals. Do not create an assignment notice here.
- `task_price_confirmed`: after the selected solver accepts and FinalizeSelection successfully creates the assignment, notify the publisher. The read predicate requires the assignment's exact price_confirmation_id/proposal/task relationship before a notice is possible. Link to that task's workroom.
- `task_price_declined`: after the solver declines and the proposal becomes withdrawn, notify the publisher and link to owner proposal review. The existing proposal-withdrawn notice remains preserved; the dedicated price-declined notice records the distinct price decision. Neither is a duplicate retry of the same type/source.

`NotifyPrice` reads recipients, amount, currency, task/title and expected confirmation/proposal state in the original transaction. `BuildPriceNotice` formats the actual currency and two decimal places. Shared NotificationEndpoints.Add handles persistence, forge mode and existing recipient/key uniqueness. Keys are `forge:<event-type>:task_price_confirmation:<confirmation-UUID>`. Repeating the same event has the same key; another persisted confirmation has a different key. Assignment notices remain for the solver, while the new price-confirmed notice is for the publisher, avoiding a duplicate same-recipient assignment notice.

The reference contract must be deployed first. If missing, the source hooks return a meaningful 503 before transaction commit; pending offers, assignments and companion notices all roll back. They do not bypass the FK or silently report notification delivery. The running 5000 API was not replaced with this reference-dependent build while approval is withheld, preserving existing price operations.

### 7. Current complete event matrix

P=TaskProposalEndpoints.cs, F=TaskProposalPricingEndpoints.cs, E=TaskExecutionEndpoints.cs. Every implemented notification uses mode forge; keys include type/entity/source UUID under recipient-scoped uniqueness.

| Event | Trigger / recipient | Source / dedupe identity | Implementation | Verification |
| --- | --- | --- | --- | --- |
| Proposal submitted/received | Successful submission / publisher | P / proposal_received + proposal UUID | Existing producer preserved | PASS rollback helper; genuine authenticated submit NOT TESTED |
| Proposal rejected | Owner rejection or selected competitor rejection / rejected solver | P / proposal_rejected + proposal UUID | Preserved; direct and set-based paths share key | PASS rollback selection/competitor/direct dedupe |
| Proposal withdrawn | Eligible withdrawal / publisher | P / proposal_withdrawn + proposal UUID | Preserved | PASS rollback helper |
| task_price_proposed | Saved pending negotiated/changed-price confirmation / solver | P -> F NotifyPrice / confirmation UUID | Implemented source; catalog deployment withheld | PASS pure payload; persistence BLOCKED |
| task_price_confirmed | Accepted confirmation plus exact assignment / publisher | F / confirmation UUID | Implemented source; catalog deployment withheld | PASS pure payload; persistence BLOCKED |
| task_price_declined | Declined confirmation plus withdrawn proposal / publisher | F / confirmation UUID | Implemented source; catalog deployment withheld | PASS pure payload; persistence BLOCKED |
| Proposal accepted / solver selected / assignment available | Exact-price agreement or successful confirmation / solver | F FinalizeSelection / assignment UUID | Existing one assignment notice preserved | PASS existing finalization helper; authenticated workflow NOT TESTED |
| Work start / minor progress / collaboration | Successful authorized recorded activity | E / activity history | Preserved; no unnecessary new notices | Source/rule PASS; browser NOT TESTED |
| Deliverable submitted | New submitted version / publisher | E / submission UUID | Preserved | PASS rollback writer, state rules |
| Revision requested | Valid submitted work revision / solver | E / reviewed submission UUID | Preserved | PASS rollback writer, state rules |
| Deliverable resubmitted | New version after revision / publisher | E / new submission UUID | Preserved | PASS distinct-source rollback writer |
| Deliverable accepted / task completed | Atomic publisher completion/feedback / solver | E / completion UUID | Existing completion notice preserved | PASS rollback writer/rules; authenticated operation NOT TESTED |
| Cancellation or feedback-specific notifications | Dedicated taxonomy outside these three approved events | Future approved contract | Existing activity/reviews retained; no new event invented | NOT TESTED / deferred |
| FORGE/HAVEN payment updates | Approved payment operation not implemented | Future domain contract | Deferred; no payment/refund initiated | BLOCKED dependency |
| HAVEN claims/allocation/scheduling/handover | Authoritative backend operation required | Existing shared infrastructure when group implemented | Demo operations do not emit genuine notices | Deferred / NOT TESTED |

### 8. Database compatibility and migration status

The exact restriction is `app.notification.notification_type_code_fkey`: type_code references `ref.notification_type(code)` ON DELETE RESTRICT. Ref rows require code and label; generated UUID, default_in_app=true and default_email=false already exist. All three new codes are absent. No enum alteration, table change, privilege grant or historical update is needed.

Prepared **unapplied** file: `supabase/migrations/20261213000000_forge_price_notification_types.sql`. It inserts only the three approved code/label pairs with ON CONFLICT DO NOTHING, preserving existing rows/defaults. Its preparation is authorized; deployment approval was explicitly withheld. Do not include it in a blanket migration push. Supabase MCP currently reports `OAuth token refresh failed: Failed to parse server response`; no credential/configuration change or OAuth bypass was attempted. Restricted-role, read-only preflight confirmed the live contract and history independently; that is not migration authority.

### 9. Navigation restoration

Restored existing ForgeNavigationContext/useForgeNavigationState and forgeStudioLinks/forgeNavigationIsActive imports in PublicShell. No module was recreated. A controlled regression then exposed the merged mobile drawer's missing completed-role Studio entries; those links were restored using the same existing policy/active predicate, without adding CSS, changing authorization or creating a new navbar. All 360 controlled session/context/drawer cases now pass. Guests, uncompleted roles, loading/error and non-FORGE contexts retain their boundaries.

### 10. Recharts restoration

Reverified declared ^3.11.3 and locked 3.11.3, with the local module initially absent. Offline lock-respecting install could not find a cached victory-vendor archive; normal `npm install --prefix apps/web --ignore-scripts --no-audit --no-fund` restored the missing dependency set (37 packages). `npm ls` now reports recharts@3.11.3. Root/frontend manifests and lockfiles match their baseline hashes; no version upgrade or lockfile deletion occurred. No frontend service restart was needed for restoration. Existing interactive RELAY/TROVE/FORGE charts were not replaced.

### 11. Homepage HTTP 500 correction and separate styling

Runtime ReferenceError came from undefined useForgeNavigationState in PublicShell; the missing imports were already present in origin/main's source defect. Actual homepage and /tasks responses are now 200 after import recovery. Recharts previously blocked production compilation; dependency restoration resolves that separate failure.

The error-page styling defect remains separate: SystemStatePage declares a 990px image and uses system-state-page/system-state-shell without their base layout/logo CSS. Compiled CSS can load successfully while those selectors remain absent. Minimum follow-up: restore scoped error-page container/header/content/footer rules and a roughly 190px/max-width:100%/height:auto logo rule. No global/system styling was changed because this prompt explicitly leaves independent styling approval separate. This affects fallback presentation, not normal recovered homepage rendering.

### 12. Actual route verification

Anonymous HTTP results after frontend recovery:

| Routes | Result |
| --- | --- |
| `/`, `/tasks`, `/tasks/browse` | PASS 200 |
| `/tasks/38933c64-b67e-4219-921e-5443723daa19` | PASS 200 for existing persisted task |
| `/new-products`, `/reuse`, `/donations`, `/insights/tasks` | PASS 200 |
| `/dashboard/tasks/publisher`, `/dashboard/tasks/solver`, `/dashboard/tasks/posted`, `/dashboard/tasks/proposals` | PASS 307 to authentication |
| Existing UUID-based proposal review/workroom and `/account/notifications` | PASS 307 to authentication |

These are response/guard checks, not a claim that authenticated Studio/review/workroom contents or mobile geometry were visually exercised.

### 13. Shared files modified under explicit approval

`apps/api/NotificationEndpoints.cs` (two CASE expressions); `apps/web/src/components/public/public-shell.tsx` (existing imports and role-aware drawer restoration); `docs/database/SHARED_NOTIFICATION_HANDOVER.md` (current contract/deployment limitations). No shared notification client, poller, bell/page, auth, payment, fulfillment or stylesheet code changed. Existing shared contracts and reference history remain.

### 14. Authenticated acceptance

**BLOCKED.** Browser connection was retried and failed with missing sandboxPolicy. The user confirmed no dedicated approved test credentials exist and normally signs in manually. No passwords/tokens requested, no cookie extraction or synthetic authenticated principal. Genuine header/dropdown/page display, newly generated price notifications and individual/all read operations await manual sessions and approved reference deployment.

### 15. Cross-account isolation

**PASS** source/anonymous/controlled boundaries; **BLOCKED** real signed-in two-account HTTP/browser. The shared API still derives the recipient from validated identity and scopes list/count/read mutations. The latest isolated build returned 401 to all six anonymous notification/price-confirmation probes. Controlled store generation guards prevent stale account response publication. These do not establish real account A versus B acceptance.

### 16. Read-state persistence

**PASS** complete historical fingerprint preservation and repeated producer writes preserving read state in rollback fixtures. **BLOCKED** newly-read, mark-all, refresh/logout/relogin persistence with genuine authenticated sessions. Do not mark valuable historical records read simply to fill this test matrix.

### 17. Deduplication and transactions

Existing 16 actual production-helper rollback assertions pass. New pure price builder checks pass 25 assertions for recipients, currency/cents, title context, safe exact routes, stable retry key, distinct next-confirmation key and rejection of unsupported types. New `--notification-prices` integration test includes pending/declined/confirmed state, no-premature-assignment, same-source retry, read-state and rollback checks but correctly exits BLOCKED before creating fixtures because the reference codes are absent. It must not be labelled passed. Once approved codes are deployed, run it unchanged. No persistence restriction was bypassed.

### 18. Desktop/mobile acceptance

**PASS controlled rendering:** role navigation, Studio headings, notification store/bell, workroom permissions, chart states and file markup. **BLOCKED actual authenticated desktop/mobile/Incognito:** browser tool initialization. No screenshot or HTTP status was substituted for visual acceptance. Use the manual checklist below.

### 19. Cross-marketplace regressions

TROVE/RELAY/HAVEN public pages return 200. Forty-two classification combinations preserve explicit marketplaces and unrelated null-mode Account fallback. Recharts remains the existing interactive renderer; no chart algorithm or model changed. Complete Python suite passes 86 tests. Nine previously verified analytical POST routes return 200 with valid contract data; malformed discovery returns 422. These do not certify complete authenticated purchase/delivery workflows, and no Safepay payment was initiated.

### 20. Fresh builds/tests

| Command / check | Result |
| --- | --- |
| Current isolated API `dotnet build .../isolated/apps/api/Conflumix.Api.csproj --no-restore -v minimal` | PASS, 0 warnings/errors |
| Current isolated execution-test project build | PASS, 0 warnings/errors |
| `--notification-classification` | PASS: identical production projection/filter SQL; all 15 historical rows; 42 cross-mode combinations, read only |
| `--price-notification-contract` | PASS, 25 pure builder assertions |
| `--notifications` | PASS, 16 rollback-only production helper assertions |
| `--notification-prices` | BLOCKED by absent approved codes; no fixture writes |
| Existing execution rules | PASS, 104 state/assignment/role combinations plus feedback/links and simulated private Storage cases |
| `npm.cmd --prefix apps/web run typecheck` | PASS |
| `npm.cmd --prefix apps/web run lint` | PASS, 0 errors / same 5 existing warnings |
| Isolated current frontend production build | PASS, compilation, TypeScript and 86 static pages; retained dynamic routes |
| Complete Python suite | PASS, 86 tests, 2 existing deprecation warnings |
| Existing pricing/Studio/role/pending-DS/acceptance frontend scripts | PASS: 45 pricing, 41 pending-DS assertions, four role/lifecycle combinations, 360 navbar cases, 84 workroom permissions and existing feedback/file checks |
| `forge-notification-integration.cjs` | PASS, 21 controlled shared store/bell assertions |
| Updated API temporary port 5001 | PASS startup, health/db 200, anonymous notification and price-confirmation routes 401 |
| Existing API 5000 / FastAPI 8000 | PASS health/db and analytics responses; not a claim that 5000 contains the undeployed new API |

Lint warnings remain in login/page.tsx (unused diagnostic), account/reviews-page.tsx and donations/resource-preview.tsx (ref cleanup), seller/seller-dashboard-page.tsx (unused submitted), services/listing-management.ts (unused _state). Python retains OpenTelemetry and Starlette/httpx deprecation warnings. Existing multiple-lockfile workspace build warning remains. No warnings/assertions were suppressed. The isolated candidate uses temporary single-worker/cache/memory settings; application configuration remains unchanged. Disk space was checked before build (3,374,338,048 bytes); no unrelated cleanup was performed.

The obsolete acceptance harness was updated for merged notification imports/mocks and alias resolution. Its first real drawer assertion exposed missing links; the source was corrected and the unchanged 360-case assertions passed. This was not achieved by removing mobile expectations.

### 21. Documentation updates

The shared notification handover now states the complete approved fallback, price event contracts, deterministic confirmation identity, transactional requirements, reference FK restriction and pending deployment. This continuation supersedes earlier no-approval/frontend-failure findings. Structure/flows/security/DSA/checklist/workflow carry dated source-versus-runtime and acceptance boundaries. Approved academic specifications were not changed.

### 22. Exact files and purposes

Recovery modifications on top of the preserved previous work:

- `apps/api/NotificationEndpoints.cs`: approved historical read classification.
- `apps/api/TaskProposalEndpoints.cs`: capture persisted confirmation UUID and call price-proposed helper before commit; previous producer changes preserved.
- `apps/api/TaskProposalPricingEndpoints.cs`: persisted-state price notice reader, production payload builder, confirmation/decline hooks and fail-closed reference-contract result.
- `apps/web/src/components/public/public-shell.tsx`: restore imports and missing existing-policy mobile role links.
- `tests/backend/TaskExecutionRules.Tests/Program.cs`: classification/price-contract/price-persistence dispatch.
- `tests/backend/TaskExecutionRules.Tests/ForgeNotificationRecoveryChecks.cs`: new read-only, pure and gated rollback coverage.
- `tests/frontend/forge-acceptance-regressions.cjs`: current shared consumer test imports/mocks, preserving original assertions.
- `supabase/migrations/20261213000000_forge_price_notification_types.sql`: proposed reference extension, NOT APPLIED.
- `docs/database/SHARED_NOTIFICATION_HANDOVER.md`, this report and existing dated structure/frontend/backend/security/DSA/checklist/workflow checkpoints.

Earlier TaskExecutionEndpoints producer changes and original integration tests remain preserved. No manifest/lockfile change resulted from dependency restoration. The user next-env modification is unchanged and excluded from task-owned changes. No styling file was edited.

### 23. Remaining blockers and approvals

1. **User explicitly withheld migration deployment.** Three approved codes remain absent; the source implementation cannot be called deployed/persistent. Separate approval is required before any apply.
2. **Supabase MCP OAuth refresh failure.** User is reauthenticating the existing connection. No configuration/credential changes or migration-role substitution were attempted.
3. **Authenticated and visual browser acceptance blocked** by sandboxPolicy and no agent-accessible test accounts. No repeated credential request.
4. **Error-page base styling remains a separate approval item.** Normal homepage recovery does not repair that fallback presentation.

No payment integration was enabled. HAVEN notification production remains tied to its future authoritative backend operations, not demo records.

### 24. Manual acceptance after deployment approval

First restore MCP read-only connectivity/history checks; approve/apply only the reviewed reference migration once; verify the three reference rows and preserved history; then restart the identified existing API to load this source. The old 5000 API is preserved until those prerequisites, so do not use its behavior as evidence that the new hooks or fallback are live. Do not create payments or modify genuine historical read markers for testing.

- [Homepage](http://localhost:3000/), [FORGE](http://localhost:3000/tasks), [browse](http://localhost:3000/tasks/browse), [existing public task](http://localhost:3000/tasks/38933c64-b67e-4219-921e-5443723daa19): check actual desktop and phone layout, shared logo/navigation and no browser errors.
- [Publisher Studio](http://localhost:3000/dashboard/tasks/publisher), [Solver Studio](http://localhost:3000/dashboard/tasks/solver), [Manage Tasks](http://localhost:3000/dashboard/tasks/posted), [My Proposals](http://localhost:3000/dashboard/tasks/proposals): use the same account with independently completed roles; verify desktop/dropdown and mobile drawer destinations and switching.
- [Notifications](http://localhost:3000/account/notifications): use separate publisher/solver sessions. FORGE filter must include the four historical source types without new IDs/content/read markers. All/unread counts must be recipient-scoped. Confirm preserved TROVE/RELAY classification.
- On a separately approved disposable task or safe pending development record, publisher proposes a decimal final amount. Solver receives exactly one task_price_proposed notice with the saved amount and pending-confirmation link; no assignment notice yet. Retry/stale actions must not add a second same-source event.
- Solver confirms: publisher receives one task_price_confirmed notice and workroom link; selected solver retains one proposal_selected assignment notice. On a separate approved pending offer, decline: publisher receives the dedicated task_price_declined and the preserved withdrawal outcome notice; no assignment is created. Distinguish two different outcomes/types from duplicate retries.
- Choose only an approved expendable notification for new-read tests; refresh, logout and login, then confirm readAt/unread count persistence. Use Mark All only on approved bounded test history; verify the other account's count/read states do not change. An already-read owned record is safe to read twice without altering count.
- With account B's test notification ID, account A's read mutation must return 404 and leave B unchanged. Workroom/task links must still deny a nonparticipant. Do not paste passwords, tokens or headers into chat.
- Repeat at desktop/tablet/phone widths; check bell/dropdown/page empty/loading/error states, focus/keyboard operation, chart visibility and no page overflow. Record these as manual outcomes, not agent browser passes.

### 25. Final readiness and service boundary

**PARTIAL: frontend build/HTTP recovery and historical SQL correction verified; three new price events are source-complete but deployment/persistence BLOCKED. Authenticated visual and cross-account acceptance remain BLOCKED.** No full notification acceptance or production readiness claim is made.

Existing web/API/analytics services remain available on 3000/5000/8000. The new reference-dependent API was startup-tested only on temporary 5001 and is stopped after verification. The existing API on 5000 is intentionally not replaced before reference deployment, preserving current negotiation operations. Final port/health/hash results are appended after postflight.

No migration, Git write/remote operation, payment/refund, credential change, historical notification mutation or approved academic specification edit occurred. Only explicitly approved shared source corrections were made; unrelated working-tree changes were preserved.

### Recovery final postflight and complete cumulative inventory

Final PASS: protected user next-env and all root/frontend manifest/lockfile hashes unchanged; isolated production candidate has zero source-byte differences from current frontend. Read-only EXPLAIN of the exact saved-state price SQL passes for pending/accepted/declined parameters. Historical count remains 15 and its complete-row fingerprint matches baseline. No approved price codes exist yet; no migration or price fixture persisted.

Final services: existing web 3000 PID 7760, API 5000 PID 13128 and analytics 8000 PID 4988 preserved. Homepage, /tasks, API health/database and analytics health all returned 200. Temporary updated API on 5001 stopped; no listener remains there. The current 5000 process is the preserved pre-deployment API, not the new reference-dependent build. Activate only after the explicitly withheld reference migration receives approval and passes deployment checks.

Complete task-owned cumulative file inventory (including preserved previous implementation):

| Files | Purpose |
| --- | --- |
| `apps/api/NotificationEndpoints.cs` | Approved non-mutating legacy classification in projection/filter. |
| `apps/api/TaskProposalEndpoints.cs` | Existing producer keys/mode and new pending-price hook with persisted confirmation ID. |
| `apps/api/TaskProposalPricingEndpoints.cs` | Saved-state price reader, pure payload builder, acceptance/decline hooks and atomic dependency failure. |
| `apps/api/TaskExecutionEndpoints.cs` | Preserved shared-writer execution producer integration. |
| `apps/web/src/components/public/public-shell.tsx` | Minimal import and existing-policy mobile Studio navigation restoration. |
| `tests/backend/TaskExecutionRules.Tests/Program.cs` | Dispatch for producer/classification/price contract/persistence checks. |
| `tests/backend/TaskExecutionRules.Tests/ForgeNotificationIntegrationChecks.cs` | Preserved 16 rollback-only producer checks. |
| `tests/backend/TaskExecutionRules.Tests/ForgeNotificationRecoveryChecks.cs` | Historical/payload/gated price persistence coverage. |
| `tests/frontend/forge-notification-integration.cjs` | Preserved 21 shared-store/bell checks. |
| `tests/frontend/forge-acceptance-regressions.cjs` | Current shared import mocks/alias resolution; existing assertions retained. |
| `supabase/migrations/20261213000000_forge_price_notification_types.sql` | Reviewed additive three-code proposal, UNAPPLIED. |
| `docs/database/SHARED_NOTIFICATION_HANDOVER.md` | Current approved classification/price contract and non-deployment boundary. |
| `docs/database/FORGE_NOTIFICATION_INTEGRATION_20261213.md` | Complete implementation/test/manual/readiness evidence. |
| `docs/database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md` | Superseding notification compatibility evidence. |
| `docs/structure.md` | Source/test/deployment inventory. |
| `docs/frontend-flow.md` | Recovered navigation, routes and acceptance limits. |
| `docs/backend-flow.md` | Transactional price/reader flow and deployment dependency. |
| `docs/CONFLUMIX_SECURITY.md` | Authorization, reference integrity and acceptance boundary. |
| `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md` | PASS/BLOCKED security evidence. |
| `docs/DSA_IMPLEMENTATION.md` | Concrete key/set/query/polling evidence and limits. |
| `docs/data-science/IMPLEMENTATION_CHECKLIST.md` | Preserved models/charts and cumulative analytical checks. |
| `docs/DEVELOPMENT.md` | Exact dependency restoration and safe activation prerequisites. |
| `workflow.md` | Dated recovery/deferred deployment record. |

The separate modified `apps/web/next-env.d.ts` belongs to the user and remains byte-identical; it is not counted among these 23 task-owned files. No global/error-page stylesheet, manifest/lockfile, shared auth/payment/notification UI/client/poller or approved SRS/Blueprint was changed.


## Complete FORGE UI regression recovery ? superseding visual checkpoint

The previous frontend recovery restored compilation and navigation markup. It did not establish visual acceptance. This checkpoint restores the additional approved authored CSS; it does not activate the updated API or deploy the pending notification migration.

**Verified root cause.** The earlier working FORGE commit `1ac36fe` contains FORGE additions to `apps/web/src/app/public.css` that are absent from the current `origin/main` snapshot. Current components still use those classes. All 16 relevant original CSS lines are now present again, including the navbar block restored at the start of this recovery. `forge.css` is identical to that earlier approved version after newline normalization. Root layout already imports globals.css, public.css and forge.css. No stylesheet import, Tailwind configuration, dependency, layout/component rewrite or role-policy change was needed. This is a selective omission of authored CSS in the integrated snapshot, not a missing Tailwind package or evidence that every FORGE style vanished. Read-only history/source comparisons do not establish who performed the integration operation.

**Restored original rules.** Navbar `.header-forge-dashboard` / `.mobile-forge-dashboard`, its 1280px menu handoff and 1100px desktop dropdown cutoff; `.forge-workspace` identity; `.forge-studio` / `.forge-profile` containers; `.forge-studio-metrics` cards; profile forms, fieldsets, labels, inputs, textareas, choices and 88px circular `.forge-profile-photo`; `.proposal-status--pending_confirmation`; wrapping `.forge-price-actions`; original 700px form/metric rules; reduced-motion behavior; and existing `.account-reviews-page .forge-feedback-list` cards. The latter is restricted to FORGE feedback in the account surface; shared account layout is unchanged. Restored CSS uses the original tokens/declarations, without new !important or inline overrides.

**Affected surfaces and boundaries.** Both Studio overviews regain metric cards and spacing; both profiles and solver Skills and Portfolio regain the same form styling; negotiated compensation regains its existing panel/status treatment; eligible FORGE feedback regains its cards. Landing, browse, details, authoring/editing, proposal submission/review, Manage Tasks, My Proposals, workroom, progress/collaboration, deliverable/revision/history and analytics retain their existing forge.css and shared rules. Persistent sidebars, the direct shared logo implementation, deleted redundant dashboard rows, compact deliverable checkbox/file selector, analytical formulas and all routes are preserved. Existing workflow tests cover these contracts; no claim of signed-in viewport inspection is made.

**Approved role navigation.** Guest and authenticated incomplete-role accounts see no My Dashboard. Publisher-only sees Publisher Studio; solver-only sees Solver Studio; dual-role sees Publisher Studio followed by Solver Studio. These point to `/dashboard/tasks/publisher` and `/dashboard/tasks/solver`. No Browse Tasks, Post a Task, My Posted Tasks or My Proposals entries are added to this dropdown. Landing-page action ordering and independent persisted roles remain unchanged. Existing lifecycle tests cover save invalidation, loading/error state, account change/stale requests, refresh, logout/login and non-FORGE isolation. Switching Studios continues through existing links without logging out.

**Current recovery files (separate from preserved notification work).**

- `apps/web/src/app/public.css`: restores only the missing approved FORGE presentation blocks.
- `tests/frontend/forge-css-recovery.cjs`: 25 stylesheet contracts plus optional production asset coverage; it checks imports, original responsive rules and preservation of compact deliverable controls.
- This report, `docs/structure.md`, `docs/frontend-flow.md`, `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md` and `workflow.md`: recovery evidence/limitations.

No additional production component, global token, shared authentication, notification client/bell, payment, configuration or database changes were made during this CSS recovery. Earlier PublicShell notification-recovery changes and the user's next-env.d.ts modification remain preserved.

**Available verification.** Frontend typecheck passed; lint passed with zero errors and the same five existing warnings (login unused diagnostic, review requestSequence cleanup, donation returnFocus cleanup, seller unused submitted, listing-management unused _state). Navigation suite passed 360 controlled shared-navbar cases across FORGE/other marketplaces/guests, all four authenticated role combinations, role loading/errors and Studio switching contracts. Additional suites passed: role lifecycle/navigation, Studio UI, 45 pricing assertions, 41 Data Science render/contract assertions, workroom/feedback/download contracts, and 21 shared notification store/bell assertions. New stylesheet checks passed all 25 contracts. Production-build/generated-asset results are recorded in the final postflight below.

**Live delivery check.** Three CSS assets loaded from the actual `/tasks` HTML contain the restored dropdown, profile fieldset/photo, Studio metric, price action and execution-file selectors. `/`, `/tasks`, `/tasks/browse`, `/new-products`, `/reuse` and `/donations` returned 200. Guest requests for both Studio profile routes returned the intended 307 authentication redirect. These checks verify response and stylesheet delivery; they are not visual or authenticated data acceptance.

**Desktop/mobile manual acceptance (browser blocked).** Browser initialization still fails `codex/sandbox-state-meta: missing field sandboxPolicy`. No account credentials were requested or bypassed. Use existing accounts and these links:

| Surface | Actual URL / action | Expected visual check |
|---|---|---|
| Landing / role actions | [FORGE](http://localhost:3000/tasks) | Guest/new: Browse Tasks then Post a Task; publisher: Browse Tasks then Publisher Studio; solver: Solver Studio then Post a Task; dual: Solver Studio then Publisher Studio. |
| Publisher overview | [Publisher Studio](http://localhost:3000/dashboard/tasks/publisher) | Card grid, spaced actions and existing Post a Task shortcut. |
| Publisher profile | [Publisher Profile](http://localhost:3000/dashboard/tasks/publisher/profile) | Fieldset panels, separate labels/values, bordered inputs, circular 88px image and existing upload control. |
| Publishing | [Post a Task](http://localhost:3000/tasks/new) | Existing authoring panels, fields, choices and action alignment. Do not publish solely for visual testing. |
| Manage / proposals | [Manage Tasks](http://localhost:3000/dashboard/tasks/posted), [Received Proposals](http://localhost:3000/dashboard/tasks/posted?view=proposals) | Existing filters, cards, tables, status badges, Manage Tasks heading; open an existing task's proposal review contextually. |
| Publisher execution / history | [Active Assignments](http://localhost:3000/dashboard/tasks/posted?view=active), [Task History](http://localhost:3000/dashboard/tasks/posted?status=completed) | Existing lists and contextual assignment/history links. |
| Publisher analytics / feedback | [Analytics](http://localhost:3000/dashboard/tasks/posted#publisher-analytics), [Reviews](http://localhost:3000/dashboard/tasks/publisher/reviews) | Real-data chart cards; existing moderation/empty states; no fabricated ratings. |
| Solver overview / profile | [Solver Studio](http://localhost:3000/dashboard/tasks/solver), [Solver Profile](http://localhost:3000/dashboard/tasks/solver/profile), [Skills and Portfolio](http://localhost:3000/dashboard/tasks/solver/profile#professional-details) | Card grid, bordered fields, spaced choices and preserved Browse Tasks action. |
| Solver proposals / pricing | [My Proposals](http://localhost:3000/dashboard/tasks/proposals), [Price Confirmations](http://localhost:3000/dashboard/tasks/proposals?status=pending_confirmation) | Existing charts and wrapping compensation actions. Do not accept/decline just to inspect styling. |
| Solver execution / history | [Active Work](http://localhost:3000/dashboard/tasks/proposals?status=accepted), [Work History](http://localhost:3000/dashboard/tasks/proposals?status=completed) | Existing work/history links and filters. |
| Solver analytics / feedback | [Analytics](http://localhost:3000/dashboard/tasks/proposals#proposal-analytics), [Reputation](http://localhost:3000/dashboard/tasks/solver/reviews) | Chart frames remain in empty/loading/error states; preserved review visibility. |
| Public workflows | [Browse Tasks](http://localhost:3000/tasks/browse) | Open an actual persisted task for detail, Propose and permitted Edit; verify existing forms/cards rather than inventing IDs. |
| Participant workflows | Use View Assignment on an existing task/proposal | `/dashboard/tasks/work/{taskId}`, `/submit`, `/history` remain contextual real-ID routes. Inspect workroom cards, progress, collaboration, attachments, compact checkbox/file input, deliverable/revision and feedback controls without submitting data solely for visual testing. |

For each authenticated role configuration open My Dashboard at desktop width: only the appropriate completed Studio entries should appear, with publisher before solver when both are complete. Check hover, active link, click-outside, Escape and keyboard focus. Follow both Studio links on the same dual-role session, refresh and confirm no repeated onboarding/logout. At 390px and 768px use the existing menu drawer and Studio sidebar toggle; check the same roles/order, no overflow or clipped controls, separate labels, readable chart frames and wrapping actions. Check the 1100px and 1280px transitions: hidden desktop dropdown has its links in the existing menu. At 700px and below profile choices collapse as originally designed. Check TROVE/RELAY/HAVEN for unchanged navbar/bell and no FORGE dashboard section.

**Deployment boundary / service status.** No migrations, records, credentials, payments, Git writes or API/analytics restarts. Existing listeners remain web 3000/PID 7760, API 5000/PID 13128 and analytics 8000/PID 4988; API health, DB health and analytics health returned 200. The reference-dependent updated API is still deliberately not activated, and the pending price-event migration remains unapplied. No broader shared styling blocker was found for these original FORGE rules. Authenticated desktop/mobile visual acceptance remains manual; separate application-error fallback styling is outside this recovery.

### UI recovery final postflight

Production build completed with exit 0: optimized compilation, TypeScript, all 86 static pages, dynamic route collection and build traces succeeded. It ran in the existing isolated low-memory candidate (one worker, webpack cache disabled), without disturbing the live dev server. Candidate `src` matches current application `src` with zero file-content differences. Existing multiple-lockfile workspace-root warning remains; no lockfile/config correction was introduced.

`node tests/frontend/forge-css-recovery.cjs tmp/forge-candidate-f10e6f7a99814e8a99d31d86d7e85024/apps/web/.next/static` passed: 25 stylesheet contracts and all 147 FORGE class selectors retained in five production CSS assets. Live development CSS delivery also passed as documented above. Read-only comparison confirms zero missing lines among the 16 original FORGE addition lines and unchanged forge.css content. Typecheck/lint and all named frontend suites passed; lint retains five existing warnings. `git diff --check` passed. No signed-in desktop/mobile screenshot acceptance was possible; manual verification remains required and is explicitly separate from these source/build/HTTP checks.

All three existing services remain available; no service was restarted. Notification integration changes are preserved, pending migration remains unapplied and API 5000 remains the existing pre-deployment runtime.


## Approved migration activation attempt ? 14 December 2026

This checkpoint supersedes earlier statements that migration authorization was withheld. Zeeshan Ahmad explicitly approved `20261213000000_forge_price_notification_types.sql`. The file was inspected again: it contains only the three approved `(code,label)` reference inserts (`task_price_proposed`, `task_price_confirmed`, `task_price_declined`) and `ON CONFLICT (code) DO NOTHING`. It does not alter schema, grants, defaults, historical notifications or read state.

**Current execution blocker:** Supabase MCP tools are exposed, but `get_project_url` and `list_migrations` both return `MCP authentication required. Reconnect to continue using this server.` A later project retry returned the same error. Project identity and hosted migration history therefore cannot currently be verified through MCP. The user was asked to reconnect the existing server through `/mcp`; no credentials were requested, configuration changed or replacement provider used. Do not infer hosted history from the absence of the reference rows. No migration call was made, no local migration filename/history was rewritten, and updated API activation remains gated on successful MCP preflight/deployment/postflight. Authorization is retained and need not be requested again after reconnection.

**Independent checks completed:** the existing restricted runtime database connection works with approved network access. Read-only preflight found all three reference codes absent and retained the 15 historical task-related notifications/full-row fingerprint `afc93d105616b109b1dc0f80dcba1a54` (includes read states). The FK still references `ref.notification_type(code)` with ON DELETE RESTRICT; reference defaults remain in-app true/email false. Actual saved-state price SQL EXPLAIN passed all three expected states. An initial sandbox-only connection failed SocketException 10013; the identical approved read-only check passed with network access, so that was a local tool permission boundary, not a PostgreSQL authentication defect.

API and backend test-project builds passed with zero warnings/errors. Current C# source matches the built isolated source; only excluded example/config/documentation files differ. Historical production-SQL classification passed for all 15 rows and 42 explicit/null-mode cases. Pure price-event payload contracts passed 25 assertions. Existing transaction-only producer tests passed 16 assertions and rolled back all fixtures. Execution rules passed 104 state/assignment/participant cases, shared review/feedback boundaries and 14 simulated private-storage cases. These are helper/database tests, not authenticated HTTP acceptance. New price-notification persistence tests remain BLOCKED until reference deployment; they were not reported as passed or bypassed.

Python analytics suite rerun: 86 passed, two pre-existing deprecation warnings. Nine existing FORGE/TROVE analytical endpoints returned 200; malformed discovery input returned 422. API health and DB health returned 200; six unauthenticated private endpoint probes returned 401; frontend FORGE landing returned 200 and six protected Studio/dashboard routes returned the expected 307 redirects. Existing services were reused without restart (3000/PID7760, 5000/PID13128, 8000/PID4988).

CSS recovery remains complete in source and served assets as documented in the preceding checkpoint. New stylesheet test rerun passed 25 authored contracts and retention of 147 FORGE class selectors in five production assets. The successful final production build (86 static pages), typecheck, lint with five existing warnings, navigation/role/component suites remain applicable: current frontend source matches that candidate with zero differences, so no redundant production rebuild was performed. Authenticated desktop/mobile acceptance remains manual due the recorded browser sandboxPolicy initialization error and lack of an approved FORGE test-account configuration.

**Resume after reconnect:** verify MCP project URL is exactly `https://ddjwwkhvtcmuwkjjukbk.supabase.co`; list hosted history and inspect reference/notification constraints and historical fingerprint; skip apply if already deployed, otherwise apply only the approved file exactly once; verify the three rows and unchanged historical rows/read states; align the local migration filename to the actual hosted version without rewriting remote history or applying other files. Then run `--notification-prices`, classification and cumulative rollback checks, safely replace only the identified API process with the current build, verify all services/private auth gates, and append actual results here and in the shared handover. Do not restart the new API before deployment passes. Existing manual role/price notification/contextual-link/read-state instructions above remain the authenticated acceptance checklist. No payments, secrets, genuine workflow records or Git writes were involved in this attempt.


## Codex restart handover ? 14 December 2026

User confirmed successful CLI OAuth authentication and will restart Codex because this conversation still cannot access Supabase MCP. Stop database deployment/activation until connectivity is restored. CLI 0.177.4 read-only metadata outside the sandbox confirms the enabled `supabase` registration uses OAuth and the expected project reference; current conversation tools (`get_project_url`, `execute_sql` with SELECT 1, `list_migrations`) still return `MCP authentication required. Reconnect to continue using this server.` Registration metadata is not successful project/SQL connectivity evidence. No OAuth login was repeated or credentials/configuration modified.

Approved migration `supabase/migrations/20261213000000_forge_price_notification_types.sql` remains preserved and UNAPPLIED. Migration approval persists; do not request it again. No hosted migration-history repair or local migration rename was performed. Latest restricted read-only preflight still finds all three new codes absent and exactly 15 historical notifications with unchanged full-row/read-state fingerprint `afc93d105616b109b1dc0f80dcba1a54`. Source SQL EXPLAIN remains valid for all three price states. No database writes were made during this restart check.

Latest service checks: frontend `/` and `/tasks`, API `/health` and `/health/db`, analytics `/health` all returned 200. Listener PIDs remain 3000=7760, 5000=13128, 8000=4988; no services restarted. Current frontend source and C# source each match their previously successful isolated builds with zero differences. Repeated CSS checks passed all 25 contracts and 147 FORGE classes in five production assets; prior passing build/typecheck/lint and regression evidence remains applicable. Preserve all working-tree changes and the existing API runtime while awaiting MCP preflight/migration.

After restart: first verify MCP project URL and SELECT 1, then hosted history and fingerprint/constraints. Apply only the already approved three-reference migration if not already present; verify reference rows/history/fingerprint, align local filename with actual hosted version, then run gated price persistence tests before activating the updated API. Complete activation/health/regression and manual acceptance documentation only after those prerequisites succeed. Browser acceptance limitations and full actual-URL checklist remain in the UI recovery section above. No unrelated migrations, payments, credentials or Git writes are authorized.


## Restart recheck ? 15 December 2026

Supabase MCP tools are now entirely absent from this conversation's available tool registry (searched both tool names and migration/Supabase descriptions), rather than exposed and returning the prior OAuth error. No project URL, SELECT 1, hosted migration history or apply-migration call can be executed through MCP in this session. Read-only configuration/CLI metadata confirms the existing `supabase` registration is enabled, uses OAuth and matches `ddjwwkhvtcmuwkjjukbk`. This verifies registration, not a live authenticated database connection. No current server initialization/OAuth error is exposed, so the previous session's error must not be presented as a newly observed error. User was asked for the actual Supabase status/error from the application's /mcp panel; an async reply containing only `/mcp` does not supply that status.

The approved migration is preserved and unapplied by this agent. No database/configuration/credential changes, migration/history repair, API activation, Git writes or duplicate test/build runs were performed. Current frontend source and C# source each match their previously successful isolated builds with zero content differences; completed CSS recovery and prior tests remain preserved. No fresh historical notification verification is claimed today; the last verified baseline remains the 14 December 15-row fingerprint recorded above.

Current service probe differs from the previous checkpoint: requests to web 3000, API 5000 and analytics 8000 failed, and netstat showed no listeners on those ports. No services were started or restarted. In particular, do not start the reference-dependent API until authenticated MCP project/history preflight and the approved migration/postflight succeed. Browser/authenticated acceptance and price-notification persistence remain blocked. No extra implementation changes were needed. Resume by resolving tool exposure using the actual /mcp status; do not repeat migration approval or invent a successful deployment.

## Approved hosted activation — 15 December 2026 (current checkpoint)

This supersedes all earlier migration/authentication/activation blockers in this report. Supabase MCP project URL and SELECT 1 passed for ddjwwkhvtcmuwkjjukbk. Hosted history preflight contained no forge_price_notification_types migration and all three codes were absent. Constraints, default privileges, private bucket flags and Storage policies were inspected before applying ONLY the previously approved SQL. MCP applied it successfully as 20261215171445_forge_price_notification_types. Following the existing convention, the local candidate 20261213000000_forge_price_notification_types.sql was renamed to supabase/migrations/20261215171445_forge_price_notification_types.sql without changing SQL or rewriting remote history. All three codes/labels are verified, default_in_app=true and default_email=false.

Historical preservation: all 15 task notifications remain unread (read_at NULL). Before and after deployment AND after rollback integration tests, the established full-row fingerprint md5(string_agg(to_jsonb(n)::text,'|' ORDER BY id)) remains afc93d105616b109b1dc0f80dcba1a54. Per-row fingerprints/read markers were inspected before deployment. A separate row_to_json serialization produces a different digest; it is not the established baseline algorithm. No historical row was replayed, backfilled or marked read. Final hosted checks: zero new price notices persisted, zero duplicate recipient/dedupe groups, anon/authenticated have no app schema USAGE. Product media and FORGE buckets remain private. No privilege or Storage policy change occurred.

Fresh verification:
- API/test project build: PASS, zero warnings/errors.
- --notification-prices: PASS, 12 real-helper persisted-state, recipient, decimal amount, contextual link, dedupe/retry, existing read-state, premature-assignment and rollback-cleanup checks.
- --notification-classification: PASS, all 15 historical rows and 42 explicit/null cross-mode cases; read-only.
- --notifications: PASS, 16 production-helper selection/competitor/producer/dedupe/read-state/rollback checks.
- --price-notification-contract: PASS, 25 payload checks. Default execution suite: PASS, 104 lifecycle/role combinations, optional feedback, safe links and simulated private Storage boundaries.
- Seven frontend suites PASS: forge-notification-integration (21), forge-pricing-regressions (45), forge-role-navigation, forge-studio-ui, forge-pending-ds (41), forge-acceptance-regressions (including 360 navbar combinations), forge-css-recovery (25). These are controlled contracts/markup, not authenticated browser tests.
- Python: 86 passed, two existing deprecation warnings.
- Live API health, database health and analytics health: 200. Notification list/count/FORGE filter and both read POST routes: anonymous 401.
- Live web /, /tasks, /tasks/browse, /new-products, /reuse and /donations: 200. /account/notifications and both Studio roots: guest 307.
- TROVE discovery/categories: 200; invalid negative minimum: 400. RELAY discovery: 200. The existing TROVE public regression script exercised its earlier assertions but aborted at Windows PowerShell's unsupported -SkipHttpErrorCheck. Full script result is PARTIAL, not PASS; no marketplace source was changed to accommodate the test runner.

Network testing encountered sandbox SocketException 10013; approved elevated retry initially timed out. A subsequent retry after API DB health succeeded for all three database suites. This was not a repeated authentication investigation and no credentials/configuration changed.

All three ports were free before startup; no existing or unrelated service was stopped. Started the existing root npm dev command with Development environment. Current updated API executable is apps/api/bin/Debug/net10.0/Conflumix.Api.exe. Listeners: web 3000 PID14716, API 5000 PID17152, internal analytics 8000 reloader PID15168 (worker16628). Services are retained for the requested manual acceptance, managed by the root development session. API /health and /health/db and analytics /health returned 200. No temporary secondary API or test fixture remains.

Remaining acceptance / actual URLs:
1. Sign in with existing publisher and solver in separate normal/private sessions. Open http://localhost:3000/dashboard/tasks/publisher and http://localhost:3000/dashboard/tasks/solver, then http://localhost:3000/account/notifications. Verify recipient-scoped bell/count/list and FORGE filter; preserve all 15 historical read markers.
2. On an approved disposable task, propose a decimal compensation. Solver checks http://localhost:3000/dashboard/tasks/proposals?status=pending_confirmation for one proposed-price notice with stored amount, no assignment yet. Confirm to produce publisher confirmed notice plus solver assignment notice; use a separate offer to decline and verify publisher decline/withdrawal outcomes with no assignment. Follow contextual real task links; retries must not duplicate notices. No payment is needed or authorized.
3. Use only expendable test notifications for individual read, refresh/logout/login, mark-all and two-account foreign-ID 404 tests. Never mark all genuine history merely to test it. Verify nonparticipant workroom denial.
4. At 390px/768px/desktop check Studio dropdown/drawer role ordering, keyboard/Escape, charts, price actions and overflow. Existing detailed UI acceptance table above remains applicable. Repeat TROVE http://localhost:3000/new-products and RELAY http://localhost:3000/reuse navbar/bell checks.

Browser skill bootstrap was retried: current tool still fails with codex/sandbox-state-meta missing sandboxPolicy. No dedicated FORGE test accounts are configured per the saved checkpoint; no tokens or credentials were extracted or requested. Therefore authenticated HTTP delivery, cross-account read mutation, refresh/relogin/mark-all persistence and visual viewport acceptance remain MANUAL/NOT EXECUTED. Helper/SQL results do not certify these.

Delivery readiness: approved reference deployment and updated service activation COMPLETE; automated persistence/contract regressions PASS; full signed-in/visual acceptance remains PARTIAL. Previous frontend production build/typecheck/lint evidence is preserved, not rerun or represented as fresh. No production code development repeated. Current continuation changes are migration filename alignment and dated documentation only. Existing source/tests/user edits remain uncommitted; no Git writes, payments/refunds, unrelated migrations or credential disclosure occurred.
