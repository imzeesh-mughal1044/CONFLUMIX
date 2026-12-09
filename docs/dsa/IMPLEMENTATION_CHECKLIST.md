# DSA implementation checklist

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
