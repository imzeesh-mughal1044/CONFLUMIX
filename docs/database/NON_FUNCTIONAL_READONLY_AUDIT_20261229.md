# Restricted-role database and Storage audit — 29 December 2026

Evidence: external `NON-FUNCTIONAL-VERIFICATION/continuation-four-mode-query-plans.json`; executable `tests/backend/NonFunctionalAudit`. One temporary pool slot, minimum zero, session port5432, existing TLS settings, READ ONLY transactions, 3-second statement/500-ms lock bounds and rollback throughout. No migration, grants, business writes or accounts created. Plans contain no returned business rows; evidence remains outside Git.

## Observed catalog and exposure

130 app/reference tables; 420 indexes (414 B-tree, six GIN); 919 constraints; 50 app/reference policies; 29 default ACL entries; 48 functions; one sequence; seven relevant roles/five memberships. One application view (`task_required_skill`), no observed app/ref materialized view. The established login is `conflumix_api_login`, a restricted member of `conflumix_app`, without superuser, bypass-RLS, database creation or role creation. Browser roles have no app/ref schema usage or SELECT on protected app tables. Runtime has no app/ref schema CREATE. **90 app tables have RLS disabled**; schema/table grants still deny browser access. Enabling all RLS indiscriminately could break server workflows and is not an approved migration.

Thirteen Storage policies were readable through `pg_policies`. Direct bucket and migration-history table queries returned42501; those permissions were preserved. Existing server-only HTTPS Storage access independently returned eight bucket metadata records: all private except the intentionally public `seller-shop-media`. All declare5MiB limits. No object list or asset was modified. Public Auth settings confirm Google/email enabled, phone/anonymous disabled, signup enabled and mailer autoconfirm enabled. This **does not verify** password minimum, secure password-change setting, session lifetime, MFA enforcement, Auth audit retention or backup entitlement.

Configured client SSL mode is `Require`; an independent `VerifyFull` handshake failed. The client transport is encrypted but certificate/hostname validation is not established. The pooled backend's `pg_stat_ssl.ssl=false` describes the pooler-to-Postgres connection; it is not evidence that the client's TLS is absent. Obtain the project CA and inspect SSL enforcement before coordinated activation. [Supabase SSL enforcement](https://supabase.com/docs/guides/platform/ssl-enforcement) and its [pooler explanation](https://supabase.com/kb/troubleshooting/pg_stat_ssl-shows-ssl-false-when-connecting-via-the-connection-pooler-59edc3) explain the two hops. No insecure fallback or setting change was introduced by the audit.

## Actual source-query plans

| Default query | Planning ms | Execution ms | Returned plan rows | Conditions |
|---|---:|---:|---:|---|
| TROVE browse analysis |24.415|22.368|22|Actual analytical SQL, filters null |
| RELAY discovery |17.845|58.217|12|Actual eligible/ranked CTE, geographic/specification predicates, size12 |
| FORGE discovery |14.312|52.887|6|Actual projection, public predicate, remote/geographic condition, size6 |
| HAVEN needs |14.168|43.643|16|Actual projection/default urgency order, public transaction context, limit24 |

Single samples, not workload p95 or comparative improvement. Earlier TROVE executions ranged5.212–22.368ms; shared hosted conditions vary. Small sequential scans (22 eligible TROVE,40 RELAY and36 FORGE rows) are not by themselves missing-index evidence. Existing indexes serve relationships and correlated lookups. Plans retain buffers, row estimates/actuals, sorts and nested operations for review. Do not replace all search with GIN indexes without a representative selective workload.

First connection acquisition in the certificate audit was1209.309ms; warm0.3702/0.0131ms, n3. Network/pool acquisition can exceed SQL execution. A catalog snapshot observed one other visible transaction around53seconds old; restricted visibility is incomplete. No backend was terminated. Time application transactions and release readers/connections before Python; preserve atomic inventory/reservation/allocation operations.

## Consolidated index proposal — not applied

No new index is justified by these small default-query plans. One exact duplicate is evidenced:

| Candidate removal | Retained equivalent | Measured size / scans |
|---|---|---|
| `app.idx_promotion_store_enabled` | `app.ix_promotion_store_schedule` |16,384bytes /0 scans versus retained1,079 scans |

Both definitions are nonunique B-tree `(store_id, enabled, start_date, end_date)` on `app.promotion`. The actual enabled-promotion/date/store lookups in `TrovePromotionEndpoints.cs` and product eligibility retain the same supporting key. Existing primary/unique constraints use different indexes. Removing one duplicate should reduce duplicate write maintenance/storage; **no numerical latency improvement is claimed**. Current saving is only16KiB, so this is low priority.

Proposed migration filename after approval: `20261229190000_remove_duplicate_promotion_schedule_index.sql`. Not placed in the executable migration directory or applied.

```sql
-- Owner-run preflight: both must be valid/ready, equivalent, nonunique,
-- non-replica-identity and not backing a constraint. Review pg_depend as well.
SELECT c.relname, i.indisvalid, i.indisready, i.indisunique,
       i.indisreplident, pg_get_indexdef(i.indexrelid), con.conname
FROM pg_index i JOIN pg_class c ON c.oid=i.indexrelid
LEFT JOIN pg_constraint con ON con.conindid=i.indexrelid
WHERE i.indexrelid IN ('app.idx_promotion_store_enabled'::regclass,
                      'app.ix_promotion_store_schedule'::regclass);

-- Only after preflight/approval; standalone, outside a transaction:
DROP INDEX CONCURRENTLY IF EXISTS app.idx_promotion_store_enabled;

-- Rollback, standalone (recreates same definition):
CREATE INDEX CONCURRENTLY idx_promotion_store_enabled
  ON app.promotion USING btree (store_id, enabled, start_date, end_date);
```

Concurrent drop avoids an ordinary long exclusive table lock but may wait for transactions and is not transaction-wrapped. Removal has no logical account/record effect; dependency/validity must be rechecked immediately before execution. Compare existing promotion plans and guarded source fixtures before/after; confirm retained index/constraints, query results and write semantics. Never drop indexes merely because `idx_scan=0`; counters can reset. No runtime-role privilege expansion is proposed.

## Connection budget

One API instance ×maximum4 =4 database client slots; Python0; browser/Next0 business-DB slots. One bounded diagnostic adds1 temporarily. If two API instances are ever approved,8 plus one diagnostic leaves6 of the previously documented15-session allowance for platform/administration. Three instances consume12 before diagnostic/platform use and are not an approved default. Reconfirm the current hosted pool allowance in Connect/Database settings; this audit cannot establish plan entitlement. Do not raise the per-instance maximum to hide slow acquisition, enable transaction-pool mode, automatic prepare, multiplexing or reset bypass.


## Catalog follow-up and connection correction

The separate restricted-role follow-up inspected12 non-system schema ACL rows,94 safe selectivity metadata rows, index dependency metadata and pg_stat_statements availability. There were0 relations and0 SECURITY DEFINER functions in public/graphql_public. pg_stat_statements is installed in extensions but SELECT on its actual view returned42501; no extension or grant was enabled. Both duplicate-index candidates were valid/ready, nonunique, not replica-identity and had no constraint dependencies; the documented 16 KiB drop remains a proposal only.

Media downloads and the identified RELAY/FORGE/HAVEN analytical reads now release authorized/materialized read-only DB scopes before Storage/Python HTTP. Four-public-image overlap reference median was 1336.8ms before and 364.6ms after (n=5; identical bytes; serial network timings varied). This is not a reason to raise the four-slot pool or shorten mutation transactions. Raw follow-up, rollback CRUD, query-plan and media comparison JSON remain external.

## Verified continuation - 30 December 2026

Separate restricted-login VerifyFull succeeds with the public Supabase2021 root CA from the official dashboard certificate URL. OS chain validation identified UntrustedRoot without hostname mismatch; no certificate callback override or trust-store change was used. RootSHA256 `807025AD50D4ED219D2C9C7D299C004F824EB00CF7F65AFEF607D07B72E6CAFA`, expiry2031-04-26. The application still uses its previous Require policy/session pooler/max4; CA adoption is a separate lead action. A pooler backend ssl=false describes the other hop, not this validated client connection.

The exact index removal is now in PROMOTION_DUPLICATE_INDEX_FINAL_PROPOSAL.md; index-family selection/evaluation in NON_FUNCTIONAL_INDEX_SELECTION_REVIEW.md. No DDL executed.420indexes include414Btree/6GIN,98partial,0INCLUDE; no speculative indexes were added. Restricted pg_stat_statements query-view access still returns42501.

Auth session metadata and the supported pg_policies view are readable: sessionRLS=true/FORCE=false, zero existing policies. Direct pg_policy returns42501. No Auth data was selected or granted. The dedicated-role immediate-revocation SQL is a proposal only.

Three initialized account/profile/seller projections and three category/attribute-selection sets exactly match retained SQL projections in read-only transactions; initialized-account EXPLAIN ran without ANALYZE. Ten sequential same-connection SELECT1 observations: median115.95ms,p95122.62ms (network floor, not SQL execution capacity). New sanitized metadata artifacts live in external continuation2: readonly-final-preflight.json, profile-category-projection.json, profile-plan-and-session-floor.json.

Read-only retention counts: marketplace engagement250,reuse engagement8,notification209,uploaded assets207; zero older than90days, all in December. No marketplace/financial/contribution history was deleted, exported or altered by diagnostics. Current combined steady DB budget remains API4+web0+Python0 per API replica; add each replica and maintenance consumer to the actual provider limit before rollout.


## Configuration 01 activated - 30 December 2026

Local VerifyFull adoption is complete, superseding earlier pending-policy notes. Existing restricted credentials/session5432/runtime pool4 preserved. Repeated read-only TLS probes and approved four-mode rollback-only CRUD pass. No DDL, role or genuine record change. Pooler-to-database ssl=false remains observed before/after; provider enforcement is separate. Performance comparison includes slower tails and is not a causal TLS overhead benchmark.


## Configuration 03 fresh read-only audit - 30 December 2026

MCP connection/project/maintenance authority and83 authoritative migrations verified; latest20261224172243. Native restricted VerifyFull preflight also passes.420app/ref indexes, both16KiB duplicate promotion indexes valid/ready/live; nine promotion constraints valid; no current conflicting target locks/builds; retained Index Scan selected. Removal/history reconciliation NOT EXECUTED. Native n5 predicate median157.932ms, n1server0.040ms; MCP n1server1.261ms. These are baseline observations, no post-removal/write-speed claim. [Full evidence and execution gate](CONFIGURATION_03_INDEXING_HANDOVER.md).
