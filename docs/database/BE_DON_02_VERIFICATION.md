# BE-DON-02 — Resource Need Publication and Management

Date: 2026-12-18. Lead-approved current-phase scope: DON-06, DON-07 and DON-12. Implemented and verified for the approved Group 2 scope; final evidence is recorded below.

## Approved scope and traceability

The lead supplied **GROUP BE-DON-02 — Resource Need Publication and Management**, development side “Verified Organization”: creation/management, required category and quantity, cause/urgency/locality, descriptions/documents, availability/fulfilment states, organization ownership and outstanding requirements. The standing approved override replaces the older verified-only gate with validated profile completion. Authenticity remains separate. No manual administrative review or approval is required; suspension/rejection/active owner and account restrictions remain enforced.

| Requirement | Implementation |
| --- | --- |
| DON-06 / SRS §9.4 FR-HV-031–056 | Existing `/donations/needs/new` uses persistent organization-scoped authoring; drafts, publication, editing, pause/resume, close/cancel and private attachments |
| Required category/quantity | Existing active `ref.category` across HAVEN/TROVE/RELAY; inherited active category attributes, validated types/options, positive numeric(12,3) quantities below one billion, explicit unit |
| Cause, urgency and locality | Persisted cause, reported urgency/context, existing locality FK, delivery area, optional required-by date and handover/handling requirements |
| Supporting descriptions/documents | Public purpose/resource/beneficiary-group descriptions; owner-only optional PNG/JPEG/WebP/PDF support, 5 MiB/file and ten current documents, private bucket/API downloads |
| Availability/lifecycle | Draft → published; published → paused → published; active/paused → closed/cancelled; draft → cancelled. Legacy proposed/approved/matched/allocated/fulfilled/rejected retained; approval fields untouched |
| Ownership | Supabase JWT → immutable active account → active owner membership/completed profile; same gate as Group 1. Request bodies cannot select an organization or receipt quantity |
| Outstanding quantities | Requested, authoritative received and requested-minus-received; compatible reserved allocation shown separately. Matching and pledge producers unavailable, represented as null rather than zero or receipts |
| DON-07 | Existing need detail route now reads persisted safe public records; separate private Studio detail/edit routes and retained event history |
| DON-12 | Existing Studio/sidebar/profile retained; Publish Need and Manage Needs entry points; existing four analytical charts preserved with new need analysis on management |
| Minimal publication discovery | Existing landing need sections now use persisted published needs, linked `/donations/needs` search/category/locality/urgency/status filtering and 24-record deterministic pages; private/draft/paused/terminal/ineligible organization needs excluded |

The current group does not implement seller matching execution/notification producers, contribution percentages, pledges, sponsored purchases, sale deductions, allocation operations or physical handover. It prepares source/category/specification/condition/quantity/locality contracts and database conservation guards. Donations/transfers remain explicit later-group actions; no AI matching or payment change.

## Endpoint contract

All owner endpoints require bearer authentication and current eligibility; no browser business-table access. Existing rate limiting is reused. Conflict writes return 409, invalid fields 400, cross-owner records 404, and service/analytics absence 503. Supporting documents are never included in public responses.

| Method / path | Behavior |
| --- | --- |
| GET `/api/haven/needs/options` | Existing categories/parents/active attributes and localities |
| GET `/api/haven/needs` | Safe public filtered active needs, deterministic urgency/date/UUID order, 24 per page |
| GET `/api/haven/needs/{id}` | Published eligible need and public event metadata; no contact/address/document/snapshot leakage |
| GET `/api/haven/needs/{id}/analytics` | Consistent need/completed-handover/history snapshot → internal Python DON-07 calculation |
| GET `/api/haven/organization/needs` | Owned current/previous need records; bounded at 1,000, exceeding limit returns unavailable rather than truncated analytics |
| POST same | Server-derived owner/org, `clientRequestId` UUID idempotency; optional immediate publication |
| GET `.../needs/{id}/analytics` | Owner-authorized DON-07 progress for current and previous needs, including closed records |
| GET/PUT `.../needs/{id}` | Private detail/doc metadata/history or versioned edit; terminal needs read-only |
| POST `.../needs/{id}/publish\|pause\|close\|cancel` | Versioned finite-state transition; no receive/fulfil operation exposed |
| POST `.../needs/{id}/documents` | Private signed-type upload; draft must exist |
| GET/DELETE `.../needs/{id}/documents/{document}` | Owner-only no-store/nosniff bytes or soft removal of access |
| Internal POST `/v1/haven/need-progress` | Bounded API-scoped analytical payload; keep internal, no personal contacts/documents |

Creation requires title/category/quantity/unit even for draft. Publication additionally validates resource name, description, intended use, cause, beneficiary groups, locality, handover requirements, required category attributes and urgency context when urgent. Text lengths, arrays, attributes and dates are bounded. Supplied values remain validated for draft. TROVE eligibility requires accepting new/surplus condition. New and pre-owned support reuses existing reference IDs rather than duplicating taxonomy; later matching must resolve cross-mode category compatibility explicitly, not by label equality alone.

## Persistence, lifecycle and security

Applied additive migrations **20261218080814_haven_need_publication_management** and **20261218082939_haven_need_public_eligibility** extends existing `app.donation_need`, retaining IDs, FKs, version and receipt quantity; adds private `haven_need_event`, `haven_need_document`, owner/public runtime RLS, bounded fields, request uniqueness, indexes and a private `haven-need-documents` bucket with no browser policies. Group 1 migration `20261218054915` is preserved and not replayed. Local canonical filename matches hosted history. CLI generation was unavailable (`npx --offline supabase` ENOTCACHED); reviewed SQL was applied once through authorized Supabase MCP and reconciled to its returned version.

Runtime role membership/default ACLs are unchanged. Existing broad need UPDATE/DELETE is narrowed to authoring columns; receipt/owner/org/request identifiers are not client-updatable. No grants to anon/authenticated or analytics roles. Public reads use a transaction-local server context and an explicit response whitelist. Published records require completion at write time; completed profiles cannot be edited into incomplete state through the profile API. Public eligibility also rechecks current completion, active organization owner/member/account and suspension/rejection status. A private fixed-search-path SECURITY DEFINER boolean-only predicate deliberately crosses profile RLS for eligibility without returning profile rows; PUBLIC/anon/authenticated/analytics EXECUTE is revoked and only the existing runtime has the narrow function grant. New profile/document RLS remains unchanged.

Creation is serialized on the owned profile/organization and protected by `(requester_user_id,client_request_id)` uniqueness. Existing version locks and SQL version predicates reject stale edits. Invoker triggers append one unique history snapshot per need/version atomically; no delete endpoint erases history. Status changes cannot mark a need received/fulfilled. Existing allocations block incompatible material changes and closure/cancellation until their later resolution workflow. Allocation conservation guards lock the need row and reject unlike category/units or reserved+received+new quantity above requested. These guards do not create allocations or prove handover.

Public history exposes only type/state/version/time. Owner snapshots remain private. Document metadata/storage paths and organization contacts/addresses/representatives never cross the public boundary. Supporting images remain private too; there is no public proof-of-authenticity image. Malware scanning and retention/purge automation are unavailable, as in Group 1.

## Exact Data Science integration

| Identifier / source | Calculation / rendering / evidence |
| --- | --- |
| **DON-07, B.5 Need Details**, including DOCX statistical and graph tables | Distinct linked completed handover quantity with category/unit checks, reconciled to authoritative received with absolute sub-milliunit tolerance (no relative tolerance at large quantities); requested/fulfilled/unmet, safe percentage, grouped requested-vs-fulfilled bars, progress indicator and elapsed status durations. Edits do not reset status duration; invalid/truncated event sequences are excluded/qualified |
| **DON-12, B.2 Donation Dashboard** | Existing natural-grain SQL → Pandas/NumPy → React four-chart dashboard preserved; published needs enter the active population. Need management adds category/status/urgency/locality record distributions, first-publication weekly trend and requested/received/remaining quantities separated by category/unit |
| DON-11 B.1, DON-02 B.4, DON-09 B.6, DS-05 B.3 | Their matching/resource/claim/insights pages and producer workflows are not assigned to this group. No completion claim or unrelated implementation. Existing records remain compatible |

The entire HAVEN DS section and appended statistical/visualization tables were inspected. DON-06 has no independent additional DS identifier. Required graph axes, labels, tables and legends remain present for empty/unavailable states. Failure is never converted to zero. `received=0` with no completed handovers is valid zero; inconsistent recorded receipts/handovers or invalid units suppress percentage. No beneficiary impact, money, trust/competency score, supply-demand matching or predictive metric is fabricated.

**Formulas:** fulfilled = sum of distinct compatible completed handovers; unmet = requested − fulfilled after reconciliation; fulfilment % = fulfilled/requested × 100 only for valid positive denominator. Time in status = next actual status-change timestamp − current status-change timestamp, or API snapshot time for current status. Need counts deduplicate IDs; publication weeks start Monday in Asia/Karachi. Quantity groups never combine categories/units.

## Academic evidence

- DSA: C# hash sets/dictionaries validate active inherited attribute membership and errors, O(a+h) application/reference traversal scale; finite-state transitions use constant-size rules. SQL recursive ancestry, parameterized filtering/order and bounded pagination; plan-dependent database scan/sort rather than an invented custom algorithm. Python deduplication/grouping is natural-grain, O(n) expected hash work, ordered event/history sorting O(e log e), bounded to 100 status events/10,000 handovers.
- Database Systems: existing FK identities, numeric/check/unique constraints, narrow column grants, RLS, transactional snapshots/history, version concurrency and row-locked allocation conservation.
- Software Engineering: exact group/page/DS traceability, typed request/response service boundary, lifecycle contract, controlled numerical/unit/HTTP/browser/authorization regression and explicit later-group dependencies.
- Computer Networks: browser bearer REST → ASP.NET → private PostgreSQL/Storage; API → internal FastAPI with timeout/failure states. Local HTTP is development-only; deployed external traffic requires existing HTTPS architecture.
- Security: immutable server identity, owner/membership/completion/state checks, no secret browser variables, parameterized SQL, bounded inputs, private signed file types, safe public whitelist and no payment modification.

## Pages / manual verification

- `/donations/organization/register` and `/dashboard/donations/profile`: existing Group 1 onboarding/editing.
- `/dashboard/donations`: existing Studio, new need entry points and preserved DON-12.
- `/donations/needs/new`: persistent authoring.
- `/dashboard/donations/needs`: current/previous needs, filters and need analytics.
- `/dashboard/donations/needs/{needId}` and `/{needId}/edit`: owned detail, lifecycle/history and private documents.
- `/donations/needs` and `/donations/needs/{needId}`: safe published discovery/detail/progress.

Use `http://localhost:3000` before each path when local services are running. Draft creation then publication should work for a complete unverified organization. A second account must not read private need/document IDs. Pause hides public detail; close/cancel retains previous/history. Existing allocations protect quantity and lifecycle changes. Physical fulfilment cannot be entered manually in this group.

## Verification, cleanup and final status

Final executed checks, exact fixture cleanup, changed-file inventory and service postflight are appended below. Never infer completion from this implementation inventory alone.

### Final executed evidence — 2026-12-18

- ASP.NET Core final application build passed with zero warnings/errors. Need rules: 70 checks; restricted-runtime database: 15 assertions, rolled back. The final standalone cleanup-test project build passed with one NU1900 vulnerability-feed warning because nuget.org was unavailable; no compile errors.
- Frontend typecheck, lint and production build passed (106 static pages); lint retained four pre-existing warnings. No dependencies added.
- Python analytics: 145 tests passed, with the existing Starlette/httpx deprecation warning.
- Group 1: 25 profile rules, 8 restricted-runtime RLS assertions and 11 actual SQL→Python numerical assertions passed. Database fixtures rolled back. Existing four DON-12 chart structures and actual service-outage behavior passed.
- Group 2 actual authenticated API/Storage tests: 62 core, 18 boundary, 7 suspended-organization and 7 current/closed analytical access checks passed. Concurrent creation/editing, stale versions, private bytes, direct Storage denial, cross-owner isolation and unverified complete-profile publication were exercised. The temporarily suspended test organization was restored before cleanup.
- Complete browser acceptance passed against the final production build: persistence after refresh, publication, editing, private upload, public privacy and populated charts. Four populated owner/public/form/closed-detail pages passed at four viewport widths. Genuine empty organization and actual stopped-FastAPI states retained charts and distinguished zero from unavailable. Earlier selector/rate-limit attempts were corrected; the final complete run passed without weakening application rate limits.
- FORGE execution/publisher rules, shared navigation/notification/role checks, authentication-cookie checks and pricing regression passed. Safepay adapter-only regression: 11 simulated HTTP checks, no provider payment/refund initiated.
- Final read-only authenticated cross-marketplace regression: 18 checks passed (TROVE/RELAY carts/orders, RELAY offers/reservations/owned listings, FORGE tasks/proposals, authentication, notifications, anonymous rejection and service/database health). Existing BE-RUS-10 browser smoke passed four pages at five widths. These are bounded regressions, not a new full checkout/handover acceptance. API shutdown logs contained incidental Npgsql failures on the existing saved-listings route during browser activity; this route was not asserted by that responsive smoke and is not claimed as passed end-to-end.
- The interruption stopped local services; final optional checks were restarted and rerun successfully. Initial interpreter/connection failures were environment attempts, not counted as passed checks.
- Security advisor retained the same three pre-existing findings (promotion function search_path, public pg_trgm, disabled leaked-password protection); no new HAVEN finding. Browser roles have zero direct grants on need/history/document tables. Need bucket remains private, 5 MiB limit.

### Hosted cleanup and migration postflight

Hosted history confirms `20261218054915_haven_organization_profiles` unchanged and both Group 2 migrations `20261218080814_haven_need_publication_management` and `20261218082939_haven_need_public_eligibility` applied exactly once. Do not reapply them.

Removed only the manifest-labelled acceptance fixtures: four exact private Storage objects (absence checked), five needs, their event/document rows and two temporary organizations/profiles/memberships. Guarded cleanup refused unexpected allocation, match, resource, claim, handover, verification or organization-document dependencies. Postflight: **0 needs, 0 need events, 0 need documents, 0 need Storage objects, 1 original organization profile**. No test accounts, genuine organization profile, payment records or other marketplace records were deleted.

### Final status and operational limits

Approved Group 2 implementation and applicable DON-07/DON-12 enhancements are complete. No remaining Group 2 blocker. Contribution/pledge producers, matching execution, allocation/handover operations and their later-page analytics remain later groups; nullable unavailable quantities are intentional. No manual authenticity approval or payment infrastructure change was introduced.

All task-owned services were healthy before shutdown; frontend/API/database/analytics health returned HTTP 200 in final verification. Temporary services were stopped afterward; final ports **3000, 5000 and 8000 have no listeners**. No unrelated process was stopped. All changes remain unstaged and uncommitted for lead review. Final source marker scan found no conflict markers; `git diff --check` passed. Generated `next-env.d.ts` restored to its original content.

### Changed-file inventory

- `AGENTS.md`
- `apps/api/HavenAnalyticsSource.cs`
- `apps/api/HavenNeedEndpoints.cs`
- `apps/api/HavenNeedRules.cs`
- `apps/api/HavenOrganizationEndpoints.cs`
- `apps/api/Program.cs`
- `apps/web/src/app/dashboard/donations/needs/[needId]/edit/page.tsx`
- `apps/web/src/app/dashboard/donations/needs/[needId]/page.tsx`
- `apps/web/src/app/dashboard/donations/needs/page.tsx`
- `apps/web/src/app/donations/needs/[needId]/page.tsx`
- `apps/web/src/app/donations/needs/new/page.tsx`
- `apps/web/src/app/donations/needs/page.tsx`
- `apps/web/src/components/donations/donation-landing.tsx`
- `apps/web/src/components/donations/haven-need-form.tsx`
- `apps/web/src/components/donations/haven-needs.css`
- `apps/web/src/components/donations/haven-needs.tsx`
- `apps/web/src/components/donations/organization-analytics.tsx`
- `apps/web/src/components/donations/organization-shell.tsx`
- `apps/web/src/components/donations/organization-studio.tsx`
- `apps/web/src/services/haven-needs.ts`
- `apps/web/src/services/haven-organization.ts`
- `apps/web/src/services/shared-navigation.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/DEVELOPMENT.md`
- `docs/DSA_IMPLEMENTATION.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/ANALYTICS_DATA_DESIGN.md`
- `docs/database/BE_DON_02_VERIFICATION.md`
- `docs/database/ENTITY_INVENTORY.md`
- `docs/database/HAVEN_GROUP_02_PREFLIGHT.md`
- `docs/database/MIGRATION_PLAN.md`
- `docs/database/RELATIONSHIPS.md`
- `docs/database/SECURITY_AND_RLS.md`
- `docs/database/TABLE_SPECIFICATION.md`
- `docs/database/migrations/BE_DON_02_PUBLIC_ELIGIBILITY.sql`
- `docs/database/migrations/BE_DON_02_REVIEWED.sql`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/requirements/PRD.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `services/analytics/src/haven.py`
- `services/analytics/src/haven_needs.py`
- `services/analytics/src/main.py`
- `services/analytics/tests/test_haven_needs.py`
- `supabase/migrations/20261218080814_haven_need_publication_management.sql`
- `supabase/migrations/20261218082939_haven_need_public_eligibility.sql`
- `tests/backend/HavenNeedRules.Tests/DatabaseChecks.cs`
- `tests/backend/HavenNeedRules.Tests/HavenNeedRules.Tests.csproj`
- `tests/backend/HavenNeedRules.Tests/Program.cs`
- `tests/backend/HavenNeedRules.Tests/StorageCleanup.cs`
- `tests/backend/HavenProfileRules.Tests/HavenAnalyticsDatabaseChecks.cs`
- `tests/backend/HavenProfileRules.Tests/HavenDatabaseChecks.cs`
- `tests/frontend/haven-needs-live.mjs`
- `tests/frontend/haven-needs-review.mjs`
- `tests/frontend/haven-needs-states.mjs`
- `tests/frontend/haven-organization-live.mjs`
- `tests/integration/haven-needs-boundaries.py`
- `tests/integration/haven-needs-live.py`
- `tests/integration/haven-needs-progress.py`
- `tests/integration/haven-platform-readonly.py`
- `workflow.md`


## 2026-12-18 continuation — approved authoring refinement and BE-DON-06

The lead subsequently approved independent TROVE/RELAY category/specification/condition/alternative-price sections and deterministic matching. Original Group 2 evidence above is retained as historical acceptance. Nullable legacy requirements preserve existing records; publication/editing now supports actual independent marketplace references without requiring every seller attribute. DON-07 details display both saved sections and alternative estimates. The later matching producer is now implemented under the actual **BE-DON-06** identifier, superseding the earlier producer-unavailable note for matching only. Pledges, purchases, allocations and physical handover remain later groups. No original migration was rewritten/reapplied. See [BE-DON-06 full verification](BE_DON_06_VERIFICATION.md) for exact algorithms, migrations, DS requirements, tests, cleanup and remaining dependencies.


2026-12-18 DON-06 usability follow-up: contained category search, category-only RELAY and accessible save-error feedback. Frontend-only; existing API authorization, schema/migrations and analytical definitions are unchanged. Controlled browser acceptance and scope are recorded in the latest `workflow.md` entry.


2026-12-18 DON-07 presentation follow-up: scoped need-detail layout and responsive/readability changes; existing ownership, lifecycle, schema and analytics contracts retained. Verification and live-record access limitation are in the latest `workflow.md` entry.


## 2026-12-20 - HAVEN need UI refinement

Authoring no longer requires an explicit draft before choosing supporting documents. Existing direct-publication and private-document APIs are reused; no schema, policy, migration or genuine record changed. [Verification and coverage limits](../testing/HAVEN_NEED_UI_REFINEMENT_20261220.md).
