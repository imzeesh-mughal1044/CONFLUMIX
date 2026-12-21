# HAVEN Matched Listings analytics recovery — 20 December 2026

**Result: the lead's latest authenticated manual retest reports “Charts load now”.** This confirms Matched Listings specifically; it does not certify the remaining authenticated account or lifecycle acceptance cases. Lifecycle writes remain disabled. No Git writes or migrations.

## Confirmed causes

1. Hosted session pooling refused connections with EMAXCONNSESSION at the shared15-session limit, despite the local four-client cap. Matching worker evaluations consequently stopped updating; the API correctly rejected stale data before reaching Python. Only one local API process was present; unknown remote/session clients were not terminated and no hosted quota/grant was increased.
2. A first transaction-pool configuration passed fresh-connection and SQL rollback checks but failed repeated pooled checkout. The controlled comparison reproduced a timeout on the second reuse with Npgsql's client reset batch enabled; all8 reuses passed with that batch omitted, checking on every transaction that the previous actor context was gone. The failed configuration was temporarily reverted and is not counted as successful runtime acceptance.
3. The existing matching-specific chart and analytics stylesheet were present but not imported. The page used the generic organization SVG chart instead. Its failure state had no Retry action, and the service discarded useful problem-detail messages.
4. On a broken database connection, ProfileStore attempted rollback on an already disposed transaction, masking the original connection failure with ObjectDisposedException.

## Final changes

- `DatabaseConnectionPolicy.cs`, `Program.cs`, `appsettings.json`: server-only `Database:UseTransactionPool=true` selects port6543 on the existing Supabase pooler host using unchanged restricted credentials. Client cap4, no automatic prepared statements/multiplexing. TLS options are preserved. Only in this mode, Npgsql's unsupported client session-reset batch is omitted (`NoResetOnClose=true`). Application identity context remains transaction-local (`set_config(...,true)`), enforced and verified independently by transaction completion/RLS tests. Local/direct PostgreSQL configurations must set this option false; unrelated hosts are rejected rather than redirected.
- `ProfileStore.cs`: rollback cleanup cannot replace the original exception after a connection breaks. No authorization, profile data or ownership rule changes.
- `HavenMatchingEndpoints.cs`: release the database connection before waiting on Python, retain freshness/organization checks, return actionable503/409 details and mark analytical responses private/no-store. No stale/failed result becomes zero activity.
- `haven-matching.tsx`, `haven-matching.ts`: use the existing `MatchingChart`, add cancellable/retryable analytics loading and preserve server detail messages. Heatmap failures say unavailable rather than “No observations”.
- `matching-analytics.css`: import the existing stylesheet and scope its selectors beneath `.haven-matching-analytics`, preventing effects on other pages. Existing chart design/tokens, sidebar, forms and marketplace layouts are preserved.

The [Supabase connection guide](https://supabase.com/docs/guides/database/connecting-to-postgres) describes transaction-mode protocol limits; the [Npgsql reset implementation](https://github.com/npgsql/npgsql/blob/main/src/Npgsql/Internal/NpgsqlConnector.cs) documents its batched session reset. Live comparisons—not documentation alone—established the local compatibility issue. No certificate verification, database ownership check, RLS policy or role permission was disabled.

## Actual verification

| Boundary | Result |
|---|---|
| Corrected pooled reuse |8/8 repeated checkouts, same restricted runtime role and cleared prior transaction identity. No records written. |
| Transaction-mode database security |31 rollback assertions plus2 cross-session locking checks PASS with the final reset configuration: owner isolation, quantities, duplicate prevention, publication/withdrawal, return guards,55P03 locking and40001 stale-writer rejection. Only internal fence revision commits; no business fixtures remain. |
| Persisted matching source → live Python |PASS, HTTP200/ready using the existing approved organization/need and restricted login; transaction rolled back. Not authenticated HTTP acceptance. |
| API source/unit checks |Build PASS,0 warnings/errors;44 checks PASS, including connection/TLS guards. |
| Runtime pooled API reads |12/12 HTTP200 while13 real public analytical endpoint cases also passed. The earlier3/12 and session-capacity failures are retained as failed evidence, not overwritten into a pass claim. |
| Affected marketplace regression |23 actual public discovery/auth-boundary checks PASS under final connection mode. |
| Matching presentation/recovery |5 controlled populated cases at1920/1440/1024/768/390px, six native chart cards,503 detail, Retry recovery and genuine-zero supply distinction PASS. Screenshots visually inspected. Controlled data is not authenticated evidence. |
| Existing generic HAVEN chart geometry |PASS; organization chart component remains intact. |
| Frontend |TypeScript PASS; targeted lint0 errors with2 inherited unused-binding warnings. Production build PASS,118 prerendered pages. git diff --check PASS. |
| Genuine authenticated Matched Listings |Lead manually confirmed charts load after the final fix. No automated sign-in claim. |

Evidence: `tmp/haven-matching-recovery-ui/results.json` and ready screenshots; restricted-role test outputs; `tmp/database-read-reliability-results.json`; final API log prefix `tmp/matching-final-api-20261220-184842`. Failed protocol comparison is retained in test execution evidence. No provider payment/refund, test-account creation or migration replay.

## Remaining limits and operations

Broader authenticated persistence/cross-account and full lifecycle HTTP/UI acceptance remain pending in [the manual checklist](REMAINING_AUTHENTICATED_STEPS_20261220.md). Prior extended lifecycle schedules remain retained; they were not unnecessarily repeated. **Overall commit verdict remains NOT READY**, although this Matched Listings defect is manually confirmed resolved.

The current API is the task-owned PID16712 on5000; frontend PID8292 on3000 and analytics PID16388 on8000 were preserved. Latest runtime checks show fresh matching evaluation and no new EMAXCONNSESSION, permission, matching-worker or unexpected API exceptions. Services remain available for manual acceptance. Final health/source-parity checks are appended below.

Final checks: frontend port 3000, API/database health port 5000 and analytics health port 8000 each returned HTTP 200. An earlier frontend probe timed out; the final probe succeeded. Built frontend source matches the current three changed frontend files byte-for-byte. Current API log contains zero EMAXCONNSESSION, unhandled API exception or 42501 entries. Lifecycle writes remain disabled. git diff --check passed. Services remain running for manual acceptance.
