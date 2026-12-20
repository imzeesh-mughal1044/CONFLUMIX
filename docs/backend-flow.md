# CONFLUMIX Backend Flow

## BE-DON-01 organization boundary (2026-12-18)

Applied migration `20261218054915` supports owner-scoped `/api/haven/organization/me`, versioned atomic creation/editing and private document handlers. Active identity/member/restriction checks remain separate from completion and authenticity. DON-12 reads five natural-grain datasets and forwards to internal Python. Thirty-two live API checks, eight actual runtime-login RLS/constraint checks and eleven rolled-back populated SQL→FastAPI numerical assertions passed. Existing payment/verification infrastructure is unchanged. [Evidence](database/BE_DON_01_VERIFICATION.md).

## Shared notification seen/read API (2026-12-17)

Bearer-authenticated recipient-scoped GET list/counts and POST seen/read/read-all reuse `app.notification`. Seen acknowledgement requires 1–50 explicit IDs. Global read-all takes no body and atomically updates all existing unread records for the authenticated recipient across filters/pages, excluding arrivals after its statement snapshot/cutoff. Hosted migration `20261216184408` adds seen_at, historical-read backfill, read-implies-seen constraint and unseen index. No new grant or marketplace producer rewrite. [Verification](database/SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md).

## RELAY direct checkout boundary (2026-12-14)

`ReuseCheckoutEndpoints` accepts either a buyer-owned reservation or an active professional listing. A listing quote is read only. Direct confirmation rechecks buyer, stock, shipping, payment and total in a serializable transaction, then creates and consumes the required internal reservation atomically with the order. The order list now includes shipment status and full-dataset total for seller sections. No schema, new payment engine or browser database grant was added. See [verification](database/BE_RUS_07_VERIFICATION.md).

## RELAY order progression and tracking (2026-12-13)

`ReuseShipmentEndpoints` continues to enforce seller-owned, version-matched, payment-eligible status transitions and ordered shipment events. Its read now takes the original estimate from `app.shipment` when Safepay verification created the shipment after checkout; the older order snapshot remains a fallback. Buyer and seller tracking reads retain participant scope, with destination/contact fields omitted from buyer responses. A milestone notification links to buyer tracking. No migration, privilege grant or analytical computation changed. [Verification](database/BE_RUS_07_VERIFICATION.md).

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

## BE-RUS-05 personal selling and offers (2026-12-12)

Authenticated `/api/account/reuse/listings` reuses the existing RELAY authoring service with direct `owner_user_id` ownership; professional `/api/seller/reuse/listings` still requires active seller participation, store and category setup. The same public discovery and private media proxy include eligible personal listings. `/api/reuse/offers` resolves buyer and owner server-side, stores ordered negotiation events, and enforces turn, version and listing row-lock checks. Acceptance atomically creates one 24-hour reservation; `ReuseReservationExpiryService` releases it and records expiry. Notification writes share the transaction. The seller analytics gateway sends only owner-scoped offer rows to Python. See [BE-RUS-05 verification](database/BE_RUS_05_VERIFICATION.md).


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

# Professional RELAY transaction integration (2026-12-13)

Current professional checkout requires the existing `app.store_shipping_policy`, seller delivery and COD or configured Safepay at publication and before new direct/accepted-offer commitments. The shared shipping calculator determines the charge/estimate and checkout repeats eligibility under the held reservation. Owner-only `PATCH /api/seller/reuse/listings/{id}/commercial-settings` repairs delivery/payment options for older active or reserved listings with an expected version; it preserves reservation and accepted-price rows. Management reports the missing-option count and shipping-policy state. Historical local collection records remain readable, but no new professional cash-at-handover checkout is accepted.

The preceding 2026-12-11 statement describes the listing declaration stage and is superseded for professional RELAY purchases. API-owned cart and reservation endpoints create one 24-hour hold, with one buyer renewal. Checkout validates the buyer, item, current hold, seller shipping policy, address, payment choice and stock under database locks, then snapshots the order and writes a mode-scoped payment record. TROVE cart and checkout remain isolated. Seller shipment events, buyer tracking, local inspection/handover, cancellation, seven-day normal return eligibility, separate refund resolution and completed-buyer reviews use participant authorization and conditional state changes. `Reuse:ProfessionalReturnWindowDays` in `appsettings.json` is the central non-secret rule; defect/description claims remain reviewable afterward. Python receives only bounded seller-scoped completed-order observations through the API. See [BE-RUS-06](database/BE_RUS_06_VERIFICATION.md) and [BE-RUS-07](database/BE_RUS_07_VERIFICATION.md).

Professional dashboard reads include full-scope SQL order/payment status aggregates, a professional-only offer status count and active professional reservation count. Recent listing preview uses one bounded management response instead of per-item attribute/media requests. Failed operational reads are represented as unavailable on the frontend; a 429 rate limit is not treated as zero activity.
### BE-RUS-08 RELAY benchmark flow (2026-12-14)

The anonymous rate-limited `GET /api/reuse/listings/{id}/benchmark` validates source/scope/condition/location/days, reads at most 1,000 category/brand-filtered eligible asking or completed merchandise observations from private PostgreSQL tables, excludes the current item and known illustrative demo titles, then calls private FastAPI `POST /v1/reuse/price-benchmark`. Python returns finite descriptive aggregates and a minimum-evidence state. Completed orders require completed status and recorded settlement; refunded records are excluded. No raw buyer/order/payment identifiers or transaction rows are returned. Existing category/status indexes are reused; no migration or role change. See [verification](database/BE_RUS_08_VERIFICATION.md).
# BE-RUS-09 (2026-12-14)

The authorized seller analytics GET resolves seller ownership from the token, uses bounded private PostgreSQL reads and forwards only scoped observations to the existing FastAPI seller analysis endpoint. The extended Python response distinguishes completed settled merchandise, delivery, recorded refunds, current inventory age and unique negotiation cohorts. No migration was applied. [Definitions and evidence](database/BE_RUS_09_VERIFICATION.md).

2026-12-15 follow-up: validated category, condition, current-status and product filters select from seller-owned listings; the Python service applies that selection to negotiation and completed transaction records. The API passes a public-media-proxy path for eligible covers, never a Storage object path. Python computes completed-sale duration, negotiated ask differences, condition quartiles and equal-length prior-period merchandise totals. No new database grant or migration was needed. [Evidence](database/BE_RUS_09_VERIFICATION.md).

## BE-RUS-09 prospective engagement (2026-12-15)

2026-12-16: Hosted migration `20261215200051_be_rus_09_engagement` applied. Authenticated view, cart-add and eligible quote producers persisted one deduplicated event per type; seller aggregate/cohort reads and cross-seller isolation passed. Bounded test events and cart line were removed. See [verification](database/BE_RUS_09_VERIFICATION.md).
The API owns private RELAY event writes and seller-scoped bounded reads. Cart additions share the cart transaction; eligible quote reads produce deduplicated checkout-start events. Python aggregates event trends, category/product counts, Pakistan-local heatmap and privacy-safe conversion cohorts. Confirmed item transitions linked to seller listings are read without creating transitions. Hosted migration and persistence acceptance remain pending Supabase MCP availability. See [verification](database/BE_RUS_09_VERIFICATION.md).
## BE-RUS-10 individual selling (2026-12-16)

The account listing API resolves an active user from the JWT and uses `owner_user_id`; professional listing writes retain seller profile, participation, store and category authorization. Community publication validates platform category/required attributes, location, cover photo and consented contact. Public detail discloses only selected contact fields from the private table for active community listings. The private `product-media` bucket now accepts owner-scoped MP4 alongside images; the API verifies MIME/signature and proxies eligible media. Existing saved-item uniqueness and private moderation records are reused. Professional cart/reservation/offer endpoints reject community IDs. Owner-reported Sold does not create a transaction. BE-RUS-08 benchmark reads community asking prices with pathway labels and verified professional completed sale prices separately. Hosted migration versions, test results and limits: [BE-RUS-10](database/BE_RUS_10_VERIFICATION.md).

### FORGE shared payment boundary (2026-12-17)

Authenticated `GET /api/tasks/{taskId}/payment` and bodyless `POST .../checkout|verify` resolve the publisher/solver and persisted completed assignment. Row locks and a unique unresolved-attempt index prevent duplicate setup; exact PKR minor units come from final agreed compensation. Shared setup/hosted checkout/reporter and the single signed receiver feed domain reconciliation, not browser callbacks. Completion/verified/terminal-unpaid notices are transactionally deduplicated. Participant-only `GET /api/tasks/analytics/payments?role=publisher|solver` extracts bounded private records to Python `/forge/payment-summary`. [Contract, migration and evidence](database/FORGE_SHARED_PAYMENT_VERIFICATION.md).



## BE-DON-02 resource needs (2026-12-18)

Lead-approved Group 2 implements DON-06/DON-07/DON-12 need publication/management under completion-based eligibility, with authenticity separate. Applied migrations `20261218080814` and `20261218082939` retain Group 1 and existing need IDs, add history/private attachments, runtime RLS/current public eligibility and quantity/lifecycle conservation. See [Group 2 contract and evidence](database/BE_DON_02_VERIFICATION.md).
JWT-derived active owner and completed organization gate every private route. Public GET uses server-scoped RLS and whitelisted responses; no private documents/contacts. Unique request IDs, serialized ownership/version checks and history triggers protect writes. Distinct linked completed handovers and state timestamps feed internal `/v1/haven/need-progress`; analytics failure returns 503. Matching, contribution and fulfillment producers remain later groups.


## 2026-12-18 — HAVEN BE-DON-06

Need writes validate independent marketplace category ancestry, actual inherited/public custom definitions, operators, conditions and optional PKR estimates/caps. Nullable legacy contracts remain. An isolated HAVEN worker performs bounded SQL candidate filtering, C# mandatory checks/text/weighted ranking, atomic opportunity upserts/stale deactivation and existing shared notice insertion. A PostgreSQL advisory transaction lock serializes evaluations; recipient/dedupe uniqueness and content fingerprints suppress retries/unchanged declines. Minute reevaluation plus explicit refresh handles publication, edits, listing changes and closure. Freshness older than two minutes returns 503.

Authorized matching source snapshots flow to internal FastAPI `/v1/haven/matching-analysis`; Python never changes operational decisions. Native `donation_match` reuses actual resource identity; commercial inventory uses private `haven_listing_opportunity`, not fabricated donated resources. No contribution/payment/inventory mutation. [Exact endpoint/scoring/security contract](database/BE_DON_06_VERIFICATION.md).


2026-12-18 DON-06 usability follow-up: contained category search, category-only RELAY and accessible save-error feedback. Frontend-only; existing API authorization, schema/migrations and analytical definitions are unchanged. Controlled browser acceptance and scope are recorded in the latest `workflow.md` entry.


2026-12-18 DON-07 presentation follow-up: scoped need-detail layout and responsive/readability changes; existing ownership, lifecycle, schema and analytics contracts retained. Verification and live-record access limitation are in the latest `workflow.md` entry.


## 2026-12-18 — HAVEN Studio UI integration

No backend endpoint, schema, grant, migration, verification policy, payment or analytical contract changed. Shared-shell HAVEN navigation reads existing GET `/api/haven/organization/me`; the server `eligible` decision drives entry, separate from completeness/authenticity. Overview reads existing authorized need/matching lists. Analytics reuses existing organization/need charts; History filters existing retained need records. Server ownership, active membership/account/organization restrictions continue independently of UI. Two approved accounts passed repeated profile reads and current ineligible-route rejection. [Scope, exact shared changes and verification](testing/HAVEN_STUDIO_UI_20261218.md).


## 2026-12-18 HAVEN resource persistence — BE-DON-03/04/05
Authenticated active identity → HAVEN donor API → transaction-local owner context → taxonomy/locality/typed safety validation → resource lock/version comparison → constrained resource write + immutable event. Eight private photos maximum use the server-only Storage factory and eligibility-checked media proxy. Bulk changes and draft imports revalidate on confirmation, save atomically, and append existing shared operation records within the same transaction; no shared schema change. Public resource SQL/RLS independently exclude drafts, withdrawals, suspension and unavailable quantities. API-authorized public cohorts → `/v1/haven/resource-analysis` → Pandas/NumPy → React charts, with explicit zero/insufficient/failure states. Native matching accepts only genuine explicitly selected category/attribute evidence and never claims/reserves stock. Payments, marketplace inventory and authentication/notification infrastructure remain unchanged. [Exact endpoints and migration history](database/BE_DON_03_04_05_VERIFICATION.md).


### 2026-12-19 — HAVEN merge integration
All existing endpoint families remain registered once (53 unique mapper calls). Private organization Storage helpers retain internal reuse for need/resource media; resource and need discovery/analytics retain their richer current contracts. No SQL migration/payment infrastructure changes. [Resolution and verification](testing/HAVEN_MERGE_RESOLUTION_20261218.md).

## 2026-12-19 — HAVEN Task 2 historical progress snapshot (superseded below)
Physical contribution preview/confirmation, participant claims, versioned decisions and authorized Python claim analytics are mapped under /api/haven/contributions. Required new schema is not applied; endpoints fail unavailable on the current baseline. The pending allocation trigger draft locks source and need, reserves exact quantity and releases once. Owner-role transactional rollback checks passed; restricted-role and concurrency acceptance, financial payment subjects and sponsored checkout remain pending. See [evidence](database/BE_DON_07_08_VERIFICATION.md).
## Shared account experience (2026-12-18)

Validated Supabase bearer -> active immutable account -> existing profile/settings/address or account-scoped domain projections -> paginated private JSON. Profile/settings updates lock and compare opaque row-version tokens; profile changes never write seller/organization/permission tables. Public identity/photos enforce active-account and public-profile settings server-side. History consolidates retained events by namespaced source ID, uses parameterized server filters, stable date/ID order and the existing HAVEN actor context. Financial queries join the unique payment subject once, aggregate eligible refunds at order grain and separate agreements/Sandbox/offline records. Python receives account-scoped monthly/distribution aggregates through the existing internal gateway. Address archival is gated on an unapplied additive column; no new grants or hosted writes. [Full definitions and actual evidence](database/SHARED_ACCOUNT_VERIFICATION.md).

## Shared account layout correction (2026-12-19)

Presentation-only correction: no endpoint, authorization, business lifecycle, database or analytics contract changed. The pending address archive migration remains unapplied. See [verification and limitations](testing/SHARED_ACCOUNT_LAYOUT_20261219.md).

## Account analytics recovery (2026-12-19)

Existing authenticated API ? loopback Python account-analysis route restored by starting the missing local analytics service. No endpoint, extraction, database, authorization or numerical contract changed. [Evidence and limitations](testing/ACCOUNT_ANALYTICS_RECOVERY_20261219.md).


## 2026-12-19 — HAVEN Task 2 implementation checkpoint
## Exchange Activity presentation (2026-12-19)

Task 2 supersedes the progress note: /api/haven/contributions is live after two additive migrations. Participant RLS and server ownership/state checks govern preview/confirmation/history/review. Stock and outstanding need are locked atomically. Private policy calculates percentages. HAVEN financial subjects use existing Safepay attempts/receiver/worker; sponsored checkout reuses TROVE/RELAY quote/order/shipping/reservations. Receipt and disbursement are not inferred.

[Detailed verification](database/BE_DON_07_08_VERIFICATION.md).
Exchange Activity presentation still uses its existing browser-local service; this change does not replace it with persisted account history or add an API/DB contract. No backend or migration change. [Evidence and limitations](testing/EXCHANGE_ACTIVITY_LAYOUT_20261219.md).


## 2026-12-19 — BE-DON-07/08 contributor workspace correction
## HAVEN matching presentation (2026-12-19)

Seller/contributor actions no longer use Organization Studio. Existing shared identity, HAVEN business records, policies, matching/allocation and shared Safepay contracts are reused. Marketplace routes and scoped API/notification contracts are documented in [the acceptance correction](database/BE_DON_07_08_VERIFICATION.md#contributor-workspace-acceptance-correction--2026-12-19).
Matching presentation follow-up makes no API, database, Python, ranking, eligibility, notification, allocation or fulfillment change. Existing authorized matching and analytical contracts remain authoritative. [Evidence and limitations](testing/HAVEN_MATCHING_LAYOUT_20261219.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## HAVEN-wide layout stabilization (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
HAVEN-wide layout stabilization changes no HTTP/API contract, authorized extraction, schema, backend lifecycle or Python calculation. Existing prototype boundaries for resources/claims/bulk/import/export/handover remain visible; CSS does not establish persistence or fulfillment. [Route coverage and evidence](testing/HAVEN_LAYOUT_AUDIT_20261219.md).


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## Shared-account follow-up and HAVEN deferral (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).
No API or DB change in this shared follow-up. Fresh hosted read-only SQL/financial/privilege checks passed using existing test artifacts; anonymous/private-route checks passed. Real authenticated mutation/isolation acceptance remains unavailable. HAVEN sidebar work is separately deferred to Zeeshan. [Final handover](testing/SHARED_ACCOUNT_HANDOVER_20261219.md).


## Shared review relationship correction (2026-12-19)

GET /api/account/reviews now uses AccountReviewReadModels over unchanged eligibility projections, adding assignment-derived roles and authorized display names/title snapshots. No mutation, schema, summary or Python source change. Fresh build and 70 read-only backend checks passed. [Evidence and limitations](testing/SHARED_REVIEW_SEMANTICS_20261219.md).


## Approved HAVEN / shared-account integration (2026-12-19)

Combined shared account and current HAVEN startup registrations; existing HAVEN contribution mapper and claim-analysis HTTP contract are now wired. No handler/business-policy/schema change. API build,70 read-only backend checks and live private-route denials passed. [Current evidence and manual checklist](testing/SHARED_HAVEN_INTEGRATION_20261219.md).


## Logo/card image recovery (2026-12-19)

HAVEN media requests now permit the existing private haven-resource-media bucket through the restrictive server storage helper. Existing endpoint/ownership checks retained; no storage/schema changes.75 backend checks passed. [Evidence](testing/IMAGE_RECOVERY_20261219.md).


## HAVEN analytics/layout recovery (2026-12-19)

No API/SQL/Python computation change in this correction. Analytics8000 was stopped and restored; an actual authorized read-only need snapshot again produces1 active need. Read transport deadlines do not change backend authorization or retry mutations. [Evidence and manual acceptance](testing/HAVEN_ANALYTICS_LAYOUT_RECOVERY_20261219.md).


## Complete integration verification (2026-12-19)

Shared activity need_published filter now translates to persisted HAVEN publication kinds/status without rewriting history or weakening owner/date constraints.76 read-only shared checks pass. See [complete regression report](testing/COMPLETE_INTEGRATION_REGRESSION_20261219.md).


## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## 2026-12-19 — FORGE–HAVEN Task 3

Authenticated /api/haven/forge/{publisher|solver}/activity and /analytics reuse the restricted database and Python gateway. Fixed /contributions aliases enforce role/body/query scope and monetary-only input. Existing approved basis checks, decimal quote/digest, actor-key serialization, shared HAVEN payment engine and notification dedupe are reused. Recipient FORGE financial projections exclude task/workroom/assignment/compensation details. No shared provider or migration change. [Implementation, verification and manual acceptance](database/FORGE_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](../docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](../docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).


## 2026-12-20 - HAVEN need UI refinement

The need UI reuses existing direct-publication save and owner-authorized private-document endpoints. No backend, migration or payment contract changed; selecting documents sends no write. [Verification and coverage limits](testing/HAVEN_NEED_UI_REFINEMENT_20261220.md).


## 2026-12-20 - TROVE matched HAVEN needs UI

TROVE contributor UI now settles existing opportunity/claims/financial/options reads independently. API routes, financial policies, consent/fingerprint checks and transaction engines are unchanged. [Verification and limits](testing/TROVE_HAVEN_MATCHED_UI_20261220.md).


## 2026-12-20 - Community RELAY HAVEN acceptance

The authorized HAVEN matching read projection adds sellingMode from existing RELAY ownership, allowing community-only listing actions. Matching rules, authorization, write endpoints and payment infrastructure are unchanged. One owner-authorized persistent community demonstration laptop was published; no claim/allocation/payment was submitted. [Evidence and coverage limits](testing/HAVEN_COMMUNITY_DEMO_ACCEPTANCE_20261220.md).


## 2026-12-20 - Contributor-safe HAVEN matching navigation

Community My Listings now provides View Matched HAVEN Needs for active/available personal listings. Public need details preserve an allowlisted contributor workspace/listing/opportunity and return to community, professional RELAY, TROVE or donor matching; organization management remains protected. API ownership/mode guards, notifications, matching scores, analytical formulas, records and payments are unchanged. [Root cause, changed files and verification](testing/HAVEN_COMMUNITY_MATCHING_NAVIGATION_20261220.md).


## 2026-12-20 — HAVEN premium presentation refinement

HAVEN premium presentation refinement is frontend-only. It reuses public TROVE/RELAY detail and HAVEN need/options reads; no endpoint, matching algorithm, write procedure, authorization or migration changed. See `testing/HAVEN_PREMIUM_UI_UX_REFINEMENT.md` for read-only regression coverage.

## 2026-12-20 — final HAVEN acceptance evidence

No backend business or payment contract changed. Restricted runtime rollback suites, actual participant API/browser allocation/receipt/replay and real SQL-to-Python analytics passed. Exact temporary domain records and organization were removed with guarded ID-specific cleanup; six demo needs and the community listing retained pre-test fingerprints. Local API session-pool exhaustion was recovered through a process-only transaction-pool override, not a hosted/configuration migration. See [final evidence](testing/HAVEN_AUTONOMOUS_FINAL_ACCEPTANCE.md); genuine provider/webhook and deployment connection acceptance remain separate.

### 2026-12-20 — requested HAVEN acceptance continuation

Continuation: the frontend Organization Contributions gate was restored without altering backend participant/ownership predicates. Quote, consent, order, payment and receipt contracts are unchanged. Additional browser quote/delivery states are controlled responses only; no new persistent fixture was created.


### 2026-12-20 — Organization Studio analytical and interface correction

Actual scoped contribution reads and PostgreSQL-to-API-to-Python claim analytics return genuine empty responses after local service recovery. Python still receives API-scoped records; no backend/DB/payment contract changed. [Evidence and screenshots](testing/ORG_STUDIO_ANALYTICS_UI_CORRECTION_20261220.md).


### 2026-12-20 — Database connectivity stabilization

One shared Npgsql data source remains on the approved session endpoint5432; developer startup now bounds it to four connections and expires idle clients. Python receives API-scoped records and opens no DB pool. Provider logs confirmed session limit15, and the ineffective previous6543 override is superseded. [Evidence and shared-owner handover](testing/DATABASE_CONNECTIVITY_STABILIZATION_20261220.md).

### 2026-12-20 — Sponsorship participation button correction

TROVE/professional RELAY participation now sets the existing transaction-local matching context before SELECT FOR UPDATE; seller/mode/fingerprint/version and eligibility predicates remain. No schema, permission, payment or analytical contract changes. See [targeted evidence](testing/HAVEN_SPONSORSHIP_PARTICIPATION_FIX_20261220.md).


### 2026-12-21 - Shared address / HAVEN delivery consent correction

Existing owner-scoped /me/addresses CRUD/default/version/archive contracts are retained. HAVEN sponsorship approval excludes archived owned addresses when the existing archive column is available; organization authorization, request state/version checks and historical address snapshots remain intact. No schema or payment changes. See [targeted verification](testing/SHARED_ADDRESS_HAVEN_FIX_20261221.md).


### 2026-12-21 - HAVEN financial payment correction

HAVEN financial verify returns tracker_unavailable (409) when no provider tracker exists, rather than reporting a successful no-op. Tracker saving uses a bounded independent cancellation scope; known matching pending observations can recover the same tracker. Checkout preparation locks the contribution, and unpaid cancellation requires no payment row. Shared payment/webhook engines unchanged. [Evidence](testing/HAVEN_FINANCIAL_PAYMENT_FINAL_CORRECTION.md).


### 2026-12-21 - Confirmed Safepay metadata initialization fix

Real lead-approved diagnostic isolated HTTP 500 `unsupported meta key contribution_id`. SafepaySandboxClient now sends only source=hosted and order_id=<subject UUID> for all modes, preserving domain identity and tracker-based dispatch. One explicitly approved corrected request returned real setup 201, checkout authentication 200 and reporter TRACKER_STARTED for PKR 100; no card entry/payment. All three original contributions remain unchanged/unresolved, and Phase B remains confirmed. [Root cause, evidence and recovery boundary](testing/HAVEN_FINANCIAL_PROVIDER_METADATA_FIX_20261221.md).
