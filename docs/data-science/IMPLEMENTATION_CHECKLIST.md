# Data Science Enhancement Implementation Checklist

## 2026-12-12 FORGE approved workflow enhancement

- Existing approved discovery, publisher, TSM-08 proposal and TSM-10-12 execution/insights calculations and charts preserved. New Studios/profile/reputation are lead-approved extensions, not invented Blueprint page IDs.
- PostgreSQL selects authorized persisted proposals/snapshots; FastAPI/Pandas/NumPy compute pricing-mode frequencies, latest confirmation outcomes and agreed-minus-offered descriptive distributions. React reuses existing charts with axes/loading/error/empty states.
- Pending confirmation is pending activity, not acceptance or a completed decision. Declined offers withdraw; they are not silently counted as publisher rejections. Legacy offered snapshots remain unknown. No paid earnings/revenue/settlement labels or synthetic values.
- Published rating count/average/distribution exclude null ratings from numeric denominators. Written feedback remains visible. Declared skill coverage deduplicates normalized reference IDs; it is not verified competence or AI matching.
- Free-text availability is not maintained workforce capacity; availability ratios remain unavailable. Existing discovery input-validation fix preserved. Complete suite: 63 passed; actual nine-route HTTP and SQL/FastAPI consistency passed.
- Authenticated chart/browser/mobile acceptance remains open due browser initialization failure. [Exact evidence and manual steps](../database/FORGE_APPROVED_ENHANCEMENT_20261212.md). Approved private specification documents unchanged.

2026-12-11 received-feedback follow-up: cross-referenced Blueprints USER-08 and
TSM-10/11/12 with the private Data Science Enhancement document. USER-08 has no
page-specific analytical heading in that document; this fix adds operational
record counts/list eligibility only. Existing TSM-08 proposal analytics and
DS-04/Python calculations remain unchanged. Pending feedback is never used as
published ratings or fabricated analytical evidence. No predictive/AI feature.

Manual acceptance fix (2026-12-11): protected TSM-08/09 and DS-04 query syntax
now avoids raw-string ANDp/WHEREt concatenation. Actual restricted-role query
results pass solver/owner/foreign-scope checks and FastAPI contract (three solver
proposals/four public tasks at checkpoint). No rate denominator or Python formula
changed. TSM-08 retains its approved status bar, compensation box/insufficient
state and weekly activity plus statistics in loading/error/empty/populated states;
explicit responsive chart framing and retry prevent service failure appearing
as zero activity. Four-state React markup tests pass; actual browser responsiveness
and authenticated rendered acceptance still need confirmation.

## BE-TSM-06–08 / FORGE (2026-12-11)

Post-migration calculation check uses actual SQL-scoped records through running
FastAPI: 4 published tasks, mean proposals 0.5, 2 solver proposals, 1 accepted
decision, 100% acceptance and 0% task completion matched independent SQL. Shared
profile-skill availability remains unavailable, as required for missing data.
Migrations are now deployed, but authenticated analytical gateway scoping and
rendered chart acceptance still require browser testing; no fake data was committed.

Final traceability and acceptance matrix: [consolidated report](../database/BE_TSM_06_08_DELIVERY_REPORT.md).
All 26 analytical tests pass on the candidate; authorized page/SQL comparison
and rendered charts remain pending. Normalized profile-skill availability is
still unavailable. Upstream `d0819f3` adds TROVE order analysis; preserve that
router alongside all four FORGE analytical routes during lead integration and
repeat the combined suite after the actual merge. No merged-main test is claimed.

- [x] Inspected private approved SRS/Blueprint and Enhancement report B.1–B.5. Operational TSM-10/11/12 records feed recorded lifecycle analysis; no unsupported standalone history chart was invented.
- [x] Retained TSM-07 publisher/Pandas contract and charts; restored missing TSM-02 discovery FastAPI router; retained all TROVE analytical routes.
- [x] Added solver/authorized publisher proposal rates/activity/comparable compensation, status chart and supported box summaries for TSM-08/09, with completed acceptance preserved and pending/withdrawn excluded from decision denominators.
- [x] DS-04 source implements public-published cohort category/skill/status frequencies, budget groups/histograms/KDE, category box plots, budget-proposal scatter, actual-time activity, completed durations, correlation/pair counts, IQR outliers retained, and bounded multivariate crosstabs. Loading/service failure/empty/zero/insufficient states are distinct.
- [x] Tests cover empty/deduplicated/cohort/comparability/invalid-duration/acceptance/outlier cases; full Python suite passed 24 tests at the recorded checkpoint. Existing discovery returned real sampleSize=4; no fake dataset was inserted.
- [ ] Recorded profile-skill availability is blocked: app.user_skill is absent and no normalized maintained source is established. API explicitly returns unavailable/null, not a proxy based on proposals.
- [ ] Hosted execution migration, authenticated statistical comparison/ownership tests, rendered mobile/desktop chart acceptance and actual post-merge regression remain pending. No predictive model or solver ranking was added.

Definitions, thresholds, cohort semantics, charts and test limitations: [BE-TSM-08](../database/BE_TSM_08_VERIFICATION.md).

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

## FORGE fresh final audit ? 12?13 December 2026

- [x] Complete current Python suite: 63 passed, two dependency deprecation warnings; pip check clean, existing versions unchanged.
- [x] All nine registered analytical POST routes returned 200 with valid contracts; malformed discovery returned 422. Legitimate missing/null/empty skills remain distinct from malformed task identity/type.
- [x] Actual restricted-role SQL/FastAPI solver/owner/foreign and marketplace/filter comparisons passed; four proposal and five marketplace rows in this snapshot. No fabricated metrics or inferred legacy price snapshots.
- [x] Controlled chart loading/error/empty/populated render contracts and status/activity/pricing/confirmation charts retained; frontend typecheck/lint/build passed.
- [ ] DS-04 profile-declaration availability/demand ratio is not wired: persisted `forge_role_profile.skill_ids` exist, but marketplace API supplies `availability=null`. This is partial integration, not justification for inventing workforce availability.
- [ ] Approved per-proposal compensation comparison bar visualization remains absent; grouped statistics/box plots do not substitute for that view.
- [ ] Actual authenticated desktop/mobile chart acceptance remains blocked by browser runtime initialization. User-reported prior manual acceptance is separate evidence.

Lead review must disposition these coverage gaps before marking all approved page-specific DS requirements complete. See the final independent audit in `docs/database/FORGE_APPROVED_ENHANCEMENT_20261212.md`.

## FORGE pending requirements completion - 13 December 2026

This supersedes the preceding two unchecked implementation gaps, not the open browser acceptance item.

- [x] DS-04 distinct eligible solver-profile counts from persisted reference/custom declarations forwarded by existing API, matched by stable namespaced keys; no individual profile data exposed.
- [x] Recorded demand/profile key union handles demand-only, declared-only, zero/unavailable, positive denominator and empty cohorts; grouped comparison and existing ratio table retained.
- [x] TSM-09 Review Proposals individual compensation bars show actual offered/requested/range/latest negotiated/assignment-agreed fields without implying a pending offer is agreed. TSM-08 My Proposals retains its approved existing analytics.
- [x] Six new Python tests (complete suite 69 passed), nine-profile/six-key read-only SQL fixtures, two live skill groups, one owner proposal with seven SQL monetary comparisons and 41 new frontend assertions passed.
- [x] Existing frontend regressions, typecheck/lint (five existing warnings), production build and all nine analytical HTTP endpoints passed.
- [ ] Authenticated browser desktop/mobile, valid-session two-account HTTP acceptance remain unverified due missing sandboxPolicy. Exact manual URLs in the consolidated delivery report.
