# Indexing and Performance

## BE-NPM-07 discovery assessment (2026-12-09)

The hosted database has 21 published listings at inspection. Existing
`ix_product_listing_public` supports the published/newest slice; a hosted
`EXPLAIN (ANALYZE, BUFFERS)` of that slice used an index scan and returned 12 rows.
The end-to-end discovery query has not been benchmarked at scale. Search currently
uses bounded `ILIKE` against public text and typed attribute existence rather than
adding an unproven full-text vector. Existing title trigram and category/status
indexes remain in place. No DDL or hosted migration was needed for BE-NPM-07.
Revisit GIN/full-text or attribute indexes with a larger legitimate dataset and
full-query plan evidence; do not infer their value from 21 records.

> **Status: REVIEW DRAFT.** Index rationale for [`schema.sql`](./schema.sql).
> No query workload has been measured yet; these indexes are designed from the
> known frontend workflows and must be validated with `EXPLAIN (ANALYZE,
> BUFFERS)` against representative data before production use.

## 1. Principles

1. **Index for access paths, not for every column.** Each index adds write cost
   and maintenance. The set below targets the read patterns the product actually
   has: discovery feeds, seller dashboards, participant-scoped history, and
   pending-work queues.
2. **Partial indexes encode state.** Most high-traffic queries filter on an
   active/open state (`status = 'published'`, `read_at IS NULL`, `status =
   'active'`). Partial indexes keep those small and hot.
3. **Unique partial indexes enforce business invariants** (one active
   reservation, one open negotiation, one pending offer, one primary media).
   These are correctness indexes, not performance indexes.
4. **Text search is trigram-based.** `pg_trgm` GIN indexes on titles support
   case-insensitive substring search without a separate search engine. This is
   appropriate for the expected dataset size; a dedicated search service is a
   future option, not a requirement.
5. **No premature partitioning.** Tables are expected to be small-to-moderate.
   Partition by time only if `activity_record`, `notification` or order history
   proves large in practice.

## 2. Identity and account

| Index | Type | Supports |
| --- | --- | --- |
| `uq_app_user_auth_user_id (auth_user_id) WHERE NOT NULL` | Unique partial | Auth token → app user lookup |
| `idx_app_user_email_lower (lower(email))` | B-tree expression | Case-insensitive email lookup/sync |
| `uq_user_address_default (user_id) WHERE is_default` | Unique partial | One default address |
| `idx_user_status_hist_user (user_id, occurred_at DESC)` | B-tree | Account status history |
| `idx_notification_recipient_created (recipient_user_id, created_at DESC)` | B-tree | Notification feed |
| `idx_notification_unread (recipient_user_id) WHERE read_at IS NULL` | Partial | Unread badge/count |
| `idx_verif_status (status, submitted_at)` | B-tree | Admin verification queue |

The auth lookup is the hottest identity path: the API resolves the Supabase JWT
`sub` to `app.app_user` on every request. Cache this mapping per request; avoid
repeated lookups within one operation.

## 3. Seller, stores and TROVE

| Index | Type | Supports |
| --- | --- | --- |
| `uq_seller_profile_user (user_id)` | Unique | One seller identity per user |
| `uq_seller_participation (seller_profile_id, mode)` | Unique | Per-mode state |
| `uq_store_mode_slug (mode, slug)` | Unique | Storefront URL lookup |
| `uq_store_one_active_per_seller_mode (seller_profile_id, mode) WHERE status IN ('draft','active','suspended')` | Unique partial | One non-closed store per mode |
| `uq_shop_section_order (store_id, sort_order)` | Unique | Flat ordering + 30 max |
| `uq_shop_section_name_lower (store_id, lower(name))` | Unique expression | Case-insensitive section names |
| `idx_product_listing_store_status (store_id, status, updated_at DESC)` | B-tree | Seller listing management |
| `idx_product_listing_category_status (category_id, status)` | B-tree | Category browse |
| `idx_product_listing_locality_status (locality_id, status)` | B-tree | Local discovery |
| `idx_product_listing_price (price) WHERE status = 'published'` | Partial | Price sort/filter on live listings |
| `idx_product_listing_title_trgm (title gin_trgm_ops)` | GIN trigram | Title search |
| `uq_product_store_slug (store_id, slug)` | Unique | Listing URL |
| `uq_product_store_sku (store_id, sku) WHERE sku IS NOT NULL` | Unique partial | SKU uniqueness |
| `uq_product_media_asset (listing_id, asset_id)` | Unique | Duplicate media |
| `uq_product_media_primary (listing_id) WHERE is_primary` | Unique partial | One primary image |
| `uq_variant_listing_sku (listing_id, sku) WHERE sku IS NOT NULL` | Unique partial | Variant SKU |
| `idx_promotion_store_enabled (store_id, enabled, start_date, end_date)` | B-tree | Active promotion lookup |
| `uq_cart_active_buyer (buyer_user_id) WHERE status = 'active'` | Unique partial | One active cart |
| `uq_cart_item_line (cart_id, listing_id, COALESCE(variant_id, zero))` | Unique expression | One line per variant |
| `idx_sales_order_buyer (buyer_user_id, placed_at DESC)` | B-tree | Buyer order history |
| `idx_sales_order_seller (seller_profile_id, placed_at DESC)` | B-tree | Seller order queue |
| `idx_sales_order_store_status (store_id, status, placed_at DESC)` | B-tree | Store order filtering |
| `idx_order_hist_order (order_id, occurred_at)` | B-tree | Order timeline |
| `idx_return_order (order_id)` | B-tree | Returns per order |
| `idx_return_status (status, requested_at)` | B-tree | Seller return queue |
| `idx_bulk_actor_created (actor_user_id, created_at DESC)` | B-tree | Bulk operation history |

**Denormalization:** `product_listing.locality_id` duplicates the store locality
so discovery can filter without joining `store`. The API must keep them in sync
when a store locality changes; a trigger is a possible hardening step.

## 4. RELAY

| Index | Type | Supports |
| --- | --- | --- |
| `idx_reuse_listing_status (status, published_at DESC)` | B-tree | Browse feed |
| `idx_reuse_listing_category_status (category_id, status)` | B-tree | Category browse |
| `idx_reuse_listing_condition (condition)` | B-tree | Condition filter |
| `idx_reuse_listing_locality (locality_id, status)` | B-tree | Local discovery |
| `idx_reuse_listing_price (asking_price) WHERE status = 'active'` | Partial | Price sort on live listings |
| `idx_reuse_listing_title_trgm (title gin_trgm_ops)` | GIN trigram | Title search |
| `uq_reuse_seller_slug (seller_profile_id, slug)` | Unique | Listing URL |
| `uq_reuse_media_asset` / `uq_reuse_media_primary` | Unique (partial) | Media integrity |
| `idx_repair_listing_date (listing_id, event_date)` | B-tree | Repair timeline |
| `idx_price_history_listing (listing_id, changed_at)` | B-tree | Price history |
| `uq_negotiation_open_pair (listing_id, buyer_user_id) WHERE status='open'` | Unique partial | One open thread |
| `uq_offer_sequence (negotiation_id, sequence)` | Unique | Ordered offers |
| `uq_offer_one_pending (negotiation_id) WHERE status='pending'` | Unique partial | One live offer |
| `idx_offer_negotiation (negotiation_id, sequence)` | B-tree | Thread load |
| `uq_reservation_offer (offer_id)` | Unique | One reservation per offer |
| `uq_reservation_one_active_per_listing (listing_id) WHERE status='active'` | Unique partial | No double reservation |
| `idx_reuse_transaction_buyer (buyer_user_id, created_at DESC)` | B-tree | Buyer transactions |
| `idx_reuse_transaction_seller (seller_user_id, created_at DESC)` | B-tree | Seller transactions |
| `uq_reuse_inspection_transaction (transaction_id)` | Unique | One inspection |
| `uq_reuse_handover_transaction (transaction_id)` | Unique | One handover |
| `idx_reuse_handover_event (handover_id, occurred_at)` | B-tree | Handover timeline |

## 5. FORGE

| Index | Type | Supports |
| --- | --- | --- |
| `idx_task_status_published (status, published_at DESC)` | B-tree | Task browse |
| `idx_task_category_status (category_id, status)` | B-tree | Category browse |
| `idx_task_deadline (deadline) WHERE status IN (open states)` | Partial | Deadline/urgency views |
| `idx_task_title_trgm (title gin_trgm_ops)` | GIN trigram | Title search |
| `uq_task_owner_slug (owner_user_id, slug)` | Unique | Task URL |
| `uq_proposal_open_solver_task (task_id, solver_user_id) WHERE status IN ('pending','accepted')` | Unique partial | One open proposal |
| `idx_proposal_task_status (task_id, status, submitted_at)` | B-tree | Owner proposal review |
| `idx_proposal_solver (solver_user_id, status)` | B-tree | Solver's proposals |
| `uq_assignment_task (task_id)` | Unique | One assignment per task |
| `uq_assignment_proposal (proposal_id)` | Unique | One selection per proposal |
| `uq_submission_task_version (task_id, version)` | Unique | Version sequence |
| `idx_task_revision_task (task_id, requested_at)` | B-tree | Revision history |
| `idx_task_activity_task (task_id, occurred_at)` | B-tree | Activity feed |
| `uq_task_completion_task` / `uq_task_completion_assignment` | Unique | One completion |

## 6. HAVEN

| Index | Type | Supports |
| --- | --- | --- |
| `idx_donation_resource_status (status, published_at DESC)` | B-tree | Resource browse |
| `idx_donation_resource_category (category_id, status)` | B-tree | Category browse |
| `idx_donation_resource_locality (locality_id, status)` | B-tree | Local discovery |
| `idx_donation_resource_urgency (urgency, status) WHERE status='active'` | Partial | Priority resources |
| `idx_donation_resource_title_trgm (title gin_trgm_ops)` | GIN trigram | Title search |
| `uq_donation_donor_slug (donor_user_id, slug)` | Unique | Resource URL |
| `uq_donation_media_asset` / `uq_donation_media_primary` | Unique (partial) | Media integrity |
| `idx_donation_need_status (status, urgency, needed_by)` | B-tree | Need triage |
| `idx_donation_need_category` / `idx_donation_need_locality` | B-tree | Need browse |
| `uq_claim_one_pending_per_user_resource (resource_id, claimant_user_id) WHERE status='pending'` | Unique partial | No duplicate claims |
| `idx_claim_resource_status (resource_id, status)` | B-tree | Resource claim queue |
| `idx_claim_claimant (claimant_user_id, status)` | B-tree | My claims |
| `idx_claim_event_claim (claim_id, occurred_at)` | B-tree | Claim timeline |
| `idx_allocation_resource (resource_id, status)` | B-tree | Resource allocations |
| `idx_allocation_need (need_id, status)` | B-tree | Need coverage |
| `uq_match_need_resource (need_id, resource_id)` | Unique | One match per pair |
| `idx_donation_handover_status (status, created_at)` | B-tree | Handover queue |
| `idx_donation_handover_event (handover_id, occurred_at)` | B-tree | Handover timeline |
| `uq_impact_handover (handover_id)` | Unique | One impact record |
| `uq_impact_metric (impact_record_id, metric_key)` | Unique | One value per metric |

## 7. Shared and audit

| Index | Type | Supports |
| --- | --- | --- |
| `uq_saved_product` / `uq_saved_reuse` | Unique partial | Idempotent saves |
| `uq_review_author_context (author_user_id, COALESCE(contexts))` | Unique expression | One review per interaction |
| `idx_activity_entity (entity_type, entity_id, created_at DESC)` | B-tree | Entity timeline |
| `idx_activity_actor (actor_user_id, created_at DESC)` | B-tree | User activity |
| `idx_activity_created (created_at DESC)` | B-tree | Global recent activity |
| `idx_moderation_status (status, created_at)` | B-tree | Moderation queue |
| `idx_moderation_target (target_type, target_id)` | B-tree | Reports per target |
| `uq_idempotency_user_key (user_id, idempotency_key)` | Unique | Idempotent requests |
| `idx_idempotency_expiry (expires_at) WHERE expires_at IS NOT NULL` | Partial | Cleanup job |

## 8. Known query patterns

### Discovery feed (all modes)

```sql
SELECT ...
FROM app.product_listing
WHERE status = 'published'
  AND (:category_id IS NULL OR category_id = :category_id)
  AND (:locality_id IS NULL OR locality_id = :locality_id)
ORDER BY published_at DESC
LIMIT 24 OFFSET :offset;
```

Best served by `(status, published_at DESC)` plus the category/locality indexes.
For deep pagination prefer keyset (`published_at, id`) over large offsets.

### Seller listing management

```sql
SELECT ...
FROM app.product_listing
WHERE store_id = :store_id AND status = ANY(:statuses)
ORDER BY updated_at DESC
LIMIT 50;
```

Served by `idx_product_listing_store_status`.

### Pending work queues

- Seller: open orders → `idx_sales_order_store_status`.
- RELAY seller: pending offers → `idx_offer_negotiation` + status filter.
- FORGE owner: proposals → `idx_proposal_task_status`.
- HAVEN org: pending claims → `idx_claim_resource_status`.
- Moderation: `idx_moderation_status`.

### Participant-scoped history

Buyer/seller/owner columns are indexed with `created_at DESC` for account
history pages. These are the primary authorization-scoped reads; the API must
always add the participant predicate, not rely on the index alone.

### Text search

```sql
WHERE title ILIKE '%' || :q || '%'
```

uses the trigram GIN index. For very short terms (< 3 characters) trigram
indexes are less effective; the API should set a minimum query length.

## 9. Concurrency and locking

These operations must run in a transaction with explicit locking:

| Operation | Lock strategy |
| --- | --- |
| HAVEN allocation / claim approval | `SELECT ... FOR UPDATE` on `donation_resource`, re-check `available_quantity`, decrement, insert allocation |
| RELAY offer acceptance | Lock negotiation/offer, mark accepted, create reservation; partial unique protects against races |
| RELAY reservation expiry | Scheduled job updates `active` → `expired` where `expires_at < now()`; conditional update |
| FORGE proposal selection | Lock task, set `solver_selected`, create assignment; unique constraints prevent double selection |
| TROVE order placement | Lock listing/variant rows, re-check stock; order snapshot stores price |
| Cross-mode transition | Lock item, verify no open transition, create destination + transition, confirm source |
| Bulk rollback | Compare captured `after_values`/`before_version` before restoring |

Optimistic concurrency: `version` columns on listings, orders, reservations,
tasks, proposals, claims and resources allow `WHERE version = :expected` updates
and `409 Conflict` responses.

## 10. Materialized views

- `analytics.mv_trove_return_patterns`
- `analytics.mv_reuse_price_benchmark_inputs`
- `analytics.mv_haven_impact_summary`

All are created `WITH NO DATA`. Refresh with
`REFRESH MATERIALIZED VIEW CONCURRENTLY <name>` (unique indexes are provided) on
a schedule owned by the analytics service, never inside a user request. Document
the refresh cadence and data-freshness caveat in any UI that displays them.

## 11. Maintenance and verification checklist

- Run `EXPLAIN (ANALYZE, BUFFERS)` for each query pattern with realistic row
  counts before relying on an index.
- Check `pg_stat_user_indexes.idx_scan` after a pilot; drop unused indexes.
- Keep `autovacuum` defaults unless write volume justifies tuning.
- Reindex trigram GIN indexes after large bulk imports.
- Monitor table bloat on `notification`, `activity_record` and history tables;
  consider time-based retention/archival rather than unbounded growth.
- Add composite indexes only after observing a real multi-predicate query that
  the current set does not serve.

## 12. Candidate indexes deferred until measured

- Composite `(status, category_id, locality_id, published_at DESC)` per listing
  table if discovery consistently filters on both category and locality.
- `(recipient_user_id, read_at, created_at DESC)` if unread counts dominate.
- Partial `(deadline) WHERE status IN (...)` is included for tasks; add similar
  for HAVEN `needed_by` if triage by date is common.
- Full-text (`tsvector`) indexes if trigram search proves insufficient; requires
  a generated column and a migration.


## Shared engagement persistence — 24 December 2026 (applied)

[Applied migration20261224172243](../../supabase/migrations/20261224172243_shared_marketplace_engagement.sql) provides entity/type/source/visitor/time-window uniqueness, unique attributed impression clicks, generated FK references to existing entities and an entity/time/id read index. Batches<=24/16KiB, queue<=96,2retries; reads<=20000+overflow sentinel, selected period<=366days. Database connection released before Python; pool policy unchanged. No materialized-view refresh/background retention job added. Hosted schema/default/grant review and actual restricted-connection concurrency checks passed. Genuine-browser stable-ID concurrent retries and API-restart summary invariance passed. No hosted load benchmark or query-plan performance claim; the tiny prospective dataset cannot establish production scale. [Evidence](../testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md).

## TROVE intelligence read adapter — 25 December 2026

Reuses product store/status and shared engagement entity/time indexes; bounded existing sales/saves/cart/specification sources. Repeatable-read READ ONLY snapshot is released before Python. No index/migration/role/default-privilege change. Caps fail unavailable instead of silently truncating. Single-shop academic dataset accepted; large-store aggregation beyond caps requires a separately reviewed design. [Bounds and semantics](../data-science/TROVE_COMMERCIAL_INTELLIGENCE.md).


## Read-only non-functional review — 29 December 2026

Source scan found 83 migration files with 199 index declarations, not a current hosted index count. No new index, migration, role/grant or transaction rewrite is proposed/applied without live plans. Restricted runtime access, TLS/session pooling and maximum-four/minimum-zero pool are preserved. The continuation executed bounded restricted-role catalog and four default public-plan reads without the unavailable Supabase MCP; the original prepared multi-query SQL file itself was not run wholesale. The current audit records420indexes, actual plan timings and an unapproved duplicate-index proposal. See [the dated audit](NON_FUNCTIONAL_READONLY_AUDIT_20261229.md). See ../performance/FINAL_PERFORMANCE_BENCHMARKS.md.


TROVE analytical reader follow-up (29 December 2026): a reproduced browse HTTP 500 traced to a reader explicitly disposed while still held by an outer await-using scope. A lexical scope now disposes reader/command/connection once before Python forwarding. No SQL predicate, privilege, pool budget or calculation changed. Rebuild passed; five final serial reads returned 200 and the final cold/warm browser pair recorded no HTTP errors. See the non-functional handover for raw evidence and remaining capacity limits.


## Configuration 03 fresh indexing gate - 30 December 2026

Fresh MCP plus restricted VerifyFull preflight confirms exact duplicate equivalence, no dependencies/build conflict, retained schedule Index Scan and nine validated constraints. No DROP executed: standalone concurrent-DDL/history reconciliation requires the specific section6 approval. app/ref indexes remain420; authoritative migrations83. No write-speed gain measured. [Exact evidence and proposed procedure](CONFIGURATION_03_INDEXING_HANDOVER.md).


## Index removal deferred - Configurations 04/05 - 30 December 2026

Lead explicitly deferred the exact duplicate removal. Selection/evaluation is complete; preserve both promotion indexes and all83history entries. No DDL, history repair, client installation or unmeasured speed improvement. Prior Configuration03 procedure is historical, not an outstanding execution request.
