# CONFLUMIX - Repository Structure

> **Configuration12,1January2027:** Existing four-mode architecture is preserved. All58PRs are merged, but actual main has narrow observability/documentation regressions; source/ancestry/test binding and the exact lead-controlled plan are in [Configuration12 final integration/release gates](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12--final-integration-and-release-gates--1-january-2027). No application files added or rewritten in12.

## Configuration11A isolated matching preparation — 1 January2027

`tests/backend/PostgresIsolation.cs` gates the new `HavenMatching.Postgres.Tests`
baseline runner and existing `SharedLifecycle.Tests` to a marked, restricted,
loopback-only PostgreSQL17 synthetic database. No hosted credential fallback or
application evaluator change. `tests/integration/haven_matching_isolated_fixtures.json`
is the pending seed/scenario specification, not an executed database fixture.
Setup/commands: [development guide](DEVELOPMENT.md#isolated-postgresql-acceptance-configuration11a).
Acceptance remains blocked by isolated provisioning; see the existing handover.

## BE-DON-01 Organization Studio (2026-12-18)

BE-DON-01 is applied and accepted for the current organization-only scope. `HavenOrganizationEndpoints.cs`, `HavenProfileRules.cs`, `HavenAnalyticsSource.cs`, the organization components/service and `services/analytics/src/haven.py` implement profiles, private documents, Studio and DON-12 B.2. Canonical migration: `supabase/migrations/20261218054915_haven_organization_profiles.sql`. Real API/browser persistence, private file isolation, runtime RLS and controlled analytics tests passed; temporary fixtures were removed. [Contract and evidence](database/BE_DON_01_VERIFICATION.md).

## Shared notification/navigation integration (2026-12-17)

`NotificationEndpoints.cs` now supports persistent seen/read state and bounded ID-batch acknowledgement. `services/notifications.ts` owns the account-scoped shared snapshot; `services/shared-navigation.ts` owns route/context definitions. PublicShell supplies global, contextual and personal navigation. [Verification](database/SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md) and [140-route matrix](SHARED_NAVIGATION_ROUTE_MATRIX.md).

## BE-RUS-09 seller analytics (2026-12-14)

`ReuseListingEndpoints.Analytics` sends bounded seller-owned listing, negotiation, completed transaction, saved-item and recorded-refund observations to `reuse_seller.py` and `reuse_seller_advanced.py`. The detailed Seller Center page renders separate Sales, Inventory, Negotiations, Engagement, Products and Reuse sections. See [verification](database/BE_RUS_09_VERIFICATION.md) for implemented formulas and absent event sources.

## RELAY checkout and seller orders (2026-12-14)

`apps/api/ReuseCheckoutEndpoints.cs` supports read-only direct listing quotes and atomic direct order confirmation alongside accepted-offer reservation checkout. `apps/web/src/components/reuse/reuse-detail-page.tsx` separates Buy Now, Reserve and Negotiate; `reuse-checkout-page.tsx` handles both checkout modes. `reuse-orders-page.tsx` shares TROVE order layout patterns. No migration was required. [Evidence](database/BE_RUS_07_VERIFICATION.md).

## RELAY fulfillment presentation (2026-12-13)

`components/reuse/reuse-shipment-panel.tsx` is the shared seller-action and buyer-progress component for RELAY order detail and dedicated tracking pages. `ReuseShipmentEndpoints.cs` reads the Safepay-created shipment estimate and links seller milestone notifications to buyer tracking. No schema or new service was added. [Evidence](database/BE_RUS_07_VERIFICATION.md).

## Professional RELAY checkout correction (2026-12-13)

`ReuseCheckoutEndpoints`, `ReuseReservationEndpoints` and `ReuseOfferEndpoints` now enforce delivery and seller shipping/payment setup before new professional purchases. `ReuseListingEndpoints` validates new publication and provides a scoped commercial-settings repair action for older active/reserved listings. The existing `TroveShippingEndpoints` and shared `TroveShippingPage` serve RELAY seller settings. The RELAY checkout and management components present eligible COD/Safepay choices and seller setup actions. No migration or separate payment engine was added. [Evidence](database/BE_RUS_06_VERIFICATION.md).

## Shared notifications (2026-12-12)

`apps/api/NotificationEndpoints.cs` serves recipient-scoped private notifications across modes. `apps/web/src/services/notifications.ts` supplies a shared unread polling snapshot to the header and Seller Center; `components/account/notification-bell.tsx` and `notifications-page.tsx` render persisted records. Historical FORGE null-mode records are classified on read. [Contract and verification](database/SHARED_NOTIFICATION_HANDOVER.md).

## RELAY seller dashboard analytics (2026-12-12)

`apps/api/ReuseListingEndpoints.cs` now forwards bounded, owner-scoped RELAY listing observations to `services/analytics/src/reuse_seller.py` through the existing internal analytics gateway. `apps/web/src/components/reuse/reuse-analytics-panel.tsx` and `services/reuse-seller-analytics.ts` are shared by the RELAY dashboard and its dedicated analytics route. No schema migration or chart dependency was added. [Evidence](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-03 seller listing management (2026-12-12)

`apps/api/ReuseListingEndpoints.cs` now provides seller-scoped management retrieval and status actions over existing private RELAY tables. `apps/web/src/services/reuse-listing-api.ts` maps the typed response; `components/reuse/manage-reuse-listings.tsx` and `reuse-seller-dashboard.tsx` render the seller workspace. No migration was required. [Verification](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-01 additions (2026-12-11)

`apps/api/SellerCategoryEndpoints.cs` serves both TROVE and RELAY category configuration through one mode-aware implementation; `SellerShopEndpoints.cs` adds account-scoped marketplace participation reads and second-mode activation. `apps/web/src/components/seller/category-configuration-page.tsx` is the shared typed editor, used by the existing RELAY category route. `supabase/migrations/20261211123446_be_rus_01_category_configuration.sql` enables the shared private configuration table for RELAY. [Verification and limits](database/BE_RUS_01_VERIFICATION.md).

## BE-NPM-10 additions (2026-12-11)

`apps/api/TroveSellerInsightsEndpoints.cs` is the private, seller-scoped analytical source boundary. `services/analytics/src/seller_insights.py` calculates descriptive TROVE measures and `tests/test_seller_insights.py` checks representative cases. `apps/web/src/services/trove-seller-insights.ts` is the typed authenticated browser client; the existing New Product Insights page now renders its response. [Verification and limits](database/BE_NPM_10_VERIFICATION.md).

## BE-NPM-08 additions (2026-12-09)

`docs/database/CONFLUMIX_PAYMENTS_HANDOVER.md` records the private shared
payment schema and extension boundary for RELAY, FORGE and HAVEN; it adds no
other-mode payment workflow.

`apps/api/TroveCartEndpoints.cs`, `TroveCheckoutEndpoints.cs` and
`TroveOrderEndpoints.cs` handle authenticated TROVE purchase records.
`SafepaySandboxClient.cs`, `SafepayWebhookEndpoints.cs` and
`SafepayEventWorker.cs` contain the sandbox provider boundary and verified
webhook processing. `apps/web/src/services/trove-commerce-api.ts` is the
typed buyer/seller API client; cart, checkout, result and seller order
components use it. `services/analytics/src/order_analysis.py` computes NPM-14
statistics. `supabase/migrations/20261209143919_be_npm_08_checkout_payments.sql`
is applied to the hosted project; it adds private shared payment, sandbox
attempt/event tables and order checkout fields. `scripts/safepay_webhook_proxy.py`
is an optional local webhook-only forwarding aid.

`tests/backend/ForgeNotificationChecks` provides read-only FORGE notification reference/recipient/source/duplicate preflight and postflight, using existing local API configuration. Migration completion remains blocked on approved maintainer access; the local two-type seed is unchanged. Deployment decision rules and acceptance matrix are recorded in [notification verification](database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

FORGE notification investigation (2026-12-10): receipt/selection records exist in `app.notification`, but the shared page/bell still use browser-local `services/notifications.ts` and there is no shared retrieval API. `TaskProposalEndpoints.RejectOtherPendingProposals` now generates guarded rejection notices from rows changed during selection. Reference-data deployment and shared API/page integration require Zeeshan's coordination; see [notification evidence and handoff](database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

BE-TSM-05 assignment inspection (2026-12-10): proposal acceptance, solver identity and assignment were verified in hosted records. `/dashboard/tasks/work/[taskId]` still delegates to `TaskWorkroomPage` and browser-local `services/task-workroom.ts`; persisted workroom integration remains BE-TSM-06. See [assignment evidence](database/BE_TSM_05_ASSIGNMENT_VERIFICATION.md).

BE-NPM-07 adds `apps/api/TroveDiscoveryEndpoints.cs` for public bounded search,
taxonomy and facets, and `tests/integration/be_npm_07_public.ps1` for read-only
hosted-data acceptance. Public route adapters use `src/services/public-product-api.ts`.

> Current-source reference. This document describes the repository layout as it exists now. For product/implementation status, see `CONTEXT.md` and `workflow.md`; for setup, see `docs/DEVELOPMENT.md`.

BE-RUS-04 adds `apps/api/ReuseDiscoveryEndpoints.cs` and `ReuseSavedEndpoints.cs`, `apps/web/src/services/public-reuse-api.ts`, and `services/analytics/src/reuse_browse.py`; these extend the existing public RELAY routes and private saved-item table. [Verification](database/BE_RUS_04_VERIFICATION.md).

## Root

```text
CONFLUMIX/
├── apps/
│   ├── web/                  # Next.js frontend (App Router, TypeScript, Tailwind)
│   └── api/                  # ASP.NET Core Web API (.NET 10, minimal API)
├── services/
│   └── analytics/            # Python FastAPI analytics service
├── supabase/
│   ├── migrations/           # SQL migrations (version-controlled)
│   ├── config.jsonc          # Portable Supabase CLI config
│   ├── seed.sql              # Seed script (review before use)
│   └── README.md
├── docs/                     # Project documentation
├── tests/
│   ├── frontend/             # Browser/frontend test scripts
│   ├── backend/              # Backend test placeholder
│   └── analytics/            # Analytics test placeholder
├── scripts/                  # Maintenance/utility scripts
├── .github/                  # Issue templates and workflow placeholders
├── AGENTS.md                 # Agent operating instructions
├── CONTEXT.md                # Project context and implementation inventory
├── README.md                 # Project overview and local setup summary
├── workflow.md               # Chronological implementation/status journal
├── package.json              # Root workspace metadata/scripts
└── .gitignore
```

Generated/local-only artifacts may exist (not source of truth): `apps/web/node_modules/`, `apps/web/.next/`, `apps/web/.env.local`, `apps/api/bin/`, `apps/api/obj/`, `services/analytics/.venv/`, `services/analytics/.pytest_cache/`, `supabase/.temp/`.

The root `global-error.tsx` imports its own global styles because it replaces the root layout when active. The TROVE quality-check component is under `apps/web/src/components/products/`.

## `apps/web/` (Frontend)

```text
apps/web/
├── public/                   # Static assets (including brand images)
├── src/
│   ├── app/                  # Next.js App Router routes/layouts
│   ├── components/           # UI components (shared + mode-specific)
│   ├── data/                 # Fixtures/browser-prototype data
│   ├── lib/                  # Auth/API/Supabase helpers
│   ├── services/             # Typed browser-side service boundaries
│   └── types/                # Domain TypeScript types
├── .env.example              # Public env template (no secrets)
├── AGENTS.md                 # Next.js/local frontend agent instructions
├── next.config.ts
├── package.json
└── tsconfig.json
```

### Frontend route areas (`apps/web/src/app/`)

| Area | Route prefix | Purpose |
|---|---|---|
| Public/auth | `/`, `/auth/*`, `/access-denied`, `/api/development-session` | Landing, auth flows, access handling, local dev session route |
| Shared account | `/dashboard`, `/account/*`, `/users/[userId]` | Personal dashboard, profile/activity/orders/reviews/saved/settings/verification, public profile |
| TROVE (New Product) | `/new-products/*`, `/stores/[storeId]`, `/dashboard/new-products/*`, `/dashboard/seller-center/*` | Browse/detail/sell flows, storefront, seller setup/categories, seller workspace |
| RELAY (Reuse) | `/reuse/*`, `/dashboard/reuse/*`, `/dashboard/seller-center/reuse/*` | Reuse browse/detail/offer/handover flows, seller dashboard/listings/analytics |
| FORGE (Tasks) | `/tasks/*`, `/dashboard/tasks/*` | Task discovery/posting/proposals/workroom/history |
| HAVEN (Donations) | `/donations/*`, `/dashboard/donations/*` | Needs/resources/claims/matching/handover management |
| Shared discovery/insights | `/discover`, `/marketplace`, `/search`, `/insights/*` | Cross-mode discovery/search and insight pages |
| Admin | `/admin/*` | Admin UI screens (frontend only; not server governance proof) |
| Legal/system | `/privacy`, `/terms`, `/__system-error-test` | Static/legal and system test routes |

### Frontend support modules

| Path | Responsibility |
|---|---|
| `src/components/` | Page/feature components (`account`, `admin`, `products`, `seller`, `store`, `reuse`, `tasks`, `donations`, `insights`, `layout`, `system`, etc.) |
| `src/services/` | Typed client/service boundary used by UI; currently includes browser-local prototype services and API-backed seller/auth calls where implemented |
| `src/lib/` | Supabase/auth/API helpers (`auth.ts`, `auth-api.ts`, `seller-api.ts`, `supabase/*`) |
| `src/data/` | Local fixtures/catalogue data used by prototype flows |
| `src/types/` | Domain contracts/types shared across UI/services |

## `apps/api/` (Backend)

```text
apps/api/
├── Program.cs                        # Minimal API host, CORS, endpoint mapping
├── AuthEndpoints.cs                  # Auth/profile-related endpoints
├── SellerOnboardingEndpoints.cs      # Seller onboarding draft/submit/status endpoints
├── SellerShopEndpoints.cs            # Seller shop/section/media endpoints
├── SellerReviewEndpoints.cs          # Restricted seller review endpoints
├── SellerCategoryEndpoints.cs        # Seller category configuration endpoints
├── TroveAnalyticsEndpoints.cs        # TROVE analytics-facing endpoints
├── ProfileStore.cs                   # Profile persistence/store logic
├── SellerDocumentVerifier.cs         # Seller document verification helper
├── SupabaseOptions.cs                # Supabase config options
├── AnalyticsOptions.cs               # Analytics service config options
├── appsettings.json                  # Base config (no secrets)
├── appsettings.Development.example.json
├── .env.example
└── Conflumix.Api.csproj
```

Current state: real endpoint files exist for auth/profile, seller onboarding/shop/review/category, and TROVE analytics integration points, but the API is still not a complete domain backend (no full marketplace domain coverage, no complete authz/policy layer, no applied migration pipeline owned here).

## `services/analytics/` (Analytics)

```text
services/analytics/
├── src/
│   ├── main.py               # FastAPI app entry
│   ├── trove.py              # TROVE analytics logic
│   └── seller_dashboard.py   # Seller dashboard analytics logic
├── tests/ or test files      # Pytest-based tests (where present)
├── requirements.txt
├── requirements-dev.txt
├── .env.example
└── README.md
```

Current state: FastAPI service with TROVE/seller-dashboard analytics modules; not a full cross-mode production analytics platform.

## `supabase/`

```text
supabase/
├── migrations/               # Ordered SQL migrations (reference/proposed/applied-by-workflow history)
├── config.jsonc              # CLI config (no secrets)
├── roles_and_grants.owner-only.sql
├── seed.sql
└── README.md
```

`supabase/.temp/` contains local CLI/link metadata and is ignored.

## `docs/`

| Path | Purpose |
|---|---|
| `docs/DEVELOPMENT.md` | Windows/PowerShell setup and portability rules |
| `docs/structure.md` | This structure reference |
| `docs/frontend-flow.md` | Frontend route/module flow (see companion doc) |
| `docs/backend-flow.md` | Backend/API/analytics/data flow (see companion doc) |
| `apps/api/TroveProductEndpoints.cs` | BE-NPM-03 authenticated TROVE draft, edit, media, quality and publication API |
| `apps/api/TrovePublicProductEndpoints.cs` | Published-only catalogue/storefront reads and guarded public image delivery |
| `apps/api/TroveTransferEndpoints.cs` | BE-NPM-05 owner-scoped import validation/execution and export |
| `services/analytics/src/import_quality.py` | NPM-12 descriptive dataset-quality analysis, without operational imputation |
| `supabase/migrations/20261208182054_be_npm_05_import_drafts.sql` | Hosted BE-NPM-05 nullable private-draft schema, version `20261208182054` |
| `tests/integration/be_npm_05_readonly.py` | Authenticated read-only import, bulk-preview, history, and export checks using sibling demo CSV fixtures |
| `apps/web/src/services/product-api.ts` | Authenticated product persistence, category resolution and private-media integration |
| `apps/web/src/services/public-product-api.ts`, `apps/web/src/components/seller/seller-products-live.tsx` | Public product adapter and owner-scoped seller listing view |
| `supabase/migrations/20261207042923_be_npm_03_product_listing_integration.sql` | Product category ownership, typed attribute values and private product-media Storage |
| `docs/requirements/PRD.md` | Product requirements baseline |
| `docs/TRD.md` | Technical requirements draft |
| `docs/UI/UX_brief.md` | UI/UX design brief |
| `docs/database/` | Database design notes/migration plan |
| `docs/data-science/` | Data science checklist/materials |
| `docs/security/` | Security tracker/notes |
| `docs/api/`, `docs/architecture/`, `docs/diagrams/`, `docs/project-management/`, `docs/testing/` | Supporting/placeholder documentation areas |

## Boundaries

BE-NPM-06 additions: `apps/api/TrovePromotionEndpoints.cs` (seller-scoped promotion lifecycle and analytics gateway), `apps/web/src/services/promotion-api.ts`, `apps/web/src/components/seller/promotion-management-page.tsx` and `promotion-analytics-panel.tsx`, `services/analytics/src/promotion_analytics.py`, and [promotion database note](database/BE_NPM_06_PROMOTIONS.md).

- Frontend owns UI and client interaction; backend must own business rules, authz, and persistence when implemented.
- Analytics is a separate Python service; frontend must not use it as a backend substitute.
- Do not commit secrets or populated `.env` files.
- Keep the four marketplace modes unified inside one platform.

## BE-NPM-08 refinement (2026-12-10)
`apps/api` now includes owner-scoped address, notification, TROVE shipping, saved-product, checkout, and shipment endpoints. `app.store_shipping_policy`, `app.shipment`, and `app.shipment_event` are hosted via migration `20261210180000_be_npm_08_fulfillment_notifications.sql`. The implementation and limits are in [BE_NPM_08_REFINEMENT.md](database/BE_NPM_08_REFINEMENT.md).

## BE-NPM-09 post-purchase slice (2026-12-11)
`apps/api/TroveReviewEndpoints.cs` and `TroveReturnEndpoints.cs` use existing order, item, shipment, shared review, return and notification records; `TroveAnalyticsEndpoints.cs` forwards bounded seller-scoped return observations. `services/analytics/src/return_analysis.py` calculates descriptive NPM-15 measures. Web integrations live in `components/account/trove-reviews-page.tsx`, `components/products/trove-product-reviews.tsx`, and seller `trove-feedback-page.tsx`/`trove-returns-insights-page.tsx`; routes are `/account/reviews`, `/dashboard/new-products/reviews` and `/dashboard/new-products/returns`. See [BE-NPM-09 verification](database/BE_NPM_09_VERIFICATION.md).
2026-12-11: `apps/api/TroveOrderOperationsEndpoints.cs` owns TROVE cancellation, seller archive/restore and offline COD refund recording; `TroveReturnPolicy.cs` centralizes the seven-day request window. `supabase/migrations/20261211062513_trove_operational_refinement.sql` adds private archival, return receipt/disposition and refund obligation records. Seller products/orders and buyer tracking/reviews use the existing shared layouts and API services. Details and limits: [TROVE operational refinement](database/TROVE_OPERATIONAL_REFINEMENT.md).

## FORGE integration restoration — 2026-12-10

- PR #16 left the established FORGE endpoint mappers out of `apps/api/Program.cs`. Restored task authoring, attachments, publisher management, discovery, and preserved proposal endpoint registrations.
- `apps/web/src/app/auth/login/page.tsx` now initializes `useRouter` for successful profile-sync navigation. `services/task-discovery.ts` retains the stored task slug rather than replacing it with the UUID.
- `task-discovery.css` and `posted-tasks.css` imports remain intact; the apparent FORGE UI regression was the existing error/unavailable presentation caused by API 404 responses, not a removed FORGE stylesheet.
- Local verification passed database health, public discovery/references, and anonymous protected-route boundaries. Authenticated browser acceptance remains pending.

### BE-TSM-04/05 persistent proposal reconnection

`TaskProposalEndpoints.cs` provides JWT-protected persistent proposal routes. The existing proposal form, My Proposals, and publisher review pages now use the `task-api.ts` client boundary instead of browser-local proposal records. The form resolves a persisted task by slug or UUID, writes with its UUID, checks live availability/ownership and persisted duplicate proposals, and no longer uses the fixed prototype date. FORGE CSS sources/imports remain present; visual browser acceptance was not available in this session and is pending.

The publisher dashboard links a positive persisted proposal count to the UUID-based owner review route. `services/analytics/src/main.py` hosts the private `POST /forge/publisher-summary` route consumed through `TaskPublisherEndpoints`, while `publisher.py` retains the Pandas/NumPy calculation. The local analytics process must be started separately; the browser never calls it directly.

### RELAY Seller Center workspace (2026-12-11)

`apps/web/src/components/seller/seller-workspace.tsx` and `seller-sidebar.tsx` provide the shared TROVE/RELAY shell and typed mode navigation. `apps/web/src/app/dashboard/reuse/layout.tsx` mounts it around RELAY management routes under the seller guard. The RELAY category page uses the same shell through the Seller Center layout. Pages retain one shared `PublicShell` navbar. Responsive drawer and desktop scrolling use existing workspace CSS.

### BE-RUS-02 (2026-12-11)

`apps/api/ReuseListingEndpoints.cs` owns private RELAY authoring and `ReusePublicListingEndpoints.cs` owns active public detail/media. `apps/web/src/services/reuse-listing-api.ts` adapts the existing RELAY form and management pages to the API. `apps/web/src/app/reuse/sell/layout.tsx` mounts the shared Seller Center for create/edit. See [verification](database/BE_RUS_02_VERIFICATION.md).
The 2026-12-11 RELAY listing refinement adds `payment_methods` to the private listing record and create/edit API. The form adapts this field as seller-declared COD/Safepay options and uses the existing media order endpoint for photo cover/order changes. RELAY checkout remains a separate unimplemented workflow.

2026-12-12 RELAY chart presentation: apps/web now depends on Recharts for the shared RELAY seller analytics panel; four persisted listing datasets and their API/Python ownership boundaries are unchanged. See [BE-RUS-03 verification](database/BE_RUS_03_VERIFICATION.md).

2026-12-12 BE-RUS-05: `apps/api/ReuseOfferEndpoints.cs` and `ReuseReservationExpiryService.cs` add one RELAY negotiation and expiry path. The existing `ReuseListingEndpoints.cs` now maps professional and direct account listing routes. `apps/web/src/services/reuse-offer-api.ts` and the shared listing API adapter feed personal account routes, professional offer inbox and public offer pages. `services/analytics/src/reuse_seller.py` computes authorized offer observations. Hosted migration `20261212170000_be_rus_05_personal_selling_negotiation.sql` extends private ownership and event tables. See [verification](database/BE_RUS_05_VERIFICATION.md).

2026-12-13 BE-RUS-06/07: API `ReuseCart`, `Reservation`, `Checkout`, `Order`, `SafepayLifecycle`, `Shipment`, `Handover`, `Return` and `Review` endpoint modules add professional RELAY commerce using shared cart, payment, shipment and return records. Two private hosted migrations extend these tables and event histories. Web `reuse-commerce-api.ts` and the shared cart plus RELAY buyer/seller pages consume server-owned records. Python `reuse_seller.py` computes completed-order indicators from seller-scoped API extraction. See [purchase](database/BE_RUS_06_VERIFICATION.md) and [post-purchase](database/BE_RUS_07_VERIFICATION.md) verification.
### BE-RUS-08 price evidence (2026-12-14)

`apps/api/ReuseBenchmarkEndpoints.cs` provides the bounded public RELAY comparable cohort and internal analytics relay. `services/analytics/src/reuse_benchmark.py` computes descriptive price statistics, sample adequacy, grouped comparisons and privacy-suppressed completed aggregates. `apps/web/src/services/reuse-benchmark.ts` connects the public detail summary and dedicated `/reuse/[itemId]/price-benchmark` interface; seller management and edit link to the same persisted listing analysis. Existing `app.reuse_listing`, `app.reuse_price_history`, `app.reuse_transaction` and refund records are read only. No migration was introduced. See [BE-RUS-08 verification](database/BE_RUS_08_VERIFICATION.md) for partial acceptance and data limits.

## BE-RUS-09 event source (2026-12-15)
`apps/api/ReuseEngagementEndpoints.cs`, the private prospective `app.reuse_engagement_event` migration, seller analytics API/Python aggregation and React charts now form the RELAY engagement path. Confirmed shared item transitions are read where linked. Hosted migration and event persistence tests remain pending. [Verification](database/BE_RUS_09_VERIFICATION.md).

2026-12-16: The private migration is hosted and authenticated event persistence, deduplication, seller isolation and responsive charts passed. Temporary test rows were removed. [Verification](database/BE_RUS_09_VERIFICATION.md).
### BE-RUS-10 community pathway (2026-12-16)

The additional approved RELAY extension reuses the existing `reuse_listing` ownership split and shared web components. `/reuse/community` is the separate discovery route; account-level create/edit/manage routes require an ordinary active account. `ReuseListingEndpoints`, `ReuseDiscoveryEndpoints`, `ReusePublicListingEndpoints`, `ReuseSavedEndpoints` and `ReuseBenchmarkEndpoints` retain the modular API boundary. The private contact/location/media migration and actual verification are recorded in [BE-RUS-10](database/BE_RUS_10_VERIFICATION.md). Historical scaffold descriptions earlier in this file do not describe the current implementation.

### FORGE shared payments (2026-12-17)

`apps/api/ForgePaymentEndpoints.cs` adds assignment-scoped payment eligibility, checkout, history and verification using the existing `SafepaySandboxClient`, raw webhook receiver and event worker. `task-payment-panel.tsx` extends the existing workroom; `forge-payment-summary.tsx`, the authenticated task analytics gateway and Python `forge_payments.py` extend participant Studio summaries. Hosted migration `20261217173155` extends private shared payment tables; no merchandise order or separate gateway is created. [Verification](database/FORGE_SHARED_PAYMENT_VERIFICATION.md).



### HAVEN profile styling (2026-12-18)

`apps/web/src/components/donations/organization-profile.css` scopes the organization profile form, progress guide and private-document presentation to `.haven-profile-page`; `organization-profile.tsx` retains the existing service boundary.


## BE-DON-02 resource needs (2026-12-18)

Lead-approved Group 2 implements DON-06/DON-07/DON-12 need publication/management under completion-based eligibility, with authenticity separate. Applied migrations `20261218080814` and `20261218082939` retain Group 1 and existing need IDs, add history/private attachments, runtime RLS/current public eligibility and quantity/lifecycle conservation. See [Group 2 contract and evidence](database/BE_DON_02_VERIFICATION.md).
`HavenNeedEndpoints.cs` / `HavenNeedRules.cs`, `haven-needs.ts`, `haven-need-form.tsx`, `haven-needs.tsx` / CSS and Python `haven_needs.py` connect the existing authoring/detail/Studio routes plus need management/edit/public browse adapters.


## 2026-12-18 — BE-DON-02 refinement / BE-DON-06

HAVEN adds `HavenMatchingRules`, `HavenRequirementValidation`, `HavenMatchingSource`, `HavenMatchingService`/worker, `HavenNativeMatching` and `HavenMatchingEndpoints` in `apps/api`. Independent form controls live in `haven-marketplace-requirements.tsx`; real DON-11 uses `haven-matching.tsx` and `services/haven-matching.ts`. Python `haven_matching.py` computes authorized descriptive analysis. Existing native donation matches remain distinct from private sale-listing opportunities and their evaluation-state row. Three additive matching migrations follow the preserved Group 1/2 migrations. [Contract, inventory and verification](database/BE_DON_06_VERIFICATION.md).


2026-12-18 DON-06 usability follow-up: contained category search, category-only RELAY and accessible save-error feedback. Frontend-only; existing API authorization, schema/migrations and analytical definitions are unchanged. Controlled browser acceptance and scope are recorded in the latest `workflow.md` entry.


2026-12-18 DON-07 presentation follow-up: scoped need-detail layout and responsive/readability changes; existing ownership, lifecycle, schema and analytics contracts retained. Verification and live-record access limitation are in the latest `workflow.md` entry.


## 2026-12-18 — HAVEN Organization Studio standardization

Zeeshan owns HAVEN development; Faria owns shared platform backend groups. Organization Studio reuses the established seller workspace/sidebar geometry, shared icons/buttons/async states, and adds the HAVEN drawer with focus trapping/Escape. The landing, account and contextual My Dashboard entries use the current authenticated organization API eligibility snapshot, with no browser-persisted role flags. Existing profile, needs and matching remain; Analytics/History are adapters over existing charts and retained need records. Contributions, Claims and Allocation, and Handover and Delivery are explicit pending non-links.

Shared changes are limited to HAVEN integration in PublicShell and HAVEN contextual navigation entries. Server authorization, verification policy, notification/payment infrastructure, database schema and analytics contracts remain unchanged. See [complete route/file inventory, evidence, screenshots and limits](testing/HAVEN_STUDIO_UI_20261218.md).


## 2026-12-18 HAVEN independent resource publication (BE-DON-03/04/05)
`apps/api/HavenResource{Rules,Endpoints,Operations,Media}.cs` provide persistent individual-donor authoring, ownership/version checks, private photos, public discovery, bulk/import/export and operation history. Existing taxonomy, media metadata, bulk records and native matching are reused. `services/analytics/src/haven_resources.py` implements DON-02 frequency/locality analysis; matching analysis handles explicitly compatible native pools without duplication. `components/donations/haven-resources*` and `haven-resource-management.tsx`, typed `services/haven-resources.ts`, and `/account/donations` replace fixture-based entry paths. Organization Studio remains separate. [Contracts, routes, migrations, verification and shared dependencies](database/BE_DON_03_04_05_VERIFICATION.md).

### 2026-12-18 — Donor workspace presentation
`haven-resources.tsx`/`.css` provide the refined owner listing workspace. `public-shell.tsx` marks HAVEN context for scoped navbar CSS and suppresses duplicate account navigation only on donor routes. `tests/frontend/haven-donor-workspace-ui.mjs` checks responsive geometry, filters, owner actions and failure states with real authentication and controlled business reads. No new routes, database objects or API contracts.


## HAVEN resource branch integration (2026-12-19)
All 33 merge-conflicted file contents were reconciled with the earlier main squash lineage while preserving resource, need, Studio, matching and shared modules. No routes, packages or database objects were added. [Full file inventory, integration fixes and verification](testing/HAVEN_MERGE_RESOLUTION_20261218.md).

## HAVEN Task 2 historical progress snapshot (superseded below)
`HavenContributionPolicy`, `HavenContributionSource` and `HavenPhysicalContributionEndpoints` add schema-gated physical contribution/review contracts. `haven-contributions.ts`, `haven-claims.tsx` and `haven-resource-claim.tsx` adapt the existing claims routes to real API boundaries. `haven_claims.py` supplies descriptive DON-09 calculations. The pending SQL is **not applied** and this is not complete payment/sponsorship delivery. [Current implementation evidence and blockers](database/BE_DON_07_08_VERIFICATION.md).
## Shared account experience (2026-12-18)

`AccountProfileEndpoints`, `AccountAddressManagement`, `AccountReadModels` and `AccountHistoryEndpoints` reuse existing private identities/domain tables for profile, public-safe views, addresses, history, summaries and feedback. React account components consume `services/account-api.ts`; internal `services/analytics/src/account.py` provides descriptive calculations. Existing TROVE submission/returns remains at `/account/reviews/trove`. No CSS or new account/payment engine. Address soft removal awaits the unapplied reviewed column. See [implementation and actual verification](database/SHARED_ACCOUNT_VERIFICATION.md).


## 2026-12-19 — HAVEN Task 2 implementation checkpoint
## Shared navigation organization (2026-12-19)

Production Task 2 modules: apps/api/HavenContribution*.cs, HavenPhysicalContributionEndpoints.cs, HavenFinancialEndpoints.cs, HavenPaymentLifecycle.cs and HavenSponsorshipEndpoints.cs; web contribution/activity/claim/history/analytics components and three contribution routes; Python haven_claims.py; two applied 20261218204605/20261218211037 migrations; policy/runtime/fake-payment/sponsorship/browser integration tests.
`components/account/account-navigation.tsx` and its scoped stylesheet render common desktop/mobile menu groups. `use-workspace-navigation.ts` reads existing seller and HAVEN eligibility, while the established FORGE policy supplies completed-role access. `services/shared-navigation.ts` retains neutral account definitions and marketplace-specific destinations. No API/schema, analytical calculation, marketplace dashboard or HAVEN layout change. [Evidence](testing/ACCOUNT_NAVIGATION_20261219.md).

[Detailed verification](database/BE_DON_07_08_VERIFICATION.md).

## 2026-12-19 — HAVEN Task 2 implementation checkpoint
## Shared navigation organization (2026-12-19)

Production Task 2 modules: apps/api/HavenContribution*.cs, HavenPhysicalContributionEndpoints.cs, HavenFinancialEndpoints.cs, HavenPaymentLifecycle.cs and HavenSponsorshipEndpoints.cs; web contribution/activity/claim/history/analytics components and three contribution routes; Python haven_claims.py; two applied 20261218204605/20261218211037 migrations; policy/runtime/fake-payment/sponsorship/browser integration tests.
`components/account/account-navigation.tsx` and its scoped stylesheet render common desktop/mobile menu groups. `use-workspace-navigation.ts` reads existing seller and HAVEN eligibility, while the established FORGE policy supplies completed-role access. `services/shared-navigation.ts` retains neutral account definitions and marketplace-specific destinations. No API/schema, analytical calculation, marketplace dashboard or HAVEN layout change. [Evidence](testing/ACCOUNT_NAVIGATION_20261219.md).

[Detailed verification](database/BE_DON_07_08_VERIFICATION.md).
## Shared account layout correction (2026-12-19)

Shared account layout: `components/account/shared-account-layout.css` scopes journey-row sizing, settings panels, review tabs and dashboard summary/notification wrapping. Existing global and marketplace stylesheets are untouched. See [verification and limitations](testing/SHARED_ACCOUNT_LAYOUT_20261219.md).

## Account analytics recovery (2026-12-19)

`use-account-data.ts` bounds authenticated account reads to 25 seconds; `account-analytics.tsx` renders single-month payment points and aligns directions by month. Existing private Python service restored on loopback 8000. [Evidence and limitations](testing/ACCOUNT_ANALYTICS_RECOVERY_20261219.md).


## HAVEN matching analytical presentation (2026-12-19)
## Exchange Activity presentation (2026-12-19)

`haven-matching.tsx` retains the matching and analytical service contracts. `matching-chart.tsx` renders matching-only responsive bars and accessible recorded-value tables; `matching-analytics.css` scopes chart, heatmap, analytical table, funding estimate and quality layouts. Other organization charts retain `organization-analytics.tsx`. Controlled authenticated responsive acceptance: `tests/frontend/haven-matching-analytics-ui.mjs`; dated results in `workflow.md`.
Added account/exchange-activity.css, scoped under .exchange-page, for the existing ExchangeActivityPage. No marketplace or shared global stylesheet changed. [Evidence and limitations](testing/EXCHANGE_ACTIVITY_LAYOUT_20261219.md).


## 2026-12-19 — BE-DON-07/08 contributor workspace correction

## HAVEN matching presentation (2026-12-19)

Seller/contributor actions no longer use Organization Studio. Existing shared identity, HAVEN business records, policies, matching/allocation and shared Safepay contracts are reused. Marketplace routes and scoped API/notification contracts are documented in [the acceptance correction](database/BE_DON_07_08_VERIFICATION.md#contributor-workspace-acceptance-correction--2026-12-19).
HAVEN matching now imports page-scoped haven-matching.css. OrganizationShell, organization.css, haven-needs.css and shared chart implementation remain unchanged. [Evidence and limitations](testing/HAVEN_MATCHING_LAYOUT_20261219.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement

## HAVEN-wide layout stabilization (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
HavenLayout and haven-layout.css now provide one scoped presentation boundary through route layouts for /donations, /dashboard/donations and /insights/donations. Existing component/service families remain; public/global/FORGE stylesheets are unchanged. [Route coverage and evidence](testing/HAVEN_LAYOUT_AUDIT_20261219.md).


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## Shared-account follow-up and HAVEN deferral (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).

## Shared-account follow-up and HAVEN deferral (2026-12-19)

## HAVEN matching analytical presentation (2026-12-19)
## Exchange Activity presentation (2026-12-19)

`haven-matching.tsx` retains the matching and analytical service contracts. `matching-chart.tsx` renders matching-only responsive bars and accessible recorded-value tables; `matching-analytics.css` scopes chart, heatmap, analytical table, funding estimate and quality layouts. Other organization charts retain `organization-analytics.tsx`. Controlled authenticated responsive acceptance: `tests/frontend/haven-matching-analytics-ui.mjs`; dated results in `workflow.md`.
Added account/exchange-activity.css, scoped under .exchange-page, for the existing ExchangeActivityPage. No marketplace or shared global stylesheet changed. [Evidence and limitations](testing/EXCHANGE_ACTIVITY_LAYOUT_20261219.md).

## 2026-12-19 — BE-DON-07/08 contributor workspace correction
## HAVEN matching presentation (2026-12-19)

Seller/contributor actions no longer use Organization Studio. Existing shared identity, HAVEN business records, policies, matching/allocation and shared Safepay contracts are reused. Marketplace routes and scoped API/notification contracts are documented in [the acceptance correction](database/BE_DON_07_08_VERIFICATION.md#contributor-workspace-acceptance-correction--2026-12-19).
HAVEN matching now imports page-scoped haven-matching.css. OrganizationShell, organization.css, haven-needs.css and shared chart implementation remain unchanged. [Evidence and limitations](testing/HAVEN_MATCHING_LAYOUT_20261219.md).

## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## HAVEN-wide layout stabilization (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
HavenLayout and haven-layout.css now provide one scoped presentation boundary through route layouts for /donations, /dashboard/donations and /insights/donations. Existing component/service families remain; public/global/FORGE stylesheets are unchanged. [Route coverage and evidence](testing/HAVEN_LAYOUT_AUDIT_20261219.md).

## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## Shared-account follow-up and HAVEN deferral (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).
Shared-account follow-up adds real-component interaction coverage and strengthens SharedAvatar account binding/object-URL cleanup. Profile input accessible labels remain stable during validation. HAVEN implementation files are frozen; the inherited sidebar restoration belongs to Zeeshan and is not a shared-group blocker. [Final handover](testing/SHARED_ACCOUNT_HANDOVER_20261219.md).


## Shared review relationship correction (2026-12-19)

AccountReviewReadModels.cs separates review presentation metadata from shared activity/analytical projections. AccountReviewCard centralizes relationship-aware review UI; new backend and frontend semantics tests cover its privacy and responsive behavior. [Evidence and limitations](testing/SHARED_REVIEW_SEMANTICS_20261219.md).


## Approved HAVEN / shared-account integration (2026-12-19)

Approved OrganizationShell/workspace CSS/navigation state remain unchanged from HEAD840a405. HavenLayout is restricted to legacy public claim/insights screens; dashboard route layout is a pass-through. Working-tree conflicts are resolved without index writes. [Current evidence and manual checklist](testing/SHARED_HAVEN_INTEGRATION_20261219.md).


## HAVEN analytics/layout recovery (2026-12-19)

HAVEN read transports use a shared request-deadline utility. Existing management/matching scoped styles now organize needs/matching content, while approved Studio shell/sidebar/CSS/state remain unchanged. [Evidence and manual acceptance](testing/HAVEN_ANALYTICS_LAYOUT_RECOVERY_20261219.md).


## Complete integration verification (2026-12-19)

No new routes, layout system or schema. Existing approved HAVEN shell/style/state match integrated HEAD; current source and test scope are recorded. See [complete regression report](testing/COMPLETE_INTEGRATION_REGRESSION_20261219.md).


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

FORGE–HAVEN adds HavenForgeEndpoints.cs; role-specific forge-haven workspace/form/CSS and haven-forge.ts; Python haven_forge.py; and dedicated backend/API/browser tests. Existing FORGE studios, contribution/payment tables and migrations are reused. [Implementation, verification and manual acceptance](database/FORGE_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](../docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](../docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).


## 2026-12-20 - HAVEN need UI refinement

Need-specific presentation overrides live in apps/web/src/components/donations/haven-need-polish.css, imported by haven-need-form.tsx and haven-needs.tsx. The existing shared HavenChart implementation is preserved. [Verification and coverage limits](testing/HAVEN_NEED_UI_REFINEMENT_20261220.md).


## 2026-12-20 - TROVE matched HAVEN needs UI

TROVE matched-tab markup/state remains in trove-haven-workspace.tsx; trove-haven.css uses the active-tab trove-haven--matched modifier to contain the visual refinements. [Verification and limits](testing/TROVE_HAVEN_MATCHED_UI_20261220.md).


## 2026-12-20 - Community RELAY HAVEN acceptance

RELAY HAVEN matched presentation reuses components/donations/trove-haven.css through relay-haven-workspace.tsx; community/professional route adapters remain separate. The additive matching sellingMode contract is documented with the persistent demonstration reference. [Evidence and coverage limits](testing/HAVEN_COMMUNITY_DEMO_ACCEPTANCE_20261220.md).


## 2026-12-20 - Contributor-safe HAVEN matching navigation

Community My Listings now provides View Matched HAVEN Needs for active/available personal listings. Public need details preserve an allowlisted contributor workspace/listing/opportunity and return to community, professional RELAY, TROVE or donor matching; organization management remains protected. API ownership/mode guards, notifications, matching scores, analytical formulas, records and payments are unchanged. [Root cause, changed files and verification](testing/HAVEN_COMMUNITY_MATCHING_NAVIGATION_20261220.md).


## 2026-12-20 — HAVEN premium presentation refinement

HAVEN presentation now shares `haven-presentation.tsx`, `haven-opportunity-card.tsx`, `haven-presentation.css` and `services/haven-display.ts`. Existing public catalogue contracts provide standard/custom specification labels. See `testing/HAVEN_PREMIUM_UI_UX_REFINEMENT.md` for source inventory and bounded acceptance evidence.

## 2026-12-20 — autonomous HAVEN acceptance

Final evidence is in [HAVEN_AUTONOMOUS_FINAL_ACCEPTANCE.md](testing/HAVEN_AUTONOMOUS_FINAL_ACCEPTANCE.md), with precise lead actions, a 15–20 minute evaluation walkthrough and a defects/corrections report alongside it. Additional UI changes affect handovers, completed-claim filtering and branded impact labels only; the contributor isolation regression now expects unavailable FORGE roles to remain forbidden. Exact temporary fixtures were removed; no migration/API/payment infrastructure change.

### 2026-12-20 — requested HAVEN acceptance continuation

Continuation: the existing contribution activity component and its scoped stylesheet now include the Organization Contributions gate and clearer financial/dialog presentation. The controlled FORGE recipient browser fixture was updated for that gate; no API/schema/payment change.


### 2026-12-20 — Organization Studio analytical and interface correction

Organization activity now shares the scoped `haven-studio-activity.css`; claims retain the existing OrganizationGate. No API/schema additions. [Evidence and screenshots](testing/ORG_STUDIO_ANALYTICS_UI_CORRECTION_20261220.md).


### 2026-12-20 — Database connectivity stabilization

New startup utilities scripts/Conflumix.Database.psm1 and scripts/Start-ConflumixApi.ps1 are used by the root development API command; tests/backend/DatabaseStartupChecks.ps1 verifies serialization/security preservation. API/frontend/analytics domain source is unchanged. [Evidence and shared-owner handover](testing/DATABASE_CONNECTIVITY_STABILIZATION_20261220.md).

### 2026-12-20 — Sponsorship participation button correction

New components/donations/haven-participation-dialog.tsx and scoped CSS are shared by trove-haven-workspace.tsx and relay-haven-workspace.tsx. HavenTroveEndpoints/HavenRelayEndpoints correct participation row-lock context ordering. See [targeted evidence](testing/HAVEN_SPONSORSHIP_PARTICIPATION_FIX_20261220.md).


### 2026-12-20 — Personal contribution history presentation

`haven-personal-history.css` scopes personal history presentation; contributor-workspace composes financial activity and embedded physical history. [Verification](testing/HAVEN_PERSONAL_HISTORY_UI_20261220.md).


### 2026-12-20 — Organization sponsorship card presentation

`haven-sponsorship-card.css` scopes the organization sponsorship card presentation in `haven-contribution-activity.tsx`. [Verification](testing/HAVEN_ORGANIZATION_SPONSOR_CARD_UI_20261220.md).


### 2026-12-21 - Shared address / HAVEN delivery consent correction

Shared address management remains one component: account/saved-addresses.tsx, now mounted by both Profile and Settings. account-address-navigation.ts validates HAVEN delivery return links. See [targeted verification](testing/SHARED_ADDRESS_HAVEN_FIX_20261221.md).


### 2026-12-21 - Public HAVEN need detail presentation

`haven-needs.tsx` imports `haven-need-detail.css` for the public details presentation only. Existing need services, Organization Studio and chart renderer are retained. [Verification](testing/HAVEN_PUBLIC_NEED_UI_20261221.md).


### 2026-12-21 - HAVEN financial payment correction

HAVEN financial cards are rendered by haven-financial-card.tsx/css. HavenFinancialPaymentPolicy classifies provider observations; HavenPaymentLifecycle retains the shared Safepay transport. New rollback-only regression executable: tests/backend/HavenFinancialStabilizationChecks. [Evidence and limitations](testing/HAVEN_FINANCIAL_PAYMENT_FINAL_CORRECTION.md).


### 2026-12-21 - Confirmed Safepay metadata initialization fix

Real lead-approved diagnostic isolated HTTP 500 `unsupported meta key contribution_id`. SafepaySandboxClient now sends only source=hosted and order_id=<subject UUID> for all modes, preserving domain identity and tracker-based dispatch. One explicitly approved corrected request returned real setup 201, checkout authentication 200 and reporter TRACKER_STARTED for PKR 100; no card entry/payment. All three original contributions remain unchanged/unresolved, and Phase B remains confirmed. [Root cause, evidence and recovery boundary](testing/HAVEN_FINANCIAL_PROVIDER_METADATA_FIX_20261221.md).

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

Final shared acceptance adds public-profile geographic captions, seller analytical refresh coordination, regression checks and portable deploy/ templates. The20-record primary demonstration collection is external; no source-image or credential runtime dependency was introduced. [Evidence](testing/FINAL_SHARED_PLATFORM_ACCEPTANCE.md).


## Academic deployment preparation checkpoint — 2026-12-22

Deployment guide/evidence, production guards, authenticated analytics middleware, deployment tests and existing-library spreadsheet helper added. Next16.5.3 and security overrides pinned; no new runtime library or marketplace redesign. [Guide/evidence](deployment/FINAL_DEPLOYMENT_GUIDE.md).


## Shared intelligence foundation — 24 December 2026

`apps/api/MarketplaceIntelligenceEndpoints.cs` adds the gated shared ingestion/owner-summary boundary; `services/analytics/src/intelligence_statistics.py` and `marketplace_intelligence.py` supply bounded descriptive calculations. Web `components/intelligence/` holds reusable Recharts/controls; `services/engagement-tracking.ts` and the invisible root observer instrument existing cards/details. Tests are isolated in MarketplaceIntelligence.Tests, intelligence-browser/fixture and test_marketplace_intelligence.py. Approved versioned persistence is `supabase/migrations/20261224172243_shared_marketplace_engagement.sql`; the docs proposal is archived. Live browser tests are in `tests/frontend/intelligence-persistence-browser.cjs`; restricted DB tests in `tests/backend/MarketplaceIntelligence.Persistence.Tests`; HTTP acceptance and aggregate-only manual reader in `tests/backend/shared_intelligence_http_acceptance.py` and `read_shared_intelligence.py`. [Architecture and source classification](data-science/SHARED_MARKETPLACE_INTELLIGENCE.md), [actual verification/limitations](testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md).

## TROVE commercial intelligence — 25 December 2026

Read-only TroveCommercialIntelligenceEndpoints → trove_commercial.py → seller/trove-commercial-page with scoped CSS and typed service. Dedicated /dashboard/new-products/analytics?section=audience; existing sidebar/products/statistics link to it. No new dependency or migration. Targeted live/isolated tests and exact routes are recorded in [verification](testing/TROVE_COMMERCIAL_INTELLIGENCE_VERIFICATION.md).

## TROVE page presentation — 25 December 2026

`components/seller/trove-dashboard.css` scopes overview refinements to `.td-page`; `trove-commercial.css` scopes analytics refinements to `.tc-page`. Existing dashboard, analytics route, service and chart boundaries remain unchanged.

TROVE screenshot follow-up retains the same route/component/service architecture. `trove-commercial-page.tsx` now renders its own scoped evidence presentation; the shared `InsightCards` component is unchanged for other consumers. No new component package or backend dependency.

The commercial page retains its typed service boundary; its product-performance list now uses scoped `.tc-product-list` / `.tc-product-row` markup and styles in the existing two files. No new route or dependency.

Pricing presentation remains within `trove-commercial-page.tsx` and scoped `.tc-pricing` CSS. Shared range charts and API/Python contracts are unchanged; no route, library or database addition.

`InventoryTable` remains local to the TROVE commercial page and now presents compact responsive rows using the existing product-list styles, with inventory-scoped controls. `inventoryAttention` preserves the prior display rule verbatim. No backend, route, package or persistence change.


## Prompt03 RELAY resale intelligence - 25 December 2026

`ReuseResaleIntelligenceEndpoints.cs` is the bounded RELAY read adapter. `services/analytics/src/reuse_resale.py` consumes existing shared events and owned domain records. The existing seller analytics route now renders `components/reuse/reuse-resale-intelligence.tsx` with scoped CSS and typed `services/reuse-resale-intelligence.ts`; Community adds `/account/reuse/listings/analytics`. Existing Professional reports/benchmark/draft/media boundaries remain. Focused tests are under tests/backend/RelayResale.Tests, relay_resale_readonly.py and tests/frontend/relay-resale-*. No dependency or migration added.


## FORGE Skill & Opportunity Intelligence — Prompt04 (25 December 2026)

Added Publisher/Solver analytics route adapters under apps/web/src/app/dashboard/tasks/{publisher,solver}/analytics, scoped components/tasks/forge-intelligence-page.tsx/CSS and services/forge-intelligence.ts. API ForgeIntelligenceEndpoints.cs feeds protected Python forge_intelligence.py; existing FORGE reports remain. Focused tests live in tests/backend/ForgeIntelligence.Tests, forge_intelligence_readonly.py, forge_shared_regression.py and tests/frontend/forge-intelligence-*. Statistical EDA is fixture-only. No migration/dependency change. [Methods](data-science/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE.md); [executed verification/manual acceptance](testing/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE_VERIFICATION.md).


## Semantic FORGE/main merge reconciliation — 25 December 2026

Reviewed and resolved 25 files / 30 hunks while preserving Prompt01–04, shared contracts, private ownership boundaries, two-reader FORGE backpressure, connection release and existing HAVEN. No migration, grant, credential, payment, deployment or Git write operation. Earlier reports and the 28-case RELAY/FORGE manual checklist remain preserved; lead sign-off remains pending. [Complete semantic inventory, fresh verification, limitations and merge handover](testing/FORGE_MAIN_MERGE_RESOLUTION_20261225.md). Runtime overlap acceptance remains limited by observed four-connection pool exhaustion; the linked handover distinguishes passed, partial, failed and unavailable checks.


## HAVEN intelligence Prompt05 — 26 December 2026

HAVEN intelligence adds `apps/api/HavenIntelligenceEndpoints.cs`, `services/analytics/src/haven_intelligence.py`, typed web `services/haven-intelligence.ts`, scoped `components/donations/haven-intelligence.tsx`/CSS and targeted tests. Existing organization/contributor routes host it; no new route family, dependency or migration. Legacy operational analytics remain available through lazy disclosures. Root `scripts/demo_haven_intelligence.py` is isolated academic EDA only. [Methods](data-science/HAVEN_RESOURCE_AND_SOCIAL_IMPACT_INTELLIGENCE.md), [final traceability](data-science/FINAL_DATA_SCIENCE_IMPLEMENTATION_TRACEABILITY.md).

## Analytics runtime reliability — 26 December 2026

Canonical Python startup is scripts/Start-ConflumixAnalytics.ps1 (root dev/dev:analytics); bounded read recovery lives in apps/web/src/lib/analytics-fetch.ts. Read-only acceptance and startup tests are in tests/frontend/analytics-reliability-live.cjs, analytics-fetch.cjs and tests/integration/analytics-startup.ps1. No new domain/schema/dependency. [Verified correction and limits](testing/ANALYTICS_RELIABILITY_20261226.md).

apps/api/AnalyticsRateLimiting.cs owns report-budget isolation; tests/backend/AnalyticsRuntime.Tests provides dependency-free runtime assertions. tests/frontend/analytics-load-deadline.cjs covers whole-load boundaries.

The runtime rate helper also owns the distinct seller-workspace GET budget. Canonical standalone Python startup is documented in services/analytics/README.md.


## RELAY analytical GUI consistency — 26 December 2026

RELAY report presentation remains in components/reuse/reuse-resale-intelligence.tsx/.css; reuse-workspace-polish.css scopes the dashboard/editor/legacy report corrections. tests/frontend/relay-analytics-layout.cjs supplies read-only responsive/interaction acceptance. [Actual checks, limits and manual steps](testing/RELAY_ANALYTICS_GUI_20261226.md).


## Marketplace workspace navigation refinement — 28 December 2026

Shared management presentation now lives in `apps/web/src/components/system/workspace-identity.tsx`, `workspace-navigation.css` and `use-workspace-drawer.ts`; semantic paths extend the existing public Icon library. Existing marketplace sidebar and horizontal management structures are preserved. [Sidebar handover](testing/WORKSPACE_SIDEBARS_20261228.md).


## Corrective theme restoration — 28 December 2026

Removed the unintended device-dark management navigation override and restored original TROVE tokens/proportions. Preserved identities, semantic icons, existing local analytical dark palettes and all domain contracts. Analytical appearance now persists through the existing panel selectors using a non-sensitive local preference. No API, schema, dataset, calculation, privilege or deployment change. This supersedes earlier sidebar dark-mode acceptance claims. [Evidence and verification](testing/THEME_RESTORATION_20261228.md).


## Non-functional source inventory — 29 December 2026

Added API request protection, public-only location caching, shared password/key/header guards, Python admission/body limits, focused verification scripts, docs/performance reports and docs/security control reconciliation. Existing source is authoritative over historical scaffold descriptions. No database migration or deployment occurred. See testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md.


## Non-functional continuation checkpoint — 29 December 2026

Current verified continuation supersedes the initial non-functional handover: enforced production script nonce CSP; optional provider TOTP and recent-AMR account-security actions; actual JWT-policy fixtures; bounded account/reference read coalescing and owner-only media-signing batches; account/input-scoped Python result caching; safe telemetry and actual Npgsql pool observations; fail-closed local clamd adapter with simulated protocol coverage. Media and selected analytical handlers release read-only DB leases before external I/O; upload/mutation transaction boundaries remain unchanged.

The [final handover](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md), [96-point ledger](testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md), [247-control matrix](security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv), [performance measurements](performance/FINAL_PERFORMANCE_BENCHMARKS.md) and [read-only database audit](database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md) distinguish evidence from incomplete coverage. The explicit password minimum is8characters; existing login unchanged. No Git writes, migrations, provider settings, new payments, genuine record deletion or BFF activation. Production approval is not granted.

## Current continuation source - 30 December 2026

New `apps/api/DatabaseConnectionTelemetry.cs` instruments existing rentals; ProfileStore and SellerCategoryEndpoints contain the exact projection/batch/status optimizations. New `services/homepage-discovery.ts` bounds progressive four-mode reads. `tests/prototypes/bff-session-server.cjs`/`bff-provider.cjs`/`session-revocation.cjs` and `scripts/Start-BffLaboratory.cjs` are isolated executable laboratories, never imported into normal app routes. `scripts/Measure-LcpBreakdown.cjs` captures sanitized production LCP/cache evidence; `NonFunctionalAudit/ContinuationPreflight.cs` and `ProfileProjection.cs` implement read-only diagnostics. Exact lead gates, the75-point scope review and all current results are linked from testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md. No deployment/migration/Git operation occurred.


## Configuration 01 verification tools - 30 December 2026

`scripts/Set-ConflumixLocalTls.ps1` manages only the existing private local connection TLS parameters with external DPAPI rollback. `tests/backend/NonFunctionalAudit/TlsConfigurationAcceptance.cs` provides read-only CA/hostname/negative/latency/client-segment diagnostics via --tls-configuration. Report: security/CONFIGURATION_01_DATABASE_TLS.md. No certificate path, connection string or rollback payload is stored in shared configuration.


## Configuration 03 diagnostic source - 30 December 2026

`tests/backend/NonFunctionalAudit/IndexConfigurationPreflight.cs` and --index-preflight add bounded repeatable-read READ ONLY catalogue/constraint/plan/latency checks over the existing restricted VerifyFull connection. No DDL/history writer, migration file, library, application endpoint or UI change. `database/CONFIGURATION_03_INDEXING_HANDOVER.md` contains actual evidence and the unapproved standalone execution/history procedure. Original96/247 requirement bodies/status totals remain.


## Configurations 04/05 credential source - 30 December 2026

New scripts/Conflumix.LocalCredentials.psm1, Read-ConflumixDemoCredential.ps1 and Set-ConflumixDemoCredential.ps1 centralize the existing external HAVEN DPAPI format. tests/local-demo-credentials.cjs and tests/LocalDemoCredentials.cs are language adapters; existing external Python toolkit delegates to the same reader. Credential read expressions in test scripts changed; no product UI/API contract or database schema changed. New provider/browser/reader-only tests and requested security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md / CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md hold evidence. Original96/247 bodies/counts preserved.


## Configuration06 backup/recovery preparation - 30 December 2026

Added docs/security/CONFIGURATION_06_BACKUP_AND_RECOVERY.md and sanitized evidence JSON; tests/backend/backup_recovery_synthetic.py exercises11synthetic recovery invariants. No runtime architecture/schema change or genuine backup. Existing source/secret/Storage recovery remain separate gated components.

## Security hardening merge resolution - 30 December2026

Security merge retains existing architecture; adds sanitized merge inventory/report and tests/frontend/security-merge-acceptance.cjs. Removed one identical duplicate analytics route, added registered-route uniqueness regression, retained all four marketplace contracts. See testing/SECURITY_HARDENING_MERGE_RESOLUTION.md.


## Configuration07 additions — 30 December2026

apps/api/DatabaseActorTransaction.cs and ImmediateSessionRevocation.cs contain unrouted/default-off isolation integration. tests/backend/AccessIsolation.Tests exercises actual JWT/middleware with synthetic authority and recording-ADO protocol; tests/backend/configuration07_readonly.py performs bounded current-account GET/Storage-denial checks. Versioned SQL/rollback/preflight/postflight/isolated acceptance live in docs/database/proposals/configuration-07 (NOT applied migrations). Reports and metadata/classification/results are in docs/security/CONFIGURATION_07_* and evidence/CONFIGURATION_07_*. No marketplace UI, hosted schema or service topology change.


## Configuration08 additions — 31 December2026 PKT

Next app/api/bff-pilot/[...path]/route.ts delegates to lib/bff/pilot-server.ts and pilot-boundary.ts; default-off, server-only adapter, bounded per-process sessions and explicit read cohort. Existing proxy bypass applies only to pilot prefix. API HavenMatchingFreshness.cs centralizes unchanged120s predicate and safer503classification. tests/frontend/configuration08-bff.cjs, configuration08-live.cjs and backend/HavenMatchingFreshness.Tests cover isolation/actual Next reads/error contract. scripts/Inventory-Configuration08.py and docs/security/evidence/CONFIGURATION_08_* retain sanitized metadata/results. No normal auth transport/UI/schema replaced; see security/CONFIGURATION_08_HTTPONLY_AND_BFF.md.


## Configuration08A — 31 December2026 PKT

Backend matching adds evaluation-local memoization, bounded redacted cycle telemetry and participant-scoped refresh admission; isolated performance fixtures and read-only acceptance scripts are under tests/backend. No frontend or migration added.

See [the A–L handover](testing/CONFIGURATION_08A_HAVEN_MATCHING_STABILIZATION.md).


## Configuration08B — 31 December 2026 PKT

Prepared HavenMatchingSchedule.cs, direct local-process/PostgreSQL-PID cycle telemetry, launcher -PauseScheduledMatching and a fail-closed one-attempt controlled runner. Source is not loaded into the existing API; no service restarted.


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

Operational implementation lives in SafeOperationalConsoleFormatter, the existing analytics telemetry/retention modules and Review-OperationalSignals.LocalAlertEvaluator; isolated coverage is in RequestProtection.Tests and test_operational_monitoring.py. [Operational contracts and limitations](security/MONITORING_BACKUP_AND_RETENTION.md#configuration10--31-december-2026).


### Configuration11 acceptance infrastructure — 1 January 2027

`tests/integration/configuration11_readonly.py` reuses external DPAPI identities for genuine GETs/optional matching observation. `tests/frontend/configuration11-acceptance.cjs` requires actual data responses and settled content while blocking business writes. Existing lifecycle rollback SQL selects one deterministic source/mode. [Integrated evidence and scope](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration11-integrated-acceptance--1-january-2027). Application architecture, routes and frontend/backend flows are unchanged.

### Configuration12A — secure chart rendering and reconciliation

`services/analytics/src/charts.py` supplies the seven existing PNG contracts through
Pygal/resvg; `academic_charts.py` supplies the existing isolated EDA exports. The
bundled font and notice live in `src/fonts/`. Regression coverage is in
`test_chart_rendering.py`, `test_academic_exports.py` and the existing backend
`HavenMatching.Postgres.Tests/WorkerObservabilityChecks.cs` offline runner. No new
endpoint, frontend component, database object or system renderer is introduced.
See [the existing handover](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12a--integration-repair-and-pillow-independent-rendering--1-january-2027).
