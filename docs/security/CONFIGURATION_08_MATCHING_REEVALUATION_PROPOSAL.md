# Configuration08 — HAVEN matching operational gate

31 December2026 PKT. **Proposal only; no refresh/decision/DDL/history operation
executed.** The matching HTTP503 was observed directly and through the isolated
Next BFF. This is not a BFF-created failure.

## Verified diagnosis

Frontend `services/haven-matching.ts` sends a no-store bearer GET to
`/api/haven/matching?role=organization`; ASP.NET validates JWT, active app account,
schema readiness, then `completed_at > now()-interval '2 minutes'` before returning
participant-scoped payload. Analytics applies the same gate and releases its DB
lease before calling Python. A stale GET stops before the Python request: an
analytics-server outage is not required to explain this failure.

Read-only MCP observations at18:49:07UTC and19:02:09UTC show ready=true,
ages191.684s and209.166s, fresh=false. The latter's current runtime transaction
was74.152s old, idle-in-transaction / ClientRead; the first was52.627s old.
This demonstrates client-driven multi-command transaction residence, not a
PostgreSQL query executing for that whole duration. No matching exception was
found in the inspected existing JSON service log. Healthy restricted DB SELECT1
and other API reads distinguish this observed stale predicate from a general
connectivity failure; they do not exclude intermittent rental/query pressure.

`HavenMatchingWorker` uses a one-minute PeriodicTimer, REPEATABLE READ transaction,
existing advisory transaction lock and a sequential multi-query evaluator.
`HavenMatchingService.Run` writes completed_at/evaluated_at with PostgreSQL `now()`,
which is **transaction-start time**, even when written near the end. A long cycle
therefore consumes the120s snapshot-age window before its commit; timer cadence
does not guarantee a fresh completed evaluation every minute. Precise cycle
duration/query/acquisition attribution is not yet measured. Do not claim the
observed52/74s current transactions themselves prove a>120s completed cycle.

The immediate verified cause is stale persisted evaluation state. Long
client-driven evaluation transactions and transaction-time stamping are a
source-confirmed contributing mechanism, with complete runtime attribution still
pending. Changing the stamp to wall-clock completion would hide snapshot age;
it is **not** applied as a shortcut or claimed as preservation of the existing
freshness guarantee.

## Safe source correction already prepared

`HavenMatchingFreshness` preserves the exact SQL gate and503 response, while
separating `matching_evaluation_not_ready` from `matching_evaluation_stale`, with
private,no-store, Retry-After2 and maximumAgeSeconds120. Both matching GET and
matching analytics use it.12isolated contract checks and real PostgreSQL
read-only119/120/121s boundary values verify no success fabricated or window
extended. Normal existing runtime was reused; source classification/build checks
do not by themselves mean the currently running API loaded the new error codes.

## Exact approval scope if an operational cycle is required

1. Approve **one bounded instrumented execution of the existing evaluator** on
   project ddjwwkhvtcmuwkjjukbk, coordinated with its existing worker/advisory lock.
   Do not repeatedly call refresh until a200appears. First record readiness,
   timestamp age, current owner identity/eligibility and existing counts of
   haven_listing_opportunity, donation_match and matching notifications using
   bounded read-only queries. No record bodies, private paths or tokens in evidence.
2. Use the established authenticated HAVEN owner and existing
   `POST http://localhost:5000/api/haven/matching/refresh` transport only after
   that approval. The new BFF deliberately does not map this mutation. The
   ordinary refresh endpoint currently accepts an active authenticated actor;
   owner verification is an additional acceptance prerequisite, not an invented
   assertion that the endpoint itself limits execution to organization owners.
3. Existing transaction/advisory locking stays.409means another evaluation is
   running; do not bypass the lock. Do not increase poolmax4, change isolation,
   extend freshness, create a migration, refresh materialized views or perform
   direct manual UPDATE of the freshness stamp.
4. Review the real side effects first: upsert compatible opportunities and native
   matches, deactivate stale matches, preserve identical-fingerprint decisions,
   possibly add idempotent seller notifications, then update the singleton stamp.
   This is broader than reading one organization's matches. No allocations,
   reservations, payments or physical-fulfillment confirmation are authorized.
5. Collect sanitized cycle wall time, rental/query duration/counts and resulting
   snapshot age. Immediately verify owner GET/analytics and foreign/anonymous
   denial. If the cycle already exceeds the window, stop and prepare a separately
   tested batching/query-reuse optimization using an approved isolated dataset.
   Repeating the same evaluation or relabelling its timestamp is not a repair.
6. Failure before commit rolls back through the existing transaction. Do not
   compensate a committed evaluation by deleting opportunities, notifications or
   histories. Operational backup remains deferred under Configuration06; do not
   imply a usable restore point exists. A decision to run a genuine bounded cycle
   must account for this limitation and preserve current records.

No operational refresh, notification injection, direct data mutation, new
instrumented live cycle or special privilege has been performed by this proposal.
Ordinary pre-existing background worker activity may continue independently.
The legitimate freshness503 remains an open operational limitation.
