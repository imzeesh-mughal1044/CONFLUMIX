# CONFLUMIX — Agent Handover

> Read this before coding. It is the operational guide. Read [CONTEXT.md](CONTEXT.md) for project background, decisions, implementation inventory, and history before significant changes. Then inspect relevant source and specifications. Current source and dated implementation notes supersede stale scaffold-era summaries.

## 1. Project identity and purpose

CONFLUMIX is a unified multi-mode local exchange marketplace: **one platform, multiple forms of value exchange, one shared data ecosystem**. It is a Semester 3 BS Data Science group project involving Software Engineering, Data Structures and Algorithms in C#, Introduction to Data Science, and Computer Networks.

| Brand | Functional mode | Tagline |
|---|---|---|
| TROVE | New Product Marketplace | Discover Products Worth Having. |
| RELAY | Pre-Owned Marketplace | Give Products Another Life. |
| FORGE | Task and Skill Marketplace | Turn Skills Into Solutions. |
| HAVEN | Donation and Social Impact Marketplace | Connecting Resources With Real Needs. |

Use branded names in user-facing copy. Local discovery is shared platform capability, **not a fifth marketplace**. Preserve distinct workflows and compatibility-sensitive technical names/routes (`NPM`, `RUS`, `TSM`, `DON`; `new-products`, `reuse`, `tasks`, `donations`).

## 2. Vision and principles

One account can participate in multiple contextual roles. Shared accounts, discovery, activity, notifications and analytics coexist with mode-specific rules and lifecycle. Preserve item identity, ownership, references and history during cross-mode transitions. A rendered screen or browser-local prototype is not evidence of durable storage, server authorization, real fulfillment or production integration. Use real data, describe limitations and avoid fabricated status/analytics. Keep scope feasible for a four-person semester team; descriptive data science, not predictive ML/DL, is the baseline.

## 3. Four marketplace modes

### TROVE

Buyers purchase new products from individual or business sellers. Registration creates a buyer only. Seller onboarding begins by intentional choice; available seller intents are TROVE, RELAY or both. Both means TROVE onboarding first; Reuse interest remains separately tracked. TROVE setup supports a shop/storefront, category setup, typed custom category attributes, listing authoring/editing, inventory fields, promotions, bulk/import-export, orders and returns. After category setup land at the Seller Center dashboard, not product authoring. Seller Center uses grouped side navigation. Shop sections are flat, store-scoped, optional listing organization, maximum 30 and not nested/categories.

Implemented route families include `/new-products`, `/new-products/browse`, `/new-products/[productId]`, `/new-products/sell/new`, `/new-products/sell/[productId]/edit`, `/new-products/sell/[productId]/quality`; `/dashboard/new-products` and children `products`, `orders`, `orders/[orderId]`, `sections`, `activity`, `promotions`, `returns`, `bulk-preview`, `import-export`, `test-data`; setup `/dashboard/seller-center/setup` and `/dashboard/seller-center/new-products/categories`; storefront `/stores/[storeId]`. See `src/components/products`, `seller`, `store`; services/types/data matching those areas.

Important boundaries: browser-local seller/listing state; no persistent checkout/cart route despite a local order creation service; no multi-seller checkout, real payment/refund/shipping, inventory decrement, buyer return submission, or backend concurrency. Development test-data route is not production navigation. Local analytics are limited to evidence available in browser records.

### RELAY

Individuals sell personal second-hand goods; commercial traders can sell used, refurbished, imported or surplus inventory. Keep seller type distinction; do not require every seller to provide incorporation documents. Condition, attributes, defects/repair, availability, offers, reservation, purchase and handover are separate concepts/states.

Routes include `/reuse`, `/reuse/browse`, `/reuse/[itemId]`, `/reuse/[itemId]/price-benchmark`, `/reuse/handover/[transactionId]`, `/dashboard/reuse`, `/dashboard/reuse/listings`, `/dashboard/reuse/analytics`, `/dashboard/seller-center/reuse/categories`. Core implementation: `components/reuse`, `data/reuse.ts`, `services/reuse*`, `services/reuse-offers.ts`, `types/reuse.ts`.

Current offers/counteroffers are private browser-local records; prototype supports pending proposals and participant/latest-proposer checks. Acceptance/rejection, response after counter, reservation/expiry lock, purchase, inspection, physical handover and authoritative completed transaction workflow are not complete. Handover route intentionally shows unavailable state absent accepted offer/reservation/transaction. Benchmark has insufficient evidence because no backend/analytics or completed-transaction dataset exists. Current seller analytics derive listing counts/category volume/asking-price reductions only, not sales or demand.

### FORGE

Short-term task owners publish temporary problems; workers have skills, discover tasks and propose; task owners manually select one. This is not long-term freelancing/employment. No AI matching/ranking/automatic selection. Work includes proposal review, assignment, execution, deliverable versioning, revision, completion/cancellation and real activity history.

Routes include `/tasks`, `/tasks/[taskId]`, `/tasks/[taskId]/propose`, `/dashboard/tasks/posted`, `/dashboard/tasks/posted/[taskId]/proposals`, `/dashboard/tasks/proposals`, `/dashboard/tasks/work/[taskId]`, `/dashboard/tasks/work/[taskId]/submit`, `/dashboard/tasks/work/[taskId]/history`. UI in `components/tasks`, data/services/types in similarly named `tasks` modules.

Browser prototype supports owner review without scores, manual selection of exactly one proposal, selected solver workroom, submissions (no file upload—no secure object storage), revision, completion/cancellation and owner/solver-scoped history. Browser local storage/session checks are not production authorization. Analytics should use actual tasks/skills and outcomes; Python service is absent.

### HAVEN

Connect eligible welfare organizations and documented resource needs to donors/contributors and participating sellers. Organization profile and verification status are distinct; simulated/manual verification is not legal certification. Conceptual workflow includes needs/resources, publication/discovery, direct/partial/sponsored contribution, optional sale-based contribution, approval, matching, allocation, handover and impact. Proposed, approved, matched, allocated, sponsored and physically handed-over/completed states must remain distinct.

Routes include `/donations`, `/donations/needs/new`, `/donations/needs/[needId]`, `/donations/new`, `/donations/resources`, `/donations/resources/[resourceId]`, `/donations/resources/[resourceId]/claim`, `/donations/[resourceId]/edit`; `/dashboard/donations` and children `bulk`, `claims`, `matching`, `import-export`, `handover/[handoverId]`. See `components/donations`, `data/donations*`, `services/donation*`, `types/donations.ts`.

Frontend local/demo behavior does not prove government integration, charity certification, tax deductibility, payment gateway, guaranteed delivery, or physical fulfillment by platform.

## 4. Shared capabilities

Shared profile, public identity, account activity, notifications, saved items, reviews, discovery/search, location, admin and dashboard surfaces exist in frontend. Routes include `/discover`, `/marketplace`, `/search`, `/dashboard`, `/account/*`, `/users/[userId]`, `/admin/*`. Discovery aggregates modes without creating another marketplace. Admin pages are not proof of server governance. Protect privacy and scope records to current participant. API must independently enforce authentication, ownership, role, and lifecycle state.

## 5. Cross-mode integration

Approved directions: **TROVE → RELAY**, **TROVE → HAVEN**, **RELAY → HAVEN**. FORGE is not an item lifecycle transition. Purpose: preserve relevant item's identity/history as exchange purpose changes. Production transition should link source and destination records, preserve owner and actor/time/reason/history, prevent duplicates, update availability clearly, and be atomic. Do not mutate source silently or treat request as fulfillment.

Frontend surfaces: `/account/exchange-activity`, `/account/items/[itemId]/lifecycle`, `/account/items/[itemId]/transition`; see account components and `services/item-lifecycle.ts`, `exchange-activity.ts`. Browser-local demonstration only, not backend transaction. Shared notifications/activity/analytics should reference domain records rather than collapse domain states.

## 6. Technology and architecture status

| Area | Established stack | Observed status |
|---|---|---|
| Frontend | Next.js, React, TypeScript, Tailwind | Implemented under `apps/web` |
| API | C#, ASP.NET Core Web API | `apps/api` minimal .NET 10 portability scaffold (`/` and `/health` only); no domain endpoints, auth or DB |
| Database/auth | PostgreSQL/Supabase, Supabase Auth | SDK/config present; design draft and migration plan in `docs/database/`; no applied migrations/policies |
| Analytics | Python/FastAPI/Pandas/NumPy/Matplotlib/Seaborn | `services/analytics` minimal FastAPI portability scaffold with pinned requirements; no analytics endpoints |
| Hosting | Vercel frontend | Agreed target; deployment evidence/config not found |
| API/analytics host | TBD | Do not assume provider |

`apps/web/package.json`: Next `16.4.2`, React/DOM `19.3.1`, TS `5.9.3`, Tailwind `4.3.3`, Supabase JS `2.118.0`, ESLint `9.39.5`, `exceljs`, `xlsx`; lockfile present. Scripts: `dev`, `build` with `--webpack`, `start`, `lint`, `typecheck`. No npm test script. Nested `apps/web/AGENTS.md` requires reading installed Next docs at `apps/web/node_modules/next/dist/docs/` before code changes; follow it.

Intended path: browser → Next UI → HTTPS REST API → PostgreSQL; Supabase Auth provides identity; API validates identity and enforces rules; optional FastAPI analytical service is separate. This is intended, not implemented end-to-end. The C# API and Python service are health-only scaffolds; no domain endpoints, API contracts, applied migrations or integration exist. `docs/TRD.md` is a draft and proposed content is not evidence.

Portability: WSL is optional OpenCode tooling only, never an application requirement. Windows PowerShell setup for every service is in `docs/DEVELOPMENT.md`; do not add Linux-only startup scripts, absolute machine paths, or WSL dependencies. Supabase CLI authentication/link metadata belongs in ignored `supabase/.temp/`; SQL migrations and `supabase/config.jsonc` are version-controlled.

`apps/web/.env.example` documents `NEXT_PUBLIC_SUPABASE_URL` and `NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY`. `apps/web/src/lib/auth.ts` uses Supabase Auth through `@supabase/ssr` browser/server clients; cookie sessions are refreshed by `apps/web/src/proxy.ts` and exchanged in `apps/web/src/app/auth/callback/route.ts`. The localStorage account/session fallback and hardcoded demo seller login have been removed. Many marketplace records remain browser-local and scope by authenticated email; this is a prototype, not Supabase persistence. Route guards are optimistic checks, not authorization. Never place privileged secrets in browser env. Production should use immutable user IDs and server authorization.

## 7. Repository and frontend architecture

```text
apps/web/src/app         App Router route adapters/layouts
apps/web/src/components  shared and mode-specific UI/page components
apps/web/src/data        fixtures and browser prototype data
apps/web/src/lib         auth and validation
apps/web/src/services    typed browser-side service/persistence boundary
apps/web/src/types       domain types
apps/api                 minimal .NET 10 scaffold and config examples
services/analytics       minimal FastAPI scaffold and pinned requirements
supabase                 portable CLI config, migrations and seed (CLI state ignored)
docs                     DEVELOPMENT setup guide, PRD, draft TRD, UI brief, database design
workflow.md              detailed chronological implementation/status notes
tests/frontend           browser scripts; backend/analytics test dirs placeholders
```

Root layout imports `globals.css` and `public.css`. Pages generally render components from `components`; public, account, admin, Seller Center, FORGE and HAVEN use their respective shells/navigation. Reuse the typed domain service boundaries and layouts. Check actual route tree before adding routes; presence of route does not prove complete workflow. Important route families are enumerated in sections 3–5. Analytics-style frontend routes: `/insights`, `/insights/new-products`, `/insights/reuse`, `/insights/tasks`, `/insights/donations`; no Python integration.

## 8. Design/UI conventions

### Permanent marketplace UI preservation checkpoint (2026-12-18)

Read `docs/UI/UX_brief.md` before every development task. Preserve the approved
HAVEN page structure, CSS, Organization Studio and persistent sidebar, navigation,
registration/profile forms, need creation/editing/management, matching, analytics,
cards, buttons, typography, spacing and responsive behavior. Apply the same
preservation requirement to TROVE, RELAY and FORGE. Before changing shared
components, layouts or CSS, inspect their consumers and capture baseline visual
evidence; after repository updates or shared changes, compare affected pages at
desktop, tablet and mobile widths. Correct unintended regressions without
redesigning a marketplace. Report unavailable browser/authenticated coverage
explicitly; source preservation alone is not visual acceptance.

Existing language: calm teal/white/soft-gray surfaces, orange accents, Neue Montreal-first sans, clear hierarchy, restrained shadows, semantic state colors, responsive workspace/dashboard. Tokens in `src/app/globals.css`: brand `#0B5D63`, hover `#08484D`, active `#063A3E`, light `#E2F0F0`; accent `#FF6B2C`; page `#F3F6F6`; border `#DDE4E5`; text `#14201F`, secondary `#526365`, muted `#718083`; semantic success/warning/error/info values also defined. `public.css` includes extensive authored page/mode CSS. Tailwind 4 exists; do not introduce a parallel theme or replace CSS wholesale.

Brand images are in root and app public area; root layout references `/brand/conflumix-favicon.png`. Follow `docs/UI/UX_brief.md` for logo/accessibility rules but note its old scaffold-era status is stale. Existing patterns: labelled forms/inline validation, explicit confirmations, typed statuses, data tables with mobile alternatives, mode-specific cards, async/empty/error/loading components under `components/system`, responsive sidebar/drawer, inline SVG/local icons, modest CSS transitions, reduced motion. Maintain keyboard focus, labels, mobile layout/touch targets, no horizontal overflow. Reuse components and visual language; no redesign or mode-specific palettes without approval.

## 9. Data, API, security and backend strategy

There are TypeScript domain models, not a finalized SQL schema. Search `src/types`, `src/data`, `src/services` before proposing entities: they encode useful prototype rules (category `AttributeDefinition`, store-scoped `ShopSection`, order snapshots/status history, offer participants, task proposal/work versions/events, donation claims/handovers, lifecycle references). These are not final DB design. TRD schema/endpoints are proposed; no ERD or generated API client found.

Validation exists in frontend helpers and services; repeat all validation, authorization, ownership, uniqueness, state-transition, inventory, offers/reservations, moderation and concurrency rules server-side and in DB. Open choices: Supabase token validation/ASP.NET identity, DB library/ORM, migration tool, API error/version contract, file storage, backend hosting. Decide with project lead, using TRD decision register.

Recommended incremental implementation: (1) trace a real UI workflow route→component→service→types/data→PRD; (2) pick one vertical slice with project lead; (3) agree identity/token, API contract/error model and schema/migrations; (4) implement DB constraints and server ownership/state rules; (5) tests for authorization and concurrency; (6) replace one browser service behind its typed boundary; (7) verify existing pages still behave; repeat mode-by-mode; then analytics. Avoid speculative endpoints/schema or a big-bang rewrite. No direct privileged browser-to-database access.

## 10. Data science and academic scope

Current insights pages may calculate limited local summaries; no Python analytics or operational dataset. Planned descriptive topics: TROVE supply/orders; RELAY condition/resale/completed transactions; FORGE actual task and skill demand/outcomes; HAVEN needs, approved/unmatched contributions and handovers; local demand; lifecycle transitions. Workflow: collect authorized structured records → validate/clean → EDA → descriptive statistics/aggregation → Matplotlib/Seaborn visualization → limitations-aware reporting. Use Pandas/NumPy; define source, period, denominator and threshold. Do not call listings sales, proposals completed work, claims deliveries, or prototype counts demand without evidence. Predictive ML/DL is not default.

Academic representation: Software Engineering via requirements, architecture, use cases, UML and verification; DSA through actual search/filter/sort/matching operations in C# (no artificial algorithms); Data Science via cleaning/EDA/statistics/visualization; Networks via HTTPS/REST client-server, API/database and service integration. Keep the design understandable and semester-sized.

## 11. Specs, SRS and diagrams

- `docs/requirements/PRD.md`: current product requirement baseline and identifiers.
- `docs/TRD.md`: Version 1.0 draft technical requirements; proposed designs clearly are not implementation.
- `docs/UI/UX_brief.md`: design reference, but §30-era “not scaffolded” status is stale.
- `workflow.md`: detailed implementation journey, group behavior, test evidence, limitations. Consult relevant sections before edits.
- `docs/context.md`, `docs/structure.md`, `README.md`: helpful early framing but stale “initial documentation phase/not scaffolded” status is contradicted by current source and Git.

No complete 16-chapter SRS was found. PRD is current product baseline and TRD is technical guidance; do not claim the requested SRS is present. `docs/diagrams` has only a placeholder; no actual retained diagrams were found: System Context, DFD 0/1, architecture, component/deployment, mode activity diagrams, transition sequence, moderation swimlane, ERD, class/use-case diagrams and master workflow swimlane are unknown/not in this checkout. Build them from approved requirements if academically needed; do not cite as existing.

## 12. Git/history and development workflow

Visible feature history: `933df9b` structure/specs; `c9e1d18` auth/shared; `e2b46e6` TROVE; `882210e` FORGE; `cd03c91` RELAY; `bd39c0f` HAVEN; `f2d9277` buyer experience; `4cf1571` analytics/cross integration; `e37fb88` admin moderation; `67cc5ba` system states. These feature commits document milestones, not production completeness. At inspection branch was `main` tracking `origin/main`; remote feature refs existed. Current tree contained many user modifications and untracked `apps/web/src/components/seller/seller-workspace.tsx`; preserve them.

Before work inspect `git status --short --branch`, branch and relevant log. Never discard/overwrite user edits; work focused on approved branch/PR. Do not commit to main, reset, force-push, commit or push without explicit authorization. Avoid unrelated dependency/format changes. Existing checks: `npm run lint`, `npm run typecheck`, `npm run build`; tests under `tests/frontend` but no package test script. Report exact verification; never claim unrun checks passed.

## 13. Status and technical debt

**Substantial frontend prototype:** shared buyer/account/discovery, TROVE setup/listings/orders/sections, RELAY discovery/listing/offers/dashboard, FORGE proposals/selection/workroom/submission/history, HAVEN resource/need/claim/matching/management, insights, admin screens and lifecycle UI. Detailed behavior and dated checks are in `workflow.md`.

**Partial/prototype:** localStorage-backed state; conditional Supabase client but no end-to-end production integration; some routes intentionally unavailable; insight screens are not Python analytics; admin is UI; browser guards are not authorization; demo credentials/test data remain.

**Absent:** ASP.NET Core project, API contracts/endpoints, production PostgreSQL schema/migrations, server auth/policies, Python analytics, API/analytics deployment configuration, CI workflows, real payment, secure file storage, government verification, logistics fulfillment.

**Documentation drift:** README/context/structure/UI brief still claim early empty scaffold. Update those claims in a separate focused documentation change. TRD is draft and has old initial repository snapshot plus newer appended frontend boundary notes; prefer explicitly newer notes for current frontend behavior.

## 14. Future agent instructions and restrictions

1. Read this file, nested applicable AGENTS instructions, matching workflow journal, source and PRD/TRD/UI brief. For Next.js edits read installed docs per `apps/web/AGENTS.md`.
2. Inspect Git status and preserve all user work.
3. Trace route→component→service→data/types before coding.
4. Separate verified, partial, proposed, absent and unknown. Route presence is not complete feature evidence.
5. Ask project leader for genuinely unresolved business decisions; do not invent rules/contracts.
6. Make incremental changes using existing components, layouts and TypeScript conventions; no unnecessary redesign/rewrites.
7. Put security and invariants at server/database boundary; do not rely on frontend checks.
8. Report changes, reason, files, API/DB impact, checks, limitations and follow-up accurately.
9. Update authoritative docs when approved rules/status change.

Project leader owns business scope. Agents may recommend technical improvements but may not silently change direction. Be practical, accurate, concise, and avoid unnecessary enterprise complexity.

**Never:** convert to generic inventory management; call discovery a fifth mode; flatten the four workflows; make FORGE long-term freelance/employment or auto-select workers; remove RELAY individual/commercial distinction; give buyers seller interface by default; reorder both-mode onboarding; nest/exceed 30 TROVE sections; merge RELAY negotiation/purchase/reservation/handover states; treat HAVEN proposed/approved/matched/allocated/fulfilled as the same; claim legal/government/payment/delivery integrations; assume every seller needs incorporation papers; treat localStorage/fixtures/guards as production data/security; expose secrets or privileged DB access in browser; invent API/schema; introduce predictive ML/DL, libraries or a new design system without approval; break completed frontend routes; perform destructive Git actions without authorization.

## 15. Unknowns and roadmap

Open: Supabase token validation/ASP.NET identity mapping, DB/ORM/migration approach, first backend slice and API contract, API host, analytics host/extraction/refresh, object storage, unresolved RELAY reservation expiry and benchmark minimum evidence threshold. Full SRS/diagrams may exist outside checkout; obtain authoritative source before asserting. UI brief open items: licensed Neue Montreal font files, icon library, vector/transparent logo availability, short FORGE label, orange contrast and breakpoint policy; follow implementation meanwhile.

Next: reconcile stale overview docs; confirm backend/auth/API decisions; build one frontend-driven ASP.NET/PostgreSQL vertical slice with server authorization and tests; replace local persistence incrementally; add descriptive analytics after record/metric contracts; create SRS/diagrams from approved requirements if required.

## 16. Documentation maintenance

This file is the agent entry point, not a duplicate specification. Product rules belong in PRD, technical decisions in TRD/architecture docs, UI rules in UX brief, chronological implementation/test evidence in `workflow.md`. Keep facts and proposed designs separate. When rules change, update PRD and this summary; when implementation changes, date workflow evidence and reconcile stale status in overview docs. Keep links relative and verify targets.

Do not create a new Markdown report for each prompt or routine task. Report findings, changed files, checks, blockers and recommendations in the final response. Update existing authoritative documentation, structure/flow documents and trackers only when implementation materially changes their content; avoid duplicating information. Reserve standalone reports for significant architectural decisions, critical security investigations, major acceptance milestones or essential reproducible evidence. A request explicitly declining a standalone report takes precedence.

## 17. Development-group Data Science integration

For every CONFLUMIX frontend or backend development group, identify all associated page IDs and cross-reference them against the CONFLUMIX Data Science Enhancement document. Integrate every applicable Data Science requirement into the corresponding development group while respecting frontend and backend responsibilities. Do not postpone applicable Data Science requirements into an unrelated standalone phase. Maintain requirement traceability and explicitly report unavailable dependencies. Apply this rule consistently across TROVE, FORGE, RELAY and HAVEN.

## 18. Seller activation and analytical presentation

Ordinary TROVE and RELAY sellers do not require manual administrator approval.
The backend grants seller workspace eligibility only after complete validated
onboarding, required documents, agreements, participation and store creation.
Onboarding completion is not independent identity verification. HAVEN
organization verification and separate administrative moderation are unchanged.
Python performs meaningful analytical computation from authorized persisted
records; React renders website charts. Loading, zero activity, insufficient
data and service failure are distinct states. Empty datasets retain real chart
structure, while service failures must never be presented as zero activity.

## 19. Permanent development-group documentation and security checkpoint

Before each implementation group, read the actual `docs/structure.md`,
`docs/frontend-flow.md`, `docs/backend-flow.md`, `docs/CONFLUMIX_SECURITY.md`,
applicable requirements/database documents and nested `AGENTS.md`. After changes,
keep structure, frontend/backend flow, security tracker, Data Science checklist
and relevant database documentation synchronized with verified source and tests.
Use Supabase MCP against project `ddjwwkhvtcmuwkjjukbk` for approved migrations;
inspect hosted history, constraints, default privileges and Storage policies first.
Never expose private business tables directly to browser roles, broaden the
restricted runtime role, leave smoke-test records, or claim unexecuted testing.

## 20. Permanent academic implementation checkpoint

BE-NPM-07 applies this checkpoint to public TROVE discovery: PostgreSQL search,
hierarchy traversal, ranking, filtering and pagination; Python descriptive
price/availability analysis from eligible persisted records; server-only media
authorization; and read-only API acceptance. See the dated checklists for evidence
and unresolved dependencies.

For every backend development group and each marketplace (including work by Faria), identify and implement the applicable Data Structures and Algorithms, Data Science, Database Systems, Software Engineering, Computer Networks, and Security Blueprint requirements. Record concrete evidence and unavailable dependencies in the group documentation and checklists. These are implementation requirements, not optional final polish; do not claim an academic criterion is satisfied by a merely planned feature.

## 21. Permanent development-server lifecycle checkpoint

Apply this to every CONFLUMIX backend development group and any local integration test. Before starting local services, inspect ports 3000 (web), 5000 (API), and 8000 (analytics), identify the owning processes, and check whether existing CONFLUMIX services are healthy. Reuse healthy services where appropriate; do not start duplicate instances. Never terminate an unrelated process or a service started by another developer. Keep track of processes started for the current task. After implementation and testing, gracefully stop only those temporary processes you started, unless the project lead explicitly asks that they remain running. Include the final service health/status and occupied ports in every completion report.

## 22. Permanent Git and GitHub restriction

The project lead exclusively controls repository-state and remote Git operations. Agents may use read-only local inspection (`git status`, `git diff`, `git log`, `git branch --show-current`) and edit working-tree files on the current branch. Never execute `git push`, `pull`, `fetch`, `commit`, `add`, `merge`, `rebase`, `reset`, `stash`, `checkout`, `switch`, branch creation/deletion, history changes, pull-request operations, or deployments through CLI, MCP, API, or another tool. Do not request elevation to bypass this restriction. Leave changes uncommitted for project-lead review. This applies to every future development group; approved non-destructive Supabase migrations and sandbox integration testing remain authorized.


## Reference documents

- [Project context, history, and implementation inventory](CONTEXT.md)
- [Product Requirements Document](docs/requirements/PRD.md)
- [Technical Requirements Document (draft)](docs/TRD.md)
- [UI/UX design brief](docs/UI/UX_brief.md)
- [Implementation workflow journal](workflow.md)
- [Data Science enhancement implementation checklist](docs/data-science/IMPLEMENTATION_CHECKLIST.md)
- [Repository structure notes (scaffold-era status is stale)](docs/structure.md)
- [Shared project context (scaffold-era status is stale)](docs/context.md)

Published TROVE product media remains in the private `product-media` bucket. Public catalogue, detail and storefront images must be delivered through the ASP.NET media proxy using a server-only Supabase secret; never make that bucket public or expose the secret in `NEXT_PUBLIC_*`. Drafts and verification documents remain private.

## 23. BE-NPM-08 purchase implementation checkpoint

The 2026-12-09 hosted migration adds private mode-aware payment records,
Safepay Sandbox attempts/events and TROVE checkout idempotency. Cart,
single-store COD/Safepay checkout, order reads, seller fulfillment/COD
settlement, signed webhook storage, provider verification and NPM-14 order
statistics are implemented in source. A genuine Sandbox test-card payment was
confirmed from Safepay's reporter and persisted on the existing order without
duplicate stock adjustment. Signed synthetic webhook replay and route isolation
passed; no genuine provider-originated webhook was observed. Temporary buyer,
order and payment test records were removed through guarded cleanup. The
temporary Quick Tunnel hostname is session-specific. Earlier scaffold/prototype status passages above are
historical; inspect current source and `workflow.md` for actual evidence.

## 24. Standing development and acceptance authorization

The project lead authorizes routine implementation and authenticated integration testing for approved CONFLUMIX development groups. Agents may use the existing approved local test-account configuration and demo scripts, read test credentials programmatically without displaying them, query Supabase Auth/JWKS and approved read-only project data, run HTTPS/DNS/TCP/database diagnostics, and start or restart identified CONFLUMIX development services as needed. Browser testing, builds, numerical checks, and temporary API/analytics instances are included. Identify process ownership first, preserve unrelated services, and leave the latest healthy frontend, API and analytics services available when the lead requests manual acceptance. Platform permission dialogs still apply. This authorization does not permit credential disclosure, destructive database changes, new payments or refunds without their own approval, or any Git/GitHub operation prohibited in section 22.

## 25. BE-RUS-05 checkpoint

The project lead approved ordinary-account personal RELAY selling alongside professional shop selling and a 24-hour accepted-offer reservation. Hosted migration `20261212170000` adds direct personal listing ownership and private ordered negotiation events. The shared API, React flows, Python offer analysis, notifications and expiry worker are implemented; bounded two-account authenticated tests passed and temporary records were removed. Accepted offers remain distinct from payment, purchase and physical handover. Fixed-price commitment and cancellation continue in BE-RUS-06, with payment/fulfillment in BE-RUS-07. See [BE-RUS-05 verification](docs/database/BE_RUS_05_VERIFICATION.md) for evidence and limits; historical scaffold/prototype claims above do not supersede current source.

## 26. Professional RELAY purchase rule (2026-12-13)

Professional RELAY sellers use the shared TROVE shipping, COD and Safepay Sandbox infrastructure. Require a saved RELAY shipping policy, delivery and COD or Safepay before professional publication or a new purchase commitment. Existing active/reserved listings can be repaired through seller-authorized commercial settings without changing reservation or accepted price. Personal-item local collection and cash at handover are deferred. The LaptopZ testing policy and held-listing quote are documented in [BE-RUS-06 verification](docs/database/BE_RUS_06_VERIFICATION.md). Historical local-collection statements elsewhere in this file are superseded for new professional checkout.

## 27. BE-RUS-10 community listing rule (2026-12-16)

The project lead approved Community Listings as the ordinary-account pathway within RELAY, separate from professional shop commerce. Community items use direct owner contact after listing-specific consent; new community cart, structured offers, reservations, payment, shipping, orders and verified reviews are excluded. Existing professional RELAY functionality remains. Owner-reported Sold is a listing state, not verified revenue or a completed transaction. The applied private contact/location/media migration, current routes, authorization tests and limits are in [BE-RUS-10 verification](docs/database/BE_RUS_10_VERIFICATION.md). Earlier BE-RUS-05 descriptions of personal structured negotiations are historical for new community listing creation; preserve legacy record history without creating new personal offers.





## Shared notification/navigation checkpoint (2026-12-17)

`app.notification.seen_at` is persisted separately from `read_at` (hosted migration 20261216184408). Bell badges count unseen. Seen acknowledgement uses explicit retrieved IDs, 1–50. Mark All as Read covers all existing unread records for the authenticated recipient using an atomic server statement snapshot/cutoff; reading implies seen. Preserve existing recipient ownership, historical read state, explicit marketplace modes and producer event keys. `PublicShell` and `services/shared-navigation.ts` own the shared/contextual navigation; HAVEN organization/request/handovers routes remain unavailable dependencies, not links to invent. See [shared verification](docs/database/SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md) and [route matrix](docs/SHARED_NAVIGATION_ROUTE_MATRIX.md). This slice does not complete all BE-SHR groups.

## FORGE shared Sandbox payment checkpoint (2026-12-17)

Hosted migration `20261217173155` adds private assignment-aware shared payment constraints. Completed accepted FORGE assignments use the existing shared Safepay adapter, single signed receiver, worker, reporter, workroom controls, history and explicit notices; no merchandise order, escrow, wallet or payout. Participant Python summaries distinguish contract values from verified Sandbox payment. Technical reporter/concurrency/security and regression tests passed; real FORGE card submission/provider callback remain manual acceptance and must not be claimed. No new payment/refund/Git operation was initiated. See [verification](docs/database/FORGE_SHARED_PAYMENT_VERIFICATION.md).

## BE-DON-01 current-phase organization rule (2026-12-18)

The lead explicitly deferred manual organization review, mandatory verification submission and approval workflows. Collect organization information and private optional supporting evidence for future verification; validated operational profile completion enables Organization Studio. Later need publication and donation receipt must not require manual verification. Completeness measures information availability, not competency or verified authenticity. Preserve ownership, active membership, account/organization suspension and existing verification infrastructure. Do not modify shared payments.

Lead-approved migration `20261218054915_haven_organization_profiles` is applied. Organization profile/document API, Studio and applicable DON-12 B.2 Python/React analytics passed real profile persistence, concurrency/isolation, restricted-login RLS, private Storage, responsive browser and actual outage checks. Temporary profiles/files were removed. BE-DON-01 is accepted for this current organization-only scope; need publication/contribution/matching/handover producers remain later groups. See [BE-DON-01 verification](docs/database/BE_DON_01_VERIFICATION.md) for scope, exact SQL, evidence and later-group dependencies.



## BE-DON-02 resource-need checkpoint (2026-12-18)

Group 2 uses completed active organization profiles, never mandatory manual authenticity approval, for persisted need authoring/management. Applied migrations `20261218080814` and `20261218082939` add private need history/documents, lifecycle/idempotency/quantity guards and current public eligibility. DON-07 B.5 and DON-12 B.2 run authorized SQL→Python→React; received quantities require completed compatible handover evidence. Matching/pledge/contribution/allocation/handover producers remain later groups. Shared payments and Group 1 remain intact. See [Group 2 verification](docs/database/BE_DON_02_VERIFICATION.md) before extending these contracts.


## BE-DON-06 authoring and matching checkpoint (2026-12-18)

The lead approved independent TROVE/RELAY need requirements, alternative PKR estimates and deterministic four-stage matching. The complete Blueprints DOCX identifies BE-DON-06 (DON-11/DON-07/USER-05); earlier extraction missed its backend paragraphs. HAVEN modules read existing eligible inventory and reuse the shared notification producer. No TROVE/RELAY/FORGE/payment endpoint or infrastructure rewrite. Coordinate through this file and repository handovers; report any essential shared change to Zeeshan before changing it. Completion-based organization access remains; authenticity is separate.

Migrations 20261218105503, 20261218105846 and 20261218110230 are applied once. Preserve the original three Group 1/2 migrations. Marketplace requirement UUIDs/values remain separate. Matching/interest never donate, reserve, buy or transfer stock. Missing/contradictory specifications stay unconfirmed and cannot generate eligible notices. Reevaluate automatically each minute; persistent fingerprints retain unchanged seller declines. Stale evaluation is unavailable, not zero. See [BE-DON-06 verification](docs/database/BE_DON_06_VERIFICATION.md) for exact scoring, source restrictions, applicable DS, tests and limits.


## HAVEN Organization Studio UI checkpoint (2026-12-18)

Zeeshan now owns HAVEN; Faria owns shared platform backend groups. HAVEN reuses seller workspace/sidebar classes and shared icons/async states. Landing, account and contextual My Dashboard actions read existing current organization API eligibility; never infer eligibility from a completed timestamp or localStorage. Keep separate authenticity/suspension restrictions. Analytics and need History routes reuse existing records/charts. Contributions, Claims and Allocation, and Handover and Delivery are pending non-links, not implemented groups. Shared changes are restricted to HAVEN entry integration in PublicShell and the HAVEN context link list; no auth/profile schema/notification/payment/analytics contract change. [Route inventory, tests and limits](docs/testing/HAVEN_STUDIO_UI_20261218.md).


## 2026-12-18 HAVEN BE-DON-03/04/05 resource checkpoint
Independent active accounts can author/private-draft/publish/edit/withdraw physical HAVEN resources and manage them at `/account/donations`, without seller or organization onboarding. Persistent resource/media/version/history, atomic bulk/draft import, owner export/operation receipts and real public discovery are implemented in HAVEN modules. Private resource media uses `haven-resource-media` via server-only API delivery. Applied additive migrations: `20261218153013_haven_resource_publication`, `20261218154723_haven_resource_safety_attributes`, `20261218163752_haven_resource_history_guard`; preserve previous migration history. Native matching requires genuine explicit category/attribute evidence, keeps unknown mandatory specs unconfirmed, and never allocates/claims. DON-02 frequency/locality analysis is Python-backed; existing DON-07/DON-12 and Studio remain. Faria owns the pending persistent Saved Items HAVEN extension; do not add separate favorites. [Verification, dependencies and exact final evidence](docs/database/BE_DON_03_04_05_VERIFICATION.md).


## HAVEN resource branch merge checkpoint (2026-12-19)
Merge-content resolution preserves the latest approved HAVEN resource/need/Studio flows and main shared contracts. Git index resolution remains exclusively with the lead. Do not reapply migrations, restore fixture-based landing pages, remove need/resource/matching endpoint registrations or replace the current Studio sidebar with the early scaffold. See [resolution inventory and verification](docs/testing/HAVEN_MERGE_RESOLUTION_20261218.md).


## 2026-12-19 — HAVEN Task 2 implementation checkpoint

HAVEN Task 2 BE-DON-07/08 is implemented in persisted APIs/UI/Python with two applied migrations20261218204605 and20261218211037. Preserve consent, completion-versus-authenticity distinction, partial atomic holds/release, private delivery, independent optional percentages and existing shared Safepay path. Do not replay migration preparation SQL. BE-DON-09 receipt remains later. See docs/database/BE_DON_07_08_VERIFICATION.md for exact evidence and operational limits.

[Detailed verification](docs/database/BE_DON_07_08_VERIFICATION.md).


## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](docs/testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).


## 2026-12-20 - HAVEN final cleanup acceptance

BE-DON-09/10 temporary acceptance fixtures are removed and their manifest marked cleaned. Preserve all six published skill.learn1603 demonstration needs and genuine marketplace/payment records. Do not replay the completed live fixture session. Both exact approved receipt migrations remain applied; no replay or permission change occurred. Genuine empty/populated analytics, source isolation and104 post-cleanup browser assertions passed. [Final evidence](docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md). Existing broader platform advisories remain documented separately.


### 2026-12-20 — Database connectivity stabilization

Normal Windows `npm run dev` now routes only the API through scripts/Start-ConflumixApi.ps1 -Foreground. The launcher explicitly serializes the existing restricted session5432 connection with a four-connection local pool, minimum0 and idle expiry30s. Stored secrets/hosted limits/roles are unchanged. The old claimed6543 override was ineffective because of the PowerShell IDictionary property adapter. Do not restore raw unbounded API startup or silently switch topology; coordinate replica budgets with Faria/lead. [Evidence and shared-owner handover](docs/testing/DATABASE_CONNECTIVITY_STABILIZATION_20261220.md).


## 2026-12-24 - Shared marketplace intelligence Prompt01 checkpoint

Shared visibility/click/detail/contact collection, owner summary, statistical/insight/geographic utilities and Recharts/control foundations are in source. Preserve authoritative conversions and mode separation. **Approved migration 20261224172243_shared_marketplace_engagement is applied after actual hosted MCP preflight; local persistence is operational.** Effective object grants remain API SELECT/INSERT only; role attributes/default privileges/Storage unchanged. Restricted rollback,18real browser flows,36database checks,35available-account HTTP checks and28restart checks passed. Genuine owner exclusion/summary is verified for five owned scopes; both configured accounts are foreign to HAVEN needs. The earlier HAVEN owner gap is closed:9genuine manual owner checks passed against the actual Khidmat-e-Khalq need9960d274-c954-4a43-bb66-84a13ae7378b, including owner200, self-event exclusion/refresh, anonymous401 and foreign404. Prompt01 targeted acceptance is complete; Prompt02 ready. No membership/ownership or identity bypass. Local server-only development UserSecrets retain the enable flag and existing matching analytics key across normal restarts. Local API uses server-only Intelligence__EngagementEnabled=true; checked-in defaults remain false for explicit environment activation. Collection is prospective from2026-12-24T17:30:52.423Z; no history fabricated. Keep ports3000/5000/8000 available for lead acceptance. RELAY legacy daily views remain separate from prospective 30-minute shared observations. [Architecture](docs/data-science/SHARED_MARKETPLACE_INTELLIGENCE.md), [consumer contracts](docs/data-science/MARKETPLACE_INTELLIGENCE_INTEGRATION_CONTRACTS.md), [actual verification and gaps](docs/testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md).

## 2026-12-25 — TROVE intelligence Prompt02 checkpoint

Dedicated seller analytics/audience route reuses applied shared events and existing TROVE business records. Preserve read-only authorization, explicit snapshot/attribution limits, strict pricing cohorts, listing-age wording and reconciled completed/settled merchandise semantics. No migration or lifecycle activation. [Architecture/methods](docs/data-science/TROVE_COMMERCIAL_INTELLIGENCE.md), [actual acceptance and remaining coverage](docs/testing/TROVE_COMMERCIAL_INTELLIGENCE_VERIFICATION.md).


## Permanent prospective password policy — 29 December 2026

Project-lead override: new passwords require at least 8 Unicode characters, with an explicit 72 UTF-8-byte provider bound. Existing login credentials remain valid under normal Supabase authentication; do not retroactively apply signup validation to login or reset genuine passwords. Hosted provider enforcement remains unverified and separately gated. See docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md.


## Non-functional continuation — 29 December 2026

The explicit prospective password minimum remains 8 Unicode code points (72 UTF-8-byte maximum); existing login unchanged. Optional MFA/recent-AMR security actions, enforced nonce CSP, scoped bounded Python caching and DB-read lease release are source-tested; BFF prototype remains unrouted. No operational/full-security acceptance follows from a route or isolated fixture. Read [the current handover](docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md) and both independent96/247 ledgers before further non-functional work. Preserve the four-slot runtime pool and restricted roles; never retain read-only leases while waiting on external media/analytics HTTP. Do not copy this rule blindly to upload/mutation transactions requiring atomicity.

## Non-functional continuation checkpoint - 30 December 2026

The current A-M handover is `docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md`; genuine operator gates are consolidated in `docs/testing/NON_FUNCTIONAL_LEAD_ACTIONS.md`. All75 previously partial points have precise remaining scope/work classes in `NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md`. Ledger A now23complete/71partial/2blocked (points22/39/64/68 newly complete); independent Word Ledger B remains5verified/2unverified/174partial/35blocked/31N/A. Neither is production sign-off.

Current source includes bounded progressive homepage discovery, measured RELAY image priority, initialized-profile atomic projection, category selection batching and two protected no-store category completion GETs. The existing guard uses the small response; ownership/participation rules remain fresh. API rental/query/pool/cache/Auth observability is local and redacted. Separate isolated real-SDK BFF and revocation prototypes/tests are executable; no normal app cookie migration, global guard, migration, provider change or Git write occurred. Restricted VerifyFull succeeds with official CA in isolation; application config unchanged. Follow the exact SQL/CA/MFA/AV/backup gates before activation. Detailed test counts/measurement limitations belong in the linked handover.


## Configuration 01 local database TLS checkpoint - 30 December 2026

The existing local API User Secrets now use VerifyFull with the lead-downloaded official Supabase CA after chain/hostname and wrong-CA/wrong-hostname acceptance. Keep the trust anchor and CurrentUser-DPAPI rollback outside the repository; do not copy machine-specific certificate paths into shared configuration or weaken validation. Runtime session5432/pool4/min0/timeouts/restricted login are unchanged. Observed pooler-to-PostgreSQL ssl=false remains a separate unresolved segment; hosted enforcement is not changed or certified safe until native-client compatibility and a reconnect window are confirmed. Source, measurements, genuine account/rollback-CRUD acceptance and lead actions: [Configuration01](docs/security/CONFIGURATION_01_DATABASE_TLS.md).


## Configuration 03 indexing execution gate - 30 December 2026

Supabase MCP is reconnected to the correct project and owner-capable maintenance identity is verified. Both duplicate promotion indexes remain; fresh MCP/restricted VerifyFull preflight passes. No DROP/history write occurred. Request section6 requires approval of the concrete dedicated-session/nontransactional execution plus post-success history-only reconciliation/replay procedure before DDL; see [A-L handover](docs/database/CONFIGURATION_03_INDEXING_HANDOVER.md). Do not keep reporting MCP unavailable or use a transaction-wrapped runner/COMMIT escape. Auth settings8/OTP600/TOTP-enabled and deferrals are lead-reported, not genuine MFA acceptance. All original96/247 bodies/status totals preserved; local services were already stopped on task entry.


## Configurations 04/05 current checkpoint - 30 December 2026

Index selection/evaluation complete; lead deferred removal, preserve both indexes/all83migration entries and do not execute history repair or install DB clients. Approved local services restored with VerifyFull/restricted pool4. All3 reusable demo credential roles now use the established external HAVEN-derived CurrentUserDPAPI store, owner/SYSTEM ACLs and private Node/Python/C# readers; obsolete plaintext password fields retired only after genuine3account/10workspace acceptance. No plaintext fallback, password change, browser-cookie/token export or global BFF activation. Hosted settings are distinguished between public/issuance evidence and lead-reported configuration; real MFA/recovery/Google linking acceptance remains a single controlled-identity lead procedure. See [Configuration04](docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md) and [Configuration05](docs/security/CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md). Normal services remain for evaluation; no Git/schema/provider/role/payment/deployment changes.


## Configuration06 backup/recovery preparation - 30 December 2026

Configuration06 recovery preparation is documented in docs/security/CONFIGURATION_06_BACKUP_AND_RECOVERY.md. Do not treat11synthetic SQLite tests or metadata inventory as operational recovery. No genuine export before lead approval of exact external destination, encryption and sensitive scope; never restore over shared hosted DB. Five hosted/local migration timestamp mappings remain unrepaired; preserve all83hosted entries and deferred indexes. Current DPAPI files are not portable machine recovery.

## Security hardening merge resolution - 30 December2026

Security hardening/main merge resolved through working-tree edits only;26index conflicts await lead staging. Preserve combined incoming marketplace intelligence and current security/UX/DPAPI/VerifyFull/pool4/backup work. See docs/testing/SECURITY_HARDENING_MERGE_RESOLUTION.md; no Git write or DB mutation authorized by resolution.


## Configuration11 checkpoint — 1 January 2027

Integrated acceptance is PARTIAL; production is not ready. Read docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration11-integrated-acceptance--1-january-2027 before further work. Ledger A remains23/71/2; B is6verified/1unverified/174partial/35blocked/31N/A (only10.1applicability promoted). Preserve the passing364sHTTPwindow and longer telemetry-derived stale intervals together. Theme provenance, Pillow release, operational backup and deferred global controls remain unresolved. No further controlled refresh or Config12authorization is inferred.

Configuration11A preparation: matching optimization and full PostgreSQL equivalence
remain blocked pending an approved isolated PostgreSQL17 synthetic environment.
SharedLifecycle.Tests requires --isolated and must never fall back to hosted
User Secrets, even for rollback tests. No evaluator rewrite/activation, refresh,
schema installation or Configuration12 approval is inferred. Use the existing
handover's Configuration11A section and docs/DEVELOPMENT.md isolated-test procedure.

## Configuration12 integration checkpoint — 1 January2027

All58GitHub PRs are merged; current local HEAD8c50174 differs from live main61b1708d
in15blobs. Do not remerge historical branches. Main lost accepted worker failure/
cancellation classification,scanner startup marker and11/11Adocumentation/evidence;
its247CSV is stale5/2versus accepted/local6/1. See existing final handover's
Configuration12section. Agent source reconciliation waits for a lead-prepared fresh
main-based branch; no Git/PR writes, hosted changes or deployment are authorized.
PostgreSQL installation/transactional acceptance are DEFERRED after resource review,
not a repeated setup request. Academic conditional; production NOT READY. Stop12.

## Configuration12A reconciliation checkpoint — 1 January2027

The lead-prepared reconciliation branch starts at actual main61b1708d. Accepted
11/11A/12 sections, machine-readable evidence and247classifications are restored
from feature/final-integration-evidence74417c1 after checking main-only differences.
The worker classification and scanner startup observations are repaired. Runtime
and all five academic chart exporters now use Pygal/resvg with a bundled licensed
font, preserving PNG fields and Pandas/NumPy definitions without Pillow. Do not
reintroduce Matplotlib/Seaborn/Pillow through a supported optional group. CI audits
runtime, development and installed packages and exercises the real offline worker.
Local452Python tests/audits pass; actual repaired-branch/main CI is still required.
Preserve23/71/2 and6/1/174/35/31, migration provenance/backup/isolated PostgreSQL
deferrals and all existing authorization/freshness/pool/TLS controls. No Git writes.
See the existing handover's Configuration12A section for scope and limitations.
