# Configuration08A — HAVEN matching stabilization

> **08B ownership correction:** The independent-runtime attribution below was not verified and is superseded by [Configuration08B](CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md). Lock conflict/pooler metadata did not prove a separate machine. The local scheduled worker now has observed successful commits; exact process/backend-PID telemetry is prepared but not yet loaded. The original08A observation and one-POST budget remain historical evidence.

31 December 2026 PKT. **Source preparation and independently executable checks
completed. Operational stabilization is NOT accepted.** The single authorized
refresh returned HTTP 409; no second attempt was made. Normal scheduled-worker
observations reproduce intermittent stale HTTP 503. Do not proceed to Configuration09
or represent these changes as a verified hosted performance repair.

## A. Verified root cause and its limits

The immediate failure is verified: schema readiness succeeds, but the persisted
evaluation snapshot exceeds the unchanged120-second predicate. Matching GET and
matching analytics return `matching_evaluation_stale`, before the Python call.
Healthy general database/API/analytics responses do not establish matching
freshness. Recovery to200 is intermittent and is not sustained acceptance.

The original evaluator holds a REPEATABLE READ transaction and advisory lock
72006001 while performing sequential client/server commands. `now()` stamps the
transaction snapshot, not wall-clock completion. Repeated definitions, category
trees, prior-evidence reads, seller-path reads and duplicate-notification INSERTs
are identifiable round-trip costs. Lock-holder samples show `idle in transaction`
and `ClientRead`; that residence must not be called PostgreSQL execution time.

**A complete runtime root cause is not established.** No instrumented local
scheduled attempt completed an evaluation: successful acquisitions met the existing advisory lock, and one later acquisition failed before SQL. Another runtime outside
the task-owned local service group continues to evaluate. Its process owner,
source version, acquisition time, full query trace and application processing
time are not available. It was neither terminated nor reconfigured. A later local worker attempt failed during acquisition with Npgsql/inner TimeoutException before SQL (354.840s total observed wall residence); its next attempt recovered and met the lock. No claim that this elapsed time is pure pool queue or database execution is justified. Subsequent web/API/DB/analytics health all returned200. Lock samples
alone do not prove a complete cycle exceeded120seconds, nor that lock contention
itself created the old snapshot. A coordinated complete-cycle trace is still
required. No claim that caching alone fixes the hosted failure is justified.

## B. Baseline and measurement definitions

[Baseline aggregate evidence](../security/evidence/CONFIGURATION_08A_BASELINE.json)
was captured through bounded read-only Supabase MCP diagnostics on the existing
project. It contains counts, digests and statement fingerprints, not SQL text,
private record bodies, participant identities, tokens or database credentials.

| Baseline | Observed value |
|---|---:|
| Ready | true |
| Snapshot age at04:46:56UTC |115.777259s|
| Opportunities / active |89 /86|
| Native matches / active |28 /28|
| Matching notifications / distinct recipient-dedupe keys |115 /115|
| Decisions: interested / declined / undecided |1 /0 /88|
| Financial contributions / sponsorships / sponsorship allocations |3 /1 /1|
| Hosted migration entries |83|

The old local worker's eight instrumented attempts before source reload all
encountered the lock. Acquisition includes local pool queue, physical connection,
VerifyFull handshake and connection reset work: it is not a pure network latency
measurement. Exact individual command durations and attempt timings are in
[cycle evidence](../security/evidence/CONFIGURATION_08A_CYCLES.json).

New `HavenMatchingCycle` captures bounded per-cycle client command durations,
counts, acquisition, transaction residence, outcome and snapshot age before
commit. No SQL, parameter, connection-string, host, user or business ID is logged.
At most4096individual timing entries are retained. Its listener observes existing
Npgsql metrics and creates no connection pool. Client operation time includes
network and reader residence. The remainder includes scheduling, application
work and uninstrumented transaction control; it is **not measured application
CPU**. The recorded transaction scope ends at cycle disposal and can include lease teardown; treat it as an upper bound rather than exact server transaction duration. PostgreSQL `pg_stat_statements` cumulative execution totals are separate,
shared historical counters. Their deltas cannot be attributed exclusively to this
attempt while another evaluator runs; no counter reset was performed.

## C. The single controlled refresh

The established CurrentUser-DPAPI configuration was read privately in memory.
Normal Supabase password authentication and `/api/auth/me` identity validation
passed for all three approved accounts. HAVEN `/api/haven/organization/me`
confirmed server-scoped ownership before the POST. No browser session was
extracted and no password or token was saved.

Exactly one POST to the existing `/api/haven/matching/refresh` returned **HTTP 409**.
HTTP wall time 610.311ms; instrumented evaluator admission 409.370ms;
acquisition 0.123ms; application transaction-scope upper bound 306.020ms; two measured client commands
total 205.885ms. Individual command timings are retained in the raw cycle evidence. No evaluation ran, no evaluation commit or
replacement freshness window exists for this attempt. The original report's
generic `rolled_back_or_failed` label is qualified by the actual HTTP409 and
unchanged lock-first control flow; it is not a failed halfway-through evaluation.
New source explicitly labels future conflicts `lock_busy` and leaves unmeasured
snapshot age null.

[HTTP evidence](../security/evidence/CONFIGURATION_08A_HTTP_CONTROLLED.json)
records the single attempt and18/18 targeted checks. An exclusive local ignored
attempt marker prevents accidental script reruns. No retry, lock bypass,
advisory-lock release, manual timestamp update or compensating delete occurred.

## D. Actual matching and notification side effects

The controlled409 exits before reading needs or writing opportunities, native
matches, notifications or the evaluation stamp. Its ordinary evaluator side
effects are therefore **zero**. Existing independent scheduled evaluations
continue; aggregate changes during the observation cannot automatically be
attributed to this task's POST.

Before/final counts, existing decision/fingerprint digest and full-row digests of
financial contributions, sponsorships and sponsorship allocations are reconciled
in the final preservation evidence. There were no persisted declined rows in the observed dataset; preserved code is not executed genuine decline acceptance. No decision, contribution, allocation,
reservation, payment, donation or fulfillment endpoint was invoked. Native and
opportunity IDs remain persistent; deactivation and upsert SQL is unchanged.

## E. Bottlenecks and unmeasured costs

The N+1 prior lookup executes once per eligible RELAY pair. The same category
hierarchy is loaded globally and again for every native need; inherited attribute
definitions repeat by need/resource/category. A known matching notification is
inserted with ON CONFLICT DO NOTHING on every cycle, and RELAY contributor-path
lookup precedes every eligible notification. Each still incurs a network exchange
even when PostgreSQL execution is short. Read-only historical statement-family
statistics support separating server execution from client residence; they do
not supply the missing controlled-cycle breakdown.

Remaining opportunity/native upserts and native resource reads are still
sequential. They were deliberately not replaced with an unverified bulk writer.
No additional index, DDL, migration, materialized-view refresh or query-plan
mutation was performed. See Supabase's
[batch-loading guidance](https://supabase.com/docs/guides/database/query-optimization),
[PostgreSQL statement statistics](https://www.postgresql.org/docs/current/pgstatstatements.html)
and [Npgsql tracing semantics](https://www.npgsql.org/doc/diagnostics/tracing.html).

## F. Source-level optimizations

`HavenMatchingSnapshot` and `HavenMatchingMemo` are allocated only after the
existing advisory lock succeeds and are discarded with that one evaluation.

- Reuse category tree and inherited definitions within the same transaction.
- Candidate cache includes **exact query title**, mode and sorted category IDs;
  different titles cannot share full-text ranks. Rows above256are not retained.
- Geographic cache includes need location and the first occurrence of each
  candidate-ID/location pair. The original geographic SQL remains authoritative.
- Load RELAY prior fingerprints/evidence once per need. Above10000historical rows,
  fall back to the original per-listing query instead of publishing truncated data.
- Reuse per-listing personal/professional pathway evidence.
- Read existing matching notification recipient/dedupe keys once. Skip only keys
  already present in this snapshot or successfully inserted by this cycle. Above
  10000keys, use the original INSERT/ON CONFLICT path. The database unique index
  remains authoritative; no existing notification content is overwritten.

Memo retention is capped at256entries and32768characters per serialized key.
Failures/cancellation are not cached. No static result cache, new connection,
cross-user/cross-cycle sharing, parallel reader, isolation change, fingerprint
change, decline reset, scoring change or freshness-window extension is introduced.
The optimized source was built and loaded only into the task-owned local API;
the unrelated lock holder's source cannot be certified or updated by this task.

## G. Equivalence and regression checks

- API Release build: PASS, zero warnings/errors.
- Isolated new suite:297 checks, including288 complete serialized scoring-output
  comparisons before/after memoized definition loading, transaction isolation of
  caches, cancellation recovery, retention bounds and real rate-limiter behavior.
- Existing matching rules:41 checks PASS (eligibility, specifications, units,
  unknown/contradictory evidence, component weights and ranking inputs).
- Ten source invariants PASS: unchanged scoring/candidate/geographic/definition
  source, both upsert SQL bodies, base/RELAY decline fingerprint logic, stale
  deactivation and transaction-time stamping, exact120-second gate.
- Existing freshness contracts:12 checks PASS; actual read-only PostgreSQL
 119/120/121boundary: true/false/false.
- Python matching analytics:11 tests PASS; result-cache isolation:12 tests PASS (23 combined).
- Initial live targeted matching/account/ownership/cache checks:18/18PASS at
  that instant. This does not override the longer observation's failures.

The new test project reuses one existing nullable-disabled matching fixture;
its inherited nullable warning is not an API build warning. No complete isolated
PostgreSQL transaction-equivalence run was performed, so complete old/optimized transactional output/notification
equivalence, authorization POST acceptance, trigger behavior and actual optimized
cycle speed remain **unverified**. Synthetic lookup reduction288→1 is a fixture
result, not a hosted SQL-command reduction or production speedup.

## H. Freshness and worker concurrency acceptance

[Observation evidence](../security/evidence/CONFIGURATION_08A_OBSERVATION.json)
samples authenticated organization matching and analytics every20seconds across
a360-second scheduled-worker window. It issues no POST, decision or other
mutation. It reproduces stale HTTP 503, recovery to HTTP 200 and another stale HTTP 503 by140seconds.
Consequently sustained freshness **FAILS** even though individual successful reads
and analytics responses are valid. The full19 samples over360.001seconds contain16 matching HTTP 200 / 3 matching HTTP 503 and15 analytics HTTP 200 / 4 analytics HTTP 503. Final sample totals are in the final
verification evidence; do not reinterpret unavailable requests as zero activity.

Recorded local worker attempts preserve the advisory lock and return their
lease after conflict; one later acquisition timed out before SQL and recovered on the next ordinary timer iteration. No busy loop or retry was added; the existing one-minute
timer remains. Snapshot timestamps remain PostgreSQL `now()`; the120-second gate,
pool maximum4 and VerifyFull are unchanged. Whole-cycle query count, transaction
duration, application time, snapshot age at commit and remaining freshness
window cannot be reported for a cycle that never acquired the lock.

## I. Refresh authorization

Before correction, any active authenticated account could trigger the globally
scoped evaluator up to the ordinary seller rate limit60/minute. JWT validation
alone did not establish relevant participation. The advisory lock prevented
overlap but did not prevent repeated sequential expensive triggers.

Prepared and locally loaded correction uses the existing active-account check,
immutable internal actor context and persisted evidence of a completed eligible
HAVEN organization owner, active TROVE/RELAY seller/store participation, published
active personal RELAY listing or published active native resource. No new admin
role, user-editable metadata claim or ownership bypass is introduced. Unrelated
actors receive403before evaluator admission. A dedicated verified-subject
limiter allows one refresh per120seconds with no queue; normal read/analytics
limits are unchanged. Explicit refresh has a110-second linked deadline; cancellation
does not fabricate success or assume the outcome of an interrupted commit.

Source and limiter fixtures pass; existing RLS predicates were read-only reviewed
for actor compatibility. No extra genuine POST was used to prove403/429 or owner
success after the one-attempt budget was consumed. Those HTTP cases remain a
coordinated future acceptance gate. Other runtimes retain their existing policy
until their owners integrate the correction; no distributed enforcement claim.

## J. Remaining approvals and blockers

1. Identify/coordinate the other evaluator owner and a bounded maintenance/test
   window. Do not terminate it or change its roles/hosted settings blindly.
2. Obtain explicit approval for **one additional** controlled refresh, since the
   authorized attempt was consumed by409. No automatic retry is queued.
3. Compare complete old/optimized transactions on an approved isolated PostgreSQL
   dataset, including prior declines, disclosure changes, repeated notifications,
   triggers, deactivation and rollback. Configuration06 operational backup remains
   deferred and is not an assumed restore point.
4. With coordinated source/runtime ownership, capture a complete optimized cycle
   and repeat the bounded scheduled observation. Until then do not approve
   Configuration09/integration as a stabilized matching service.

No global BFF, hosted RLS/revocation, provider/role change, SSL enforcement,
migration, payment, logout, destructive operation, Git write or deployment.
Both compliance ledgers retain their full bodies and classifications:
96=23complete/71partial/2blocked;247=5verified/2unverified/174partial/35blocked/31N/A.

## K. Changed files and review boundary

Configuration08's pre-existing uncommitted files were preserved. This task changes
`apps/api/HavenMatchingEndpoints.cs`, `HavenMatchingService.cs`,
`HavenNativeMatching.cs`, `Program.cs`; adds `HavenMatchingCycle.cs`,
`HavenMatchingSnapshot.cs`, `HavenMatchingMemo.cs`,
`HavenMatchingRefreshAdmission.cs`; adds the isolated
`tests/backend/HavenMatchingPerformance.Tests` project and
`configuration08a_matching_readonly.py` / `configuration08a_matching_observe.py`.
This handover, redacted CONFIGURATION_08A evidence and linked structure/backend/
security/Data Science operational notes are also updated. The source-invariant checker is `tests/backend/configuration08a_source_invariants.py`. No frontend, CSS,
chart, API response contract, SQL migration or private credential configuration
is changed. UI/UX Pro Max visual work is inapplicable to this backend-only task;
no new visual acceptance is claimed.

## L. Final services and handover

The entry ports3000/5000/8000 were not listening. Only the task-started normal
service group was gracefully restarted after builds to load the changes.
Unrelated processes and hosted clients were preserved. Final listener ownership,
HTTP liveness/database checks and safe runtime pool/TLS validation are recorded
in CONFIGURATION_08A_FINAL_HEALTH.json and CONFIGURATION_08A_VERIFICATION.json.
A final logging-only correction now represents unsuccessful acquisition as null with an explicit completion flag/attempt bound, rather than the earlier default0; Release build passes. It was not reloaded after the final recovery check, so earlier running-format0values on the failed acquisition are unmeasured, not zero-cost rentals. Services remain available for the lead's acceptance; general health does not
override the matching-freshness failure. Changes remain uncommitted. Stopped
before Configuration09.
