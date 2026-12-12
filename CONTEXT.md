# CONFLUMIX — Project Context

## Dated implementation note - 2026-12-11

Latest hosted checkpoint: Supabase MCP OAuth recovery succeeded. Full project/
history/schema/default-grant/Storage preflight preceded one-time FORGE applies
20261211084837 and 20261211084847. Local SQL filenames now match hosted versions;
no runtime grant or business record was changed. Ten rollback-only actual-role
constraint checks and post-deployment API smoke/live analytics comparisons pass.
Authenticated/browser acceptance and coordinated integration with newer main
remain pending. This supersedes older "no migration applied" candidate statements.

FORGE BE-TSM-04–05 is merged in main `6dfc4e2` (PR #17). Branch `feature/forge-be-tsm-06-08` contains an execution/analytics implementation candidate with explicit undeployed schema and authenticated/browser acceptance limits; see the dated structure/flow/security notes and BE_TSM_06/07/08 verification reports. The approved SRS, Blueprints and Data Science Enhancement documents are now present in ignored `For Agents` and their FORGE sections were inspected. Older statements below that these private sources were unavailable or that the API/analytics are health-only describe historical inspection, not the current checkout. No hosted migration or new domain record was applied/created during this candidate implementation.

> **Purpose:** Preserve project identity, rationale, business model, architectural intent, implementation evidence, history, and open questions for future team members. Operational coding rules are in [`AGENTS.md`](AGENTS.md). This document must be read with the current source: status can change, and a route or specification alone does not prove a workflow is complete.

## 1. Document purpose and status vocabulary

This is the project knowledge record, complementary to `AGENTS.md`. `AGENTS.md` tells agents how to work; `CONTEXT.md` explains what CONFLUMIX is, why it exists, how its modes relate, and what has actually been built.

Use these labels:

- **Implemented:** verified in current source; note if it is only browser-local/prototype.
- **Partially Implemented:** some workflow surfaces or steps exist; end-to-end behavior is incomplete.
- **Planned:** documented requirement not implemented in current source.
- **Proposed:** suggestion/design option not finalized.
- **Historical:** earlier state or approach superseded by later work.
- **Unknown / Requires Verification:** repository evidence is insufficient.

The repo currently has significant uncommitted user changes. Treat checked files as the inspected checkout, preserve all edits, and re-check Git status before follow-up work.

## 2. Project identity and background

**CONFLUMIX** is “The Multi-Mode Marketplace for Local Exchange.” Its core concept is **one platform, multiple forms of value exchange, one shared data ecosystem**. It is a unified exchange platform, not a conventional academic inventory/management system and not four disconnected applications.

The PRD frames the problem as fragmentation: new product purchases, pre-owned resale, short-term task work, and donation/resource coordination require different channels and rules. Items can remain useful through different ownership/use stages; shared structured activity records can support discovery and responsible descriptive analysis. These are the project rationale and intended benefits, not claims proven by external market research. The PRD explicitly avoids unsupported competitor statistics, uniqueness claims, or quantitative market-impact claims.

One ecosystem is useful because the same participant may buy, sell, offer a skill, donate, request resources, and later transition an item into reuse or donation. Shared identity, location/discovery, activity, moderation and data can reduce disconnected experiences while each mode retains its own rules, fields and lifecycle. The academic value is a real-world problem-solving project through which the team can demonstrate requirements/design, C# algorithms, data preparation/EDA/visualization and client-server/network concepts. SaaS/revenue/commercial reuse are possible future opportunities, not initial deliverables.

## 3. Vision and four modes

| Brand | Functional mode | Tagline | Exchange |
|---|---|---|---|
| **TROVE** | New Product Marketplace | “Discover Products Worth Having.” | New goods sold by individuals and businesses |
| **RELAY** | Pre-Owned Marketplace | “Give Products Another Life.” | Personal second-hand goods and commercial used/refurbished/imported/surplus goods |
| **FORGE** | Task and Skill Marketplace | “Turn Skills Into Solutions.” | Short-term practical problems solved through proposals and manually selected workers |
| **HAVEN** | Donation and Social Impact Marketplace | “Connecting Resources With Real Needs.” | Usable resources connected with eligible organizations and reviewed needs |

Local discovery/location is shared capability, never a fifth mode. Brand names are finalized for presentation, while existing paths and requirement prefixes (`new-products`/`NPM`, `reuse`/`RUS`, `tasks`/`TSM`, `donations`/`DON`) remain compatibility-sensitive.

### 3.1 TROVE

Buyers find and purchase new items. Seller onboarding is an intentional participation choice; registration creates an ordinary buyer. A seller may choose TROVE, RELAY, or both. For both, TROVE profile/category onboarding comes first; separately recorded Reuse interest does not become a second profile automatically. Category setup supports custom typed attributes. After category setup, the workflow goes to the Seller Center/dashboard, where structured side navigation offers listing creation, management, orders, returns, promotions, bulk tools, history, import/export, storefront/profile/category settings and mode expansion.

Shop sections are flat seller-defined storefront groups, maximum 30 per store, no nesting; distinct from product categories. Listing forms can assign a section; storefront filters preserve an All Products view including unassigned listings. Do not infer that all sellers require formal incorporation documents, and do not claim verification is absent: participation/verification policy may apply by context and remains subject to the PRD and current implementation.

### 3.2 RELAY

Supports **individual** sellers moving personal possessions and **commercial traders** selling used, refurbished, imported or surplus stock. Preserve the two seller categories. Product condition, category facts, known defects/repair, listing availability, price history and handover requirements are meaningful. Negotiation is a sequence of offers/counteroffers. Offer agreement, purchase/transaction, reservation, inspection and physical handover are distinct milestones. Acceptance must not imply delivery or completed handover.

### 3.3 FORGE

Task owners publish short-term temporary problems and expected outcomes; workers with relevant skills discover them and submit proposals; owners manually compare/select a worker. The goal is bounded practical work, not conventional long-term freelancing, employment, agency operations or project management. Task publication, proposal, manual selection, assignment, execution, deliverable submission, review, revision, completion and cancellation remain distinguishable. No automatic AI selection or ranking is approved.

### 3.4 HAVEN

Eligible welfare organizations publish needs; donors/contributors and participating sellers provide resources. Partial/full contributions and sponsored/sale-based concepts may be represented. Review/approval, matching, allocation, sponsorship, handover and completion have separate meanings. Do not imply legal charity certification, tax deductibility, government validation, payment integration, guaranteed delivery or platform-run physical fulfillment without verified implementation and approval.

## 4. Shared platform capabilities and cross-mode lifecycle

Shared capabilities in the requirements/UI include accounts/auth, profiles/public identity, contextual marketplace participation, settings, saved items, notifications, activity, reviews, verification/moderation, admin controls, location-aware discovery, data collection and analytics. They should be shared implementations where mechanics genuinely overlap; they must not flatten domain workflows. Local discovery is an aggregation/filtering layer across modes.

Approved item/resource transition directions:

1. **TROVE → RELAY** when a new item later enters pre-owned exchange.
2. **TROVE → HAVEN** when a new item becomes an eligible contribution.
3. **RELAY → HAVEN** when an eligible pre-owned item becomes a contribution.

FORGE is not an item lifecycle path. A transition is a meaningful event, not a category rename. Preserve source identity/reference, destination record, participant/ownership context, actor, timestamp, reason and history; prevent duplicate active availability and conflicting ownership. A transition request is not itself a completed physical transfer. The frontend has lifecycle/activity/confirmation surfaces and local service records; there is no authoritative backend transaction or database enforcement yet.

## 5. Roles and participation

One account can act contextually as buyer, TROVE/RELAY seller, task owner, worker/solver, donor/contributor, receiving organization, or administrator. Permissions depend on ownership, verified/eligible state and business lifecycle. Avoid a permanent mutually exclusive “user type” model. Seller intent must be separate from ordinary registration. Organizations and admin actions need server-side authorization in production. Public profile data must not expose private contact/activity or verification details by default.

## 6. Core decisions and rationale

| Decision | Why it matters |
|---|---|
| Exactly four finalized modes; discovery is shared | Maintains a coherent product identity without turning navigation/search into another business mode. |
| One platform identity, distinct domain workflows | Shared data and access, without pretending an order, offer, task, and donation use one lifecycle. |
| Seller participation is intentional; buyer-first registration | Avoids granting a shop-management surface to ordinary buyers; seller intent and onboarding progress are distinct. |
| Both-mode seller onboarding completes TROVE first | Establishes the supported setup sequence while retaining separate Reuse interest/profile state. |
| Category custom attributes and post-category dashboard | Supports category-specific listing needs and gives sellers a stable operational home after setup. |
| TROVE sections are flat, max 30 | Keeps storefront organization predictable and manageable; sections are not nested taxonomy. |
| RELAY separates individuals and traders | Their inventory context and seller needs differ; do not impose identical assumptions. |
| RELAY transaction phases remain distinct | Negotiation, agreement, purchase, reservation and physical handover are not equivalent events. |
| FORGE is short-term and manually selected | Keeps the product focused and selection explainable; no AI hiring/matching engine is approved. |
| HAVEN lifecycle preserves governance states | A proposed or approved resource is not necessarily matched, allocated, sponsored or delivered. |
| Cross-mode transitions preserve provenance | Enables continuity and lifecycle analytics without unrelated duplicate records. |
| Analytics are descriptive and evidence-based | Academic analysis must reflect recorded events and data limitations, not speculative predictions. |
| Backend is authoritative for security and business invariants | Browser routes/local storage can be changed by a user and cannot guarantee ownership, atomicity or concurrency. |

## 7. Data Science and analytics strategy

The intended data pipeline is marketplace activity/operational database → authorized structured CSV/Excel or service dataset → validation and cleaning → transformation → EDA → descriptive statistics/aggregation → Matplotlib/Seaborn visualization → analytical reporting. Intended tools: Python, Pandas, NumPy, Matplotlib, Seaborn; FastAPI is the planned service boundary.

Areas: TROVE supply/listings/orders and return causes when valid denominators exist; RELAY conditions, prices and completed transaction data; FORGE recorded task categories/skills, proposals and outcomes; HAVEN needs, contributions and unmatched/matched/allocated/fulfilled resources; local patterns; cross-mode product lifecycle transitions. Separate listing counts from sales, proposals from completed work, claims from handover, and asking-price change from market price/demand. Document date ranges, source, denominator, quality and sample limitations. Predictive ML/DL is neither an established core requirement nor evidenced implementation.

**Current status:** frontend insight pages and local summary services exist for several modes. No Python source, FastAPI endpoint, operational extraction contract or deployed analytics service was found. Thus full data pipeline and service integration are Planned, while some local descriptive UI is Implemented as a prototype.

## 8. Technology and architecture

| Layer | Intended/approved technology | Current repository evidence |
|---|---|---|
| UI | Next.js, React, TypeScript | Implemented in `apps/web` |
| Styling | Tailwind CSS | Tailwind 4 installed; substantial authored CSS is also in use |
| API | C#, ASP.NET Core Web API | Minimal .NET 10 portability scaffold in `apps/api` (`/` and `/health` only); no domain endpoints |
| Database | PostgreSQL, Supabase managed services | `docs/database/` design draft and migration plan; no applied migrations or DB access implementation |
| Identity | Supabase Auth | JS client and env placeholders exist; frontend SSR integration present; no backend token validation |
| Analytics | Python, FastAPI, Pandas, NumPy, Matplotlib, Seaborn | Minimal FastAPI portability scaffold in `services/analytics` with pinned requirements; no analytics endpoints |
| Version control | Git/GitHub | Git history and remote refs present |
| Frontend hosting | Vercel | Intended target; deployment config/evidence not found in inspected files |
| API/analytics hosting | Undecided | Do not invent a host |

Observed web package versions: Next `16.4.2`, React/React DOM `19.3.1`, TypeScript `5.9.3`, Tailwind `4.3.3`, `@supabase/supabase-js 2.118.0`, ESLint `9.39.5`, plus `exceljs` and `xlsx`. `package-lock.json` is present. App scripts are `dev`, `build` (both `--webpack`), `start`, `lint`, `typecheck`; no npm test command. `next.config.ts` only enables React strict mode. `apps/web/.env.example` contains placeholder public Supabase URL/anon key. The nested `apps/web/AGENTS.md` requires reading installed Next docs under `node_modules/next/dist/docs/` before editing due to version-specific breaking changes.

Intended service direction: browser → Next.js → HTTPS REST → ASP.NET API → PostgreSQL; Supabase Auth supplies identity; optional API-to-FastAPI call handles descriptive analysis. API should validate tokens and own domain authorization, data validation and transactions. This communication is **Planned**, not operational. There is no confirmed DB library/ORM, schema or migration tool, API contract, file storage, API deployment target, analytics deployment, or CI workflow. `docs/TRD.md` contains a detailed proposed design and open decisions, but explicitly should not be read as proof of implementation.

## 9. Frontend structure, routes and implementation inventory

Next App Router source lives in `apps/web/src/app`. Route entries generally delegate to typed page components under `src/components`; local service boundaries, domain data, and types are in `src/services`, `src/data`, and `src/types`. Root layout imports `globals.css` and `public.css`. Key component families: `account`, `admin`, `auth`, `donations`, `insights`, `products`, `public`, `reuse`, `seller`, `store`, `system`, `tasks`. Use these patterns and route-specific layouts, not duplicated page shells.

### 9.1 Route inventory verified from `src/app`

- **Shared/public/auth:** `/`, `/access-denied`, `/privacy`, `/terms`, `/become-a-seller`, `/auth/login`, `/auth/register`, `/auth/forgot-password`, `/auth/reset-password`, `/auth/verify-email`, `/auth/required`, `/dashboard`, `/discover`, `/marketplace`, `/search`, `/users/[userId]`, `/stores/[storeId]`.
- **Account:** `/account/activity`, `/account/exchange-activity`, `/account/items/[itemId]/lifecycle`, `/account/items/[itemId]/transition`, `/account/notifications`, `/account/orders`, `/account/profile`, `/account/reviews`, `/account/saved`, `/account/settings`, `/account/verification`.
- **Admin:** `/admin`, `/admin/activity`, `/admin/listings`, `/admin/reports`, `/admin/verifications`.
- **TROVE public/authoring:** `/new-products`, `/new-products/browse`, `/new-products/[productId]`, `/new-products/sell/new`, `/new-products/sell/[productId]/edit`, `/new-products/sell/[productId]/quality`.
- **TROVE seller:** `/dashboard/new-products`, `/dashboard/new-products/activity`, `/dashboard/new-products/bulk-preview`, `/dashboard/new-products/import-export`, `/dashboard/new-products/orders`, `/dashboard/new-products/orders/[orderId]`, `/dashboard/new-products/products`, `/dashboard/new-products/promotions`, `/dashboard/new-products/returns`, `/dashboard/new-products/sections`, `/dashboard/new-products/test-data`, `/dashboard/seller-center/setup`, `/dashboard/seller-center/new-products/categories`.
- **RELAY:** `/reuse`, `/reuse/browse`, `/reuse/[itemId]`, `/reuse/[itemId]/offer`, `/reuse/offers/[offerId]`, `/reuse/handover/[transactionId]`, `/reuse/sell/new`, `/reuse/sell/[itemId]/edit`; `/dashboard/reuse`, `/dashboard/reuse/analytics`, `/dashboard/reuse/listings`, `/dashboard/seller-center/reuse/categories`.
- **FORGE:** `/tasks`, `/tasks/browse`, `/tasks/new`, `/tasks/[taskId]`, `/tasks/[taskId]/edit`, `/tasks/[taskId]/propose`; `/dashboard/tasks/posted`, `/dashboard/tasks/posted/[taskId]/proposals`, `/dashboard/tasks/proposals`, `/dashboard/tasks/work/[taskId]`, `/dashboard/tasks/work/[taskId]/history`, `/dashboard/tasks/work/[taskId]/submit`.
- **HAVEN:** `/donations`, `/donations/needs/new`, `/donations/needs/[needId]`, `/donations/new`, `/donations/resources`, `/donations/resources/[resourceId]`, `/donations/resources/[resourceId]/claim`, `/donations/[resourceId]/edit`; `/dashboard/donations`, `/dashboard/donations/bulk`, `/dashboard/donations/claims`, `/dashboard/donations/handover/[handoverId]`, `/dashboard/donations/import-export`, `/dashboard/donations/matching`.
- **Insights:** `/insights`, `/insights/donations`, `/insights/new-products`, `/insights/reuse`, `/insights/tasks`.

Routes indicate screens, not necessarily completed end-to-end workflows. Some are intentionally safe unavailable states pending required records/services. Consult implementation journal and mode services.

### 9.2 Status by area

| Area | Status and evidence | Incomplete/dependency |
|---|---|---|
| Shared shell/discovery/account | **Implemented prototype**: routes and public/account components; typed browser data/services | Backend persistence, live notifications/GPS, production profile and privacy enforcement |
| Authentication | **Supabase SSR frontend integration**: `@supabase/ssr` browser/server clients, cookie refresh proxy and callback route; no localStorage auth fallback or demo credential | No ASP.NET Core token validation/authorization; backend remains absent |
| TROVE seller onboarding | **Implemented prototype**: intentional intent, TROVE-first path, category setup/custom attributes, dashboard and sidebar; `services/seller-onboarding.ts`, `seller-setup.ts` | Records keyed locally; backend ownership/validation/permissions absent |
| TROVE shop/listings/sections | **Implemented prototype**: sections create/rename/reorder/delete, max 30, listing assignment/storefront filtering | No DB transactions/API; prototype validations require server/database reproduction |
| TROVE orders/returns/promotions/import/bulk | **Partial/prototype**: browser-local typed models and workflows; demo order service but no checkout route/persistent cart; local bulk safe preview/rollback, import/export and promotion rules | Real checkout, stock concurrency, returns buyer workflow, payments/refunds, authoritative analytics absent |
| RELAY listings/discovery/dashboard | **Implemented prototype**: local listings, condition/attributes, seller dashboard/analytics and filters | Commercial/individual production onboarding and backend storage/auth absent |
| RELAY negotiation/handover | **Partial**: pending offers/counteroffers and status display; price benchmark insufficient-data state; handover safe unavailable | Accept/reject/reservation expiry/transaction, inspection and physical handover not complete; threshold unresolved |
| FORGE task/proposal/execution | **Substantial prototype**: manual proposal selection, single selected solver, workroom, versioned submission, revision/completion/cancel/history (`workflow.md` Groups 24–30) | Browser-local records/guards; no API authorization, durable file storage/uploads, payment or server concurrency |
| HAVEN | **Substantial frontend prototype**: resource/need, claim, dashboard, matching, bulk/import-export, handover screens/services | Verify lifecycle per service; no production verification/governance, backend transactions or delivery integration |
| Cross-mode lifecycle | **Partial prototype**: activity, item lifecycle and transition routes/service | No API atomicity, durable provenance/duplicate enforcement |
| Analytics | **Partial UI**: frontend insight pages and limited local summaries | Python/FastAPI pipeline and verified operational datasets absent |
| Admin | **Frontend views implemented**: verification, moderation/listings/activity/report surfaces | Server-side admin authorization and trusted governance actions absent |
| ASP.NET API / DB | **Scaffold only**: `apps/api` has a .NET 10 health/identity scaffold and config examples; `docs/database/` has a design draft and migration plan | Domain API, DB access, applied migrations and auth integration pending |
| Analytics service | **Scaffold only**: `services/analytics` has a FastAPI health/identity app and pinned dependency manifests | Analysis pipeline, notebooks/tests beyond health, endpoints and deployment pending |
| Portability | **Documented**: `docs/DEVELOPMENT.md` gives PowerShell commands; WSL is optional tooling | No CI, no enforced cross-platform test matrix yet |

## 10. Persistence, auth and data boundaries

Frontend models/services are useful workflow evidence but not finalized DB schema. Prototype localStorage often scopes by authenticated email; production should use immutable user IDs. `NEXT_PUBLIC_SUPABASE_URL` and `NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY` are public client config, not secrets; never expose service-role/database credentials. Do not treat Supabase JS presence as proof that all records persist to Supabase. Client guards and Proxy checks are UX/privacy protections, not authorization.

Backend must enforce domain ownership, eligibility, explicit state transitions, database uniqueness, safe inventory/offer/claim concurrency, audit trail and idempotency. Each cross-mode transition must preserve source/destination traceability. The implementation strategy should map the real route/component/service contract into an API slice, then replace one service at a time without destabilizing the other route groups.

## 11. Academic course integration

- **Software Engineering:** current PRD, draft TRD, UI brief, workflow documentation, route/use cases and planned modeling/verification. No complete SRS or diagram package was found in this checkout (see §12).
- **Data Structures and Algorithms in C#:** intended credible examples include search, filtering, sorting, pagination, deterministic eligibility/matching and efficient data access. C# project is absent; do not claim algorithms implemented.
- **Introduction to Data Science:** intended record collection, cleaning, EDA, descriptive statistics, aggregation and plots in Python. Analytics code is absent.
- **Computer Networks:** intended HTTPS browser/API, REST request/response, server/database and API/analytics communication. These operational services are not yet in repo.

Do not add artificial algorithms/services solely to satisfy a label. Explain actual code and academic mapping when backend/analytics arrive.

## 12. Requirements, SRS and diagrams

`docs/requirements/PRD.md` is the product requirements baseline (15 main numbered sections including goals, four domains, shared behavior, analytics, functional/non-functional requirements, business rules and acceptance). It is not the requested 16-chapter SRS. `docs/TRD.md` is Version 1.0, dated 2026-10-16, draft for confirmation; its original repository evidence snapshot describes an empty scaffold, but later sections include frontend prototype boundary notes. `docs/UI/UX_brief.md` is the detailed visual/accessibility reference, with stale initial scaffold statements in §30.1. `workflow.md` is the dated/grouped implementation record. `README.md`, `docs/context.md` and `docs/structure.md` also have scaffold-era status claims and should not be relied on for present implementation state.

No complete 16-chapter SRS or actual diagrams were found; `docs/diagrams` has only `.gitkeep`. The requested diagram set (context, DFD 0/1, high-level architecture, component, deployment, registration/participation and per-mode activities, cross-mode sequence, moderation swimlane, ERD, class/use-case and master workflow swimlane) is **not verified/present in this checkout**. It may exist elsewhere; ask for its authoritative location rather than inventing or claiming it. Create academic deliverables from current approved PRD if needed.

## 13. History and Git evidence

Current visible history gives a grounded sequence:

| Commit | Milestone label |
|---|---|
| `933df9b` | Repository structure/specifications |
| `c9e1d18` | Web application authentication/shared platform/docs |
| `e2b46e6` | TROVE frontend |
| `882210e` | FORGE/“soft-skills” task flows and merge resolution |
| `cd03c91` | RELAY pre-owned marketplace |
| `bd39c0f` | HAVEN social impact |
| `f2d9277` | Shared buyer experience |
| `4cf1571` | Analytics/cross-mode integration |
| `e37fb88` | Admin moderation |
| `67cc5ba` | System utility states |

This is a commit-title timeline, not proof all roadmap requirements are complete. Earlier docs that say “initial documentation phase” reflect the historical state before these feature commits. Remote feature branch references exist, but the only local branch at inspection is `main`, tracking `origin/main`.

The supplied prior-context note names GitHub repository `imzeesh-mughal1044/CONFLUMIX`, prior branch work/stash conflicts (`next-env.d.ts`, `xlsx`, `public.css`, `public-shell.tsx`, `workflow.md`) and earlier local path. Treat those as **Historical context from the project request**: current Git history corroborates frontend feature branches/merges, but this checkout alone does not establish all prior stash/conflict details, PR discussions, team assignments, or who resolved each issue. Do not convert those references into dated current facts.

At this inspection, many tracked files were modified and `apps/web/src/components/seller/seller-workspace.tsx` was untracked. Existing work must be preserved. No PR metadata was queried; commit subjects show PR-like numbers but not full discussion/approval rationale.

## 14. Finalized, superseded and unresolved decisions

**Finalized in project context/PRD:** four modes and names; shared discovery; buyer-first and intentional seller onboarding; TROVE-first if both selected; custom category attributes; dashboard after setup; structured Seller Center navigation; 30 flat shop sections; RELAY individual/commercial distinction; manual FORGE selection and short tasks; HAVEN separate governance/fulfillment states; three lifecycle transitions; descriptive analytics.

**Historical/superseded:** early README/context/structure/TRD/UI notes describe app as unscaffolded. They were accurate at the initial docs commit but conflict with current Next source and subsequent feature commits. Current frontend exists; backend and analytics still do not. Earlier “Soft Skills Marketplace” wording is a functional/feature-history label for the finalized FORGE mode, not a fifth or replacement mode. Technical route names remain.

**Not established or open:** complete SRS/diagram package location; exact four member names/assignment (project context states four members but names/roles are unsupported); API host, Supabase token validation and ASP.NET identity mapping, DB access/migrations, API contract, object storage, analytics deployment/extraction/refresh, RELAY reservation expiry and benchmark sample threshold, licensed font assets, icon library, logo vector source, short FORGE nav label, final orange contrast/breakpoint policy. These require source/docs or project leader confirmation; do not guess.

## 15. Current roadmap

1. Reconcile stale overview status in README/context/structure/UI brief with current source and this document.
2. Confirm backend auth/token, schema/migration, API contract and first vertical slice.
3. Build one frontend-driven ASP.NET/PostgreSQL flow with server-side ownership/state validation and tests.
4. Migrate browser-local services incrementally, retaining working UX and explicitly identified demo fixtures.
5. Add operational data export/analytics after data definitions, quality and privacy boundaries are agreed.
6. Recover/create the academic SRS and diagrams from authoritative requirements if required by supervisor.

## 16. Sources and confidence

Primary evidence inspected: `docs/requirements/PRD.md`, `docs/TRD.md`, `docs/UI/UX_brief.md`, `docs/context.md`, `docs/structure.md`, `README.md`, `workflow.md`; route/component/service/data/type trees under `apps/web/src`; `apps/web/package.json`, lockfile, `.env.example`, `next.config.ts`, nested `apps/web/AGENTS.md`, auth helper, global/public CSS; placeholder backend/analytics/diagram directories; frontend scripts; Git status, local/remote branch listing and commit log.

Product vision, intended participant roles, and approved workflows come from PRD and supplied project context. Implementation status comes from current source, workflow journal and repository structure. The previous-conversation-specific history, team identities/assignments and unseen SRS/diagrams could not be independently recovered. Recheck current source before relying on any “implemented” label in a future session.

## 17. Relationship to AGENTS.md

Read [`AGENTS.md`](AGENTS.md) for coding-agent conduct, safety, frontend consistency, Git handling, explicit restrictions and practical workflow. Read this file for project context. They intentionally overlap only on essential guardrails; neither replaces the PRD (what the product should do), TRD (technical intent), UI brief (visual rules), or `workflow.md` (implementation chronology).


