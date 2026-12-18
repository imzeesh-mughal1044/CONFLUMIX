# BE-DON-01 — Organization registration and Studio

Date: 2026-12-18. **Current organization-only BE-DON-01 scope implemented and technically verified. Lead-approved hosted migration `20261218054915` is applied; temporary test data was removed. Need publication and contribution workflows remain later groups.**

## Approved scope and requirements

The lead supplied Blueprint group **BE-DON-01 — Organization Registration and Verification**, associated with **USER-09**, **ADM-02**, **DON-12**, then explicitly narrowed the current implementation:

- Organization information and private supporting evidence for future verification.
- Profile completion enables Organization Studio; manual administrative review, verification submission and approval workflows are deferred.
- Manual verification must not gate future need publication or receiving donations.
- Completion measures information availability, not authenticity or competency.
- Preserve identity, ownership, suspension and existing verification/payment infrastructure.
- Explicit approval required before hosted migrations.

This instruction supersedes the older verified-only publication expectation for this slice. Approved academic specifications were not edited. USER-09 and ADM-02 retain their existing implementations; no new review or submission screen/endpoint was introduced.

| Requirement | Source implementation | Verification status |
|---|---|---|
| Shared identity and participation | Existing validated Supabase JWT → `ProfileStore` account ID; no seller prerequisite or separate account | Two existing accounts passed independent persistent profile creation; no seller prerequisite |
| Organization create/read/edit | `/api/haven/organization/me`; private base organization + membership + profile extension, atomic writes | Actual API and browser edit/refresh persistence passed |
| Duplicate prevention | Unique profile owner, account-row creation lock, version conflict checks | Three concurrent creates produced one success and two 409 conflicts; stale save rejected |
| Supporting information | Operational form, optional contextual fields, private typed evidence uploads | Actual private upload/download/removal and cross-account/direct-Storage denial passed |
| Organization eligibility | Active account + active owner membership + complete profile; suspended/rejected organization blocked | Completion while unverified, ownership isolation and suspension restrictions passed |
| Studio and sidebar | Existing DON-12 route becomes Organization Studio; profile/register routes share the same sidebar | Production build plus actual unmocked Studio/profile/sidebar/refresh/four-width checks passed |
| Future need/contribution access | Eligibility uses completion, not `verification_status='verified'` | No need publication/contribution endpoints are implemented by this group; future groups must use the same rule |
| Review/status infrastructure | Existing verification tables/states untouched; no self-verification field accepted | No review/payment infrastructure changes |

The SRS supplies **FR-HV-001–012** participation and **FR-HV-013–030** organization-profile/review ranges; it does not enumerate each field as an individual FR. Current-phase review exclusions above are explicit lead decisions, not missing implementations to conceal.

## Field contract

Studio requires twelve explainable attributes: organization name/type, mission, description, official email, phone, office address, city, operational area, authorized representative, designation, beneficiary groups. A draft requires a name of 2–160 characters; provided fields still undergo server validation. A completed profile cannot be edited into an incomplete state.

Optional/context-dependent: establishment year (1800–current year), registration reference, WhatsApp, website, up to ten social links, previous welfare activities, logo and private evidence. Registration evidence is collected where applicable; this phase imposes no blanket incorporation-document requirement. Beneficiary groups are bounded to twenty labels, not named beneficiaries. Email/representative defaults reuse the current account; saving the organization does not overwrite account/seller/FORGE identity or roles.

Completeness = count of nonempty required saved attributes / 12. It is a field count with missing-field explanation, not a weighted trust, competency, charity-registration or authenticity score. Supporting documents never silently set `verification_status`.

## API and persistence

All routes require a validated bearer and active account; all carry existing rate limiting. Responses contain private organization data only to its current owner. No public organization or representative endpoint was added.

| Method/path | Contract |
|---|---|
| `GET /api/haven/organization/me` | Owner-scoped profile, version, completion timestamp, verification status, document metadata, completeness and eligibility; account defaults when absent |
| `PUT /api/haven/organization/me` | `{profile,version,complete}`; version 0 creates; subsequent saves require exact version; 400 validation, 409 stale version; no actor/verification/status input |
| `POST /api/haven/organization/documents/{kind}` | Multipart `file`; kinds logo/registration/activity_evidence/other; draft must exist; 5 MiB/file, twenty current documents; images or PDF, image-only logo |
| `GET /api/haven/organization/documents/{id}` | Owner-authorized attachment bytes; private no-store, nosniff, safe attachment filename; never exposes object path or secret |
| `DELETE /api/haven/organization/documents/{id}` | Owner-authorized soft removal of access; object remains private for future retention handling |
| `GET /api/haven/organization/analytics` | Complete eligible organization only; consistent repeatable-read extraction → internal Python; 503 on absence/failure, never fake zero |
| Internal `POST /v1/haven/organization-dashboard` | Bounded natural-grain resource/need/claim/handover/allocation arrays; descriptive summaries only; keep FastAPI internal |

Source files: `apps/api/HavenOrganizationEndpoints.cs`, `HavenProfileRules.cs`, `HavenAnalyticsSource.cs`; existing `Program.cs` maps the endpoints. Parameterized SQL scopes by the server-resolved account. Save locks the account and current profile/organization; duplicates cannot race past the unique owner constraint. Body fields cannot assign another owner, verification result or completion timestamp. New private-table RLS uses transaction-local `app.haven_actor`; the extension's composite FK binds profile ownership to the base organization creator. Document operations lock and recheck the owned active organization/member.

## Approved and applied migration

Canonical applied SQL: [`../../supabase/migrations/20261218054915_haven_organization_profiles.sql`](../../supabase/migrations/20261218054915_haven_organization_profiles.sql). The historical [review candidate](migrations/BE_DON_01_PENDING.sql) is retained with an applied warning; do not replay it. CLI migration-file generation was attempted but the registry was unavailable and the cached executable was invalid; no dependency or CLI installation was performed. The lead then approved it; Supabase MCP applied the exact reviewed SQL against `ddjwwkhvtcmuwkjjukbk` as `20261218054915`, and the returned version was reconciled into version-controlled migrations.

The applied additive migration:

1. Adds a supporting unique `(id,created_by)` key to the existing organization table.
2. Adds private `app.haven_organization_profile` (one per owner; creator FK, JSON object/size/completion checks, version).
3. Adds private `app.haven_organization_document` (bounded metadata, constrained types, unique object path, one current logo, organization index).
4. Adds owner RLS on new tables, revokes default broad operations, and grants only runtime SELECT/INSERT plus specific update columns. No browser/analytics-role business-table access is added; no role membership or unrelated default ACL is changed.
5. Adds private `haven-organization-documents` Storage bucket, bounded MIME/size, **no browser policies**. Only the API server secret can perform Storage operations after authorization.

It does not change existing verification state, payment tables/functions, marketplace records, notifications or published-media privacy. Hosted preflight found zero organizations/members, existing private schema denial to browser roles, existing runtime table grants, and no organization bucket. The initial inspection report preserves detailed constraints/default privilege/Storage findings.

Rollback: transaction failure should roll back the SQL batch. After successful application, prefer rolling back application code while retaining private records. Removing new objects requires a separate reviewed migration, explicit approval, dependency inspection and secure export/retention handling; never drop populated profile/document tables or delete a bucket containing evidence as routine rollback. Soft-removed/replaced evidence remains private; automated retention/purge is a documented follow-up, not claimed as implemented.

## DON-12 Data Science traceability

Exact source: supplied **CONFLUMIX - Data Science Enhancement .docx**, HAVEN **B.2 DON-12 — Donation Dashboard**, statistical/visualization tables and shared pipeline §C. There is no separate approved organization-competency DS identifier. Do not relabel the completeness counter as one.

`services/analytics/src/haven.py` uses Pandas deduplication/grouping/time handling and NumPy finite-value/mean/median calculations. React renders charts; no Python plot images or invented dataset is used.

| B.2 metric/output | Definition and source | Status/dependency |
|---|---|---|
| Donation completion rate | Completed handovers / eligible non-cancelled handovers; claims never enter denominator | Source + numerical tests; no hosted organization cohort yet |
| Mean/median fulfilment duration | Valid elapsed hours from linked claim creation to completed handover; missing/reversed sequences excluded and counted | Source + controlled tests |
| Allocation percentage | Reserved / (current eligible available + reserved), per owned-resource category/unit; handed-over quantities separate | Source + unit/conservation tests |
| Most frequently donated category | Highest completed handover count, ties retained; explicitly labelled count basis | Source + tie test |
| Weekly contribution activity | Resource creation, approved-claim decision time, completed handover time; Monday weeks in Asia/Karachi | Line chart + timezone/decision-date tests |
| Unmatched active needs | Approved/matched/allocated needs lacking a recorded compatible match to an active available resource | Counts record absence, not a new matching algorithm; depends on later matching producer |
| Estimated contribution value | Unavailable without approved unit values/method | No estimate fabricated |
| Resource allocation stacked bars | Available/reserved/handed-over quantities, separate category/unit groups | Chart structure retained when empty |
| Handover-status donut | Distinct persisted handovers by actual status | Empty ring/message when absent |
| Category contribution bars | Completed handover counts by category | Empty axes/message when absent |

Source extraction remains at each table's natural grain, bounded to 10,000 rows per source; larger datasets return unavailable instead of truncated analytics. Repeated event history cannot inflate quantities. The runtime API extracts private data; Python receives only analytical attributes, no contacts, addresses or documents. Raw identifiers never return in dashboard results except category reference keys for comparable grouping.

UI differentiates loading, genuine empty operational data, insufficient denominators/duration samples, unavailable quantity/value estimates and service failure. Required chart structures remain visible in empty/failure states. No static fixture counts feed Studio. DON-11, DON-02, DON-07, DON-09 and DS-05 remain their later-group scopes; no completion claim for them.

## Academic implementation evidence

- DSA: bounded C# hash-set-style distinct normalization and fixed required-field scans, dictionary validation errors; SQL relational ownership joins, deterministic UUID tie-break ordering and bounded extraction. No artificial selection/ranking.
- Database Systems: existing identity/organization/member relationships, atomic creation/update, creator composite FK, uniqueness/check constraints, indexes, optimistic concurrency and new-table RLS. Eight actual restricted-login RLS/constraint assertions and concurrent/stale HTTP tests passed.
- Software Engineering: typed request/response boundary, explicit lead scope overrides, field/analytics contracts, controlled tests and documented unavailable workflows.
- Computer Networks: bearer-authenticated browser → ASP.NET HTTPS target architecture, API → private Storage and internal FastAPI; local HTTP is development-only. Existing shared provider networking is untouched.
- Security: server identity/ownership/state checks, bounded payloads and signed-type checks, private server-only object access, no public business-table grants. No independent malware scanning or verified-authenticity claim.
- Data Science: actual authorized SQL sources → Python cleaning/aggregation/descriptive statistics → labelled React visualizations, denominators, quality counters and limitations.

## Tests executed

- API `dotnet build ... --no-restore -o .tmp/haven-api-build`: passed, zero warnings/errors.
- `dotnet run --project tests/backend/HavenProfileRules.Tests`: **25 checks passed**. NuGet vulnerability-feed lookup produced NU1900 network warnings; rules executed successfully.
- Frontend `npm run typecheck`: passed.
- Frontend `npm run lint`: zero errors, four pre-existing unrelated warnings.
- Frontend `npm run build`: passed; new routes generated. Existing workspace-root/multiple-lockfile warning remains.
- Analytics virtual-environment `python -m pytest services/analytics/tests -q -p no:cacheprovider`: **122 passed**, including **13 HAVEN cases**. Existing Starlette/httpx deprecation warning remains. System Python lacked pytest; tests used the existing analytics venv, with no package install.
- `tests/integration/haven-pre-migration.py`: **16 checks passed** across two approved existing accounts; anonymous access, server profile/completion validation, invalid document signature, notification read regression, API/database health, explicit migration-not-ready 503. No organization/document/payment write performed.
- All five actual `HavenAnalyticsSource` SQL statements executed through Supabase MCP for an all-zero nonexistent organization ID; all returned empty without SQL errors. This verifies hosted column/query compatibility, not endpoint authorization or populated calculations.
- Browser UI contract acceptance is recorded below when completed. Mocked responses are not evidence of database persistence or authorization.

Post-approval testing completed migration application, eight actual runtime-login RLS/constraint assertions, duplicate-create race, stale-save HTTP, cross-account profile/document isolation, private upload/download/removal and real browser edit/refresh. Populated extraction→FastAPI calculations used an uncommitted transaction and rolled back all operational fixture rows; public HTTP dashboards were tested with genuinely empty operational data. Full multi-marketplace transactional/payment/fulfillment acceptance was not executed by this group. Existing public/legacy HAVEN need/resource routes remain prototype surfaces, not proof that Group 2 is complete.

## Routes and manual verification

1. Sign in with an ordinary active account; open `http://localhost:3000/donations/organization/register` from the existing HAVEN landing. Save a named draft, refresh and verify saved data.
2. Fill the required operational fields and complete the profile; confirm `/dashboard/donations` opens without a manual review step and authenticity remains unverified.
3. Edit at `http://localhost:3000/dashboard/donations/profile`; refresh; exercise a second stale tab and expect a conflict rather than overwritten updates.
4. Upload optional logo and supporting image/PDF; download only through the authenticated API; verify cross-account document IDs reject and direct bucket access denies. Remove access and confirm download rejection.
5. Check desktop/mobile sidebar and labels/focus. Empty Studio must retain four analytical chart areas; stop only the task-owned analytics instance to verify failure differs from zero, then restore it for remaining checks.
6. Under a separate controlled test plan, seed actual later-group-compatible records and compare chart denominators/units/durations against Python reference cases. Do not initiate payments, invent fulfilled records in the product, or leave smoke-test records.

No payment infrastructure change, charge/refund or Git mutation was performed. The approved organization migration was applied; post-approval verification and cleanup are recorded below.


## Browser and regression evidence

`tests/frontend/haven-organization.mjs` passed using the approved existing login and explicitly mocked HAVEN responses: draft field validation, saved response, profile completion while unverified, Studio/reload, persistent sidebar, four empty chart structures, and service failure distinct from zero. Profile and Studio passed document-overflow checks at 1440/1024/768/390 pixels. The mobile screenshot was visually inspected; a small metric-font correction prevents “Insufficient” splitting inside narrow cards. Mocked responses do not establish database refresh persistence or backend isolation. Earlier browser attempts failed because the sandboxed Next proxy could not reach Auth; the successful run used the network-enabled temporary frontend. No account credentials were printed or committed.

Existing read-only regression passed twelve authenticated endpoints: auth/me, notification counts/FORGE list, TROVE and RELAY carts/orders, RELAY buying offers/reservations/community listings, and FORGE owned-task/proposal lists. Anonymous notification list/count returned 401. Web root, API health/database health and FastAPI health returned 200. This is bounded read regression, not a new payment, checkout, fulfillment or full marketplace workflow acceptance.

## Changed file inventory

- API: `apps/api/Program.cs`, `HavenProfileRules.cs`, `HavenOrganizationEndpoints.cs`, `HavenAnalyticsSource.cs`.
- Web routes: existing `apps/web/src/app/dashboard/donations/page.tsx`; new `dashboard/donations/profile/page.tsx` and `donations/organization/register/page.tsx`.
- Web UI/service: existing `components/donations/donation-landing.tsx`; new `organization-shell.tsx`, `organization-profile.tsx`, `organization-studio.tsx`, `organization-analytics.tsx`, `organization.css`, and `services/haven-organization.ts`.
- Analytics: existing `services/analytics/src/main.py`; new `src/haven.py` and `tests/test_haven.py`.
- Tests: new `tests/backend/HavenProfileRules.Tests/{HavenProfileRules.Tests.csproj,Program.cs}`, `tests/integration/haven-pre-migration.py`, `tests/frontend/haven-organization.mjs`.
- Documentation: `AGENTS.md` current-phase checkpoint, this report, historical `HAVEN_GROUP_01_PREFLIGHT.md`, reviewed/applied migration SQL, `docs/structure.md`, `frontend-flow.md`, `backend-flow.md`, `CONFLUMIX_SECURITY.md`, `DEVELOPMENT.md`, `DSA_IMPLEMENTATION.md`, `dsa/IMPLEMENTATION_CHECKLIST.md`, `security/SECURITY_IMPLEMENTATION_TRACKER.md`, `data-science/IMPLEMENTATION_CHECKLIST.md`, database `RELATIONSHIPS.md`, `SECURITY_AND_RLS.md`, and `workflow.md`.

## Group 2 dependencies

Implement actual need publication/editing and contribution/receipt authorization behind the same complete active organization boundary, without adding a manual verification gate. Later matching producers must maintain compatible recorded matches; allocation and handover producers must preserve units, quantities and event timestamps. No contribution percentage, payment extension, automated donation or fulfillment policy is introduced here. DON-12 calculation/chart foundations are present, but genuine populated end-to-end acceptance requires these persisted producers and the approved Group 1 schema.


## Historical pre-approval hosted and service postflight

Hosted read-only postflight still returned latest migration `20261217173155`, zero organizations/members, no HAVEN profile table and no organization-document bucket. Both runtime roles remain non-superuser/non-BYPASSRLS/non-CREATEDB/non-CREATEROLE; no role setting was changed. The migration approval boundary is intact.

Task-owned services were healthy during testing: web 3000, API/database 5000 and analytics 8000. They were then stopped; final port inspection found no listeners on 3000/5000/8000. Console shutdown signals stopped the final frontend and API. The first sandbox API and analytics required targeted termination after console attempts failed; only process IDs whose task command lines had been identified were stopped. No unrelated service was touched.

Final production build after the mobile metric-text correction passed. Generated `next-env.d.ts` route imports were restored to their original development form to avoid an unrelated generated-file diff. `git diff --check` found no whitespace errors.


## Post-approval hosted acceptance — 2026-12-18

The lead explicitly approved hosted application. Before applying, migration history, organization constraints, runtime role flags, default ACLs, Storage bucket privacy and all existing Storage policies were reinspected. Supabase MCP successfully applied `20261218054915_haven_organization_profiles`. Postflight verified both new table owners are postgres, RLS is enabled, browser/analytics roles have no table grant, runtime grants are narrow and the 5 MiB organization bucket is private with zero direct browser policies. Existing verification/payment infrastructure was not edited.

Executed post-approval checks:

- `tests/integration/haven-organization-live.py`: **32 checks passed**, two approved existing accounts. Concurrent creation (one success/two conflicts), draft/completion validation, versioned edits, stale/incomplete save rejection, ignored client owner/verification fields, independent owner profiles, private registration/logo upload, exact byte download, no-store/nosniff headers, cross-account read/removal rejection, soft removal and empty authenticated SQL→FastAPI results.
- `HavenProfileRules.Tests --database`: **8 runtime RLS/constraint assertions passed** using the actual restricted application login, transaction rolled back. MCP rejected SET ROLE; no role membership or grants were broadened to work around that. Tests cover missing actor, own/foreign profile visibility, immutable-owner permission, complete-profile field constraint, duplicate rejection and foreign document read/insert.
- `HavenProfileRules.Tests --analytics-database`: **11 populated numerical assertions passed**, using the actual API SQL extractor and FastAPI. One resource, one need, two claims/allocations/handovers existed only inside an uncommitted transaction. Expected completion 50%, mean/median 48 hours, reserved percentage 25%, handed-over quantity 2, one completed category event and no estimated financial value all passed. Rollback removed all operational test rows before other sessions could observe them. These were technical fixtures, never genuine fulfillment.
- Temporary test-organization suspension returned eligibility false, save 403, analytics 409 and private document 404; original unverified status was restored before cleanup. No actual account was suspended.
- Direct public and authenticated Storage requests for the genuine test logo both returned 400 (denied); authenticated owner bytes succeeded only through the authorized API.
- `tests/frontend/haven-organization-live.mjs`: actual unmocked persisted Studio, unverified eligibility, four empty charts, sidebar/profile edit and refresh, private document metadata and 1440/1024/768/390 no-overflow checks passed.
- Its `--analytics-down` mode stopped the task-owned FastAPI service and verified real service error/unavailable values, four retained chart structures and absence of the zero-activity message. The first outage run used a title-only selector while the UI correctly displayed the API detail; correcting that test selector passed without product changes.
- Security advisor returned only the three previously documented unrelated findings: promotion-function mutable search_path, pg_trgm in public and disabled leaked-password protection. No new HAVEN finding was returned.

Cleanup used exact test IDs plus organization name/creator guards. Both private objects were deleted through authenticated server-only Storage calls and confirmed absent. Metadata, profiles, memberships and organizations were removed in one guarded transaction that refused unexpected operational dependencies. Hosted postflight returned **zero organizations, memberships, profiles, documents and bucket objects**. No existing marketplace/account records were removed and no secret was printed. Original test credentials remain unchanged.

Changed-file inventory additionally includes the canonical migration, `tests/integration/haven-organization-live.py`, `tests/frontend/haven-organization-live.mjs`, `HavenDatabaseChecks.cs`, `HavenAnalyticsDatabaseChecks.cs`, and updated database migration/table/entity documentation. Earlier pre-migration tests and historical observations above are retained as dated evidence, not current blockers.

The group is complete for the lead-approved organization-only scope. Later groups must implement actual need/contribution/matching/allocation/handover producers using completion-based eligibility without mandatory manual verification. No independent authenticity certification, malware scanning or automatic retention/purge service is claimed. Final service health/stop postflight is recorded below.

Final post-cleanup regression repeated successfully: twelve authenticated shared/TROVE/RELAY/FORGE read endpoints, two anonymous notification rejections, web/API/database/analytics health and both accounts returning no retained organization. The 25 C# field-rule checks also passed again. Existing NU1900 vulnerability-feed network warning remains; no dependency was changed.

Final post-approval lifecycle: frontend 3000, API/database 5000 and analytics 8000 were healthy before shutdown. Only task-owned services were stopped; frontend/API handled console shutdown, analytics required targeted termination after its console signal did not release the port. Final inspection found ports **3000, 5000 and 8000 free**. All source/documentation changes remain uncommitted for project-lead review.
