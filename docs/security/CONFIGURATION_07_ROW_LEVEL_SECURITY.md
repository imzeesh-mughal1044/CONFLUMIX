# Configuration07 — Database access isolation

30 December 2026. **Read-only hosted audit and isolated application preparation
complete; hosted RLS activation NOT performed. PostgreSQL policy acceptance is
blocked by the absence of a compatible approved isolated PostgreSQL instance.**
Configuration06 operational backup remains deferred. Configuration08 is outside
this assignment.

## Current verified catalogue

Source: Supabase MCP bounded read-only metadata transactions, statement timeout10s,
project `ddjwwkhvtcmuwkjjukbk`. No application/Auth rows, secrets or Storage bytes
were exported. Full metadata: [audit](evidence/CONFIGURATION_07_DATABASE_AUDIT.json)
and [column/view supplement](evidence/CONFIGURATION_07_DATABASE_SUPPLEMENT.json).

| Schema | Tables | RLS enabled | Without RLS | FORCE RLS |
|---|---:|---:|---:|---:|
| app |115|25|90|0|
| ref |15|7|8|0|
| auth |27|16|11|0|
| storage |10|10|0|0|

The app schema also has one `task_required_skill` view owned by postgres with
`security_invoker=true`. No materialized view was found in app/ref. Existing RLS
does not by itself mean owner enforcement: table owners normally bypass it;
superuser/BYPASSRLS bypass remains even with FORCE. Restricted runtime is not a
table-owner member and has none of those privileges. RLS also does not protect
TRUNCATE, which must remain denied by grants.

A final wider schema check also inventoried14analytics views and3materialized
views: [definitions/ACLs](evidence/CONFIGURATION_07_ANALYTICS_VIEWS.json). These
17owner-context projections have no security_invoker option; the server-only
conflumix_analytics role can SELECT them, while browser and API-login schema/read
access is denied. Owner-context views may bypass underlying RLS; materialized
contents are protected by grants, not base-table RLS. Do not grant them to browser
roles or assume tenant-aware RLS automatically protects their existing contents.
No policy/view option/refresh was changed. Inventory totals are167tables plus
15ordinary views and3materialized views,185relations overall.

**Missing RLS is a defense-in-depth gap, not evidence of browser exposure.** Both
anon and authenticated lack effective app/ref schema+table DML and column access.
Supplementary inspection explicitly checked column-only grants. Live REST
schema probes and owner/foreign API checks are recorded separately in
[runtime acceptance](evidence/CONFIGURATION_07_RUNTIME.json). No direct privileged
browser database access has been added.

All31 inspected SECURITY DEFINER functions have an explicit search_path
configuration; none has effective anon/authenticated execution in the audited
scope (app/ref plus definers in public/auth/storage). Fixed-path presence does
not prove each function body safe against every attack. Existing function ACLs,
policies and ownership are retained for review in the catalogue. No blanket
EXECUTE or schema grant is proposed. `conflumix_api_login` inherits the restricted
`conflumix_app` role, not a provider/admin/owner role.

Default privileges are owner-and-schema specific: postgres/app defaults grant
CRUD to conflumix_app, ref read to conflumix_app, functions default to owner only.
Provider-managed public/storage/GraphQL defaults are broader and must not be
copied into app/private schemas. Future objects created by a different owner or
in a different schema need fresh ACL review. A schema denial today must not be
treated as permission to add browser USAGE later.

Storage has13 existing owner-folder policies covering FORGE attachments/profile,
product media, seller shop uploads and seller verification. These use Auth
identity through the supported Storage/PostgREST context; this differs from raw
Npgsql. No update policy or access for another bucket is inferred. Public
catalogue media stays in a private bucket behind the server proxy. HAVEN bucket
access stays server-mediated where no browser policy exists. Of8buckets,7are
private; seller-shop-media is already public for storefront branding. That
intentional public branding bucket is distinct from private product and
verification/need/organization/attachment media. No bucket setting changed.

## Complete table classification

[Classification CSV](evidence/CONFIGURATION_07_TABLE_CLASSIFICATION.csv) contains
every167table plus18application/analytics views, current owner/RLS/FORCE, access mechanism and qualified
notes. Regenerate with `python scripts/Classify-Configuration07.py`; an unknown
business relation causes failure instead of silent default classification.

| Primary purpose | Relations | Access design |
|---|---:|---|
| A public reference content |13|API-filtered projections, restricted direct grants; import/staging not classified public|
| B backend-private operations |6|Narrow grants and explicit operation authorization|
| C user/participant resources |31|Backend ownership/participant checks; narrowly piloted RLS only after consumer integration|
| D seller/store resources |24|Store membership, individual/commercial RELAY distinction and lifecycle checks|
| E organization resources |14|Organization ownership plus donor/claimant/source-owner participation as appropriate|
| F financial/transaction history |31|Participant-scoped reads; trusted provider/lifecycle writes, not owner-editable ledgers|
| G administration/verification |7|Separate verified administrative authorization; ownership alone insufficient|
| H analytics/engagement |22|Includes17analytics views/materialized views; server-only grants, audience isolation and privacy thresholds|
| I provider-managed Auth/Storage |37|Supported provider security, no blanket replacement policies|

Primary purpose is not an exclusive owner predicate. Child tables inherit
authorization through domain parents; claims/handovers, tasks/assignments,
orders/payments and sponsored contributions have multiple distinct participants.
Reference content being public does not authorize direct browser schema access.
No policy was added merely to improve totals.

## Narrow RLS pilot and backend integration

Versioned exact SQL is under
[configuration-07](../database/proposals/configuration-07/ISOLATED_ACCEPTANCE.md),
outside `supabase/migrations` so an ordinary deployment cannot replay it.
`v01_user_setting_rls.sql` targets ONLY `app.user_setting`: ENABLE+FORCE, one
FOR ALL policy for conflumix_app, USING/WITH CHECK on the internal user UUID in
`conflumix.actor_id`. Missing context yields no rows/failed inserts; malformed
context fails closed. No auth.uid() assumption, browser grant, worker bypass,
administrative role claim or global marketplace policy is introduced.

`apps/api/DatabaseActorTransaction.cs` is an unrouted integration helper. It accepts
an unopened dedicated lease from the existing restricted datasource, checks a
validated principal with exactly one UUID sub, opens one READ COMMITTED
transaction, resolves an active app_user by parameterized Auth subject, then
calls parameterized `set_config('conflumix.actor_id',@actor,true)`. The callback
receives that exact lease, transaction and internal UUID. It commits only after
successful uncancelled completion, otherwise rolls back, then closes. No
persistent connection-level actor setting is used; normal pool reset stays on.

This is an application-supplied identity trust boundary. RLS limits accidental
missing ownership predicates, not a fully compromised API or arbitrary SQL
execution by a caller who already controls the runtime connection: that caller
can set a custom GUC. Backend authentication, parameterization, ownership and
operation authorization remain necessary. FORCE does not create administrative
or worker eligibility. One shared pool remains max4, with VerifyFull preserved.

**Do not activate the pilot yet.** `ProfileStore`, `AccountProfileEndpoints`,
`AccountReadModels`, `AccountReviewReadModels`, `ReuseDiscoveryEndpoints`,
`ReusePublicListingEndpoints`, `ReuseReviewEndpoints` and `TroveReviewEndpoints`
consume user_setting. First-login initialization and public contact preferences
need explicit safe paths; an owner-only setting would otherwise hide required
rows. Those normal consumers were not silently replaced by this pilot. Existing
marketplace actor GUCs and authorized public/background paths are unchanged.
The proposal requires an explicit reviewed-consumer acknowledgment and rejects
unexpected prior policies/RLS or a privileged runtime baseline.

## Verification and limits

The real ASP.NET/JWT pipeline and recording-ADO protocol checks are in
`tests/backend/AccessIsolation.Tests`; [sanitized results](evidence/CONFIGURATION_07_APPLICATION_TESTS.json)
distinguish them from PostgreSQL. The ADO tests check valid/invalid principal,
parameterization, same transaction, owner mapping, commit, rollback, cancellation,
closed-lease reuse and overlapping independent leases. They do not simulate a
policy engine or prove PostgreSQL GUC cleanup, Npgsql pool reuse or SQL plans.

No `psql`, postgres, Docker or Supabase CLI and no isolated5432/55432 listener
were found. [Exact isolated acceptance contract](../database/proposals/configuration-07/ISOLATED_ACCEPTANCE.md)
lists owner/foreign INSERT/UPDATE/DELETE, absent actor, pooled reuse, rollback,
cancellation, concurrent users, worker/admin/public/Storage cases and indexed
session-function checks. Actual PostgreSQL execution is explicitly BLOCKED;
seller/store/organization joined RLS is not implemented by this one-table pilot.
Read-only live API owner/foreign tests are application authorization evidence.

## Approval packet and execution safety

Order after separate lead approval and prerequisites: fresh `v01_preflight.sql`,
isolated tests, complete consumer/writer review, review deferred backup risk,
versioned migration registration through the established CLI workflow, narrow
pilot transaction, read-only `v01_postflight.sql`, account/workflow checks, then
separately approved route cohort. Do not apply an unnumbered proposal file through
an unrelated migration runner. No hosted execution was authorized or performed.

The RLS change requires the table owner/maintenance privilege, not runtime
elevation. ALTER TABLE takes a strong relation lock; lock_timeout2s and
statement_timeout30s make lock contention abort rather than wait indefinitely.
Do not retry automatically during evaluation traffic. The transaction changes
only policy/catalogue state and rolls back atomically on error. The owner-index
predicate is simple, but real EXPLAIN/latency evidence is still required.

`v01_user_setting_rls.rollback.sql` restores the audited no-policy/no-RLS baseline
without changing rows/grants; stop the pilot first and verify baseline has not
changed. Never use blanket DROP POLICY, CASCADE, ownership reassignment or history
repair. Session SQL has a separate transaction/rollback and no dependency on
user_setting activation. Neither changes the83 hosted migration entries, both
promotion indexes or the five documented timestamp discrepancies. No hosted SSL
enforcement, lifecycle write activation, record/account mutation, backup/restore,
role expansion, payment, deployment or Git write occurred.

Compliance remains **23 complete/71 partial/2 blocked** and **5 verified/2
implemented-unverified/174 partial/35 blocked/31 N/A**. This audit and pilot do
not constitute global RLS or production acceptance.
