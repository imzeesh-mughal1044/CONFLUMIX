# HAVEN BE-DON-03/04/05 — resource publication, management and discovery

Implementation date: 2026-12-18. Zeeshan owns HAVEN; Faria owns shared platform contracts. Working-tree changes only; no Git state or remote operations. This report supersedes prototype descriptions for the routes explicitly listed below.

## Approved scope and traceability

The approved `FOR AGENT/CONFLUMIX - Blueprints .docx`, SRS PDF and `CONFLUMIX - Data Science Enhancement .docx` were inspected. DON-01/02/03/04/05 cover real resource entry, browsing, details, creation and editing; DON-07 retains need detail and its existing analytics; DON-12 retains Organization Studio analytics; DON-13/14 supply bulk operations, validated CSV/XLSX draft import and owner export. Applicable Data Science additions are DON-02 B.4, existing DON-07 B.5 and DON-12 B.2; existing DON-11 matching analysis is extended for explicitly compatible native supply. No independent prediction or invented social impact calculation is introduced.

Reused: shared immutable identity and active-account checks, `donation_resource`, `donation_media`, `uploaded_asset`, taxonomy/attributes/localities, existing bulk operation records, private server Storage request factory, existing image signature validator and bounded private download helper, organization/need eligibility, native and marketplace matching engine, notifications and React chart components. TROVE/RELAY/FORGE/payment endpoints remain unchanged.

## Delivered behavior

- Any active account can create a private draft without seller or organization onboarding. Donors act as individuals; a professional account can use this same independent flow. Organization attribution and source-item transitions are not invented by this authoring API.
- Drafts require title/category, supported condition/unit and positive quantity; publication also requires description, locality, handover preference and applicable configured safety attributes. Typed attributes belong to the category or its ancestors. Food expiry dates must be valid and unexpired at publication. No price, SKU, shop or payment is required.
- Owners retrieve/edit/publish and withdraw resources, upload/remove photos, and inspect retained version history. Stable IDs, immutable donor/source relationships and historical records remain. Archived resources cannot be edited or republished through this API. Existing historical lifecycle enum values remain intact.
- Every write checks the current version; resource row locks and database triggers reject stale versions, invented completion and changes to committed quantities. Existing non-rejected/non-cancelled claims or reserved/handed-over allocations require a future resolution workflow. Available and total quantity remain equal in this authoring slice; no client claims receipt or adjusts held stock.
- Bulk preview validates 1–50 distinct owned resources, and confirmation revalidates and writes atomically in stable UUID order. Invalid/stale/foreign records prevent the complete batch. Quantities, eligible draft publication and withdrawal are supported. Confirmation results and per-resource history are retained.
- CSV/single-sheet XLSX parsing reuses the existing bounded parser and spreadsheet-safe exporter. Up to 100 rows/2 MB; server revalidation is authoritative. Imports are atomic private drafts with stable per-row UUID request keys. Owner-scoped advisory locking prevents concurrent retry duplicates. Import never publishes. CSV/XLSX export is owner scoped, selected or status filtered, capped at 1,000 records, with formula-leading cells escaped.
- Shared `bulk_operation`/`bulk_operation_item` records store confirmed HAVEN batches/imports in the same transaction. No shared constraint/grant/route was changed. Existing `set_quantity` type represents resource authoring updates, with exact `parameters.action` (`publish` or `update_quantity`); withdrawal uses `archive`, imports use `import`. The owner sees the latest 50 operation receipts; individual resource events retain all versions. Preview/cancel does not create business writes. Export GET remains read-only.
- Public discovery returns eligible active accounts' published resources with available/limited positive supply and current category/organization eligibility. Drafts, archived/unavailable and suspended records are excluded by both SQL and RLS. Search, category descendants, condition, quantity/unit, locality, availability, stable sorting and pagination are server backed. Deep empty pages retain the true total.
- Public JSON whitelists content, quantities, locality, public instructions and generic individual donor identity. No account email, phone, residential address, Auth UUID, object path or private history snapshot is automatically exposed. Donors are warned that their descriptions/photos/instructions become public.

## API contract

| Endpoint | Contract |
|---|---|
| `GET /api/haven/resources` | Public eligible paged resources; `search`, `categoryId`, `localityId`, `condition`, `minimumQuantity`, `unit`, `availability`, `sort`, `page`, `pageSize` (1–48) |
| `GET /api/haven/resources/{id}` | Public eligible resource detail |
| `GET /api/haven/resources/{id}/images/{image}` | Eligibility-checked server media proxy |
| `GET /api/haven/resources/analytics` | Same public filters, unpaginated bounded eligible cohort → Python |
| `GET /api/haven/my/resources` | Authenticated owner list with public filters plus status |
| `GET /api/haven/my/resources/{id}` | Owner detail, including private drafts |
| `POST /api/haven/my/resources` | `{resource,publish,clientRequestId}`; repeat key returns original stable ID |
| `PUT /api/haven/my/resources/{id}` | `{resource,version,publish}`; active edits revalidate publication |
| `POST /api/haven/my/resources/{id}/withdraw` | `{version}`; soft archive, no deletion |
| `GET /api/haven/my/resources/{id}/history` | Latest 100 owner-only event metadata; full snapshots retained privately |
| `POST /api/haven/my/resources/{id}/images` | Multipart `file`, current version in `If-Match` |
| `GET/DELETE /api/haven/my/resources/{id}/images/{image}` | Owner media; deletion requires `If-Match` and soft-removes metadata |
| `POST /api/haven/my/resources/bulk` | `{rows:[{id,version,resource,publish,withdraw}],confirm}` |
| `POST /api/haven/my/resources/import` | `{rows:[{clientRequestId,resource}],confirm}`; drafts only |
| `GET /api/haven/my/resources/export` | Owner records, supported filters, maximum 1,000 |
| `GET /api/haven/my/resources/operations` | Latest 50 owner-scoped HAVEN operation receipts |
| `GET /api/haven/needs` | Existing contract plus cause, resourceRequirement, marketplace and sort filters; correct empty-page total |
| `POST /v1/haven/resource-analysis` | Internal Python descriptive resource cohort endpoint |

Sort values: resources `newest`, `oldest`, `updated`, `title`; needs `urgency`, `newest`, `oldest`, `title`, `required_date`. No fabricated distance sort. JSON size limits are 64 KiB per authoring write and 2 MiB per import/bulk request; upload envelope 6 MiB with 5 MiB file limit. Existing shared rate limiter remains unchanged. Authentication failures are 401, unavailable/foreign owner reads 404, validation 400, stale/blocked writes 409 and missing dependencies/service failures 503. Bulk/import previews return row eligibility; failed confirmation returns `confirmed:false` without partial writes.

## Frontend routes

`/donations` now shows actual resource/need teasers and Donate a Resource, Explore Needs, Explore Resources, My Donations and the preserved conditional Organization Studio entry. Fixture resource/organization cards were removed from this live entry.

`/donations/new`, `/donations/{resourceId}/edit`, `/donations/resources`, `/donations/resources/{resourceId}`, `/account/donations`, `/dashboard/donations/bulk`, `/dashboard/donations/import-export` use persisted APIs. Ordinary donors do not use OrganizationShell. Existing auth proxy and an optimistic Supabase server route gate reuse the shared sign-in flow; the API independently enforces identity and ownership. The only shared navigation change is an implemented My Donations link in existing personal/HAVEN arrays.

`/dashboard/donations/matching?role=seller` uses PublicShell for donor/seller entry; the organization entry retains OrganizationShell and all existing eligibility. Native notification links therefore work for ordinary donors. No claim/allocation/handover-completion button is enabled. Organization profile, Studio, Analytics, History and independent TROVE/RELAY requirements remain.

## Database and Storage

Applied through Supabase MCP to project `ddjwwkhvtcmuwkjjukbk`, after history/constraint/grant/default-privilege/Storage inspection:

1. `20261218153013_haven_resource_publication`: additive request UUID and unique owner/request index; owner/update index; private append-only resource events; RLS on resources/media/events; narrowed resource update columns and no runtime deletion; lifecycle/history triggers; private `haven-resource-media` bucket.
2. `20261218154723_haven_resource_safety_attributes`: relevant food, equipment, clothing and education fields added to the existing HAVEN taxonomy. No duplicate category infrastructure or cross-mode ID mapping.
3. `20261218163752_haven_resource_history_guard`: history inserts require an actual trigger invocation and matching resource owner; direct runtime history forgery is rejected.

Earlier migrations, especially `20261218054915_haven_organization_profiles`, remain applied once. No genuine organization, need, listing, order or payment business records were edited. Existing authenticated read APIs may update normal session/last-seen metadata. No schema drop, role/default privilege broadening or browser business-table grant. Shared bulk tables were inspected and reused through owner/mode-scoped server queries; their existing security configuration was not altered.

Photos: private bucket, no browser Storage policies, server-only secret; eight photos/resource, PNG/JPEG/WebP signatures and MIME agreement, 5 MB. Resource ownership/version checked under lock for changes. Public media rechecks resource eligibility; drafts/withdrawn resources cannot be retrieved publicly. Metadata/path stays private; downloads are bounded with no-store/nosniff. Failed committed metadata creates no public object URL; upload compensation attempts object deletion. Removed images are soft-deleted and retained privately for controlled future housekeeping. Videos are unsupported rather than accepted through an unimplemented pipeline. Signature validation is not antivirus/content moderation or an EXIF-removal pipeline; donors must avoid personal information in images.

## Matching and Data Science

Native HAVEN resources reuse the deterministic matching engine. A resource explicitly categorized under a real TROVE/RELAY category can satisfy that marketplace's independent need section using its genuine typed attributes and conservative condition compatibility. HAVEN reporting-category records remain unconfirmed when mandatory cross-mode evidence is absent. No category ID is guessed or rewritten. Quantity units must match; attribute dimensions use the existing numerical unit normalizer. Partial stock remains potential supply; evaluation creates neither reservations, claims nor allocation. Unique need/resource matches and existing notification keys deduplicate repeated runs. Explanation/specification review evidence refreshes on reevaluation.

Python DON-02 B.4 deduplicates IDs, validates positive finite quantities, normalizes category labels, preserves tied modes, computes available listing frequency and relative percentages, locality counts and category/unit quantities. Unknown locality remains Unknown. Heatmap display threshold is explicitly two known localities and two categories. The React page keeps count axes during zero/loading/failure states and labels failure as unavailable, never zero. The matching analysis counts explicitly eligible native resource pools once per compatible need group/locality; it does not infer a taxonomy mapping or add unlike units. A shared resource can be relevant to several groups; availability is not allocation and groups must not be summed as independent committed supply. Existing DON-07 and DON-12 analytical calculations/charts are preserved.

## Verification evidence

Acceptance completed for the approved Task 1 boundary; the shared dependencies below remain explicit. Executed checks: API build (0 warnings/errors); 51 real two-account resource/API/media/discovery checks; ordinary donor with neither seller profile nor organization; 18 concurrent/idempotency/safety/atomic failure checks; 26 resource rule/restricted-login/native matching assertions (database changes rolled back); 160 Python tests; HAVEN profile 25, need lifecycle 70 and matching 41 checks; FORGE lifecycle/private-storage rules; 11 payment adapter checks without a payment; frontend lint with no errors and four existing unrelated warnings. Final browser/build/cleanup results follow below.

Test sources: `tests/integration/haven-resources.py`, `haven-ordinary-donor.py`, `haven-resource-concurrency.py`, `tests/backend/HavenResourceRules.Tests`, `tests/frontend/haven-resources.mjs`, plus existing HAVEN/FORGE regression projects and analytics tests. Transient database transport failures observed during early browser attempts are environmental failures, not passing acceptance evidence.

## Shared dependencies and deliberate limits

Faria's BE-SHR-02 Saved Items contract is still incomplete for HAVEN. Current persistent adapters are TROVE/RELAY-specific; the generic browser-local helper is unsuitable. No separate HAVEN favorites or shared schema changes were introduced. Required handover: distinct `haven_need` and `haven_resource` record types with UUID, account ownership, unique `(user,type,id)`, idempotent save/remove, list hydration via eligible public APIs and unavailable-record handling; never store private documents/contact data. Faria must approve/implement that shared extension before HAVEN save controls are enabled.

Geography uses existing `ref.locality` IDs and labels; final shared coverage remains a lead dependency. No invented geography/GPS distance. Import templates currently use validated category/locality IDs; the normal authoring dropdowns expose their real names. No legal authenticity certification, financial value/impact estimate, claims/allocation/physical fulfillment, source marketplace inventory transition, payment/refund, predictive ML or auto-selection was added.

## Manual acceptance

Run the current API and analytics source using `docs/DEVELOPMENT.md`, with existing server secrets and `Analytics:BaseUrl`, and the existing frontend. Sign in as an ordinary account; open HAVEN → Donate a Resource, choose Education and Books, save a draft, refresh, upload a photo and publish with locality/description/handover filled. Browse publicly, edit a quantity, then withdraw and confirm public detail/photo exclusion. Check My Donations without organization onboarding. Preview and confirm bulk changes; import the template as private drafts; export owned records. For Food, verify required expiry/storage/packaging. Open matching notices without requiring Studio. Separately confirm the existing organization Studio/needs/analytics entry remains conditional on profile completion, with authenticity shown independently.


## Final acceptance and cleanup

| Check | Executed result |
|---|---|
| ASP.NET Core build | Passed, 0 warnings/errors; final source also used by restored normal API |
| Frontend TypeScript | Passed |
| Frontend lint | Passed; 0 errors, 4 existing unrelated warnings (reviews/resource preview cleanup refs and unused seller/listing variables) |
| Frontend production build | Passed, all 109 routes; isolated copy avoids altering the running development cache. All 464 source files byte-compared equal to the working tree |
| Python analytics | 160 passed; existing Starlette deprecation and local pytest-cache permission warnings only |
| Real two-account resource integration | 51 checks passed, including draft/media/privacy/publication/edit/idempotency/bulk/import/discovery/withdrawal/history |
| Ordinary account | Account with no seller profile or organization successfully created a draft, published, became public and withdrew |
| Concurrent/invalid operations | Final sequential suite: 18 passed; exactly one winner from stale concurrent writes, duplicate UUID protection, invalid-import atomicity, foreign bulk exclusion, safety/expiry/filter limits |
| Restricted-role resource/native matching | 26 passed; rollback-only SQL fixtures, no owner mutation/runtime delete/history forgery, partial genuine-evidence match, mandatory unknowns unconfirmed, notification deduplication, no claims/reservation |
| Existing HAVEN regressions | Profile 25, need lifecycle 70, matching 41 passed |
| FORGE/shared payment regressions | Publisher/execution/compensation/private Storage rules passed; 11 adapter-only payment assertions passed, no payment or refund initiated |
| Shared platform reads | 22 passed against the final API: authentication, notifications, TROVE/RELAY cart/orders/offers/reservations/listings, FORGE records and organization eligibility; no operational writes |
| Native resource browser acceptance | Real draft save/refresh/photo/publication was exercised; resumed same stable fixture for remaining checks. Real HAVEN API requests, SQL→Python→React charts, photo removal, server-previewed CSV draft import, actual owner export download and bulk withdrawal passed. Nine routes × five widths = 45 checks |
| Fully loaded responsive content | Additional editor/owner management/bulk/import-export views × five widths = 20 checks, using authorized persisted-record response snapshots solely to isolate layout; snapshots are not persistence evidence |
| Organization Studio regression | Passed all nine scenario groups: complete/incomplete/restricted entries, real two-account sign-in/out, controlled profile/need saves, six destinations at five widths, drawer focus/Escape, history, 10 chart structures on analytics failure, shared marketplace navigation; zero actual business writes |
| Private Storage | Four direct anonymous/authenticated-role object-access checks denied; two exact test photos deleted and absence verified |
| Cleanup | Eight exact prefixed resource fixtures, their events/media and two operation receipts removed with UUID/prefix/state/foreign-reference guards. One temporary ordinary app/Auth account removed. Database confirms 0 resources, 0 fixture assets/operations/accounts, 0 resource-bucket objects; existing need count remains 1 |
| Empty postflight | Real public browse and Python analysis returned HTTP 200, total 0, `zero_observations`; API/database/analytics health 200 |
| Conflict/whitespace scan | No unresolved conflict markers; `git diff --check` passed. No stage/commit/push or other prohibited Git action |

Widths: 1920, 1440, 1024, 768 and 390. Screenshot examples: [loaded mobile editor](../testing/haven-resources/editor-mobile.png), [loaded desktop editor](../testing/haven-resources/editor-desktop.png), [loaded mobile import/export](../testing/haven-resources/import-export-mobile.png), [resource browse](../testing/haven-resources/resources-desktop.png).

The original development session intermittently returned explicit shared-auth/database transport 503s. Isolated production acceptance used the byte-verified frontend on 3001 and final API on 5001, with temporary explicit local CORS configuration only. HAVEN business requests stayed live; unchanged shared-header records were fetched once and held as test snapshots to avoid repeated unrelated polling. Layout-only and existing Studio fixtures are identified above. No shared authentication/rate-limit/database runtime code was weakened or changed to make tests pass. Early failed attempts remain environmental failures, not success evidence. The final empty/health postflight succeeded without a retry in that run; this does not establish general hosted-service reliability.

Temporary acceptance listeners 3001/5001 and the temporary analytics instance were stopped. During Windows process cleanup the normal development listeners also stopped; the existing root `npm run dev` stack was restored with its required `ASPNETCORE_ENVIRONMENT=Development` so approved UserSecrets load. The restored development stack is intentionally available for manual acceptance, not an extra duplicate test stack. Final occupied ports/health are recorded in the dated workflow handover. No environment/configuration file or dependency was changed for this process restoration.

Engineering evidence: parameterized HTTP contracts, repeatable-read public cohorts, bounded server-only media transport over Supabase HTTPS, explicit identity/ownership/RLS, stale-write and idempotency tests, transactional operation receipts and source/need identity retention. Local loopback HTTP is development transport, not evidence of deployed TLS termination. Source code, academic requirements, limitations and responsible shared handover are documented; no absent production/government/fulfillment capability is claimed.


Final restored service postflight: web `http://localhost:3000` 200; API `http://localhost:5000/health` 200; DB `/health/db` 200; analytics `http://localhost:8000/health` 200; normal-port resource browse and resource analytics both 200/total 0, analytics `zero_observations`. Ports 3001/5001 are free. The normal root development stack is running for manual acceptance, with process tracking in ignored `.tmp/haven-restored-dev.pid`. All required scoped checks above pass; Shared Saved Items and final shared geographic coverage remain the explicitly approved external handovers, not implemented parallel systems.


## Changed-file map for review

- API: new `apps/api/HavenResourceRules.cs`, `HavenResourceEndpoints.cs`, `HavenResourceOperations.cs`, `HavenResourceMedia.cs`; HAVEN-only updates to `HavenNativeMatching.cs` and `HavenNeedEndpoints.cs`; one resource endpoint registration in `Program.cs`.
- Frontend: new `components/donations/haven-resources.tsx`, `haven-resources.css`, `haven-resource-management.tsx`, `services/haven-resources.ts`, `lib/require-haven-donor.ts`, and `/account/donations/page.tsx`. Updated resource creation/edit/browse/detail and bulk/import-export route adapters, live `donation-landing.tsx`, public need filters in `haven-needs.tsx`, donor/seller shell selection in `haven-matching.tsx`, bounded parser reuse in `services/donation-import-export.ts`, and My Donations entries in `services/shared-navigation.ts`.
- Analytics: new `services/analytics/src/haven_resources.py` and its numerical tests; route registration in `src/main.py`; explicit native-pool aggregation in `src/haven_matching.py`.
- Database: the three separately named applied migration files listed above; no base migration overwritten.
- Tests: new `tests/backend/HavenResourceRules.Tests`; resource/ordinary donor/concurrency/platform-read/storage-cleanup/Auth-cleanup scripts under `tests/integration`; resource and loaded-layout browser suites under `tests/frontend`; existing Studio suite gains isolated-host and bounded navigation-retry support. Local credentials and generated private response snapshots stay outside committed source.
- Documentation: this verification, `docs/structure.md`, `frontend-flow.md`, `backend-flow.md`, `CONFLUMIX_SECURITY.md`, security/DS/DSA implementation trackers, shared navigation route matrix, `AGENTS.md`, `workflow.md`, and four selected screenshots under `docs/testing/haven-resources`.

Pre-existing uncommitted Organization Studio/navigation/profile/analytics work was retained. Other marketplace endpoints, authentication/notification/payment infrastructure, dependencies and environment files were not edited by Task 1.
