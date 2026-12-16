# Data Science Enhancement Implementation Checklist

## Shared notification integration (2026-12-12)

The shared notification consumer reads persisted recipient events and unread state only. It adds no analytics, synthetic demand metric or Python computation. Existing mode-specific Data Science work is unchanged; delivery/event counts must not be interpreted as purchases, completed tasks or handovers. [Source and limits](../database/SHARED_NOTIFICATION_HANDOVER.md).

## RELAY seller dashboard listing evidence (2026-12-12)

- [x] `reuse_seller.py` calculates reproducible seller-owned current listing state, active category/condition distributions and Decimal mean/median asking price over valid active observations. Pandas buckets actual created timestamps by Pakistan-local Monday week. The API passes only bounded, authorized private RELAY listing records.
- [x] Dashboard and dedicated seller analytics route render four interactive charts from the same structured FastAPI result. Date range applies only to listing creation activity; current snapshot metrics are explicitly independent. Empty and failed data retain chart structure without invented points or values.
- [ ] The assigned Data Science Enhancement Word document covers TROVE/FORGE, not a RELAY seller dashboard. PRD FR-DS-005 and Blueprint RUS-10/RUS-12/DS-03 support the implemented listing evidence. Offer, reservation, turnover, completed transaction, benchmark and price-history trend measures await authoritative later groups and definitions.

See [RELAY dashboard evidence](../database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-03 (2026-12-12)

- [x] Seller-owned persisted status counts and structured category/condition/price/negotiability fields are available from the private RELAY listing API for management and later authorized analysis.
- [ ] Listing counts are operational database aggregation, not Python Data Science. Approved RELAY benchmark, offer, sales and impact analysis require later transaction/metric contracts and remain outside this group.

See [BE-RUS-03 verification](../database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-01 (2026-12-11)

- [x] Persisted, mode-scoped RELAY category selections and typed custom attributes now provide structured future analytical dimensions through the shared API and private PostgreSQL tables.
- [ ] No approved BE-RUS-01 descriptive chart or metric was identified for onboarding/category setup. RELAY price, turnover, demand, offer and seller outcome analyses require later persisted listing/transaction records and metric contracts; this group does not present fixture counts as operational data.

See [BE-RUS-01 verification](../database/BE_RUS_01_VERIFICATION.md).

## BE-NPM-10 / DS-02 (2026-12-11)

- [x] Seller-authorized PostgreSQL extraction covers catalogue, effective stock, orders/items, settled payments, refund resolutions, published reviews and return requests in a bounded read-only snapshot.
- [x] FastAPI/Pandas/NumPy calculate approved category, stock, order, feedback, return and descriptive statistics. Decimal arithmetic preserves exact PKR financial totals.
- [x] The existing TROVE insights page reads the API and renders current data with category bars, weekly order line, status ring, reason Pareto and category/reason heatmap. Empty observations remain visibly structured; errors are separate.
- [x] Product ownership and date/category/product/status filtering are enforced at the API; Python reports source quality and minimum-sample conditions.
- [ ] Authenticated live extraction and responsive browser acceptance remain pending. Public marketplace-wide commercial metrics and historical engagement/conversion need an approved safe aggregate contract and genuine event history.

See [BE-NPM-10 verification](../database/BE_NPM_10_VERIFICATION.md) for definitions and executed checks.

## BE-NPM-08 / NPM-14 (2026-12-09)

- [x] API selects only authenticated seller-store order rows, aggregated once
  per order, then forwards bounded records to Python.
- [x] Python parses dates, validates amount/quantity/status, removes duplicate
  IDs, computes mean/median/population standard deviation, status counts and
  ordered units. IQR upper outliers are reported only for at least eight
  valid orders; outliers are not treated as fraud.
- [x] Seller orders page shows compact descriptive statistics above the table
  and retains the order detail timeline. Zero orders and analytics failure
  have separate states. Two focused Python tests pass.
- [x] Authenticated seller extraction of four bounded persisted test orders
  returned available analysis; those records were later removed by guarded
  cleanup. The analytics UI renders the resulting statistics, but direct
  visual browser acceptance was not performed.
- [x] NPM-15 descriptive return analysis is implemented in BE-NPM-09 using
  seller-scoped persisted requests and completed-order cohorts. See the
  BE-NPM-09 section below; live nonempty analysis is pending eligible records.

## BE-NPM-09 / NPM-15 and USER-08 (2026-12-11)

- [x] Published-only product rating count, average and five-bin frequency come
  from PostgreSQL `app.review`, filtered by product; no unrated product receives
  a fabricated score. Hidden/removed reviews are excluded.
- [x] The seller-authorized `/api/seller/trove/returns/analytics` endpoint sends
  at most 20,000 persisted return rows and completed-order category rows to
  Python. Pandas validates dates/reasons/statuses, removes duplicate IDs and
  groups reason frequency, category/reason frequency and monthly activity;
  NumPy computes cumulative shares and completed-return rates.
- [x] React renders approved NPM-15 reason Pareto, category/reason heatmap,
  monthly trend and category return-rate data. Empty observations, invalid rows
  and service failure remain distinguishable. Requested/approved cases are not
  counted as physically returned; a completed-return numerator is restricted
  to the selected completed-order cohort.
- [x] Three focused Python tests cover frequency versus completed return,
  empty data and out-of-cohort returns. Full analytics suite result is in the
  [verification record](../database/BE_NPM_09_VERIFICATION.md).
- [x] A bounded authenticated COD test produced one persisted request and the
  seller analytics returned that request with zero physically completed returns.
  Guarded cleanup removed every test record and restored stock. The hosted
  database had zero completed orders and returns before the test.
- [ ] Authenticated responsive chart visual acceptance remains outstanding.

## BE-NPM-07 / NPM-02 and NPM-03 (2026-12-09)

- [x] Browse analytical extraction now matches public published/sold-out and active-store eligibility,
  typed attribute filters, category descendants and effective promotional prices.
  The histogram population is the complete filtered set before UI pagination,
  bounded to 10,000 records by the existing Python gateway.
- [x] Live API/Python response on 21 hosted published products reported 21 valid
  prices and generated a price histogram. The existing Python tests passed 13 cases.
- [x] The UI distinguishes no matching records from service failure and product
  rating analysis failure from zero published ratings.
- [ ] A larger real dataset is needed to validate the 10,000-record analytical cap
  and quartile interpretation at scale. Authenticated browser rendering is unverified.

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

# BE-NPM-06 / NPM-13 descriptive promotion analysis (2026-12-09)

- [x] Python computes promotion status counts, current effective discount distribution/statistics, current base-vs-promotional price observations, 30-day creation/schedule activity, a 60-day schedule calendar and distinct promoted-product category coverage from bounded seller-scoped persisted inputs.
- [x] React renders five charts with counts, units, legends, dates and empty-data structures. No browser-local promotion data is used for activation or analytics.
- [x] Automated Python unit tests include empty input, fixed/percentage pricing and schedule-state cases; full suite passed 13 tests.
- [x] Authenticated analytics gateway returned persisted counts for two tagged demo promotions after activation and deactivation.
- [ ] Authenticated browser chart rendering is unverified because no browser-control tool was available; the local page returned HTTP 200.
- [ ] Realized sales, redemption and return performance remain unavailable until order rows carry promotion attribution. Do not infer sales from scheduled discounts.

# BE-NPM-05 / NPM-12 import-quality increment (2026-12-08)

- [x] The Python analytics service computes uploaded dataset dimensions, per-column missing counts and percentages, duplicate non-empty SKU counts, valid/invalid proportions and a missing-value matrix using Pandas.
- [x] The import page requests this analysis through the authenticated ASP.NET seller gateway and renders a bounded missing-value pattern plus summary. Analysis does not mutate operational fields or impute values.
- [x] Empty datasets and duplicate identifiers have direct unit tests.
- [x] Python additionally reports mapped numeric type errors and a median-imputation preview. Operational filling is a separate explicit seller choice, re-previewed and recomputed server-side with provenance in the import operation; source data is not mutated.
- [x] Source code calls owner-scoped backend import/export endpoints and persistent bulk history/rollback rather than browser-local execution. Nullable-draft migration `20261208182054` is hosted and postflight-verified.
- [x] Authenticated read-only NPM-12 quality gateway returned an 8-row, 14-column missing-value matrix and two imputation proposals. Seller dashboard analytics returned `available` with four chart datasets.
- [x] Authenticated live import created three tagged private drafts, persisted mapped Brand and authorized median-imputed values, rejected duplicate creation on replay, exported those drafts, and retained price-change/rollback audits with both original prices restored. Supabase MCP verified draft and audit rows.
- [ ] Two-account BOLA and authenticated browser rendering of approved visualizations remain unverified: only one authorized demo account and no browser-control tool were available. Do not describe these as passed.
- [ ] The available Data Science Word document explicitly identifies NPM-12 import/export quality, but no NPM-10 or NPM-11 labels were found in its extracted text. Do not invent their requirements; reconcile with the project lead's authoritative page-ID mapping when available.

## BE-NPM-08 refinement Data Science (2026-12-10)
- [x] Public product and approved price/availability analytics use active variant stock when variants exist, otherwise base listing stock. Order analytics continue to use persisted status and item rows.
- [x] Cart additions and saved-product counts are labeled distinct interest, not purchases. Verified payment, reserved units and delivered fulfillment remain distinct states.
- [x] No new graphs or unapproved analytical features were added. Python order analysis remains descriptive and does not label order values verified revenue.
- [ ] Full bounded COD/fulfillment live data acceptance and authenticated chart rendering need separate evidence. See [refinement contract](../database/BE_NPM_08_REFINEMENT.md).

### 2026-12-10 refinement data evidence
The bounded COD test produced actual pending, cancelled and completed records with separate `not_collected` and `offline_recorded` payment states; test data were removed after acceptance. No graph or durable analytical claim was derived from temporary rows. The approved order-analysis unit functions passed two direct assertions; the full Python test collection could not run in the current global interpreter because it lacks project `httpx2`/pytest setup.
2026-12-11 TROVE refinement: persisted archives leave order analytics intact. Future BE-NPM-10 extraction must keep order fulfillment state, payment state, return quantity/disposition, refund-obligation state and seller listing section separate; a cancelled paid order is not a completed refund, and a received damaged item is not stock. Public 1–5 rating distribution is customer feedback, not an additional analytics dashboard. No new Data Science graph was added.

2026-12-11 BE-RUS-02: persisted RELAY listings capture category, condition, asking price, usage and repair disclosures as structured fields for later authorized descriptive analysis. A listing or asking-price change is not a completed resale or market benchmark. BE-RUS-08 price benchmarking and seller analytics require actual eligible transaction evidence and Python computation; neither is implemented here. The current seller page counts persisted own listings and asking-price reductions only. See [verification](../database/BE_RUS_02_VERIFICATION.md).
2026-12-11 RELAY listing refinement: COD/Safepay choices are seller declarations only. Do not count these as completed orders, payments, conversions, or demand. No new Python metric is supported until an authorized RELAY checkout record exists.

2026-12-12 BE-RUS-04 RUS-02: [x] Python computes mean and median PKR asking prices over all eligible filtered RELAY listing rows before pagination, with ID deduplication and invalid/currency exclusion. [x] Browse labels the result as asking prices and distinguishes zero matches from analytics failure. [x] No detailed browse graph was added; the approved Enhancement source assigns distributions to DS-03 and benchmarks to RUS-09. [ ] Diverse live data for subgroup and multi-page distribution validation remains unavailable (one eligible hosted listing). [Evidence](../database/BE_RUS_04_VERIFICATION.md).

## FORGE notification integration boundary - 13 December 2026

This group changes transport/persistence of approved events, not task/proposal/workroom analytical calculations or chart contracts. Applicable screens use the shared USER notification surfaces; no separate page-specific analytical enhancement for notification delivery was found. Existing operational events remain distinguishable from completed work and payment; notification counts are not demand or success metrics. FORGE DS-04/TSM charts and FastAPI code were preserved; FastAPI health 200. No synthetic metrics or unnecessary chart added. Regression/build failures from shared navbar/dependency drift and blocked authenticated acceptance are recorded in `../database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`; no blanket cumulative sign-off is claimed.

## Notification recovery cumulative analytical checks - 13 December 2026

- [x] Existing interactive Recharts dependency restored at locked 3.11.3; no replacement images/SVG implementation or version upgrade.
- [x] Python complete suite 86 passed, two existing deprecation warnings; nine previously verified FORGE/TROVE analytical endpoints returned 200 and malformed discovery 422.
- [x] Existing FORGE chart/range/role/Studio regression checks, frontend typecheck/lint/production build pass. No analytical formulas/DTOs or page-specific DS functions changed.
- [ ] Actual authenticated chart/mobile/notification UI acceptance remains blocked by sandboxPolicy; do not infer it from HTTP/build results. Price event persistence separately blocked by withheld reference deployment.

Transport/event counts are not reinterpreted as completed work, available workforce or paid transactions. See the approved recovery continuation in `../database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`.

### FORGE hosted activation � 15 December 2026 (supersedes deployment blockers)
Approved three-code migration deployed via MCP as 20261215171445_forge_price_notification_types; local SQL renamed to match hosted version, no remote-history rewrite. All codes/defaults verified. Historical 15 notifications remain unread and full-row fingerprint afc93d105616b109b1dc0f80dcba1a54 unchanged after deployment/rollback tests. Price persistence 12, producer 16, payload 25 and classification 42 checks pass; seven frontend suites and 86 Python tests pass. Updated web/API/analytics running on 3000/5000/8000 for manual acceptance; health/database health 200. Anonymous notification routes 401; public marketplace pages 200. Browser sandboxPolicy connection failure and unavailable dedicated FORGE sessions leave signed-in cross-account/read-state/visual acceptance manual. TROVE public script is partial due Windows PowerShell unsupported SkipHttpErrorCheck; discovery/categories and negative-price probes passed separately. No academic completion inferred from manual gaps; analytical source/computation unchanged. Full evidence, current migration path, service PIDs and exact acceptance URLs: [FORGE integration report](../database/FORGE_NOTIFICATION_INTEGRATION_20261213.md), latest approved hosted activation section (resolve from repository root).


## FORGE category search correction ? 16 December 2026

API-backed search/select now uses existing parent/group metadata, normalized name/group matching and explicit loading/empty/error/retry states. Persisted edit slugs and specialized fields are preserved; Solver search shares the matcher. All 50 active reference records and 40 authored field mappings verified, frontend category/Studio/notification regressions and typecheck/lint pass, and real draft/publish/edit helpers pass rollback-only persistence/owner checks. Existing category UUIDs/skill declarations and DS-04 inputs remain unchanged; no new metric, schema, API contract or migration. Browser/native-popup acceptance remains manual due sandboxPolicy initialization failure. Existing web/API reused on 3000/5000 (healthy); analytics 8000 not running or required. [Implementation, tests, affected files and manual checks](../testing/FORGE_CATEGORY_SEARCH_20261216.md).


### FORGE dependent category selectors ? 16 December 2026

Supersedes the single grouped picker: Category uses six existing parent groups; Task category is disabled until selection and then shows only its children. Search/clear and native scrolling/keyboard behavior retained. Parent changes clear incompatible selection after the existing attribute-protection confirmation; edits restore parent from saved leaf. Solver uses grouped multi-checkboxes and preserves legacy saved selections. Verified inventory: 50 active records = 6 groups + 40 original task categories + 4 standalone legacy records; no taxonomy/database write. Typecheck, targeted lint, expanded category regression and seven FORGE suites pass. Native popup/signed-in visual acceptance remains manual; current web/API healthy on 3000/5000; analytics 8000 stopped. Existing DS-04 UUID declarations/analytics contracts preserved. [Exact inventory, changes, evidence and acceptance](../testing/FORGE_CATEGORY_HIERARCHY_20261216.md).


### Publisher-only custom required skills ? 16 December 2026

Task authoring/editing accepts free-text skills with optional verified-label suggestions, Add/Enter, chips, normalized dedupe and neutral pristine validation. Solver UI/client and complete role rows are unchanged. Approved hosted migrations 20261216070011 (private task_custom_skill + unified invoker view) and 20261216070344 (narrow inherited view writes) are aligned locally. Existing UUID/custom declarations feed read-only normalized coverage and DS-04 extraction without taxonomy/profile writes; Python response/formulas unchanged. Frontend/real-helper persistence/coverage/notification checks and 86 Python tests pass; signed-in browser acceptance remains manual. [Changes, fingerprints, security, exact tests and acceptance](../testing/FORGE_PUBLISHER_SKILLS_20261216.md).


### FORGE skill review and approval deviation ? 16 December 2026

Both applied skill migrations remain unchanged. The additional view-write restriction lacked separate lead approval; current lead disposition is to keep it, with the deviation documented for Zeeshan. Solver role/reference hashes and all 50 category inventory records match baseline. Primary custom persistence/coverage and SQL-to-Python demand checks plus cumulative FORGE/86 Python tests pass. Legacy analytics.v_forge_skill_demand has no discovered runtime code or hosted view/function consumers, excludes custom requirements and includes drafts; no correction migration prepared. Active primary demand includes custom keys, but secondary heatmap/discovery group raw case-sensitive labels, so cross-surface normalization remains PARTIAL. Shared /insights is also browser-local. Exact evidence, prose-only proposals and manual acceptance: [review report](../testing/FORGE_SKILLS_REVIEW_20261216.md). No Solver production changes, migration or Git write in this review.


### FORGE analytical skill normalization ? 16 December 2026

Resolved the previously documented secondary case-split gap: primary demand, heatmaps/multivariate skill rows and discovery summaries now share canonical per-task skill identities, with original representative display labels retained. Discovery forwards existing skillDeclarations internally; no response/schema/taxonomy change. Targeted Python 55 and complete Python 91 tests pass; cumulative frontend suites/typecheck and API build pass. Stored records/Solver UI and legacy analytics.v_forge_skill_demand remain unchanged; that unused view is still predefined-only and lacks its documented publication predicate. No migrations or Git writes. [Current verification and remaining manual acceptance](../testing/FORGE_SKILLS_REVIEW_20261216.md), final normalization-correction section.
