# Configuration07 — Immediate session revocation proposal

30 December 2026. **Actual ASP.NET/JWT enforcement verified in isolation;
production-compatible database proposal prepared, NOT activated.** Existing
genuine sessions have not been revoked. No normal API route is opted into the new
guard and no new hosted role, function, policy or table exists. This report and
v01 SQL supersede the older session-existence-only proposal's design for new work;
its historical61 fixture assertions and WAN baseline remain historical evidence.

## Precise semantics

| Event | Current/provider boundary | Proposed additional API action |
|---|---|---|
| Access-token expiration |Signed JWT has exp; API verifies signature/issuer/audience/time|Recheck exp immediately before admission; no cached positive authority|
| Refresh revocation |Provider stops supported refresh-session use; already-issued access JWT can remain valid|Fresh provider-session plus persistent-denial check on opted-in requests|
| Current-session logout |Explicit Supabase scope local; do not use default global for account switching|Commit denial for verified sub+session_id only, then provider local signOut; second device survives|
| All-session logout |Separately authorized provider global operation|Monotonic account cutoff against provider session.created_at, not refreshed JWT iat|
| Suspension |Established app_user status and separate privileged authorization|Check active status on every authority lookup, plus approved cutoff/provider response|
| Password change |Provider secure-change and refresh behavior require genuine isolated acceptance|Approved event integration writes cutoff; no new password/reset operation performed|
| Compromised session |Separately approved incident action|Session denial or account cutoff according to incident scope; no raw-token storage|

Supabase documents that valid access JWTs can survive sign-out until expiry and
that `session_id` identifies auth.sessions. Sources reviewed for this assignment:
[sessions](https://supabase.com/docs/guides/auth/sessions),
[sign-out](https://supabase.com/docs/guides/auth/signout). Provider inactivity and
timebox dashboard settings remain unverified; the proposal checks session
existence, not_after and app account status rather than inventing inactivity
rules from refreshed_at.

## Application enforcement

`ImmediateSessionRevocation.cs` adds an explicit `ImmediateSessionRequired`
endpoint marker, default-off options and middleware after existing JWT
authentication/authorization. It never replaces Supabase Auth. Marked endpoints
require one verified UUID sub, one session_id and valid exp; ambiguous/missing
claims fail401. A marked endpoint with disabled or invalid configuration fails503,
not permissive fallback. Public/unmarked endpoints remain unchanged.

`PostgresSessionAuthority` uses the existing datasource, one observed rental and
one typed parameterized command:
`SELECT private_session_guard.active_session(@subject,@session,@expires)`.
No extra pool or direct runtime Auth grant. Lookup has command timeout2s and a
linked cancellation/deadline of at most2000ms including rental/lookup. Middleware
also bounds an authority that ignores cancellation. Genuine request cancellation
propagates; lookup failure/timeout yields503 with Retry-After2 and private,no-store.
A false or newly expired result yields401. No exceptions, subjects or tokens are
returned in error bodies. No positive cross-request cache/request memo is used.

Registration alone does not activate anything. No route marker was added to
normal routes and no `Security:SessionRevocation:Enabled=true` configuration was
written. Default-off code plus no route cohort is deliberate staged preparation,
not a claim that the live API immediately rejects otherwise-valid revoked JWTs.

## Persistent authority and privileges

[Exact SQL](../database/proposals/configuration-07/v01_session_revocation.sql)
defines a NOLOGIN/NOSUPERUSER/NOBYPASSRLS function-owner role with no membership
grants; a private schema; minimal Auth session columns id/user_id/not_after/
created_at; active app_user id/auth_user_id/status; one Auth SELECT policy scoped
to that role and transaction-local subject; and a fixed pg_catalog search_path
SECURITY DEFINER boolean function. Existing Auth policies are preserved, not
replaced. Runtime/browser receive no direct Auth, revocation-table or cutoff-table
access. Only the established backend role receives schema USAGE/function EXECUTE.
This is a proposed new narrowly privileged definer, not runtime role expansion.

`revoked_session` stores only subject UUID, session UUID, timestamps and constrained
reason; composite primary key. `account_cutoff` stores subject UUID, monotonic
timestamp and constrained reason; primary key. No access/refresh JWT, token hash,
password, IP, user-agent or email is required. Tables enable RLS default-deny for
nonowners; they intentionally do not FORCE their dedicated NOLOGIN owner away
from its own fixed-function reads. Runtime cannot assume that owner.

The function matches both sub/session UUID, provider expiry and active app account,
then rejects a matching denial or a provider session created on/before account
cutoff. Fresh JWT iat cannot rescue an older session. A denial's nominal expiry
does not resurrect a still-present provider session. Cleanup requires both elapsed
retention and provider-session absence; no cleanup job is activated. Cutoffs are
not automatically removed. Academic/legal retention is a lead decision.

`v01_operator_writes.sql` gives exact Npgsql parameter contracts and transaction
ordering for separately authorized current-session denial and monotonic account
cutoff. It is not an executable migration and installs no writer endpoint.
Production writer identity, privileged event integration, supported provider
operations and frontend error handling must be reviewed before rollout. Ordinary
self-logout cannot select a foreign user or other device. Do not grant direct
denial-table writes to the current runtime to make this convenient. Commit local
denial before acknowledging API revocation; provider failure must not remove that
denial. A failed commit must not be reported as successful immediate revocation.

## Effective boundary, races and multiple instances

Revocation is effective for **admission checks whose READ COMMITTED statement
snapshot starts after the denial/cutoff commit on the same authoritative primary**.
An operation admitted before that commit may finish. An overlapping lookup may
observe the earlier snapshot and be admitted; this is explicitly tested. No claim
of cancelling in-flight payments or serializing operation commits is made. A
stronger requirement needs separately designed transaction fencing/locking.

All instances must query the same primary on every marked request, without a
read replica, stale snapshot, positive TTL, Redis memory authority or outage
fallback. Persistent records survive API restart. Public routes remain available
on authority failure. Existing domain ownership/lifecycle checks still run after
admission; session validity alone never authorizes a transaction or another user.
The backend-supplied verified claims remain a trust boundary: this does not
protect against total API compromise or privileged database administration.

## Executed isolated checks

[Application results](evidence/CONFIGURATION_07_APPLICATION_TESTS.json): actual
Kestrel loopback HTTP, actual SupabaseJwtPolicy/JWTBearer, actual middleware,
ephemeral fixture signing keys, synthetic file-persisted authority only.
Cases cover valid/revoked/expired JWT, wrong signature/issuer/audience, missing
session and mismatched subject; cross-account and other-device self-logout403;
revoked request blocked before operation effects; independent session survival;
account cutoff, refreshed JWT resistance and post-cutoff session; restart;
authority outage/recovery, disabled marker, deadline, no positive cache,
expired-denial handling, inactive account, race and concurrent post-commit denial.
Public and deliberately unmarked routes stay available. No genuine account
session was invalidated, suspended or reset. Fixture file is removed on exit.

Separate18 recording-ADO assertions check the actor transaction protocol. Existing
JWT14, request-protection39, legacy revocation61 and analytics cache12 checks also
ran. None proves PostgreSQL RLS or hosted revocation. Real database acceptance,
writer transaction behavior, hosted provider event integration, multi-instance
primary behavior and installed SQL plans remain blocked/unverified as itemized in
[isolated acceptance](../database/proposals/configuration-07/ISOLATED_ACCEPTANCE.md).

## Performance and capacity

The JSON results contain50sequential ordinary versus guarded HTTP samples,
median/p95 and exact fixture-authority call counts0/50. This measures actual
middleware/JWT + synthetic authority, not database latency or a production SLA.
The runtime report separately measures20live health/SELECT1 samples without
installed SQL. Neither is an RLS/post-activation benchmark. Proposed fresh guard
adds exactly one SQL command and rental per marked request; actor pilot adds
identity lookup + local setting + transaction boundaries to the business work.
Real SQL execution/plan, acquisition distribution and concurrent pool contention
must be measured in isolated PostgreSQL first. No positive TTL or increased pool
limit is an acceptable workaround. VerifyFull and existing maximum4 remain.

## Consolidated activation gate

Use [lead actions](../testing/NON_FUNCTIONAL_LEAD_ACTIONS.md) for the single remaining
gate: compatible isolated PostgreSQL; real acceptance and median/p95/pool evidence;
review writer/provider integration and route coverage; account for deferred
Configuration06 operational backup; inspect role/policy/function/default ACL
preflight; explicit approval for exact SQL and a narrow sensitive-route cohort.
Then migration registration, read-only postflight and account/workflow acceptance.
No blanket global session invalidation or hosted RLS is authorized by this report.
Disable the route pilot first for rollback; preserve committed denial audit before
separately authorized object removal. Rollback never deletes provider sessions or
marketplace records.83 hosted entries, two promotion indexes, five timestamp
discrepancies, Config01–06 limitations and both ledger totals remain unchanged.
