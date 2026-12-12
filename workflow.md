# CONFLUMIX Frontend Workflow

## FORGE manual acceptance corrections - 2026-12-11

Final cleanup/checkpoint: removed only the isolated verification `.next` output
and restored its copied config. Original user services remain on 3000 (PID 7004),
5000 (PID 5192), 8000 (PID 576); temporary 5106 is stopped. The original API PID
is unchanged and therefore still needs user restart for the SQL correction.
About 3.49 GiB free remains. Existing staged changes were preserved; new fixes
and new source/test files remain unstaged for review. No commit/push occurred.

Preserved the existing staged candidate; this follow-up is an unstaged correction
layer with explicit new source/test files. Approved private SRS/TSM-10 Blueprint
and TSM-08 Data Science specifications were rechecked. No migration was reapplied
and no schema/business-record write, shared auth/notification or marketplace
change was made.

Progress form/files already existed but were below long scope/requirements/
submission content, with no direct action beside status/history/Submit Work.
Placed the typed progress panel/files first, added status-card anchors, explicit
assignment-active permissions, latest actual notes with author/time/content and
saved feedback. Start/Submit/revision/completion/history remain intact. Supabase
READ ONLY checks found four real participant progress_note events with content,
author names and timestamps, including active task b448dfae-0597-48f2-8b10-
3d5c9d619ed6 and note 5cab5340-38d5-497c-9c1a-8ae14c868850. These were user-created
records, not agent fixtures; refresh/reopen/publisher UI acceptance remains to
be confirmed in the actual browser.

The user confirmed the My Proposals error was the API's generic unexpected
server error. Actual protected SQL joined a closing raw string directly to its
predicate (ANDp.solver_user_id; marketplace WHEREt.published_at). Reproduced
PostgreSQL 42601 at ANDp with a read-only EXPLAIN. Replaced concatenation with
complete SQL literals using server-built clauses and unchanged value parameters.
Added --analytics integration mode invoking the real production query builders
through conflumix_api_login in READ ONLY: solver/owner/foreign-scope and filtered
marketplace queries pass, then actual FastAPI contract passes (3 solver records,
4 marketplace tasks at checkpoint). Existing anonymous 401 checks alone could
not have caught this syntax error. No token fabrication or auth bypass was used.

My Proposals waits for its existing session check; panel now aborts stale reads,
supports retry/focus refresh and validates response shape/finite values. Chart
presenter is isolated from publisher page/auth effects; old Chart imports remain
compatible. Responsive SVG/card sizing and all three frames survive loading,
error, zero and populated states; sufficient/insufficient compensation have
distinct presentations, with no invented observations or changed denominators.

Verification: final frontend typecheck passed; full lint 0 errors/4 existing
unrelated warnings. 26 Python tests passed with 2 dependency deprecation warnings.
Existing publisher/proposal and execution/feedback backend suites passed; initial
sandbox NuGet restore was network-blocked, approved-network rerun passed. React
markup/contract tests pass four analytics states, malformed inputs, sufficient/
insufficient boxes, escaped progress author/content/time and 84 role/lifecycle
cases. Final isolated frontend production build exited 0, including TypeScript
and 75 static pages. The final copy used one worker, a capped 1536 MiB heap,
memory optimization and disabled disposable disk caching in export config only;
repository config and the user's dev server were unchanged. Corrected temporary
API 5106 passed all 29 smoke checks with the user's existing FastAPI 8000.

The user's original 3000/5000/8000 processes were preserved; plain dotnet run on
5000 needs a user-controlled restart to load the SQL correction. Requested the
post-restart result through the pending acceptance question. The temporary 5106
API was stopped gracefully. Browser automation still fails during startup with
missing sandboxPolicy metadata, so React markup is not claimed as actual mobile/
desktop or authenticated UI verification. Exact retest URLs, database filters,
file inventory and remaining acceptance are in the delivery/group reports.
No commit or push was performed.

## FORGE hosted deployment and postflight - 2026-12-11

Final cleanup: temporary candidate API 5000 and analytics 8000 stopped gracefully;
final listener check found zero on 3000/5000/8000/3106/5106. Removed the ignored
live-analysis input. Whitespace and consolidated-report link checks pass. New
migration filenames, rollback test and latest documentation corrections remain
available for lead review alongside preserved staged changes; no commit/push.

Supabase OAuth login followed by client restart exposed the actual management
tools. Verified project URL ddjwwkhvtcmuwkjjukbk, full history, actual columns,
constraints/indexes, owners/default privileges and private bucket/policies.
Neither pending FORGE name/version/effect existed and collision/mismatch counts
were zero. Applied once through MCP: 20261211084837 proposal notification types,
then 20261211084847 execution attachment/revision links. Local original SQL files
20261209120000 and 20261210150000 were renamed to match actual hosted versions.
Preflight showed attachment UPDATE already inherited by the restricted login,
so removed the unnecessary draft GRANT before apply. No other privilege, runtime
credential, bucket setting or Storage policy changed.

Postflight verified both codes, three new columns, ten validated constraints,
three indexes, preserved private 5 MiB bucket/owner policies and the unchanged
existing active assignment/accepted proposal/solver_selected task. Domain counts
remain 4 tasks, 2 proposals, 1 assignment, 3 legacy attachments, zero submissions/
revisions/completions/FORGE reviews and 3 saved proposal notices. No business
record or historical notification was fabricated/replayed.

Added tests/integration/forge_execution_constraints.sql and --constraints mode
to the existing verifier. Management MCP cannot SET ROLE to the runtime login;
that initial attempt stopped before fixtures. Tests instead used the actual
configured conflumix_api_login connection: ten relational/duplicate/shared-review
boundary checks passed, fixtures rolled back, no Storage object created.
Follow-up counts prove no fixture persisted. Notification verifier passes all
four type references, stored recipient/source integrity and zero duplicate
groups; restricted history access remains intentionally denied, with MCP
providing deployment history. This is not authenticated event generation.

Temporary current candidate API 5000 and FastAPI 8000 passed the entire existing
read-only smoke matrix: health/db and discovery 200, protected anonymous requests
including all seven execution writes 401, FastAPI health/four empty contracts
200. Actual SQL-scoped datasets through FastAPI matched: 4 published tasks, mean
proposals 0.5, 2 solver proposals, 1 decided/accepted proposal, 100% acceptance,
0% completion, unavailable skill-profile availability. Earlier 26 analytical
tests and final-source production build remain valid; no application source
change warranted another production build in this deployment follow-up.

Local/hosted migration comparison by name has no local-only migration. Seven
hosted TROVE migrations are absent from this older checkout; unrelated seller
Storage migration timestamp drift (local 20261206070000 / hosted 20261206065757)
was left untouched. Refreshed approved main remains d0819f3; no merge/rebase was
performed. Shared notification registration/null-mode/profile activation handoff
still applies. Before/after project issue findings are unchanged and outside
FORGE scope. Browser startup still fails with missing sandboxPolicy metadata;
no rendered or authenticated lifecycle/file/review acceptance is claimed.
See docs/database/BE_TSM_06_08_DELIVERY_REPORT.md for exact URLs and remaining
manual acceptance. No commit/push or schema-history repair was performed.

## Supabase MCP startup diagnosis - 2026-12-11

After the user confirmed enabled/authenticated status, a targeted resource query
against server `supabase` returned the concrete initialization failure:
OAuth token refresh failed: Failed to parse server response. Sanitized host
configuration inspection confirms the official endpoint, correct project scope,
database feature and no tool allow/deny filter; host CLI lists enabled OAuth.
Earlier sandbox CLI empty-server output was not evidence that the user's host
server was unconfigured. No token values were read or printed. Started the normal
`codex mcp login supabase` browser OAuth flow without editing server configuration,
database credentials or application accounts. Browser completion and successful
MCP reinitialization are required before any history check/migration deployment.

## 2026-12-11 - BE-TSM-06–08 execution and analytics candidate

Latest authorized deployment follow-up: no Supabase tools (including
list_migrations/execute_sql/apply_migration) are exposed to this session despite
the configured server. Resource/template discovery also found no Supabase.
No authentication-expiry diagnosis can be made without reaching that server.
Expanded READ ONLY preflight used existing restricted credentials and verified
actual validated constraints, account/profile compatibility and shared notice
columns. Assignment/proposal/task remain active/accepted/solver_selected;
relationship/duplicate/missing participant/profile counts are zero. Both existing
participants are Auth-linked but app status pending. Hosted shared notification
mode/priority/dedupe_key/metadata exist; the FORGE execution link columns and two
proposal reference codes remain absent. History/Storage catalog still return
42501, so all hosted migration pending/applied classifications remain unknown.

Actual shared review constraint ck_trove_review_comment applies a 2000-character
limit to every mode. Corrected FORGE API/form's previous 4000 allowance without
schema changes. Added rating/comment boundary tests and cleared nullable warnings;
final isolated backend rule run passed. The genuine frontend source correction
was followed by one cache-disabled isolated production build: exit 0, TypeScript
and 75 static pages passed. No documentation-only rebuild was performed.

Remote inspection found main advanced to d0819f3 (PR #18), including shared
notification API/UI and profile activation, not integrated into this candidate.
Its notification mapper is not registered in Program; mode-filtered retrieval
does not classify old null-mode FORGE notices, and active-only notification
resolution depends on preserving upstream profile synchronization. Fresh saved
notice checks still find two receipts and one selection, all unread, zero
duplicates or invalid recipients/sources. The reference postflight is blocked,
not a successful notification delivery test. No existing notice was backfilled.

Required browser skill setup again failed before opening a page due tool
metadata failure. Rendered/authenticated three-account testing remains pending.
No password/token fabrication, migration replay, grant elevation or hosted
business write was performed. The full 20-part candidate handoff, exact testing
URLs, Supabase instructions and pending acceptance matrix are in
docs/database/BE_TSM_06_08_DELIVERY_REPORT.md. Actual integration against newer
main and post-merge verification remain lead-controlled and unexecuted.

Disk-space/build follow-up (supersedes the ENOSPC build blocker below): inspected
the known verification directories, checked resolved targets remained under
repository tmp and contained no reparse points, and removed only 26.34 MiB of
generated Debug/bin/obj output from these runs. Other temporary directories,
all source copies, installed dependencies, Python venv and Git were retained.
Production verification started with 3.57 GiB free. The existing isolated source
export reused the installed node_modules junction; tracked application source,
package manifests and tsconfig hashes matched the working tree. Only its copied
next.config.ts temporarily disabled disposable webpack disk caching. The real
repository configuration was unchanged. `npm.cmd run build` exited 0: optimized
compilation, TypeScript, 75 static pages and final traces all passed. The existing
multiple-lockfile/workspace-root warning remains; no dependency changes were
made. This verifies the candidate with caching disabled, not a default-cache run.

Started the production build briefly on isolated port 3106. Read-only HTTP checks
returned 200 for FORGE landing/browse/existing task detail, task insights, TROVE,
RELAY, HAVEN and login; all four CSS assets referenced by FORGE landing returned
200. No private env or authenticated session was copied, so these are build and
public-response checks, not visual or authenticated lifecycle acceptance. Stopped
the temporary server, removed its approximately 19.29 MiB generated `.next`, and
restored the export's original config. About 3.57 GiB remained; no additional
disk space is required for this cache-disabled verification. Hosted migration,
shared dependencies and authenticated lifecycle acceptance remain pending.

Dependency follow-up: reused ignored `services/analytics/.venv` (Python 3.13.7,
system packages disabled). Installing the existing requirements-dev manifest
reported every dependency already satisfied; no package was added/upgraded.
Verified imports for FastAPI, Uvicorn, Pandas, NumPy, Matplotlib, Seaborn, pytest
and HTTPX; `pip check` passed. The full analytics suite passed 26 tests with two
upstream deprecation warnings. Added service pytest configuration after a
repository-root run failed to resolve `src`; service-directory execution passed.
API port 5106 health, database health and discovery analytics all returned 200
against FastAPI port 8000. These read-only checks do not prove authenticated new
workroom writes. Source-export backend publisher/execution rule tests passed;
frontend lint passed with four existing warnings. The production frontend build
failed with ENOSPC; only its temporary `.next` output was removed to recover
about 186 MB. A successful production build remains pending sufficient space.
No hosted migration or mutation, credential change, commit or push was performed.

Final dependency integration checkpoint: with the clean-export candidate API and
current FastAPI restarted, all read-only smoke checks passed (health/database,
public discovery/references/analytics, anonymous protected reads and seven
mutations returning 401, FastAPI health and all four FORGE empty contracts).
The first sandboxed API restart hit socket permission error 10013 and Windows
EventLog/DPAPI permission errors; restarting with approved network access passed
without changing credentials, logging code or security configuration. The smoke
script used a process-only execution-policy option; machine/user policy was not
changed. Repository-root analytics tests now also pass 26/26. Temporary API 5106
and FastAPI 8000 were stopped after verification; existing user services were
preserved. Production frontend build, authorized migration deployment and
authenticated publisher/solver lifecycle acceptance remain pending.

Fetched origin: BE-TSM-04–05 is merged as PR #17, main `6dfc4e2`. Its tree matched feature commit `b422bc0`; started dedicated `feature/forge-be-tsm-06-08` from that merged main, preserving prior groups. Inspected the approved private SRS, Blueprint TSM-10/11/12 and Data Science B.1–B.5 in ignored `For Agents`. No private source was added to Git.

Added participant-authorized persisted workroom/progress/versioned submission/revision/completion/cancellation/shared feedback, private-file integration through the existing bucket, scoped proposal statistics and DS-04 descriptive analytics. Activity has timestamp/UUID keyset pages; mutations lock task/assignment and validate displayed versions. Existing auth/ProfileStore/proxy/layout/marketplace registrations are retained; Program additions are mappers/rate policy and safe 503 handling for transient DB transport errors. Fixed missing discovery FastAPI route and full-scope proposal status summary counts. Candidate additive revision/attachment FKs/indexes/column grant are not deployed. See [06](docs/database/BE_TSM_06_VERIFICATION.md), [07](docs/database/BE_TSM_07_VERIFICATION.md), [08](docs/database/BE_TSM_08_VERIFICATION.md).

Checkpoints executed: publisher/proposal baseline and execution policy matrix passed; API build zero warnings/errors; frontend typecheck and targeted lint passed; full frontend lint zero errors/four existing warnings; full Python suite 24 passed/two upstream deprecation warnings. Installed only existing pinned analytics dependencies in the ignored service venv. Temporary API on 5106 and analytics on 8000 passed cumulative read-only 200/401 smoke checks; public FORGE/TROVE/RELAY page responses were 200. One later discovery request hit a pooler-forced connection close (10054); the subsequent database health and discovery read succeeded, with actual sampleSize=4. No mutation retry or credential change was added.

Hosted READ ONLY preflight: existing assignment `ce551b4e-74cc-471d-871f-f70757fd14d4` remains active, proposal accepted, task solver_selected; participant/submission/revision relationship mismatch counts zero. Runtime execution privileges exist; browser roles lack app schema usage/private submission/activity SELECT. New migration fields absent; migration-history and Storage catalog denied (`42501`). No DDL, grant, bucket/policy, business-data, account or notification write was made. Shared notification retrieval and missing rejection/withdrawal reference types remain lead dependencies; normalized profile-skill availability is absent. Browser tool initialization failed, so rendered/authenticated three-account acceptance is pending. A source-export build checkpoint and final service cleanup are to be recorded after execution; no post-merge verification is implied.

## 2026-12-10 - FORGE notification migration completion preflight

Reviewed the local two-code migration and approved migration workflow. No authenticated migration tool, linked CLI state or migrator credential is configured on this machine; only API runtime secrets are available. Added a reusable restricted-role read-only reference/recipient/source/duplicate verifier and documented safe history-dependent deployment decisions plus the full event acceptance matrix. No migration, history repair, business-data replay or shared notification API was performed. Deployment remains pending secure migration access or Zeeshan's authorized execution; see [notification verification](docs/database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

## 2026-12-10 - FORGE shared notification dependency investigation

Hosted read-only inspection confirmed proposal receipt/selection notices are saved for the correct recipients but absent from the UI because shared page/bell read browser-local activity. Missing rejection/withdrawal lookup codes were confirmed; restricted migration-history inspection was denied. Fixed missing generation for other pending proposals rejected during selection using transactional UPDATE RETURNING and guarded notification inserts. Isolated API build passed. No shared inbox was created, migration applied, hosted event replayed or API restarted. [Evidence and Zeeshan handoff](docs/database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

## 2026-12-10 - BE-TSM-05 assignment/workroom investigation

Read-only hosted inspection verified one accepted proposal, its active assignment and task status `solver_selected`, matching participant/task references and no duplicate assignment. The View Assignment route uses the correct task UUID. Its destination still reads local authored/accepted-proposal/workroom data and requires local `selectedProposalId`, explaining the reported inactive message. Persistent workroom integration remains BE-TSM-06; no application changes or hosted writes were made. Exact records and test limitations: [assignment verification](docs/database/BE_TSM_05_ASSIGNMENT_VERIFICATION.md).

## Purpose and current status

2026-12-08 BE-TSM-03 replaces fixtures in FORGE landing/browse/public details with ASP.NET/PostgreSQL discovery, bounded URL pagination, active reference filters and backend availability. Public owner flags reuse JWT identity; draft/privacy restrictions remain server-side. Browse descriptive statistics and charts use FastAPI/Pandas/NumPy over all filtered rows. Public solver attachment access remains undefined and owner-only storage is preserved. See docs/database/BE_TSM_03_VERIFICATION.md for definitions, actual tests and pending live acceptance.

2026-12-07 BE-TSM-02: My Posted Tasks now retrieves owner-scoped PostgreSQL tasks through ASP.NET, calculates seven lifecycle cards from persisted status, displays real proposal/assignment metadata, and closes eligible unassigned tasks with locking/version checks and retained history. Publisher UUID detail links resolve through the owner-scoped task read boundary. FastAPI/Pandas/NumPy implement DS report §B.2 metrics and four visible charts. User confirmed all three saved tasks appear; their reported one-day deadline shift was traced to PKT formatting of 23:59 UTC and corrected with UTC calendar-date rendering. API/lifecycle/Python tests pass; authenticated closure, isolation and full regression acceptance remain pending. See docs/database/BE_TSM_02_VERIFICATION.md for exact contracts, data locations and limitations.

This document records the frontend routes, shared navigation, URL state, and cross-page workflows that are currently implemented. Group 01 authentication and Group 02 public discovery exist in the Next.js frontend. Group 02 uses deterministic local demonstration data; marketplace transactions, live notifications, GPS, and backend persistence remain pending.

## Official marketplace naming

| Brand | Functional module | Tagline | Preserved technical paths and prefixes |
| --- | --- | --- | --- |
| TROVE | New Product Marketplace | Discover Products Worth Having. | `/new-products`, `NPM`, `FR-NPM` |
| RELAY | Pre-Owned Marketplace | Give Products Another Life. | `/reuse`, `RUS`, `FR-RUS` |
| FORGE | Task & Skill Marketplace | Turn Skills Into Solutions. | `/tasks`, `TSM`, `FR-TSM` |
| HAVEN | Donation & Social Impact Marketplace | Connecting Resources With Real Needs. | `/donations`, `DON`, `FR-DON` |

The brand names govern user-facing presentation. This workflow retains functional terminology where it documents existing routes, requirement groups, stored data, or compatibility-sensitive implementation details.

## Route inventory

| ID | Page | Route | Purpose | Access | Status | Related routes |
| --- | --- | --- | --- | --- | --- | --- |
| PUB-01 | Homepage | `/` | Introduce and enter the four-mode platform | Public | Implemented | `/marketplace`, `/search`, `/discover` |
| PUB-02 | Marketplace Explorer | `/marketplace` | Filter and compare all marketplace modes | Public | Implemented | `/search`, `/discover`, auth routes |
| PUB-03 | Global Search | `/search?q=...` | Search across supported entity fields | Public | Implemented | `/marketplace`, `/discover` |
| PUB-04 | Local Discovery | `/discover?location=...` | Explore records in a selected locality | Public | Implemented | `/marketplace`, `/search` |
| AUTH-01 | Sign in | `/auth/login` | Existing account access | Public | Implemented | `/auth/register`, `/auth/forgot-password` |
| AUTH-02 | Register | `/auth/register` | Account creation | Public | Implemented | `/auth/login`, `/terms`, `/privacy` |
| AUTH-03 | Forgot password | `/auth/forgot-password` | Request password recovery | Public | Implemented | `/auth/login`, `/auth/reset-password` |
| AUTH-04 | Reset password | `/auth/reset-password` | Set a replacement password | Public | Implemented | `/auth/login` |
| AUTH-05 | Verify email | `/auth/verify-email` | Confirm account email | Public | Implemented | `/auth/login` |
| AUTH-06 | Sign-in required | `/auth/required?next=...` | Guard frontend-only protected actions | Public entry | Implemented | Requested return route |
| LEGAL-01 | Privacy notice | `/privacy` | Current placeholder privacy notice | Public | Implemented placeholder | Registration, footer |
| LEGAL-02 | Terms | `/terms` | Current placeholder terms | Public | Implemented placeholder | Registration, footer |

## Global navigation map

- Logo → `/`.
- Marketplace → `/marketplace`.
- TROVE → `/marketplace?mode=new-products`.
- RELAY → `/reuse`; the dedicated browse workflow is `/reuse/browse`.
- FORGE → `/marketplace?mode=tasks`.
- HAVEN → `/marketplace?mode=donations`.
- Header and hero search → `/search?q=<normalized input>` with locality when supplied.
- Header locality selector updates `/discover` immediately when already on local discovery; other pages retain a local header selection for subsequent search.
- Sign in and account CTAs use `/auth/login` and `/auth/register`.
- Footer links point to implemented public, authentication, privacy, terms, and guarded support destinations.
- Mobile menu exposes the same marketplace destinations and closes after navigation.

## Page workflows

### Homepage

- `Explore marketplace` → `/marketplace`.
- `Explore all modes` → `#marketplace-modes`.
- Each mode card → `/marketplace?mode=<mode>`.
- Search submission → `/search?q=<query>&location=<locality>`.
- Locality and mode selection update the local preview from the mock dataset.
- `Explore <locality>` → `/discover?location=<slug>[&mode=<mode>]`.
- Featured cards open the shared frontend detail panel.
- Account CTA → `/auth/register`.

### Marketplace Explorer

- Mode tabs update `mode` and clear incompatible category, condition, and donation-kind filters.
- Locality, category, status, reuse condition, and donation type write compatible query parameters.
- Sorting writes `sort`; Load More reveals another six locally filtered records.
- Card detail actions open the shared frontend detail panel. The panel closes with its close control, Escape, or backdrop, and its protected continuation uses `/auth/required?next=<current context>`.

### Global Search

- `q` initializes the shared search input and deterministic title/description/category/locality/entity-specific matching.
- Mode changes preserve `q` and compatible filters.
- Filters, sorting, detail panel, Load More, clear filters, and browser history use the same explorer contract.
- Missing `q` shows the search-entry state; unmatched queries show the explicit no-match state.

### Local Discovery

- Missing or invalid locality defaults to DHA Phase 6.
- Selecting a locality writes `location=<slug>` and filters actual locality fields.
- Mode, compatible category, filters, and sorting remain URL-addressable.
- A locality/mode with no records shows actions to clear filters or explore the unified marketplace.
- Details preserve the current URL because the panel does not replace the route.

## Search workflow

1. The user enters a query in a shared `SearchBar`.
2. Enter or Search submits normalized non-empty text.
3. The router navigates to `/search?q=...` and includes compatible locality context.
4. `discoverMarketplace` searches entity-common and entity-specific fields case-insensitively.
5. Mode tabs narrow the same query context.
6. Supported filters update URL parameters and results.
7. Sorting applies deterministic relevance, newest, alphabetical, applicable price, or donation urgency ordering.
8. Load More increases the visible page by six without discarding filters.
9. Empty query, no query matches, and filtered-empty states remain explicit.
10. Clear removes filter parameters while retaining the search query and selected mode.
11. Next.js router navigation preserves meaningful state through browser back and forward actions.

## Local discovery workflow

1. The page reads a valid locality slug or defaults to DHA Phase 6.
2. The locality select exposes all localities present in the mock dataset.
3. Selecting a locality updates the control.
4. The URL receives the normalized locality slug.
5. Mode selection preserves locality and removes incompatible filters.
6. Category, status, condition, donation type, and sorting apply where meaningful.
7. Cards open the shared entity-specific detail panel.
8. Closing the panel returns to the unchanged results context.
9. Empty localities or filter combinations show recovery actions instead of unrelated records.

## Shared components

| Component | Responsibility |
| --- | --- |
| `PublicShell` | Header, desktop/mobile navigation, header search, locality, account action, footer |
| `SearchBar` | Accessible reusable query entry, clear, keyboard submit, URL navigation |
| `DiscoveryExplorer` | URL parsing, modes, filters, sorting, count, loading, Load More, empty states |
| `ListingCard` | Entity-aware label, metadata, optimized listing image or honest fallback, locality, detail action |
| `ListingDetail` | Reusable accessible frontend-only detail panel and guarded continuation |
| `Breadcrumb` | Public-page orientation |
| `Icon` | Consistent stroke-based SVG icon language |

## Frontend data and service architecture

- Typed discriminated entity models: `apps/web/src/types/marketplace.ts`.
- Deterministic records and mode/locality metadata: `apps/web/src/data/marketplace.ts`.
- Search, filter, sort, result counts, and record lookup: `apps/web/src/services/marketplace.ts`.
- Pages and components consume the async service boundary rather than importing data for explorer results. The homepage imports the local dataset only for deterministic featured and locality previews.
- A future API adapter can replace the service implementation while retaining `DiscoveryQuery`, `DiscoveryResult`, and page component contracts.

## Known gaps and future integration

- All records are clearly frontend demonstration content; no API or database is queried.
- The detail panel is implemented, but checkout, offers, task proposals, donation claims, and notifications are not.
- Header locality is component-local outside `/discover`; shared account persistence is pending.
- Seven locally stored marketplace photographs support the primary featured and category records; records without a matching approved image use an honest styled fallback.
- On phones, results use a two-column grid and filters open in a dismissible drawer; desktop retains the inline filter panel.
- Homepage promotions rotate through four locally stored Unsplash images every five seconds and expose previous, next, and direct slide controls. Pointer and keyboard interaction pauses rotation.
- Homepage category quick access expands the selected marketplace mode in place. Close returns to the four compact mode choices; Show more opens `/marketplace?mode=...`.
- At full desktop width, featured homepage listings use five columns and explorer/discovery listings use four. Responsive reductions preserve two columns on phones.
- Privacy, terms, and safety/support destinations remain explicit placeholders or guarded routes.

## Verification record

Updated 2026-10-24.

- TypeScript: executed successfully after Group 02 implementation.
- ESLint: `npx eslint src` passed after correcting the initial hook findings.
- Production build: `npm run build` passed; Next.js produced all 14 routes. The environment used the WASM SWC fallback because its installed native Windows binary was invalid.
- Browser routes checked after the marketplace-first redesign: `/`, `/marketplace`, `/search?q=desk`, and `/discover`.
- Responsive browser checks passed at 360 × 740, 390 × 844, 768 × 1024, 1024 × 900, and 1440 × 900 with document scroll width equal to the viewport client width.
- The mobile explorer now exposes a labeled Filters trigger and dismissible filter drawer; the mobile menu remains available from shared chrome.
- Mode-filter check: `/marketplace?mode=reuse` rendered four cards and every rendered entity label was `Reuse`.
- Group 03 validation (2026-10-25): `/new-products`, `/new-products/browse`, matching and no-match `q` URLs, category/sort URLs, and out-of-stock URLs returned HTTP 200.
- Group 03 desktop browser captures confirmed five product columns on the browse page alongside the filter rail. The phone capture confirmed the mandatory two-column grid and visible Filters control.
- Group 03 `npm run lint`, `npm run typecheck`, and `npm run build` passed. The production build generated 16 routes using the environment's WASM SWC fallback.

## Group 04 — Product Details Workflows

1. Browse New Products → select a product card → open `/new-products/[productId]` for that fixture-backed product.
2. Product Details → select a gallery thumbnail → update the main image; selecting the main image opens an Escape-dismissible enlarged viewer.
3. Product Details → select an available variant → update the displayed price and supported stock; unavailable variants remain disabled.
4. Product Details → decrease or increase quantity → keep the quantity between one and the selected variant or product stock maximum.
5. Product Details → Add to prototype cart → validate stock and quantity → update the page-local cart indicator and show a local confirmation. No inventory is reserved.
6. Product Details → select category-specific requirements → Check compatibility → show Match, Mismatch, or Unknown results derived from the selected product's structured attributes.
7. Requirement results → compare deterministic in-stock alternatives from the same category → select an alternative → open that product's own detail route.
8. Product Details → select a related product → open that product's own detail route.
9. Product Details → use the category breadcrumb → return to `/new-products/browse` with the category query preserved.
10. Unknown or malformed product identifier → show a product-not-found state → return to Browse New Products.

The Purchase Confidence Summary reports listing completeness, fixture-backed seller verification, stock-timestamp availability, and supplied purchase terms. It does not use a percentage, safety score, inferred rating, or guarantee. Reviews are explicitly unavailable because the current fixtures do not provide review data. Store pages, persistent/shared cart state, checkout, payments, real stock updates, real seller verification, server-backed recommendations, and server-backed reviews remain backend or future frontend work.

- Group 04 validation (2026-10-25): `npm run typecheck`, `npm run lint`, and `npm run build` passed. The production build generated the dynamic `/new-products/[productId]` route using the environment's WASM SWC fallback.
- Runtime HTTP checks returned 200 for two distinct product slugs, the browse route, and the intentional product-not-found experience. Automated viewport screenshots were not available because no browser automation package is installed in this environment; responsive rules were reviewed for the required 360 px, 390 px, tablet, 1024 px, and desktop breakpoints.

## Group 05 — Seller Listing Workflows

1. `/new-products/sell/new` → enter partial listing data → Save draft → store a development-only draft in browser storage. Reloading restores supported text, pricing, attributes, variants, and policy data; selected local image files must be chosen again.
2. Create Listing → Preview listing → inspect the current unsaved form state in an accessible modal → close and continue editing without losing values.
3. Create Listing → Publish demo listing → validate required fields, image presence, category attributes, price, quantity, and variants → store a browser-local `published-demo` record and show an explicitly local confirmation.
4. Invalid publication → show a focusable error summary plus field-level messages → preserve all entered values for correction.
5. `/new-products/sell/[productId]/edit` → resolve a fixture ID/slug or locally stored ID → prepopulate the same shared form → save changes without changing the identifier.
6. Create/Edit → change category → remove incompatible structured attributes and render the fields used by the Group 04 requirement checker.
7. Create/Edit → select valid JPEG, PNG, or WebP files up to 5 MB each and five images total → preview locally → change the primary image or remove an image. Files are not uploaded and object URLs are not persisted.
8. Create/Edit with unsaved changes → Cancel or close/reload → receive discard confirmation; saved drafts are not erased by cancellation.
9. Unknown edit identifier → show a useful listing-not-found state → return to New Product browsing.

The prototype seller identity is fixed and read-only because authentication and seller eligibility are not implemented. Browser storage is a development aid, not a security or persistence boundary. Locally saved listings do not mutate the server-rendered Group 03 catalogue or Group 04 product-detail data; authenticated ownership checks, permanent uploads, catalogue publication, lifecycle transitions, and backend validation remain future ASP.NET Core responsibilities. Archive/deactivation is omitted because no approved listing lifecycle currently defines that transition.

- Group 05 validation (2026-10-25): `npm run typecheck`, `npm run lint`, and `npm run build` passed. The build generated `/new-products/sell/new` and `/new-products/sell/[productId]/edit`.
- Runtime checks returned HTTP 200 for create, fixture-backed edit, and invalid-edit URLs. Chrome captures verified the desktop form layout and the responsive seller layout; the CSS provides explicit 360 px and 390 px width containment, single-column fields, touch-sized controls, and non-sticky mobile actions.

## Shared Personal Dashboard — USER-01

## Group 06 — Product Listing Quality Check

1. Open an existing listing editor and select Quality check to open `/new-products/sell/[productId]/quality`.
2. The page resolves a browser-local listing first, then a fixture-backed product. `/new-products/sell/demo-quality/quality` supplies the intentionally incomplete mixed-state demonstration listing.
3. Completeness is calculated from title, description, positive price, stock of at least one, one to twenty images, category, configured required category attributes, and seller storefront completion.
4. Missing rows link back to the corresponding editor field by URL fragment. Seller profile gaps link to Seller Center setup.
5. Complete missing demo checks updates only page-local state so the score and disabled publish action can be verified without an API or permanent data mutation.
6. Publish Listing is enabled only at 100%; it uses a short local delay and reports `Listing published successfully! (Simulated)` without claiming backend publication.

The desktop summary is sticky beside the checklist. At phone widths the summary becomes static and is placed before the checklist, while attribute rows collapse without horizontal document scrolling.

1. Open `/dashboard` → review the shared-account welcome, locality, and account status without fabricated backend counts.
2. Select Explore marketplace → continue to the shared four-mode marketplace.
3. Select Add a new product → continue to the existing browser-local New Product listing prototype.
4. Review task and donation actions → see that they are unavailable because those workflows are not implemented, not because Seller Center is incomplete.
5. Review Seller Center → see separate Not started / Not configured states and disabled future setup, category, and storefront controls with an explanation.

Seller Center setup is implemented at `/dashboard/seller-center/setup`, and New Product category configuration is implemented at `/dashboard/seller-center/new-products/categories`. The future Reuse configuration route `/dashboard/seller-center/reuse/categories` remains deliberately unimplemented. The approved public New Product taxonomy remains separate from seller-specific category enablement.

### Group 05 Seller Center workflow

1. `/dashboard` → NPM-04A Seller Profile Setup → authenticate through the frontend test session and complete the four-step New Product seller profile.
2. Personal and contact information → choose Individual or Company / Business and enter the applicable owner, email, phone, and conditional business details. Email verification will integrate with backend authentication later; there is no separate email or phone verification step in this workflow.
3. Private identity → enter a format-checked CNIC and stage separate front/back images in memory. CNIC values, file names, previews, and object URLs are not persisted. A successful submission stores only the non-sensitive fact that the profile was completed.
4. Store, delivery, returns, payment, and agreements → enter the public store details and preferences required for the New Product selling experience.
5. Review → the frontend validates the applicable fields, saves only non-sensitive prototype state, displays successful profile completion, and enables Continue to Category Setup. It does not claim official identity verification or a backend database write.
6. NPM-04B Category Configuration → enable at least one of the 23 New Product parent categories and configure optional subcategories and attributes. No category controls are duplicated in NPM-04A.
7. NPM-04 Create Listing → require both a completed seller profile and at least one configured category; route to the specific missing setup step when either requirement is absent.
8. NPM-05 Edit Listing → use the same eligibility rule while preserving the existing listing and its saved category data.
9. Reuse seller setup remains outside this workflow, and Task & Soft Skills actions remain independent from Seller Center eligibility.

Seller setup uses browser local storage for non-sensitive prototype state and is not backend persistence. Branding previews, full CNIC numbers, and CNIC documents are memory-only. The current session and route checks are frontend testing aids, not server authorization; authenticated ownership, email verification, and private object storage must be enforced by the ASP.NET Core/Supabase boundary when implemented.

- Group 05 seller-foundation validation (2026-10-25): `npm run typecheck`, `npm run lint`, and `npm run build` passed. The production build generated both Seller Center routes plus the existing create/edit routes.
- Runtime HTTP checks returned 200 for `/dashboard`, both Seller Center routes, create listing, fixture-backed edit listing, New Product landing/browse, and login.
- Automated browser interaction and screenshots were not run in this pass. Local-storage setup, category selection, and form validation require final interactive review at 360 × 740, 390 × 844, tablet, and desktop widths.

### Category configuration interaction refinements

- Enabling a predefined parent category initially renders only its approved parent fields in the live listing-form preview.
- Optional attributes can be selected manually; manually selected fields use the teal state and appear immediately in the preview.
- Selecting a predefined or custom subcategory adds its associated fields automatically; these use the orange subcategory state and remain individually removable.
- Custom parent categories persist into the category rail and can be deleted with confirmation. Custom subcategories and reusable custom attributes are supported through the same browser-local seller configuration.
- Attribute preview controls are inferred from field meaning, including date, numeric, yes/no, general text, and a 30-option colour selector with `Other`.
- Create/Edit Listing reads the seller's configured parent fields, selected optional fields, configured subcategories, and a maximum of 20 comma-separated search keywords. Keyword validation requires 1–20 characters, an alphanumeric first character, and rejects decimal-only values.

- Alignment validation (2026-10-25): `npm run typecheck`, `npm run lint`, and `npm run build` passed; the production build generated `/dashboard` and preserved all existing auth, public, and New Product routes.
- Runtime HTTP checks returned 200 for `/dashboard`, `/new-products`, an approved empty-category browse query, a product detail route, `/auth/login`, `/marketplace`, and `/discover`.
- Automated Chrome captures were attempted at 360 × 740, 390 × 844, and desktop widths, but this environment's Chrome GPU process exited before producing images. The dashboard includes explicit single-column phone rules, shrinkable grid children, bounded content, and touch-sized controls; a final interactive browser inspection remains recommended.
# Group 07 seller workflows

Public discovery follows `Product Discovery → Seller Storefront (/stores/[storeId]) → Store Products → Product Details (/new-products/[productId])`. Storefront categories come only from that store's visible products. The public view uses a safe mapping that excludes identity documents and private verification data.

Seller operations follow `Personal Dashboard (/dashboard) → New Product Seller Dashboard (/dashboard/new-products) → Relevant Seller Action`. Profile setup remains at `/dashboard/seller-center/setup`; New Product category configuration remains at `/dashboard/seller-center/new-products/categories`; listing creation remains at `/new-products/sell/new`; product management, import/export, activity history, and promotion management are available from their approved dashboard routes. Orders and analytics remain disabled until their approved pages exist.

Listing management follows `Seller Dashboard → Manage Products (/dashboard/new-products/products) → Search/filter/sort → Select current-page records → Dedicated NPM-10 preview → Explicit confirmation → Local result`. Sellers can edit and quality-check records through the existing listing routes, view only publicly active products, set price or quantity, deactivate or archive eligible active listings, and export selected non-sensitive product fields to CSV. Product activity history, duplication, configured batch rules, NPM-11 history/rollback, and full NPM-12 import/export remain unavailable.

The dedicated safe-operation workflow is `NPM-09 Selection → Operation Configuration → NPM-10 Preview (/dashboard/new-products/bulk-preview) → Current-state Validation → Final Confirmation → Local Execution → Result Feedback`. Pending operations use seller-bound session storage rather than URL snapshots. NPM-10 recalculates eligibility from current records, identifies stale previews, requires refresh and a new review, preserves excluded records unchanged, prevents duplicate local execution by operation ID, and records completed results for NPM-11. Cancellation clears the pending operation without modifying listings.

Operation history and rollback follows `NPM-09 Product Selection → NPM-10 Preview → Final Confirmation → Bulk Operation Execution → NPM-11 Operation History (/dashboard/new-products/activity) → View Details → Rollback Assessment → Rollback Preview → Confirmation → Restoration → Rollback Result`. NPM-10 records field-level before/after values for successful mutations. NPM-11 restores only an affected field whose current value still matches the recorded after-state; newer affected-field changes, missing products, original skips, exports, and already-restored changes are excluded. Partial rollbacks remain explicit, the original record stays intact, and each rollback creates a linked history entry.

Product import follows `Select CSV/XLSX File → Parse File → Map Columns → Validate Data → Review Row Errors → Preview Import → Confirm Import → Create Draft Listings → Import Result`. Files are limited to 5 MB and 500 data rows. Required listing fields reuse the manual listing validator; seller-enabled categories, configured subcategories and selected category attributes are checked separately. Existing and in-file SKU conflicts are excluded, invalid rows are never created, and imported records enter the normal listing service as drafts without automatic publication.

Product export follows `Choose Filters → Select CSV/XLSX → Review Record Count → Generate File → Download`. Exports are limited to the current seller's managed listings and include product fields only. Spreadsheet-formula prefixes are escaped, and seller identity, authentication, verification, payment, and buyer data are excluded.

Promotion management follows `Create Promotion → Configure Discount → Select Products/Categories → Set Dates → Preview → Conflict Check → Resolve Conflicts → Save → Active or Scheduled`. Editing repeats validation, price preview, and conflict checking. Deactivation requires confirmation, preserves the record, and immediately returns eligible displays to their original prices.

Disabled takes precedence over the date-derived status; future promotions are scheduled, promotions inside the inclusive start/end days are active, and passed end dates are expired. Product and category selections use inclusive OR applicability. Conflicts require both a shared eligible product and overlapping effective dates, covering product/product, category/category, and product/category cases. Enabled conflicts cannot be saved or applied. Percentage and fixed discounts share one rounded-PKR calculation across NPM-13, NPM-09, and NPM-07, while the managed listing price remains unchanged.

The NPM-14 seller flow is `Demo Checkout Order Record → Seller Orders List → Order Details → Supported Status Update → Completion`. The shared order service accepts checkout-created records, preserves product names, images, categories, quantities, unit prices, promotion information, totals, policy text, and buyer references as immutable purchase-time snapshots, then scopes reads by the current seller name and store-bound order identifier. The current application has no checkout route, persistent cart, or buyer order page, so it creates no seed orders; the seller page displays an honest empty state until checkout calls the shared creation boundary.

Supported seller transitions are `Pending → Confirmed → Processing → Completed`, with cancellation from Pending or Confirmed. Cancellation preserves the order and history and explicitly records that inventory was not restored because checkout never reserved stock. Existing buyer-submitted return records can transition `Return Requested → Return Approved / Return Rejected`, and approved returns can be recorded as Returned. Rejection requires a seller decision reason. The seller cannot submit a return pretending to be the buyer; buyer-side return creation remains unavailable until an authorized buyer order surface exists.

Every successful state change appends an actor, timestamp, previous status, new status, and optional note. Important updates require confirmation and revalidate the expected current state to avoid silently overwriting a newer browser-local change. Completed means a manual demo workflow state, not carrier-confirmed delivery. Payment state remains “no real payment collected”; refunds, banking, shipment tracking, inventory reservation, and inventory restoration are not implemented.

Return insights follow `NPM-14 Return Request → Structured Reason Recording → Seller Return Review → NPM-15 Return Insights`. Approved reasons are Wrong Size, Compatibility Issue, Description Mismatch, Wrong Product, Damaged Product, Quality Issue, Missing Feature, Changed Mind, and Other. Unknown or legacy values remain visible as Unclassified and are excluded from the categorized-reason percentage denominator.

NPM-15 reads distinct seller-owned return requests from the shared order store and uses return-request timestamps for 7-, 30-, 90-day, current-year, and all-time filters. Reason share is `requests for reason / categorized requests`; request counts and requested quantities remain separately labeled. Product and category aggregation uses historical order-item snapshots, so current listing edits do not rewrite evidence. Comparable purchase cohorts and completed return windows are unavailable, so the page does not publish return rates.

Trend visualization requires at least four requests across two recorded months. A seller observation requires at least three distinct requests for the same product and structured investigative reason; it uses cautious language, states the evidence count, and recommends review rather than asserting fault. View Return opens the owning NPM-14 order detail, View Product opens the seller listing editor, and CSV export respects the active reporting filters without buyer identity or contact fields. No buyer-facing warning is published.

Purchase failures remain separate from returns. Because the application records no checkout attempts, validation failures, abandonment, payment failures, or order-creation failures, NPM-15 reports unavailable instrumentation and calculates no purchase-failure count or rate.

## TROVE (New Product Marketplace) frontend integration verification

## Group 24 — Task landing and browsing

TSM-01 is available at `/tasks` and TSM-02 at `/tasks/browse`. The landing page uses the shared public shell and routes task-specific search into Browse Tasks. Category links use normalized URL state, recent ordering uses fixture timestamps, open opportunities exclude closed and expired records, and locality is explicitly described as owner context rather than an on-site requirement.

Browse Tasks supports shareable `q`, `category`, `skills`, `status`, `budget`, `deadline`, `arrangement`, `locality`, and `sort` parameters. Unsupported values fall back safely. Search covers task title, description, category, skills, and owner display name; filtering and sorting are deterministic and reset Load More pagination. Mobile filters use a dismissible sheet with a scrim, close control, Escape handling, focus placement, Clear, and Apply actions. Typed frontend fixtures and published browser-local authored tasks supply the catalogue; no API, rating, verification, or recommendation data is implied.

Every task card preserves the `/tasks/[taskId]` TSM-03 contract. Post a Task routes authenticated frontend sessions to `/tasks/new`; proposals, server authorization, file storage, and remote persistent task data remain future dependencies. Responsive browser smoke verification covers 360 × 740, 390 × 844, and 1280 × 900.

TSM-03 is implemented at `/tasks/[taskId]` and resolves both stable fixture IDs and slugs. Group 24 View Task actions open a full opportunity brief containing publication context, description, skills, expected deliverable, requirements, submission expectations, compensation, deadline, remote arrangement, and permitted owner identity/locality. Open tasks expose the protected `/tasks/[taskId]/propose` workflow; reviewing, in-progress, closed, and expired tasks explain why ordinary proposals are unavailable. Browser-local submitted proposal counts are derived when records exist; ratings, reviews, verification, and unsupported activity metrics remain omitted.

The frontend session identifies a fixture owner only when its display name exactly matches the task owner. Invalid identifiers render a recoverable Task unavailable page, and route loading reserves the two-column layout. Browser verification covers open, closed, expired, invalid-ID, mobile overflow, and ID/slug resolution at 360 × 740, 390 × 844, and 1280 × 900. Proposal submission/management, backend ownership enforcement, workroom, and deliverable submission remain future work.

## Group 26 — Task creation and editing

TSM-04 is implemented at `/tasks/new` and TSM-05 at `/tasks/[taskId]/edit` through one shared authoring form. The category catalogue contains 40 grouped task types and renders only the selected category’s structured fields; changing a populated category requires confirmation before those specialized values are cleared. A custom-category path remains available. Common fields cover description, skill tags, deliverable, capability, experience, deadline, duration, submission expectations, fixed/hourly PKR compensation, and conditions.

Create mode supports browser-local drafts, automatic restoration of the latest account-owned draft, reusable task-card and full-detail preview, validation summary links, and inline errors. Published local tasks join task browsing and task-detail resolution without appearing while still in draft. Edit mode requires an exact frontend-session owner match and an open lifecycle state, preserves stable IDs and slugs, and provides Save Changes, Preview, Cancel, and confirmed Close Task actions. Supporting files are page-memory-only and are explicitly not uploaded or persisted. Server authorization, remote persistence, object storage, and irreversible production lifecycle enforcement remain backend work. Browser verification covers authoring at 360 × 740, 390 × 844, and 1280 × 900, including draft restoration, preview, publish, owner edit access, and closure.

## Group 27 — Task proposals and personal task lists

TSM-06 is implemented at `/tasks/[taskId]/propose`. One normalized proposal record references the related task ID and stores solver identity, approach, optional experience/examples, proposed completion date, optional PKR compensation, timestamps, status, and latest deterministic update. Supported statuses are Draft, Pending, Accepted, Rejected, Withdrawn, and Completed. The frontend currently creates Draft and Pending records and can transition Pending to Withdrawn; later owner-review and work groups own acceptance, rejection, selection, and completion transitions.

Eligibility is centralized in the proposal service: the user must be signed in, the task must exist and remain open before its deadline, the user cannot own the task, and a submitted proposal for the same solver/task prevents a duplicate. Drafts are browser-local, restored on return, excluded from submitted counts and My Proposals, and become the submitted record without changing identity. Valid submission requires a meaningful approach, a future completion date no later than the task deadline, and positive PKR compensation. Successful submission routes to `/dashboard/tasks/proposals` with honest success feedback.

TSM-07 is implemented at `/dashboard/tasks/posted`. It resolves tasks from the current frontend account, derives Draft, Published, Receiving Proposals, Under Review, In Progress, Completed, and Closed/Expired summary counts, and derives proposal counts from submitted proposal records. Desktop uses a semantic comparison table and mobile uses management cards. Selected solver remains “Not selected” unless an accepted proposal record genuinely exists. Review Proposals and View Work Progress use future route contracts only when relevant; their workflows are not implemented here.

TSM-08 is implemented at `/dashboard/tasks/proposals` with optional `status=pending|accepted|rejected|withdrawn|historical`. It shows only the current solver’s submitted records, resolves title and owner from the related task, and displays the actual submission date, proposed completion, proposed compensation, status, and latest supported update. A read-only dialog exposes the submitted content. Only Pending proposals can be withdrawn, using an accessible confirmation; withdrawal does not change the task. Review/selection, workroom, messaging, submission, revision, and completion remain future groups.

All Group 27 writes use browser local storage and frontend-session authorization. No API, database transaction, server constraint, payment, or remote file storage is claimed. Browser verification covers 360 × 740, 390 × 844, 768 × 900, 1280 × 800, and 1440 × 900 across all three routes, including draft restoration, submit, duplicate/owner/closed/expired blocking, current-user scoping, proposal counts, filters, proposal inspection, withdrawal, and horizontal-overflow checks.

## Group 28 — Proposal review and solver selection

TSM-09 is implemented at `/dashboard/tasks/posted/[taskId]/proposals`. The route resolves the current frontend session before loading private proposal records and permits access only to the exact task owner. Submitted proposals can be filtered and inspected without scores, recommendations, or automatic ranking. The owner can manually reject a pending proposal or confirm one solver; selection accepts exactly one proposal, rejects the remaining pending proposals, records the selected proposal, solver, and time on the browser-local task override, and moves the task to Solver Selected. Revalidation prevents a stale or repeated selection from replacing an existing solver.

The selected task exposes `View Work Progress` into TSM-10. Group 28 uses deterministic browser-local services and frontend-session identity only; it is not a server transaction or production authorization boundary.

## Group 29 — Task workroom and execution

TSM-10 is implemented at `/dashboard/tasks/work/[taskId]`. Direct route access is limited to the exact task owner or the accepted proposal's solver. Unknown tasks, unrelated accounts, and tasks without a selected solver receive distinct safe states; private scope and submission information is not rendered to unrelated accounts. The same account can be an owner on one task and a solver on another because the role is derived relative to the requested task.

The workroom combines the original task brief and requirements with the accepted proposal's approach, completion date, experience, and proposed compensation. It displays the actual deadline, expected deliverable, a compact lifecycle view, chronological submission history, revision history, and meaningful stored activity events. It does not add chat, fake progress percentages, time tracking, project boards, meetings, payments, or invented activity.

Lifecycle permissions are centralized in `task-workroom.ts`. The selected solver receives a TSM-11 route link for Submit Work while the task is Solver Selected, In Progress, or Revision; the detailed submission form is intentionally not implemented in Group 29. For a stored Submitted record, the owner can request a specific revision (`Submitted → Revision`) or accept the submission (`Submitted → Completed`). Acceptance and completion are one authoritative prototype transition because the current approved lifecycle defines no separate accepted-task state. The owner can cancel active selected/in-progress/revision work after confirmation (`→ Cancelled`); existing agreement, submissions, revisions, and activity remain readable. Completed, cancelled, and closed workrooms are read-only. No payment action is implied.

Workroom records use typed browser-local storage with one service-level transition writing the task lifecycle and execution record. The current frontend cannot provide database transactions, server concurrency constraints, permanent file storage, or real authorization; those remain ASP.NET Core/Supabase dependencies. My Posted Tasks, My Proposals, Review Proposals, and Task Details use the expanded lifecycle and link to the canonical workroom route where eligible.

Group 29 verification (2026-11-04): `npm run typecheck`, `npm run lint`, and `npm run build` passed. The production build used Next's WASM SWC fallback because the local native Windows binary could not load. Chrome browser checks passed for owner, selected solver, unrelated account, no-solver and invalid-task states, revision, acceptance/completion, role action separation, dialog fit, and horizontal overflow at 360 × 740, 390 × 844, 768 × 900, 1280 × 800, and 1440 × 900.

## Group 30 — Work submission and task history

TSM-11 is implemented at `/dashboard/tasks/work/[taskId]/submit`. Direct access resolves the authenticated account against the accepted proposal and renders the active form only for the selected solver while the shared workroom is Solver Selected, In Progress, or Revision. Owners and unrelated accounts cannot submit through the route. Submitted, Completed, Cancelled, and Closed tasks show lifecycle-specific read-only guidance instead of an active form.

The deliverable record stores a required submission message, required deliverable description, up to five optional validated HTTPS references, optional completion notes, version, status, timestamp, and optional related revision ID. The repository has no secure object storage, so Group 30 deliberately provides no file input and claims no uploaded attachments. Save Draft is omitted because the workroom service has no genuine draft persistence contract.

`submitTaskDeliverable` performs the complete browser-local transition through one service operation. A first submission creates the next immutable version, moves the task and workroom to Submitted, and appends a `work-submitted` event. A revision resubmission preserves the previous submission, creates the next version linked to the active revision, records the revision's resolution time, returns the lifecycle to Submitted, and appends `work-resubmitted`. Current-state and selected-solver checks reject stale or duplicate attempts. The frontend service boundary is not a database transaction or production authorization mechanism.

TSM-12 is implemented at `/dashboard/tasks/work/[taskId]/history`. It applies the same owner/selected-solver privacy boundary as TSM-10, reads the same workroom record, and shows only stored execution events in oldest-to-newest order. Each event includes its recorded date, actor, contextual role where identifiable, and stored detail. Submission and revision history use the same reusable components as the Workroom. View Submission opens the actual message, deliverable description, completion notes, HTTPS references, status, date, and associated revision. Completed/cancelled/closed history remains read-only; missing earlier lifecycle events are not fabricated from current state.

TSM-10 now links to Submit Work and View Full History and reads the shared Group 30 submission/history components. TSM-07, TSM-08, TSM-09, and TSM-03 continue to derive lifecycle state from the same authored task and accepted proposal records, while private deliverable contents remain restricted to execution routes.

Group 30 verification (2026-11-05): `npm run typecheck`, `npm run lint`, and `npm run build` passed. Chrome checks covered first submission, required-field and HTTPS validation, rapid duplicate activation, owner/third-party access denial, revision context and version-two resubmission, revision resolution, history consistency, submission detail, completed read-only history, and horizontal overflow at 360 × 740, 390 × 844, 768 × 900, 1280 × 800, and 1440 × 900.

Published browser-local listings now flow through seller management, the public store, catalogue search, and product detail without duplicating fixture state. Drafts stay private, edits propagate to public discovery, active promotions affect public prices, and store branding survives reloads. A development-only route at `/dashboard/new-products/test-data` loads or resets a clearly labelled deterministic dataset; it is not included in production navigation.

Run `npm run test:e2e` from `apps/web` while the local development server is available at `127.0.0.1:3000`. The Chrome journey covers registration and login, controlled seller data, dashboard and listing management, draft exclusion from the storefront, public search and detail navigation, edit propagation, unauthenticated seller-route protection, and horizontal-overflow assertions at 360 × 740 and 390 × 844.

## Buyer-to-seller entry workflow

Registration and login create a normal buyer account only. The personal dashboard and mobile account drawer show `Become a Seller` when no seller intent exists; they never infer seller access from authentication alone. The flow is `Personal Dashboard → Become a Seller (/become-a-seller) → Marketplace Selection`.

- New Products records New Product intent, starts NPM-04A, continues through NPM-04B, and unlocks listing creation and the New Product Seller Center only after profile and category completion.
- Reuse records account-specific interest and shows an honest coming-soon state. It creates no New Product profile and unlocks no seller management route.
- Both records New Product start and Reuse interest independently, then starts NPM-04A. Completing New Products does not complete Reuse.

Returning users receive a continuation action computed from their actual seller profile and category state. Seller setup, category setup, New Product management, and listing-authoring route layouts re-evaluate the signed-in account on refresh and direct URL navigation. Browser-local seller intent and non-sensitive setup records are keyed by account email; private CNIC files remain memory-only.

## TROVE Seller Center navigation

The completed seller journey is `Profile Setup → Category & Attribute Settings → Seller Dashboard`. Category settings save before routing to `/dashboard/new-products`; product creation is intentionally available from the shared Seller Center navigation and dashboard context instead of the category page.

The workspace sidebar groups Overview; Create, Manage, and Import/Export listings; Orders and Returns; Promotions; Bulk Preview and History; Storefront, Profile, and Category settings; and Add Another Marketplace. The expansion link returns to the existing seller marketplace selection without changing the completed New Product profile. Dashboard-wide quick-action duplication has been removed; the dashboard retains only contextual actions and evidence-backed operational summaries.

For a completed New Product-only seller, `My Account` resolves directly to `/dashboard/new-products`. Incomplete New Product onboarding resolves to the next required setup step, while buyers continue to `/dashboard`. Reuse-only intent does not route into the New Product workspace.
# TROVE Shop Sections

| Flow | Route | Implemented behavior | Persistence |
| --- | --- | --- | --- |
| Manage shop sections | `/dashboard/new-products/sections` | Create, rename, reorder, and safely delete up to 30 flat sections per New Product store | Browser-local prototype |
| Assign a listing | `/new-products/sell/new`, `/new-products/sell/[productId]/edit` | Optional single-section assignment and inline section creation without leaving the form | Saved on the local listing record |
| Browse a storefront section | `/stores/[storeId]?section=[sectionId]` | Public navigation shows ordered, non-empty sections and filters eligible published products | Browser-local prototype |

Deleting a section preserves its products and clears only their section assignments. All Products continues to include assigned and unassigned eligible products.

## RELAY discovery and item details

RUS-01, RUS-02, and RUS-03 use one typed frontend fixture service across `/reuse`, `/reuse/browse`, and `/reuse/[itemId]`. Detail records keep product condition, listing status, availability, and classification separate; show only stored category attributes, defects, handover methods, repair disclosures, and asking-price history; and label seller verification as manual or simulated. Same-category related items are resolved from the same source rather than hard-coded on the detail page.

RUS-04A, RUS-04, and RUS-05 extend that source with seller-specific browser-local configuration and records. The shared Seller Center identity is reused; no Reuse subcategories or second seller profile are created. Configuration exposes the exact 35 main categories. Read-only attribute templates are available only for Laptops, Furniture, and Audio Equipment and Headphones because those are the categories backed by current Reuse fixture attributes; the remaining category definitions are an explicit schema gap rather than substituted New Product fields. Draft listings remain private, locally published records join Reuse discovery/details, and edits preserve the listing ID, owner, status, and existing media unless the seller explicitly changes them. Local media uses data-URL previews and is not uploaded to object storage. Persistence, authorization, conflict detection, and publication are prototype behaviors and are not backend-enforced.

RUS-06 and the connected RUS-07 status page use a private browser-local offer store. A buyer may create one pending offer per listing; a recorded buyer or seller may counter only when the other participant sent the latest proposal. Counteroffer context is carried by an `offerId` query parameter because the documented RUS-06 route has no offer identifier. History uses pending/accepted/rejected/withdrawn/expired state vocabulary from the TRD, but only pending offer and counteroffer creation are enabled. Acceptance and all reservation behavior remain unavailable because the ASP.NET offer transaction, reservation lock, and DEC-003 expiry policy are not implemented. No expiry, arbitrary discount rule, payment, escrow, or concurrency guarantee is represented.

RUS-07 displays the related listing and keeps offer, reservation, transaction, and handover status separate. Pending first offers and counteroffers are available only to the recorded participants; unauthorized and missing records share a nondisclosing unavailable state. Browser-local records refresh through the shared offer event and storage changes. Reservations, acceptance, price benchmarking, public seller profiles, backend authorization, and Supabase persistence remain unimplemented, and no private contact information is exposed.

RUS-08 reserves `/reuse/handover/[transactionId]` for the private inspection and handover workflow. The route requires an authenticated frontend session, but the current prototype has no accepted-offer transition, reservation, Reuse transaction, category checklist template service, checklist instance, evidence upload, schedule, or handover confirmation service. It therefore renders a nondisclosing unavailable state and does not fabricate a transaction, checklist responses, evidence, completion percentage, or handover action. The documented future workflow must resolve and authorize the transaction, load its listing category and checklist instance, preserve Pass/Issue/Not Applicable responses and notes, keep checklist completion separate from handover confirmation, and use the authoritative backend transition for any completion.

RUS-09 is implemented at `/reuse/[itemId]/price-benchmark` and is linked from RUS-03. It resolves the exact published listing and keeps its seller asking price separate from benchmark evidence. A typed frontend service boundary supports available and insufficient results, while the page separately handles listing-not-found and service-failure states. The current service returns insufficient evidence because `apps/api` and `services/analytics` are unscaffolded and the repository contains no completed Reuse transaction dataset. No range, sample count, chart, percentage judgment, confidence score, or comparable record is fabricated. The available-result presentation is reserved for a future backend-authoritative aggregate containing PKR bounds, valid comparable count, comparison dimensions, optional coverage period, method metadata, and limitations. The intended method is the 25th–75th percentile range over valid comparable completed transactions; DEC-005 leaves the minimum evidence threshold unresolved.

RUS-10 is implemented at `/dashboard/reuse` using the existing frontend session, shared seller-onboarding record, shared seller setup, Reuse listings, and Reuse offers. Access requires the account-owned `reuseInterestSavedAt` permission; no seller ID is accepted from the route or query. Active, draft, and reserved listing counts are derived separately from seller-owned records, and pending offers are scoped by the stored seller email. Completed transactions, average days listed, listing issues, expiry alerts, and reservation/handover activity remain unavailable because their authoritative records, expiry rules, event services, or definitions do not exist. Listing summaries link to RUS-11 filters, and the analytics panel links to RUS-12 while preserving its unavailable metric boundaries. Recent listing records use actual stored listing timestamps and do not claim to be a transaction event feed. The dashboard listens to the shared local listing and offer events so supported counts update from the same prototype sources.

RUS-11 is implemented at `/dashboard/reuse/listings` and connected to RUS-10 summary filters. It requires the account-owned Reuse seller permission, reads only exact owner-email matches from the shared browser-local Reuse listing source, and supports URL-backed title/category/brand/model search plus listing status, draft lifecycle, category, condition, minimum price, maximum price, and bounded pagination. Condition, status, and availability remain separate. Draft and Active records expose the existing edit route; non-Active published records are read-only because no approved edit transition exists, and the edit form enforces the same restriction on direct access. The repository has no Reuse bulk-operation, preview, per-record result, history, or state-checked rollback service, so RUS-11 provides no selection or bulk mutation controls and documents that boundary. No deletion, restoration, expiry, reservation, or donation transition is invented.

RUS-12 is implemented at `/dashboard/reuse/analytics` with the same account-owned Reuse permission and exact owner-email scope as RUS-10 and RUS-11. Its local service derives only traceable evidence from the complete seller-owned browser-local listing set: lifecycle counts, listing-record volume by category, and individual reductions where a later asking-price history entry is lower than the immediately previous entry. These are explicitly not sales, buyer demand, or market benchmark values. Listing edits now append an asking-price history entry when the asking price changes, allowing RUS-03 and RUS-12 to read the same evidence source. Average days listed, offer conversion, completed transactions, category demand, unsold inventory, aggregate price-reduction performance, sample thresholds, reporting periods, and export remain unavailable because their authoritative data or approved definitions do not exist. The ASP.NET API and Python analytics service are unscaffolded, so no backend analytics integration is claimed.

## Supabase SSR authentication integration — 2026-11-26

- `TRD-DEC-02` frontend choice is Option C: `@supabase/ssr` browser/server cookie sessions use `NEXT_PUBLIC_SUPABASE_URL` and `NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY`. The localStorage account/session fallback and hardcoded demo seller login were removed; buyer-first registration and existing auth layouts were preserved.
- `apps/web/src/proxy.ts` refreshes cookie sessions and applies optimistic redirects for account, dashboard, admin, selling, task-authoring, and donation-authoring routes. `apps/web/src/app/auth/callback/route.ts` exchanges Supabase codes, forwards verification/reset errors, and applies safe return paths.
- Verification: `npm run lint` passed with one pre-existing warning in `src/components/donations/resource-preview.tsx`; `npm run typecheck` passed; `npm run build` passed with the environment's existing Win32 SWC fallback warnings.
- Limitations: no Supabase credentials were committed or used in this pass; live sign-up, login, verification, reset, and callback journeys still require configured environment values and browser verification. ASP.NET Core token validation and backend authorization remain absent. Legacy frontend scripts that seed `conflumix.frontend.session` must be migrated before those journeys can run again.

## Portability and service scaffolding — 2026-11-28

- Objective: preserve cross-platform development. WSL remains optional OpenCode tooling; Windows PowerShell is a supported environment for running and developing every service, and hosted Supabase is the shared database.
- Added `.gitattributes` to normalize line endings and keep Windows-native scripts CRLF. Expanded `.gitignore` for Supabase CLI machine-local state (`supabase/.temp/`, `supabase/.branches/`, `supabase/.env`), Python/tool caches, and local .NET settings.
- Added Windows PowerShell setup and environment-ownership guidance in `docs/DEVELOPMENT.md`; README now links to it and no longer claims the repository is only in the documentation phase.
- Added a minimal .NET 10 API scaffold in `apps/api` with `GET /` and `GET /health`, standard configuration examples and a README. No domain endpoints, Npgsql usage, JWT validation, or database access were added; those remain pending project decisions.
- Added a minimal FastAPI scaffold in `services/analytics` with `GET /` and `GET /health`, pinned runtime/test requirements, and a Windows-compatible venv startup guide. No analytical pipeline was added.
- Added portable Supabase CLI configuration (`supabase/config.jsonc`), a version-controlled migrations directory with a pending-approval note, a placeholder seed, and CLI setup documentation. CLI authentication/link metadata stays outside Git.
- Verification (2026-11-28): `npm run lint` passed with the same pre-existing `resource-preview.tsx` warning; `npm run typecheck` passed; `npm run build` passed with the environment's known SWC Win32/WASM fallback warnings. `dotnet restore` and `dotnet build` succeeded for `Conflumix.Api.csproj`; `GET /health` returned `{"status":"ok"}` when started through PowerShell 7. Analytics dependencies installed into a local `.venv`; `python -m pytest -q` passed (one Starlette/httpx deprecation warning) and `GET /health` returned `{"status":"ok"}` when started through PowerShell 7. PowerShell 7 also reported Node v24.19.0 and npm 12.2.0 on the Windows path. Supabase CLI 3.4.0 was available through `npx supabase@latest`; no CLI was installed globally and no link/login was performed.
- Limitations: API and analytics are scaffolds only; no domain endpoints, database connection, JWT validation, applied migrations, or hosted-Supabase integration was tested. No Linux/PowerShell cross-machine matrix or CI exists. Frontend feature code was not changed; existing uncommitted work was preserved. The new `.gitattributes` normalizes line endings so pre-existing CRLF-only diffs no longer appear as content changes; any future checkout uses LF for source files.
# 2026-12-07 — BE-NPM-03 product authoring integration

- Reused the existing TROVE product, media, uploaded-asset, seller, store and
  category entities; deployed hosted migration `20261207042923` for custom-category
  ownership, normalized typed attribute values and private product media.
- Replaced NPM-04/05 browser-local save/edit operations with authenticated ASP.NET
  API persistence and optimistic version checks. NPM-06 now uses deterministic
  backend validation and real publication rather than simulated completion.
- Verified hosted constraints, restricted grants and owner-scoped Storage policies.
  Rollback database smoke left no test records. API build, web type-check/lint/build
  and seven analytics tests passed. Live authenticated multi-account and browser
  upload/restart checks remain manual.
- Corrected the listing image save boundary: new selections are now uploaded and
  attached before media ordering, while existing and new media preserve the seller's
  requested sequence. The first ordered image is the cover. Cards support drag ordering,
  Alt+Arrow keyboard ordering, Set as cover and a compact labelled bin action.
- Corrected the publish/quality backend read path by replacing a pooled-connection-
  incompatible multi-statement prepared command with separate parameterized attribute
  and media reads. Media attachment now uses a collision-free temporary sequence before
  the final exact ordering transaction.
## 2026-12-07 — BE-NPM-03 product publishing replacement verification

- Replaced the product write endpoint with owner-scoped draft/read/update/quality,
  publish and media operations using parameterized Npgsql transactions.
- Added idempotent create IDs, optimistic update/publish versions, typed configured
  attributes, exact drag-order persistence and first-image cover semantics.
- Corrected multi-choice SQL validation, serialized concurrent media attachment and
  normalized cover/order after deletion.
- Actual checks: API build passed with zero warnings/errors; frontend TypeScript and
  production build passed; ESLint had zero errors and one pre-existing donations ref
  warning; analytics tests passed 7/7 with two environment/deprecation warnings.
- Browser automation was stopped at project-lead request. Authenticated creation,
  upload, refresh/readback and publication remain for manual acceptance testing.

## 2026-12-07 — BE-NPM-03 actual publication 500 diagnosis

- Matched the screenshot's request reference to the Windows API event log. ASP.NET
  JSON binding failed at `$.sectionId`: the listing form sent a browser-local
  `section-*` ID, while `ProductWriteRequest.SectionId` requires a UUID. Product
  handler and database writes were never reached for that request.
- Reconnected the listing picker to the existing authenticated sections API used
  by Seller Center. Stale local IDs are cleared, malformed IDs are rejected before
  submission, and malformed JSON is reported as a client error rather than 500.
- Frontend type-check, targeted lint, full lint (one unrelated donations warning),
  production build and API build passed. Authenticated browser publication and
  persisted readback remain pending project-lead manual verification.

## 2026-12-07 — BE-NPM-03 media attachment readback correction

- A user-reported client error occurred after upload: the listing service discarded
  each successful attachment response, then failed to match the new object path in
  a separate product GET. Hosted read-only inspection found one draft with five
  media rows and five active assets; no new API exception was present.
- The client now uses the media UUID returned by the successful attach call for
  exact ordering. On an ambiguous attach failure, it checks the owner-scoped
  listing before removing a Storage object that might already be referenced.
- Frontend type-check, targeted lint and production build passed. Live authenticated
  publication and refresh/readback are not verified because browser access was
  excluded by the project lead.
## BE-NPM-06 promotion integration — 2026-12-09

NPM-13 now uses authenticated, store-scoped promotion API endpoints rather than browser-local authority. Server preview/confirmation applies decimal-safe percentage or fixed discounts, disallows overlapping enabled schedules and preserves listing base prices. Hosted migrations `20261208203250` and `20261208203339` add composite scope ownership, event history and a narrow audit grant correction. Public catalogue/detail/storefront reads derive the effective price on Asia/Karachi dates. Python computes current-price and schedule descriptions; React renders five charts. The API and database health returned HTTP 200; anonymous promotion access returned 401. Authenticated demo tests created one active percentage and one subsequently disabled fixed promotion, verified replay/conflict/stale preview/edit/cancel guards, persisted rows, unchanged base prices and public catalogue/detail/storefront pricing. Full frontend typecheck and production build passed; lint had 0 errors and 3 pre-existing warnings; API build passed; Python suite passed 13 tests. Browser visual acceptance and a second-account authorization test remain pending; no browser-control capability or second authorized account was available.

A third tagged demonstration promotion was created by simultaneous confirmation attempts on one demo product: one succeeded, the other received HTTP 409. The winner was deactivated and all three promotion IDs were written to the isolated demo manifest. A category-scope read-only preview covered five published products and correctly exposed the existing overlap.
# 2026-12-09 — BE-NPM-07 public discovery implementation

The public TROVE landing, browse, detail and storefront paths now consume persisted
published listings through a bounded discovery API. Search, category descendants,
effective-promotion price filters/sorts, page counts, facets and store sections are
server-scoped. Public UUID details no longer fall back to fixtures; browser-only
cart confirmations were removed from these pages. The browse analytics extraction
now matches the public publication population and effective price.

Verification: hosted Supabase migration history inspected through BE-NPM-06; 21
published, 14 draft and 5 deactivated listings were observed without writes. The
read-only API integration script passed across five pages with no duplicates,
private detail 404, invalid-filter 400, store/section checks and price sorting.
Python browse analytics returned 21 valid prices and a histogram; its test suite
passed 13 tests. API build and frontend typecheck passed. The private product-media
proxy returned 503 because the local API user-secrets lack the server-only key;
image delivery and visual browser acceptance remain pending. No migration, test
record, commit or deployment was made.

## 2026-12-09 — TROVE product detail presentation

The detail gallery now uses contain sizing in its initial frame and thumbnails,
with previous/next buttons and an image counter. The detail summary now shows up
to four structured attributes and a short description preview; the complete
description and specification list remain below the overview. This changed only
frontend presentation. TypeScript validation passed. Browser visual acceptance
remains pending.

## 2026-12-10 — FORGE integration restoration

PR #16 integration omitted all existing FORGE endpoint registrations from `apps/api/Program.cs`; public discovery consequently returned 404 and FORGE pages displayed their established error states. Restored the five FORGE endpoint mappers, the missing login `useRouter` initialization, and persisted task-slug mapping. Database health, public discovery/references and unauthenticated protected-route boundaries were verified locally; API build and frontend typecheck passed. No FORGE stylesheet was removed: CSS imports remain intact. Authenticated browser acceptance remains pending.

## 2026-12-10 â€” BE-TSM-04/05 persistent proposal reconnection

The existing proposal pages still called the legacy browser-local `task-proposals` service. Persisted task UUIDs therefore could not complete the intended proposal workflow despite proposal endpoint code being present. Submit, tracking, review, withdrawal, rejection, and selection now use the authenticated task API. The form uses persisted slugs for links, UUIDs for writes, the server availability/ownership response, persisted duplicate checks, and a dynamic current-date constraint.

Verification: isolated API build completed with zero warnings/errors; frontend typecheck completed; lint completed with zero errors and four unrelated existing warnings; `/health` and `/health/db` returned HTTP 200; discovery/references returned HTTP 200; anonymous proposal-list and proposal-submit requests returned HTTP 401. Browser automation could not connect in this environment, so visual CSS/layout and authenticated publisher/solver acceptance remain manual. No migration was applied. The notification-type migration must be confirmed deployed before withdrawal/rejection notification writes can be marked verified.

## 2026-12-10 â€” BE-TSM-04/05 functional correction follow-up

- Restored the My Posted Tasks review action: positive persisted proposal counts now link to the task UUID-based owner proposal-review route rather than displaying a stale pending-integration label.
- Registered `POST /forge/publisher-summary` in FastAPI with the API-scoped `{ tasks }` input contract already used by ASP.NET. This restores the missing service route without giving the browser or analytics service database access.
- Made proposal notification writes conditional on the matching controlled reference type so an unapplied notification-type reference migration cannot roll back a valid locked withdrawal/rejection transaction. The migration remains unapplied; notification delivery is still pending authorized deployment.
- Python publisher calculations passed 3/3, analytics source compiled, and targeted FORGE ESLint completed without output. The API build is blocked by local NuGet connectivity; FastAPI HTTP startup is blocked because FastAPI is absent from the active Python environment. Authenticated two-account browser/database acceptance remains pending.


## FORGE manual acceptance follow-up: collaboration and private downloads (2026-12-11)

Read latest attachment and existing reference/source reports; preserved the staged
BE-TSM-06-08 candidate. SRS 8.11 permits task-associated collaboration through
available functionality. The top progress panel now explicitly describes
questions and coordination for both participants using the existing progress_note
transaction/history, with chronological recent notes; no duplicate chat store.

Found a concrete second download defect beyond missing server configuration:
DownloadAttachment applied the unrelated seller-image path regex to FORGE's
extensionless UUID/UUID keys. Read-only hosted comparison confirmed all five
objects exist/private, all match FORGE shape, none match seller-image shape.
First new regression failed on a valid extensionless path; dedicated FORGE
validation fixed it and the full rerun passed. Existing owner RLS now handles
uploader reads, and cross-participant reads retain the existing task/assignment
gate and server-only key requirement. Presence-only User Secrets/environment
inspection confirmed key missing and project URL correct. No key displayed.
Modern secret apikey-only and legacy JWT handling, bounded 5 MiB reads, meaningful
404/503 responses, no-store/nosniff, attached Blob download anchors and explicit
Download buttons are implemented. No schema, grants, Storage policy or data writes.

Checks: 14 simulated Storage credential/path/role-labelled response/failure cases;
13 task x 4 assignment x 2 role policy matrix and feedback boundaries; publisher
and proposal policy suite; frontend four analytical states, 84 permission cases,
Blob filename/MIME/bytes/DOM and six error cases passed. 26 Python tests passed
(two dependency deprecation warnings). Typecheck/targeted lint passed. Actual
restricted-role read-only production SQL and local FastAPI comparison passed
(3 solver proposals, 4 marketplace rows). Temporary corrected API5106 passed
29 HTTP smoke checks plus actual attachment anonymous401. No authenticated
publisher/solver download or rendered-browser pass is claimed: browser bootstrap
still fails before navigation with missing sandboxPolicy. Approved Storage key
and two-account manual acceptance remain outstanding. User services preserved.

Isolated low-memory/no-webpack-cache production verification started with 3.47
GiB free; repository next.config and user .next untouched. Final build, lint,
cleanup and listener checkpoint recorded below when completed. No commit/push.

Final acceptance-fix checkpoint: isolated production build exit0, compilation/
TypeScript/75 pages passed and application bytes match working tree. Full lint
0 errors/4 existing warnings. Task-generated isolated .next removed (exact verified
path only), export-only next.config restored. Final free space 3.20 GiB. Temporary
API5106 stopped gracefully; user frontend3000 PID7004, API5000 PID5192 and
analytics8000 PID576 preserved. Tasks page returned200 after initial20s timeout
and retry; API health/db and analytics health200. Existing API requires restart
to load C# fixes. No migration/data/auth/shared-notification/index/Git operation.
Detailed consolidated report includes safe hidden-input stdin User Secrets setup,
exact file list/URLs/DB instructions, all test counts and remaining blockers.


## Resumed five-issue acceptance: received feedback (2026-12-11)

Preserved prior progress/collaboration/private-file/SQL-chart fixes and staged
candidate. User clarified received feedback should appear in workroom AND shared
account page. Read USER-08/TSM-10/11/12 and SRS8.12: actual app.review record
a465bd10-08c6-487e-9cd1-9a1ebd462f30 is pending, so recipient content is correctly
withheld; UI lacked moderation explanation. Shared account reviews was separately
a hardcoded zero-count stub. Implemented central TaskFeedbackSql participant
visibility/count/page queries, existing-mapper /api/tasks/feedback endpoint,
prominent workroom received/own panel and connected existing account tabs with
real data/counts/eligible tasks and stale-read guards. Pending body/rating remains
private to author, received published records show author/time and escaped text.
No auto-publication, new moderation system, schema or private-record mutation.

Presence-only flattened and effective .NET checks both report SecretKey absent
for current project UserSecretsId; the user requested the secure command again
and it was supplied with hidden prompt and JSON stdin, never arguments/history.
Added --private-storage read-only production helper verifier; currently BLOCKED
by absent configuration, no Storage GET was attempted. Browser bootstrap again
fails before navigation with missing sandboxPolicy. No authentication bypass.

Verification: policy suites and 14 simulated Storage cases pass; 26 Python tests
pass (2 dependency deprecations); real READ ONLY analytics comparison passes
(3 solver/4 market rows); feedback production queries pass6 workroom identity
scopes +12 account tabs, privacy/counts/pages; React4 analytics/84 permissions/
5 workroom-feedback/6 account-feedback states and download DOM/error cases pass.
New presenter JSX fragment and test-only internal-method access failed initially,
were corrected, and reruns passed. Typecheck passed. Lint0 errors/5 warnings
(4 pre-existing, one request-counter cleanup warning). Isolated production build
exit0,75pages/TypeScript, application source matches export. Additional build
required by fifth-issue source changes; started3.20GiBfree, exact generated.next
removed and exportconfigrestored afterward; final2.92GiBfree.

Corrected API5106 passed33HTTP checks (29smoke+3account-anonymous+1realattachment
anonymous). Stopped gracefully afterward. User3000 PID7004/5000 PID5192/8000 PID576
preserved; APIhealth/db and analyticshealth200. Actual original API is supervised
by concurrently-k; restarting only its child would kill siblings, so restart is
pending the required secure config confirmation. No user service killed. Hosted
postflight4tasks/3proposals/2assignments/5attachments/1pendingFORGEreview; shared
existing uq_review_author_context index prevents repeated author/context feedback.
No migration, data, object, notification, key/log exposure or Git index/history
operation. Complete file/API/DB/testing/remaining acceptance details are in the
updated consolidated delivery report. Full acceptance remains unclaimed.


Secure configuration/restart resolved: user confirmed hidden-input setup success.
Effective .NET configured=True; --private-storage fetched4 existing private
assignment-linked objects via production helper and verified filename/MIME/size/
independent signature. Restricted DB READ ONLY/Storage GET only; no secret/path/
content emission. This is server delivery, not authenticated participant HTTP.
Verified original API5192/supervisor2032; requested API restart required unified
services to stop together under concurrently-k. Stopped exact API, waited for
3000/5000/8000 to release, restarted root Development command. First startup
aborted at Next dependency security nudge and killed siblings; retry succeeded.
No dependency/auth/config source changed. Actual restarted API5000 passed all33
checks again, health/db200 and FastAPIhealth/contracts200. Current frontend3000
PID17968/API5000 PID14156/analytics8000 reloader9444 worker11516. Root session
left running as requested restart; temporary5106 stopped. No duplicate ports.
Browser still cannot initialize; two-account manual tests requested. Existing
review remainspending awaiting approved shared publication; no moderation bypass.
Latest consolidated report supersedes earlier missing-key/restart-blocked notes.


## Lead-approved final FORGE navbar fix (2026-12-11)

Latest lead scope supersedes unfinished feedback/Account Overview work. Backed up
identified interrupted files under ignored tmp/forge-navigation-isolation-20261211
then removed only attempted Overview summary/import/mount/copy/styles/tests and
new forge-feedback-overview/task-dashboard-menu helpers. Earlier working personal
dashboard/review presenter/reviews page/task landing/forge.css restored to verified
bytes. Existing feedback/query/record/moderation behaviour preserved. No JSX error
remains. No database/Storage/API/migration/secret operation or publication feature.

PublicShell's existing session now gates My Dashboard inside existing desktop
navbar/native disclosure and mobile drawer on strict /tasks,/dashboard/tasks
contexts only. Existing TaskDashboardNav exports its destinations/current predicate
for reuse. Both dashboards always reachable without seller/prior activity gates;
scoped hover/active/focus/responsive styles in public.css; no new navbar/component.
Manage/Assignment shortcuts and workspace/analytics functionality unchanged.

Typecheck and targetedlint pass; full lint0errors/5existingwarnings. Existing
analytics/workroom/feedback/download structural regressions pass, six workspace
nav cases and60 PublicShell session/context/drawer cases pass. Browser connector
still fails before navigation (missing sandboxPolicy); no visual/authenticated
mobile/desktop claim. Both anonymous dashboard paths redirect/login200; tasks200.
Final production build exit0/TypeScript/75pages; source matches verified export.
Initial1.69GiBguard failure shell mistakenly continued; canceled only isolated
build process tree, corrected guard exit and reran with3.15GiBfree/oneworker/
1536MiB/cacheoff. Removed exact generated export.next afterward; final3.13GiBfree.
No user cache/dependencies/source removed; recovery backup retained.

Pre-task staged-indexSHA256 preserved exactly. No stage/commit/push/branch action.
Existing3000 PID17968/5000 PID14156/8000 PID9444 healthy and left running;5106free.
No application server started/stopped. Complete limited source/recovery/docs file
list and manual desktop/mobile paths are in consolidated report. Shared moderation
remains separately under Zeeshan; no claim of full BE-TSM-06-08 acceptance.


## 2026-12-12 ? Lead-approved final FORGE workflow integration

Implemented independent UUID-keyed role onboarding/private photos, persistent Publisher/Solver Studios, fixed-price new tasks, ranged proposals and explicit solver price confirmation, immutable assignment agreement snapshots, atomic completion/rating and direct FORGE participant feedback. Applied only the two reviewed new migrations (hosted versions 20261212142134/20261212142151); preserved existing records and published the one eligible pending review with an audit entry. Shared notification retrieval remains deferred.

Verified API build, frontend typecheck/targeted lint, 81-static-page production build, 63 Python tests/pip health, actual nine analytics HTTP routes, SQL/FastAPI consistency, 20 rolled-back hosted transaction assertions, 30 profile SQL scopes, feedback isolation/pagination, four existing private Storage objects and frontend regression cases. Browser tool failed to initialize (missing sandboxPolicy), so no authenticated browser/mobile acceptance is claimed. Private DOCX hashes unchanged; no Git commands or dependency/configuration changes. See docs/database/FORGE_APPROVED_ENHANCEMENT_20261212.md for exact URLs, tables, files and remaining acceptance steps.


## 2026-12-12 ? Targeted role-aware FORGE navigation correction

Replaced universal four-action landing/fixed navbar links with two actions derived from the existing authenticated backend profile and completeness predicate. Retained Studio sidebars, underlying posted/proposal routes and existing entry actions inside Studios. Shared shell session/context, successful-save invalidation, focus revalidation, abort/session-identity guards and loading/error states prevent stale/incorrect role presentation. No migrations, business/backend/auth implementation, notifications or analytics changes; no Git operations. Controlled role/lifecycle tests and existing regressions (360 navbar cases) pass; frontend typecheck and six-file lint pass. Browser bootstrap remains blocked by missing sandboxPolicy; authenticated browser/mobile acceptance is not claimed. Final build evidence: docs/testing/FORGE_ROLE_NAVIGATION_20261212.md.


## 2026-12-12 ? Final Studio UI cleanup

Removed four redundant horizontal personal-dashboard row render sites inside the persistent FORGE Studio shell. Updated publisher heading/metadata to Manage Tasks and role-specific eyebrows, preserving My Proposals and all routes/data/handlers. Fixed oversized execution-file controls at their broad submission-input CSS cause. Reproduced a zero-filled 256px cached logo response (HTTP200 image/webp, all6678 bytes zero); original PNG and 384px variant decode. Existing shared logo now uses direct PNG delivery on FORGE only; live header/footer markup and cookie-free image decode verified. No cache files deleted, authentication changes, business/API/database changes, academic document changes or Git commands. Frontend typecheck, scoped lint and UI/role/regression tests pass. Browser initialization is still blocked by missing sandboxPolicy; signed-in/viewport/actual Incognito acceptance is not claimed. See docs/testing/FORGE_STUDIO_UI_CLEANUP_20261212.md for final build evidence and exact file inventory.


## 2026-12-12 ? Final separation of FORGE landing and My Dashboard policies

Final approval keeps landing actions in solver/browse then publisher/post order, including dual-role Solver Studio then Publisher Studio. My Dashboard now shows completed management roles only, Publisher then Solver; it is absent for guests/no completed role/loading/error. Marketplace actions and dashboard leaf pages are excluded from desktop/mobile dropdowns. Backend-derived role loader, onboarding invalidation/session handling, Studio sidebars and all business functionality are unchanged. Exact ordered policy/markup tests, 360 navbar contexts, Studio regressions, typecheck and scoped lint passed. Updated final comprehensive testing criteria before the subsequent audit; no authenticated comprehensive audit is claimed. No Git operations, migrations or academic document changes. Final production/service evidence: docs/testing/FORGE_FINAL_ROLE_NAVIGATION_20261212.md.

## 12?13 December 2026 ? FORGE final independent audit

Read current source/technical docs and approved private references; no Git/GitHub operations. Fresh automated checks included .NET build/rules, 23 rollback enhancement checks, 10 constraints, 30 profile reads, SQL/FastAPI consistency, feedback scopes, 6 existing private-file deliveries, 63 Python tests, 9 analytical endpoint responses, 100 read-only HTTP assertions, frontend typecheck/lint/regressions and matching-source isolated production build (81 static pages). Lint: 0 errors/5 existing warnings; Python: two deprecation warnings. No dependency changes, migrations or permanent fixtures.

Narrow defects corrected: manual/noValidate pricing paths lacked complete early range/precision checks, and seven FORGE currency renderers rounded valid cents away. Added shared presentation/validation helper and 45 regression assertions; API decimal enforcement unchanged. Extended publisher boundary tests and rollback independent-role/seller-isolation tests.

Hosted MCP: expected project, 50 migrations, 5 tasks/4 proposals/3 assignments/2 role profiles unchanged after rollback checks; no checked integrity violations. Actual dual-role accounts: zero, so no live dual-role onboarding claim. Browser runtime still fails `missing field sandboxPolicy`; authenticated/manual viewport/session/IDOR/concurrency verification not claimed. Shared notifications retrieval remains deferred. Approved analytics availability wiring and per-proposal compensation visualization remain partial. Windows execution policy blocked PowerShell smoke scripts; no bypass; independent Python HTTP audit passed.

Decision: READY WITH DOCUMENTED LIMITATIONS. Final A?K evidence, exact audit-only files, remaining acceptance steps, URLs and service lifecycle are in `docs/database/FORGE_APPROVED_ENHANCEMENT_20261212.md`. Approved private DOCX hashes unchanged. Temporary audit-owned services are stopped at completion; unrelated developer processes must be preserved.

## 13 December 2026 - FORGE pending Data Science completion

Completed only DS-04 declared-skill availability and TSM-09 publisher proposal compensation comparison. Existing schema/onboarding/roles/workflows untouched. Reference UUID/custom namespaced declarations aggregate distinct eligible solvers; Python unions profile/demand keys and distinguishes verified zero from unavailable. Current global profile snapshot is explicitly separate from filtered task-publication demand. Owner-scoped existing proposal API requests an additive individual comparison series; seven persisted monetary fields are distinctly labelled, with assignment-only agreed values and no inferred legacy snapshots. My Proposals remains unchanged.

Fresh evidence: API build 0 warnings/errors; 69 Python tests/two existing deprecations; 41 targeted frontend assertions plus existing regressions; typecheck; lint 0 errors/five existing warnings; matching-source isolated production build 81 static pages; all nine analytical endpoints 200. Read-only nine-profile SQL fixtures yield six exact keys, live aggregates/ratios match, and one actual owner proposal's seven amounts match SQL. No hosted test records or migrations. Browser retry still fails missing sandboxPolicy; valid-session visual/cross-account acceptance not claimed.

Existing developer web/API processes were preserved after ports became occupied; updated API tested on temporary 5001. Audit-owned analytics 8000 and isolated API are stopped at completion. Restart the developer API normally to load the new source for manual acceptance. Full implementation files, contracts, formulas, tests, corrected TSM-09 attribution, exact URLs and final lifecycle are in `docs/database/FORGE_APPROVED_ENHANCEMENT_20261212.md`. READY WITH DOCUMENTED LIMITATIONS; shared notification retrieval and earlier broader audit limitations unchanged. No Git/GitHub operations or academic specification edits.
