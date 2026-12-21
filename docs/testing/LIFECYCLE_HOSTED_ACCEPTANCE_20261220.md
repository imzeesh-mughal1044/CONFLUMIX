# Lifecycle hosted acceptance — 20 December 2026

**Later continuation:** Execution permission was granted. Restricted-role tests now pass31 rollback assertions,2 session-fence checks and14 extended checks (including8 actual competing-writer schedules). Exact cleanup verified zero fixtures remaining. Database testing is no longer blocked. Confirmed authenticated account defects were investigated and corrected afterward; lifecycle writes remain disabled pending authenticated acceptance. See [current corrective/runtime report](SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md). Details below retain the earlier historical checkpoint and are superseded where marked.

**Verdict: NOT READY FOR COMMIT / lifecycle enablement.** Migration application and catalog security postflight succeeded. Runtime ownership/quantity/state/concurrency and authenticated HTTP/browser acceptance remain unverified. This report supersedes the missing-MCP/unapplied status in earlier checkpoints, without changing their historical test results.

## Actual migration status

Supabase MCP returned the correct project URL, `https://ddjwwkhvtcmuwkjjukbk.supabase.co`. Hosted migration history was readable. Zeeshan's unchanged approved revised SQL was applied once through MCP `apply_migration`:

| Migration | Hosted version | Status |
|---|---|---|
| shared_account_address_archive | 20261219195149 | Previously applied; preserved and reverified, not replayed |
| shared_lifecycle_revised | 20261220090634 | Applied successfully in this continuation |

Canonical lifecycle SQL: `supabase/migrations/20261220090634_shared_lifecycle_revised.sql`. It matches `docs/database/migrations/SHARED_LIFECYCLE_REVISED_REVIEW.sql` byte-for-byte, SHA256 `38A7E05F9318B42BD7124854FCAD357922DC914CC4D78692EDFAC9E9C306B408`. The review file's old NOT APPLIED/approval comment is retained as part of the unchanged approved artifact; hosted history and this dated report establish its current status. The original pending proposal is superseded and must not be applied separately.

No existing role membership, runtime-role authority, default privilege or Storage policy was broadened. The approved migration grants only its defined new-table/column/function privileges. No other migration was applied. Lifecycle writes remain disabled in application configuration; application was not restarted or enabled as a substitute for acceptance.

## Hosted preflight — completed

- Correct project and migration history confirmed; both new lifecycle tables and four function names were absent. No lifecycle trigger-name conflict.
- All 42 referenced dependency columns found. Inspected existing marketplace CHECK constraints, HAVEN resource guard/history triggers and ownership paths, table ACLs/RLS, role memberships and privilege inheritance.
- The normal `conflumix_api_login` has SELECT on required shipment, return and refund dependencies. The narrower `conflumix_app` role does not have those extra direct grants; no grants were added to it as a workaround.
- Runtime, browser and analytics roles are not superusers and do not bypass RLS. Browser roles lack private `app` schema access.
- Inspected default privileges and Storage policies. `product-media`, HAVEN media/documents and verification buckets remain private. The previously public `seller-shop-media` bucket was not changed.
- No lock waiters or other transactions older than one minute at the preflight snapshot.
- Address `archived_at` exists as nullable timestamptz; archived/default CHECK remains validated. Browser address-table SELECT remains denied.

## Hosted postflight — completed, metadata only

- Lifecycle history version confirmed; acquisition table has RLS and its owner actor USING/WITH CHECK policy.
- All 12 table constraints are validated, including owner FK, positive bounded quantity, mode restrictions, state/destination shape, JSON snapshot and owner/request uniqueness. Destination unique index is defined by the approved SQL.
- 23 lifecycle triggers installed: lock/validation on 10 tables, plus the three destination-release triggers.
- Runtime table privileges are SELECT, INSERT and UPDATE of only `state`, `destination_id`, `updated_at`; no DELETE. Browser and analytics roles cannot SELECT/INSERT/DELETE. All these roles lack direct fence UPDATE.
- The three SECURITY DEFINER functions have fixed `pg_catalog,app` search paths and are not directly executable by runtime/browser/analytics roles. The invoker acquisition guard is executable by the normal API login through its existing membership.
- No test records: acquisition transitions 0; resources/listings titled `Rollback lifecycle verification` 0; fence revision 0 at the post-test verification snapshot. No genuine acquisition, address, order, refund, need or resource record was committed by these tests.

These are catalog assertions, **not** proof that trigger/RLS execution or concurrency behavior has passed.

## Runtime testing blocker — exact results

Prepared `tests/integration/shared_lifecycle_rollback.sql`: tests under the API role, using the existing eligible TROVE and RELAY acquisitions, with a final ROLLBACK. It covers actor absence/spoofing, owner read/write isolation, quantity exhaustion, duplicate request uniqueness, immutable-column privileges, destination matching/quantity, direct linked-cancellation denial, source inventory restoration/returns, HAVEN publication/withdrawal, released quantity and RELAY private-draft deletion. It makes no payment-provider call.

MCP execution stopped at `SET LOCAL ROLE conflumix_api_login` with **42501: permission denied to set role**. No membership was granted, and no definer/alternate privileged impersonation was introduced. The body did not run.

Prepared `tests/backend/SharedLifecycle.Tests` to connect using the API's existing normal restricted connection, assert its identity, execute the rollback matrix, and test two separate sessions against different fenced tables. Planned separate-session checks assert lock timeout 55P03 and stale REPEATABLE READ serialization failure 40001; they touch no business rows and commit only one internal fence revision. They do **not** constitute a two-successful-commit business-transition race.

The harness could not build/restore: **NU1301**, socket access forbidden to `api.nuget.org:443` inside the sandbox. The requested outside-sandbox test execution was rejected by the permission system with **`rejected by user`**. It was not retried through a different route. The runner and rollback matrix are **prepared, unexecuted**, and may need correction when first run. No runtime-role ownership, quantity, return/refund, destination-state or concurrency pass is claimed. Direct refund-resolution scenarios and a genuine competing-transition commit race remain additional acceptance work.

Authorized operator command after resolving the execution restriction:

```powershell
dotnet run --project tests/backend/SharedLifecycle.Tests/SharedLifecycle.Tests.csproj
```

It requires the existing local API user-secrets configuration and the normal restricted API login. Do not put connection strings in source or output, change grants, disable RLS, use migration credentials for runtime acceptance, or run unapproved payments/refunds.

## BE-SHR-04 and regression results

`python tests/integration/shared_discovery_acceptance.py` **PASS: 23 actual anonymous HTTP reads**. Verified public mode isolation and total reconciliation, unique identities, real destinations, first/second-page separation, ascending price/null placement, genuine unmatched empty response, category/locality filters, references, eight invalid-input denials and three anonymous lifecycle denials. Saved result: `tmp/shared-platform-20261220/discovery-acceptance.json`. This is not exhaustive ranking/visibility/media acceptance or authenticated API testing.

Prior successful production build, category component matrices, account/review layouts, navigation and analytics recovery were preserved and not rerun unnecessarily. The earlier all-marketplace live category navigation timeout and intermittent API500/media failures remain unresolved acceptance evidence. Authenticated test-account configuration remains unavailable. See [manual authenticated checklist](SHARED_AUTHENTICATED_ACCEPTANCE_CHECKLIST_20261220.md).

`git diff --check` passes. No UI, approved HAVEN sidebar/layout/CSS, business-handler or analytical computation was changed in this continuation. Source changes are the canonical applied migration, prepared integration tests and documentation.

## Supabase issues

Security/performance/health issue checks completed before and after migration. No critical issue was returned by that coverage. The acquisition owner policy adds one RLS per-row `current_setting` performance advisory: count 17 before, 18 after. It was not silently rewritten after approval. [RLS initialization-plan guidance](https://supabase.com/docs/guides/database/database-linter?lint=0003_auth_rls_initplan).

Existing warnings remain: [leaked-password protection disabled](https://supabase.com/docs/guides/auth/password-security#password-strength-and-leaked-password-protection), duplicate promotion indexes, `pg_trgm` in public, mutable search_path in the existing promotion validator, and three multiple-policy findings. These were not changed by this migration. An issue scan is not a security proof.

## Remaining release gates and services

Run the restricted-role suite successfully, then complete refund-resolution and real competing-transition/idempotent-request tests with bounded disposable fixtures and verified cleanup. Complete authenticated owner/other-owner HTTP/browser checks and existing marketplace regression before enabling lifecycle writes. Investigate the open live navigation/media failures; do not infer their resolution from metadata or public HTTP passes.

Web3000 PID8808, API5000 PID10960, analytics8000 PID13996 remain listening; web `/` and both `/health` endpoints returned200. No service was started, stopped or restarted. No Git write, commit or push occurred. Previously successful fixes and designs remain preserved.
