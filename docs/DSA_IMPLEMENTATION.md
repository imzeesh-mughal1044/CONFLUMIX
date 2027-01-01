# FORGE proposal workflow DSA implementation

## BE-DON-01 actual operations (2026-12-18)

`HavenProfileRules.Clean` performs bounded expected-O(n) deduplication/O(n) auxiliary space; `Missing` scans twelve fixed required attributes, and validation uses a field-error dictionary. Atomic account/profile locks and exact versions control concurrency; three simultaneous creates produced one profile and two 409s. SQL uses ownership joins/EXISTS, deterministic ordering and bounded extraction. Twenty-five field checks, eight real restricted-login RLS/constraint checks and eleven populated SQL→Python assertions passed. No artificial matching or ranking algorithm was introduced. [Evidence](database/BE_DON_01_VERIFICATION.md).

## 2026-12-12 implemented FORGE workflow algorithms

| Source / operation | Actual purpose | Expected time / auxiliary space |
|---|---|---|
| `apps/api/ForgePricingRules.cs`: ValidAmount, ValidRange, Eligible, ImmediateAgreement, Preference | Decimal precision, range eligibility, unchanged explicit agreement, triangular preference including equal bounds | O(1) / O(1) |
| `ForgeProfileEndpoints.cs`: Clean / Distinct | Trim and deduplicate multiple user-scoped custom values, category/skill IDs and links without modifying taxonomy | O(n) expected / O(n), bounded inputs |
| `ForgeProfileEndpoints.cs`: Professional SQL | Distinct required-skill intersection with normalized declared reference IDs; no verified-competence claim | Indexed relational set operations; query-plan dependent, no artificial ranking |
| `TaskProposalPricingEndpoints.cs`: FinalizeSelection / CancelOffers | Task/proposal/offer transaction ordering, uniqueness guards, final competitor resolution | O(k) affected proposals plus indexed writes/lock waits; k is task proposals |
| `task-execution-history.tsx`: TaskActivityTimeline | Actual chronological journey with UUID tie-break | O(a log a) / O(a), paginated activity |
| `services/analytics/src/forge_insights.py`: negotiation_summary | Deduplicated pricing/outcome frequencies and descriptive agreed-minus-offered values from actual snapshots | O(n) expected aggregation; quantiles may sort; O(n) space |

Evidence: publisher pricing/equal-boundary/precision/changed-offer rules; 20 rolled-back hosted checks; 30 profile SQL scopes; 63 Python tests and frontend render regressions passed. SQL isolation/transactions are not authenticated browser acceptance. Preference eligibility never uses a hidden threshold and never selects/ranks solvers. Details: [delivery](database/FORGE_APPROVED_ENHANCEMENT_20261212.md).

Received-feedback retrieval (2026-12-11): TaskFeedbackSql.Visible and account
queries use relational participant joins, mode/status filters, deterministic
created_at/id ordering and 20-row OFFSET pagination. PostgreSQL performs filtering,
COUNT aggregates and ordering; query cost depends on matching rows/index plan,
and later OFFSET pages scan skipped rows (no claim of constant-time retrieval).
TaskFeedbackPanel/ForgeFeedbackContent filter bounded loaded reviews in O(r)
time/space; React escapes author/content. Account request sequence is a monotonic
counter for stale-read protection, not an academic sorting algorithm. Actual
restricted-role READ ONLY production-query tests passed for 6 workroom identity
scopes and 12 account tabs, count/pagination consistency and unpublished privacy.

FORGE manual acceptance attachment boundary (2026-12-11):
- `ForgePrivateStorage.ValidObjectPath`: fixed-length UUID/UUID validation; O(1)
  time/space for the bounded 73-character key. Rejects traversal without changing
  the unrelated seller-image regex. Tested against actual hosted path shapes.
- `ForgePrivateStorage.DownloadAsync`: sequential bounded stream copy into a
  MemoryStream; O(n) time and O(n) space, n <= 5 MiB; refuses empty/oversized bytes.
- `WorkroomProgressPanel`: filters the bounded activity window and takes the last
  three notes in chronological order, O(a) time/space for a <= 200 loaded events.
  Existing backend cursor pagination retains deterministic occurred_at/id order.
- `saveExecutionDownload`: Blob plus object-URL download lifecycle, O(n) buffered
  bytes; mocked DOM/Response regression verifies name, MIME and unchanged contents.
No artificial algorithm, predictive analysis or duplicate message store was added.

## Manual acceptance corrections - 2026-12-11

- WorkroomProgressPanel filters the already chronological visible activity array
  for progress-note, takes the last three and reverses that bounded preview:
  O(A) time/O(A) filter storage, O(1) bounded preview for visible A (initially
  ≤200; paged history can grow). The full timeline remains retained. It does not
  infer order from participant names or invent missing updates.
- task-workroom-permissions uses fixed-size lifecycle membership and immutable
  backend-derived role/assignment status: O(1) time/space for these fixed sets.
  The server participant gate remains the authorization boundary. React tests
  cover 84 combinations of role, task state and assignment state.
- readProposalAnalytics traverses response frequency/compensation/box values to
  reject malformed and non-finite data: O(R+V) time for frequency rows R and
  statistical/outlier entries V, constant traversal bookkeeping. The already
  decoded response itself uses O(R+V) storage. Request cancellation is an async
  correctness mechanism, not a classical DSA algorithm.
- MarketplaceRowsSql/ProposalRowsSql now keep token boundaries inside complete
  SQL literals. No sorting/grouping algorithm or analytical denominator changed.
  The regression test executes those production builders read-only and verifies
  actual identity-scoped sets; transactions and SQL syntax are not claimed as DSA.

## BE-TSM-06–08 implementation evidence (2026-12-11)

Hosted-boundary follow-up: `TaskExecutionRules.ValidFeedback` validates ratings
and the shared 2000-character trimmed comment bound. Trimming is O(C) worst-case
time/space for comment length C; length/rating comparisons are O(1). Focused
tests include 2000 accepted, 2001 rejected, null/blank and out-of-range ratings.
The expanded database verifier performs read-only joins/catalog inspections;
these are compatibility checks, not a new classical DSA algorithm. Current
integration/acceptance status: [delivery report](database/BE_TSM_06_08_DELIVERY_REPORT.md).

Status: source implemented; compilation/policy/analytical tests and API smoke checks executed. Both approved FORGE migrations are now deployed, including the activity keyset index; ten rollback-only actual-role database integrity checks passed. Authenticated write/concurrency and rendered browser acceptance remain pending. Definitions below describe actual algorithms, not a claim that transactions or authorization are classical DSA.

### Execution policy membership

- Pages/groups: TSM-10/11, BE-TSM-06/07.
- Source: `apps/api/TaskExecutionRules.cs`, `CanSubmit`, `CanReview`, `CanCancel`, `CanStart`, `CanNote`, `IsParticipant`, `ValidLinks`.
- Structure: fixed `HashSet<string>` for working states; comparisons of immutable participant IDs; bounded traversal of links.
- Pseudocode: `participant := actor=owner OR actor=solver; eligible := requiredRole AND assignment=active AND task in allowedStates; validate every link's count, length, HTTPS scheme and empty credentials`.
- Complexity: state membership expected O(1), worst O(s) for s allowed states; O(s) fixed set storage. Link validation O(L×U) time for L≤5 links of bounded length U≤2048; auxiliary parser space O(U). Role comparisons O(1).
- Correctness: each mutating handler derives roles from the locked assignment, never client names/emails; helper eligibility alone is not authorization. Tests cover 13 task states × four assignment states × two eligibility cases, participant membership and unsafe/over-limit links.

### Ordered workroom history and keyset pagination

- Pages/groups: TSM-10/12, BE-TSM-06/07.
- Source: `TaskExecutionEndpoints.Read`, `EarlierActivity`, `JsonRows`; `task-execution-api.loadEarlierActivity`; `TaskActivityTimeline`.
- Structures: persisted activity rows ordered by `(occurred_at,id)`, bounded lists, version-ordered submissions and timestamp/UUID-ordered revisions. Candidate index: `idx_task_activity_task_cursor`.
- Pseudocode: `authorize assignment participant; SELECT visible activity WHERE task=taskId AND (time,id)<cursor ORDER BY time DESC,id DESC LIMIT 201; return first 200 in ascending display order and hasMore; prepend older page on request`.
- Complexity: with candidate matching B-tree, a page is approximately O(log A+k) retrieval for A task-activity rows and k≤201 fetched rows; actual plan depends on joins/visibility predicates. Without the new index extra filtering/sorting can cost more. API activity-page space O(k). Initial snapshot also reads S submissions/R revisions, requiring O(S+R+k) managed result storage; database order/index costs are separate. Timeline rendering copies/sorts visible V events, O(V log V) time/O(V) auxiliary storage. Appending successive pages grows the visible list; no hidden claim of constant client memory is made.
- Correctness: UUID tie-breaker avoids same-timestamp page loss. Owner sees own task activity; solver visibility excludes other solvers' private proposal actors. PostgreSQL task/assignment locks and isolation are concurrency/security controls, not sorting algorithms.
- `SubmissionHistory` copies/sorts by version then ID in O(S log S) time/O(S) auxiliary space; `RevisionHistory` copies/sorts by actual timestamp then ID in O(R log R)/O(R). Workroom lookup of the latest submitted item uses findLast, O(S) worst-case/O(1) auxiliary space. These renderer costs are separate from database retrieval.
- Evidence: compiled/read-only anonymous route checks passed; a 201+ real-event authenticated pagination test remains pending. No fabricated timeline event was inserted for a graph.

### Submission versioning, revision and duplicate prevention

- Pages/groups: TSM-11/12, BE-TSM-07.
- Source: `TaskExecutionEndpoints.Change`; candidate composite FKs/revision uniqueness; existing completion and submission unique constraints.
- Pseudocode: `lock task+assignment; check participant and displayed version; validate state; nextSubmissionVersion := max(persisted versions)+1; insert new version; link/resolve one revision; atomically update lifecycle/activity/notice; commit`.
- Version lookup is database-plan dependent; with `(task_id,version)` uniqueness, an indexed maximum may be O(log S); returning/validating a bounded attachment set of F≤10 is O(F) application input traversal plus indexed SQL updates. New ID distinctness uses a hash-based LINQ Distinct set, expected O(F) time/O(F) auxiliary space. Completion/review uniqueness is enforced by DB constraints; these are invariants/concurrency controls, not a new classical algorithm.
- Correctness: old submissions are not overwritten; a revision has at most one revised submission; stale or terminal repeats return conflict; task/assignment/proposal/completion stay in one transaction. Cancellation retains historical rows. Hosted conflict, rollback-injection and duplicate-notification tests remain pending deployment/test sessions.

### Descriptive grouping, distributions and EDA

- Pages/groups: DS-04, TSM-07/08/09, BE-TSM-08. TSM-12 supplies actual lifecycle inputs; the private Data Science report assigns no separate chart there.
- Sources: `TaskAnalyticsEndpoints.Marketplace`, `.Proposals`; `services/analytics/src/forge_insights.py` (`insights`, `proposal_summary`, `describe`, `histogram`, `box`, `weekly`, `frequency`); existing publisher/discovery functions remain.
- Structures: SQL scalar correlated aggregates, list of one-row-per-task records, Pandas DataFrames/groupby/value_counts/crosstab, NumPy arrays/quantiles/histograms/correlation inputs.
- Pseudocode: `extract authorized cohort ≤10000; deduplicate IDs; coerce numeric/date fields; retain missing values; separate currency+basis; group/count task/category/skill/events; compute statistics from eligible values; mark insufficient pairs/groups unavailable; serialize typed analytical JSON`.
- Input assumptions: N≤10000 task/proposal records, E event dates, L distinct skill references/task, G grouping keys, B≤10 histogram bins, D≤3 correlation variables, K=60 KDE grid samples. SQL extraction cost depends on indexes/joins; no fixed O(1) database claim is made.
- Expected deduplication/hash grouping/frequencies are O(N) time/O(N+G) memory; flattening per-task deduplicated skills is O(NL) expected time and row storage. Weekly grouping is O(E) plus sorting W observed week keys O(W log W). Quantile cost is delegated to NumPy's selection implementation; sorting-based interpretation gives a conservative O(N log N) bound, not an asserted guaranteed execution plan. Histograms are O(N+B). Pairwise numerical correlation is O(ND²) time/O(D²+ND) working storage. KDE explicitly materializes a K×N difference array: O(KN) time and auxiliary memory. Crosstabs require O(NL+R×C) work/storage for observed expanded rows and output dimensions; multivariate display matrices over 10000 cells are suppressed with a refine-filter message. Box outlier checks traverse observations in O(N) after quantiles; outliers remain in the dataset.
- Evidence: Python tests verify empty/null states, deduplication, draft exclusion, zero proposals, comparable basis separation, invalid duration exclusion, preserved completed acceptance and retained outliers; real discovery analytics returned sampleSize=4. Snapshot request sample size is evidence of that read only, not an operational dataset inserted by the agent. A maintained profile-skill source is absent, so availability ratios remain unavailable.

### Scoped proposal status aggregation

`TaskProposalEndpoints.ReadSummary` now uses a GROUP BY over the complete already-authorized solver/task scope, independent of list filter/page. Time is database-plan dependent (typical hash aggregation O(P), O(s) group memory for P scoped proposals and fixed status count s). Client summary reduction is O(s). This corrects filtered-page counts without exposing another participant's records. Actual two-account aggregate-isolation acceptance is still pending.

Verification follow-up (2026-12-10): `tests/backend/ForgeNotificationChecks` audits existing notification recipient/source relationships with SQL joins and checks duplicate groups by `(recipient_user_id,type_code,entity_type,entity_id)`. Grouping is database-plan dependent (typically hash aggregation O(N) time/O(G) memory, or sorting O(N log N)); it is a read-only audit, not a uniqueness constraint. Lifecycle/task locks and pending-only UPDATE RETURNING remain the write-path duplicate protection. Missing hosted reference codes still block complete event acceptance; migration-capable history verification is required before deployment.

Notification correction (2026-12-10): `TaskProposalEndpoints.RejectOtherPendingProposals` uses SQL `UPDATE ... RETURNING` and `INSERT ... SELECT` to emit notices only for pending proposals changed during selection. This is set-based database processing, not worker ranking. With a suitable task/status index, candidate processing is approximately O(log N + k) plus k writes and index maintenance; actual plan cost depends on PostgreSQL. The API streams no recipient collection into managed memory. Lifecycle/task locks prevent repeated transitions; no global notification uniqueness guarantee is claimed. Read-only EXPLAIN passed; live event replay tests remain pending shared notification integration and reference deployment.

## BE-TSM-04 / BE-TSM-05

| Structure or algorithm | Pages | Implementation | Complexity and evidence |
| --- | --- | --- | --- |
| Ordered persistent proposal collection | TSM-08, TSM-09 | `TaskProposalEndpoints.ReadList` uses `ORDER BY submitted_at DESC NULLS LAST, created_at DESC, id DESC` with `LIMIT/OFFSET`; database indexes `idx_proposal_solver` and `idx_proposal_task_status` support the scoped predicates. | Database-plan dependent; ordered retrieval is normally `O(log n + k)` with a matching index but pagination/sort may cost more. Auxiliary API memory is `O(k)`. Stable UUID tie-breaker prevents nondeterministic equal timestamps. |
| Hash-set membership | TSM-06, TSM-08, TSM-09 | `TaskProposalRules` stores allowed task/proposal states in `HashSet<string>`. | Average `O(1)`, worst `O(n)`, `O(s)` auxiliary space for fixed state sets. Database constraints, not this set, enforce persistence. |
| Explicit state validation | TSM-06–09 | `CanSubmit`, `CanWithdraw`, `CanReview`, and `CanResolve` centralize allowed state membership. | Constant-size set lookups; handles expired deadlines, assignments, and terminal proposal states. |
| SQL aggregation | TSM-07–09 | Publisher query counts non-draft proposals; `ReadSummary` groups the complete authorized solver/task scope. | Constant query count, not N+1 per proposal; aggregation is database-plan dependent, typically O(P) scoped-row time and O(s) grouping space. |
| Conflict protection | TSM-06, TSM-09 | `LockedTask` / `LockedProposal`, PostgreSQL transactions, partial unique `uq_proposal_open_solver_task`, and assignment unique constraints. | Database concurrency control, not classical DSA; concurrent writes safely conflict or serialize. |

The client integration in `apps/web/src/services/task-api.ts` now calls these persistent operations rather than browser-local proposal collections. API compilation, frontend typechecking, and anonymous authorization-boundary checks succeeded locally. Authenticated two-account and concurrent database tests need a safe configured Supabase test environment and remain pending.

### 2026-12-10 correction follow-up

Publisher review links now carry the persisted `PublisherTask.id` UUID from `PostedTasksPage` to the owner-scoped proposal route; no client-side proposal filtering or identity substitution is introduced. `Notify` uses an `EXISTS` guard on `ref.notification_type` before writing an optional notification, so a missing reference code cannot roll back the proposal state transition. The bounded database write remains `O(1)` per notification attempt; the reference lookup is indexed by the notification-type unique code. The notification-type migration is still required for withdrawal/rejection notifications to be recorded.

## FORGE final independent audit ? 12?13 December 2026

This dated evidence supersedes earlier scaffold/missing-profile/missing-notification-reference statements for the current FORGE implementation.

| Actual operation | Structure / complexity | Fresh evidence / limit |
| --- | --- | --- |
| Task/proposal lifecycle eligibility | C# fixed HashSet membership, average O(1), O(s) state storage; not persistence authorization alone | 13 task states and execution 13 x 4 x 2 combinations; 84 controlled UI permission cases. |
| Negotiated-price eligibility and deterministic preference | Decimal comparisons and fixed arithmetic, O(1) time/space; piecewise branches avoid equal-bound division by zero; no solver ranking | L=2500,W=3500,U=4000: seven P boundary cases and four exact score points; existing equal-boundary tests. |
| Public search/filter/order/pagination | Parameterized SQL predicates and stable ordering; indexed plans may approach O(log n + k), offset/sort/filter can cost more; API memory O(k) page rows | Actual five-task public result traversal at page size one, filters/search/privacy; no invented universal index complexity guarantee. |
| Scoped status/skill/outcome aggregation | SQL GROUP BY and Python Pandas vector/group operations, typically O(n) scans plus grouping/sort costs; bounded input records | Real restricted-role SQL -> FastAPI result comparisons, 63 Python tests, all nine analytical routes 200. |
| Competing proposal rejection / notifications | Set-based UPDATE RETURNING / INSERT SELECT for changed pending rows; cost depends on qualifying k rows and indexes | Recipient/duplicate audit passed, four reference types exist; seven existing saved notices. No claim of replayed saved rejection/withdrawal notices. |
| Transaction serialization and unique relationships | Task -> proposal -> confirmation lock order, unique constraints and immutable agreement trigger; database concurrency controls, not a fabricated sorting algorithm | 23 enhancement and 10 constraint checks fully rolled back; zero checked persisted integrity violations. Actual concurrent HTTP race unverified. |
| UI monetary feedback | Bounded decimal-text validation and numeric comparisons O(m) in text length; Intl formatting preserves cents | 45 new frontend assertions; API `decimal` remains authoritative. |

Independent role records use `(user_id, role)` keys, not mutually exclusive role flags. Rollback tests prove coexistence without changing existing seller profiles. The declaration-of-skill availability ratio is still not integrated into marketplace analytics; this is partial DS coverage, not absence of all profile data. No synthetic DSA algorithm or predictive matching was added. Full evidence: `docs/database/FORGE_APPROVED_ENHANCEMENT_20261212.md`, final audit section.

## FORGE pending DS completion - 13 December 2026

DS-04 uses unnest + UNION/distinct + GROUP BY/count(DISTINCT user_id) on existing eligible solver declarations. Reference UUID keys avoid name collisions; separate normalized custom keys preserve punctuation and do not infer reference equivalence. Query cost is plan-dependent, typically O(D) hashing plus grouping/sorting and joins; memory O(U) distinct declarations. Nine inline fixture profiles yield six exact aggregate keys, including duplicate/multiple/custom declarations and blocked/incomplete profiles. No hosted test rows inserted.

Python uses keyed maps/sets for distinct task demand, demand/profile key union, explicit zero/null semantics and denominator checks: O(T+K) scans plus O(K log K) skill ordering and O(K) maps. Owner-scoped compensation series is O(P) and never ranks solvers. Frontend groups comparable currency/basis records in O(P); fixed-series SVG/table output O(P*S), S=7 for compensation or 2 for skill comparison. 69 Python tests, 41 targeted render assertions, live SQL count/ratio comparisons and seven persisted monetary fields for an owner-scoped proposal passed. TSM-09 is the compensation comparison destination; previous My Proposals attribution was incorrect.

## FORGE notification integration - 13 December 2026

Deterministic source keys use a fixed event/entity prefix plus UUID, bounded O(1) construction for this contract. The existing partial unique recipient/key index supplies retry protection; database cost depends on B-tree access and contention, not a claim of universally constant writes. Automatic competing rejection uses UPDATE RETURNING / INSERT SELECT for changed pending rows only, avoiding per-recipient managed loops and retaining task-first serialization. Notification uniqueness, domain state gates and transaction commit are distinct protections. Read-state-preserving retries and rollback are verified with 16 production-helper assertions; all fixtures rolled back. The shared account snapshot uses a generation counter, subscriber Set and one 25-second timer; 21 controlled assertions verify overlap/hidden/logout/account-switch behavior. No parallel notification infrastructure or artificial DSA algorithm added. Authenticated concurrency/isolation remains unverified. Full academic/security matrix: `docs/database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`.

## Approved notification recovery evidence - 13 December 2026

Actual shared CASE projection/filter is tested against 15 genuine rows and 42 explicit/null mode combinations; fixed set classification has bounded per-row predicate cost, while retrieval cost remains PostgreSQL-plan/offset dependent. Price notices use existing confirmation UUID plus fixed type/entity prefix for bounded deterministic keys; a different confirmation identity remains distinct. Shared unique-index writes and task/proposal/confirmation lock order retain database retry/transaction protection. Pure saved-state payload construction is O(1) apart from bounded title/message formatting. Twenty-five payload assertions, 16 rolled-back producer assertions and 21 controlled poller/bell assertions pass; new price persistence is explicitly BLOCKED pending three reference-code seeds. No artificial algorithm, ranking, payment model or notification analytics was added. Existing analytical models unchanged; full Python suite 86 passed. Full implementation-versus-deployment distinction in the FORGE notification report.

### FORGE hosted activation — 15 December 2026 (supersedes deployment blockers)
Approved three-code migration deployed via MCP as 20261215171445_forge_price_notification_types; local SQL renamed to match hosted version, no remote-history rewrite. All codes/defaults verified. Historical 15 notifications remain unread and full-row fingerprint afc93d105616b109b1dc0f80dcba1a54 unchanged after deployment/rollback tests. Price persistence 12, producer 16, payload 25 and classification 42 checks pass; seven frontend suites and 86 Python tests pass. Updated web/API/analytics running on 3000/5000/8000 for manual acceptance; health/database health 200. Anonymous notification routes 401; public marketplace pages 200. Browser sandboxPolicy connection failure and unavailable dedicated FORGE sessions leave signed-in cross-account/read-state/visual acceptance manual. TROVE public script is partial due Windows PowerShell unsupported SkipHttpErrorCheck; discovery/categories and negative-price probes passed separately. No academic completion inferred from manual gaps; analytical source/computation unchanged. Full evidence, current migration path, service PIDs and exact acceptance URLs: [FORGE integration report](database/FORGE_NOTIFICATION_INTEGRATION_20261213.md), latest approved hosted activation section (resolve from repository root).


## BE-DON-02 resource needs (2026-12-18)

Lead-approved Group 2 implements DON-06/DON-07/DON-12 need publication/management under completion-based eligibility, with authenticity separate. Applied migrations `20261218080814` and `20261218082939` retain Group 1 and existing need IDs, add history/private attachments, runtime RLS/current public eligibility and quantity/lifecycle conservation. See [Group 2 contract and evidence](database/BE_DON_02_VERIFICATION.md).
C# dictionary errors and hash-set attribute membership, SQL parent-category traversal and deterministic filtered pagination, constant-size lifecycle rules, PostgreSQL unique idempotency/versioning and row-locked quantity conservation are concrete operations. Python deduplicates natural-grain records and groups compatible quantities; event durations sort bounded history. Complexity and limits are in the report.


## HAVEN BE-DON-06 — deterministic matching

C# uses hash sets for normalized token intersection and allowed IDs, dictionaries for category ancestry and unit dimensions, bounded mandatory comparisons and explicit finite opportunity decisions. PostgreSQL filters real marketplace/category descendants and active stock; full-text rank supplements C# token relevance. Rank weights are A=.40/T=.25/D=.15/Q=.10/L=.10, renormalized for absent A/L; mandatory failures never enter eligible ranking. SQL ties use marketplace/listing/need UUIDs. Item pools deduplicate potential quantity. Expected per-candidate token/hash work plus selected-check × evidence work; full bounded evaluation approximately O(needs × eligible category candidates × selected checks), results O(matches log matches), database work query-plan dependent. No artificial custom sort, ML or recipient auto-allocation. [Exact formulas and tests](database/BE_DON_06_VERIFICATION.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## Shared account consolidation (2026-12-18)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).
`AccountReadModels` uses existing domain rows and `UNION ALL` with namespaced source IDs; its grains are order, assignment, retained event or review, not payment attempt. Server predicates constrain ownership before page delivery. PostgreSQL sorts `(timestamp DESC, source ID DESC)` and applies bounded offset/limit; total counts remain available for empty/out-of-range pages. Complexity is plan-dependent: filtering/aggregation scans eligible rows, sorting is typically O(N log N) absent an applicable plan/order, and offset paging can scan skipped rows. Existing indexes are reused; no unmeasured performance claim or new index deployment. Correlated order-grain refund aggregates avoid fan-out; NUMERIC/BIGINT minor-unit calculations preserve cents. Python monthly validation uses a set for duplicate keys (expected O(M)), Pandas grouping, sorted Decimal median O(M log M), and NumPy population std on observed months. Read-only SQL fixtures reconcile cancellation, purchase/sale, agreement, Sandbox and refund boundaries. [Evidence](database/SHARED_ACCOUNT_VERIFICATION.md).

## BE-SHR-04/05 checkpoint (2026-12-19, incomplete)

Persisted unified discovery/acquisition integration is in source; not final acceptance. Hosted lifecycle preflight stopped on42501 migration-history permission denial; Supabase MCP unavailable. Approved SQL remains unapplied, transition write flag disabled. No privilege or record changes. Backend compile and frontend type/lint pass; cumulative/browser/security/concurrency acceptance remains outstanding. [Exact changes, risks and continuation](testing/SHARED_PLATFORM_IMPLEMENTATION_CHECKPOINT_20261219.md).

Server federation reuses parameterized PostgreSQL source readers, then bounded deduplication and deterministic sorting/paging: expected O(N log N) time/O(N) space for at most4000 collected records. This is descriptive deterministic discovery, not AI ranking. Database advisory-lock/quantity guards are proposed SQL, not verified applied algorithms.

## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## Shared account consolidation (2026-12-18)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.

## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).
`AccountReadModels` uses existing domain rows and `UNION ALL` with namespaced source IDs; its grains are order, assignment, retained event or review, not payment attempt. Server predicates constrain ownership before page delivery. PostgreSQL sorts `(timestamp DESC, source ID DESC)` and applies bounded offset/limit; total counts remain available for empty/out-of-range pages. Complexity is plan-dependent: filtering/aggregation scans eligible rows, sorting is typically O(N log N) absent an applicable plan/order, and offset paging can scan skipped rows. Existing indexes are reused; no unmeasured performance claim or new index deployment. Correlated order-grain refund aggregates avoid fan-out; NUMERIC/BIGINT minor-unit calculations preserve cents. Python monthly validation uses a set for duplicate keys (expected O(M)), Pandas grouping, sorted Decimal median O(M log M), and NumPy population std on observed months. Read-only SQL fixtures reconcile cancellation, purchase/sale, agreement, Sandbox and refund boundaries. [Evidence](database/SHARED_ACCOUNT_VERIFICATION.md).


## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## 2026-12-19 — FORGE–HAVEN Task 3

FORGE–HAVEN reuses indexed task owner/proposal solver access and unique assignment joins, contributor/recipient financial indexes and deterministic notification dedupe. Bounded authorized cohorts use parameterized SQL, decimal minor units, actor-row idempotency locks, client linear filtering/date sorting/ten-row history pages, and Python hash deduplication/grouping/set-based conversion. Plan-dependent complexity and the 1,000-record safety bound are documented; no unmeasured performance claim. [Implementation, verification and manual acceptance](database/FORGE_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](../docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](../docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).

## Shared/HAVEN content reconciliation - 2026-12-20

Both branch histories are preserved above. Later applied-migration evidence supersedes historical pending notes. Lifecycle mutations remain disabled; authenticated mutation acceptance is still pending. Current reconciliation and exact verification: [merge verification](testing/SHARED_HAVEN_MERGE_RESOLUTION_20261220.md).

## TROVE Prompt02 — 25 December 2026

Actual operations: indexed product/store and entity/time source selection in parameterized C# SQL; GUID/date/enum/range validation; bounded overflow sentinels O(n) extraction; dictionary ID dedup and grouped counting O(n) expected; Decimal largest-remainder order-discount allocation O(k log k) per order; revenue ranking/ABC O(p log p); category median threshold segmentation and exact specification signatures; client search/sort/pagination over authorized rows. No artificial ranking, clustering, graph or predictive algorithm. Source, thresholds and actual tests: [commercial methods](data-science/TROVE_COMMERCIAL_INTELLIGENCE.md), [verification](testing/TROVE_COMMERCIAL_INTELLIGENCE_VERIFICATION.md).
