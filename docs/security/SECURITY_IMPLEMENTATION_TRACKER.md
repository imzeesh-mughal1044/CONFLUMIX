# CONFLUMIX Security Implementation Tracker

## BE-DON-01 checkpoint (2026-12-18)

[x] Lead-approved hosted migration `20261218054915`, private RLS tables and private Storage with no browser policy. [x] Active JWT identity, owner/member/status restrictions, version/payload validation, file signature checks and private bytes. [x] Concurrent duplicate rejection, stale save, cross-account document isolation, direct Storage denial and organization suspension tested through actual API. [x] Eight RLS/constraint assertions used the real restricted login without changing roles/grants. [x] Two temporary organizations and all test documents/objects removed. No review/payment infrastructure change. [Evidence](../database/BE_DON_01_VERIFICATION.md).

## Shared notification integration checkpoint (2026-12-17)

Verified: active account/JWT-derived recipient, parameterized ID-array mutations, safe internal links, 1–50 batch bounds, idempotence, other-account 404/no-op, no browser table grants and no read-without-seen records. Runtime roles/default privileges/Storage policies were not broadened. Existing Supabase advisor warnings remain: mutable search_path on promotion validation, pg_trgm in public and disabled leaked-password protection; these are outside this change. [Verification](../database/SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md).

## RELAY fulfillment visibility (2026-12-13)

Seller and buyer order pages share a UI panel but use separate participant-scoped tracking API paths. Seller changes require the existing payment state, order state, expected shipment status and version; buyer updates are read only. Authenticated cross-role reads returned 404, and buyer JSON omitted delivery contact/address. No permission or schema change. [Evidence](../database/BE_RUS_07_VERIFICATION.md).

## Professional RELAY checkout eligibility (2026-12-13)

Authenticated owner-only commercial-settings repair uses a version check and requires a saved store policy; buyer checkout requires a held reservation and repeats delivery, payment and authoritative total checks. New professional direct and negotiated commitments require commercial setup. Existing reservations and accepted prices are not changed. No schema grant, provider secret exposure or new payment engine was added. [Evidence](../database/BE_RUS_06_VERIFICATION.md).

## BE-RUS-04 public discovery and saved listings (2026-12-12)

| Control | Evidence | Status |
| --- | --- | --- |
| Public eligibility | Discovery, detail, related and media queries require active RELAY listing, seller participation and store. | Live public listing/media passed; inactive-state SQL predicates inspected. |
| Input bounds | Fixed sort allowlist, 1–48 page size, numeric price bounds, validated UUID attribute key, parameterized SQL. | Invalid sort/minimum returned 400; selected facet matched genuine data. |
| Saved ownership | Bearer identity and active account required; GET/PUT/DELETE constrain `app.saved_item` by server-resolved account ID. | Anonymous GET 401; approved demo save/list/remove persisted. Second-account runtime isolation pending. |
| Private data | No browser table grants or migration. Product media remains private through the server-only media proxy. | Proxied image returned HTTP 200; no credential or document field in public response. |

[Full evidence](../database/BE_RUS_04_VERIFICATION.md).

## Shared notification integration (2026-12-12)

The single private `app.notification` table remains behind bearer-authenticated API routes with server-resolved recipient predicates and parameterized SQL. Historical FORGE mode is derived without altering records. Internal-link validation blocks unsafe destinations. Demo API list/count and idempotent already-read update passed; anonymous reads returned 401 and unknown ID returned 404. Second-account isolation and authenticated FORGE recipient tests remain pending. [Handover](../database/SHARED_NOTIFICATION_HANDOVER.md).

## RELAY seller analytics (2026-12-12)

| Control | Source and evidence | Status |
| --- | --- | --- |
| Seller and mode scope | `ReuseListingEndpoints.Analytics` reuses RELAY authorization and filters on resolved `seller_profile_id`; no browser seller ID is accepted. | Authenticated demo read returned its genuine empty set; anonymous request returned 401. |
| Safe analytical request | Only from/to dates are accepted, ordered and capped at 731 days; source is limited to 10,000 records. | Reversed range returned 400; unknown-filter rejection source/build verified. |
| Least privilege | Existing private listing grants and internal FastAPI forwarding; browser receives aggregate response only. | No migration or new grant. |

[Evidence](../database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-03 seller management (2026-12-12)

| Control | Source and evidence | Status |
| --- | --- | --- |
| Seller and mode scope | `ReuseListingEndpoints.Authorize` resolves active RELAY participation/store/category; management SQL constrains `seller_profile_id`. | Authenticated demo seller accepted; a different seller's listing read and mutation returned 404. |
| Safe filters and state changes | Fixed sort/section allowlists, parameterized SQL, price/page bounds, locked/versioned status transitions, guarded draft soft removal. | Authenticated filters and lifecycle actions passed; stale versions returned 409. Temporary records were cleaned up. |
| Least privilege | Existing private tables and storage reused; no migration or grant change. | No new exposure; full hosted grant audit not rerun. |

See [BE-RUS-03 verification](../database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-01 seller/category controls (2026-12-11)

| Control | Source and evidence | Status |
| --- | --- | --- |
| Authenticated marketplace activation | `SellerShopEndpoints.ActivateAdditionalMarketplace` derives account ID from JWT, requires eligible existing seller, locks its row and validates explicit store fields. | Compiles; authenticated acceptance pending. |
| Mode and object isolation | `SellerCategoryEndpoints.ResolveSeller` joins owned seller, active participation and matching store; taxonomy ID checks use the requested mode. Composite FK and unique configuration key remain. | Hosted constraint verified; two-account denial pending. |
| Draft concurrency and reference protection | Category save uses versioned row lock and transaction; RELAY referenced listing categories cannot be removed. | Compiles; live conflict test pending. |
| Least privilege | Private `app` table grants, default privileges and Storage policies were not widened by BE-RUS-01. | Hosted migration applied; grant audit pending. |

See [BE-RUS-01 verification](../database/BE_RUS_01_VERIFICATION.md).

## BE-NPM-10 analytics boundary (2026-12-11)

The new TROVE insights API requires a bearer identity and resolves the owned store server-side; product selection is checked against that store. SQL parameters, date and row limits, a repeatable-read read-only snapshot, and internal-only API-to-FastAPI forwarding limit data exposure and resource use. No browser business-table grant or analytics service database credential was added. Anonymous access returned 401; authenticated live extraction and unknown-product 404 passed against the updated API on port 5000. A two-seller denial test remains unavailable because the hosted project has one store with listings. See [verification](../database/BE_NPM_10_VERIFICATION.md).

## BE-NPM-09 review/return controls (2026-12-11)

| Control | Source and evidence | Status / remaining verification |
| --- | --- | --- |
| Authentication and object-level authorization | `TroveReviewEndpoints` and `TroveReturnEndpoints` derive buyer ID from validated Supabase JWT/profile, join order and item, and resolve the owned seller store server-side. Anonymous review returned 401; temporary seller self-review returned 409; buyer/seller readback was scoped. | Verified for one buyer/seller pair; unrelated-buyer BOLA test pending. |
| Input validation and safe rendering | Rating 1–5, comment/explanation length bounds, controlled return reason/quantity and seller decision allowlist; parameterized Npgsql commands; React text nodes escape buyer content. | Implemented; malicious-content runtime check pending. |
| Duplicate/race prevention | Partial unique review order-item index, unique return order-item index, order row lock and conditional requested-to-decision update; notification in same transaction with dedupe key. | Verified: two concurrent review submissions created one record and one 409; repeated review, return request and seller decision returned 409. |
| Database least privilege | MCP hosted check: API role has review INSERT, `authenticated` lacks review SELECT, analytics role has return SELECT. No browser business-table grant. | Verified for these inspected privileges; full grant matrix not rerun. |
| Reviewer privacy | Public projection excludes email, phone, address, order and payment IDs; public name only if existing public-profile setting permits it. | Implemented — response inspection pending. |
| Financial safety | Return request/approval does not change stock, order payment or create a refund; existing Safepay verification remains separate. | Verified in one COD test: payment stayed `not_collected`, stock unchanged after the request/approval. |

See [BE-NPM-09 verification](../database/BE_NPM_09_VERIFICATION.md). Existing provider-managed Supabase session/JWT behavior and BE-NPM-08 webhook limitation are unchanged.

## FORGE notification migration preflight follow-up - 2026-12-10

User authorization to deploy the reference-data fix is recorded, but the available `conflumix_api_login` cannot inspect migration history (`42501`) and no authenticated migration connector/CLI or migrator credential is configured. No migration was applied and no runtime grant was elevated. The new `tests/backend/ForgeNotificationChecks` uses a READ ONLY transaction to inspect reference codes, recipient/source integrity, persisted counts and duplicate groups; this is distinct from authenticated retrieval isolation or event-mutation testing. Hosted migration status and missing-type postflight remain blocked until approved migration access is supplied. See [deployment decisions and evidence](../database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

## BE-TSM-04/05 notification investigation - 2026-12-10

Read-only restricted-role queries verified three receipt/selection notifications with correct publisher/solver recipient relationships, null read timestamps and zero duplicate recipient/type/source groups. Shared notification page/bell use browser-local activity; no persisted list/mark-read API was found, so authenticated retrieval isolation remains unimplemented/unverified. Missing rejection/withdrawal reference codes were confirmed; migration history access returned `42501` and no migration was applied. Selection now creates rejection notices from only newly rejected pending rows inside the existing transaction, guarded by the deployed type lookup. Details, record IDs, deployment limitations and Zeeshan handoff: [verification](../database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md). Existing owner checks and JWT authentication are preserved; no grants or hosted writes changed.

## BE-TSM-05 assignment inspection - 2026-12-10

Live read-only inspection confirmed an accepted proposal, active assignment and `solver_selected` task, matching task/solver/owner references and exactly one assignment. Source selection verifies JWT-derived publisher ownership and lifecycle, locks rows and commits all selection writes in one transaction. See [record evidence and limits](../database/BE_TSM_05_ASSIGNMENT_VERIFICATION.md). The workroom still uses browser-local records and prototype email/name checks; participant-authorized persisted workroom retrieval is pending BE-TSM-06. No new concurrency, fault-injection or cross-account browser test was performed. No application authorization, credentials, grants or hosted records changed in this investigation.

## FORGE integration restoration — 2026-12-10

`Program.cs` maps the existing FORGE endpoint families again after PR #16 omitted them. Public discovery/references remain anonymous; `/api/tasks/mine` and `/api/auth/me` correctly returned 401 without a bearer token. No authentication, CORS, role, schema, grant, or migration change was made. Authenticated two-account acceptance remains pending.

### BE-TSM-04 / BE-TSM-05 persistent proposal boundary — 2026-12-10

`TaskProposalEndpoints.cs` requires validated bearer identity for each proposal operation, resolves internal accounts through `ProfileStore`, derives solver/publisher identity from that account, validates bounded input, and uses parameterized Npgsql commands. Row locks, transactions, `uq_proposal_open_solver_task`, and assignment unique constraints protect duplicate proposals and conflicting selections. Local anonymous list/submit checks returned HTTP 401 and `/health/db` returned HTTP 200. No secret, role, schema, grant, or migration changed.

The repository notification-type migration for `proposal_withdrawn` and `proposal_rejected` was deliberately not applied. An authorized maintainer must confirm its deployed status before withdrawal/rejection notifications are considered verified; the foreign key must not be bypassed. Authenticated two-account authorization, write, conflict, and notification tests remain pending.

Correction follow-up, 2026-12-10: the proposal notification insert now writes only when the controlled `ref.notification_type` record exists. This preserves the foreign-key model and prevents an unavailable optional notification code from rolling back the authorized, locked proposal transition. It does not create a reference row, weaken authorization, or make notification delivery verified; applying the reviewed reference-data migration remains a separate authorized deployment action.

## BE-NPM-07 public catalogue (2026-12-09)

The public API projects published or sold-out products only from active TROVE stores and active
seller participation. Store/section IDs are both applied in the same parameterized
query; drafts, deactivated and archived rows are excluded. Search and sort inputs
are bounded and allowlisted, and public product detail returns 404 for private IDs.
Hosted privilege inspection found zero SELECT/INSERT/UPDATE/DELETE grants on `app`
tables to `anon`, `authenticated` or `service_role`. The private `product-media`
bucket remains private; the ASP.NET media route checks published visibility before
using a server-only Supabase key. Read-only API tests checked 400 for invalid
filters and 404 for one draft and one deactivated product. The local media proxy
currently returns 503 because `Supabase:SecretKey` is not configured in API user
secrets; its successful image delivery remains unverified. No browser secret or
Storage policy was changed. Two-account authenticated BOLA checks remain pending.

This tracker records implementation evidence against the numbered requirements in [CONFLUMIX_SECURITY.md](../CONFLUMIX_SECURITY.md). The blueprint is the requirement source; a listed control is **not** proof of implementation. Update entries only after inspecting source and executing the stated verification. Do not record credentials, tokens, CNIC values, or private documents here.

Allowed statuses: Not Started; Planned; In Progress; Implemented — Verification Pending; Verified; Provider-Managed — Verification Pending; Provider-Managed — Verified; Blocked; Deferred; Not Applicable. Every Blocked, Deferred, or Not Applicable entry needs a reason.

## BE-NPM-01 — Seller Onboarding and Unified Shop Setup

Initial assessment: 2026-12-05. This is a **planning and blocker assessment**, not an implementation or security sign-off. The hosted database and browser flows were not exercised. Existing migrations are repository files; their presence does not prove application to the hosted project.

Update, 2026-12-05: The project lead approved progressive seller authorization and confirmed the existing migrations were previously deployed. `GET http://localhost:5000/health/db` returned HTTP 200 with `database: true`, confirming only connectivity from the running local API. The workspace has no configured restricted database connection available to this agent for read-only schema, grant, migration-history, or storage verification; those claims remain unverified. Hosted migration and bucket changes still require exact configuration approval.

Further read-only verification, 2026-12-05: using the configured `conflumix_api_login` connection, `app.app_user`, `app.seller_profile`, `app.seller_participation`, `app.store`, `app.shop_section`, `app.verification_request`, and `app.verification_document` were present. `app.seller_onboarding_draft` was absent. The seller and section tables had expected foreign-key/unique/check constraint counts, and the restricted login has seller SELECT/INSERT and section INSERT. It lacks `CREATE` on `app` and migration-history access. A Storage catalog query was denied with SQLSTATE `42501`; private bucket state remains unknown. No hosted writes were made.

CNIC preview correction, 2026-12-05: the owner-scoped draft API now returns separate stable front/back private object paths; authenticated Supabase Storage downloads create temporary browser blob previews. Draft image changes use version-checked API association, and submitted drafts cannot replace or remove evidence. Read-only MCP inspection reconfirmed owner-scoped authenticated INSERT/SELECT policies. No live authenticated upload/download, cross-account retrieval, browser refresh, or replacement test was possible in this agent session. Removed/replaced objects remain in private Storage pending an approved retention and cleanup policy; they are not publicly exposed. API build to an alternate output path and frontend typecheck passed; manual acceptance remains required.

Local API check, 2026-12-05: a separately started Development API on `localhost:5101` returned HTTP 401 for anonymous `GET /api/seller/onboarding`, `/api/seller/trove/store`, and `/api/seller/trove/sections`; `GET /api/stores/00000000-0000-0000-0000-000000000000` returned HTTP 404 through the configured hosted database. The temporary API process was stopped. No authenticated, cross-account, upload, or write-operation test has run.

Development-tool check, 2026-12-05: this Codex session exposes no Supabase MCP tools, despite the reported VS Code MCP configuration. The existing WSL CLI is present at `/home/Zeeshan/.local/bin/supabase` (v3.4.0) and identifies project `ddjwwkhvtcmuwkjjukbk`, but `supabase migration list --linked` failed with HTTP 403, `database_write` permission missing. No migration history, Storage configuration, or privileged write capability was verified through that CLI. No migration was applied. The seller workspace predicate was narrowed to pending-review or accepted identity states; a rejected identity no longer qualifies. The API build passed after this change; authenticated state-transition testing remains pending.

MCP verification, 2026-12-05: this session now exposes the Supabase MCP tools and `get_project_url` confirmed `ddjwwkhvtcmuwkjjukbk`. Hosted history lists exactly migrations `20261128000001`–`20261128000019`; `app.seller_onboarding_draft` is absent. Storage lists zero buckets and zero `storage` policies. Read-only privilege checks found 70 `app` and 8 `ref` tables with RLS disabled, but `anon`, `authenticated`, and `service_role` have neither schema usage nor table SELECT/INSERT/UPDATE on these schemas. `conflumix_api_login` inherits `conflumix_app` and has no schema CREATE. No public view was found; the publicly executable `public` functions inspected are non-security-definer `pg_trgm` extension functions. The Data API exposed-schema setting was not available from this MCP tool set, and no external HTTP access probe was run. Therefore the RLS warning alone does not establish browser-accessible business data; preserve the direct-API architecture and do not enable RLS blindly. Security advisors currently report `pg_trgm` in `public` and disabled leaked-password protection, neither an observed BE-NPM-01 data leak. No hosted writes were made.

Approved hosted deployment, 2026-12-05: after the project lead approved the exact SQL and private bucket policies, Supabase MCP `apply_migration` applied `seller_onboarding_draft` once as version `20261205112533` and `seller_verification_storage` once as version `20261205112610`. Repository migration filenames were aligned to those hosted versions. Read-only post-deployment checks confirmed the draft table exists, the runtime login has SELECT/INSERT/UPDATE and `anon` lacks SELECT, the section-order constraint is deferrable, the `seller-verification` bucket is private with a 5 MiB limit and JPEG/PNG/WebP allowlist, and the authenticated owner INSERT/SELECT policies exist. No actual upload, restricted-role write, or authenticated seller workflow test has yet run. Server-only admin reviewer credentials and retention remain unapproved.

Implementation update, 2026-12-05: the project lead approved and MCP applied `seller_review_and_public_media` as hosted version `20261205115857`. A read-only post-check found the append-only audit table, runtime SELECT/INSERT grant, no anon SELECT, a public `seller-shop-media` bucket, and both owner INSERT/DELETE object policies. The API publishable key was set through local .NET User Secrets (value not recorded). Owner-scoped TROVE/RELAY store retrieval, TROVE sections, public store/section retrieval, verified media association, and staff review endpoints compile. A separately started Development API returned 200 on `/health` and 401 on anonymous onboarding, TROVE store, RELAY store, and reviewer routes. A read-only execution of the seller-access SQL with a synthetic nonexistent UUID succeeded. No authenticated browser upload/submission, staff review, cross-account, or publication test has run. No `platform_admin` or `moderator` assignment exists in the hosted role table; a trusted reviewer and server-only `Supabase:SecretKey` must be provisioned before evidence review. Retention policy remains undecided. The earlier planning rows below are historical and must not be read as current deployment status.

Navigation and persistence correction, 2026-12-06: protected seller routing now derives intent, submission state, and workspace authorization from the authenticated API draft and `/api/auth/me` profile instead of the retired browser-local onboarding record. TROVE profile submission continues to category configuration before Shop Manager, and step/back navigation saves the current API-backed draft before changing panels. Category configuration remains browser-local prototype state and is explicitly not treated as seller authorization or publication permission. No API, database schema, migration, Storage policy, or hosted configuration change was made for this correction. Frontend typecheck and lint passed; production build and live authenticated browser acceptance are recorded separately when executed.

Architecture revision, 2026-12-06: the project lead superseded the earlier
manual-approval publication decision for ordinary TROVE and RELAY sellers.
Backend-validated completion now writes `profile_complete` and activates the
seller workspace automatically. Legacy `pending_review` sellers remain eligible
without record rewriting; `accepted` remains a possible independent verification
state and is not inferred from onboarding. Rejected/suspended accounts remain
restricted. This change requires no schema migration or hosted data update.

| ID | Requirement | Component / relevant file | Status | Verification method and actual result | Limitation / dependency |
| --- | --- | --- | --- | --- | --- |
| 1.3 | Server-Side Validation | `apps/api/SellerOnboardingEndpoints.cs`, `SellerShopEndpoints.cs` | Implemented — Verification Pending | DTO allowlists, length/enum checks and section-name limits compile; authenticated invalid-input tests not run. | Draft endpoint requires unapplied migration. |
| 1.10 | Security Requirements Tracking | This file | Implemented — Verification Pending | Tracker created; no independent review yet. | Update per implemented group. |
| 2.1, 6.1 | SQL Injection Protection / Parameterized Database Queries | `apps/api/SellerOnboardingEndpoints.cs`, `SellerShopEndpoints.cs` | Implemented — Verification Pending | Source inspection found parameterized seller SQL; API build passed. No authenticated query execution was performed. | Dynamic SQL is not used for user values. |
| 2.11, 2.12, 2.18 | Input Allowlisting / Input Length Limits / Mass Assignment Protection | Seller API DTOs | Planned | No request-validation test run. | Explicit fields and bounded values required. |
| 2.13 | File Upload Validation | Seller identity documents and branding | Blocked | No server-side upload validation test run. | Approved storage/upload contract is absent. |
| 7.1 | File Type Validation | Seller uploads | Blocked | No backend type test run. | Upload architecture pending approval. |
| 7.2 | File Signature Verification | Seller uploads | Blocked | No magic-byte test run. | Upload architecture pending approval. |
| 7.3 | File Size Restrictions | Seller uploads | Blocked | No upload limit test run. | Upload architecture pending approval. |
| 7.4 | Secure File Naming | Seller uploads | Blocked | No generated-path test run. | Upload architecture pending approval. |
| 7.5 | Secure File Storage | CNIC documents and public branding | Blocked | No private-bucket or public-media configuration verified. | Approved buckets and policies are absent. |
| 7.6 | Malware and Unsafe File Detection | Seller uploads | Blocked | No scanning capability verified. | Decide supported scanning or explicit unscanned-file handling. |
| 7.7 | File Download Authorization | `seller-verification` bucket, `SellerOnboardingEndpoints.cs`, `seller-api.ts` | Implemented — Verification Pending | Read-only MCP check found private owner-only Storage SELECT policy; API draft retrieval scopes paths to the authenticated owner. No live authenticated or cross-account download test run. | Manual two-account test and document retention decision pending. |
| 7.8 | Directory Traversal Protection | Seller uploads | Blocked | No path-validation test run. | Approved storage path contract is absent. |
| 7.9 | Marketplace File Association | Seller profile and store media | Blocked | No attachment-ownership test run. | Approved upload and record association design is absent. |
| 3.16, 5.1 | JWT Security / API Authentication | `apps/api/Program.cs`, `apps/api/AuthEndpoints.cs` | Implemented — Verification Pending | Source inspection found JWT bearer validation on `/api/auth/me`; no BE-NPM-01 auth regression test run. | Seller endpoints must use the same validated identity. |
| 4.2, 4.3, 4.8, 4.9 | Server-Side Permissions / BOLA / Ownership / Permission Checks | `apps/api/SellerShopEndpoints.cs`, `SellerOnboardingEndpoints.cs` | Implemented — Verification Pending | JWT-protected seller GET routes returned 401 without tokens on a separate local API instance; SQL scopes rows by authenticated `accountId`. Cross-account tests not run. | Requires controlled test sellers and deployed draft migration. |
| 4.10, 4.11 | Privilege Escalation Protection / Default Deny | `apps/api/ProfileStore.cs`, `apps/api/AuthEndpoints.cs` | Implemented — Verification Pending | `/api/auth/me` now requires a TROVE active participation, non-suspended TROVE shop, and submitted identity state together before reporting seller workspace access; API build passed. No live seller-state transition test run. Public publication remains denied pending category/listing authorization implementation. | This is a read-side state correction, not complete seller write-operation enforcement. |
| 5.2, 5.5, 5.11 | API Authorization / Schema Validation / Idempotency | Onboarding and section operations | Planned | No seller API tests run. | Duplicate and concurrent submissions need coverage. |
| 5.4, 11.1, 11.2 | Request Size and Rate Limiting | Seller API and uploads | Planned | No limits or rejection tests run for seller endpoints. | Define limits before accepting documents. |
| 6.3, 6.13 | Database Least Privilege / Transaction Integrity | Seller migrations and API stores | Implemented — Verification Pending | Restricted `conflumix_api_login` can read/write relevant deployed seller tables but cannot CREATE in `app`; seller section creation/deletion uses a store-row transaction lock. No concurrent-write test run. | New draft table and deferrable section order constraint require migrator deployment. |
| 4.6, 6.2, 6.8, 12.7, 16.8, 18.13 | RLS / Database Access Restrictions / Exposure Review | Hosted `app`, `ref`, `public`, and `storage` privileges | Implemented — Verification Pending | MCP read-only catalog inspection: 78 app/ref tables have RLS disabled but no anon/authenticated/service_role schema usage or table privileges; zero app/ref/storage policies; no public views; no public security-definer functions. | Data API exposed-schema config and an unprivileged HTTP probe remain unverified. No RLS changes approved or applied. |
| 8.7, 8.9 | Browser Storage Protection / Frontend Authorization Separation | `apps/web/src/services/seller-setup.ts`, seller UI | Planned | Source inspection found browser-local seller setup and account-scoped localStorage; no replacement or regression test run. | Replace authoritative state only after secured backend is available. |
| 9.3 | Frontend Secret Protection | Seller API integration | Planned | No seller bundle or network secret scan run. | Browser may receive only public config and authorized response data. |
| 14.4, 14.7 | API Activity Logging / Clean Production Logs | Seller API operations | Planned | No seller logging test run. | Never log CNIC, documents, passwords, or tokens. |
| 17.1, 17.4, 17.5 | Data Minimization / Access Restrictions / Privacy-Safe Responses | Seller profile and public storefront DTOs | Planned | No public/private response comparison run. | Public DTO must exclude private identity data. |
| 18.7–18.10, 18.17 | Authentication, Authorization, Validation, API, Regression Testing | `tests/backend/`, `tests/frontend/` | Planned | No BE-NPM-01 functional or security tests run. | Require real schema, isolated test accounts, and safe test environment. |

### Dependencies before BE-NPM-01 can be marked complete

1. Seller and verification tables, constraints, and restricted grants were directly observed. The restricted login cannot read Supabase migration history, so the count/order of applied migrations remains unverified. `supabase/migrations/README.md` may be stale; do not rewrite it from table presence alone.
2. Approved private identity-document and public branding-media storage design, including bucket policies, validation, retention, and authorized download. The existing frontend requires CNIC front/back images; no secure durable upload path was identified.
3. Superseded on 2026-12-06: ordinary TROVE/RELAY activation no longer depends
   on manual approval. Only backend-validated, transactionally persisted
   completion grants seller access; browser completion flags remain non-authoritative.
4. The project lead approved persistent draft architecture, but not an exact migration. The current `seller_participation` requires a `seller_profile`, while `seller_profile` requires `seller_type` and `display_name`; first marketplace selection needs an approved draft table or a verified suitable deployed structure.
5. Only after those dependencies are settled: implement and test seller endpoints, frontend integration, and real storefront/dashboard data. Update each row with exact files and executed results.

Untracked blueprint requirements remain open; omission from this group table means **not assessed for BE-NPM-01**, not Not Applicable or Verified.

## BE-NPM-02 — Category and Attribute Configuration

Implementation assessment: 2026-12-07. The authenticated ASP.NET Core category
surface resolves the seller and TROVE store from the validated JWT/account
relationship; request bodies contain no trusted seller identifier. The API uses
parameterized Npgsql commands, optimistic versions, transactions, bounded
collections, TROVE-only reference checks and owner-scoped configuration rows.
Standard taxonomy records are read-only. Seller custom definitions are isolated
by configuration ownership, and referenced listing fields cannot be removed or
incompatibly changed. The browser now uses this API rather than localStorage for
NPM-04B completion and Shop Manager eligibility.

Hosted deployment, 2026-12-07: project-scoped Supabase MCP applied
`be_npm_02_category_configuration` as version `20261206214459`. Verification
found all five tables and the approved composite ownership foreign keys. A
post-deployment audit found hosted default privileges had added full CRUD for
`conflumix_app`; the in-scope correction
`be_npm_02_narrow_category_privileges` was applied as `20261206214805`.
Re-verification found only SELECT/INSERT/UPDATE on configuration and custom
definition tables, only SELECT/INSERT/DELETE on selection tables, and no grants
for PUBLIC/anon/authenticated. A rollback-only smoke test executed through the
restricted API login verified permitted persistence operations, forbidden
updates/deletes and zero retained test rows. Live browser authentication,
cross-account isolation and concurrency remain manual acceptance items.

| ID | Requirement | Component / relevant file | Status | Verification method and actual result | Limitation / dependency |
| --- | --- | --- | --- | --- | --- |
| 1.3, 2.11, 2.12, 5.5 | Server validation, allowlists and bounds | `SellerCategoryEndpoints.cs` | Implemented — Verification Pending | Five allowed custom types, name/option uniqueness, category IDs and collection bounds are checked; API build passed. | Authenticated invalid-input execution needs the approved schema. |
| 2.1, 6.1 | SQL injection protection | `SellerCategoryEndpoints.cs` | Implemented — Verification Pending | Source inspection found parameterized Npgsql operations only; API build passed. | Live database execution pending. |
| 4.2, 4.3, 4.8, 4.9, 5.2 | Authentication, ownership and BOLA protection | Protected `/api/seller/trove/categories*` routes and BE-NPM-02 composite foreign keys | Implemented — Verification Pending | Seller/store context is derived from authenticated account state. Hosted SQL requires the store/seller/mode tuple and custom-category references to share one configuration. | Two-account HTTP negative tests pending. |
| 4.10, 4.11 | Protected global taxonomy / default deny | `ref.category`, API validation, migration grants | Verified | Seller operations never update `ref` records; non-TROVE and inactive IDs are rejected. Hosted grant audit found no PUBLIC/anon/authenticated grants and only endpoint-required `conflumix_app` operations. | Data API remains outside the private app-schema API boundary. |
| 5.11, 6.13 | Idempotency, concurrency and transaction integrity | Versioned PUT configuration transaction | Implemented — Verification Pending | Optimistic version predicate and one transaction cover selections, definitions and completion; compile passed. | Concurrent authenticated test pending. |
| 8.7, 8.9 | Browser storage protection / authorization separation | `category-configuration.ts`, route guard | Implemented — Verification Pending | NPM-04B configuration and completion no longer read/write localStorage; frontend typecheck passed. | Existing unrelated marketplace prototypes remain browser-local. |
| 17.1, 17.4 | Data minimization and private responses | Category DTOs | Implemented — Verification Pending | Responses contain taxonomy and the current store's configuration only; no identity documents or seller IDs are returned. | Network-response inspection pending. |
# BE-NPM-03 evidence — 2026-12-07

- **2.1, 2.2, 2.8, 2.9:** all product operations require JWT authentication and
  database-backed TROVE seller/store ownership; caller-supplied seller/store IDs are absent.
- **5.1–5.5, 5.10:** title, description, price, quantity, category, section, typed
  attributes and allowed options are validated server-side; Npgsql parameters are used.
- **6.1–6.7, 8.1–8.4:** private product media is limited to JPEG/PNG/WebP and 5 MiB;
  owner UUID paths are enforced by Storage RLS and verified by the API before attachment.
- **7.1–7.4, 7.7:** private `app` tables remain unavailable to PUBLIC/anon/authenticated;
  `conflumix_app` retains operation-required DML only.
- **9.1, 9.2:** multi-record creation/update/media operations use transactions and listing
  updates require the expected version.

Verified by hosted migration `20261207042923`, schema/grant/policy inspection, API build,
frontend type-check and lint. Cross-account and live browser upload tests remain manual.

Product-media correction verification (2026-12-07): newly selected files remain
explicitly local until private Storage upload and API attachment complete; the client
then submits only server-issued media identifiers for owner-scoped ordering. Type-check,
lint and API compilation passed. Authenticated browser publication and public cover
rendering remain manual acceptance checks.

Publication correction (2026-12-07): product hydration no longer sends multiple SQL
statements through one prepared Npgsql command; attributes and owner-scoped media use
separate parameterized reads. New media receives a server-assigned temporary order,
preventing unique-order collisions before the final exact ordering transaction.

Final BE-NPM-03 code verification (2026-12-07): create retries are idempotent through
the caller-generated product UUID; all reads/writes remain scoped to the JWT-derived
seller and active TROVE store; update/publish require optimistic versions; and media
attachment locks the listing before assigning order. Allowed-value validation is
performed in PostgreSQL for both single- and multi-choice attributes. API compilation,
frontend type-check/build and analytics regression tests passed. Authenticated browser
publication and two-account BOLA tests remain explicitly pending manual verification.

Listing section-binding correction (2026-12-07): browser-local non-UUID section IDs
previously caused JSON model binding to fail as HTTP 500 before ownership checks.
The listing picker now selects only sections returned by the authenticated API;
the backend retains its store ownership check. Malformed requests are classified
as client errors without exposing request data. No database privilege or Storage
policy changed. Authenticated publication remains a manual check.

Media-attach follow-up (2026-12-07): the client now uses the owner-scoped API's
returned media UUID directly. On an ambiguous attach failure it first checks the
owner-scoped listing before removing the Storage object, avoiding cleanup of an
object that may already be referenced. No privilege or policy change was made;
authenticated browser publication is still pending.

Corrective integration (2026-12-07): a known store-SKU uniqueness conflict is
classified as HTTP 409; unrelated database errors retain normal handling. Owner
listing reads require JWT and active seller/store context. Public reads include
published products only; image delivery verifies publication and active seller
participation before using a server-only Storage credential. No browser table grant
or Storage policy changed. The credential is not provisioned locally and DB health
failed with SocketException 10013 inside the workspace sandbox; a separate API
instance outside it returned `database:true`. Live BOLA and media tests are pending.

Quality-page correction (2026-12-07): signed private Storage thumbnails now bypass
Next image optimization so the browser can render owner-authorized previews without
adding a broad remote-image host rule. API ownership and publication checks remain
unchanged. The inspected product remains a draft; live authenticated publication
and public-image delivery are pending verification.
## BE-NPM-05 import-quality gateway (2026-12-08)

The authenticated, seller-rate-limited `/api/seller/trove/import-quality` gateway accepts at most 500 supplied rows and forwards only dataset contents/status labels to the internal analytics service. It does not import records, authorize product writes or alter table grants. The browser obtains its existing Supabase access token for this call. Hosted data persistence and authenticated runtime checks remain pending; the browser-local import/export path is not a security boundary.

## BE-NPM-06 promotion security (2026-12-09)

Hosted migrations `20261208203250` and `20261208203339` added store-scoped promotion constraints, an append-only event table and corrected its inherited default grant. MCP postflight confirmed `conflumix_app` has SELECT/INSERT but no UPDATE/DELETE on `app.promotion_event`; it has no DELETE on `app.promotion`; `anon` and `authenticated` have no SELECT on promotion, scope or event tables. Seller endpoints re-resolve identity/store and validate preview/confirmation, conflict and version. Public reads use a derived price; no private media or browser database grants changed. Live anonymous rejection (401), seller activation/conflict/stale-version checks passed. Two-account authorization remains unverified because a second authorized account was unavailable.

The concurrent same-product confirmation test produced one creation and one HTTP 409; the winner was deactivated. This supports the store lock and recheck behavior but does not replace a wider concurrency or second-account security test.

## BE-NPM-05 transfer security follow-up (2026-12-08)

New transfer endpoints independently resolve the authorized TROVE seller and
store. Import validates type/range/category/SKU on the server, records an
idempotent operation ID, and keeps drafts private. Optional numeric imputation
requires an explicit checkbox and the API recomputes and audits the median.
Export is owner-scoped and
escapes spreadsheet formulas in CSV. Bulk rollback compares captured versions
and after-values before restoring, then writes a child audit operation. The
nullable-draft migration `20261208182054` passed hosted constraint/grant
preflight and postflight through Supabase MCP. Anonymous and authenticated
database roles still have no table privileges; `conflumix_app` retains its
existing SELECT/INSERT/UPDATE access. The project lead subsequently authorized
retaining up to three tagged demonstration drafts. Authenticated import created
exactly three, and replay created none; Supabase MCP verified two import audit
operations and the owner-scoped draft rows. A two-product relative-price operation
and rollback each retained two audit items, with original prices restored.
The local Development API and database health endpoints returned HTTP 200;
anonymous bulk-history and export requests returned HTTP 401. Two-account BOLA
remains pending until a second authorized test account is available.

## BE-NPM-08 refinement security (2026-12-10)
- [x] Hosted private shipping, shipment, notification and address tables deny direct `authenticated` SELECT; API role access was verified.
- [x] Address/notification/saved-product reads are recipient-scoped; shipment reads are buyer or owning-store scoped; seller mutation uses ownership, state and version guards.
- [x] Checkout revalidates delivery, policy version, amount and inventory server-side. Notification links are constrained to relative paths and deduplicated per recipient/event.
- [ ] Two-account BOLA, last-unit concurrency and authenticated visual browser checks need bounded live evidence. Signed synthetic webhook evidence does not establish genuine Safepay delivery.
See [BE-NPM-08 refinement](../database/BE_NPM_08_REFINEMENT.md).

### 2026-12-10 bounded COD postflight
- [x] Separate buyer and seller identities verified own-listing purchase rejection and buyer-only tracking scope; old seller order-status route rejected shipment-backed bypass.
- [x] Same-key replay, repeated cancellation and repeated COD settlement had no duplicate effect; temporary records were guarded and removed.
- [ ] Two independent buyers racing for the last unit, full cross-seller BOLA and browser visual checks still need evidence.

### 2026-12-10 last-unit and BOLA evidence
- [x] Two independent temporary buyers competed for one final unit; only one checkout succeeded (201/409).
- [x] Losing buyer tracking read returned 404; winning buyer could not mutate the seller shipment (403/404).
- [x] Guarded cleanup deleted both temporary identities and exact test records, with stock restored.
- [ ] Broader multi-seller BOLA, authenticated browser visual review and genuine provider webhook delivery remain unverified.
2026-12-11 TROVE operations: seller and buyer routes enforce authenticated ownership via the API; seller routes resolve active TROVE participation/store. Conditional SQL guards and row locks protect pre-dispatch cancellation, once-only stock restoration, return receipt and offline refund recording. Archive is seller-scoped and blocked by open returns/refunds; buyer records remain visible. Private new tables revoke browser-role access. Anonymous route probes returned 401; authenticated write-path regression is outstanding because the test harness could not reach Supabase Auth from this sandbox. See [operational verification](../database/TROVE_OPERATIONAL_REFINEMENT.md).

### BE-RUS-02 (2026-12-11)

- [x] API requires bearer authentication, active RELAY seller participation/store/configuration and listing ownership; anonymous seller GET returned 401.
- [x] Private hosted table grants, media uniqueness/indexes and active-only public SQL were inspected. Public missing ID returned 404.
- [x] Parameterized SQL, server validation, transaction/row lock/version controls and private media verification are implemented in source.
- [ ] Authenticated owner, cross-seller, media and publish acceptance pending an approved test seller login.
- [ ] Public browse/search integration belongs to BE-RUS-03; current active detail endpoint is the public read surface.

See [BE-RUS-02 verification](../database/BE_RUS_02_VERIFICATION.md).

### BE-RUS-05 (2026-12-12)

- [x] Hosted owner constraint requires exactly one personal user or professional seller profile; prior professional listings remain intact.
- [x] New event-table privileges exclude browser roles. Existing private table and private Storage boundaries remain intact.
- [x] Personal and professional management routes use separate authorization predicates; a second approved account could not read another owner's listing.
- [x] Offer submission rejected the owner; participant reads, turn checks, stale version conflict and exclusive 24-hour reservation passed bounded live tests.
- [x] Expiry worker reopened the item, expired reservation/thread and recorded one event; test records, notifications and Storage objects were removed.
- [ ] Multi-buyer race, high load, persisted public-profile linking and later payment/transaction authorization remain separate acceptance work.

See [BE-RUS-05 verification](../database/BE_RUS_05_VERIFICATION.md).

### BE-RUS-06/07 (2026-12-13)

- [x] Hosted private grants were checked after both migrations: restricted API runtime access, no `anon`/`authenticated` direct access to new tables.
- [x] Two-account authenticated tests covered cart ownership, cross-participant order access, professional checkout, accepted-price preservation, one renewal, stale conflict, cancellation/restock, local handover and completed-buyer review uniqueness.
- [x] Server-derived shipping quote, order amount and stock state remained distinct from payment state; delivered COD order remained `not_collected`.
- [x] Return acceptance, receipt and completion were tested without collecting or refunding money. Synthetic rows, media, notifications and policy were removed.
- [ ] Genuine Safepay charge/webhook/refund, independent carrier tracking, high-contention purchase race and actual cash reconciliation remain unverified.

See [BE-RUS-06](../database/BE_RUS_06_VERIFICATION.md) and [BE-RUS-07](../database/BE_RUS_07_VERIFICATION.md).
## 2026-12-14 RELAY direct checkout follow-up

Opening checkout is read only. The server validates the buyer and listing/payment/shipping/stock/price within a serializable transaction before creating an order; an internal reservation is completed before commit. No new browser grants or credential exposure. API build and unauthenticated 401 checks passed. An authenticated eligible quote left reservation count unchanged; a wrong-total order returned 409 without a hold. See `../database/BE_RUS_07_VERIFICATION.md`.
2026-12-14 BE-RUS-08: [x] Public benchmark validates a bounded query vocabulary, uses parameterized SQL and the shared rate limiter, sends only scoped observations to internal FastAPI, and returns completed-sale aggregates only above a floor of 10. [x] No buyer, order, payment, shipping or private offer identifiers are returned. [x] Existing demo sample titles are excluded from evidence. [ ] A durable synthetic-data provenance marker and populated-cohort privacy review remain open. No database role or Storage policy changed. [Evidence](../database/BE_RUS_08_VERIFICATION.md).
# BE-RUS-09 seller analytics (2026-12-14)

- [x] Seller identity resolved by authenticated API from active RELAY profile/store; no client seller ID. Parameterized bounded reads and no raw buyer identity in analytics response. Separate approved account observed only its own empty analytics. [Verification](../database/BE_RUS_09_VERIFICATION.md).
- [x] Category, condition, status and product filters are applied only to the seller-owned listing set; an authenticated LaptopZ filter check returned five category listings and exactly one requested owned product. Eligible cover thumbnails use the existing public RELAY media proxy; draft and deactivated Storage paths are omitted. No browser role or database grant was added. [Verification](../database/BE_RUS_09_VERIFICATION.md).
- [ ] Hosted permission and large-cohort query-plan review remain open.

2026-12-15 BE-RUS-09: Private event-table migration authored with no browser grants, authenticated rate-limited view producer, transactional cart producer, eligible quote producer, daily deduplication and seller-only aggregate output. Hosted privileges, persistence and cross-account rejection remain unverified pending Supabase MCP. See [verification](../database/BE_RUS_09_VERIFICATION.md).

2026-12-16: Hosted grants, persistence, deduplication and cross-seller isolation passed. Test rows were removed. Existing Supabase security warnings are documented in the verification report; no unrelated security settings changed. See [verification](../database/BE_RUS_09_VERIFICATION.md).
### BE-RUS-10 community privacy and isolation (2026-12-16)

- [x] JWT-resolved personal owner writes and separate professional seller authorization; two-account cross-owner read/sold checks.
- [x] Private listing-specific contact table with explicit consent; public API discloses selected methods only while active. Hosted browser-role SELECT denial inspected.
- [x] Private owner-scoped media path and signature/MIME/size verification; personal MP4 cap and photographic cover; draft media kept private.
- [x] Existing unique saved-item relation and private report table; idempotent save, account isolation and duplicate open-report rejection tested.
- [x] Community ID rejection at professional cart, reservation and structured offer creation; no payment/refund test initiated.
- [ ] Playable MP4 and populated community detail need manual browser acceptance with a genuine fixture. Full moderation-case handling follows shared governance.

[BE-RUS-10 verification](../database/BE_RUS_10_VERIFICATION.md).

### FORGE shared Sandbox payment — 2026-12-17

- [x] Hosted private assignment scope, immutable amount/parties, exact attempt FK and unresolved-attempt uniqueness; no browser grants or Storage change.
- [x] Authenticated participant isolation, publisher-only initiation, body/query tampering rejection, unavailable/cancelled eligibility rejection; signed synthetic replay and simulated reporter mismatch/stale/idempotence checks.
- [x] Eight concurrent simulated-provider checkouts created one tracker; pending resume, terminal retry and confirmed repeat prevention passed.
- [ ] Genuine FORGE test-card submission and provider-originated callback remain manual acceptance; no new payment was initiated.

[Evidence](../database/FORGE_SHARED_PAYMENT_VERIFICATION.md).



## BE-DON-02 (2026-12-18)

- [x] Applied private need/history/document RLS and private bucket, no browser table grants/Storage policies.
- [x] Active owner/membership/profile eligibility and current public predicate; authenticity remains separate.
- [x] Parameterized queries, immutable client owner/receipt fields, idempotent request identity, version/history/transition checks.
- [x] MIME/signature/size/count/private download controls and safe public whitelist.
- [x] Actual two-account HTTP and restricted-login rollback tests; exact cleanup/postflight recorded in report.
- [ ] Independent malware scanning and automated retention remain unavailable.

[Evidence](../database/BE_DON_02_VERIFICATION.md).


### 2026-12-18 HAVEN BE-DON-06

Implemented private participant-scoped sale opportunities, server-context mutation policies, narrow runtime grants, independent requirement validation, allocation edit guard and no client-written match scores/receipts. Persistent idempotency prevents notice replay; stale opportunities deactivate. No browser/direct analytics table grants. New code does not modify payment infrastructure or source marketplace authoring. Native matching preserves manual review notes. Restricted-runtime rollback and participant HTTP evidence, exact applied migration versions and unchanged pre-existing advisor findings: [verification](../database/BE_DON_06_VERIFICATION.md).


2026-12-18 HAVEN Studio presentation/navigation: current backend eligibility controls organization entry; session-scoped snapshots, aborts and account-keyed content clear stale account UI. Existing authorization, verification policy, private documents, analytical definitions and payments remain; no DB or backend analytical change. Pending workflows have no sidebar links or invented statistics. [Verification and limitations](../testing/HAVEN_STUDIO_UI_20261218.md).


## 2026-12-18 HAVEN BE-DON-03/04/05
Resource owner/public RLS, narrow runtime updates/no DELETE, immutable source identity, server typed validation and publication rules, versioned writes, held-stock guards, private owner-authorized image uploads and current-eligibility public proxy, idempotent request UUIDs, atomic import/bulk, bounded owner export/history and safe public DTOs implemented. Real two-account media/ownership/private draft/withdrawal checks, concurrent stale-write and duplicate tests, restricted-login rollback assertions and ordinary-account publication executed; see [verification](../database/BE_DON_03_04_05_VERIFICATION.md) for final browser/build/cleanup evidence. Shared Saved Items extension is deferred to Faria; no local favorites or new browser business-table grants. No payment operation was initiated.


### 2026-12-19 — HAVEN merge verification
Preserved authentication, ownership, active membership/suspension, private media, transaction-local contexts, versions, immutable history and current-public-eligibility guards from the approved HAVEN implementation. No grants, RLS/Storage policy or payment changes. Live shared checks are reads; controlled browser writes are intercepted, and the final matching SQL evaluation was rolled back. [Exact scope/results](../testing/HAVEN_MERGE_RESOLUTION_20261218.md).

## 2026-12-19 HAVEN Task 2 — pending acceptance
Physical APIs require active immutable identity, current ownership/need eligibility, explicit authoritative consent digest, actor-scoped request keys and versioned reviewer authorization. Draft SQL preserves legacy claims read-only, narrows mutation grants, adds participant RLS and exact inventory conservation. Owner-role rollback checks passed; MCP SET ROLE conflumix_app was denied, so runtime RLS/concurrency verification is outstanding. Schema remains unapplied; payment/sponsorship controls remain incomplete. No broader role membership or browser grants. [Evidence](../database/BE_DON_07_08_VERIFICATION.md).
## Shared account experience (2026-12-18)

Implemented source controls: immutable active-account owner predicates, strict profile fields, separate opt-in public responses, no private public-contact projection, profile/settings/address concurrency checks, bounded raster uploads/private object delivery and stale-account-response guards. Executed: anonymous private/read/update/upload denial; read-only hosted SQL plans, exact financial SELECT fixtures and browser-role profile/payment denial. **Not executed:** authenticated two-account writes, real profile/media/address persistence or Storage isolation. Address archive migration explicitly left unapplied by the lead. [Detailed contract and acceptance gaps](../database/SHARED_ACCOUNT_VERIFICATION.md).


## 2026-12-19 — HAVEN Task 2 implementation checkpoint
## Navigation-only workspace eligibility (2026-12-19)

HAVEN Task 2: hosted private claim/financial/sponsorship contracts applied and restricted-role/outsider/concurrent review checks passed. Fake transport exercised exact amount and immutable confirmation, shared commercial privacy and single cancellation release. Existing three Supabase advisories remain; installed Next16.4.2 startup security advisory requires separate dependency remediation. See verification for diagnostic session exposure handling and final acceptance limits.
Management shortcuts reuse existing seller eligibility plus per-mode participation/store reads, completed FORGE role policy and HAVEN server eligibility. Session/generation guards reject stale snapshots; failure/loading are distinct from no roles, with retry. Controlled browser account-switch/logout/race tests passed; genuine authenticated acceptance remains unavailable without approved test accounts. Backend authorization, grants, onboarding rules and migrations are unchanged. [Verification and limitations](../testing/ACCOUNT_NAVIGATION_20261219.md).

[Detailed verification](../../docs/database/BE_DON_07_08_VERIFICATION.md).

## 2026-12-19 — HAVEN Task 2 implementation checkpoint
## Navigation-only workspace eligibility (2026-12-19)

HAVEN Task 2: hosted private claim/financial/sponsorship contracts applied and restricted-role/outsider/concurrent review checks passed. Fake transport exercised exact amount and immutable confirmation, shared commercial privacy and single cancellation release. Existing three Supabase advisories remain; installed Next16.4.2 startup security advisory requires separate dependency remediation. See verification for diagnostic session exposure handling and final acceptance limits.
Management shortcuts reuse existing seller eligibility plus per-mode participation/store reads, completed FORGE role policy and HAVEN server eligibility. Session/generation guards reject stale snapshots; failure/loading are distinct from no roles, with retry. Controlled browser account-switch/logout/race tests passed; genuine authenticated acceptance remains unavailable without approved test accounts. Backend authorization, grants, onboarding rules and migrations are unchanged. [Verification and limitations](../testing/ACCOUNT_NAVIGATION_20261219.md).

[Detailed verification](../../docs/database/BE_DON_07_08_VERIFICATION.md).
## Shared account layout correction (2026-12-19)

Presentation-only account correction preserves server authorization and privacy boundaries. Layout fixtures mock identity/API reads and perform no real mutations. No privileged data, credentials, grants or migration changes. Populated authenticated acceptance remains unavailable without approved demo configuration. See [verification and limitations](../testing/SHARED_ACCOUNT_LAYOUT_20261219.md).

## Account analytics recovery (2026-12-19)

Account timeout aborts pending HTTP and preserves navigation/stale-response guards. Python remains loopback-only, account route remains anonymous-denied; no grants, credentials, records or migrations changed. Signed-in private extraction acceptance is still unavailable. [Evidence and limitations](../testing/ACCOUNT_ANALYTICS_RECOVERY_20261219.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## Exchange Activity presentation (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](../database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
Exchange page styles/copy do not grant access or change ownership. Browser-local provenance is explicit; controlled fixtures are not signed-in or HAVEN ownership acceptance. No credentials, grants, records or migrations changed. [Evidence and limitations](../testing/EXCHANGE_ACTIVITY_LAYOUT_20261219.md).


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## HAVEN matching presentation (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](../database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).

## HAVEN matching presentation (2026-12-19)

## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## Exchange Activity presentation (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](../database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
Exchange page styles/copy do not grant access or change ownership. Browser-local provenance is explicit; controlled fixtures are not signed-in or HAVEN ownership acceptance. No credentials, grants, records or migrations changed. [Evidence and limitations](../testing/EXCHANGE_ACTIVITY_LAYOUT_20261219.md).

## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## HAVEN matching presentation (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](../database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).
Matching UI correction preserves server authorization/eligibility and the distinction between interest, reservation and donation completion. Browser fixtures mock services/decisions and prove no authenticated or persisted writes. No grants, secrets or migrations changed. [Evidence and limitations](../testing/HAVEN_MATCHING_LAYOUT_20261219.md).


## HAVEN-wide layout stabilization (2026-12-19)

HAVEN presentation is isolated under .haven-layout and does not grant roles, expose documents or bypass authorization. Filter focus containment/restoration and scrollable chart regions improve keyboard access. The 22-variant audit uses controlled private responses and blocks operational writes; genuine authenticated isolation remains unverified. [Route coverage and evidence](../testing/HAVEN_LAYOUT_AUDIT_20261219.md).


## Shared-account follow-up and HAVEN deferral (2026-12-19)

SharedAvatar now rejects mismatched profile/session identity, hides previous-account photo state immediately and revokes stale object URLs. Eleven controlled interaction groups and41 read-only backend checks passed. These do not replace genuine authenticated two-account server acceptance. No HAVEN-owned implementation or database policy changed; sidebar proposal deferred to Zeeshan. [Final handover](../testing/SHARED_ACCOUNT_HANDOVER_20261219.md).


## Shared review relationship correction (2026-12-19)

70 cumulative backend checks now include all four FORGE review directions, private authorized counterpart names, unpublished recipient denial, invalid/unrelated exclusion and retained TROVE/RELAY buyer-name privacy. Read-only virtual fixtures; genuine authenticated account acceptance still unavailable. [Evidence and limitations](../testing/SHARED_REVIEW_SEMANTICS_20261219.md).


## Approved HAVEN / shared-account integration (2026-12-19)

Integration passes70 hosted read-only/virtual privacy checks,22 anonymous API checks and three restored HAVEN registration401 checks. No records or policies changed. Controlled private layout tests and live guest checks do not replace signed-in cross-account acceptance. [Current evidence and manual checklist](../testing/SHARED_HAVEN_INTEGRATION_20261219.md).


## Logo/card image recovery (2026-12-19)

Added regression evidence for the existing HAVEN resource-media bucket and rejected unknown buckets/traversal.75 cumulative read-only backend checks pass; actual guest image reads pass. Authenticated automated acceptance remains unverified. [Evidence](../testing/IMAGE_RECOVERY_20261219.md).


## HAVEN analytics/layout recovery (2026-12-19)

19 controlled request groups cover stalled session/network/body, cancellation,503 versus zero, successful recovery and unchanged mutation timing. These do not replace signed-in cross-account acceptance. Existing Studio navigation/state are preserved. [Evidence and manual acceptance](../testing/HAVEN_ANALYTICS_LAYOUT_RECOVERY_20261219.md).


## Complete integration verification (2026-12-19)

Restricted runtime/browser private-table denial verified; read-only test transactions only. Authenticated write/isolation acceptance remains unverified. Existing Git index/stash preserved. See [complete regression report](../testing/COMPLETE_INTEGRATION_REGRESSION_20261219.md).


## BE-SHR-04/05 checkpoint (2026-12-19, incomplete)

Persisted unified discovery/acquisition integration is in source; not final acceptance. Hosted lifecycle preflight stopped on42501 migration-history permission denial; Supabase MCP unavailable. Approved SQL remains unapplied, transition write flag disabled. No privilege or record changes. Backend compile and frontend type/lint pass; cumulative/browser/security/concurrency acceptance remains outstanding. [Exact changes, risks and continuation](../testing/SHARED_PLATFORM_IMPLEMENTATION_CHECKPOINT_20261219.md).

## Shared migration preflight (2026-12-20)

MCP connectivity restored to the approved project. Address archive migration20261219195149 applied and schema/grant postflight verified; do not replay the pending proposal. Lifecycle migration remains unapplied because post-link quantity, concurrent returns/refunds and linked-cancellation integrity are not established. Transition flag stays disabled; no role/Storage broadening. [Actual results and remaining acceptance](../testing/SHARED_MIGRATION_PREFLIGHT_20261220.md).

## Hosted lifecycle application checkpoint (2026-12-20)

Supabase MCP restored to the approved project. Unchanged revised lifecycle SQL applied as20261220090634; canonical migration retained byte-for-byte. Address archive20261219195149 preserved/reverified. Catalog grants/RLS/constraints/triggers postflight passes; no runtime or Storage permission broadening. Runtime matrix blocked by MCP SET ROLE42501 and sandbox NU1301; outside-sandbox test execution was rejected, without workaround. Prepared rollback/fence tests are UNEXECUTED, authenticated acceptance unverified; lifecycle flag remains disabled and commit verdict NOT READY. Public discovery/auth-boundary acceptance passes23 read-only HTTP checks. Existing analytical calculations and marketplace designs unchanged. Current evidence: docs/testing/LIFECYCLE_HOSTED_ACCEPTANCE_20261220.md; manual gates: docs/testing/SHARED_AUTHENTICATED_ACCEPTANCE_CHECKLIST_20261220.md. Supersedes earlier missing-MCP/unapplied lifecycle status only.

## Shared account authenticated-defect corrections (2026-12-20)

Both approved migrations remain applied; no replay or new migration. Restricted-role lifecycle tests now pass47 assertions including8 competing-writer schedules, with verified fixture cleanup. Manual account failures exposed unauthorized direct handover-event SELECT in the shared read UNION; use the existing participant-scoped HAVEN reader, without changing grants or HAVEN functions. Actual acquisition errors were EMAXCONNSESSION at connection opening. API Database:MaxPoolSize now defaults8 (respects lower existing limits) against observed hosted15-session budget; specific capacity failures return503/Retry-After5, never zero data. Coordinate budgets across developer processes; no hosted quota increase. Read-model queries pass18 cases and Python returns real ready data. Scoped account CSS fixes marker-column text wrapping, controls, modal address confirmation and shared pagination;50 controlled screenshots now assert body/title width and card height. Not authenticated browser acceptance: photo/address persistence and lifecycle HTTP acceptance remain manual gates. Writes disabled; commit NOT READY. Full results/files/evidence: docs/testing/SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md. Original root concurrently -k links child lifetimes; do not restart one child without accounting for sibling cleanup, and do not duplicate current standalone listeners.

## HAVEN matching connection/chart recovery — 20 December 2026

Latest evidence: docs/testing/HAVEN_MATCHING_RECOVERY_20261220.md. Session-pool exhaustion and the Npgsql transaction-pool client-reset-batch incompatibility were reproduced separately. Current API uses the same restricted credentials through transaction pooling, cap4, prepared statements/multiplexing off and NoResetOnClose=true only in transaction mode. Actor settings remain transaction-local;8 pooled identity resets and31 rollback plus2 locking checks pass. No TLS/RLS/grant change or migration. Matching releases its DB lease before Python and uses existing matching-specific charts/scoped CSS with Retry. The lead manually confirms Matched Listings charts load. Remaining account/lifecycle authenticated acceptance stays pending; writes disabled.
## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](../testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## 2026-12-19 — FORGE–HAVEN Task 3

Task 3: server-side FORGE role/workspace/source checks, immutable authoritative financial snapshots, separate payments, recipient projection whitelist and existing notification/payment idempotency. Authenticated tampering checks and controlled browser states supplement rollback/privileged fixture audits; genuine provider acceptance remains manual. No schema migration or RLS/grant widening. [Implementation, verification and manual acceptance](../database/FORGE_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](../../docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](../../docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).

## 2026-12-20 — HAVEN final acceptance

Verified participant-only receipt, four-way idempotent replay, source/need stock consistency, unavailable-role403, owner/workspace/max-quantity protection and restored Studio gate after exact temporary organization cleanup. No auth identity/grant/RLS/Storage/payment engine change. All six protected need rows and community listing fingerprints unchanged. Dependency audit11 findings and deployment pool/proxy/callback review remain open; no framework upgrade was performed. [Evidence and exact boundaries](../testing/HAVEN_AUTONOMOUS_FINAL_ACCEPTANCE.md).

### 2026-12-20 — requested HAVEN acceptance continuation

Continuation: restored completed-profile gating on Organization Contributions after actual ordinary-account reproduction. No backend privilege/grant/RLS/auth-policy change; contributor workspaces stay independent. No genuine seller consent, address or payment was changed.


### 2026-12-20 — Organization Studio analytical and interface correction

Existing OrganizationGate now protects Claims mounting; original-owner hosted eligibility is true, authenticity remains unverified. Original-owner sign-in was unavailable; no impersonation/reset. Existing framework advisory remains. [Evidence and screenshots](../testing/ORG_STUDIO_ANALYTICS_UI_CORRECTION_20261220.md).

## Shared/HAVEN content reconciliation - 2026-12-20

Both branch histories are preserved above. Later applied-migration evidence supersedes historical pending notes. Lifecycle mutations remain disabled; authenticated mutation acceptance is still pending. Current reconciliation and exact verification: [merge verification](../testing/SHARED_HAVEN_MERGE_RESOLUTION_20261220.md).


## Prompt01 shared intelligence — 24 December 2026

- [x] Retry-stable IDs, payload/event/time/source bounds, server-derived scope, invalid-bearer no downgrade, fixed-window throttling, fail-unavailable behavior;39isolated policy/HTTP assertions.
- [x] Existing API→Python authenticated client/middleware reused; no new privileged browser env or private media exposure.
- [x] Aggregate-only owner response source; first-party pseudonyms, no analytics IP/fingerprint/coordinates, account-change queue drop; exact-human/bot/self-anonymous limitations documented.
- [x] Hosted history/constraints/default privileges/Storage preflight; approved migration20261224172243; real restricted-runtime, foreign-account owner-summary isolation, anonymous denial, JWT identity, owner exclusion and concurrent dedup/retry checks passed. Only API SELECT/INSERT on new private objects. Local collectionflagtrue after verification; source defaultsfalse.
- [x] Genuine UI login and six-surface browser acceptance with two existing accounts and anonymous context. No new account or artificial stored activity.
- [ ] Approved raw-retention maintenance implementation and genuine OS-background-tab acceptance; existing headless visibility simulation is not that acceptance.
- [x] Genuine HAVEN organization-owner acceptance:9checks passed after manual sign-in as the existing owner against its actual owned need9960d274-c954-4a43-bb66-84a13ae7378b. Owner200/private aggregates, genuine owner events excluded, refresh invariant, anonymous401/foreign404. No saved owner credentials or membership/ownership/privileged-identity workaround. Local API enable/key settings persisted in server-only development UserSecrets; safe source defaults retained.

[Exact proposal, source, checks and gaps](../testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md).

## TROVE commercial intelligence — 25 December 2026

Existing JWT/active TROVE shop resolver, explicit store/product predicates, private/no-store responses, strict query validation, read-only bounded SQL and existing server-to-server key apply. No raw visitor/customer/address output, no browser/Python database access, no permissions or Storage change. Hosted audit finds one active TROVE shop: two-active-seller live coverage is unavailable, distinct from configured visitor rejection and unknown-product checks. [Actual evidence and coverage](../testing/TROVE_COMMERCIAL_INTELLIGENCE_VERIFICATION.md).

Prompt02 final:actual approved visitor403for the real seller product, anonymous401, unknownproduct404, invalidfilters400, private/no-store/no raw identities and Python anonymous401 verified. Canonical alias attribution stays same entity/visitor/source/window; later clicks cannot inflate associated CTR,10restricted rollback checks and genuine linked-click read-back pass. Nullable UUID binding fixed before final accepted ingestion. Eight restart comparisons and five health/config probes pass; only SELECT/INSERT on existing event store remains. Second active TROVE seller unavailable; no unexecuted test claimed.


## FORGE Skill & Opportunity Intelligence — Prompt04 (25 December 2026)

FORGE Prompt04 source enforces server ownership/participant scope, public/private population separation, strict role/filter bounds, response whitelist, no-store and authenticated API→Python. READ ONLY snapshot resources release before HTTP waits; legacy FORGE analytical waits corrected without increasing pool4. No proposal content/foreign earnings/contact/visitor identity output, migration, permission expansion or credential change. Existing authorized publisher/solver roles inspected; exact live authorization/concurrency results and unverified cases remain in [verification](../testing/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE_VERIFICATION.md).


### Prompt04 final executed acceptance —25December2026

Final Prompt04 targeted gates passed:104Python tests(54new/50focused existing),28C#policy assertions,86authenticated responsive,30isolated UI,6direct-link/history,16genuine engagement,20shared browser,48before/74after HTTP including26persisted-field comparisons,25shared GET regressions,2private-key and5post-restart browser/plot assertions. Final build123pages/typecheck/lint passed(5existing warnings); API0warnings/errors. New FORGE source-reader gate2 returns explicit503under overlap; pool4 and grants unchanged. Restored MCP confirms shared20261224172243; no migration/Git write/payment/business mutation. Task saves/attribution/workforce and sparse cohorts remain unavailable; Windows build/browser memory overlap recovered by guarded task-owned web restart. Services3000/5000/8000 left healthy. Lead28case consolidated RELAY/FORGE acceptance pending; Prompt05 not begun.


## Semantic FORGE/main merge reconciliation — 25 December 2026

Reviewed and resolved 25 files / 30 hunks while preserving Prompt01–04, shared contracts, private ownership boundaries, two-reader FORGE backpressure, connection release and existing HAVEN. No migration, grant, credential, payment, deployment or Git write operation. Earlier reports and the 28-case RELAY/FORGE manual checklist remain preserved; lead sign-off remains pending. [Complete semantic inventory, fresh verification, limitations and merge handover](../testing/FORGE_MAIN_MERGE_RESOLUTION_20261225.md). Runtime overlap acceptance remains limited by observed four-connection pool exhaustion; the linked handover distinguishes passed, partial, failed and unavailable checks.


## HAVEN intelligence Prompt05 — 26 December 2026

HAVEN intelligence adds JWT-derived organization/resource scope, read-only bounded repeatable-read snapshots, strict query validation, private/no-store aggregate output and existing private Python key protection. Fresh configured-account GET-only ownership/filter/privacy/concurrency results are in the verification report; the organization actor-context SQL audit is explicitly not authenticated owner acceptance. No grants/credentials/account/membership/Storage/lifecycle changes. No migration or replay. Pool4/FORGE cap2 preserved; new HAVEN source cap2 returns Retry-After2. Existing need-progress/impact leases close before Python. [Contract](../database/HAVEN_INTELLIGENCE_READ_CONTRACT.md), [executed coverage/limits](../testing/HAVEN_RESOURCE_AND_SOCIAL_IMPACT_INTELLIGENCE_VERIFICATION.md).


Prompt05 final gate: numerical/build/private-key/GET policy checks passed; fresh hosted rollback and complete genuine browser acceptance remain unavailable/partial because of connection timeouts and pool4 pressure. Manual owner sign-in remains required. No privileges or pool limits broadened; see [executed evidence](../testing/HAVEN_RESOURCE_AND_SOCIAL_IMPACT_INTELLIGENCE_VERIFICATION.md).


## Non-functional security checkpoint — 29 December 2026

Added bounded API/Python request protection, safe telemetry, private caching, public-key guard, prospective password validation (minimum eight), current-session logout and qualified browser headers. Full evidence/status by control is in SECURITY_CONTROL_COMPLIANCE_MATRIX.csv and FINAL_SECURITY_VERIFICATION.md. No hosted configuration, schema, grant, account password or payment change; strict script CSP remains report-only. Full production compliance is not claimed.


## Non-functional continuation checkpoint — 29 December 2026

Current verified continuation supersedes the initial non-functional handover: enforced production script nonce CSP; optional provider TOTP and recent-AMR account-security actions; actual JWT-policy fixtures; bounded account/reference read coalescing and owner-only media-signing batches; account/input-scoped Python result caching; safe telemetry and actual Npgsql pool observations; fail-closed local clamd adapter with simulated protocol coverage. Media and selected analytical handlers release read-only DB leases before external I/O; upload/mutation transaction boundaries remain unchanged.

The [final handover](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md), [96-point ledger](../testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md), [247-control matrix](../security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv), [performance measurements](../performance/FINAL_PERFORMANCE_BENCHMARKS.md) and [read-only database audit](../database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md) distinguish evidence from incomplete coverage. The explicit password minimum is8characters; existing login unchanged. No Git writes, migrations, provider settings, new payments, genuine record deletion or BFF activation. Production approval is not granted.


## Verified non-functional continuation - 30 December 2026

Current Ledger A23complete/71partial/2blocked; independent Word Ledger B5verified/2unverified/174partial/35blocked/31N/A. Full original requirement bodies verified96/247/18. Actual source includes initialized-account atomic projection, same-owner category status/batched selections, bounded progressive discovery, observed pool/query/acquisition leases and safe Auth/cache telemetry.3 existing-account BFF cases,433protected anonymous HTTP rejections,415Python,50BFF and61revocation fixtures pass. These are scoped local outcomes, not full ownership, hosted provider, AV or recovery acceptance.

CA-assisted restricted VerifyFull succeeds in isolation; application configuration unchanged. Direct Auth catalog access42501 is qualified by readable pg_policies view with zero session policies. Exact promotion/revocation DDL remains Markdown proposal only. Global BFF/guard, actual factor/Google, AV/quarantine, exports/restoration, retention/alerts and deployment remain unactivated. Runtime/browser legacy cookies are unchanged; no Git writes, new payments or genuine record mutation. See ../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md for A-M evidence, unfavorable performance and precise coverage, and ../testing/NON_FUNCTIONAL_LEAD_ACTIONS.md for genuine operator gates.


## Configuration 01 database TLS - 30 December 2026

Local User Secrets VerifyFull with the official CA is activated after positive/negative native preflight; protected DPAPI rollback retained externally. Actual restricted DB health and four-mode rollback CRUD pass. Runtime pool4/session5432 unchanged. Pooler-to-PostgreSQL ssl=false remains; hosted enforcement and other native clients require coordinated lead action. Controls6.5/6.12 remain partial;96/247 counts unchanged.


## Configuration 03 indexing and reported hosted decisions - 30 December 2026

Fresh owner-capable MCP and restricted VerifyFull catalogue preflight passed; no index/history/role/business write. Migration-security control6.16 retains partial status pending approved standalone concurrent-DDL/history repair procedure; counts unchanged. Lead reports password minimum8, email OTP600s, existing rates/session settings retained and TOTP enabled; genuine MFA acceptance pending, CAPTCHA deferred and leaked-password protection unavailable on current plan. No provider/password change or independent dashboard verification performed. See ../database/CONFIGURATION_03_INDEXING_HANDOVER.md.


## Configurations 04 and 05 - 30 December 2026

Index removal deferred; both indexes/all83migration entries preserved. Services restored through existing launcher/VerifyFull/pool4. Public/provider checks independently confirm email-auto-confirm/provider availability and3600second issued JWT lifetime; remaining supplied settings are lead-reported. Three actual SDK accounts/refresh/local logout and10browserworkspaces pass; passwordUI18, MFAfixtureUI24, serverpolicy19, JWT14, requestprotection39 and syntheticcache7pass. CurrentUserDPAPI now protects all3reusable demo roles; genuine acceptance preceded retirement of2plaintext password fields; protectedACLs and18file0match audit verified. Real Google/MFA/recovery acceptance remains consolidated lead action, no genuine factor/password/provider changes. [Authentication](CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md), [local protection](CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md). Whole96/247 totals unchanged.


## Configuration06 backup/recovery preparation - 30 December 2026

Configuration06 preparation completed: bounded MCP sanitized catalogue/roles/grants/migration/storage counts and11synthetic SQLite recovery tests. No real export/restore, installation or encryption activation. Actual entitlement/usable restore points unknown; five hosted/local timestamp mismatches retained. Exact destination/encryption/export scope, isolated target and off-machine custody/drill require the consolidated lead procedure. Ledger totals unchanged.

See [Configuration06](CONFIGURATION_06_BACKUP_AND_RECOVERY.md).

## Security hardening merge resolution - 30 December2026

Security hardening merge preserves nonce CSP, password/MFA boundaries, scoped caches, ownership, VerifyFull/pool4 and DPAPI/backup preparation.96/247totals unchanged. Read-only tests and bounded source/compiled secret scans are recorded in ../testing/SECURITY_HARDENING_MERGE_RESOLUTION.md; no production-wide compliance claim.

Final merge acceptance qualification: source conflicts/builds/security checks pass; an independent owner matching GET returns503 under the unchanged120second freshness gate (observed age224seconds). No stale-data bypass or genuine reevaluation write. Full operational sign-off remains withheld;96/247counts unchanged.


## Configuration07 — 30 December2026

Fresh bounded MCP audit reconfirms90app tables without RLS; effective app/ref browser schema/table/column access remains denied.167tables plus18application/analytics views classified. Narrow user_setting FORCE-RLS and dedicated-definer persistent revocation SQL/rollback/preflight/postflight prepared, not applied. Actual ASP.NET/JWT middleware207 and recording-ADO18 assertions; real PostgreSQL policy/function/pool verification blocked by missing isolated instance. Live routes remain unmarked/default-off; no genuine invalidation or new role/grant. See [RLS](CONFIGURATION_07_ROW_LEVEL_SECURITY.md), [revocation](CONFIGURATION_07_SESSION_REVOCATION.md), and sanitized evidence. Both ledgers retain their exact totals. Configuration06 operational backup deferred; no Config08.


## Configuration08 — isolated Next HttpOnly BFF (31 December2026 PKT)

Actual default-off Next route/core/server adapter extends existing laboratory; synchronizer CSRF plus Origin/Referer/fetch metadata, opaque HttpOnly cookies, HTTPS Secure/__Hostpolicy, explicit route/method/query allowlists, no caller auth/role headers, bounded request/response/deadline and private caches.110synthetic; actualNext110/111 and private-document23/24, only existing matching503fails. Full required builds/typechecks/lint and targeted JWT/request/cache tests pass. No global activation: browser SDK tokens/cookies remain in existing consumers; genuine provider OAuth/MFA/recovery/registration/uploads/logout not exercised. Config07RLS/revocation remain off;83migrations/twoindexes preserved. [A–O report](CONFIGURATION_08_HTTPONLY_AND_BFF.md), [matching gate](CONFIGURATION_08_MATCHING_REEVALUATION_PROPOSAL.md). Ledger totals unchanged.


## Configuration08A — 31 December2026 PKT

HAVEN matching source optimizations and narrower refresh admission are prepared and locally loaded. Controlled owner attempt409, not retried; ordinary worker contention and intermittent stale503 remain. Complete PostgreSQL equivalence, coordinated cycle profiling and real post-correction POST acceptance remain unverified. No compliance classification promoted.

See [the A–L handover](../testing/CONFIGURATION_08A_HAVEN_MATCHING_STABILIZATION.md).


## Configuration08B — 31 December 2026 PKT

08B source and tests prepare default-on scheduler coordination and direct process/backend identity, preserving VerifyFull/pool4/120s gate.299isolated checks+41existing rules+12freshness+23Python+19actual GET checks pass; synthetic runner rejects5unsafe/uncoordinated cases with no network. Full PostgreSQL equivalence and controlled POST remain unverified.08A remote-owner inference retracted. No classifications promoted.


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

Resolved 27 conflicted files / 51 hunks against both branches and ancestor; preserved marketplace implementations and Configuration01–09 security contracts. Original 96/247 classifications are unchanged. Hosted theme migration 20261231060331 exists but is absent from both inspected branch trees; no history repair performed. See [controlled merge handover](../testing/CONFIGURATION_09_MERGE_RESOLUTION.md) for per-file decisions, tests, service observations and limitations. No Git writes or Configuration10 work.


### 2026-12-31 — Configuration09 CI audit follow-up

Read-only inspection of Actions run53004730518 confirmed passing builds/tests followed by js-yaml4.3.2 and Pillow13.0.0 audit failures. A compatible js-yaml4.3.3 lockfile patch passes the existing high-severity gate. Pillow13.1.0 is named by the maintainer advisory but is not currently installable from PyPI; requirements and audit gates remain unchanged. No 96/247 classification promotion, Git writes, database changes or Configuration10 work. See [CI investigation](../testing/CONFIGURATION_09_CI_FAILURE_RESOLUTION.md).


### Configuration10 — 31 December 2026

Configuration10 adds local privacy/correlation, alert-state and retention-preview evidence. Original96 points73/74/75/77 and applicable247 controls retain their classifications; central delivery, provider coverage and approved recovery/retention remain gated. [Operational contracts and limitations](MONITORING_BACKUP_AND_RETENTION.md#configuration10--31-december-2026).


## Configuration11 — 1 January 2027

All96points/247Word controls reassessed without changing original text. A remains23/71/2; B becomes6verified/1unverified/174partial/35blocked/31N/A, solely10.1AIapplicability. OverallPARTIAL/productionNOTREADY. Semver lock patches, bounded lifecycle fixture selection and genuine read/browser acceptance are scoped and verified; full lifecycle mutations remain unverified. HAVEN reliability still fails beyond its passing364sHTTPwindow. [Exact tests, failures,35blocked-control prerequisites and lead actions](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration11-integrated-acceptance--1-january-2027).

### Configuration11A — 1 January2027

Mutation acceptance is now explicitly isolated-only: SharedLifecycle.Tests cannot
read hosted User Secrets or silently choose the shared pooler. Offline gate checks
pass; real PostgreSQL server identity and transaction acceptance are still blocked
by missing approved provisioning. No application security activation, evaluator
rewrite or96/247classification change. See the existing integrated handover's
Configuration11A section for evidence and the single setup request.

### Configuration12 — 1 January2027

Read-only GitHub inventory verifies58merged PRs and exact CI/main tree identity.
Main's narrow observability/documentation losses and stale10.1classification need
lead-prepared reconciliation. Accepted/local6/1/174/35/31and96totals unchanged;
all original bodies verified both locally and from main. Latest Python audit still
fails solely on Pillow13.0.0;13.1.0unpublished. No source/global activation or
hosted/Git change. [Single final handover](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12--final-integration-and-release-gates--1-january-2027).

### Configuration12A disposition — 1 January2027

This supersedes the earlier instruction to wait for a Pillow patch for this
application: the production and supported academic dependency chain now excludes
Pillow/Matplotlib/Seaborn through an authorized PNG-renderer replacement. Local
runtime/development/installed-environment audits return0/no known vulnerabilities;
actual repaired-branch Linux CI and post-merge main verification remain mandatory.
No audit exception or security status promotion was applied. Bandit’s unchanged
`-ll` gate passes; its all-severity report retains one lowB405 import warning in
academic SVG construction (Element/SubElement/tostring only, no XML parsing).
Web still has9moderate advisories,0high/critical. Original96=23/71/2 and
247=6/1/174/35/31; theme migration provenance,83/84history visibility, five timestamp
mappings, both promotion indexes, native recovery, isolated PostgreSQL and global
security activation boundaries remain unchanged. No hosted mutation/deployment.
Lead: review/stage only the explicit paths, create the reconciliation PR manually,
require all four jobs green, then verify actual merged main. Programme remains
PARTIAL/production NOT READY. [Evidence and exact handover](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12a--integration-repair-and-pillow-independent-rendering--1-january-2027).
