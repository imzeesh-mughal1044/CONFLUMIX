# Configuration07 — final A–O handover

30 December2026. **All independently executable preparation and application checks completed. Hosted activation is not approved or performed. Actual PostgreSQL acceptance remains blocked. Stop at Configuration07.**

## A. Repository integration baseline

Current branch feature/security-and-nonfunctional-hardening; lead merge2bac936 integrated main. Entry worktree clean; no active merge conflicts. Source edits remain uncommitted. No Git writes. Previous merge marketplace/UI/security implementations were preserved; only optional backend isolation integration, tests and documentation changed.

## B. Current database inventory

Fresh bounded MCP read-only audit:167tables (app115/ref15/auth27/storage10), plus15views/3materialized views. App25RLS/90without; ref7RLS/8without; auth16RLS; storage10RLS; FORCE0. Runtime remains restricted/nonowner/no administrative or BYPASSRLS capability.31audited SECURITY DEFINER functions have fixed explicit search paths and no effective browser execution in the inspected scope. All83hosted migration entries and both promotion indexes verified present. Five documented timestamp discrepancies preserved.

## C. Actual exposure findings

No effective browser schema+table/column access to app/ref/analytics. Direct anon/authenticated app/ref REST limit-zero requests returned406. Private product bucket direct/foreign reads denied400 while approved public proxy returned200.7of8buckets private; existing seller-shop-media branding bucket intentionally public. No bucket/policy change.17analytics owner-context views/materialized views are server-role-only; their ownership/materialization must be considered before future tenant RLS rollout. Worktree pattern scan separately recorded, with its limits.

## D. Table-level classification

Every167table and18views/materialized views classified in [CSV](../security/evidence/CONFIGURATION_07_TABLE_CLASSIFICATION.csv): A13/B6/C31/D24/E14/F31/G7/H22/I37 relations. Classification specifies restricted grants, backend ownership/participant/administrative rules, scoped combined RLS candidates or provider security. Public reference content stays API-mediated; claims/transactions are not reduced to a single owner.

## E. Proposed RLS architecture

ASP.NET modular monolith and restricted Npgsql pool remain. Unrouted DatabaseActorTransaction verifies unique Auth subject, maps active internal UUID, binds parameterized transaction-local actor on one transaction/lease, commits or rolls back/closes. Custom GUC is trusted server context, not cryptographic proof against a compromised API. No auth.uid() assumption, browser grant, persistent session-level identity, admin/worker bypass or global policy.

## F. RLS implementation and isolated verification

Exact one-table user_setting ENABLE+FORCE proposal and rollback prepared.18recording-ADO protocol assertions pass, including owner mapping, parameters, commit/rollback/cancel/reuse and overlapping independent leases. They do **not** prove PostgreSQL RLS/GUC/pool behavior. No compatible isolated PostgreSQL/psql/Docker/Supabase CLI was available. Real SQL positive/negative owner/foreign DML, joined seller/organization/admin, worker/public paths, pooled reuse and query plans remain blocked or require a later scoped policy. [Exact contract](../database/proposals/configuration-07/ISOLATED_ACCEPTANCE.md) prepared. Existing user_setting provisioning/public-preference consumers still require migration before activation.

## G. Immediate revocation implementation

Actual middleware integrates after existing JWT authentication/authorization. Marked endpoints need verified sub/session_id/exp and fresh authority;401denial,503outage/deadline, no positive cache. Same datasource, one typed SQL command; maximum2s deadline. Persistent denial/cutoff SQL and owner-only writer contracts prepared. Live routes unmarked/default-off.207actual HTTP/JWT fixture assertions pass with synthetic persisted authority, including local logout/second device, different concurrent accounts, cutoff, refresh-iat resistance, restart, outage, races, expired-denial handling and revoked-request side-effect prevention. No genuine session invalidated. Admission snapshot starts after revocation commit → rejected; already admitted work may finish.

## H. Security and marketplace regression

Release API build PASS,0warnings/0errors. JWT14, request protection39, legacyrevocation61, analytics-cache12cases pass. Existing GET-only FORGE/shared27, FORGE48 and HAVEN50 assertions pass. Dedicated current runtime checks:43of44pass; existing HAVEN organization matching returns503under unchanged freshness gate. All3approved accounts authenticate; TROVE, professional/community RELAY, FORGE publisher/solver, HAVEN owner/contributor, shared buyer and private-media checks pass. No frontend source changed; no new comprehensive frontend build/visual acceptance claimed. No payment, destructive CRUD, password reset or genuine logout.

## I. Performance measurements

| Measurement | Median ms | p95 ms | Scope |
|---|---:|---:|---|
| Ordinary authenticated route |0.4547|0.6314|50loopback actual JWT/HTTP,0authority calls|
| Guarded route |0.4243|0.7423|50loopback actual middleware,50synthetic authority calls|
| Live API health |2.265|14.529|20real existing-route samples|
| Live database SELECT1 health |118.634|414.585|20real existing restricted-pool samples|

Synthetic timing variance is not a speedup/SQL-overhead claim. Actual proposed SQL/RLS latency and acquisition median/p95 are unmeasured. Existing whole-process cumulative pool/acquisition/query telemetry is saved separately, not a per-guard distribution. VerifyFull, session5432, max4/min0/reset-on-close preserved; no new pool. Fresh guard design adds1SQL round trip/rental per marked request; actor helper adds lookup/local-context commands and transaction boundaries. No TTL/privilege/connection-limit workaround.

## J. Exact proposals and rollback

Under docs/database/proposals/configuration-07: v01_preflight.sql; v01_user_setting_rls.sql and .rollback.sql; v01_session_revocation.sql and .rollback.sql; v01_postflight.sql; v01_operator_writes.sql (parameter contract, not runnable migration); ISOLATED_ACCEPTANCE.md. No file added to automatic supabase/migrations. Later execution requires isolated acceptance, consumer/writer review, backup-risk decision, explicit exact approval and proper CLI registration. Separate transactions, lock_timeout2s/statement_timeout30s; no automatic retry/history repair. Stop pilot traffic first for scoped rollback and retain committed denial audit. No CASCADE or Auth/business-record deletion.

## K. Changed files

All current task files are recorded in [verification manifest](../security/evidence/CONFIGURATION_07_VERIFICATION.json). This handover and final verification/evidence files also form part of the change.

- `apps/api/DatabaseActorTransaction.cs`
- `apps/api/ImmediateSessionRevocation.cs`
- `apps/api/Program.cs`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/DATABASE_ARCHITECTURE.md`
- `docs/database/SECURITY_AND_RLS.md`
- `docs/database/proposals/configuration-07/ISOLATED_ACCEPTANCE.md`
- `docs/database/proposals/configuration-07/v01_operator_writes.sql`
- `docs/database/proposals/configuration-07/v01_postflight.sql`
- `docs/database/proposals/configuration-07/v01_preflight.sql`
- `docs/database/proposals/configuration-07/v01_session_revocation.rollback.sql`
- `docs/database/proposals/configuration-07/v01_session_revocation.sql`
- `docs/database/proposals/configuration-07/v01_user_setting_rls.rollback.sql`
- `docs/database/proposals/configuration-07/v01_user_setting_rls.sql`
- `docs/frontend-flow.md`
- `docs/security/CONFIGURATION_07_ROW_LEVEL_SECURITY.md`
- `docs/security/CONFIGURATION_07_SESSION_REVOCATION.md`
- `docs/security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/security/SESSION_AND_TOKEN_SECURITY.md`
- `docs/security/SESSION_REVOCATION_EXACT_PROPOSAL.md`
- `docs/security/evidence/CONFIGURATION_07_ANALYTICS_VIEWS.json`
- `docs/security/evidence/CONFIGURATION_07_APPLICATION_TESTS.json`
- `docs/security/evidence/CONFIGURATION_07_DATABASE_AUDIT.json`
- `docs/security/evidence/CONFIGURATION_07_DATABASE_SUPPLEMENT.json`
- `docs/security/evidence/CONFIGURATION_07_FINAL_CATALOGUE_CHECK.json`
- `docs/security/evidence/CONFIGURATION_07_FINAL_HEALTH.json`
- `docs/security/evidence/CONFIGURATION_07_LEDGER_RECONCILIATION.json`
- `docs/security/evidence/CONFIGURATION_07_RUNTIME.json`
- `docs/security/evidence/CONFIGURATION_07_RUNTIME_CONFIGURATION.json`
- `docs/security/evidence/CONFIGURATION_07_TABLE_CLASSIFICATION.csv`
- `docs/structure.md`
- `docs/testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md`
- `docs/testing/NON_FUNCTIONAL_LEAD_ACTIONS.md`
- `docs/testing/NON_FUNCTIONAL_PENDING_APPROVALS.md`
- `docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md`
- `scripts/Classify-Configuration07.py`
- `tests/backend/AccessIsolation.Tests/AccessIsolation.Tests.csproj`
- `tests/backend/AccessIsolation.Tests/ActorProtocolTests.cs`
- `tests/backend/AccessIsolation.Tests/Program.cs`
- `tests/backend/configuration07_readonly.py`
- `workflow.md`

## L. Compliance totals

Original96and247full requirement bodies reconcile exactly.96:23complete/71partial/2blocked.247:5verified/2implemented-unverified/174partial/35blocked/31N/A. No status inflated. Configuration01–06evidence/limitations preserved; Config06operational backup remains deferred.

## M. Consolidated remaining lead gate

Provide an approved compatible isolated PostgreSQL environment; require real SQL/pool/plan/latency acceptance; review all user_setting consumer migration and narrow revocation writer/provider event integration; account for deferred operational backup; then approve exact registered migrations and named sensitive-route cohort after fresh catalogue preflight. [Single lead procedure](NON_FUNCTIONAL_LEAD_ACTIONS.md). No blanket global revocation/RLS/role expansion requested or performed.

## N. Outstanding limitations

Actual PostgreSQL policy/function/pool verification and installed overhead blocked; runtime activation not completed; writer/provider/dashboard timeout/password-change event semantics not accepted; existing HAVEN matching freshness503persists. Owner-context analytics views/MVs need explicit review before any future grant or RLS expansion. Source tests and live read-only probes do not establish global production compliance. No Config08.

## O. Final service health

Final owned group was restarted through the established launcher. HTTP200at web3000 `/`, API5000 `/health` and `/health/db`, analytics8000 `/health`. [Final health/owners/tool availability](../security/evidence/CONFIGURATION_07_FINAL_HEALTH.json). Services left running for acceptance. No unrelated process terminated.

Primary reports: [RLS](../security/CONFIGURATION_07_ROW_LEVEL_SECURITY.md) and [session revocation](../security/CONFIGURATION_07_SESSION_REVOCATION.md).
