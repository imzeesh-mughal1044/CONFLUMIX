# FORGE proposal workflow DSA implementation

Verification follow-up (2026-12-10): `tests/backend/ForgeNotificationChecks` audits existing notification recipient/source relationships with SQL joins and checks duplicate groups by `(recipient_user_id,type_code,entity_type,entity_id)`. Grouping is database-plan dependent (typically hash aggregation O(N) time/O(G) memory, or sorting O(N log N)); it is a read-only audit, not a uniqueness constraint. Lifecycle/task locks and pending-only UPDATE RETURNING remain the write-path duplicate protection. Missing hosted reference codes still block complete event acceptance; migration-capable history verification is required before deployment.

Notification correction (2026-12-10): `TaskProposalEndpoints.RejectOtherPendingProposals` uses SQL `UPDATE ... RETURNING` and `INSERT ... SELECT` to emit notices only for pending proposals changed during selection. This is set-based database processing, not worker ranking. With a suitable task/status index, candidate processing is approximately O(log N + k) plus k writes and index maintenance; actual plan cost depends on PostgreSQL. The API streams no recipient collection into managed memory. Lifecycle/task locks prevent repeated transitions; no global notification uniqueness guarantee is claimed. Read-only EXPLAIN passed; live event replay tests remain pending shared notification integration and reference deployment.

## BE-TSM-04 / BE-TSM-05

| Structure or algorithm | Pages | Implementation | Complexity and evidence |
| --- | --- | --- | --- |
| Ordered persistent proposal collection | TSM-08, TSM-09 | `TaskProposalEndpoints.ReadList` uses `ORDER BY submitted_at DESC NULLS LAST, created_at DESC, id DESC` with `LIMIT/OFFSET`; database indexes `idx_proposal_solver` and `idx_proposal_task_status` support the scoped predicates. | Database-plan dependent; ordered retrieval is normally `O(log n + k)` with a matching index but pagination/sort may cost more. Auxiliary API memory is `O(k)`. Stable UUID tie-breaker prevents nondeterministic equal timestamps. |
| Hash-set membership | TSM-06, TSM-08, TSM-09 | `TaskProposalRules` stores allowed task/proposal states in `HashSet<string>`. | Average `O(1)`, worst `O(n)`, `O(s)` auxiliary space for fixed state sets. Database constraints, not this set, enforce persistence. |
| Explicit state validation | TSM-06–09 | `CanSubmit`, `CanWithdraw`, `CanReview`, and `CanResolve` centralize allowed state membership. | Constant-size set lookups; handles expired deadlines, assignments, and terminal proposal states. |
| SQL aggregation | TSM-07–09 | Existing publisher query counts non-draft proposals; `ProposalPage.StatusSummary` groups a returned page. | No N+1 API queries. Page summary is `O(k)` time and `O(s)` space. |
| Conflict protection | TSM-06, TSM-09 | `LockedTask` / `LockedProposal`, PostgreSQL transactions, partial unique `uq_proposal_open_solver_task`, and assignment unique constraints. | Database concurrency control, not classical DSA; concurrent writes safely conflict or serialize. |

The client integration in `apps/web/src/services/task-api.ts` now calls these persistent operations rather than browser-local proposal collections. API compilation, frontend typechecking, and anonymous authorization-boundary checks succeeded locally. Authenticated two-account and concurrent database tests need a safe configured Supabase test environment and remain pending.

### 2026-12-10 correction follow-up

Publisher review links now carry the persisted `PublisherTask.id` UUID from `PostedTasksPage` to the owner-scoped proposal route; no client-side proposal filtering or identity substitution is introduced. `Notify` uses an `EXISTS` guard on `ref.notification_type` before writing an optional notification, so a missing reference code cannot roll back the proposal state transition. The bounded database write remains `O(1)` per notification attempt; the reference lookup is indexed by the notification-type unique code. The notification-type migration is still required for withdrawal/rejection notifications to be recorded.
