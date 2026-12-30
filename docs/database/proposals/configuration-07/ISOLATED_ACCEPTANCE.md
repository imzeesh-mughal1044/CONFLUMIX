# Configuration07 v01 isolated PostgreSQL acceptance contract

30 December 2026. **Not executed: no compatible isolated PostgreSQL environment.**
The recording ADO tests are not substitutes for this contract. Do not run it on
the Supabase evaluation project. Do not install/create a new hosted project under
this assignment. Use a separately approved disposable PostgreSQL instance with
the hosted PostgreSQL major version, restricted roles and a schema-only fixture.
No production dump, credentials, Auth user or marketplace rows are required.

## Execution order and identities

1. Record `SELECT version()` and instance/database identity; verify it is isolated.
2. As fixture owner, create minimal `app.app_user(id,auth_user_id,status)` and
   `app.user_setting(user_id,locale)` with two synthetic UUID identities. Reproduce
   the catalogue's distinct owner and NOLOGIN `conflumix_app` / LOGIN test runtime
   membership. Neither runtime nor test browser role may own or bypass RLS.
3. Record preflight using `v01_preflight.sql`, omitting absent provider objects in
   this minimal fixture explicitly. Seed both users before policy activation.
4. In the same maintenance session, acknowledge the fixture-only consumer review:
   `SELECT set_config('conflumix.reviewed_user_setting_pilot','v01',false);` then
   execute `v01_user_setting_rls.sql`. This acknowledgment is not hosted approval.
5. Execute the actual `DatabaseActorTransaction` helper with Npgsql leases from
   one restricted datasource at max4, reset-on-close and VerifyFull if using TLS.
   Parameter names/commands below are Npgsql contracts, never interpolated SQL.
6. Use a separate minimal synthetic `auth.sessions` with RLS enabled, provider
   owner distinct from runtime; four session columns matching the fresh catalogue.
   Create test `anon`/`authenticated` roles without schema privileges. Apply
   `v01_session_revocation.sql` as the isolated maintenance owner.
7. Execute `v01_postflight.sql`; record only pass/fail and aggregate timings.
8. Run rollbacks in reverse order with the pilot API stopped; verify baseline
   grants and seed rows restored. Discard the isolated fixture through its owner.

## SQL assertions exercised through restricted leases

| Case | Exact operation / positive and negative expectation |
|---|---|
| Missing actor | `BEGIN; SELECT count(*) FROM app.user_setting; ROLLBACK;` returns0, not both users |
| Owner | `BEGIN; SELECT set_config('conflumix.actor_id',@actor,true); SELECT user_id FROM app.user_setting; COMMIT;` returns only actor |
| Foreign SELECT | Same owner context + `WHERE user_id=@foreign` returns0 |
| Foreign INSERT | `INSERT INTO app.user_setting(user_id,locale) VALUES(@foreign,'en')` fails42501; use a third absent foreign UUID to avoid unique-constraint ambiguity |
| Foreign UPDATE | `UPDATE app.user_setting SET locale='xx' WHERE user_id=@foreign` affects0 |
| Foreign DELETE | `DELETE FROM app.user_setting WHERE user_id=@foreign` affects0 |
| Owner UPDATE / INSERT / DELETE | Valid owner changes succeed inside rollback-only fixture transaction; seed original restored |
| Commit reuse | Return ownerA lease, acquire same physical backend via max1 fixture pool, absent actor sees0; ownerB seesB only |
| Rollback reuse | Throw after actorA setting; rollback/close; next transaction absent actor sees0 |
| Cancellation reuse | Cancel blocked fixture command; rollback/dispose; new lease must be usable, no actorA context |
| Overlap | Two leases/poolmax4, barrier after setting actorA/B; each sees only its own rows; no reused connection concurrently |
| Browser | `SET ROLE` to fixture anon/authenticated: no schema/table/column access even with an actor string |
| Admin | A claimed admin string does not bypass RLS; no administrative policy exists. Maintenance-owner behavior tested separately, never misrepresented as application authorization |
| Worker | Restricted worker missing actor denied; existing legitimate worker paths must be inventoried/migrated before activation, not granted BYPASSRLS |
| Public reads | Public API discovery does not query this fixture policy through an owner bypass. All actual consumers must be adapted before a real pilot; no global policy on listings/tasks/needs |
| Seller/store / organization | Not covered by the one-table owner policy. Execute existing application owner/foreign tests; joined membership RLS requires its own future exact policy and real SQL acceptance |
| Storage | Existing provider owner-folder rules and private proxy remain unchanged; actual anonymous/foreign signed-download denial tested read-only separately. No simulated Storage policy counted as hosted proof |

For each session-function case call
`SELECT private_session_guard.active_session(@subject,@session,@expires)` as the
restricted runtime. Seed synthetic sessions activeA1/A2/B1, expired/not_after and
inactive app user cases. Assert valid=true, wrong subject=false, unknown=false,
expired access=false, provider expiry=false, inactive user=false; insert a denial
as fixture maintenance owner, commit, then assert A1=false/A2=true from a second
connection and after service restart. Nominal denial expiry must not resurrect
an existing provider session. Commit a cutoff, assert old sessions and refreshed
JWTs remain denied, then new provider session created after cutoff succeeds.
Verify runtime/browser cannot read `auth.sessions`, private denial/cutoff tables,
change policy/owner or assume the NOLOGIN definer. Evaluate function `EXPLAIN
(ANALYZE,BUFFERS)` on synthetic data only and verify indexed `(id)` session lookup,
denial primary-key lookup and cutoff primary-key lookup. Test a cold connection,
pool reuse,50sequential and4concurrent callers, authority outage and cancellation.

## Performance evidence to capture

Separate API HTTP median/p95, connection rental and SQL timings;50samples,
nearest-rank p95, cold/warm distinguished. Baseline owner query vs transaction
lookup + actor setting + owner query; revocation adds one command/rental to the
existing pool. Include failed acquisitions and used/idle/max telemetry. Never
claim the loopback synthetic-authority benchmark measured these SQL costs.
