# DSA implementation checklist

## BE-NPM-06 / NPM-13 (2026-12-09)

- [x] Server-side overlap uses interval intersection (`start <= other.end && end >= other.start`) and product/category scope intersection. The API rejects deterministic conflicts instead of stacking discounts.
- [x] Bounded, paginated seller/product searches avoid loading the entire catalogue into the browser.
- [x] A store-level advisory lock and optimistic version provide serial confirmation and stale-edit detection.
- [ ] Measure query plans and performance with a larger real promotion dataset; the hosted table currently has no promotion rows.
