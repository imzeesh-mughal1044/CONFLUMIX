# DSA implementation checklist

## BE-NPM-08 / TROVE checkout and orders (2026-12-09)

- [x] `TroveCheckoutEndpoints.LoadLines` orders cart rows by listing and item ID before checkout locks and stock updates. This gives a deterministic traversal for concurrent carts; the database still manages row locks. Sorting cost follows the PostgreSQL plan, with O(n) application storage for n cart lines. Empty, unavailable, mixed-store and insufficient-stock carts are rejected.
- [x] `TroveCheckoutEndpoints.Create` performs one traversal for authoritative line totals and uses a PostgreSQL unique checkout key plus a SHA-256 request digest for durable idempotency. Application aggregation is O(n) time and O(n) space for the loaded lines; database uniqueness handles concurrent retries. Different details with the same key are rejected.
- [x] `TroveOrderEndpoints.List` uses scoped, parameterized SQL search, deterministic date/ID sort and bounded pagination. Database cost depends on indexes, match selectivity and offset; transfer/storage is O(pageSize). Invalid filters and page sizes are rejected. Larger order datasets are needed for plan and latency measurement.
- [x] `TroveOrderEndpoints.ChangeStatus` uses an explicit finite set of allowed fulfillment transitions and optimistic version checks; membership checks are O(1) for the fixed transition set. Payment state remains separate.
- [x] `SafepayEventWorker` uses the unique provider event token and tracker reference in PostgreSQL for duplicate detection, and processes due events in bounded batches. A duplicate cannot create another payment or stock movement; out-of-order/uncertain events require reconciliation.
- [x] Authenticated concurrent COD checkout with one idempotency key created one order; changed details returned 409. A synthetic event signed with the configured Sandbox webhook secret was posted twice through the public tunnel and produced one event row. Repeated provider reporter checks left one payment/attempt and no additional stock movement. A genuine provider-originated webhook is still unverified.

## BE-NPM-07 / public TROVE discovery (2026-12-09)

- [x] PostgreSQL uses its indexed published-listing predicate, category parent-child
  recursion, SQL set intersection for filter groups, typed attribute existence,
  explainable CASE relevance, deterministic ORDER BY and bounded top-page retrieval.
  Query cost depends on selected predicates and matches; page transfer is O(pageSize).
- [x] Browser pagination never loads the entire catalogue. A read-only integration
  script checked 21 results across five pages, no duplicates, stable ordering,
  store/section containment, sorting and invalid-parameter rejection.
- [x] Hosted EXPLAIN for the published newest-product slice used
  `ix_product_listing_public` and returned 12 rows; this is not a benchmark of the
  complete filtered query.
- [ ] Evaluate full-query plans with a materially larger legitimate dataset before
  adding full-text or trigram indexes for description and attributes.

## BE-NPM-06 / NPM-13 (2026-12-09)

- [x] Server-side overlap uses interval intersection (`start <= other.end && end >= other.start`) and product/category scope intersection. The API rejects deterministic conflicts instead of stacking discounts.
- [x] Bounded, paginated seller/product searches avoid loading the entire catalogue into the browser.
- [x] A store-level advisory lock and optimistic version provide serial confirmation and stale-edit detection.
- [ ] Measure query plans and performance with a larger real promotion dataset; the hosted table currently has no promotion rows.

## BE-NPM-08 refinement DSA (2026-12-10)
- [x] `TroveShipmentEndpoints.Next`: fixed-size C# dictionary of allowed fulfillment transitions; O(1) membership for the bounded state set, O(1) auxiliary space per decision. Business state validation is custom; optimistic version and SQL transaction are database concurrency mechanisms.
- [x] `TroveCheckoutEndpoints.Create`: one-store validation, stock checks and conditional decrement over n cart lines, O(n) application traversal; database row locks, indexes and serializable retry determine actual database cost.
- [x] `TroveShippingCalculator.Estimate`: deterministic min/max date arithmetic, O(1) time and auxiliary space per order.
- [x] `NotificationEndpoints` and `TroveSavedEndpoints`: recipient and dedupe-key indexed lookup, bounded pagination, `COUNT(DISTINCT)` interest aggregation; SQL execution complexity depends on indexes, rows and plan and is not a guaranteed Big O.
- [x] `TroveShipmentEndpoints.Get`: ordered event history uses `(shipment_id,occurred_at,id)` B-tree index; indexed range retrieval is typically O(log n + k), plan dependent, for k returned events.
See [refinement contract](../database/BE_NPM_08_REFINEMENT.md).

### 2026-12-10 runtime DSA evidence
A one-unit listing was reserved once, restored once after cancellation, then reserved once by a second COD order; duplicate same-key placement and repeated cancellation/settlement were rejected or idempotent. Ordered shipment events included placed, five seller milestones and one delay. This verifies the concrete transaction/state path for one buyer, not the two-buyer concurrency bound or a benchmark.

### 2026-12-10 last-unit concurrency evidence
Two independent buyers raced one final unit through concurrent COD checkout. One conditional transaction inserted an order (201); the other returned conflict (409). Stock changed from one to zero, then to one after a single eligible cancellation. This is bounded live evidence for atomic reservation and restoration, not a throughput benchmark.
