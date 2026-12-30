> **Superseded disposition — Configuration04/05,30December2026:** lead deferred removal. Index selection/evaluation is complete; preserve both indexes and all83migration entries. No DDL/history repair/client installation is authorized or pending execution in this assignment. The proposed procedure below is historical, not a current approval request.

# Configuration 03: fresh indexing preflight and execution gate

30 December 2026, Pakistan time. **Fresh catalogue preflight PASS; DROP NOT EXECUTED.** This is the final handover for the work currently possible under the request. No migration/history entry is created and the schema reference retains both indexes.

## A. Fresh preflight

Supabase MCP is now connected to project `ddjwwkhvtcmuwkjjukbk`. `get_project_url`, `list_migrations` and read-only SQL succeeded. Independent read-only preflight through the existing restricted Npgsql VerifyFull connection also passed. Its repeatable-read transaction was rolled back; no certificate path or credentials are exported.

| Check | Fresh result |
|---|---|
| Candidate | `app.idx_promotion_store_enabled`, exists, valid/ready/live |
| Retained | `app.ix_promotion_store_schedule`, exists, valid/ready/live |
| Table/access method | Both ordinary indexes on ordinary `app.promotion`, B-tree |
| Definition | `(store_id, enabled, start_date, end_date)` |
| Keys / opclasses | Both `2 8 6 7` / `10065 10003 3122 3122` |
| Collations / direction options | Both `0 0 0 0` / `0 0 0 0` |
| Attributes / INCLUDE | Four keys, four total attributes, no INCLUDE difference |
| Predicates / expressions / storage options | Null for both |
| Tablespace / null-distinct semantics | Identical |
| Uniqueness / primary / exclusion / replica identity | False for both |
| Constraint / index-or-table partition / incoming dependencies | None for either |
| Size | 16,384 bytes each |
| Concurrent builds / conflicting target locks | Zero observed in MCP and restricted snapshots |
| Expected predicate plan | Index Scan on **ix_promotion_store_schedule**, all four conditions in Index Cond |

All nine promotion constraints are validated: five check constraints, two foreign keys, primary key and composite unique constraint. Their definitions were captured. Counts and locks are point-in-time observations, not a maintenance-window reservation; repeat preflight immediately before any approved execution.

## B. Maintenance identity

The MCP SQL session reports maintenance identity `postgres`, can act as the promotion table owner, is not a superuser, and can read authoritative migration history. No credential was requested, extracted or copied. The independent application login cannot act as owner, cannot read migration history, and retains its restricted attributes. No role expansion occurred.

## C. Exact execution status and blocker

**NOT EXECUTED.** Configuration03 section6 explicitly requires stopping before DDL if standalone concurrent DDL cannot safely be reconciled through the established migration tooling, and presenting the reconciliation procedure for approval. That gate still applies after MCP reconnection.

The exposed MCP `apply_migration` interface accepts only name/query, without a nontransactional option. `execute_sql` exposes only query, without a dedicated-session handle or autocommit contract, and directs DDL to the migration tool. It is not established that separate SET/DROP/RESET calls share one session. No unsafe transaction escape, experimental DROP or history manipulation was attempted to discover behavior. No established project-approved standalone/history-repair procedure was found. `psql` and `supabase` are not available on PATH in this environment; no replacement owner credential/client was installed.

This is an execution-procedure gate, **not an unavailable-MCP or missing-owner-permission gate**. Approve the concrete procedure below and provide its dedicated maintenance client before execution. Approval to remove only the named duplicate remains the candidate scope; no second index change is proposed.

## Dâ€“H. Counts, regressions, performance and history

| Item | Actual observation |
|---|---|
| app/ref indexes before / final unchanged state | **420 / 420**, both snapshots before any DDL |
| Non-system indexes, wider scope | 572 in restricted preflight; not comparable to the app/ref-only 420 count |
| Retained index / constraints | Valid/ready/live; nine validated constraints captured; no executed change to compare |
| Promotion plan | Retained Index Scan; empty/sentinel-store predicate, not genuine discounted-price acceptance |
| Measured SQL execution | MCP EXPLAIN execution1.261ms, planning5.819ms (n=1); restricted execution0.040ms, planning0.332ms (n=1) |
| Client round trips | Five restricted predicate reads:108.445,190.830,206.545,110.279,157.932ms; median157.932ms |
| Performance after removal | **Not measured: removal did not happen.** No write-speed gain claimed; current duplicate occupies16KiB |
| Promotion prices / HTTP account / approved rollback CRUD regression | **Not run for Configuration03**, because DDL execution is gated; earlier Configuration01 tests are historical, not fresh post-index evidence |
| Business records | No business writes; only catalog/EXPLAIN/SELECT diagnostics |
| Authoritative history | **83 entries**, latest `20261224172243_shared_marketplace_engagement`; no indexing entry added or marked applied |

The exact SQL baseline and catalogue output are saved outside the repository under approved `NON-FUNCTIONAL-VERIFICATION/configuration-03`: `mcp-readonly-evidence.json` and `restricted-verifyfull-preflight.json`. The diagnostic helper builds with zero warnings/errors. The earlier cancelled build is not counted as a pass; the resumed build and actual read-only run succeeded.

## Proposed nontransactional execution and history procedure â€” approval required

No commands in this section have been executed. This is the concrete reviewable proposal required by section6, not an already approved project procedure.

1. Approve this standalone execution plus **post-success history-only repair** as one coordinated operation. Confirm a no-concurrent-DDL window. Using the existing maintenance authority, verify current project, both exact index definitions, all dependencies, constraints and eligible promotion responses immediately before execution. Preserve a sanitized constraint/catalogue baseline and promotion eligibility/displayed-price responses. Do not proceed if the proposal no longer matches.
2. Provision an approved dedicated PostgreSQL client with an owner-capable maintenance connection independently of the restricted API login. Use a private libpq service named `conflumix-maintenance`, outside the repository, configured with the existing session pooler/5432, `sslmode=verify-full`, the approved readable `sslrootcert`, correct maintenance username and connection timeout. **Do not put a password in that file or a command/URL.** `psql -W` supplies its masked terminal prompt. Do not extract MCP credentials, reset passwords or grant the application login DDL rights.
3. Choose an unused 14-digit version `V` after checking local filenames and all83/current hosted versions. Prepare exactly `supabase/migrations/V_drop_duplicate_promotion_store_enabled.sql` containing only the five approved statements below (plus explanatory comments). Do not create that pending file until the standalone replay policy is approved. Record its SHA-256 in the execution manifest. This file must be dispatched in autocommit mode on **every target, including future fresh restores**, rather than fed to a transaction-wrapping migrator. A comment alone is not an executable dispatcher. Approve/document that replay procedure before live execution; do not leave an unrecognized pending file for a generic db push.

```sql
SET lock_timeout = '2s';
SET statement_timeout = '2min';
DROP INDEX CONCURRENTLY app.idx_promotion_store_enabled;
RESET statement_timeout;
RESET lock_timeout;
```

4. Execute the reviewed file once in a dedicated maintenance session. `psql` dispatches file statements separately with autocommit; do not pass `-1`/`--single-transaction`, add BEGIN, or run it through `apply_migration`. Example PowerShell command after the client and private service are approved/configured:

```powershell
psql -X -W 'service=conflumix-maintenance' -v ON_ERROR_STOP=1 -v AUTOCOMMIT=on -f '<reviewed-migration-file>'
```

If any statement fails, stop and inspect index existence/valid/ready/live and dependencies through MCP before any further DDL. Session closure resets session settings. Do not blindly retry after a timeout or claim the index was restored automatically. No CASCADE or IF EXISTS/IF NOT EXISTS.

5. Before touching history, verify candidate absent; retained valid/ready/live; nine constraints byte-for-byte equivalent to the recorded definitions; app/ref count419 if no other coordinated change; same retained plan; actual promotion eligibility/prices and TROVE operational reads; genuine approved account access; representative rollback-only CRUD with no residue; DB and application health. If any verification fails, diagnose and use the bounded restoration below only when necessary and after inspecting current state. Record actual durations, never an invented write-speed improvement.
6. **Only after successful actual DROP and postflight**, use the approved Supabase CLI's history repair to record that exact version without replaying its SQL. On current CLI v3 syntax (verify installed `--help` first), the reviewable commands are:

```powershell
$approvedVersion = '<the-actual-reviewed-14-digit-version>'
supabase migration list --remote=ddjwwkhvtcmuwkjjukbk
supabase migration repair $approvedVersion --status applied --remote=ddjwwkhvtcmuwkjjukbk
supabase migration list --remote=ddjwwkhvtcmuwkjjukbk
```

This proposed history mutation requires the section6 approval. It must target only `V`, must not mark unexecuted work applied, and must not use migration up/db push to replay the DROP. Verify the single inserted authoritative entry through MCP, associate version/name with the exact reviewed SQL/hash and execution evidence, and retain all83 previous entries. Current CLI repair changes history rather than executing the migration. Do not use a dummy/no-op apply_migration, fabricate a version, directly edit old history or reconcile unrelated existing local/remote discrepancies. CLI auth/maintenance secrets stay outside chat, argv and Git.
7. If DDL succeeded but recording fails, report **schema changed/history pending**, stop other migration activity and complete the approved history-only repair after catalogue verification; never repeat the DROP. If restoration is needed before history is recorded, record the actual restoration and do not mark removal applied. If removal was already recorded, preserve that history and capture any subsequent restoration as its own explicitly approved maintenance event/version, rather than deleting or rewriting history.

### Exact restoration definition

Only when the candidate is absent and restoration is actually necessary, execute independently outside a transaction using the same bounded dedicated-session procedure:

```sql
SET lock_timeout = '2s';
SET statement_timeout = '2min';
CREATE INDEX CONCURRENTLY idx_promotion_store_enabled
ON app.promotion USING btree (store_id, enabled, start_date, end_date);
RESET statement_timeout;
RESET lock_timeout;
```

If an invalid candidate exists, report its exact state and stop; removal/recreation requires a separately reviewed recovery action. Do not use the restoration to create an additional index or conceal invalid state.

## Hosted authentication decisions supplied by the lead

Recorded as **lead-reported decisions/current settings**, not independently verified dashboard configuration or successful genuine-factor acceptance:

- Minimum password length8; existing login passwords unchanged.
- Email OTP expiration600seconds.
- Existing rate limits and session settings retained; no new values invented.
- TOTP enabled; genuine MFA enrollment/challenge/recovery acceptance pending.
- CAPTCHA explicitly deferred.
- Leaked-password protection unavailable on the current plan; no plan upgrade requested.

No Auth/provider/password/SSL-enforcement setting was changed for this indexing task.

## Iâ€“L. Documentation, totals, limitations and service state

Indexing/reference/migration documents, original96-point ledger, applicable Word-control evidence, non-functional handover, pending approvals and lead guide are updated to distinguish successful preflight from **unexecuted** DDL. Original requirements/status totals remain unchanged: Ledger A23complete/71partial/2blocked; Ledger B5verified/2unverified/174partial/35blocked/31N/A. Index selection point22 was already complete; dropping its candidate does not close unrelated partial requirements.

At task entry, all four local HTTP probes failed and there were **no listeners on ports3000/5000/8000**. A subsequent ownership inspection again found no listeners. They were already stopped, not stopped by this task. No duplicate/replacement services were started after the explicit execution gate was identified. Database connectivity is healthy via MCP and restricted VerifyFull, but local web/API/analytics health is **NOT VERIFIED HEALTHY / stopped**. Final health observation at30December2026 19:32:43PKT is recorded in `configuration-03/health-final.json`: all four HTTP probes unavailable, zero listeners. No old Configuration01 health result is reused as current.

**Remaining lead action:** approve the proposed dedicated-session/autocommit execution and history-only reconciliation/replay procedure, make its approved client/session available, and coordinate a fresh preflight and application-service acceptance window. Do not interpret reconnection or this report as completed index removal. Configuration03 pauses at this prerequisite; no unrelated configuration follows.

References: [PostgreSQL17 concurrent DROP restrictions](https://www.postgresql.org/docs/17/sql-dropindex.html); [Supabase history repair](https://supabase.com/docs/reference/cli/supabase-migration-repair); [existing exact proposal](PROMOTION_DUPLICATE_INDEX_FINAL_PROPOSAL.md); [selection review](NON_FUNCTIONAL_INDEX_SELECTION_REVIEW.md).
