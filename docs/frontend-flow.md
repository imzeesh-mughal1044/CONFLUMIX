# CONFLUMIX Frontend Flow

## BE-DON-01 organization flow (2026-12-18)

HAVEN landing links to organization registration. The existing account saves a draft, completes required operational information and opens Organization Studio at `/dashboard/donations`; editing/private evidence is `/dashboard/donations/profile`. Completion never sets authenticity or starts manual review. Actual browser edit/refresh, sidebar and four-width responsive checks passed against persisted data; a real FastAPI outage displayed unavailable values and retained charts. Future need/contribution pages remain separate groups. [Evidence](database/BE_DON_01_VERIFICATION.md).

## Shared navigation and notification state (2026-12-17)

The bell counts unseen records; opening acknowledges retrieved IDs without reading them. Reading persists before navigation. Mark All as Read updates the authenticated user’s full existing unread history across pages/modes at an atomic server cutoff, and both buttons use the account-wide unread count. History supports All/Unread/mode filters and bounded pages. One shared snapshot polls on active tabs and broadcasts invalidation. PublicShell renders the shared navigation definitions, RELAY Community exposes My Listings/Post an Item, and HAVEN has only existing contextual destinations. [Contracts and evidence](database/SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md).

## RELAY purchase entry and seller orders (2026-12-14)

`/reuse/[itemId]` separates Buy Now (non-holding checkout), a 24-hour explicit reservation, Add to Cart and price negotiation. The detail no longer links to price benchmark. Cart checkout also opens a non-holding quote. A reservation or accepted offer still enters checkout with its reservation ID. The RELAY seller order list uses TROVE-style status sections, search, sort, table and mobile cards; the backend supplies full-dataset section counts. Delivery completion is shown as a completed order. See [verification](database/BE_RUS_07_VERIFICATION.md).

## RELAY order progression and tracking (2026-12-13)

Professional RELAY seller and buyer order details now show the same persisted shipment timeline used by their dedicated tracking routes. The seller sees the next allowed fulfillment action, delay and failed-delivery controls, and private recipient details; the buyer sees read-only progress, the original/revised estimate and a refresh action. Buyer tracking checks for updates every 30 seconds while open. The mobile Seller Center drawer stays fully hidden when closed. These are manual seller milestones, not live courier locations. [Verification](database/BE_RUS_07_VERIFICATION.md).

## BE-RUS-04 public discovery (2026-12-12)

`/reuse`, `/reuse/browse` and `/reuse/[itemId]` read active persisted RELAY listings from the ASP.NET public API. Landing collections use server filters; browse preserves URL search, filters, sort and page while showing Python mean/median asking prices for the full matching set. Detail renders persisted media, disclosures and asking-price history. The shared Save button, Saved Items page and header count use account-scoped API records. Offers and checkout remain separate later workflows. [Verification](database/BE_RUS_04_VERIFICATION.md).

## Shared notification flow (2026-12-12)

The shared header bell opens recent persisted notifications and displays the API unread count. `/account/notifications` filters and paginates the same recipient-scoped records, marks one or all read, and shows loading, empty and error states. One account-scoped 25-second polling source pauses while hidden and refreshes on focus. The personal dashboard and Seller Center badge use persisted records; browser activity is no longer counted as notifications. [Handover](database/SHARED_NOTIFICATION_HANDOVER.md).

## RELAY seller dashboard analytics (2026-12-12)

`/dashboard/reuse` keeps the shared Seller Center shell, presents persisted store identity and six actionable listing counts, then renders the reusable RELAY analytics panel before recent records and the collapsed shop editor. `/dashboard/reuse/analytics` renders the same panel in the dedicated route. Date controls affect creation activity only; the charts retain axes and messages for empty and failed analytical responses. Count and price labels never imply sales or payments. [Evidence](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-03 seller management (2026-12-12)

`/dashboard/reuse/listings` uses TROVE-style section pills and list/grid controls over a single seller-scoped backend page. URL search/filter sections, sort, counts, paging and publish/deactivate/reactivate/unused-draft removal actions are wired to the RELAY API; `/dashboard/reuse` reads genuine section counts. Reserved/sold remain empty until transaction workflows produce records. [Verification and acceptance limits](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-01 seller and category flow (2026-12-11)

`/become-a-seller` retains the shared persisted draft for first-mode onboarding and now offers an additional marketplace store form to a completed seller whose other mode is inactive. The form reuses the existing identity and sends only new store details to the authenticated API. `/dashboard/seller-center/reuse/categories` uses the shared category editor and server-persisted RELAY taxonomy/configuration. After completion it opens `/dashboard/reuse`; the dashboard and RELAY listing form read the persisted category setup. Listing records remain browser-local pending BE-RUS-02. See [verification](database/BE_RUS_01_VERIFICATION.md).

## BE-NPM-10 seller insights (2026-12-11)

`/insights/new-products` shows the existing public browse analysis from discoverable persisted listings and a separate authenticated TROVE seller section over seller-owned records. Filters for Pakistan local order dates, category, product and listing status drive private backend extraction. The page retains empty chart structures and separates loading, no-data, authorization/service failure and available results. Product insight is private to the owning seller; public marketplace-wide commercial analysis is not exposed. See [verification](database/BE_NPM_10_VERIFICATION.md).

## BE-NPM-08 purchase flow (2026-12-09)

TROVE product detail now calls the authenticated cart API for Buy now and Add
to cart. `/new-products/cart` manages persisted cart lines;
`/new-products/checkout` displays a fresh server quote and requires explicit
COD or Safepay Sandbox selection plus delivery details. A changed quote blocks
order creation and requires review. `/new-products/checkout/result` reads the
saved order; for pending sandbox payments it requests independent provider
verification and polls the saved status. It never treats the browser return as
payment success. `/account/orders` includes authorized persisted TROVE orders
and labels earlier browser-only records separately. Seller order list/details
now use protected API records, with manual fulfillment and COD settlement
actions. Other marketplace prototype records remain distinct.

Safepay is sandbox-only. No card information is collected in CONFLUMIX. The
webhook endpoint still needs the genuine sandbox signing secret and a public
HTTPS tunnel for end-to-end testing; see `DEVELOPMENT.md`.

## BE-NPM-07 public discovery (2026-12-09)

`/new-products` loads recent published products and active standard categories from
the public API. `/new-products/browse` sends search, category, price, availability,
seller, locality, attribute, sort and page selections to the bounded discovery API.
The result count and pagination now describe the complete server-filtered set rather
than the first 100 records. `/stores/[storeId]` uses the same API with a store-scoped
section filter. `/new-products/[productId]` accepts persisted UUIDs only; fixture
fallback and simulated cart confirmations have been removed from these public paths.
Loading, no results, missing product and service errors have distinct messages.
Buyer cart/checkout remains a BE-NPM-08 dependency. Public product images require
the server-only Supabase media-proxy secret; an unavailable proxy shows the image
fallback, never a fabricated product photo.

Current frontend map (Next.js App Router under `apps/web/src/app`). This is a flow/orientation guide, not a PRD/TRD.

## Runtime shape

```text
Browser
  -> Next.js route (`src/app/...`)
  -> page/layout component
  -> feature component (`src/components/...`)
  -> typed service (`src/services/...`) / lib helper (`src/lib/...`)
  -> browser-local state OR Next/API/Supabase/API call (where implemented)
```

- UI is primarily client-driven for marketplace prototypes.
- Shared shells: `PublicShell` for public/account areas; seller/admin/dashboard areas use their own workspace layouts/components.
- Auth is Supabase-based (`src/lib/auth.ts`, `src/lib/supabase/*`, `src/proxy.ts`, auth callback route). Route guards are UX/optimistic checks; real authorization must be enforced by backend.

## Entry and shared flows

| Flow | Routes | Main UI | Data/service boundary |
|---|---|---|---|
| Landing / public entry | `/` | `components/home/*` | Public navigation into mode flows |
| Auth | `/auth/login`, `/auth/register`, `/auth/forgot-password`, `/auth/reset-password`, `/auth/verify-email`, `/auth/required`, `/auth/callback` | `components/auth/*` | `lib/auth.ts`, `lib/supabase/*`, `app/auth/callback/route.ts` |
| Access denied | `/access-denied` | access-denied component | Guard redirect target |
| Personal dashboard | `/dashboard` | `components/account/personal-dashboard-page.tsx` | Aggregates account/seller/task/order/reuse state from existing services |
| Account area | `/account/profile`, `/activity`, `/notifications`, `/orders`, `/reviews`, `/saved`, `/settings`, `/verification`, `/exchange-activity` | `components/account/*` | Account/profile/notification/saved/activity services; browser-local prototype records |
| Public identity | `/users/[userId]` | `components/account/public-user-profile.tsx` | Public-safe profile/listing projection only |
| Cross-mode discovery | `/discover`, `/marketplace`, `/search` | discovery/search components | Aggregates mode listings/content; no fifth marketplace |
| Insights | `/insights`, `/insights/new-products`, `/insights/reuse`, `/insights/tasks`, `/insights/donations` | `components/insights/*` | Local/derived summaries; Python analytics not end-to-end integrated |

## TROVE (New Product) flow

| Step | Routes | Purpose |
|---|---|---|
| Buyer discovery | `/new-products`, `/new-products/browse`, `/new-products/[productId]` | Landing, browse/filter/sort, product detail |
| Seller entry/setup | `/become-a-seller`, `/dashboard/seller-center/setup`, `/dashboard/seller-center/new-products/categories` | Intent selection, seller setup, category/attribute config |
| Seller listing authoring | `/new-products/sell/new`, `/new-products/sell/[productId]/edit`, `/new-products/sell/[productId]/quality` | Create/edit/listing quality check |

The persisted quality route uses the owner-scoped product and API quality response. Signed private Storage thumbnails bypass Next image optimization; a failed load offers retry and return-to-editor without changing product identity.
The quality checklist and publication summary are styled by the scoped `.quality-*` rules in `src/app/public.css`, including a single-column mobile layout.
Published TROVE detail routes load the public API record by UUID; the detail response supplies ordered media, typed listing attributes and seller policies rather than relying on fixture-only product detail data. Public catalogue and storefront lists use the same published API source.
Product images use the API media proxy (`/api/trove/products/{id}/images/{mediaId}`) because `product-media` is private. Storefront cards use the same URL and retain a styled empty-image state when no media is present; the API must have its server-only `Supabase:SecretKey` configured for public delivery.
| Seller workspace | `/dashboard/new-products`, `/products`, `/orders`, `/orders/[orderId]`, `/sections`, `/activity`, `/promotions`, `/returns`, `/bulk-preview`, `/import-export`, `/test-data` | Dashboard and management screens |
| Storefront | `/stores/[storeId]` | Public store view |

Primary modules: `components/products/*`, `components/seller/*`, `components/store/*`, `services/product-*`, `services/seller-*`, `services/orders.ts`, `services/promotion-api.ts`, `services/shop-sections.ts`, `types/product*|seller*|order*`. The obsolete browser-local promotion store is removed; TROVE promotions read seller-owned API records.

## RELAY (Pre-Owned) flow

| Step | Routes | Purpose |
|---|---|---|
| Buyer discovery | `/reuse`, `/reuse/browse`, `/reuse/[itemId]` | Landing, browse, item detail |
| Negotiation | `/reuse/[itemId]/offer`, `/reuse/offers/[offerId]` | Offer/counteroffer and offer status (browser-local prototype) |
| Handover/benchmark | `/reuse/handover/[transactionId]`, `/reuse/[itemId]/price-benchmark` | Workflow boundaries; limited/unavailable where real records are absent |
| Seller authoring | `/reuse/sell/new`, `/reuse/sell/[itemId]/edit` | Create/edit reuse listing |
| Seller workspace | `/dashboard/reuse`, `/dashboard/reuse/listings`, `/dashboard/reuse/analytics`, `/dashboard/seller-center/reuse/categories` | Reuse seller management/config |

Primary modules: `components/reuse/*`, `services/reuse*.ts`, `data/reuse*`, `types/reuse.ts`.

## FORGE (Task & Skill) flow

| Step | Routes | Purpose |
|---|---|---|
| Discovery | `/tasks`, `/tasks/browse`, `/tasks/[taskId]` | Task landing/browse/detail |
| Task authoring | `/tasks/new`, `/tasks/[taskId]/edit` | Post/edit task |
| Proposal | `/tasks/[taskId]/propose`, `/dashboard/tasks/proposals` | Submit proposal; solver proposal list |
| Owner review | `/dashboard/tasks/posted`, `/dashboard/tasks/posted/[taskId]/proposals` | Posted tasks and manual proposal selection |
| Workroom/execution | `/dashboard/tasks/work/[taskId]`, `/submit`, `/history` | Selected solver/owner workroom, submission, history |

Primary modules: `components/tasks/*`, `services/tasks*.ts`, `data/tasks*`, `types/tasks.ts`.

## HAVEN (Donation & Social Impact) flow

| Step | Routes | Purpose |
|---|---|---|
| Discovery | `/donations` | Donation landing |
| Needs | `/donations/needs/new`, `/donations/needs/[needId]` | Need creation/detail |
| Resources | `/donations/resources`, `/donations/resources/new`, `/donations/resources/[resourceId]`, `/resources/[resourceId]/claim`, `/donations/[resourceId]/edit`, `/donations/new` | Resource listing/claim/edit flows |
| Dashboard ops | `/dashboard/donations`, `/resources`, `/requests`, `/claims`, `/matching`, `/matches`, `/bulk`, `/import-export`, `/history`, `/handover/[handoverId]` | Donation management screens |

Primary modules: `components/donations/*`, `services/donation*.ts`, `data/donation*`, `types/donations.ts`.

## Admin flow (frontend only)

Routes: `/admin`, `/admin/activity`, `/admin/listings`, `/admin/reports`, `/admin/verifications`.
Purpose: admin UI surfaces for review/moderation-style screens. No evidence of server-side admin governance/authorization in this frontend map.

## Cross-mode lifecycle flow

Routes: `/account/items/[itemId]/lifecycle`, `/account/items/[itemId]/transition`, `/account/exchange-activity`.
Purpose: browser-local demonstration of TROVE->RELAY, TROVE->HAVEN, RELAY->HAVEN transitions. Not a backend atomic transaction.

## Frontend boundaries / cautions

- Many "implemented" flows are browser-local prototypes; route presence is not production completeness.
- Sensitive checks in UI are not security boundaries.
- `tests/frontend/` contains browser scripts; there is no npm test script in `apps/web/package.json`.
- Keep new work inside existing route/component/service/type boundaries.
# BE-NPM-03 â TROVE product authoring

`/new-products/sell/new` uses the existing `ProductListingForm`, but draft saves
now call the authenticated ASP.NET product API. The service resolves the selected
configured category to immutable identifiers, submits typed attribute identifiers
and values, uploads new JPEG/PNG/WebP images to the private `product-media` bucket,
and asks the API to verify and attach each object. Success is shown only after the
database response.

Selected images remain marked as unsaved until Storage upload succeeds. Sellers drag
image cards to reorder them and can set any image as the cover; the first image in the
submitted order is the customer-facing cover. Focused cards also support Alt+Left and
Alt+Right as a keyboard alternative. Removal uses a compact, labelled bin action.

`/new-products/sell/[productId]/edit` loads the seller-owned database record and
uses its optimistic `version` on update. `/quality` loads backend-calculated,
deterministic completeness results; publication calls the backend and is blocked
when required information, stock, required attributes or media are missing. The
old simulated completion/publication action is removed. Existing catalogue and
bulk-management surfaces remain partly fixture/browser-local and are outside this
group.
# BE-NPM-03 listing authoring flow (verified 2026-12-07)

`Create a TROVE Listing -> load effective configured category fields -> enter draft ->
drag images into display order (first is front image) -> save through product API ->
quality page -> publish -> persisted listing readback`.

The client retains one generated product UUID across a create retry, uploads new images
to the private owner folder, attaches them through the API, then submits only the full
set of server media IDs in the visual drag order. Editing hydrates the stored values and
uses the returned version for conflict-safe updates and publication.

Shop-section correction (2026-12-07): the listing picker now reads and creates
sections through the existing authenticated seller API, matching the Seller Center
sections page. Older browser-local section IDs are cleared from the selection;
they cannot be sent as database UUIDs. The product service rejects a stale
non-UUID section before submission with an actionable error.

Media attachment correction (2026-12-07): the authenticated media-attach API
returns the saved media UUID. The listing service now uses that UUID directly for
image ordering instead of matching an uploaded object path against a separate
product readback. If an attach response is lost after commit, it checks the
owner-scoped listing before considering Storage cleanup. Live browser publication
remains a manual acceptance check.

Corrective integration (2026-12-07): create retains its UUID across retries and
captures the authoritative ID/version before media work. The URL moves to the
persisted edit route; an account-scoped session-storage UUID is only an interrupted
create hint verified through the owner-scoped API. Manage Products reads real owned
drafts/published products. Browse, detail and storefront use published-only API
reads. Public images require the backend publication-checked media proxy and a
server-only Storage secret. Legacy bulk/promotions remain separate groups.

## BE-NPM-06 promotion flow (2026-12-09)

`/dashboard/new-products/promotions` now reads owner-scoped API promotions and eligible published products. The seller selects explicit products and/or configured categories, requests a server price/conflict preview, then confirms with the returned token. Editing and deactivation use versions; history is persisted. The page separately renders Python-derived descriptive schedule and current-price charts through the authenticated API. Public catalogue, detail, storefront and seller listing prices derive from the API rather than browser-local promotion records. The local page returned HTTP 200; browser visual acceptance remains pending.

The product selector groups actual seller listings by store section and supports individual, section-wide and current-page selection (up to the API's 100-scope limit). Selection is retained across pages. Customer-specific Thank You (7%), FavReward (5%) and First order (3%) offers are **not** represented by generic public promotions: their buyer eligibility and pre-purchase application require authoritative order, favourite and checkout records, which this group does not yet provide. Do not display or apply them based on browser-local state or to anonymous catalogue viewers.

## BE-NPM-05 transfer integration (2026-12-08, hosted migration applied)

`/dashboard/new-products/bulk-preview` reads owner-scoped API listings, previews
versioned bulk changes and executes them through the seller API. The operation
history page reads persistent audit rows and offers a guarded rollback preview.
The import/export page maps CSV or XLSX columns (including optional typed
category attributes), requires only a product name
for a private draft, displays server row validation and Python dataset-quality
analysis, then submits one idempotent import operation. Export downloads an
owner-scoped server CSV with search/status filters; XLSX is converted from that
authenticated CSV locally.
Optional median filling is an explicit checkbox, followed by server preview;
the API recomputes values and records the treatment in operation parameters.
The nullable-draft migration is hosted. Authenticated API previews and export
passed read-only checks; import execution, persistence and rollback remain
unverified. No value is filled silently.

## TROVE product detail gallery and information (2026-12-09)

The public product detail gallery fits each seller image fully inside its initial
frame regardless of aspect ratio. Previous/next controls and scrollable thumbnails
switch images; the enlarged viewer remains available. The right column shows a
bounded specification summary and short description preview, linking to the full
seller description and complete structured specifications below. These are
presentation changes to the existing public product data contract.


## BE-NPM-08 refinement (2026-12-10)
TROVE buyers use `/new-products/cart` â `/new-products/checkout` with structured address, saved address choice, delivery quote and policy version â `/new-products/checkout/result` â `/account/orders/[orderId]` tracking. Sellers configure `/dashboard/new-products/shipping`, view actionable order and unread notification badges, and record shipment milestones in order detail. Shared `/account/notifications` reads recipient-scoped persisted events; RELAY/FORGE prototype activity remains browser-local. See [refinement contract](database/BE_NPM_08_REFINEMENT.md).

## TROVE seller catalogue views (2026-12-11)
`/dashboard/new-products/products` offers a compact list and a responsive grid over the same owner-scoped product response. The page opens in list view; search, status, availability, sort, stock-alert editing and existing listing links work in either view. This is a frontend presentation change with no new analytical metric or API contract.

## TROVE checkout blocked state and catalogue alignment (2026-12-11)
Checkout now renders the save-address checkbox at native control size, marks an unavailable payment button visibly disabled, and explains when the seller has not saved delivery coverage and charges. A city edit invalidates the prior quote until the API confirms new coverage. The seller catalogue list keeps status badges content-sized and aligns row fields consistently. A buyer still cannot pay before the seller saves actual shipping terms; no default charge or coverage is invented.

## TROVE seller order detail form layout (2026-12-11)
The fulfillment panel on `/dashboard/new-products/orders/[orderId]` now uses scoped, responsive form styles for courier details, the optional fulfillment note and revised delivery dates. The delivery-delay reason is independent from the fulfillment note so each action submits only its own text. API and database contracts are unchanged.

## Shared authenticated navbar (2026-12-11)
The existing PublicShell header now links account-scoped saved items, persisted TROVE cart, shared order history and notifications. Badges show positive counts from their existing services; unavailable counts are omitted. The account menu contains profile, saved items, orders, settings and sign out. The responsive menu retains marketplace, search, locality and buyer actions alongside the seller entry point; the seller sidebar is independent.

## BE-NPM-09 review and return flow (2026-12-11)
Published product detail requests the paginated public review endpoint and renders published-only count, average and five-rating distribution. The shared `/account/reviews` route loads buyer-owned review opportunities, authored reviews, return requests, and seller-received feedback from the API. A buyer selects an eligible purchased order item and sends a one-time review or return request; the API decides eligibility and the page refreshes authoritative records. Seller Center `/dashboard/new-products/reviews` lists owned-store feedback and lets the seller approve or reject a recorded request with a reason. `/dashboard/new-products/returns` shows authenticated Python-backed descriptive charts. Order-detail and tracking pages link to these existing routes. Empty, loading, save failure and analytics-service failure states are separate. See [BE-NPM-09 verification](database/BE_NPM_09_VERIFICATION.md).
### 2026-12-11 TROVE operational refinement

The shared seller product workspace now has backend-counted All, Published, Drafts, Sold Out, Deactivated and Archived sections. Seller orders have active/archived sections and order-detail cancellation, archive/restore and offline COD refund controls. Buyer `/account/orders/[orderId]` shows the API-provided seven-day return deadline in Pakistan time and applicable pre-dispatch cancellation. `/account/reviews?tab=returns` exposes return instructions, manual courier reference and refund state; seller `/dashboard/new-products/reviews` records decision, receipt/disposition and completion. Product cards and storefront show persisted review aggregates. See [operational verification](database/TROVE_OPERATIONAL_REFINEMENT.md).

## 2026-12-11 Seller setup layout correction

The shared Seller Center setup screen now uses the available content width for its form grid and step navigation. This keeps RELAY setup readable beside the Seller Center sidebar on intermediate desktop widths and shows step labels on narrow layouts. RELAY payment preference help text identifies RELAY transactions. The authenticated form still requires manual visual acceptance with a seller account.

Follow-up validation correction: the review error summary filters messages against current form validity, so corrected or no-longer-applicable business fields disappear. Each remaining error opens its form step. The API's required fields and validation rules are unchanged.

RELAY category correction: the shared category page now suppresses subcategory counts, search hints, optional field prompts and previews in RELAY mode. It presents only the selected parent category's standard attributes and store-specific attributes attached to that parent. TROVE retains its subcategory workflow.

The project-lead RELAY catalogue is now hosted as 413 parent-category reference attributes across 35 categories. Selecting a RELAY category immediately previews its standard fields before enabling it; enabling still controls seller participation in that category. Common listing fields and entered values remain part of the later RELAY listing workflow, not this configuration preview.

RELAY standard attributes are now selectable per store and category. Enabling a category starts with all its standard fields selected; the seller may uncheck or restore individual fields and save the choice. The selected count reflects the current template. TROVE parent-field inheritance is unchanged.

### RELAY Seller Center workspace (2026-12-11)

RELAY overview, listings and analytics share a persistent nested Seller Center sidebar. The category page uses the same sidebar through the Seller Center layout. Navigation exposes existing routes for listings, listing evidence, reuse insights, categories and the in-page store settings anchor. Offers, reservations, transactions, tracking, returns, feedback, sections and fair-price benchmark remain future integration points, not live destinations. RELAY uses the existing orange accent for active navigation; TROVE keeps its own configuration and styling.

### BE-RUS-02 (2026-12-11)

`/reuse/sell/new` and `/reuse/sell/{id}/edit` now use the shared Seller Center and persisted RELAY authoring API. The form loads the seller's enabled parent categories and effective typed attributes, saves incomplete drafts, restores owned values/media, orders photos, previews and publishes. Management, overview and seller analytics read owner-scoped persisted listings; offer records remain browser-local. `/reuse/{id}` reads active persisted UUID listings via the public API. Browse/search still use fixtures pending BE-RUS-03. Published TROVE product edits now return to the public product page.

The RELAY overview shop form saves via the existing store API, reads the saved profile back, then continues to category setup when configuration is incomplete or to listings when configured. Shop image uploads remain optional and save separately. The form groups its fields, images and final action with visible feedback.
# RELAY listing authoring refinement (2026-12-11)

The RELAY create/edit form orders photos by drag and Alt+arrow keyboard movement. The first saved photo remains the cover through the existing media-order API. End actions are Save & Draft (when changed), Save & Publish or Publish, and Back. Preview remains in the header. Sellers declare Cash on Delivery and/or Safepay separately from physical handover choices. These declarations do not activate RELAY checkout or payment capture.

2026-12-12: The photo grid now shows only a cover badge on the first image and a delete icon on hover, keyboard focus, or touch. Drag and Alt+arrow keyboard ordering remain; the move and Set as cover buttons were removed from the tile layout.

2026-12-12: Publishing a RELAY listing, choosing Publish on an unchanged published edit, and using Back now return to Manage RELAY Listings inside Shop Manager. The public buyer detail remains accessible through the manager's View listing action.

### BE-RUS-05 personal selling and negotiation (2026-12-12)

Public `/reuse/start-selling` offers personal and professional paths. Personal `/account/reuse/listings` authoring, editing and management reuse the RELAY form and manager with account-scoped API endpoints and shared category definitions; professional routes stay in Seller Center. Persisted listing detail links to the private `/reuse/{id}/offer` form, `/reuse/offers/{id}` history/actions, account offer inbox and professional incoming-offer route. Consent-enabled personal sellers use a persisted public profile in the existing `/users/{userId}` route; private profiles do not receive a link. See [verification](database/BE_RUS_05_VERIFICATION.md).

### RELAY dashboard graph correction (2026-12-12)

The existing seller analytics API feeds Recharts area, donut, category-column and condition-radial views on both RELAY seller routes. Date selection still filters listing creation activity only. Empty data retains chart framing and is distinct from service errors. Store Settings uses the URL fragment for its sidebar active state. See [verification](database/BE_RUS_03_VERIFICATION.md).

### Professional RELAY commerce (2026-12-13)

The current professional RELAY rule requires a saved seller delivery policy and listing-level COD or Safepay. The checkout page shows delivery address, current server charge/estimate and only eligible payment choices. Seller management identifies older active or reserved listings missing commercial options and links to the shared Shipping & Fulfillment page; its owner action can repair listing methods without changing a held reservation or price. Local collection/cash at handover UI belongs to the deferred personal-item flow. The older local-collection description below records prior behavior.

Public RELAY detail now leads to cart or direct reservation/checkout for eligible professional items. Shared `/cart` separates TROVE and RELAY lines. Buyer routes show reservations, checkout, orders, tracking, local collection inspection, returns and completed-purchase review; Seller Center routes show reservations, orders, shipping, returns and feedback. Forms use authenticated API responses and surface server errors. The normal professional return window is seven calendar days after completed delivery or handover; quality claims remain reviewable later. Seller analytics adds labeled completed-transaction indicators without a new graph. Browser-local state is not used for these transaction records. See [BE-RUS-06](database/BE_RUS_06_VERIFICATION.md) and [BE-RUS-07](database/BE_RUS_07_VERIFICATION.md).

The RELAY seller dashboard also reads professional offer, active-reservation and order aggregates from the API. It displays payment pending, open, delivery processing, completed, cancelled and uncollected states separately; failed operational reads show unavailable values. Accepted negotiations are never labeled as sales or revenue.
### BE-RUS-08 RELAY benchmark flow (2026-12-14)

Public RELAY detail loads a compact asking-price benchmark summary after the persisted listing, with loading/insufficient/failure states distinct. Its detailed `/reuse/[itemId]/price-benchmark` route offers source, comparable scope, condition, locality and time controls. React renders API/Python statistics, a price position marker, histogram, box plot, grouped condition/locality evidence, eligible attribute heatmap, genuine listing price-change history and public comparable cards only where evidence supports them. Manage Listings and published edit routes link to the benchmark; creation explains the publish-before-comparison boundary. Completed-sale small groups are suppressed. See [verification](database/BE_RUS_08_VERIFICATION.md).
# BE-RUS-09 (2026-12-14)

`/dashboard/reuse/analytics` uses the persistent RELAY Seller Center shell and renders the existing concise listing charts plus tabbed commercial, inventory, negotiation, engagement, product and reuse sections. The overview at `/dashboard/reuse` retains compact KPIs. Product views and historical engagement display unavailable states because durable events are absent. [Evidence](database/BE_RUS_09_VERIFICATION.md).

2026-12-15 follow-up: the detailed page adds pricing scatter, condition duration boxes, a bounded negotiation-difference histogram, resale trends, equal-length prior-period merchandise comparison, and category/condition/current-status/product filters. Product rows show public eligible cover images through the existing API media proxy and retain a table placeholder for private or missing media. The current dataset is sparse; no missing view or lifecycle event is rendered as zero. [Evidence](database/BE_RUS_09_VERIFICATION.md).

## BE-RUS-09 prospective engagement (2026-12-15)
RELAY detail records a rate-limited authenticated view through the API; cart addition and eligible checkout quote events are produced by the API. Seller Analytics shows event trends, category/product counts, weekday heatmap and an account-product progression cohort, with unavailable and empty states separated. The login form uses POST as the native fallback. Hosted event results remain unavailable until the private migration is applied. See [verification](database/BE_RUS_09_VERIFICATION.md).

2026-12-16: Hosted event results are available. The approved seller analytics page passed seven-tab responsive checks at 1920, 1440, 1024, 768 and 390 pixels. Test events were removed, so empty prospective charts reflect the current dataset. See [verification](database/BE_RUS_09_VERIFICATION.md).

### RELAY dashboard graph correction (2026-12-12)

The existing seller analytics API feeds Recharts area, donut, category-column and condition-radial views on both RELAY seller routes. Date selection still filters listing creation activity only. Empty data retains chart framing and is distinct from service errors. Store Settings uses the URL fragment for its sidebar active state. See [verification](database/BE_RUS_03_VERIFICATION.md).
## BE-RUS-10 community flow (2026-12-16)

`/reuse` presents Shop Pre-Owned and Explore Community. Professional discovery stays at `/reuse/browse`; personal discovery uses `/reuse/community` with the same card and filter system plus pathway and location filters. Ordinary signed-in accounts post and edit at `/account/reuse/listings/new` and `/account/reuse/listings/[itemId]/edit`; My Listings is `/account/reuse/listings`. The shared form loads parent RELAY categories, platform attributes and optional profile city/area suggestion, then saves a private draft or publishes through the account API. The shared detail page selects direct contact and a privacy notice for community records, while professional commerce actions remain conditional on the professional pathway. Saved Items labels and filters both RELAY types. [Evidence](database/BE_RUS_10_VERIFICATION.md).

### FORGE post-completion payment (2026-12-17)

TSM-07/08 → existing TSM-10 workroom → participant-only payment status/history. After publisher acceptance/completion, only the publisher can initiate or resume shared Safepay Sandbox checkout for persisted final compensation. The task return marker requests server verification; browser success parameters cannot mark paid. Polling/focus refresh synchronizes authoritative state, with overlapping polls suppressed. TSM-11/12 execution and shared notification navigation are retained. [Evidence and manual acceptance](database/FORGE_SHARED_PAYMENT_VERIFICATION.md).



### HAVEN profile presentation (2026-12-18)

`/dashboard/donations/profile` groups the existing fields into five numbered sections, with saved profile progress, desktop section links, mobile stacking and a distinct private-document area. Completion and authenticity remain separate; the existing save, validation and upload API flow is unchanged.


## FORGE notification integration acceptance - 13 December 2026

Shared header/dropdown/page, dashboard and Seller Center use the merged persisted notification client; no shared frontend file changed in this group. Controlled regression verifies one unread poller, hidden pause, stale-account response suppression, logout reset and contextual bell markup (21 assertions). Browser runtime remains blocked by missing sandboxPolicy; user has no dedicated test-account configuration and will perform manual acceptance. Current unrelated PublicShell missing navigation imports and missing local manifest-declared recharts package block full frontend verification; no approval to change shared source was given. Exact URLs/actions/expected two-account read-state outcomes are in `database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`.

## Approved frontend recovery - 13 December 2026

Restored missing PublicShell navigation imports and the mobile drawer's existing backend-role policy links. Updated old regression mocks for merged shared notification dependencies; original 360-case navigation expectations pass. Locked Recharts 3.11.3 dependency restored without source dependency/version changes. Homepage, FORGE landing/browse/detail, TROVE/RELAY/HAVEN public routes and insights return 200; protected Studio/review/workroom/notifications still redirect guests (307). Typecheck/lint/production build PASS; five prior lint warnings remain. Browser initialization still fails missing sandboxPolicy; signed-in/mobile visual acceptance is BLOCKED. Separate system-state/error-page CSS remains unmodified pending its own styling approval. Notification price links target pending My Proposals, accepted workroom or owner review as documented in the updated shared handover; new event runtime deployment is withheld until reference migration approval.


## FORGE UI regression recovery

Restored the approved original navbar dropdown/mobile styles, Studio metric/profile forms/photos, compensation panels and scoped FORGE feedback cards from working commit 1ac36fe. Role policy, landing actions, sidebars and workflow components are unchanged. Actual live CSS assets contain restored selectors; 360 navbar cases and role lifecycle tests pass. Browser visual acceptance remains manual due sandboxPolicy initialization failure; full URL checklist is in database/FORGE_NOTIFICATION_INTEGRATION_20261213.md.

### FORGE hosted activation  15 December 2026 (supersedes deployment blockers)
Approved three-code migration deployed via MCP as 20261215171445_forge_price_notification_types; local SQL renamed to match hosted version, no remote-history rewrite. All codes/defaults verified. Historical 15 notifications remain unread and full-row fingerprint afc93d105616b109b1dc0f80dcba1a54 unchanged after deployment/rollback tests. Price persistence 12, producer 16, payload 25 and classification 42 checks pass; seven frontend suites and 86 Python tests pass. Updated web/API/analytics running on 3000/5000/8000 for manual acceptance; health/database health 200. Anonymous notification routes 401; public marketplace pages 200. Browser sandboxPolicy connection failure and unavailable dedicated FORGE sessions leave signed-in cross-account/read-state/visual acceptance manual. TROVE public script is partial due Windows PowerShell unsupported SkipHttpErrorCheck; discovery/categories and negative-price probes passed separately. No academic completion inferred from manual gaps; analytical source/computation unchanged. Full evidence, current migration path, service PIDs and exact acceptance URLs: [FORGE integration report](database/FORGE_NOTIFICATION_INTEGRATION_20261213.md), latest approved hosted activation section (resolve from repository root).


## FORGE category search correction ? 16 December 2026

API-backed search/select now uses existing parent/group metadata, normalized name/group matching and explicit loading/empty/error/retry states. Persisted edit slugs and specialized fields are preserved; Solver search shares the matcher. All 50 active reference records and 40 authored field mappings verified, frontend category/Studio/notification regressions and typecheck/lint pass, and real draft/publish/edit helpers pass rollback-only persistence/owner checks. Existing category UUIDs/skill declarations and DS-04 inputs remain unchanged; no new metric, schema, API contract or migration. Browser/native-popup acceptance remains manual due sandboxPolicy initialization failure. Existing web/API reused on 3000/5000 (healthy); analytics 8000 not running or required. [Implementation, tests, affected files and manual checks](testing/FORGE_CATEGORY_SEARCH_20261216.md).


### FORGE dependent category selectors ? 16 December 2026

Supersedes the single grouped picker: Category uses six existing parent groups; Task category is disabled until selection and then shows only its children. Search/clear and native scrolling/keyboard behavior retained. Parent changes clear incompatible selection after the existing attribute-protection confirmation; edits restore parent from saved leaf. Solver uses grouped multi-checkboxes and preserves legacy saved selections. Verified inventory: 50 active records = 6 groups + 40 original task categories + 4 standalone legacy records; no taxonomy/database write. Typecheck, targeted lint, expanded category regression and seven FORGE suites pass. Native popup/signed-in visual acceptance remains manual; current web/API healthy on 3000/5000; analytics 8000 stopped. Existing DS-04 UUID declarations/analytics contracts preserved. [Exact inventory, changes, evidence and acceptance](testing/FORGE_CATEGORY_HIERARCHY_20261216.md).


### Dropdown-only presentation ? 16 December 2026

At the lead's request, removed the separate search inputs above Category and Task category. Each labelled field now contains one native dropdown in the former search-box position. Parent/child dependency, saved edit restoration, attribute-change confirmation and Solver hierarchy remain intact. Native keyboard typeahead and scrolling remain available; the earlier separate search controls are superseded. Expanded category regression and frontend typecheck pass.


### Publisher-only custom required skills ? 16 December 2026

Task authoring/editing accepts free-text skills with optional verified-label suggestions, Add/Enter, chips, normalized dedupe and neutral pristine validation. Solver UI/client and complete role rows are unchanged. Approved hosted migrations 20261216070011 (private task_custom_skill + unified invoker view) and 20261216070344 (narrow inherited view writes) are aligned locally. Existing UUID/custom declarations feed read-only normalized coverage and DS-04 extraction without taxonomy/profile writes; Python response/formulas unchanged. Frontend/real-helper persistence/coverage/notification checks and 86 Python tests pass; signed-in browser acceptance remains manual. [Changes, fingerprints, security, exact tests and acceptance](testing/FORGE_PUBLISHER_SKILLS_20261216.md).


### FORGE skill review and approval deviation ? 16 December 2026

Both applied skill migrations remain unchanged. The additional view-write restriction lacked separate lead approval; current lead disposition is to keep it, with the deviation documented for Zeeshan. Solver role/reference hashes and all 50 category inventory records match baseline. Primary custom persistence/coverage and SQL-to-Python demand checks plus cumulative FORGE/86 Python tests pass. Legacy analytics.v_forge_skill_demand has no discovered runtime code or hosted view/function consumers, excludes custom requirements and includes drafts; no correction migration prepared. Active primary demand includes custom keys, but secondary heatmap/discovery group raw case-sensitive labels, so cross-surface normalization remains PARTIAL. Shared /insights is also browser-local. Exact evidence, prose-only proposals and manual acceptance: [review report](testing/FORGE_SKILLS_REVIEW_20261216.md). No Solver production changes, migration or Git write in this review.


### FORGE analytical skill normalization ? 16 December 2026

Resolved the previously documented secondary case-split gap: primary demand, heatmaps/multivariate skill rows and discovery summaries now share canonical per-task skill identities, with original representative display labels retained. Discovery forwards existing skillDeclarations internally; no response/schema/taxonomy change. Targeted Python 55 and complete Python 91 tests pass; cumulative frontend suites/typecheck and API build pass. Stored records/Solver UI and legacy analytics.v_forge_skill_demand remain unchanged; that unused view is still predefined-only and lacks its documented publication predicate. No migrations or Git writes. [Current verification and remaining manual acceptance](testing/FORGE_SKILLS_REVIEW_20261216.md), final normalization-correction section.


## BE-DON-02 resource needs (2026-12-18)

Lead-approved Group 2 implements DON-06/DON-07/DON-12 need publication/management under completion-based eligibility, with authenticity separate. Applied migrations `20261218080814` and `20261218082939` retain Group 1 and existing need IDs, add history/private attachments, runtime RLS/current public eligibility and quantity/lifecycle conservation. See [Group 2 contract and evidence](database/BE_DON_02_VERIFICATION.md).
Complete active profile → save need draft → optional private supporting upload → publish → public detail/progress. Studio management supports versioned edit, pause/resume and close/cancel with retained previous records/history. Existing profile and four DON-12 charts remain; six need analytical chart structures live on Manage Needs.


## 2026-12-18 — HAVEN need requirements and matching

Publish/Edit Need keeps a reporting category and separate TROVE/RELAY requirement sections: searchable actual parents, dependent actual children, optional operator/specification/preference controls, RELAY conditions and alternative estimated prices. Parent changes affect only their marketplace. Saved values refresh through the existing authenticated service. Actual RELAY has no configured children; do not fabricate them. Legacy null requirements are retained until intentionally edited.

Organization Studio links real `/dashboard/donations/matching`; `?role=seller` opens owned opportunities. DON-07 links matching and displays independently saved specifications/funding alternatives. The page separates eligible, unconfirmed, TROVE, RELAY and native resources, explains scoring and potential stock, and persists seller interest/decline without creating a contribution. Python charts/tables/heatmaps distinguish loading, genuine empty and service failure. Original DON-07/DON-12 charts and navigation remain. [Evidence](database/BE_DON_06_VERIFICATION.md).


## 2026-12-18 — HAVEN need authoring usability follow-up

DON-06 uses category menus with search inside the dropdown, including the reporting category and actual TROVE hierarchy. RELAY uses only its root categories; no subcategory control is rendered. Existing saved IDs and independent marketplace rules remain. Form sections/spacing and responsive controls were refined. Failed saves focus and scroll to an accessible error summary, repeat marketplace errors in the appropriate section, and retain a reminder beside the publish actions; minimum-length help explains existing publication rules. Successful saves retain the existing saved-detail navigation.

Verification: frontend typecheck and lint pass (four pre-existing warnings); controlled-response Playwright checks pass for keyboard selection/Escape, search, independent IDs, no RELAY subcategory, API validation focus, successful publish navigation and four widths. Need writes were intercepted: this run does not claim a new hosted publication. No API, database, migration, payment, analytics computation or security-policy changes. See `tests/frontend/haven-authoring-ui.mjs`.


## 2026-12-18 — DON-07 need detail presentation

Refined the existing shared need-detail component with a status/title header, organization identity strip, section anchors, four quantity cards, readable requirement rows, distinct TROVE/RELAY cards, document empty state and activity timeline. Existing owner-only controls, confirmations, document visibility, matching links and separate quantity/authenticity meanings remain. Responsive detail styles are scoped to `.haven-need-detail`; no API, schema, migration, payment or analytics computation changes.

Verification: frontend typecheck and focused ESLint pass. `tests/frontend/haven-detail-ui.mjs --fixture` passes at 1440/1024/768/390 widths with zero operational API writes, owner controls, four metrics, section links and retained chart structure during an explicit analytics failure. Screenshots were visually inspected. The real requested record returned a need-request error for the approved test account, so its live-data presentation is not claimed verified. No production build was run for this presentation follow-up; the earlier isolated build stall remains unresolved. Existing web 3000 and API 5000 respond HTTP 200; analytics 8000 is not listening. No services were started or stopped.


## 2026-12-18 — HAVEN Organization Studio standardization

Zeeshan owns HAVEN development; Faria owns shared platform backend groups. Organization Studio reuses the established seller workspace/sidebar geometry, shared icons/buttons/async states, and adds the HAVEN drawer with focus trapping/Escape. The landing, account and contextual My Dashboard entries use the current authenticated organization API eligibility snapshot, with no browser-persisted role flags. Existing profile, needs and matching remain; Analytics/History are adapters over existing charts and retained need records. Contributions, Claims and Allocation, and Handover and Delivery are explicit pending non-links.

Shared changes are limited to HAVEN integration in PublicShell and HAVEN contextual navigation entries. Server authorization, verification policy, notification/payment infrastructure, database schema and analytics contracts remain unchanged. See [complete route/file inventory, evidence, screenshots and limits](testing/HAVEN_STUDIO_UI_20261218.md).


## 2026-12-18 HAVEN donor resources — DON-01/02/03/04/05/13/14
HAVEN landing → Donate a Resource → existing sign-in → resource details and immediate local photo selection/preview → optional private save or direct Publish → server-validated publication → real public resources/detail. My Donations (`/account/donations`) is independent of organization completion and links editing, bulk preview/confirmation, CSV/XLSX import/export and donor matching. Owners see retained status/version history and operation receipts; withdrawal removes public detail/media. Resource discovery filters/search/sort/page use the API, and optional insights use Python. The only shared navigation edits are My Donations entries in existing arrays. Seller/donor matching entry uses PublicShell; organization matching keeps Studio eligibility. Existing need discovery gains cause/resource/marketplace/sort controls. Profile completion is not authenticity verification. Claims/allocation/handover completion remain unavailable. [Complete contract/evidence](database/BE_DON_03_04_05_VERIFICATION.md).

### 2026-12-18 — Optional drafts and immediate resource photographs
The resource editor accepts multiple photographs before any save, with local previews/removal and type/size/count validation. Save/Publish persists the resource and uploads queued files using existing owner/version-protected endpoints; new-resource publication happens after uploads succeed. Upload failures retain pending files for retry. No explicit draft-save step is required. Photos remain in browser memory until submission; leaving/reloading discards unsaved selections. The page header uses a compact responsive title/status layout.

### 2026-12-18 — Donation publication destination and owner navigation
Successful Publish now replaces the editor route with `/donations/resources/[resourceId]` after uploads and publication complete. Failure stays in the editor. The detail page exposes My Donations and Post another donation actions; `/account/donations` retains HAVEN contextual navigation and owner cards expose View donation (active records) and Manage donation. Resource history remains available in a collapsed editor disclosure. Save draft retains the editor. No API/schema changes.

### 2026-12-18 — My Donations workspace and HAVEN navbar refinement
My Donations uses a compact header/management toolbar, primary search/status/sort and secondary filters in a keyboard-operable disclosure. Owner cards distinguish Published/Draft/Archived status and retain view/manage actions; counts reflect the current API filter, not fulfillment or impact. Empty results and service failures remain distinct. The donor account route suppresses the duplicate personal-context navigation; account destinations remain in the account menu. HAVEN-only navbar styling removes duplicated workspace/seller controls from the top row (destinations remain in the account menu and contextual navigation), prevents primary-link overlap and makes contextual links a single horizontally scrollable row on small screens. Other marketplace header styles are unchanged.


### 2026-12-19 — HAVEN merge integration
Current resource/need authoring, optional drafts and immediate photo selection, My Donations, public discovery, import/export and Studio navigation remain. Shared navbar/profile/notifications/Saved Items contracts are retained. The Node FORGE harness now handles imported CSS; Studio browser acceptance follows the current account menu and awaits sign-in completion. [Resolution and verification](testing/HAVEN_MERGE_RESOLUTION_20261218.md).

## 2026-12-19 — HAVEN Task 2 historical progress snapshot (superseded below)
Existing resource claim and Studio claim-management routes now use schema-gated API adapters, server preview and explicit confirmation, participant reads and versioned review actions. Hosted schema/payment/sponsorship integration and authenticated acceptance remain incomplete. See [current evidence](database/BE_DON_07_08_VERIFICATION.md).
## Shared account experience (2026-12-18)

The seven account surfaces now use authenticated ASP.NET profile/history contracts rather than authoritative local profile/activity/order fixtures. `/dashboard` and `/account/orders` share `/api/account/summary`; detail pages use server filters/pagination. `/users/[userId]` consumes a dedicated public opt-in response. The existing profile/settings/account CSS is retained, media uses private authorized blobs/public opt-in proxy, and account changes clear private state. Saved address selection remains in both merchandise checkouts. Explicit community contact reuse preserves consent. The existing TROVE feedback UI is retained at `/account/reviews/trove`; FORGE Studio review routes retain their own policies. Notification read/seen/history synchronization is reused. [Contract, public/controlled visual evidence and unavailable authenticated checks](database/SHARED_ACCOUNT_VERIFICATION.md).


## 2026-12-19 — HAVEN Task 2 implementation checkpoint
## Approved account navigation separation (2026-12-19)

Task 2 supersedes the progress note: need detail -> Support a need -> authoritative preview -> explicit consent -> persisted claim/financial intent/sponsorship. My Donations and Studio link contribution activity and claims. Recipient approves delivery before sponsor reviews the existing commercial quote. Payment redirects use the existing Sandbox origin. Account identity boundaries clear private state. Claims allow versioned partial review, history and cancellation; charts distinguish unavailable from zero.
Universal account links are marketplace-neutral and retain direct Exchange Activity access. A shared `AccountNavigation` component supplies desktop/mobile Personal Account, eligible Your Workspaces and Explore groups. RELAY participation links remain in RELAY context. Existing seller/FORGE/HAVEN eligibility APIs and dashboard routes are reused; no HAVEN contextual/sidebar/form changes. My Insights targets existing personal analytics at `/account/orders#account-insights`; `/insights` remains general Marketplace Insights. [Structure, test results and limitations](testing/ACCOUNT_NAVIGATION_20261219.md).

[Detailed verification](database/BE_DON_07_08_VERIFICATION.md).

## 2026-12-19 — HAVEN Task 2 implementation checkpoint
## Approved account navigation separation (2026-12-19)

Task 2 supersedes the progress note: need detail -> Support a need -> authoritative preview -> explicit consent -> persisted claim/financial intent/sponsorship. My Donations and Studio link contribution activity and claims. Recipient approves delivery before sponsor reviews the existing commercial quote. Payment redirects use the existing Sandbox origin. Account identity boundaries clear private state. Claims allow versioned partial review, history and cancellation; charts distinguish unavailable from zero.
Universal account links are marketplace-neutral and retain direct Exchange Activity access. A shared `AccountNavigation` component supplies desktop/mobile Personal Account, eligible Your Workspaces and Explore groups. RELAY participation links remain in RELAY context. Existing seller/FORGE/HAVEN eligibility APIs and dashboard routes are reused; no HAVEN contextual/sidebar/form changes. My Insights targets existing personal analytics at `/account/orders#account-insights`; `/insights` remains general Marketplace Insights. [Structure, test results and limitations](testing/ACCOUNT_NAVIGATION_20261219.md).

[Detailed verification](database/BE_DON_07_08_VERIFICATION.md).
## Shared account layout correction (2026-12-19)

The dashboard groups activity title/description and time/status into two sizing-safe children instead of placing a title in the legacy marker column. Shared settings receive scoped theme styles; review tabs wrap. Populated controlled components were checked on all seven shared pages at 1920/1440/1024/768/390. Genuine authenticated acceptance remains pending. See [verification and limitations](testing/SHARED_ACCOUNT_LAYOUT_20261219.md).

## Account analytics recovery (2026-12-19)

Account charts retain loading/empty/error separation, add visible single-month payment points and shared month positions. Shared reads now bound session lookup plus HTTP with timeout/cancellation and the existing Retry action. [Evidence and limitations](testing/ACCOUNT_ANALYTICS_RECOVERY_20261219.md).


## 2026-12-19 — BE-DON-07/08 contributor workspace correction
## Exchange Activity presentation (2026-12-19)

Seller/contributor actions no longer use Organization Studio. Existing shared identity, HAVEN business records, policies, matching/allocation and shared Safepay contracts are reused. Marketplace routes and scoped API/notification contracts are documented in [the acceptance correction](database/BE_DON_07_08_VERIFICATION.md#contributor-workspace-acceptance-correction--2026-12-19).
Exchange Activity retains readExchangeActivity and existing filters/actions. Missing page styles are restored with summary cards, responsive records/timeline and visible source limitations. Controlled five-width/filter acceptance passed; genuine signed-in acceptance is unavailable. [Evidence and limitations](testing/EXCHANGE_ACTIVITY_LAYOUT_20261219.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement

## HAVEN matching presentation (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
Resource matching removes the internal HAVEN / DON-11 badge and groups existing controls, availability, marketplace results, empty states and analytical tables using scoped theme rules. Existing service calls, seller decisions and eligibility are unchanged. [Evidence and limitations](testing/HAVEN_MATCHING_LAYOUT_20261219.md).


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## HAVEN-wide layout stabilization (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).

## HAVEN-wide layout stabilization (2026-12-19)

## 2026-12-19 — BE-DON-07/08 contributor workspace correction
## Exchange Activity presentation (2026-12-19)

Seller/contributor actions no longer use Organization Studio. Existing shared identity, HAVEN business records, policies, matching/allocation and shared Safepay contracts are reused. Marketplace routes and scoped API/notification contracts are documented in [the acceptance correction](database/BE_DON_07_08_VERIFICATION.md#contributor-workspace-acceptance-correction--2026-12-19).
Exchange Activity retains readExchangeActivity and existing filters/actions. Missing page styles are restored with summary cards, responsive records/timeline and visible source limitations. Controlled five-width/filter acceptance passed; genuine signed-in acceptance is unavailable. [Evidence and limitations](testing/EXCHANGE_ACTIVITY_LAYOUT_20261219.md).

## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## HAVEN matching presentation (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
Resource matching removes the internal HAVEN / DON-11 badge and groups existing controls, availability, marketplace results, empty states and analytical tables using scoped theme rules. Existing service calls, seller decisions and eligibility are unchanged. [Evidence and limitations](testing/HAVEN_MATCHING_LAYOUT_20261219.md).

## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## HAVEN-wide layout stabilization (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).
HAVEN-wide presentation now shares typography, responsive workspace/sidebar/form/filter/card/table rules. Resource filters hide when closed, contain keyboard focus and restore it on dismissal; resizing to desktop unlocks scrolling. Standard chart bars are grouped, stacked variants remain distinct and single-observation lines have markers. All original routes/actions remain. [Route coverage and evidence](testing/HAVEN_LAYOUT_AUDIT_20261219.md).


## Shared-account follow-up and HAVEN deferral (2026-12-19)

Shared avatar display state is bound to its account, checks profile/current-session identity and rejects stale photo results. Failed/unmounted/superseded object URLs are revoked. Profile field labels no longer absorb inline validation messages. The HAVEN sidebar proposal is deferred to Zeeshan, without blocking shared account/navigation/CSS verification. [Final handover](testing/SHARED_ACCOUNT_HANDOVER_20261219.md).


## Shared review relationship correction (2026-12-19)

Review cards now use explicit assignment/order relationships, authorized names, real task/item titles, accessible stars and contextual TROVE management links. Scoped review CSS preserves the existing theme; HAVEN remains frozen. [Evidence and limitations](testing/SHARED_REVIEW_SEMANTICS_20261219.md).


## Approved HAVEN / shared-account integration (2026-12-19)

Approved HAVEN provider/expanded sidebar/drawer and neutral shared desktop/mobile AccountNavigation coexist. New Studio/need/resource pages bypass legacy HAVEN overrides. Manage Needs is directly accessible; shared profile/history/review/dropdown behaviors are retained. [Current evidence and manual checklist](testing/SHARED_HAVEN_INTEGRATION_20261219.md).


## Logo/card image recovery (2026-12-19)

Logo corruption was confined to two derived Next image-cache files; only invalid cache files were removed and regenerated. Actual browser decoding passed20 responsive logos and11 real card photos. Layout/components unchanged. [Evidence](testing/IMAGE_RECOVERY_20261219.md).


## HAVEN analytics/layout recovery (2026-12-19)

Need/organization analytics now have bounded loading, failure clearing, explicit refresh and focus recovery. Existing HAVEN management styles structure filters/cards; matching uses its authored scoped stylesheet. Actual empty responses remain separate from outages. [Evidence and manual acceptance](testing/HAVEN_ANALYTICS_LAYOUT_RECOVERY_20261219.md).


## Complete integration verification (2026-12-19)

Current shared/HAVEN and all-four-marketplace controlled/guest regression suites pass at five widths. Authenticated acceptance remains unverified; persisted ownership transfer is not implemented. See [complete regression report](testing/COMPLETE_INTEGRATION_REGRESSION_20261219.md).


2026-12-19 recurring logo correction: official logos are served directly in all shared shells; no CSS, analytics, business data or security-boundary change. See docs/testing/IMAGE_RECOVERY_20261219.md for evidence and authenticated acceptance limitation.


## BE-SHR-04/05 checkpoint (2026-12-19, incomplete)

Persisted unified discovery/acquisition integration is in source; not final acceptance. Hosted lifecycle preflight stopped on42501 migration-history permission denial; Supabase MCP unavailable. Approved SQL remains unapplied, transition write flag disabled. No privilege or record changes. Backend compile and frontend type/lint pass; cumulative/browser/security/concurrency acceptance remains outstanding. [Exact changes, risks and continuation](testing/SHARED_PLATFORM_IMPLEMENTATION_CHECKPOINT_20261219.md).

## Shared migration preflight (2026-12-20)

MCP connectivity restored to the approved project. Address archive migration20261219195149 applied and schema/grant postflight verified; do not replay the pending proposal. Lifecycle migration remains unapplied because post-link quantity, concurrent returns/refunds and linked-cancellation integrity are not established. Transition flag stays disabled; no role/Storage broadening. [Actual results and remaining acceptance](testing/SHARED_MIGRATION_PREFLIGHT_20261220.md).

## Public category cards (2026-12-20)

Shared outline CategoryCard and UUID/slug icon metadata cover232 existing categories. Four public marketplace landings reuse genuine public category/count APIs; unavailable is distinct from zero. No taxonomy, SQL, business rule, analytical method or Studio design changed. [Files, visual evidence and exact verification](testing/CATEGORY_CARD_REFINEMENT_20261220.md).

## Resumed shared-platform verification (2026-12-20)

Production build passes after the four RELAY editor route adapters gained the required Suspense boundary. No HAVEN workspace or analytical computation change. Additional controlled account/review layouts pass; live category acceptance remains incomplete after a final navigation timeout. Analytics8000 is healthy. Supabase MCP tools are absent; unchanged approved revised lifecycle SQL remains unapplied, address archival remains recorded applied, and authenticated lifecycle quantity/security/concurrency acceptance is unverified. No Git writes, role changes or migration replay. Evidence: docs/testing/SHARED_PLATFORM_FINAL_VERIFICATION_20261220.md.

## Hosted lifecycle application checkpoint (2026-12-20)

Supabase MCP restored to the approved project. Unchanged revised lifecycle SQL applied as20261220090634; canonical migration retained byte-for-byte. Address archive20261219195149 preserved/reverified. Catalog grants/RLS/constraints/triggers postflight passes; no runtime or Storage permission broadening. Runtime matrix blocked by MCP SET ROLE42501 and sandbox NU1301; outside-sandbox test execution was rejected, without workaround. Prepared rollback/fence tests are UNEXECUTED, authenticated acceptance unverified; lifecycle flag remains disabled and commit verdict NOT READY. Public discovery/auth-boundary acceptance passes23 read-only HTTP checks. Existing analytical calculations and marketplace designs unchanged. Current evidence: docs/testing/LIFECYCLE_HOSTED_ACCEPTANCE_20261220.md; manual gates: docs/testing/SHARED_AUTHENTICATED_ACCEPTANCE_CHECKLIST_20261220.md. Supersedes earlier missing-MCP/unapplied lifecycle status only.

## Shared account authenticated-defect corrections (2026-12-20)

Both approved migrations remain applied; no replay or new migration. Restricted-role lifecycle tests now pass47 assertions including8 competing-writer schedules, with verified fixture cleanup. Manual account failures exposed unauthorized direct handover-event SELECT in the shared read UNION; use the existing participant-scoped HAVEN reader, without changing grants or HAVEN functions. Actual acquisition errors were EMAXCONNSESSION at connection opening. API Database:MaxPoolSize now defaults8 (respects lower existing limits) against observed hosted15-session budget; specific capacity failures return503/Retry-After5, never zero data. Coordinate budgets across developer processes; no hosted quota increase. Read-model queries pass18 cases and Python returns real ready data. Scoped account CSS fixes marker-column text wrapping, controls, modal address confirmation and shared pagination;50 controlled screenshots now assert body/title width and card height. Not authenticated browser acceptance: photo/address persistence and lifecycle HTTP acceptance remain manual gates. Writes disabled; commit NOT READY. Full results/files/evidence: docs/testing/SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md. Original root concurrently -k links child lifetimes; do not restart one child without accounting for sibling cleanup, and do not duplicate current standalone listeners.

## System analytics corrective checkpoint — 20 December 2026

See [system analytics verification](testing/SYSTEM_ANALYTICS_VERIFICATION_20261220.md) in docs/testing for exact scope: restricted-role HAVEN readers corrected without grants; receipt versus handover evidence distinguished;174 Python tests and22 public/privacy HTTP checks passed. Authenticated browser acceptance, legacy RELAY/HAVEN public Insights integration and intermittent database TLS connectivity remain blockers. Lifecycle writes remain disabled; migrations were not replayed. Current services:3000/web8292,5000/API17168,8000/analytics14724.

## HAVEN card and analytics presentation follow-up — 20 December 2026

See docs/testing/HAVEN_PRESENTATION_CORRECTIONS_20261220.md. Native linked exchange event cards and public HAVEN cards preserve source routes; owner management actions remain independent. Organization analytics now owns scoped responsive methodology/quality styling. Approved Studio shell/sidebar and backend rules remain unchanged. Controlled five-width presentation/navigation and50 shared account layout captures passed; authenticated browser acceptance remains pending.

## Final pre-commit navbar checkpoint — 20 December 2026

See docs/testing/FINAL_PRECOMMIT_VERIFICATION_20261220.md. PublicShell uses scoped header-commerce.css and use-commerce-counts.ts: always-available heart/cart links, shared44px controls, current-account/revision-safe counters, complete-source totals and explicit unavailable counts. Existing authenticated services, variant/cart eligibility and business rules are unchanged.81 controlled navbar checks and25 live landing cases pass; authenticated persistence remains pending. Both migrations preserved; lifecycle writes remain disabled.

## Focused remaining-blocker resolution — 20 December 2026

See docs/testing/REMAINING_BLOCKERS_RESOLUTION_20261220.md. Two public legacy Insights routes now use existing authorized public readers and server-side Python summaries. No new private-table grants or database migration. API process pool cap is now4, idle lifetime30s; wrapped handshake deadlines are503 and client cancellations499, with no automatic mutation retry or TLS weakening. Public HTTP/numerical/controlled/live checks pass. Lead selected manual two-account acceptance; authenticated and lifecycle HTTP/UI results remain pending, writes disabled.

## HAVEN matching connection/chart recovery — 20 December 2026

Latest evidence: docs/testing/HAVEN_MATCHING_RECOVERY_20261220.md. Session-pool exhaustion and the Npgsql transaction-pool client-reset-batch incompatibility were reproduced separately. Current API uses the same restricted credentials through transaction pooling, cap4, prepared statements/multiplexing off and NoResetOnClose=true only in transaction mode. Actor settings remain transaction-local;8 pooled identity resets and31 rollback plus2 locking checks pass. No TLS/RLS/grant change or migration. Matching releases its DB lease before Python and uses existing matching-specific charts/scoped CSS with Retry. The lead manually confirms Matched Listings charts load. Remaining account/lifecycle authenticated acceptance stays pending; writes disabled.
## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## 2026-12-19 — FORGE–HAVEN Task 3

Existing publisher/solver Studio → HAVEN Contributions → actual completed assignment (or independent direct amount) → searchable public need → authoritative preview → explicit unpaid-intent confirmation → scoped history → existing separate Safepay checkout/verification. Existing workroom payment panel links the actual participant role/assignment. History, confirmation dates and analytical loading/empty/error states remain distinct. [Implementation, verification and manual acceptance](database/FORGE_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](../docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](../docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).


## 2026-12-20 - HAVEN need UI refinement

Need authoring now queues optional private documents before any save. Explicit Publish saves directly; optional Save draft remains separate. Partial upload retry retains the saved ID and remaining files. Need discovery, detail and dashboard presentation is scoped to existing HAVEN components. [Verification and coverage limits](testing/HAVEN_NEED_UI_REFINEMENT_20261220.md).


## 2026-12-20 - TROVE matched HAVEN needs UI

The TROVE Matched Needs tab has scoped card/filter/action presentation and independent matching/activity loading. Existing selected-opportunity, public need, product and contribution links are preserved. [Verification and limits](testing/TROVE_HAVEN_MATCHED_UI_20261220.md).


## 2026-12-20 - Community RELAY HAVEN acceptance

RELAY matched HAVEN needs now reuse the approved TROVE card/filter layout. Personal My Listings → HAVEN Contributions → Matched HAVEN Needs stays separate from professional Seller Center. Community organization cards open the listing; professional sponsorship actions remain available. [Evidence and coverage limits](testing/HAVEN_COMMUNITY_DEMO_ACCEPTANCE_20261220.md).


## 2026-12-20 - Contributor-safe HAVEN matching navigation

Community My Listings now provides View Matched HAVEN Needs for active/available personal listings. Public need details preserve an allowlisted contributor workspace/listing/opportunity and return to community, professional RELAY, TROVE or donor matching; organization management remains protected. API ownership/mode guards, notifications, matching scores, analytical formulas, records and payments are unchanged. [Root cause, changed files and verification](testing/HAVEN_COMMUNITY_MATCHING_NAVIGATION_20261220.md).


## 2026-12-20 — HAVEN premium presentation refinement

HAVEN matching cards resolve public catalogue metadata, retain server-owned relevance/eligibility and show structured requirement/quantity evidence. Contributor View Need/Donate Item workspace routing is preserved. Need progress distinguishes received and reserved quantities. See `testing/HAVEN_PREMIUM_UI_UX_REFINEMENT.md`.

## 2026-12-20 — final HAVEN acceptance

Completed donations are now selectable in the existing claim status filter. Handovers use readable branded labels and compact labelled references; impact filters/charts show RELAY while retaining `reuse` contracts and original geometry. Actual donor offer14 → recipient approval12 → receipt8, remainder cancellation and second receipt12 passed; five-width actual populated/empty analytics and contributor isolation were checked. See [the final evidence and coverage boundaries](testing/HAVEN_AUTONOMOUS_FINAL_ACCEPTANCE.md). Genuine sponsored/provider checkout remains a documented lead action.

### 2026-12-20 — requested HAVEN acceptance continuation

Continuation: Organization Contributions now mounts recipient content only after the existing OrganizationGate accepts a completed active profile. Ordinary donor/TROVE/RELAY/FORGE workspaces remain outside this gate. Sponsorship dialogs use labelled44px address controls, accessible titles and aligned quote totals; financial display labels retain original enum values.


### 2026-12-20 — Organization Studio analytical and interface correction

Organization Claims now mounts inside OrganizationGate; Claims/Contributions share KPI/filter/chart presentation. Need/matching analytical errors use friendly recovery messages; matching retry remains a read. [Evidence and screenshots](testing/ORG_STUDIO_ANALYTICS_UI_CORRECTION_20261220.md).

### 2026-12-20 — Sponsorship participation button correction

TROVE and professional RELAY sponsorship confirmation share HavenParticipationDialog, with quantity validation, fresh explicit consent, visible in-dialog failures, saving feedback and synchronous duplicate prevention. Successful saves reload persisted opportunities. See [targeted evidence](testing/HAVEN_SPONSORSHIP_PARTICIPATION_FIX_20261220.md).


### 2026-12-20 — Personal contribution history presentation

Personal donor history now groups financial, sponsored and physical records with scoped filters/cards and one heading. Duplicate history analytics were removed; existing analytical destinations remain. No API/payment flow changed. [Evidence](testing/HAVEN_PERSONAL_HISTORY_UI_20261220.md).


### 2026-12-20 — Organization sponsorship card presentation

Organization sponsorship cards now group status, quantity/delivery, history and styled actions. Existing delivery consent and cancellation handlers remain unchanged. [Evidence](testing/HAVEN_ORGANIZATION_SPONSOR_CARD_UI_20261220.md).


### 2026-12-21 - Shared address / HAVEN delivery consent correction

HAVEN recipient flow: Contributions > Review delivery consent > Add Delivery Address > Account Settings / Saved addresses > Save address > Return to delivery consent. The same sponsorship reopens; the recipient must select an eligible saved address and explicitly consent. Settings retains a separate preferences form. See [coverage and screenshots](testing/SHARED_ADDRESS_HAVEN_FIX_20261221.md).


### 2026-12-21 - Public HAVEN need detail presentation

Public need details retain Requirements / Fulfilment progress / Update history anchors and existing contributor-context routes. Contribution actions sit beside requirements on desktop and ahead of them on phone layouts. Styles are scoped to the public detail view. [Verification](testing/HAVEN_PUBLIC_NEED_UI_20261221.md).


### 2026-12-21 - HAVEN financial payment correction

Financial history distinguishes Awaiting payment / Payment pending / Payment verification required. The existing payment button displays Preparing checkout, prevents rapid duplicate submissions and shows row-specific errors. Unknown original outcomes cannot start another checkout; provider-return navigation still resolves the authorized contribution workspace. [Evidence](testing/HAVEN_FINANCIAL_PAYMENT_FINAL_CORRECTION.md).

## Shared/HAVEN content reconciliation - 2026-12-20

Both branch histories are preserved above. Later applied-migration evidence supersedes historical pending notes. Lifecycle mutations remain disabled; authenticated mutation acceptance is still pending. Current reconciliation and exact verification: [merge verification](testing/SHARED_HAVEN_MERGE_RESOLUTION_20261220.md).


## Shared geography / typed attributes implementation checkpoint — 21 December 2026

Work remains in progress on `feature/shared-location-attributes-ui`; no Git write. See
`docs/testing/LOCATION_ATTRIBUTES_CHECKPOINT_20261220.md` for completion boundaries.
Applied additive geography catalogue/index migrations20261220181825 and20261220191137;
149,680 validated places,249,693 aliases,149,680 provenance records,zero orphans,
seven regions. Two unresolved candidates quarantined;7,761 ambiguous-name groups not merged.
New reference structures deny direct browser-role access; restricted runtime reads public
catalogue metadata and existing owner/version transactions validate new location references.
No existing address/lifecycle migration replay. Lifecycle writes remain disabled.

Public URL scope uses `locationId`; SQL descendants and reviewed memberships filter before
pagination. Remote FORGE discovery remains eligible. Profile/need/resource/task/TROVE/RELAY
and saved-address geographic writes are being integrated into their existing handlers;
old clients preserve stored geographic IDs unless they explicitly replace/clear them.
Legacy text/IDs and order snapshots are retained, never automatically mapped from names.

Actual evidence:25 live restricted-runtime geographic/public-reader/analytics HTTP checks;
44 offline geography/unit/type checks; frontend typecheck; API build. Guest landing sizing
and category checks at five widths passed after waiting for real category data; screenshots
in ignored `tmp/geography-visual` include actual persisted public content. Authenticated
authoring/persistence and workspace visual acceptance have not been run for this change.
Latest source edits require fresh targeted checks; a passing earlier build is not final acceptance.

Typed metadata/persistence across all modes, matching normalization, remaining profile/store/
analytics consumers and comprehensive regression are unfinished. Report compiler maps all
23 TROVE/35 RELAY/40 FORGE headings to existing taxonomy, preserves aliases (`TVs`, `Research`)
and excludes common protected fields/schema recommendations.1,477 mapped category rows
include1,148 exact existing active definitions; two fabric measurements lack an unambiguous
existing child assignment. No typed-attribute metadata migration has yet been applied.
Choice sets are absent in existing1,272 hosted definitions; they must be implemented deliberately,
not falsely claimed as already constrained dropdowns. No readiness claim.

## Final shared-platform demonstration checkpoint — 2026-12-21

Public-profile geographic IDs resolve through the public catalogue with legacy/failure fallback. Seller charts retain filters, cancel stale requests and refresh on focus/listing changes; actual error/retry behavior passed. Private authoring/organization acceptance remains incomplete. Marketplace CSS/navigation preserved. [Evidence](testing/FINAL_SHARED_PLATFORM_ACCEPTANCE.md).


## Academic deployment preparation checkpoint — 2026-12-22

Vercel validates public HTTPS origins/public-key configuration during builds. Browser still calls API, never Python. TROVE CSV/XLSX reuses existing ExcelJS; literal export and real workbook regressions pass. Routes/layouts unchanged. [Guide/evidence](deployment/FINAL_DEPLOYMENT_GUIDE.md).


## Shared intelligence foundation — 24 December 2026

Root EngagementObserver reads the server enable flag (defaultfalse), then observes existing public card markers with IntersectionObserver. Only qualified visible cards, trusted detail activations, successful public detail markers and applicable community contacts enter a bounded retry-stable batch queue. Existing card classes/layouts and workspace styles are preserved. Existing daily RELAY view tracking is visible-detail-only and disabled server-side at shared activation. New shared charts/filters/insights have no disconnected production dashboard. `useIntelligence` aborts/ignores stale filtered responses. [Exact frontend contracts](data-science/MARKETPLACE_INTELLIGENCE_INTEGRATION_CONTRACTS.md); [five-width isolated acceptance and unavailable coverage](testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md). Approved migration20261224172243 and real restricted-role verification are complete; local persistence is enabled. Genuine Next Link activations are retained even though Next prevents native navigation; modified clicks are excluded. The bounded timeout is30s, with2stable-ID retries.18live browser flows, account identity/self-exclusion and refresh/restart persistence are recorded in the linked final report.

## TROVE Prompt02 — 25 December 2026

Shop Manager → TROVE → Analytics → Audience & Engagement. Existing guarded SellerWorkspace remains; shared analytical controls and abort/sequence loader consume one owner-authorized response. Native history updates section query state without refetching unchanged data. Product action/drill-down uses productId; private results never mount in public product details. Real zero/insufficient/error states and snapshot/history distinctions remain explicit. [Contract and limits](data-science/TROVE_COMMERCIAL_INTELLIGENCE.md).

## TROVE dashboard GUI refinement — 25 December 2026

The existing store overview adds direct catalogue, orders, audience and commercial-analytics shortcuts. The commercial page retains section URLs and query navigation; native keyboard-operable disclosure panels now group reporting filters and collection coverage. Metric definitions and reporting periods remain available in each card; unavailable comparisons remain explicit. Page-scoped CSS preserves the shared shell and other marketplaces. No API contract, calculation, authorization or persistence change. See the TROVE commercial verification report for current browser evidence.

SS1–SS3 refinement: seller identity/status/count cards use distinct presentation; TROVE observation/methodology disclosures group existing evidence into labeled sections. Native checkbox state, keyboard operation and analytical query contracts are unchanged. All styles are scoped to the existing TROVE pages.

TROVE product performance now uses responsive product rows rather than an eleven-column scrolling table. Four primary engagement measures stay visible; six secondary measures expand per product. Pagination defaults to5with5/10/20choices; search, sorting and owner-scoped drill-down remain unchanged.

At desktop widths the TROVE analytics pane suppresses its visible vertical scrollbar as requested, retaining native scrolling. The sidebar and other workspaces are unchanged.

TROVE pricing GUI: a visible product picker navigates the existing owner-scoped productId query. Selected product metadata, asking price, matched cohort count and comparable median are grouped above the range and matching criteria. Pricing state is independent of engagement activity; insufficient data has no fabricated numeric scale. The engagement-only collection notice is omitted on pricing; other sections retain it.

TROVE inventory stock overview now uses responsive five-row pages with search and stock/name/reservation/age sorting. Current sellable stock, reserved quantity, eligible net units and descriptive coverage stay visible; listing age, unchanged attention rules and variant stock expand via Stock details. The list consumes the existing globally filtered response directly, avoiding hidden audience-search state. Search accepts readable statuses (for example sold out). Default order is available stock descending;5/10/20page sizes and existing product-to-audience drill-down remain.


## Prompt03 RELAY resale intelligence - 25 December 2026

Shop Manager -> RELAY -> Seller Analytics -> Audience & Engagement; My Listings -> Listing Engagement for ordinary Community owners. Shared reporting controls and `useIntelligence` abort/sequence guards feed compact searchable/sortable 5/10/20 rows and owned listing drill-down. Mobile has a labeled section selector. Existing Professional Reports retains its separate legacy filters/metrics. Price Intelligence links to the existing exact-default benchmark, including owned drafts. No community checkout, offers, revenue or Professional eligibility is introduced. The source diagram remains browser -> authenticated ASP.NET -> private Python -> aggregate Recharts rendering.


## FORGE Skill & Opportunity Intelligence — Prompt04 (25 December 2026)

Publisher Studio → Audience & Engagement → /dashboard/tasks/publisher/analytics?section=audience; Solver Studio → Opportunity Intelligence → /dashboard/tasks/solver/analytics?section=opportunities. Existing operational/proposal/review/workroom/HAVEN navigation remains. Individual owned taskId drill-down uses backend authorization. Shared cancellation/sequence guards feed all charts from one selected snapshot; mobile section selector,5/10/20rows and local light/dark/system analytical surfaces are scoped to FORGE. No business-write handler or global theme rewrite. [Exact consolidated lead tests](testing/RELAY_FORGE_CONSOLIDATED_MANUAL_ACCEPTANCE.md).


## Semantic FORGE/main merge reconciliation — 25 December 2026

Reviewed and resolved 25 files / 30 hunks while preserving Prompt01–04, shared contracts, private ownership boundaries, two-reader FORGE backpressure, connection release and existing HAVEN. No migration, grant, credential, payment, deployment or Git write operation. Earlier reports and the 28-case RELAY/FORGE manual checklist remain preserved; lead sign-off remains pending. [Complete semantic inventory, fresh verification, limitations and merge handover](testing/FORGE_MAIN_MERGE_RESOLUTION_20261225.md). Runtime overlap acceptance remains limited by observed four-connection pool exhaustion; the linked handover distinguishes passed, partial, failed and unavailable checks.


## HAVEN intelligence Prompt05 — 26 December 2026

Organization Studio Analytics now hosts seven HAVEN analytical sections; sidebar Reach & Engagement and owned need management deep-link to `/dashboard/donations/analytics?section=audience&entityId=<owned UUID>`. The existing independent contributor Impact Analytics tab hosts the separate resource report; contextual seller/FORGE workspaces retain their scopes. Secondary filters expand, current snapshots are labelled separately from event periods, shared abort/sequence guards and a deadline prevent stale/unbounded UI. A Suspense boundary covers query-driven OrganizationShell navigation. Existing summaries load only when their disclosure opens. [Methods](data-science/HAVEN_RESOURCE_AND_SOCIAL_IMPACT_INTELLIGENCE.md); [manual instructions](testing/FINAL_MARKETPLACE_INTELLIGENCE_MANUAL_ACCEPTANCE.md).

## TROVE/RELAY report recovery — 26 December 2026

Existing report routes/layouts stay intact. TROVE dashboard/commercial and RELAY seller/model-specific service readers use bounded GET-only transient recovery, no-store, cancellation and a 30second transport deadline. Authorization/validation failures and writes are not retried; no fake zero or cached private response fallback. [Acceptance and limitations](testing/ANALYTICS_RELIABILITY_20261226.md).

Whole-load analytical deadlines include session lookup and JSON, retaining sequence guards and existing layouts. TROVE/RELAY report429 now asks the user to wait; it is never auto-retried.


## RELAY analytical GUI consistency — 26 December 2026

RELAY analytics changes only the section URL through native history, reusing the current authenticated report and filters. Data-filter changes still call the existing service. Store Settings retains /dashboard/reuse#reuse-shop-configuration, which now exposes an explicit Edit shop details dialog rather than an embedded disclosure form. [Actual checks, limits and manual steps](testing/RELAY_ANALYTICS_GUI_20261226.md).


## Marketplace workspace navigation refinement — 28 December 2026

Marketplace management navigation reuses a shared teal identity/header presentation. TROVE/RELAY read their existing owned store/logo, FORGE its existing profile/photo, HAVEN its owned organization name (no logo field), and Community/contributor pages their existing account profile/photo. Routes, role eligibility and analytical flow remain unchanged; seller/FORGE drawers add keyboard containment and focus return. [Sidebar handover](testing/WORKSPACE_SIDEBARS_20261228.md).


HAVEN local acceptance authentication is now reusable: owner-entered password is DPAPI-encrypted outside the repository with owner/SYSTEM-only ACL. The existing Python and browser login methods load it privately in memory; genuine API identity/organization ownership and two fresh browser sign-ins passed. No password reset, account creation, auth-policy change, cookie/token export or Git write occurred. Final sidebar evidence is recorded in the 28 December sidebar handover.


## Corrective theme restoration — 28 December 2026

Removed the unintended device-dark management navigation override and restored original TROVE tokens/proportions. Preserved identities, semantic icons, existing local analytical dark palettes and all domain contracts. Analytical appearance now persists through the existing panel selectors using a non-sensitive local preference. No API, schema, dataset, calculation, privilege or deployment change. This supersedes earlier sidebar dark-mode acceptance claims. [Evidence and verification](testing/THEME_RESTORATION_20261228.md).


## Non-functional boundary update — 29 December 2026

Registration/reset share the approved eight-character prospective validator; login is unchanged. Local-scope logout preserves other sessions. GeographicLink prefetch starts on pointer/keyboard intent; public location reads use bounded single-flight/LRU/TTL caching. Private auth responses remain no-store. Basic CSP restrictions are enforced, full script CSP is report-only. No UI theme/chart redesign. See testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md.


## Non-functional continuation checkpoint — 29 December 2026

Current verified continuation supersedes the initial non-functional handover: enforced production script nonce CSP; optional provider TOTP and recent-AMR account-security actions; actual JWT-policy fixtures; bounded account/reference read coalescing and owner-only media-signing batches; account/input-scoped Python result caching; safe telemetry and actual Npgsql pool observations; fail-closed local clamd adapter with simulated protocol coverage. Media and selected analytical handlers release read-only DB leases before external I/O; upload/mutation transaction boundaries remain unchanged.

The [final handover](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md), [96-point ledger](testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md), [247-control matrix](security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv), [performance measurements](performance/FINAL_PERFORMANCE_BENCHMARKS.md) and [read-only database audit](database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md) distinguish evidence from incomplete coverage. The explicit password minimum is8characters; existing login unchanged. No Git writes, migrations, provider settings, new payments, genuine record deletion or BFF activation. Production approval is not granted.

## Verified continuation flow - 30 December 2026

Root server route resolves location search parameters before rendering HomePage, avoiding whole-hero client suspension. Four public discovery sources publish progressively with at most2 in flight; the exact global date/mode/ID top4 derives from existing samples rather than a fifth federation. Mode-tab selection does not refetch all sources. Product/RELAY card and seller identity links use existing intent prefetch. Only first2 RELAY browse card images become eager/high priority; dimensions, image byte optimization, default lazy behavior elsewhere and CSS remain.

SellerRouteGuard obtains only version/completedAt through authenticated same-mode categories/status; full category authoring remains unchanged. Password interfaces keep shared8Unicode/72UTF8-byte policy and advisory accessibility controls. Normal Supabase cookie ownership stays unchanged; the BFF laboratory has its own origin/cookie and requires lead-approved rollout. Latest production content acceptance:10 routes/50 widths,3 existing accounts, both FORGE roles and HAVEN legacy disclosure, no failures. Details and caveats: testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md.


## Configuration 01 preservation - 30 December 2026

No UI, route, branding, authentication contract or browser credential ownership change. The native API database connection now verifies its server certificate; browser and Python service paths remain unchanged. Genuine existing-account/read/analytical verification is recorded in the Configuration01 report; this does not certify every domain mutation.


## Configuration 03 preservation - 30 December 2026

No route, component, theme, sidebar, pricing display or browser auth behavior was changed. No post-removal browser acceptance occurred because index removal is gated before execution. Lead-reported hosted settings do not establish genuine MFA or pricing acceptance. See database/CONFIGURATION_03_INDEXING_HANDOVER.md.


## Configurations 04/05 authentication preservation - 30 December 2026

Existing normal browser-to-API/JWT/Supabase flow remains; no global BFF rewrite or application-cookie change. Login/Google callbacks/profile synchronization, new-password validator/manager controls, optional security UI and four-mode shells are preserved. All credential adapters stay in scripts/tests, never imported into application bundles. Real3account/10workspace observations and current-session logout/switching are distinct from isolated password/MFA/rate-limit fixtures and unperformed genuine Google/MFA/recovery. See security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md.


## Configuration06 backup/recovery preparation - 30 December 2026

Configuration06 changes no UI/authentication/marketplace flow. Recovery must preserve existing callbacks/UUID ownership/private media and independently restore approved frontend configuration. No cookie/session export or source-theme change; isolated acceptance remains future work.

## Security hardening merge resolution - 30 December2026

Merge preserves incoming HAVEN/FORGE analytical navigation alongside persistent analytical appearance, deferred organization charts, workspace identity and keyboard/mobile drawer behavior. No shared CSS redesign or API contract change. Genuine read-only sidebar and production-CSP acceptance is in testing/SECURITY_HARDENING_MERGE_RESOLUTION.md.


## Configuration07 boundary — 30 December2026

No frontend routes, CSS, workspace/sidebar, forms, cookies or account-switching flows changed. Business data remains API-mediated; private media uses existing authorized proxies. The new backend revocation marker is not attached to live routes; no new frontend logout/global BFF path is activated. A future pilot must explicitly preserve local current-session logout and independent devices, and handle401/503 accurately. See docs/security/CONFIGURATION_07_SESSION_REVOCATION.md. UI/browser layout reacceptance is not claimed for an unchanged frontend.


## Configuration08 isolated transport — 31 December2026 PKT

Existing UI, forms, four-mode designs, sidebar and browser Supabase/Storage/payment transports unchanged. New default-off `/api/bff-pilot/*` Next route has separate HttpOnly session/flow handles and synchronizer CSRF. proxy.ts skips legacy getUser/refresh only for that new prefix, preventing duplicate provider verification and legacy-cookie modification. No normal consumer migrated. Actual pilot3account/multi-tab/switch/cache/media acceptance is separate from unavailable genuine Google/MFA/recovery/upload and visual rollout acceptance. Read security/CONFIGURATION_08_HTTPONLY_AND_BFF.md before expanding routes; cannot just mark legacy browser SDK cookies HttpOnly.


## Configuration08B — 31 December 2026 PKT

No frontend, CSS, chart, BFF, cookie or marketplace workflow changes. Existing web/API/analytics remain healthy. Scheduler-pause and telemetry changes are backend preparation only; no controlled refresh or service restart occurred.


### Configuration08B authorized independent-runtime continuation —31 December2026

The lead authorized graceful separation of the concurrently -k group. Web3000
PID23688 and analytics8000 PID19720 now survive API-only restart. A normal
scheduled API12988 cycle directly correlated PostgreSQL backend3981385 and lock
72006001/transaction05:38:08.221295Z; it committed in47.730s with227 commands.
Current API11704 logs one worker, scheduling explicitly paused. Read-only samples
over a full scheduler interval found no matching lock or stamp advance. All
general/DB health checks200 and approved HAVEN identity/ownership reads passed.
VerifyFull/session5432/pool4 retained. No refresh POST has been issued. Previous
orchestration-permission/unloaded-source blockers are superseded; explicit one-POST
approval and genuine isolated PostgreSQL equivalence remain outstanding. Snapshot
age grows beyond120s while paused, as designed; no freshness extension. See
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md for current evidence,
operational side effects and default-scheduler restoration. No acceptance totals
changed, Configuration06 backup still deferred, Configuration09 not started.


### Configuration08B final approved operational execution —31 December2026

Exactly one explicitly approved prepared-runner refresh POST returned200 in
87.979s; API11704/backend3984711 committed,229 measured client commands,
87.460s post-commit snapshot age and32.540s remaining freshness. No retry.
Protected counts, decisions, notification uniqueness and financial/sponsorship/
allocation canonical digests matched before, immediately after and after observation.

Normal scheduling is restored on independent API18936 (one worker/true);
web23688 and analytics19720 retained their identities; final general/DB health200.
The365.939s authenticated observation records all19 samples per endpoint:
matching13x200/6x503, analytics12x200/7x503; six worker cycles committed, recorded
acquisition failures/pool timeouts0. Overall PARTIAL; sustained120s freshness FAIL.
No semantics extension or clean-window resampling. Genuine isolated PostgreSQL
equivalence remains unverified; Configuration06 backup remains deferred.

Unexpected hosted history drift:83 before/immediately after POST,84 after the
window; new20261231060331 shared_account_theme_preference, actor unverified.
This agent performed no migration/DDL/history write; no repair attempted. Treat
environment isolation as PARTIAL and seek lead review. Exact current criteria,
all response samples, durations, metrics, digests and limitations:
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md. Previous waiting-
approval/paused-service notes are historical. No Git writes or Configuration09;
96/247 acceptance totals unchanged.


### Configuration09 upload and resource security —31 December2026

Existing clamd adapter reused, still default-off. Multipart filename/type/content/
size admission now runs even without scanning; two active upload requests and two
direct-object verifications, no waiting queues, bounded deadlines and actual-byte
validation. WebP dimensions and CSV formula-prefix escaping strengthened.
Backend build0 warnings/errors; UploadScanning55 isolated (including real ASP.NET
buffer cleanup, fake engine/Storage); SharedAccount50; Python23; frontend typecheck
pass/lint0 errors5 unchanged-file warnings; live12/12 negative/read-only checks.
No genuine engine/EICAR or durable quarantine acceptance. No private files sent
externally. Seven buckets private, shop bucket public, hosted limits/policies
unchanged. Current machine8072MiB total/941MiB available; installation not safe
against cited engine guidance. See CONFIGURATION_09_HANDOVER.md,
CONFIGURATION_09_RESOURCE_CAPACITY.md and CONFIGURATION_09_MALWARE_SCANNING.md
under docs/security. No status promotion:96 totals23/71/2;247 totals5/2/174/35/31.
Full requirement bodies preserved. No evaluator/freshness changes or additional
refresh; backup/global security activations remain deferred. Stop at09.


### 2026-12-31 — Configuration09 controlled merge checkpoint

Resolved 27 conflicted files / 51 hunks against both branches and ancestor; preserved marketplace implementations and Configuration01–09 security contracts. Original 96/247 classifications are unchanged. Hosted theme migration 20261231060331 exists but is absent from both inspected branch trees; no history repair performed. See [controlled merge handover](testing/CONFIGURATION_09_MERGE_RESOLUTION.md) for per-file decisions, tests, service observations and limitations. No Git writes or Configuration10 work.


### Configuration10 — 31 December 2026

Next development request URLs, Server Function arguments and browser-console forwarding are no longer copied to terminal logs. This affects diagnostic output only; UI, routes, authentication and production CSP behavior are preserved. [Operational contracts and limitations](security/MONITORING_BACKUP_AND_RETENTION.md#configuration10--31-december-2026).

Configuration10 also normalizes existing authentication callback and account-security console events to UTC JSON metadata without changing authentication behavior.

### Configuration12 source binding — 1 January2027

Frontend business flows/UI/formulas were not changed. Live main61b1708d has the same
marketplace/auth/analytics blobs as local8c50174 except the documented API worker/
startup observations and generated Next types; accepted documentation was partly
lost during prior integration. Exact source/CI tree proof and lead-prepared recovery:
[Configuration12 final integration/release gates](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12--final-integration-and-release-gates--1-january-2027). Do not interpret healthy routes as full workflow/production acceptance.

### Configuration12A — 1 January2027

No frontend implementation or CSS changed. Existing PNG consumers and alt text
remain in the TROVE browse and seller dashboard components. Genuine before/after
checks at1440/768/390px passed with decoded images and no page overflow. The
rating PNG renderer component is currently not mounted by product-details, which
uses completeness only; the seller order-value histogram is returned/typed but
not mounted by its panel. Both response contracts remain tested and were decoded
in an explicitly isolated browser gallery; this is not live-page acceptance.
Existing [full handover](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12a--integration-repair-and-pillow-independent-rendering--1-january-2027).
