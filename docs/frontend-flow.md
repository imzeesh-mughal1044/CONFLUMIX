# CONFLUMIX Frontend Flow

## 2026-12-12 finalized FORGE role navigation

Marketplace actions and role management now use separate presentation policies over the unchanged persisted backend completion state. Landing order is always solver/browse then publisher/post. My Dashboard is hidden for guests, no completed role, loading or error; otherwise it includes only completed Publisher Studio then Solver Studio. No Browse/Post/Posted Tasks/My Proposals entries appear in the dropdown. Existing Studio sidebars, routes and business functionality are untouched. [Final testing criteria](testing/FORGE_FINAL_COMPREHENSIVE_TESTING_CRITERIA.md) and [correction evidence](testing/FORGE_FINAL_ROLE_NAVIGATION_20261212.md).

## 2026-12-12 final FORGE Studio presentation cleanup

Removed the redundant horizontal personal-dashboard row from all four production Studio render sites. Publisher task management is labelled Publisher Studio / Manage Tasks; Solver Studio / My Proposals is retained. Existing sidebar, routes, filters, API calls and charts remain. Corrected submission checkbox/file styling by excluding those input types from full-width text-field rules. A reproduced cached 256px logo optimizer response was entirely zero-filled despite HTTP 200; the existing shared logo now uses its valid original PNG directly on FORGE routes only. No business/backend/database changes. [Exact files and verification](testing/FORGE_STUDIO_UI_CLEANUP_20261212.md).

## 2026-12-12 role-aware FORGE navigation correction

The landing hero and authenticated desktop/mobile navbar now derive their two destinations from existing persisted publisher/solver completion. New `forge-navigation-policy.ts` and `forge-navigation-state.tsx` share the backend profile projection through PublicShell; `forge-landing-actions.tsx` renders the hero/contextual CTA. Successful profile saves invalidate navigation; loading/error/session-change guards prevent incorrect role links. The navbar omits My Posted Tasks/My Proposals while existing Studio sidebars/routes retain them. No backend/database/auth implementation or analytical formula changed. See [navigation verification](testing/FORGE_ROLE_NAVIGATION_20261212.md).

## 2026-12-12 FORGE Studio and confirmation flow

FORGE landing -> Publisher Studio (`/dashboard/tasks/publisher`) or Solver Studio (`/dashboard/tasks/solver`). Both are accessible to the same account, independently of seller eligibility. Profile routes prefill shared identity and return to the intended authoring/proposal route. Existing posted/proposal/workroom routes sit in the persistent Studio layout with a Suspense boundary for query navigation. Offered-price agreement or negotiated range -> publisher final offer -> solver confirmation -> assignment. No workroom before final agreement. Completion collects mandatory publisher rating; solver feedback is optional; valid FORGE feedback publishes directly. Existing shared ReviewsPage is reused under both studio review routes. Account Overview displays persisted FORGE feedback counts. No second global navbar or notification center.

Production build/typecheck and markup/HTTP regressions passed. Actual signed-in desktop/mobile acceptance remains open because browser initialization failed; see [verification steps](database/FORGE_APPROVED_ENHANCEMENT_20261212.md).

Final navigation scope (2026-12-11): authenticated /tasks and /dashboard/tasks
pages expose My Dashboard inside the existing PublicShell header/drawer, linking
to both Posted Tasks and Proposals regardless of seller status or prior activity.
Path boundaries isolate TROVE/RELAY/HAVEN and guests. Existing TaskDashboardNav
provides link data and nested active-state logic. Contextual Manage/Assignment
shortcuts and earlier feedback/workroom/chart behaviour remain. Unapproved
interrupted Account Overview feedback additions are removed and backed up locally;
review moderation/publication remains outside this lead-approved navigation fix.

USER-08/TSM-10 received-feedback follow-up (2026-12-11): existing account review
tabs now fetch real FORGE received/submitted/eligible task records with scoped
counts, pagination, loading/error/retry/focus states and stale-response protection.
The old hardcoded zero-count placeholder is removed for FORGE only; unsupported
marketplace review integrations are explicitly described as unavailable. Completed
workrooms show received and own feedback near the top, author/time and moderation
status; submitted feedback cannot be resubmitted. A received pending review shows
an awaiting-moderation explanation but never unpublished body/rating. Submission
success explicitly explains publication. No new notification center or auth flow.

Workroom acceptance follow-up (2026-12-11): the first main-column panel is
Progress updates and collaboration. Owner and selected solver can coordinate
through the same participant-authorized persisted note operation; recent notes
and full Work History are chronological, with escaped content, author and time.
Download controls explicitly name the file and retain their list after failure.
The authenticated API Blob is saved with metadata filename/MIME and a DOM-attached
anchor, followed by delayed object-URL revocation. Retryable storage failures,
missing objects, sign-in expiry and forbidden reads remain errors, not empty lists.
No direct private Storage URL or privileged credential is sent to the browser.
Actual authenticated download and rendered desktop/mobile acceptance is pending.

Manual acceptance fix (2026-12-11): Progress updates/files are prominent at the
top of the workroom, with status-card anchors and recent persisted author/time/
content previews. Solver and publisher collaboration eligibility derives from
the active assignment. My Proposals analytics waits for its existing session
check; retry/focus refresh, abort protection, response validation and always-
mounted responsive chart frames distinguish loading/error/empty/populated states.
The publisher Chart re-export remains compatible. No authentication code changed.

Hosted checkpoint (2026-12-11): FORGE execution/reference migrations are now
deployed and aligned to local versions 20261211084837/20261211084847. Existing
assignment routes can use the candidate API without browser-local reconstruction.
Actual rendered/authenticated tests are still blocked by browser tool startup;
HTTP and database checks do not certify visual layout or private participant UI.

2026-12-11 follow-up: TSM-10 feedback input matches the hosted shared review
limit (2000 characters). Candidate workroom pages retain existing styling;
rendered browser acceptance remains blocked by browser tool initialization.
Main `d0819f3` has shared persisted notification page/header code that is not yet
integrated here. Preserve it during lead integration and test existing null-mode
FORGE notices as well as new notices. See [delivery checklist](database/BE_TSM_06_08_DELIVERY_REPORT.md).

## FORGE persistent execution/analytics candidate - 2026-12-11

TSM-10 `/dashboard/tasks/work/[taskId]`, TSM-11 `/dashboard/tasks/work/[taskId]/submit` and TSM-12 `/dashboard/tasks/work/[taskId]/history` retain their page shells and now call `task-execution-api.ts` -> authenticated ASP.NET workroom routes. Author/selected-solver identity and permissions come from the backend assignment, not email/name/localStorage. Existing historical assignments require no recreation; schema deployment is a prerequisite. Progress, private files, review and lifecycle decisions remain within the task workspace. Earlier browser-local service functions remain only for legacy prototype consumers, not these three route targets.

TSM-08/09 use `ProposalAnalyticsPanel` for authorized persisted proposal summaries. DS-04 `/insights/tasks` now renders `TaskMarketplaceAnalytics` -> typed `task-analytics-api.ts` -> C# extraction -> private FastAPI. Shared chart/typography/layout conventions are retained, with scoped statistical/file styles in forge.css. Publisher charts and discovery remain. Shared notification list/bell still require Zeeshan's persisted retrieval integration; no separate FORGE inbox was added. See [group verification](database/BE_TSM_06_VERIFICATION.md).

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
# BE-NPM-03 — TROVE product authoring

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


## FORGE final audit ? 12?13 December 2026

Landing uses persisted role completion: guest/new = Browse Tasks then Post a Task; publisher = Browse Tasks then Publisher Studio; solver = Solver Studio then Post a Task; both = Solver Studio then Publisher Studio. My Dashboard is hidden without a completed role and contains completed Publisher Studio then Solver Studio only. Existing Studio sidebars retain operational routes; no exclusive account-role switch or seller activation is introduced. Controlled role/save/focus/session tests passed; authenticated browser acceptance is blocked, not inferred.

Proposal form and manual final-price selection now call `lib/forge-pricing.ts` before requests because HTML attributes alone do not protect `noValidate`/manual-action flows. Offered mode ignores unused stale range input; range validates positive two-decimal amounts and L <= W <= U; final P must lie inside submitted bounds. Existing error rendering is reused. Seven currency renderers preserve stored cents. API validation/transactions remain authoritative. Four frontend regression scripts, typecheck, lint (five existing warnings) and matching-source isolated production build passed. See the final delivery report for full evidence and open visual/browser acceptance.

## FORGE pending DS completion - 13 December 2026

DS-04 retains its original skill/ratio table and adds grouped demand versus declared-profile bars with legends, focusable tooltips and exact values. Copy distinguishes filtered task demand from current platform-wide eligible profile declarations; no claims of live workforce availability. Task-scoped TSM-09 Review Proposals renders original offered/requested/minimum/preferred/maximum/latest negotiated/assignment-agreed series by currency/basis. My Proposals remains unchanged. Missing amounts remain absent, not zero or inferred. Shared SVG/table chart scrolls inside its container. All controlled states, 41 targeted assertions, existing frontend regression scripts, typecheck/lint/build passed. Real authenticated visual/mobile acceptance remains blocked by browser initialization.
