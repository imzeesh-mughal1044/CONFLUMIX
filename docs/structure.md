# CONFLUMIX - Repository Structure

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

## FORGE notification producer integration - 13 December 2026

`TaskProposalEndpoints` and `TaskExecutionEndpoints` now reuse the existing shared writer with explicit forge mode and deterministic recipient/type/source keys; set-based competing rejection follows the same existing unique-index contract. No shared API/frontend or schema changed. New tests: `ForgeNotificationIntegrationChecks.cs` (--notifications dispatch) and `forge-notification-integration.cjs`. Producer rollback assertions 16 PASS; controlled store/bell assertions 21 PASS. Shared historical fallback and navbar fixes were not approved; current frontend typecheck/lint/build fail. See [complete integration evidence](database/FORGE_NOTIFICATION_INTEGRATION_20261213.md). User next-env modification preserved.

## Approved FORGE notification recovery - 13 December 2026

Supersedes the previous shared-source approval/frontend-failure checkpoint. Approved PublicShell imports and existing-policy mobile Studio links restored; shared NotificationEndpoints projection/filter now cover historical submissions/completions. Recharts 3.11.3 installed from existing declarations with manifests/lockfiles unchanged. Frontend typecheck/lint/build PASS (86 static pages); normal public routes 200. Price hooks/payload builder are in TaskProposalPricingEndpoints and use existing shared writer/confirmation IDs. Proposed `20261213000000_forge_price_notification_types.sql` remains UNAPPLIED by explicit user instruction. New recovery checks cover 15 historical rows/42 mode cases and 25 pure price-payload assertions; persistence test is gated BLOCKED until reference deployment. Complete 25-part continuation: `database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`. Existing 5000 API intentionally preserved until the reference-dependent build can be activated safely.


## FORGE UI regression recovery

FORGE UI recovery restores only the missing original FORGE blocks in public.css; root imports/forge.css are intact. New tests/frontend/forge-css-recovery.cjs verifies 25 authored stylesheet contracts and optional production asset class coverage. Component/API/database architecture is unchanged. See the latest Complete FORGE UI regression recovery section in database/FORGE_NOTIFICATION_INTEGRATION_20261213.md.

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
