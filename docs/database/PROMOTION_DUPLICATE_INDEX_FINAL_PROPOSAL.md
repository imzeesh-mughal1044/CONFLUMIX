> **Superseded disposition — Configuration04/05,30December2026:** lead deferred removal. Index selection/evaluation is complete; preserve both indexes and all83migration entries. No DDL/history repair/client installation is authorized or pending execution in this assignment. The proposed procedure below is historical, not a current approval request.

> Configuration03 update,30December2026: MCP maintenance authority and fresh catalogue equivalence are verified. DROP remains **NOT EXECUTED**. The lead request section6 requires approval of the concrete standalone concurrent-DDL/history-reconciliation procedure before execution. See [current A-L handover](CONFIGURATION_03_INDEXING_HANDOVER.md). Earlier dates/status below are historical; no generic repeat candidate-scope approval is requested.

# Promotion duplicate index: exact scope reviewed; execution procedure gated

Read-only preflight: 29 December 2026, 19:09 UTC. Recheck immediately before execution. No SQL below has been executed by the agent. Final approval of this exact SQL and a maintenance identity are required.

Both indexes are ordinary, valid, ready, live, nonunique B-trees on `app.promotion (store_id, enabled, start_date, end_date)`. Both have four key attributes, no INCLUDE attributes, no predicate, no expressions, no storage options, identical key/opclass/collation/direction metadata (`2 8 6 7`; `10065 10003 3122 3122`; `0 0 0 0`; `0 0 0 0`). Neither backs a constraint, replica identity or partitioned index. No incoming `pg_depend` dependencies were found. Each occupies 16,384 bytes. At inspection, the candidate had zero scans; retained `ix_promotion_store_schedule` had 1,084. Counts are cumulative observations, not proof of future workload.

The read-only EXPLAIN of store + enabled + current-date schedule filtering selected **ix_promotion_store_schedule** with all four conditions in its Index Cond. Source consumers in `TroveAnalyticsEndpoints.cs`, promotion eligibility and catalogue discovery use this prefix/range shape. Identical access-method/key/predicate metadata means the retained index covers every search shape the duplicate can serve; this is not a claim that all production queries were profiled. The restricted role cannot read `pg_stat_statements` query statistics.

Run `tests/backend/NonFunctionalAudit --continuation-preflight` through the documented `dotnet run` command in the lead guide to repeat metadata and EXPLAIN. Stop if either index is missing, metadata differs, a dependency appears, retained validity changes, or an unexpected index build is active. Confirm no concurrent DDL/change window before proceeding. The existing restricted application login must not receive DROP/CREATE privileges.

In one dedicated maintenance session, outside any transaction or migration runner that wraps statements in a transaction:

```sql
SET lock_timeout = '2s';
SET statement_timeout = '2min';
DROP INDEX CONCURRENTLY app.idx_promotion_store_enabled;
RESET statement_timeout;
RESET lock_timeout;
```

The concurrent DROP is a standalone statement. No `CASCADE`, implicit IF EXISTS success, speculative replacement index or application-row change. PostgreSQL can wait on old transactions; if cancelled, inspect `indisvalid/indisready/indislive` and the exact index definition before retrying. Do not assume cancellation restored the prior index state.

Rollback, also outside a transaction and only if the index is absent:

```sql
SET lock_timeout = '2s';
SET statement_timeout = '2min';
CREATE INDEX CONCURRENTLY idx_promotion_store_enabled
  ON app.promotion USING btree (store_id, enabled, start_date, end_date);
RESET statement_timeout;
RESET lock_timeout;
```

If a cancelled build left an invalid candidate with this name, obtain approval for its standalone concurrent removal before recreation; do not hide it behind `IF NOT EXISTS`. Verify retained validity, constraints, the same EXPLAIN, promotion read responses and prices after either operation. Expected benefit is one less index to maintain and 16 KiB current storage; no measured latency improvement is promised. No account or business history changes; no hosting cost or plan change.

Sanitized raw evidence is outside the repository at `F:/CONFLUMIX-DEMO/NON-FUNCTIONAL-VERIFICATION/continuation2/readonly-preflight.json`; the certificate-assisted repeat also contains fresh preflight metadata. These files contain aggregate/catalogue information, not credentials or business rows.
