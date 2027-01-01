# Configuration08B — final operational acceptance

31 December2026. **Overall PARTIAL: the single approved refresh committed and
normal scheduling was restored, but sustained120-second freshness acceptance
FAILED. Configuration09 has not started.**

The lead explicitly approved exactly one prepared-runner POST, acknowledged
unverified isolated PostgreSQL equivalence and deferred Configuration06 backup.
No retry occurred. The attempt marker is preserved. Current results supersede the
preparation gate and historical paused-runtime statements below.

Lead follow-up: the lead confirmed awareness of the additional migration and
instructed completion. Migration acknowledgment is recorded; no migration repair
or further approval is pending for closing this assignment. This does not remove
the recorded environment change or alter the measured freshness failure.
Configuration08B operational execution and reporting are complete for lead review.

## Acceptance criteria

|Criterion|Classification|Actual evidence|
|---|---|---|
|Paused one-worker/ownership preflight|PASS|API11704, startup count1/false, matching listener owned|
|Absent advisory lock before execution|PASS|Read-only MCP locks0|
|No material preflight changes|PASS|Counts, decision fingerprints and protected digests matched approved baseline|
|Attempt marker gate / exactly one POST|PASS|Marker absent before; exclusive marker retained; runner attempts1/retriedfalse|
|Controlled evaluation|PASS|HTTP200 in87978.702ms; confirmed committed cycle|
|OS/backend/advisory correlation|PASS|API11704/backend3984711/key72006001; matching transaction start via MCP|
|Counts, decisions and notification preservation|PASS|Immediate post-run canonical aggregates unchanged;115 distinct notices|
|Financial/sponsorship/allocation integrity|PASS|Full-row canonical digests unchanged; no allocation delta|
|Normal scheduler restoration|PASS|New API18936, one worker, scheduled=true|
|Independent services|PASS|Web23688 and analytics19720 survived API-only restart|
|Authenticated observation duration|PASS|19 samples of each endpoint across365.939s|
|Sustained120-second matching/analytics freshness|FAIL|Responses include stale503s after startup recovery|
|Freshness guard preservation|PASS|Existing120s SQL gate retained; stale responses distinguished from zero activity|
|Performance stabilization|PARTIAL|Committing cycles, but variable command time and freshness gaps remain|
|Database acquisition reliability in recorded window|PASS|0 metric snapshots with acquisition failures/timeouts; see every cumulative counter|
|Genuine isolated PostgreSQL transactional equivalence|BLOCKED|Unverified; synthetic tests do not establish it|
|Configuration06 operational backup|BLOCKED|Explicitly deferred; no usable restore point claimed|
|Stable hosted migration history throughout observation|PARTIAL|83 before/immediately after;84 at end, external actor unverified|
|No forbidden operations by this agent / no Configuration09|PASS|No migrations, hosted changes, Git writes, forced unlocks or payments|

PASS applies to the stated bounded observations, not production readiness.
Source-only/synthetic tests are never substituted for PostgreSQL equivalence.

## Controlled refresh measurements and reconciliation

- Cycle313dc36e-a93d-4724-9813-02bef864cfbb, source refresh.
- API11704, PostgreSQL3984711, transaction start05:55:23.317523Z.
- MCP observed the granted lock at05:55:30.318991Z with the same backend/start.
- Connection acquisition2.0247ms; transaction87437.2896ms;
  whole instrumented cycle87729.5613ms.
- 229 measured client commands; aggregate client-command duration
  86489.1337ms. All individual ordinal/phase/duration entries are
  retained in CONFIGURATION_08B_CONTROLLED_CYCLE.json; none truncated.
- HTTP duration includes identity/admission/request overhead beyond cycle timing.
  Client commands include network/reader residence and are not PostgreSQL CPU or
  a count of individual statements inside multi-statement commands. The manual
  route has admission/context overhead beyond the scheduled227-command cycle.
- Commit confirmed by post-CommitAsync telemetry and persisted stamp advance.
  No rollback claimed for this successful attempt. Lock absent after completion.
- Snapshot age before commit87.191892s; after commit
  87.459727s; remaining freshness
  32.540273s. The latter is a server query
  immediately after commit, not a claim about an exact instantaneous timestamp.
- Transaction-start timestamp semantics are unchanged.

Immediate before/after and final protected aggregates are retained in
APPROVED_BEFORE.json, APPROVED_AFTER.json and POST_OBSERVATION_DATABASE.json
(all filenames prefixed CONFIGURATION_08B_). Immediate reconciliation:
16 needs,20 native resources,89 listing opportunities/86 active,28 native
matches/28 active,115 matching notices/115 distinct recipient-dedupe pairs,
3 financial contributions,1 sponsorship,1 sponsorship allocation,0 physical
donation allocations and83 hosted migration entries. Decision/fingerprint and
canonical full-row financial/sponsorship/allocation digests matched.
Normal evaluation evidence/timestamps advanced, as authorized.

Final protected aggregates and canonical digests also match the before-run values.
**Unexpected concurrent environment change:** hosted migration history was83
before and immediately after the controlled POST, then84 at06:04:25.626378Z.
Read-only inventory identifies new entry20261231060331,
shared_account_theme_preference; it has no matching local migration file in
this checkout. The actor and execution provenance are unverified. This agent
issued no migration/DDL/history write and made no repair. The observation cannot
be described as an isolated, unchanged hosted-schema experiment. Lead review is
required; see CONFIGURATION_08B_MIGRATION_DRIFT.json. No further refresh is
authorized or attempted.

## Restored worker cycles

API18936 logs exactly one registered worker and scheduling enabled at
05:57:36.7544552Z. It uses the existing independent API launcher, no pause switch,
VerifyFull/session5432/pool4. Web3000 and analytics8000 kept their identities.
No forced termination or hosted unlock was used. The graceful controller emitted
a detached-console formatting error after stopping the paused API; port release,
process replacement and unchanged sibling PIDs independently verify the outcome.

|Snapshot UTC|Backend PID|Outcome|Acquisition ms|Transaction ms|Commands|Age after commit s|
|---|---:|---|---:|---:|---:|---:|
|2026-12-31T05:57:40.086409Z|3985473|committed|1890.463|43742.175|227|43.739705|
|2026-12-31T05:58:39.036046Z|3984714|committed|1001.216|36493.662|227|36.491543|
|2026-12-31T05:59:37.986013Z|3984714|committed|0.380|71823.435|227|71.82392|
|2026-12-31T06:00:50.071572Z|3984711|committed|0.020|86076.988|227|86.387433|
|2026-12-31T06:02:16.999961Z|3984711|committed|0.059|72997.277|227|72.965211|
|2026-12-31T06:03:30.239859Z|3985473|committed|0.053|37879.442|227|37.88054|

All completed cycles, command timings, cumulative pool/query/acquisition metrics
and warning/error inventories are in CONFIGURATION_08B_RESTORED_TELEMETRY.json.
A subsequent normal cycle can be in progress at handover; it is not stopped.
No automatic manual refresh or retry was issued.

## Every authenticated response sample

Identity and organization ownership were verified through normal Supabase login
before GET sampling. Window begins after scheduler-enabled startup and lasts at
least360s. Counts: matching{'503': 6, '200': 13}; analytics{'503': 7, '200': 12}.
Every503, network error and successful response is retained; sampling was not
restarted to obtain a clean window.

|Sample|UTC start|Matching status / ms|Analytics status / ms|Estimated response-end age s, matching / analytics|
|---:|---|---|---|---|
|0|2026-12-31T05:58:06.886577+00:00|503 / 424.993|503 / 421.437|164.016 / 164.459|
|1|2026-12-31T05:58:26.887042+00:00|200 / 3812.309|200 / 4027.259|50.661 / 54.717|
|2|2026-12-31T05:58:46.887120+00:00|200 / 6391.377|200 / 3885.152|73.246 / 77.186|
|3|2026-12-31T05:59:06.886805+00:00|200 / 2663.861|200 / 3449.582|89.516 / 93.011|
|4|2026-12-31T05:59:26.887311+00:00|200 / 3629.432|200 / 3908.847|51.623 / 55.555|
|5|2026-12-31T05:59:46.887381+00:00|200 / 5342.509|200 / 4265.281|73.233 / 77.537|
|6|2026-12-31T06:00:06.886664+00:00|200 / 6327.976|200 / 3053.643|94.229 / 97.317|
|7|2026-12-31T06:00:26.887249+00:00|200 / 17822.203|503 / 512.28|125.739 / 126.291|
|8|2026-12-31T06:00:46.887012+00:00|503 / 393.535|503 / 425.161|128.33 / 128.776|
|9|2026-12-31T06:01:06.887623+00:00|200 / 3427.424|200 / 2554.769|92.403 / 94.982|
|10|2026-12-31T06:01:26.887352+00:00|200 / 6729.82|200 / 8002.507|115.681 / 123.706|
|11|2026-12-31T06:01:46.887229+00:00|503 / 742.951|503 / 875.36|129.702 / 130.612|
|12|2026-12-31T06:02:06.887008+00:00|503 / 622.721|503 / 644.333|149.984 / 150.664|
|13|2026-12-31T06:02:26.887410+00:00|200 / 11309.043|200 / 4195.792|108.163 / 112.383|
|14|2026-12-31T06:02:46.887019+00:00|200 / 8557.179|503 / 538.203|125.414 / 126.054|
|15|2026-12-31T06:03:06.887047+00:00|503 / 714.488|503 / 668.608|137.594 / 138.361|
|16|2026-12-31T06:03:26.886762+00:00|503 / 1576.189|200 / 3272.595|158.461 / 74.828|
|17|2026-12-31T06:03:46.887244+00:00|200 / 5536.201|200 / 2154.385|95.473 / 97.654|
|18|2026-12-31T06:04:06.886923+00:00|200 / 3172.404|200 / 2719.397|39.841 / 42.586|

Ages per response are explicitly client-UTC estimates from the latest confirmed
local committed cycle (with controlled-cycle baseline before the first worker
commit). They are not exact ages of an individual database read. A commit can
occur between response completion and log inspection. Exact server-clock
snapshot-age/lock samples are separately retained in
CONFIGURATION_08B_OBSERVATION_DATABASE.json. In particular, a200 whose estimate
exceeds120s does not prove a bypass: the existing SQL freshness check happens
earlier in the request transaction, before remaining work/network time.

The window includes initial stale503s and later stale503s after recovery.
Therefore uninterrupted freshness is FAIL. Successful commits and general
health200 do not override this result. Recorded acquisition counters distinguish
pool failure from slow aggregate client command execution; zero acquisition
failures do not establish a network-only or server-only root cause. Long,
variable evaluation cycles plus transaction-start stamp semantics leave limited
freshness margin. Further optimization requires a separately scoped task; no
scoring, timing semantics, eligibility or hosted configuration was changed here.

## Verification, limitations and files

This execution added the GET-only observer
tests/backend/configuration08b_matching_observe.py (Python compile checked),
sanitized controlled/post-observation evidence and this final handover.
Prepared controlled runner was used unchanged and exactly once. Existing08A/08B
source regressions/build evidence is retained; no comprehensive marketplace rerun
is claimed. Final health/TLS/runtime (RESTORED_HEALTH: all four checks200) and bounded secret scan evidence accompany
the handover. Runtime logs and the exclusive attempt marker remain ignored in
.tmp; no tokens, passwords, connection strings or browser sessions were exported.

96-point totals remain23 complete/71 partial/2 blocked. Independent247-control
totals remain5 verified/2 implemented-unverified/174 partial/35 blocked/31N/A.
No statuses are inflated by this operational run. Global BFF/RLS/revocation and
Configuration06 backup remain deferred. Stop at Configuration08B for lead review.

---

# Historical preparation and approval-gate evidence

# Configuration 08B — current operational approval gate

31 December 2026, runtime continuation following explicit lead authorization.
**Independent service preparation PASS. Awaiting separate approval for one
controlled refresh POST. No refresh POST issued; Configuration09 not started.**

This current section supersedes the earlier orchestration-permission blocker and
unloaded-source statements retained in the historical preparation record below.

## Verified runtime ownership and coordination

The shared concurrently -k launcher PID15132 and listeners API8380/web13280/
analytics19084 were revalidated before graceful Ctrl+C. All three old listeners
stopped. No forced process termination or database-session termination was used.
Independent hidden Windows consoles now run the existing service launchers:

| Service | Launcher PID | Listener PID | Current state |
|---|---:|---:|---|
| Web3000 |24188|23688|HTTP200|
| Analytics8000 |25580|19720|HTTP200|
| API5000 normal capture |6864|12988|Stopped gracefully after capture|
| API5000 paused |14928|11704|HTTP200; database health200|

Web23688 and analytics19720 retained their identities across the API-only stop
and restart. The stop controller validates launcher timestamp, descendant/listener
ownership and console members before sending Ctrl+C. A detached-console output
formatting error occurred after cancellation; listener/process observations
confirmed successful shutdown. The controller now exits directly after port
release to avoid that formatting path. It never force-kills processes.

The updated API logged one actual hosted worker registration on each startup:
normal PID12988 scheduled=true at05:38:05Z; current PID11704 scheduled=false
at05:39:47.8478827Z. No shared false default or persistent setting was introduced.
Matching GET, analytics and authorized manual evaluation remain enabled.

## Direct lock ownership and complete ordinary cycle

Normal worker cycle 7cffde1c-b27c-4f6f-926d-32080f666827 reported OS PID12988,
PostgreSQL backend3981385, application Supavisor and advisory key72006001.
MCP pg_locks/pg_stat_activity at05:38:17.879351Z independently showed the same
granted bigint advisory lock, backend and transaction start
05:38:08.221295Z. This directly binds that observed transaction to the local API.
Supavisor's older backend creation time is pooled connection reuse, not proof of
another machine.

| Complete committed normal cycle | Measurement |
|---|---:|
| Completion log UTC |05:38:53.0468605|
| Acquisition |1647.582ms|
| Transaction |45558.245ms|
| Whole cycle |47730.212ms|
| Measured commands |227, none truncated|
| Client command time |45358.104ms|
| Before-commit snapshot age |45.231928s|
| After-commit snapshot age |45.544952s|
| Remaining120s freshness after commit |74.455048s|

All227 individual command durations/phases are retained in the sanitized cycle
evidence. They include network and reader residence; these are not PostgreSQL CPU
measurements. The extra post-commit diagnostic accounts for one command beyond
the earlier226-command observations. No repeated forced evaluation was used.

The next ordinary timer tick began at05:39:06.378574Z on backend3978847.
Graceful API shutdown cancelled this in-flight cycle; it reported unconfirmed
commit, and the persisted evaluation stamp did not advance. The lock disappeared
through normal transaction/session cleanup, without an unlock command.

## Pause verification and current database preflight

Read-only samples at05:39:41,05:40:06,05:40:39 and05:41:10Z found no advisory
lock. The last sample is83 seconds after paused startup, exceeding one60-second
scheduler interval. The evaluation stamp stayed05:38:08.221295Z. No worker cycle
or lock observation appears in the paused API log. This bounded observation finds
no competing evaluator; it cannot prove no remote runtime will ever start.

| Persisted evidence at paused preflight | Result |
|---|---|
| Needs / native resources |16 /20|
| Listing opportunities |89 total /86 active|
| Native matches |28 total /28 active|
| Matching notices |115 /115 distinct recipient-dedupe pairs|
| Existing decision digest |Unchanged|
| Financial contributions |3; canonical digest unchanged|
| Sponsorships |1; canonical digest unchanged|
| Sponsorship allocations |1; canonical digest unchanged|
| Physical donation allocations |0; separate table, not the prior sponsorship allocation|
| Hosted migration entries |83|

The sample at05:41:10.890419Z reported age182.669152s. Age grows intentionally
while paused; the120-second rule is unchanged. A stale matching response is
expected during this gate, and is not evidence that general service health is
down. Current web, API, DB and analytics health checks all return200. Normal HAVEN
authentication and server-verified organization ownership also passed.

Existing User Secrets still specify VerifyFull; the configured CA exists;
session-pooler port5432 and launcher's maximum4 are preserved. Credentials,
endpoint, timeouts and service keys were not rewritten. No hosted configuration,
migrations, roles, stock, genuine payments, Git or marketplace design changed.

## Final controlled-evaluation approval gate

Final read-only gate sample at05:42:59.479479Z: age291.258221s, zero matching
locks, unchanged stamp,16 needs,20 resources,89/86 opportunities,115 unique
matching notices and83 migrations. See CONFIGURATION_08B_GATE_PREFLIGHT.json.
The continuation-only secret-pattern scan reviewed15 files with zero findings;
runtime logs remain Git-ignored. This is bounded scanning, not a history audit.

**Ready for the lead's explicit decision about one refresh POST. Not executed.**
Before any approved execution, recheck current API PID/startup/ownership, absent
lock and aggregate preflight; report changes rather than automatically retrying.
Prepared runner requires explicit approval and current PID11704 with the owned
log .tmp/config08b-runtime/api-paused.log. Its attempt marker does not exist.

Expected operational effects are the existing evaluator's normal opportunity
and native-match upserts, stale-match deactivation, evaluation evidence/stamp
updates, fingerprint-based decision preservation/reset and only eligible,
persistently deduplicated matching notifications. Exact row deltas depend on
current eligible records. No allocation, fulfillment, stock commitment, payment
or manually edited timestamp is part of this operation.

Remaining limitation: genuine isolated PostgreSQL old/new transaction equivalence
has not been established; synthetic scoring/memoization tests do not replace it.
Configuration06 operational backup remains deferred. One normal committed cycle
does not establish sustained freshness. After an explicitly approved attempt,
restore default scheduled matching via API-only restart and observe matching and
analytics for at least six minutes, including failure cases. No automatic retry.

To restore normal scheduling, gracefully stop only the paused API using its
.tmp/config08b-runtime/api-paused-owner.json ownership manifest and port5000 with
scripts/Stop-OwnedConflumixConsole.ps1 in a dedicated hidden powershell.exe
controller. Then start the existing scripts/Start-ConflumixApi.ps1 -Foreground
in its own hidden console without -PauseScheduledMatching, ensuring no inherited
false Haven__Matching__ScheduledEnabled override. Verify startup count1/true.
Do not use the old shared npm run dev launcher.

## Verification and evidence

Current continuation: all four HTTP health checks200; HAVEN identity and
organization ownership2/2; source invariants10/10; controller PowerShell parse
PASS; git diff --check PASS (line-ending warnings only). Prior08B builds and
regressions below remain evidence for unchanged evaluator source. No comprehensive
marketplace rerun or formal post-approval six-minute acceptance is claimed.

New files: scripts/Stop-OwnedConflumixConsole.ps1 and sanitized evidence:
CONFIGURATION_08B_INDEPENDENT_RUNTIME.json, INDEPENDENT_HEALTH.json,
NORMAL_RUNTIME_CYCLES.json, PAUSED_RUNTIME.json and PAUSE_INTERVAL.json under
docs/security/evidence/. Service logs/ownership manifests remain ignored in .tmp;
no credentials, connection strings, browser profiles or tokens are retained here.

96-point and247-control totals remain unchanged. Configuration09 is untouched.

---

# Historical preparation record (superseded runtime blockers)

# Configuration 08B — HAVEN evaluator ownership and acceptance

31 December 2026 PKT. **Read-only investigation and source preparation complete;
runtime coordination and controlled evaluation await approval. No refresh POST
has been issued in 08B. Configuration09 has not started.**

## 1. Corrected ownership findings

The 08A attribution to an evaluator outside the local service group was too
strong. A conflict established another lock-owning transaction, not another
machine or API process. That attribution is retracted as an unverified inference.
It cannot be recovered retrospectively from current `pg_stat_activity` alone.

Current Windows inspection confirms:

| Item | Verified observation |
|---|---|
| Native API |Conflumix.Api.exe PID8380, parent dotnet PID18908|
| API process creation |2026-12-31 09:56:04.379868 +05:00|
| API listener |127.0.0.1 and ::1 port5000, both PID8380|
| Web / analytics listeners |3000 PID13280 /8000 PID19084|
| Other native .NET API process |None in the bounded process inventory|
| Local established database TCP clients |All observed5432 connections belonged to PID8380; connection count changes with pool lifecycle|
| Source registration |Exactly one AddHostedService<HavenMatchingWorker>(); no other source evaluator caller beyond worker and authenticated refresh|
| PostgreSQL cron table |Absent; no pg_cron matching-job evidence|

Bounded read-only MCP samples of advisory key72006001 found:

| Server observation UTC |Lock / transaction evidence|
|---|---|
|05:20:18.912797|No lock present; evaluation age27.092s|
|05:21:17.120954|Granted lock on backend3982153; transaction began05:20:52.037583; age25.084s; idle in transaction / ClientRead; application_name Supavisor; classid0/objid72006001/objsubid1|
|05:25:42.478646|No lock present; evaluation age50.719s|
|05:28:04.439399|Granted lock on backend3982167; transaction began05:27:51.771688; application_name Supavisor; preceding evaluation age72.890s|

The pooler reports `Supavisor`; it does not preserve a unique API machine name.
Server backend inventory is not a one-to-one map to the local four-client pool.
Idle server sessions and different backend PIDs therefore do not prove duplicate
API processes, extra local pools or a remote machine.

The current API's own structured log now records successful **scheduled** cycles:

| Local log completion UTC |Wall ms|Acquisition ms|Client commands|Client command ms|Snapshot age before commit s|
|---|---:|---:|---:|---:|---:|
|05:19:22.0301504|32650.942|867.846|226|See cycle evidence|31.449548|
|05:20:17.6255337|28250.048|1278.747|226|26615.020|26.641235|
|05:21:20.8127888|31436.480|1493.338|226|29638.461|29.619483|

These are genuine ordinary scheduled evaluations of the 08A optimized source,
not additional forced evaluations. They confirm that the local worker is active
and committing. Their timing strongly correlates with the observed lock and
evaluation-state cadence. They do **not** provide a direct backend-PID-to-OS-PID
binding: the running 08A logger did not record `pg_backend_pid()`, and clocks
cannot be assumed perfectly synchronized. Do not claim an independently remote
owner or definitive historical process attribution from these samples.

**Current classification:** local scheduled evaluator confirmed active; duplicate
source registration not found; other local database process not found; independent
remote runtime not evidenced. Exact process/backend lock binding is prepared in
source but requires loading that source. See
[database metadata](../security/evidence/CONFIGURATION_08B_DATABASE_PREFLIGHT.json).

## 2. Coordination mechanism and restart constraint

New server-only startup setting `Haven:Matching:ScheduledEnabled` defaults to
true when absent. `HavenMatchingWorker` logs its OS PID and selected setting,
and returns without scheduling when explicitly false. Worker registration stays
present. Matching GET, analytics, eligibility, authorization, advisory lock and
manual `Run` do not consult this setting.

The existing API launcher now supports:

```powershell
# Requires a free API port and an independent API console; does not stop anything.
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-ConflumixApi.ps1 -Foreground -PauseScheduledMatching
```

It sets `Haven__Matching__ScheduledEnabled=false` only for the child API and
restores the caller's environment in `finally`. Normal launcher invocation is
unchanged and retains default-on scheduling. No User Secrets, hosted setting or
checked-in false default has been written. Restoration uses the same launcher
without `-PauseScheduledMatching`, after gracefully stopping only that standalone
API and removing any intentionally inherited false environment override.

**Not activated.** The running processes share the same Windows console.
Read-only AttachConsole/GetConsoleProcessList inspection found API8380,
dotnet18908, web13280 and analytics19084 together under the existing launcher.
The root command is `concurrently -k`; the installed implementation explicitly
kills sibling commands when either success or failure closes one command.
An API exit can therefore stop web and analytics even if its stop signal is
targeted. No signal was sent, no process was suspended/terminated and no group
restart was attempted.

The lead authorized an **API-only** graceful restart. A group-wide stop would
exceed that scope. The precise additional permission needed is one graceful
restart of the task-owned shared group, followed by independently owned service
launchers so subsequent API pauses/restorations cannot stop the other services.
Alternatively the lead can provide an existing independent API launcher. The
old root launcher must not be left running alongside duplicates.

## 3. Telemetry preparation

The existing lock-acquisition SELECT now also reads `pg_backend_pid()`,
`transaction_timestamp()` and `current_setting('application_name')` in the same
transaction. An immediate structured observation records cycle ID, source,
native API PID, actual PostgreSQL PID, snapshot start, safe pooler application
name and acquisition result. It does not open another pool or change the lock.
API startup also logs the actual resolved hosted-worker registration count.

Successful transaction timing now stops immediately after COMMIT rather than
including lease teardown. Failed/unconfirmed transaction timing is explicitly
marked an upper bound. An additional read-only diagnostic on the same lease
observes server-side snapshot age immediately after commit; before/after ages
bound age at commit. A failed two-second post-commit diagnostic cannot turn an
already committed evaluation into a reported failure. Individual client command
durations include network/reader residence; they are not server execution or CPU.
The post-commit diagnostic adds one measured command and is labeled separately.

This source is built and fixture-tested, **not loaded into PID8380**. Do not use
its planned fields as evidence from the current runtime.

## 4. Review and tests

Reviewed 08A transaction-local memoization, exact-title/mode/category candidate
keys, geographic identity/location keys, bounded historical-prior fallback,
definition/tree/path reuse, notification recipient/dedupe keys and unique-index
authority. Memo state remains evaluation-local; no cross-user/cross-cycle cache.
Unchanged declines, disclosure fingerprints, scoring, ranking, deactivation and
upsert bodies remain protected by the existing source checks. No cache bound or
business predicate was widened in 08B.

| Check |Result|
|---|---|
|Release API build|PASS,0warnings/0errors|
|New and reused performance/coordination fixtures|299 PASS, including288serialized scoring comparisons and default-on/explicit-off configuration|
|Existing matching rules|41 PASS|
|Freshness contract|12 PASS;120-second predicate unchanged|
|Source invariants|10 PASS|
|Python matching and cache tests|23 PASS (11matching,12cache)|
|Approved identities/organization ownership and GET-only isolation|19/19 PASS; no refresh|
|Controlled runner negative gates|5 PASS; zero network requests|
|Full original ledgers|96/247 bodies and status counts preserved|
|Public secret pattern scan|No findings; pattern scan is not a complete secret audit|

The reused matching fixture emits one inherited nullable warning; the API Release
build has none. A compatible isolated PostgreSQL, psql and Docker executable were
not found. Full old/optimized PostgreSQL transactional equivalence, trigger
effects, new-notification insertion and genuine decline scenarios have not been
executed. The observed dataset has no declined rows. Synthetic comparison and
unchanged SQL are not substitutes for those tests. No ledger classification was
promoted;96remains23complete/71partial/2blocked and247remains5verified/2unverified/
174partial/35blocked/31N/A.

## 5. Additional controlled evaluation approval gate

**Gate status: NOT READY TO EXECUTE. No approval for an additional POST is assumed.**

| Required fact |Current evidence / remaining work|
|---|---|
|Lock ownership|Backend3982153 and3982167 sampled; local worker commits verified; exact direct process/backend mapping pending source reload|
|Worker coordination|Default-on pause flag prepared; PID8380 still runs scheduled matching; no pause falsely claimed|
|Current sample age|72.890s at05:28:04.439399UTC, fresh at that instant; must remeasure immediately before the gate|
|Existing records at05:25:42UTC|16needs,20resources,89opportunities(86active),28native matches(28active),115matching notifications/115distinct keys|
|Decisions and finance|Decision/fingerprint digest matches08A;3financial contributions,1sponsorship,1allocation; canonical full-row hashes match08A|
|Isolated PostgreSQL equivalence|Still unverified; no compatible local instance/tools found|
|Expected evaluator effects|Only those listed below; no allocation, purchase, stock commitment, payment or fulfillment|
|Backup|Configuration06 operational backup remains deferred; no usable restore point assumed|

Expected legitimate effects of the one approved existing refresh endpoint:

- Upsert compatible opportunity/native-match rows and their evaluation evidence.
- Deactivate stale matches and update the normal transaction-start evaluation stamp.
- Preserve decisions when their existing fingerprint is unchanged; normal material
  fingerprint changes follow the existing undecided reset rule.
- Insert only legitimate eligible matching notices not already protected by the
  persistent recipient/dedupe key. Existing notices are not rewritten.

Exact row deltas cannot be guaranteed in advance if genuine marketplace evidence
changes. No contribution, sponsorship, allocation, reservation, stock quantity,
payment, delivery confirmation or manual timestamp write is authorized.

After infrastructure coordination is authorized, load the new API in its own
console with default scheduling long enough to capture one normal lock identity;
correlate its backend PID/transaction start with MCP. Gracefully restart **only
that standalone API** with scheduling paused. Verify startup count1/false,
lock release through normal transaction completion/cancellation, absence of
another active evaluator and fresh aggregate preflight. Then present the updated
gate and wait for explicit lead approval of **one** additional refresh POST.

Prepared runner, **not executed**:

```powershell
python tests/backend/configuration08b_matching_controlled.py --approved --api-process-id <verified-new-PID> --api-log <owned-API-log>
```

It verifies current listener ownership/process creation, one-worker/paused startup
logs for that process, normal approved HAVEN authentication and server ownership.
It rechecks process identity, then exclusively claims an ignored 08B attempt
marker before its single POST. No redirects/retries and no token export. A409,
deadline or ambiguous result consumes that attempt; do not delete its marker and
rerun. The script does not grant approval or restore services automatically.

Following the approved attempt, reconcile cycle/commit metadata and record
digests; restore scheduled matching through the independent API launcher even
after failure. Verify startup true and observe owner matching/analytics for at
least six minutes. General health or one200does not establish sustained freshness.
No formal post-approval acceptance window has been claimed in this preparation.

## 6. Changed files and evidence

Source: `apps/api/HavenMatchingSchedule.cs`, `HavenMatchingService.cs`,
`HavenMatchingCycle.cs`, `HavenMatchingEndpoints.cs`, `Program.cs`;
`scripts/Start-ConflumixApi.ps1`; two files in
`tests/backend/HavenMatchingPerformance.Tests`; controlled runner
`tests/backend/configuration08b_matching_controlled.py`.

This report, CONFIGURATION_08B metadata/evidence, the 08A attribution correction,
structure/backend/security/Data Science notes and workflow are updated. Existing
08/08A working-tree changes remain. No frontend/CSS/marketplace design, migration,
role/grant/provider, global BFF/RLS/revocation, payment, Git or deployment change.

## 7. Final health and blockers

Existing web3000, API5000 and analytics8000 are preserved. Final listener/HTTP
evidence is in CONFIGURATION_08B_FINAL_HEALTH.json. VerifyFull/session5432/pool4
remain; no setting was changed during investigation. Backend PID/application name
observations are operational metadata, not credentials or session material.

Remaining blockers are precise: permission to restructure the coupled local
launcher or an independent API graceful-control path; loading the prepared source;
direct lock/process correlation and actual scheduler pause; complete PostgreSQL
equivalence; and explicit approval of the additional evaluation. None justifies
killing database sessions, releasing locks, extending freshness, or proceeding
to Configuration09.
