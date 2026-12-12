# CONFLUMIX Backend Flow

## 2026-12-12 FORGE role, agreement and direct-feedback extension

Authenticated `/api/tasks/profiles/me`, `/{role}`, `/photo`, `/{accountId}/photo`, `/solver/{proposalId}` and `/studio/{role}` use permanent account IDs and the restricted runtime connection. Shared email is read-only; professional responses omit contact fields. Complete publisher/solver role data is enforced at new publication/submission boundaries. Existing assignments remain valid.

Task -> proposal -> confirmation locks serialize selection. Negotiated/changed/legacy offers remain `pending_confirmation` until relevant solver accepts the current confirmation UUID. Assignment creation, immutable price snapshots, competitor rejection, activity and notifications commit together. Decline withdraws only that proposal. New tasks use fixed decimal PKR prices; historical values stay legacy. Completion and mandatory publisher rating are atomic; optional solver text-only feedback is FORGE-specific. Valid reviews are directly published, with one guarded historical publication audit. No new moderation or notification retrieval endpoint.

Hosted tests: 20 rolled-back selection/constraint checks; 30 profile SQL scopes; real SQL/FastAPI consistency; 6 feedback scopes/12 account tabs. See [full report](database/FORGE_APPROVED_ENHANCEMENT_20261212.md).

Latest secure configuration checkpoint (2026-12-11): user configured the existing
server key through hidden-input/stdin User Secrets setup; effective .NET presence
is True. Live production-helper Storage GET checks passed for four existing
assignment-linked private objects, preserving filename/MIME/size/signature. No
secret value or file content emitted; DB READ ONLY, no policies/grants/data changes.
Requested unified service restart succeeded on retry after a dependency warning;
actual API5000 health/db and all33 HTTP regressions passed. Both-account/browser
acceptance remains pending, not inferred from this server delivery result.

Received-feedback acceptance follow-up (2026-12-11): shared app.review keeps
pending/published/hidden/removed semantics. Workroom reads return own records and
published received records, author display name/time and a separate pending
received count with no unpublished rating/comment. TaskFeedbackSql constrains both
author/subject to the actual assignment participant pair. Authenticated GET
/api/tasks/feedback?tab=received|submitted|pending&page=1 reuses the existing
execution registration and restricted runtime connection, profiles/suspension
checks and FORGE limiter. Repeatable-read counts/list are consistent; SQL scopes
completed task/assignment/accepted proposal relationships, immutable actor and
20-row pages. Pending tab means eligible tasks awaiting the actor's feedback,
not fabricated moderation requests. No auto-publication or moderation override.

Private attachment correction (2026-12-11): DownloadAttachment formerly applied
SellerDocumentVerifier's extension-bearing image path regex to extensionless
FORGE UUID/UUID paths. All five actual objects failed that check before Storage.
ForgePrivateStorage now validates the actual upload format. After the unchanged
JWT/profile/task-assignment participant gate and private asset lookup, uploader
reads use their validated JWT and existing owner SELECT policy; other participant
reads use server-only Supabase:SecretKey. Missing server configuration and upstream
authorization/transport failures return meaningful 503, absent objects return
404. Modern sb_secret keys are apikey-only; legacy service-role JWT compatibility
is retained. File bytes are bounded to 5 MiB and returned with metadata filename,
MIME, private/no-store and nosniff. Never substitute owner database credentials.
Progress/collaboration retains the locked/versioned note transaction and existing
activity author/time projection; SRS 8.11 does not mandate a separate chat system.

Manual acceptance fix (2026-12-11): raw-string SQL concatenation produced ANDp
and WHEREt in protected analytics queries, reproducing PostgreSQL 42601. Complete
interpolated literals now preserve predicate boundaries while every user value
remains parameterized. Solver/owner gates are unchanged. --analytics integration
checks run actual production SQL builders through the restricted connection in a
READ ONLY transaction, including foreign scopes and real FastAPI calculation.
The existing participant-gated progress_note transaction is retained; no migration,
shared authentication or notification change was required.

Hosted checkpoint (2026-12-11): authorized MCP preflight/apply/postflight succeeded
for 20261211084837 proposal types and 20261211084847 execution links. Runtime
credentials/grants are unchanged; the draft redundant grant was removed. Existing
domain counts and participant references remain intact. The actual restricted
connection passed ten rollback-only integrity checks and stored notice reference/
recipient/duplicate checks. Temporary API health/db and public/anonymous smoke
passed. Authenticated write/file retrieval/shared UI acceptance remain pending.

2026-12-11 follow-up: execution feedback validation now matches the verified
shared app.review 2000-character constraint. Expanded preflight checks existing
account/profile links, validated constraints and shared notification columns in
READ ONLY transactions. History/Storage remain denied to the runtime role and
Supabase MCP tools are not exposed. Newer main's shared notification mapper is
not called; preserve ProfileStore activation and reconcile historical null-mode
notice retrieval during lead integration. [Consolidated evidence](database/BE_TSM_06_08_DELIVERY_REPORT.md).

## FORGE execution/analytics candidate - 2026-12-11

Program.cs retains all existing middleware/mappers and adds `MapTaskExecutionEndpoints`, `MapTaskAnalyticsEndpoints`, a named FORGE per-user rate policy and safe 503 classification for transient Npgsql transport failures (no automatic mutation retry). Workroom reads authorize the existing task/assignment/proposal relationship. Versioned mutations lock task/assignment, enforce participant/lifecycle rules, write execution/history/shared notices and commit atomically. Shared feedback retains pending moderation; private file download uses a server-only key after participant authorization. Candidate attachment/revision schema is not deployed.

Analytics flow: JWT -> ProfileStore -> public-published or owned-proposal SQL extraction (≤10000 rows) -> private FastAPI `/forge/insights` or `/forge/proposal-summary` -> Pandas/NumPy JSON -> React charts. Existing `/forge/publisher-summary`, restored `/forge/discovery-summary` and all TROVE routes coexist. `app.user_skill` is absent, so availability/profile ratios are explicitly unavailable. Current runtime can read existing execution tables, but migration-history/Storage metadata access is denied; no schema, grants, bucket or policy was changed on the host. See [06](database/BE_TSM_06_VERIFICATION.md), [07](database/BE_TSM_07_VERIFICATION.md), [08](database/BE_TSM_08_VERIFICATION.md).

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


## FORGE final audit ? 12?13 December 2026

No backend production implementation changed. Fresh restricted-runtime-role checks covered 30 profile SELECT scopes, 23 rollback-safe enhancement checks, 10 constraint checks, actual SQL/FastAPI aggregates, 9 feedback actor scopes plus 12 account tabs, and delivery of 6 existing private workroom files. Task-first selection/confirmation locking, immutable agreement snapshots, participant authorization and atomic completion/review were inspected. Proper-contract no-token/invalid-token requests to all 33 private route templates returned 401. These do not replace valid-session two-account HTTP or concurrent request acceptance.

Hosted history remains 50 migrations; both latest FORGE migrations already exist once and were not reapplied. Shared notification generation persists; shared retrieval/bell dependency stays lead-owned and deferred. `TaskAnalyticsEndpoints` still forwards null availability to insights: profile-skill availability remains partial, despite persisted declared skills now existing. Source and SQL evidence must not be described as complete authored-locality, partial-draft or browser coverage. See the consolidated final audit.

## FORGE pending DS completion - 13 December 2026

This supersedes the previous null-availability checkpoint: marketplace SQL now supplies distinct eligible solver counts per reference UUID/custom normalized key to the existing FastAPI insights route. Eligibility reuses existing completion fields plus blocked-account exclusion; no onboarding change. Only aggregate key/label/count leaves the API. Existing task cohort filters remain; profile counts are a current global snapshot. Owner task authorization still precedes proposal SQL; only that path enables internal `includeComparison`. Solver summary calls do not request individual comparison rows. New read-only SQL fixture/live checks and actual SQL/FastAPI precision comparisons pass. No new routes, migrations, role grants or workflow mutations.
