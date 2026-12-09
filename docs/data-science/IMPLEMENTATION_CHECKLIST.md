# Data Science Enhancement Implementation Checklist

This checklist supplements the PRD and draft TRD. On 2026-12-06 the complete
SRS, Blueprint and Data Science Enhancement Report were inspected from the
private, ignored local reference folder. Those documents are intentionally not
version-controlled. Repository documentation and current source remain the
shareable implementation record.

| Group | Pages | Frontend | ASP.NET API | Python analytics | Status |
| --- | --- | --- | --- | --- | --- |
| TROVE Group 1 | NPM-02 Browse, NPM-03 Product Details | Existing pages inspected; production analytics presentation pending final wiring | Published-record extraction and failure-tolerant gateway implemented | Price/availability, rating/completeness and Matplotlib endpoints implemented | Partial — frontend wiring and live-data acceptance pending |
| BE-NPM-01 | NPM-04A Seller Setup, NPM-07 Storefront, NPM-08 Seller Dashboard | Existing onboarding/storefront retained; seller dashboard analytics integrated | Existing protected onboarding/store APIs retained; protected seller dashboard extraction/gateway added | Nine KPIs, seven descriptive capabilities, cleaning metadata and four charts implemented | Implemented; live authenticated browser/database verification pending |
| BE-NPM-02 | NPM-04B Categories & Attributes; foundations for NPM-06, NPM-08, DS-01 and DS-02 | Authoritative taxonomy, typed field metadata, explicit loading/empty/error/save states | Stable category/attribute IDs, typed units/options, seller-scoped completion and effective-requirement contract implemented and deployed | No new dashboard added; existing analytics retained and regression-tested | Implementation/deployment complete; live authenticated browser and two-account acceptance pending |
| Later TROVE groups | NPM-09, NPM-12, NPM-14, NPM-15, DS-02 | Not in BE-NPM-01 | Not in BE-NPM-01 | Histogram contract available; full DS-02 presentation deferred to its group | Preserved |

For each future group:

1. Identify affected page IDs and the authoritative record source.
2. Map metrics, exclusions and denominators.
3. Implement frontend, API and shared Python changes without duplicating engines.
4. Test invalid values, duplicates, empty data and authorization.
5. Record actual commands and results before marking a page complete.

## Group 1 boundaries

- Browse calculations use the complete API-filtered set, not UI pagination.
- Only published or sold-out listings from non-suspended stores are selected.
- Ratings are published TROVE reviews connected through an order item.
- Return patterns include approved or completed requests only.
- Completeness describes recorded information, not seller trust.
- Python receives no credentials and performs no authoritative writes.
- Browser fixtures are not production analytical evidence.

## BE-NPM-01 analytical definitions

- ASP.NET resolves the authenticated user to the owned TROVE store before any
  operational records are selected.
- The eligible order population is the distinct seller-store orders inside the
  applied reporting period and optional category filter.
- Completed outcomes include `completed` and post-completion return workflow
  statuses; their raw statuses remain distinct in the status distribution.
- Recorded order totals are aggregated once at order level and never repeated
  after joining order items.
- Best-selling category uses completed-order item quantity, with ties returned
  as an explicit category list.
- Return rate counts distinct orders with an approved or completed return.
- Missing or invalid values remain unavailable and are reported through
  data-quality metadata rather than converted to zero.
- Completed-order values are recorded amounts, not verified revenue, earnings
  or received payments.
- React retains responsive KPI and chart containers for loading, zero activity,
  insufficient observations and service failure. Empty axes/rings are structural
  UI, not fabricated observations; retry and date-range controls call the
  authenticated ASP.NET endpoint.
- Matplotlib and Seaborn remain optional analytical renderers. They do not
  replace React's responsibility for website visualization and state handling.
# BE-NPM-03 — persisted product-quality foundation

- [x] Product drafts and publication state persist in PostgreSQL.
- [x] Typed attribute values retain definition snapshots for descriptive completeness analysis.
- [x] Deterministic quality response reports score, blocking errors, media coverage and required-attribute completion.
- [x] No fabricated product, transaction or chart records were inserted.
- [ ] Category/price/quality distribution charts await sufficient authorized real listings and a later approved analytics surface.
# BE-NPM-03 continuity note (2026-12-07)

Persisted product status, standard/custom category references, typed attribute values,
stock quantity, price, media count and timestamps now provide analytics-ready source
fields. No listing, order or transaction records were fabricated for charts. TROVE
analytics must continue to distinguish an empty real dataset from service failure.

The section-picker correction uses persisted, owner-scoped section IDs and adds
no synthetic listing or analytics data. Data Science status is unchanged.

The media-attachment correction changes only how client image order obtains
persisted media IDs; analytical source fields and checklist status are unchanged.

Corrective integration (2026-12-07): owner listing and public catalogue reads now
consume persisted products. This creates no sales, demand or transaction facts.
Product analytics must still distinguish no records from service failure. Local
database connectivity currently prevents post-publication count/chart verification.

