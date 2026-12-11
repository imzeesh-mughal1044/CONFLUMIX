# BE-RUS-02 — listing authoring verification (2026-12-11)

## Scope and implementation

RUS-04 and RUS-05 are implemented as a persisted RELAY authoring slice. The existing RELAY form now uses the ASP.NET API for incomplete drafts, owner retrieval, edit, publish, and private product-media attachments. The shared Seller Center wraps create and edit routes. Reference and seller-created categories, selected parent attributes, custom typed attributes, condition, seller disclosures, negotiability, location, handover preferences, repair records, asking-price history, and photo order are retained. There is no RELAY subcategory hierarchy in the approved RUS-04A configuration. The category configuration API now rejects removal of a seller custom category that an existing RELAY listing references.

API routes: `GET/POST /api/seller/reuse/listings`, `GET/PUT /api/seller/reuse/listings/{id}`, `POST /api/seller/reuse/listings/{id}/publish`, `POST /api/seller/reuse/listings/{id}/media`, `PUT /api/seller/reuse/listings/{id}/media/order`, `DELETE /api/seller/reuse/listings/{id}/media/{mediaId}`, `GET /api/reuse/listings/{id}`, and `GET /api/reuse/listings/{id}/images/{mediaId}`. Public detail and images require active listing state; seller operations require bearer authentication, active RELAY participation, store, completed category configuration, and row ownership. Browser roles retain no direct private-table grant. API queries are parameterized; row locks, versions and a client-generated UUID guard edit/retry behavior. Uploaded assets retain a stable private object path; only the API reads the server-side media secret for public delivery.

Hosted migrations `20261211143838_be_rus_02_listing_authoring.sql` and `20261211143917_be_rus_02_incomplete_draft_category.sql` add nullable draft category selection, a seller custom category reference, handover methods and owner/media order indexes. Existing RELAY tables and private `product-media` bucket are reused. No transaction, offer, reservation, payment or analytics tables were added. Structured category, condition, asking price, usage and repair data remain available for later descriptive analysis; no resale outcome is inferred from a listing.

TROVE editing root cause in source: the update SQL in `TroveProductEndpoints.Write` reset every edited published product to draft and cleared `published_at`. It now preserves publication state and rechecks publication requirements after a published edit. The form routes a successfully edited published product to its public detail page. Existing SKU, order snapshot and media relationships are not rewritten by this change.

## Checks and limits

- .NET API build: passed, zero warnings/errors. Frontend typecheck and production build: passed. Changed-file ESLint passed. Full frontend lint failed at the pre-existing `react-hooks/set-state-in-effect` error in `new-product-insights-page.tsx`; it reported five additional warnings outside this group.
- Running rebuilt API: `/health` 200, `/health/db` 200, missing public listing 404, unauthenticated seller listing 401. Hosted `EXPLAIN` of public attribute query succeeded. Hosted schema/index inspection found expected fields and uniqueness constraints. Hosted `authenticated` had no SELECT/INSERT grant on `app.reuse_listing`; listing/media counts were zero before manual acceptance.
- Authenticated listing creation/edit/publish/media and TROVE edit regression have **not** been exercised because an authorized test seller login is not yet configured. The project lead will add a user for manual testing. Do not treat compilation or anonymous route checks as acceptance of these flows.
- Direct public RELAY detail is backed by persisted active listings. RELAY browse/search remains the existing fixture prototype pending BE-RUS-03; published records are not yet inserted into browse results.

Manual routes: `/reuse/sell/new`, `/dashboard/reuse/listings`, `/reuse/sell/{id}/edit`, `/reuse/{id}`, `/dashboard/new-products/products`, `/new-products/sell/{id}/edit`, `/new-products/{id}`. Test with an authorized RELAY seller and TROVE seller; verify draft reopen, category values, media order/removal, publish, refresh, ID stability, owner denial, and TROVE published edit.

## Academic trace

DSA: attribute lookup uses `Map`/dictionary by definition ID, O(A) storage and O(A) construction; duplicate image IDs use a set, O(M) average time/space; image order is an indexed list, O(M) reorder/persistence; PostgreSQL owner index provides ordered retrieval, with database-managed B-tree complexity. These are library/database operations, not a new custom algorithm. Database Systems: constrained references, uniqueness, indexed reads, transactional authoring. Software Engineering: typed DTOs, domain-specific validation, version conflict handling. Computer Networks: authenticated HTTPS REST and private storage verification. Security: owner and mode authorization at API boundary, private media, active-only public reads. Data Science: structured inputs only; realized sale outcomes and Python analysis are unavailable in this group.
### 2026-12-11 payment declarations

Hosted migration `20261211182256_be_rus_02_listing_payment_options` adds `app.reuse_listing.payment_methods text[] not null default '{}'` with an allowlist check for `cod` and `safepay`. The existing private table grants and Storage policies are unchanged. This stores listing choices only; no RELAY payment flow is enabled.

