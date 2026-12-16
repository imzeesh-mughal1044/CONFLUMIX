# CONFLUMIX Backend Flow

## BE-RUS-04 public discovery (2026-12-12)

`ReuseDiscoveryEndpoints` reads active RELAY listings with active participation/store, validates bounded public filters and performs deterministic SQL pagination. Category and typed observed-attribute facet endpoints use public eligible records. `ReusePublicListingEndpoints` adds persisted price history and seller verification to detail; private media remains proxied by the API. `ReuseSavedEndpoints` enforces bearer authentication and account ownership over existing `app.saved_item` rows. The API forwards all filtered PKR asking prices to internal Python `/v1/reuse/browse-analysis` for mean/median; analytics failure is reported separately from zero matches. [Verification](database/BE_RUS_04_VERIFICATION.md).

## Shared notification flow (2026-12-12)

`NotificationEndpoints` already exposed authenticated list/count/read/read-all operations. The list now recognizes historical FORGE rows with null mode from their task entity type and filters them as `forge`; new producers should set mode explicitly. Recipient identity is resolved from the validated account, not client input. Stored links are restricted to internal paths on response. No schema change or privilege grant was needed. [Contract and verification](database/SHARED_NOTIFICATION_HANDOVER.md).

## RELAY seller dashboard analytics (2026-12-12)

`GET /api/seller/reuse/listings/analytics` resolves the authorized RELAY seller and reads a bounded private listing set with a parameterized owner predicate. It validates Pakistan-local date inputs and forwards observations only to internal FastAPI `/v1/reuse/seller-dashboard-analysis`. Python returns current listing snapshot aggregates and period-based creation activity; no transaction or payment values are inferred. No migration or browser table grant was added. [Evidence](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-03 seller management (2026-12-12)

`GET /api/seller/reuse/listings/management` resolves the authenticated RELAY store, validates bounded filters/sort/page, then returns seller-owned listing rows and section counts. Version-checked POST deactivate/reactivate and DELETE unused draft actions preserve separate availability and historical records. The existing publication endpoint remains authoritative. No migration or direct browser table access was added. [Verification](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-01 seller and category flow (2026-12-11)

The existing seller draft, identity documents, profile and per-mode store remain the onboarding source. `GET /api/seller/marketplaces` reads account-owned active modes; `POST /api/seller/marketplaces/{mode}/activate` locks the existing eligible seller, validates new store fields and creates only missing participation/store records. TROVE and RELAY category routes share the same ownership, taxonomy, custom-definition and versioned transactional save implementation, scoped by mode. Hosted migration `20261211123446_be_rus_01_category_configuration.sql` widens the private configuration mode constraint. Authenticated runtime acceptance remains pending; see [verification](database/BE_RUS_01_VERIFICATION.md).

## BE-NPM-10 seller insights (2026-12-11)

`GET /api/seller/trove/insights` requires a validated seller identity, resolves its store, checks selected product ownership and reads bounded PostgreSQL records in a repeatable-read, read-only transaction. The API forwards rows to internal FastAPI `POST /v1/trove/seller-insights`; Python calculates approved descriptive measures with Pandas, NumPy and Decimal money. The frontend receives only aggregate results. No database migration or browser privilege was added. Definitions, coverage and verification limits are in [BE-NPM-10 verification](database/BE_NPM_10_VERIFICATION.md).

## BE-NPM-08 purchase flow (2026-12-09)

The final payment acceptance evidence is in
[`database/BE_NPM_08_VERIFICATION.md`](database/BE_NPM_08_VERIFICATION.md).
Faria's shared-contract handover is in
[`database/CONFLUMIX_PAYMENTS_HANDOVER.md`](database/CONFLUMIX_PAYMENTS_HANDOVER.md).

`/api/trove/cart` and item mutations require a Supabase JWT and immutable
account ID. Checkout quote reads current listing/variant stock and exclusive
promotion price. `POST /api/trove/checkout/orders` accepts a checkout UUID,
expected amount, contact, address and COD/Safepay Sandbox selection; it
revalidates a single-store cart in a serializable PostgreSQL transaction,
locks listing stock, snapshots order items, decrements stock, and converts the
cart. A buyer/key unique index prevents duplicate orders. COD starts
`not_collected`; a store-scoped seller can record offline cash only after
manual order completion. Safepay starts with a persisted pending order,
payment record and attempt. The ASP.NET server creates the sandbox tracker and
hosted checkout URL, with no payment instrument data stored locally.

`POST /api/payments/safepay/webhook` accepts only correctly signed raw-body
HMAC-SHA512 events and durably deduplicates their tokens. Missing webhook
secret returns 503. A worker checks signed events against Safepay's reporter
API before confirming tracker, PKR amount and currency. An authenticated buyer
can also request server-side verification after returning from Safepay;
the browser redirect alone never settles an order. A due reservation is
released only after Safepay reports a terminal cancelled/expired tracker;
ambiguous outcomes require reconciliation. The webhook route is not publicly
reachable until the project lead sets up the HTTPS tunnel and signing secret.

`GET /api/seller/trove/orders/analytics` extracts only the seller's own saved
order rows and forwards them to Python's NPM-14 analysis. Missing Python
service returns a service failure, not zero orders.

## BE-NPM-07 public discovery (2026-12-09)

`GET /api/trove/discovery` returns `{items,total,page,pageSize}` using PostgreSQL
filtering and deterministic ranking before pagination (1–48 items, page 1–10000).
`GET /api/trove/discovery/categories` returns active TROVE taxonomy nodes with descendant-inclusive
eligible product counts; `GET /api/trove/discovery/facets` returns bounded names and
typed attribute values observed on public listings. Exact title > partial title >
category > storefront > brand > description is the explainable relevance order.
Within the single selected attribute value there is no multi-value operator;
different filter groups combine with AND. The category filter includes descendants
of an active standard category. The optional store/section pair is checked together.
Public eligibility includes `published` and `sold_out`; the latter is displayed
unavailable even if a stale stock quantity remains positive. Draft, deactivated
and archived listings are excluded. Effective price comes from the existing BE-NPM-06 exclusive active-promotion formula,
using PostgreSQL server time in Asia/Karachi. Price filters, sorting and display use
that same result. The browse analytics extraction now uses the same published,
active-store/participation eligibility and effective price. Product detail and media
remain on `/api/trove/products/{id}` and its guarded image route. The public API
does not grant browser roles access to `app` tables. Offset pagination was chosen
for browser page links and total counts; ordering includes publication time and UUID.
Concurrent publishing can shift pages, so cursor pagination may be justified for
larger catalogues. Search currently uses bounded indexed title ILIKE plus relational
predicate checks; no new index or hosted migration was required for 21 published rows.

Current backend/service map. This describes what exists now (partially implemented) and the intended request boundaries.

## Current runtime shape

```text
Next.js frontend (`apps/web`)
  -> ASP.NET Core minimal API (`apps/api`)        [implemented for limited seller/auth/analytics routes]
  -> Supabase Auth / Postgres                     [configured/modeled; migrations exist, runtime integration partial]
  -> FastAPI analytics (`services/analytics`)      [implemented service; called by API for TROVE analytics]
```

## ASP.NET Core API (`apps/api`)

### Entry point

- `Program.cs` configures JWT auth (Supabase issuer/JWKS or shared secret mode), CORS, rate limiting, DB data source (`ConflumixDatabase`), auth/profile store, and maps endpoint groups.
- Health/root:
  - `GET /` service status
  - `GET /health` liveness
  - `GET /health/db` database connectivity check

### Endpoint groups

| Area | Endpoints (current) | Backing module |
|---|---|---|
| Auth/profile | `GET /api/auth/me` | `AuthEndpoints.cs` + `ProfileStore.cs` |
| Seller onboarding | `GET/POST/PATCH` under `/api/seller/onboarding` (`/`, `/intent`, `/documents`, `/submit`, `/revise`) | `SellerOnboardingEndpoints.cs` |
| TROVE seller shop/sections | `/api/seller/trove/store` (GET/PATCH), `/store/media` (POST), `/api/seller/trove/sections` (GET/POST/PUT order/PATCH/DELETE) | `SellerShopEndpoints.cs` |
| Reuse seller shop | `/api/seller/reuse/store` (GET/PATCH), `/store/media` (POST) | `SellerShopEndpoints.cs` |
| Public store | `GET /api/stores/{storeId}`, `GET /api/stores/{storeId}/sections` | `SellerShopEndpoints.cs` |
| Seller review/admin | `/api/admin/seller-verifications` (list, docs, history, decision) | `SellerReviewEndpoints.cs` |
| Seller TROVE categories | `/api/seller/trove/categories` (GET, PUT config, GET effective/{categoryId}) | `SellerCategoryEndpoints.cs` |
| TROVE analytics proxy/read | `/api/analytics/trove/browse`, `/api/analytics/trove/products/{identifier}`, `/api/seller/trove/dashboard/analytics` | `TroveAnalyticsEndpoints.cs` |
| TROVE public products | `/api/trove/products`, `/api/trove/products/{id}`, `/api/trove/products/{id}/images/{mediaId}`, `/api/stores/{storeId}/products` | `TrovePublicProductEndpoints.cs`; published and active-store/participation filtered. Detail includes ordered media, listing attributes and policies. Private image delivery requires a server-only Supabase secret key. |

### Backend responsibilities (current/planned)

- Current: request validation, Supabase JWT verification, seller onboarding/shop/category/review flows, some analytics endpoints.
- Planned/required for production: full domain authorization/ownership checks, complete marketplace domain APIs, transactional state machines, migrations/runtime schema alignment, auditability, secure file/storage handling.

## Analytics service (`services/analytics`)

### Entry point

- `src/main.py` exposes FastAPI app and routes; loads env/config.
- Modules:
  - `src/trove.py` — TROVE browse/product analytics.
  - `src/seller_dashboard.py` — seller dashboard analytics.

### Role

- Descriptive analytics computation service (Python/Pandas/NumPy stack direction).
- Not a replacement for core backend business rules.
- Frontend should not call analytics directly as authoritative business API.

## Data/Auth layer (`supabase/`)

- SQL migrations in `supabase/migrations/` define evolving schema (identity, seller, TROVE/reuse/forge/haven/shared, analytics views/materialized views, seller onboarding/review/media fixes).
- `supabase/config.jsonc`, `seed.sql`, and README provide local/CLI support.
- `supabase/.temp/` is local CLI state (ignored).
- Source of truth for applied schema should be confirmed against the actual Supabase project/migration history; do not assume every migration is applied.

## End-to-end flows (current)

### 1) Authenticated API call

```text
Browser -> Next.js UI -> apps/web/src/lib/auth-api.ts / seller-api.ts
  -> Authorization: Bearer <Supabase JWT>
  -> apps/api endpoint
  -> JWT validation + handler logic + DB/analytics dependency
  -> JSON response
```

### 2) Seller onboarding/review flow

```text
Seller UI -> /api/seller/onboarding/* (draft/intent/docs/submit/revise)
  -> API validates/authenticates
  -> profile/seller store logic + DB
Admin/reviewer UI -> /api/admin/seller-verifications/*
  -> restricted review endpoints
  -> decision/history/evidence access
```

### 3) TROVE analytics flow

```text
Seller/dashboard or product UI -> /api/analytics/trove/* or /api/seller/trove/dashboard/analytics
  -> apps/api TroveAnalyticsEndpoints
  -> services/analytics (FastAPI trove/seller_dashboard)
  -> computed response returned to frontend
```

## Known gaps / cautions

- No complete backend coverage for all TROVE/RELAY/FORGE/HAVEN workflows.
- No evidence of full production-grade authz policy matrix, object storage integration, or end-to-end DB-backed domain operations.
- Some frontend routes still use browser-local prototype services; they are not represented as backend flows here.
- Treat `docs/TRD.md` proposed schemas/endpoints as draft unless confirmed in code/migrations/runtime.
# BE-NPM-03 — Product creation, editing and quality validation

All `/api/seller/trove/products` operations require a valid Supabase JWT and the
seller rate-limit policy. The API derives the application user, active TROVE seller
profile and store from trusted database relationships and requires completed
category configuration.

| Method | Path | Responsibility |
|---|---|---|
| POST | `/api/seller/trove/products` | Create an owned draft transactionally |
| GET | `/api/seller/trove/products/{id}` | Read only the caller's listing, attributes and media |
| PUT | `/api/seller/trove/products/{id}` | Update with version-based concurrency protection |
| GET | `/api/seller/trove/products/{id}/quality` | Deterministic blocking completeness assessment |
| POST | `/api/seller/trove/products/{id}/media` | Verify an owner-path private Storage object and attach metadata |
| PUT | `/api/seller/trove/products/{id}/media/order` | Persist an exact owner-scoped media order and make its first image primary |
| POST | `/api/seller/trove/products/{id}/publish` | Publish only after backend quality gates pass |

Category, custom-definition and shop-section ownership are checked server-side.
Attribute JSON types and select options are checked against active effective
definitions. Parameterized Npgsql commands and transactions protect related writes.
Product images remain private and are displayed to their owner through short-lived
signed URLs. Media attachment assigns a collision-free temporary order before the
owner-scoped order operation persists the exact seller sequence and cover. Product
detail hydration uses separate parameterized commands for attributes and media so it
remains compatible with the prepared Session Pooler connection. Public catalogue
database integration and buyer checkout remain later work.
# BE-NPM-03 product write flow (verified 2026-12-07)

`JWT -> ProfileStore -> active TROVE seller/participation/store/completed category
configuration -> owner-scoped product transaction -> attribute/media validation ->
draft readback -> server quality assessment -> versioned publication`.

The API owns seller/store resolution, reference validation, typed attribute snapshots,
media attachment/order/front-image invariants and publication state. The browser never
supplies an authoritative seller/store identity. The existing hosted BE-NPM-03 schema
was sufficient; no additional database migration was introduced.

Malformed listing request correction (2026-12-07): the API expects a UUID or null
for `sectionId` and verifies that a selected section belongs to the active TROVE
store. Malformed JSON model binding now returns a client-error status, not HTTP 500.

Corrective integration (2026-12-07): the owner-scoped product collection lists
seller drafts and published products. Only the store-SKU uniqueness violation maps
to HTTP 409; same-client-ID retries return the owned product. Minimal public reads
return published products from active stores/participation. The public image route
checks publication and ownership context before accessing private Storage with a
server-only credential. No database grant or migration changed. Live DB and
authenticated acceptance remain unverified. A separate API instance outside the
workspace sandbox returned `/health/db` with `database:true`; the sandboxed
instance could not reach port 5432. The current quality-page render defect was
frontend-only and required no API, schema, or authorization change.

## BE-NPM-06 promotion flow (2026-12-09)

Seller JWT and active-store resolution protect promotion list, eligible products, read-only preview, create/edit, deactivate and audit history. The API validates store ownership, configured scope, discount amount, date range, deterministic overlap and a preview fingerprint; confirmation revalidates in a locked transaction. Base product price remains in `app.product_listing`; public reads derive today's single effective price. A database trigger guards product changes against invalid enabled promotions. `/api/seller/trove/promotions/analytics` sends bounded, seller-scoped records to Python for descriptive analysis. Hosted migrations `20261208203250` and `20261208203339` are applied. Local API/database health returned 200, anonymous promotion access 401, and authenticated demo activation/price/history/deactivation passed.

Eligible-product reads now include the store-owned shop section ID/name and paginate 100 rows so the seller can select all or individual listings within each section. The existing 100-scope API bound remains in force. This is not buyer eligibility: there is no authoritative purchase/favourite/checkout backend to apply the requested customer-specific 7%/5%/3% offers safely. Public promotions must not impersonate those conditional offers.

## BE-NPM-05 transfer integration (2026-12-08, hosted migration applied)

Seller JWT/profile/store checks protect bulk history, guarded rollback, import
preview/execute and export. Import revalidates rows server-side, keeps missing
draft price/quantity/category as NULL, writes accepted products and audit rows
in one transaction, validates mapped typed attributes against the category,
and scopes SKU duplicates to the seller store. Reusing an
owned operation ID returns the prior result rather than inserting again.
The export query is store-scoped, supports bounded search/status filters and
quotes CSV cells against spreadsheet
formula execution. The Python quality gateway only computes descriptive
statistics and never mutates product data. Opt-in import filling is recomputed
by the API and recorded with the import operation. Hosted migration
`20261208182054` passed schema and privilege postflight. API and database
health, authenticated import/bulk previews, export, import-quality gateway and
seller dashboard analytics passed read-only checks. Import execution and
rollback persistence remain unverified.


## BE-NPM-08 refinement (2026-12-10)
Authenticated buyer checkout rechecks stock, seller exclusion, single-store cart, coverage, shipping policy version and total inside a serializable transaction. COD creates a shipment; Safepay creates one only after verified payment. Seller shipment transitions and notifications are version/ownership guarded. Private address, notification, saved-product, shipping and shipment routes are in `apps/api`; endpoint contracts and limits are in [BE_NPM_08_REFINEMENT.md](database/BE_NPM_08_REFINEMENT.md).

## BE-NPM-09 post-purchase processing (2026-12-11)
`TroveReviewEndpoints` resolves active Supabase identity, verifies the buyer-owned order item, completed order, delivered shipment, allowed payment state and seller exclusion inside a row-locked transaction. One review per order item is enforced by a partial unique index; review and seller notification commit together. Public published-only rating groups and bounded review pages are selected in PostgreSQL. `TroveReturnEndpoints` validates the same purchase relation, controlled reason and quantity; unique request insertion and append-only status events support a single seller-owned approve/reject decision with buyer notification. Buyer and seller reads include ordered event history. Neither request nor approval changes stock or payment. Seller-authorized return analytics extracts bounded store records and calls FastAPI `/v1/trove/return-analysis`; service failure is surfaced as unavailable. Contracts and hosted schema evidence are in [BE-NPM-09 verification](database/BE_NPM_09_VERIFICATION.md).
### 2026-12-11 TROVE operational refinement

Owner-scoped order cancellation locks the order and shipment before the dispatch guard, restores reserved stock once, records actor/reason/history and creates a separate pending refund obligation for paid Sandbox cancellations. Seller archive/restore affects only the active seller list. Return request eligibility uses the configurable seven-day interval from confirmed `shipment.delivered_at`; seller decision, buyer manual courier reference, seller physical receipt/disposition, offline COD refund evidence and completion remain distinct transitions. Public product/store ratings use published verified-purchase reviews and indexed aggregate lookups. See [operational verification](database/TROVE_OPERATIONAL_REFINEMENT.md).
## 2026-12-11 RELAY optional category fields

The existing private seller attribute selection table stores each RELAY store's retained standard category fields. The effective RELAY category endpoint filters standard definitions by those saved selections, while preserving TROVE's inherited parent-field behavior. Category configuration saves still validate taxonomy IDs and serialize versions. Common listing and lifecycle fields are independent of this template. Authenticated end-to-end acceptance remains pending.

## 2026-12-11 RELAY Seller Center presentation

The shared frontend workspace consumes the existing account-scoped store API for sidebar identity and dashboard shop status. The RELAY dashboard reads the current profile for seller name and eligibility. Listing and offer summaries remain explicitly browser-local. This layout change adds no endpoint, migration or backend authorization. Later RELAY groups should replace local summaries through approved service boundaries before activating transaction navigation.

### BE-RUS-02 authoring boundary (2026-12-11)

The earlier browser-local listing status above is superseded for RELAY seller listing authoring. Authenticated `/api/seller/reuse/listings` routes enforce seller eligibility, RELAY participation/store/configuration, ownership, typed category attributes, draft versus publish validation, version checks and transactional media ordering. `/api/reuse/listings/{id}` and its image proxy read active listings only. Two hosted migrations extend the existing private RELAY tables; browser roles have no direct grant. The API does not implement RELAY offers, reservations, transactions, browse/search or analytics in this group. Details and verification limits are in [BE-RUS-02 verification](database/BE_RUS_02_VERIFICATION.md).
# RELAY listing payment declarations (2026-12-11)

`app.reuse_listing.payment_methods` stores only `cod` and `safepay` seller declarations. The private listing API validates the submitted set, returns it to the owner, and requires a selection before publishing. No RELAY order, COD settlement, or Safepay transaction is created by this field.

## FORGE shared notification producer alignment - 13 December 2026

Existing proposal/assignment/execution writers now set mode forge and stable `forge:<type>:<entity>:<source UUID>` keys using shared `NotificationEndpoints.Add`, preserving transaction/ref checks. Batch competitor rejection stays set-based with the same partial-index conflict guard. Sixteen actual-role production-helper assertions roll back all fixtures; anonymous list/count/filter/read/read-all return 401. Existing 15 FORGE rows and complete read-state/content fingerprint unchanged. Shared null-mode fallback omits six submission and two completion records; no approval was given to fix it. Undefined price-proposal notification types and HAVEN backend producers remain pending shared/domain decisions; no unsupported event was emitted. Full matrix: `database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`.

## Approved FORGE price-event source and fallback - 13 December 2026

Historical shared reader CASE expressions now include task_submission/task_completion with null mode while retaining explicit mode. Source SQL verifies all 15 genuine legacy rows and 42 cross-marketplace mode combinations, read only. New NotifyPrice reads saved amount/currency/participants and confirmation state in the business transaction; confirmed notices require the exact assignment reference. The existing shared writer uses forge mode and confirmation-UUID/type keys. Proposed -> solver; confirmed/declined -> publisher. Missing approved reference codes cause rollback/503 rather than FK bypass or silent delivery claims. The three-row reference migration is prepared but explicitly NOT APPROVED FOR APPLY; MCP OAuth refresh is unavailable. The running 5000 API is not replaced with this dependent build; updated API startup/health/auth gates tested on temporary 5001 only. Source readiness and actual runtime deployment must be distinguished.

### FORGE hosted activation � 15 December 2026 (supersedes deployment blockers)
Approved three-code migration deployed via MCP as 20261215171445_forge_price_notification_types; local SQL renamed to match hosted version, no remote-history rewrite. All codes/defaults verified. Historical 15 notifications remain unread and full-row fingerprint afc93d105616b109b1dc0f80dcba1a54 unchanged after deployment/rollback tests. Price persistence 12, producer 16, payload 25 and classification 42 checks pass; seven frontend suites and 86 Python tests pass. Updated web/API/analytics running on 3000/5000/8000 for manual acceptance; health/database health 200. Anonymous notification routes 401; public marketplace pages 200. Browser sandboxPolicy connection failure and unavailable dedicated FORGE sessions leave signed-in cross-account/read-state/visual acceptance manual. TROVE public script is partial due Windows PowerShell unsupported SkipHttpErrorCheck; discovery/categories and negative-price probes passed separately. No academic completion inferred from manual gaps; analytical source/computation unchanged. Full evidence, current migration path, service PIDs and exact acceptance URLs: [FORGE integration report](database/FORGE_NOTIFICATION_INTEGRATION_20261213.md), latest approved hosted activation section (resolve from repository root).


## FORGE category search correction ? 16 December 2026

API-backed search/select now uses existing parent/group metadata, normalized name/group matching and explicit loading/empty/error/retry states. Persisted edit slugs and specialized fields are preserved; Solver search shares the matcher. All 50 active reference records and 40 authored field mappings verified, frontend category/Studio/notification regressions and typecheck/lint pass, and real draft/publish/edit helpers pass rollback-only persistence/owner checks. Existing category UUIDs/skill declarations and DS-04 inputs remain unchanged; no new metric, schema, API contract or migration. Browser/native-popup acceptance remains manual due sandboxPolicy initialization failure. Existing web/API reused on 3000/5000 (healthy); analytics 8000 not running or required. [Implementation, tests, affected files and manual checks](testing/FORGE_CATEGORY_SEARCH_20261216.md).


### FORGE dependent category selectors ? 16 December 2026

Supersedes the single grouped picker: Category uses six existing parent groups; Task category is disabled until selection and then shows only its children. Search/clear and native scrolling/keyboard behavior retained. Parent changes clear incompatible selection after the existing attribute-protection confirmation; edits restore parent from saved leaf. Solver uses grouped multi-checkboxes and preserves legacy saved selections. Verified inventory: 50 active records = 6 groups + 40 original task categories + 4 standalone legacy records; no taxonomy/database write. Typecheck, targeted lint, expanded category regression and seven FORGE suites pass. Native popup/signed-in visual acceptance remains manual; current web/API healthy on 3000/5000; analytics 8000 stopped. Existing DS-04 UUID declarations/analytics contracts preserved. [Exact inventory, changes, evidence and acceptance](testing/FORGE_CATEGORY_HIERARCHY_20261216.md).


### Publisher-only custom required skills ? 16 December 2026

Task authoring/editing accepts free-text skills with optional verified-label suggestions, Add/Enter, chips, normalized dedupe and neutral pristine validation. Solver UI/client and complete role rows are unchanged. Approved hosted migrations 20261216070011 (private task_custom_skill + unified invoker view) and 20261216070344 (narrow inherited view writes) are aligned locally. Existing UUID/custom declarations feed read-only normalized coverage and DS-04 extraction without taxonomy/profile writes; Python response/formulas unchanged. Frontend/real-helper persistence/coverage/notification checks and 86 Python tests pass; signed-in browser acceptance remains manual. [Changes, fingerprints, security, exact tests and acceptance](testing/FORGE_PUBLISHER_SKILLS_20261216.md).


### FORGE skill review and approval deviation ? 16 December 2026

Both applied skill migrations remain unchanged. The additional view-write restriction lacked separate lead approval; current lead disposition is to keep it, with the deviation documented for Zeeshan. Solver role/reference hashes and all 50 category inventory records match baseline. Primary custom persistence/coverage and SQL-to-Python demand checks plus cumulative FORGE/86 Python tests pass. Legacy analytics.v_forge_skill_demand has no discovered runtime code or hosted view/function consumers, excludes custom requirements and includes drafts; no correction migration prepared. Active primary demand includes custom keys, but secondary heatmap/discovery group raw case-sensitive labels, so cross-surface normalization remains PARTIAL. Shared /insights is also browser-local. Exact evidence, prose-only proposals and manual acceptance: [review report](testing/FORGE_SKILLS_REVIEW_20261216.md). No Solver production changes, migration or Git write in this review.


### FORGE analytical skill normalization ? 16 December 2026

Resolved the previously documented secondary case-split gap: primary demand, heatmaps/multivariate skill rows and discovery summaries now share canonical per-task skill identities, with original representative display labels retained. Discovery forwards existing skillDeclarations internally; no response/schema/taxonomy change. Targeted Python 55 and complete Python 91 tests pass; cumulative frontend suites/typecheck and API build pass. Stored records/Solver UI and legacy analytics.v_forge_skill_demand remain unchanged; that unused view is still predefined-only and lacks its documented publication predicate. No migrations or Git writes. [Current verification and remaining manual acceptance](testing/FORGE_SKILLS_REVIEW_20261216.md), final normalization-correction section.
