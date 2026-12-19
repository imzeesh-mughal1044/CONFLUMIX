# Analytics Data Design

> **Status: REVIEW DRAFT.** Read-model design for the `analytics` schema in
> [`schema.sql`](./schema.sql). No Python service exists yet. These views are
> descriptive building blocks, not a claim that analytics are implemented or
> that the data is populated.

## 1. Purpose and boundaries

The analytics layer supports **descriptive** analysis for the academic data
science component: supply, demand, outcomes, coverage and lifecycle. It does not
do predictive ML/DL, ranking or automatic matching.

Rules carried from the project constraints:

- A listing count is **not** a sale.
- A proposal is **not** completed work.
- A claim is **not** a delivery.
- Prototype/fixture counts are **not** demand without evidence.
- Every metric must state its source, period, denominator and threshold.

The `analytics` schema contains only views and materialized views. The Python
service reads them with `conflumix_analytics`; it never writes to `app`.

## 2. Freshness model

| Object type | Freshness | Refresh |
| --- | --- | --- |
| Views | Real-time (query time) | None |
| Materialized views | Stale until refreshed | Scheduled `REFRESH ... CONCURRENTLY` |

Because the materialized views are created `WITH NO DATA`, the **first** refresh
must be non-concurrent (`REFRESH MATERIALIZED VIEW <name>`); subsequent refreshes
can use `CONCURRENTLY` because unique indexes are defined.

Any UI or report that uses a materialized view must show the last refresh time
and avoid implying real-time accuracy. The analytics service owns refresh
scheduling; it is never triggered inside a user request.

## 3. TROVE read models

### `analytics.v_trove_listing_supply`

Columns: `listing_id, store_id, seller_profile_id, category_name,
locality_name, status, price, currency, stock_quantity, created_at,
published_at`.

Use for: supply by category/locality/status, price distribution, stock snapshot.

Caveat: counts are listings, not sales; `stock_quantity` is current state, not
units sold.

### `analytics.v_trove_order_activity`

Columns: order and line identifiers, `status`, totals, `placed_at`,
`completed_at`, `listing_id`, snapshots, `quantity`, `unit_price`,
`line_subtotal`, `pre_promotion_unit_price`.

Use for: order volume, average order value, category mix, promotion discount
(`original_unit_price - unit_price`).

Denominator guidance: define whether "orders" means all placed orders or only
`completed`. Report both when relevant.

### `analytics.v_trove_return_reasons`

Columns: `return_request_id, order_id, listing_id, category_name_snapshot,
reason_code, reason_label, quantity, status, requested_at, decided_at`.

Use for: return reason distribution, return rate by category.

Denominator: returns ÷ completed order lines in the same period and category.

## 4. RELAY read models

### `analytics.v_reuse_supply`

Columns: `listing_id, seller_profile_id, category_name, locality_name,
condition, classification, seller_type, status, availability, asking_price,
currency, created_at, published_at`.

Use for: supply by condition/classification/seller type, asking-price
distribution.

### `analytics.v_reuse_completed_transactions`

Columns: `transaction_id, reference, listing_id, category_name, locality_name,
condition, classification, seller_type, agreed_price, currency, created_at,
completed_at, days_listed`.

Use for: completed-transaction counts, realized price, time-to-sell.

This view is the **only** legitimate source for "sold" claims; it filters
`status = 'completed'`. `days_listed` uses `completed_at - published_at` and is
null when `published_at` is null.

### `analytics.v_reuse_offer_conversion`

Columns: `negotiation_id, listing_id, negotiation_status,
negotiation_started_at, offer_count, highest_offer_amount, first_offer_at,
last_offer_at`.

Use for: negotiation activity and offer counts.

Caveat: negotiation status is not a sale. Conversion must join to
`reuse_transaction` to distinguish accepted negotiations that completed.

### `analytics.mv_reuse_price_benchmark_inputs`

Columns: `transaction_id, category_id, category_name, condition, agreed_price,
currency, completed_at`.

Purpose: inputs for a future price benchmark from **completed** transactions.
The unique index is on `transaction_id`, so one completed transaction produces
one row and `REFRESH ... CONCURRENTLY` is safe.

Limitation: the benchmark has insufficient evidence until enough completed
transactions exist. Do not display a benchmark from a handful of records. Define
a minimum sample threshold (an open decision) before publishing.

## 5. FORGE read models

### `analytics.v_forge_task_demand`

Columns: `task_id, category_name, locality_name, status, budget_type,
budget_amount, currency, deadline, created_at, published_at`.

Use for: task demand by category/locality/budget, open vs completed tasks.

### `analytics.v_forge_skill_demand`

Columns: `skill_id, skill_name, group_name, task_count, distinct_owners`.

Use for: which skills appear in tasks and how many distinct owners requested
them. This is demand signal from published tasks, not hiring or employment data.

### `analytics.v_forge_proposal_outcomes`

Columns: proposal fields, `assignment_status`, `completion_outcome`,
`completed_at`.

Use for: proposal-to-assignment and assignment-to-completion funnel.

Denominator: proposals in the period; report drafts separately from submitted
proposals.

## 6. HAVEN read models

### `analytics.v_haven_resource_supply`

Columns: `resource_id, category_name, locality_name, condition, donor_type,
urgency, status, availability, total_quantity, available_quantity, unit,
created_at, published_at`.

Use for: resource supply and remaining availability by category/locality.

### `analytics.v_haven_need_coverage`

Columns: `need_id, category_name, locality_name, status, urgency,
quantity_required, quantity_fulfilled, unit, needed_by, created_at,
reserved_quantity, handed_over_quantity`.

Use for: need coverage = fulfilled ÷ required; reserved vs handed-over quantity.

Caveat: `matched` is a suggestion, not an allocation. Only `reserved` and
`handed_over` allocations count toward coverage.

### `analytics.v_haven_handover_activity`

Columns: `handover_id, resource_id, claim_id, quantity, method, status,
created_at, completed_at, hours_to_completion`.

Use for: completed handovers and time-to-handover.

### `analytics.mv_haven_impact_summary`

Columns: `month, category_name, completed_handovers,
total_quantity_handed_over, recorded_metric_total, estimated_metric_total`.

Use for: monthly impact by category.

Caveat: recorded and estimated metrics are reported separately; estimates
require documented assumptions in `app.donation_impact_metric.assumptions`.

## 7. Cross-mode and platform read models

### `analytics.v_item_lifecycle`

Columns: item identity, `origin_mode`, `current_mode`, `current_state`,
transition `sequence`, `source_mode/type/id`, `target_mode/type/id`,
`transition_status`, `confirmed_at`, `transition_created_at`.

Use for: transition counts by direction, time in mode, lifecycle history.

### `analytics.v_platform_activity_daily`

Columns: `activity_day, entity_type, action, event_count, distinct_actors`.

Use for: daily activity volume. This measures recorded actions, not business
outcomes.

### `analytics.mv_trove_return_patterns`

Columns: `month, category_name, listing_id, reason_code, return_count,
returned_quantity`.

Use for: monthly return patterns by category and listing.

## 8. Metric definitions (starter set)

| Metric | Definition | Source | Denominator |
| --- | --- | --- | --- |
| TROVE listings published | Count of listings `published` in period | `v_trove_listing_supply` | — |
| TROVE order value | Sum of `total` for orders in period | `v_trove_order_activity` | orders |
| TROVE return rate | Returned lines ÷ completed lines | `v_trove_return_reasons` | completed order lines |
| RELAY supply | Active listings | `v_reuse_supply` | — |
| RELAY completed sales | Completed transactions | `v_reuse_completed_transactions` | — |
| RELAY time to sell | Median `days_listed` | `v_reuse_completed_transactions` | completed with `published_at` |
| RELAY offer activity | Offers per negotiation | `v_reuse_offer_conversion` | negotiations |
| FORGE task demand | Tasks published in period | `v_forge_task_demand` | — |
| FORGE proposal acceptance | Assignments ÷ submitted proposals | `v_forge_proposal_outcomes` | submitted proposals |
| FORGE completion | Completed ÷ assigned | `v_forge_proposal_outcomes` | assignments |
| HAVEN need coverage | Fulfilled ÷ required quantity | `v_haven_need_coverage` | required quantity |
| HAVEN completed handovers | Count of completed handovers | `v_haven_handover_activity` | — |
| HAVEN impact | Sum of recorded/estimated metrics | `mv_haven_impact_summary` | completed handovers |
| Cross-mode transitions | Confirmed transitions by direction | `v_item_lifecycle` | — |

Every metric must be reported with its period, filters and denominator. Avoid
single-number claims without context.

## 9. Data quality checks

Before analysis, the service should validate:

- Null/missing `published_at` on "published" records.
- `available_quantity` outside `0..total_quantity` (constraint should prevent).
- `completed_at` before `created_at` (should be prevented by logic).
- Duplicate review/assignment/transaction rows (unique constraints should
  prevent).
- Orphaned polymorphic references (no FK) — reconcile against entity tables.
- Currency mixing: filter to a single currency or convert explicitly.
- Timezone: all timestamps are UTC; report in a stated timezone.

## 10. Privacy and access

- The analytics role reads only what it needs; prefer views over raw tables.
- Aggregate before exposing; do not publish user-level PII.
- Small-group suppression: avoid reporting a metric when the denominator is
  below an agreed threshold.
- Identity documents and private contact data are never included in read models.

## 11. Consumption pattern (future)

```text
Python FastAPI
  └── read-only connection (conflumix_analytics)
        ├── query analytics.v_* / analytics.mv_*
        ├── pandas cleaning/aggregation
        └── NumPy/Matplotlib/Seaborn descriptive outputs
```

The C# API may also read `analytics` views for insight pages, but must apply the
same freshness and privacy rules. Do not duplicate aggregation logic in two
places without a shared definition.

## 12. Open questions

- Minimum sample threshold for RELAY price benchmarks.
- Which metrics the semester deliverable will actually present.
- Refresh cadence for materialized views.
- Whether insight pages read views directly or via the API.
- Currency handling if non-PKR listings are allowed.

# RELAY seller listing analytics follow-up (2026-12-12)

The seller dashboard listing slice reads only the current owner's `app.reuse_listing` records through the ASP.NET Core API. Its current snapshot includes listing states and active-listing category/condition/asking-price observations. The period series counts listing creation per Pakistan-local Monday week. Current status and asking-price measures are intentionally independent of the date range because historical state snapshots do not exist. A missing asking-price sample is null, not zero. The API caps source rows at 10,000 and FastAPI returns structured data for interactive React charts. No completed resale, accepted-offer or verified-payment data is available from this slice. See [verification](BE_RUS_03_VERIFICATION.md).


### FORGE skill review and approval deviation ? 16 December 2026

Both applied skill migrations remain unchanged. The additional view-write restriction lacked separate lead approval; current lead disposition is to keep it, with the deviation documented for Zeeshan. Solver role/reference hashes and all 50 category inventory records match baseline. Primary custom persistence/coverage and SQL-to-Python demand checks plus cumulative FORGE/86 Python tests pass. Legacy analytics.v_forge_skill_demand has no discovered runtime code or hosted view/function consumers, excludes custom requirements and includes drafts; no correction migration prepared. Active primary demand includes custom keys, but secondary heatmap/discovery group raw case-sensitive labels, so cross-surface normalization remains PARTIAL. Shared /insights is also browser-local. Exact evidence, prose-only proposals and manual acceptance: [review report](../testing/FORGE_SKILLS_REVIEW_20261216.md). No Solver production changes, migration or Git write in this review.


### FORGE analytical skill normalization ? 16 December 2026

Resolved the previously documented secondary case-split gap: primary demand, heatmaps/multivariate skill rows and discovery summaries now share canonical per-task skill identities, with original representative display labels retained. Discovery forwards existing skillDeclarations internally; no response/schema/taxonomy change. Targeted Python 55 and complete Python 91 tests pass; cumulative frontend suites/typecheck and API build pass. Stored records/Solver UI and legacy analytics.v_forge_skill_demand remain unchanged; that unused view is still predefined-only and lacks its documented publication predicate. No migrations or Git writes. [Current verification and remaining manual acceptance](../testing/FORGE_SKILLS_REVIEW_20261216.md), final normalization-correction section.


## BE-DON-02 need analytical contract (2026-12-18)

DON-07 B.5 uses one safe selected-need row, natural-grain distinct linked completed handovers (maximum 10,000), latest 100 event metadata rows and server snapshot time. Python reconciles compatible completed quantities to authoritative received before safe percentage/remaining calculations; edits do not reset time-in-status. Truncated/invalid state history is qualified or excluded. DON-12 preserves its five natural-grain sources and adds need category/status/urgency/locality/publication cohorts and category/unit-separated quantities. Scope/period/quality/denominators accompany outputs; no private contacts/documents or invented financial/beneficiary impact. [Full formulas](BE_DON_02_VERIFICATION.md).


## 2026-12-18 — DON-11 source contract

`GET /api/haven/matching/analytics` validates the active organization owner, current completion/suspension and fresh successful evaluation. It sends scoped active needs (actual requested/received/remaining, reporting category, locality UUID/label, urgency, accepted sources and independent estimates), opportunity evidence and actual active free donation resources to `/v1/haven/matching-analysis`. Private documents, contacts and addresses are excluded. Native suggestions and sale opportunities are distinct.

Pandas deduplicates natural IDs and groups only compatible category/unit/locality references; NumPy computes histogram bins and guarded ratios. Potential commercial supply deduplicates underlying item pools, is not donated supply and is not assigned to every need. Funding scenarios remain alternatives. Locality heatmap counts unmatched needs; locality gaps retain units. No price prediction, allocation producer or invented contribution-conversion/physical fulfilment. Original DON-07 and DON-12 remain. [Full formulas/quality/test evidence](BE_DON_06_VERIFICATION.md).


## Shared account source boundary (2026-12-18)

`GET /api/account/analytics` extracts only server-resolved account-scoped monthly payment, retained activity and marketplace/direction/rating aggregates in a consistent transaction. Internal `/v1/account/analysis` validates observations and computes descriptive summaries; it does not query business tables or create financial events. Dates use Pakistan months and saved payment-update timestamps, not bank settlement dates. Confirmed Sandbox payments remain tests; recorded incoming FORGE payments are not payouts. Monthly summary statistics use observed months only; refunds and gross values remain separate. No cross-currency or universal reputation average. Missing HAVEN monetary producers remain unavailable, and service failure returns a failure instead of zero. No materialized view, refresh job or database migration was introduced. [Evidence](SHARED_ACCOUNT_VERIFICATION.md).


## Shared review relationship correction (2026-12-19)

Review presentation now has assignment-derived author/recipient roles and authorized names/task or purchased-item titles. Existing activity, summary and Python analytics projections remain unchanged; no combined reputation aggregate, data filling or migration introduced. [Evidence and limitations](../testing/SHARED_REVIEW_SEMANTICS_20261219.md).


## Approved HAVEN / shared-account integration (2026-12-19)

Startup now retains resource/account analysis and registers the existing HAVEN claim-analysis implementation. Existing extraction, category/unit boundaries and zero/failure distinctions are preserved;172 Python tests pass. No analytical schema or formula change. [Current evidence and manual checklist](../testing/SHARED_HAVEN_INTEGRATION_20261219.md).
