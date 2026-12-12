# CONFLUMIX - Repository Structure

## 2026-12-12 finalized FORGE role navigation

Marketplace actions and role management now use separate presentation policies over the unchanged persisted backend completion state. Landing order is always solver/browse then publisher/post. My Dashboard is hidden for guests, no completed role, loading or error; otherwise it includes only completed Publisher Studio then Solver Studio. No Browse/Post/Posted Tasks/My Proposals entries appear in the dropdown. Existing Studio sidebars, routes and business functionality are untouched. [Final testing criteria](testing/FORGE_FINAL_COMPREHENSIVE_TESTING_CRITERIA.md) and [correction evidence](testing/FORGE_FINAL_ROLE_NAVIGATION_20261212.md).

## 2026-12-12 final FORGE Studio presentation cleanup

Removed the redundant horizontal personal-dashboard row from all four production Studio render sites. Publisher task management is labelled Publisher Studio / Manage Tasks; Solver Studio / My Proposals is retained. Existing sidebar, routes, filters, API calls and charts remain. Corrected submission checkbox/file styling by excluding those input types from full-width text-field rules. A reproduced cached 256px logo optimizer response was entirely zero-filled despite HTTP 200; the existing shared logo now uses its valid original PNG directly on FORGE routes only. No business/backend/database changes. [Exact files and verification](testing/FORGE_STUDIO_UI_CLEANUP_20261212.md).

## 2026-12-12 role-aware FORGE navigation correction

The landing hero and authenticated desktop/mobile navbar now derive their two destinations from existing persisted publisher/solver completion. New `forge-navigation-policy.ts` and `forge-navigation-state.tsx` share the backend profile projection through PublicShell; `forge-landing-actions.tsx` renders the hero/contextual CTA. Successful profile saves invalidate navigation; loading/error/session-change guards prevent incorrect role links. The navbar omits My Posted Tasks/My Proposals while existing Studio sidebars/routes retain them. No backend/database/auth implementation or analytical formula changed. See [navigation verification](testing/FORGE_ROLE_NAVIGATION_20261212.md).

## 2026-12-12 FORGE approved workflow integration

Persistent Studio frame/routes now live under `apps/web/src/app/dashboard/tasks` and `components/tasks/forge-*`; they reuse shared management CSS and PublicShell. Role/profile/media service: `forge-profile-api.ts` / `ForgeProfileEndpoints.cs`. Pricing: `ForgePricingRules.cs`, partial `TaskProposalPricingEndpoints.cs`; existing task/proposal/execution endpoints remain authoritative. New hosted migrations: `20261212142134_forge_role_profiles_and_price_confirmation`, `20261212142151_forge_direct_participant_feedback`. Existing records and legacy prices preserved. Complete file inventory, tests and open browser acceptance: [approved enhancement report](database/FORGE_APPROVED_ENHANCEMENT_20261212.md).

Final lead-approved FORGE navigation (2026-12-11): PublicShell owns the
contextual desktop disclosure/mobile drawer links using its existing session.
TaskDashboardNav exports the existing destinations and active predicate. No new
navbar/auth hook/component or dashboard route. Interrupted Account Overview
summary/helper/homepage-only menu removed; prior feedback files restored against
verified candidate. See consolidated report for exact isolation and test evidence.

Received-feedback acceptance follow-up (2026-12-11): `TaskFeedbackSql.cs`
centralizes workroom visibility/pending-count and paginated account feedback SQL.
The existing execution mapper registers GET /api/tasks/feedback; Program stays
unchanged. `task-feedback-panel.tsx` presents received/own feedback near the top
of completed workrooms. Existing account/reviews-page now calls
`services/task-feedback-api.ts` and `account/forge-feedback-content.tsx` for USER-08
FORGE records, counts and eligible completed tasks. Scoped account review CSS is
appended to public.css. No duplicate review table or moderation workflow.
FeedbackDatabaseChecks and LiveStorageDatabaseChecks add read-only verifiers.

Manual acceptance attachment/collaboration follow-up (2026-12-11):
`apps/api/ForgePrivateStorage.cs` supplies FORGE UUID/UUID path validation,
credential-aware private object requests and bounded file delivery after the
existing participant gate. `services/execution-file-download.ts` consumes the
authenticated API Blob response and manages a document-attached download anchor.
`TaskExecutionFiles` exposes labelled Download controls without reloading files
on a download error. `PrivateStorageChecks.cs` adds simulated Storage response
and credential/path regressions to the existing execution test executable.
The top workroom progress panel explicitly supports participant coordination
under SRS 8.11 using the existing progress_note timeline, not a duplicate inbox.
No database/Storage policy, authentication or migration change was made.

Manual acceptance fixes (2026-12-11): task-workroom-page now places the new
workroom-progress-panel and existing files before long scope/history, with direct
sidebar anchors. task-workroom-permissions uses actual assignment status.
ProposalAnalyticsPanel handles authenticated loading/retry/focus/abort; its pure
proposal-analytics-content uses the shared forge-count-chart and response guard
proposal-analytics-contract. TaskAnalyticsEndpoints now builds complete SQL
literals, fixing the ANDp/WHEREt token join. Existing publisher Chart imports are
preserved. React state/permission checks live in
tests/frontend/forge-acceptance-regressions.cjs; actual READ ONLY SQL/FastAPI checks
run via TaskExecutionRules.Tests --analytics. Migrations are untouched.

## FORGE execution and analytics candidate - 2026-12-11

Hosted deployment now verified: `20261211084837_forge_proposal_notification_types.sql`
and `20261211084847_forge_execution_attachment_links.sql` were applied once via
authorized project MCP after history/schema/default-grant/Storage preflight.
Original unexecuted SQL files were renamed to these actual hosted versions.
No new runtime grant was necessary. Ten actual restricted-role rollback-only
checks are in `tests/integration/forge_execution_constraints.sql`, run through
`TaskExecutionRules.Tests --constraints`; no fixture or object remains. The API
smoke matrix and SQL-versus-live-FastAPI calculation checks pass. Authenticated
browser, file-delivery and shared notification integration remain pending; see
the [current consolidated report](database/BE_TSM_06_08_DELIVERY_REPORT.md).

Final preflight and integration inventory: [consolidated BE-TSM-06–08 report](database/BE_TSM_06_08_DELIVERY_REPORT.md).
The expanded READ ONLY verifier inspects validated execution/shared-review
constraints, notification mode columns and existing participant/account/profile
compatibility. Hosted shared feedback is limited to 2000 characters; FORGE form
and API now match it. Newer main `d0819f3` contains shared notification source
not yet integrated here; mapper registration, historical null-mode handling and
active-account synchronization are explicit handoff requirements. Supabase MCP
tools and rendered-browser connectivity remain unavailable in this session.

Analytics setup follow-up: `services/analytics/pytest.ini` resolves the service
source imports for tests launched from either the service or repository root.
The existing ignored `.venv` uses Python 3.13.7; all pinned dependencies are
present without upgrades. The root `npm.cmd run dev` script already launches
FastAPI through this virtual environment. Setup and verification are documented
in `services/analytics/README.md` and `docs/DEVELOPMENT.md`.

Branch `feature/forge-be-tsm-06-08` starts from merged main `6dfc4e2` (PR #17), preserving BE-TSM-01–05. Private approved SRS/Blueprint/Data Science Word documents were located and inspected under ignored `For Agents`; they are not repository deliverables.

| Path | Responsibility |
| --- | --- |
| `apps/api/TaskExecutionEndpoints.cs`, `TaskExecutionRules.cs` | Participant-only persisted assignment/workroom read, keyset activity, versioned start/progress/submission/revision/completion/cancellation/shared feedback. |
| `apps/api/TaskExecutionAttachments.cs` | Private execution/submission attachment integration using the existing bucket and guarded API download. |
| `apps/api/TaskAnalyticsEndpoints.cs` | Authenticated public-cohort marketplace extraction and solver/publisher-scoped proposal analysis gateway. |
| `apps/web/src/services/task-execution-api.ts`, `task-analytics-api.ts` | Typed persistent execution/analytics boundaries; no localStorage business workflow. |
| `components/tasks/task-workroom-page.tsx`, `submit-work-page.tsx`, `task-history-page.tsx` | TSM-10/11/12 route components now read persisted execution state. |
| `components/tasks/task-execution-files.tsx`, `forge-statistics.tsx`, `proposal-analytics-panel.tsx` | Scoped private files, descriptive chart primitives and TSM-08/09 analytics. |
| `components/insights/task-marketplace-analytics.tsx`, `app/insights/tasks/page.tsx` | DS-04 persisted analytical surface; older prototype component is no longer the route target. |
| `services/analytics/src/forge_insights.py`, `src/main.py` | Descriptive FORGE calculations/new routes; existing publisher/discovery/TROVE routes preserved. |
| `supabase/migrations/20261210150000_forge_execution_attachment_links.sql` | Undeployed additive attachment/revision relationship/constraint/index candidate; no new bucket or policy. |
| `tests/backend/TaskExecutionRules.Tests`, `tests/integration/be_tsm_06_08_smoke.ps1`, analytics tests | Policy matrix, read-only database preflight and cumulative HTTP/analytical regression checks. |

The required workroom schema is now deployed and postflight verified; the restricted API role still cannot inspect hosted history/Storage (`42501`), while approved management MCP can. Normalized profile-skill availability and shared notification integration remain dependencies. Group evidence and manual acceptance: [BE-TSM-06](database/BE_TSM_06_VERIFICATION.md), [BE-TSM-07](database/BE_TSM_07_VERIFICATION.md), [BE-TSM-08](database/BE_TSM_08_VERIFICATION.md). Later dated evidence supersedes earlier browser-local workroom descriptions.

`tests/backend/ForgeNotificationChecks` provides read-only FORGE notification reference/recipient/source/duplicate preflight and postflight, using existing local API configuration. Migration completion remains blocked on approved maintainer access; the local two-type seed is unchanged. Deployment decision rules and acceptance matrix are recorded in [notification verification](database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

FORGE notification investigation (2026-12-10): receipt/selection records exist in `app.notification`, but the shared page/bell still use browser-local `services/notifications.ts` and there is no shared retrieval API. `TaskProposalEndpoints.RejectOtherPendingProposals` now generates guarded rejection notices from rows changed during selection. Reference-data deployment and shared API/page integration require Zeeshan's coordination; see [notification evidence and handoff](database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

BE-TSM-05 assignment inspection (2026-12-10): proposal acceptance, solver identity and assignment were verified in hosted records. `/dashboard/tasks/work/[taskId]` still delegates to `TaskWorkroomPage` and browser-local `services/task-workroom.ts`; persisted workroom integration remains BE-TSM-06. See [assignment evidence](database/BE_TSM_05_ASSIGNMENT_VERIFICATION.md).

BE-NPM-07 adds `apps/api/TroveDiscoveryEndpoints.cs` for public bounded search,
taxonomy and facets, and `tests/integration/be_npm_07_public.ps1` for read-only
hosted-data acceptance. Public route adapters use `src/services/public-product-api.ts`.

> Current-source reference. This document describes the repository layout as it exists now. For product/implementation status, see `CONTEXT.md` and `workflow.md`; for setup, see `docs/DEVELOPMENT.md`.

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

## FORGE integration restoration — 2026-12-10

- PR #16 left the established FORGE endpoint mappers out of `apps/api/Program.cs`. Restored task authoring, attachments, publisher management, discovery, and preserved proposal endpoint registrations.
- `apps/web/src/app/auth/login/page.tsx` now initializes `useRouter` for successful profile-sync navigation. `services/task-discovery.ts` retains the stored task slug rather than replacing it with the UUID.
- `task-discovery.css` and `posted-tasks.css` imports remain intact; the apparent FORGE UI regression was the existing error/unavailable presentation caused by API 404 responses, not a removed FORGE stylesheet.
- Local verification passed database health, public discovery/references, and anonymous protected-route boundaries. Authenticated browser acceptance remains pending.

### BE-TSM-04/05 persistent proposal reconnection

`TaskProposalEndpoints.cs` provides JWT-protected persistent proposal routes. The existing proposal form, My Proposals, and publisher review pages now use the `task-api.ts` client boundary instead of browser-local proposal records. The form resolves a persisted task by slug or UUID, writes with its UUID, checks live availability/ownership and persisted duplicate proposals, and no longer uses the fixed prototype date. FORGE CSS sources/imports remain present; visual browser acceptance was not available in this session and is pending.

The publisher dashboard links a positive persisted proposal count to the UUID-based owner review route. `services/analytics/src/main.py` hosts the private `POST /forge/publisher-summary` route consumed through `TaskPublisherEndpoints`, while `publisher.py` retains the Pandas/NumPy calculation. The local analytics process must be started separately; the browser never calls it directly.

## FORGE independent final audit ? 12?13 December 2026

`apps/web/src/lib/forge-pricing.ts` centralizes early price-contract feedback and PKR display preserving two decimal places. Seven existing FORGE components reuse it; API decimal validation remains authoritative. Added `tests/frontend/forge-pricing-regressions.cjs` (45 assertions) and `tests/integration/forge_final_readonly_audit.py` (100 read-only HTTP assertions over 39 actual route templates). Existing publisher/execution console tests now include exact negotiation boundaries and rollback-safe dual-role/seller isolation checks. No API implementation, dependencies, routes or schema changed in this audit.

Fresh source/build/database/security evidence, complete audit-only file inventory, coverage gaps, exact URLs and browser limitations: [final audit](database/FORGE_APPROVED_ENHANCEMENT_20261212.md#final-independent-audit--1213-december-2026). The earlier cumulative enhancement inventory is historical, not this audit's delta.

## FORGE pending DS completion - 13 December 2026

The two final analytics gaps are completed without schema changes. `TaskAnalyticsEndpoints.SkillAvailabilitySql` aggregates eligible distinct solver declarations; `forge_insights.py` computes keyed demand/profile ratios and optional publisher-task compensation series. Existing analytical endpoints/contracts are extended, not duplicated. New shared `components/tasks/forge-grouped-bar-chart.tsx` renders both comparisons; Review Proposals alone mounts individual compensation bars. Tests added: `test_forge_pending_ds.py`, `forge-pending-ds.cjs`, `PendingDsDatabaseChecks.cs` with existing console dispatch. Full files/evidence/limitations: final completion section of `database/FORGE_APPROVED_ENHANCEMENT_20261212.md`.
