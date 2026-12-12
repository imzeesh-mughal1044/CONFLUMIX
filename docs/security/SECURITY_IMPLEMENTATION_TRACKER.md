# CONFLUMIX Security Implementation Tracker

## 2026-12-12 finalized FORGE role navigation

Marketplace actions and role management now use separate presentation policies over the unchanged persisted backend completion state. Landing order is always solver/browse then publisher/post. My Dashboard is hidden for guests, no completed role, loading or error; otherwise it includes only completed Publisher Studio then Solver Studio. No Browse/Post/Posted Tasks/My Proposals entries appear in the dropdown. Existing Studio sidebars, routes and business functionality are untouched. [Final testing criteria](../testing/FORGE_FINAL_COMPREHENSIVE_TESTING_CRITERIA.md) and [correction evidence](../testing/FORGE_FINAL_ROLE_NAVIGATION_20261212.md).

## 2026-12-12 final FORGE Studio presentation cleanup

Removed the redundant horizontal personal-dashboard row from all four production Studio render sites. Publisher task management is labelled Publisher Studio / Manage Tasks; Solver Studio / My Proposals is retained. Existing sidebar, routes, filters, API calls and charts remain. Corrected submission checkbox/file styling by excluding those input types from full-width text-field rules. A reproduced cached 256px logo optimizer response was entirely zero-filled despite HTTP 200; the existing shared logo now uses its valid original PNG directly on FORGE routes only. No business/backend/database changes. [Exact files and verification](../testing/FORGE_STUDIO_UI_CLEANUP_20261212.md).

## 2026-12-12 role-aware FORGE navigation correction

The landing hero and authenticated desktop/mobile navbar now derive their two destinations from existing persisted publisher/solver completion. New `forge-navigation-policy.ts` and `forge-navigation-state.tsx` share the backend profile projection through PublicShell; `forge-landing-actions.tsx` renders the hero/contextual CTA. Successful profile saves invalidate navigation; loading/error/session-change guards prevent incorrect role links. The navbar omits My Posted Tasks/My Proposals while existing Studio sidebars/routes retain them. No backend/database/auth implementation or analytical formula changed. See [navigation verification](../testing/FORGE_ROLE_NAVIGATION_20261212.md).

## 2026-12-12 FORGE approved enhancement checkpoint

- Independent UUID-keyed role extensions do not grant seller access. API publication/submission gates validate required shared/profile fields. Email cannot be changed through FORGE.
- New tables: RLS on, browser/PUBLIC access revoked, restricted API SELECT/INSERT/UPDATE only; no DELETE grant. Existing runtime membership/credentials unchanged. Default privileges and existing Storage policies inspected before deployment.
- Private profile-media bucket validates image signatures/5 MiB size and uses immutable owner-prefixed object paths. Owner upload JWT and scoped server proxy remain separate; server secret never enters browser configuration. Existing workroom/product buckets remain private.
- Final confirmation checks solver ownership, current offer UUID, task lifecycle, decimal range and existing assignment under transaction locks. Unique indexes and immutable snapshot trigger prevent duplicates/price mutation. Repeated decisions conflict. Competitors are rejected only on final agreement.
- FORGE completion/review gates enforce participation, mandatory publisher rating, optional nonempty solver feedback and uniqueness. Other marketplace rating/moderation behavior unchanged. Eligible historical review publication is audited; hidden/removed/ineligible reviews preserved.
- Verified: restricted-role SQL/transaction scopes, unauthenticated API 401, guest page redirects, four existing private-object GETs. Authenticated browser/photo upload/concurrent HTTP acceptance remains open; see [report](../database/FORGE_APPROVED_ENHANCEMENT_20261212.md). No Git commands or unapproved person-to-person messages.

Final FORGE navigation-only checkpoint (2026-12-11): navbar entry consumes the
existing PublicShell session; no additional auth listener, role/account type,
registration or seller requirement. Strict route boundaries and guest/marketplace
render tests protect contextual visibility. Visibility is only navigation; existing
API ownership/participant/lifecycle authorization is unchanged. No API, database,
Storage policy, migration, secret configuration or review-publication operation.
Earlier pending review records remain unchanged; shared moderation belongs to the
lead. Unapproved Account Overview work was selectively reverted, preserving the
prior working feedback implementation and pre-existing Git index.

Latest secure configuration checkpoint (2026-12-11): user configured the existing
server key through hidden-input/stdin User Secrets setup; effective .NET presence
is True. Live production-helper Storage GET checks passed for four existing
assignment-linked private objects, preserving filename/MIME/size/signature. No
secret value or file content emitted; DB READ ONLY, no policies/grants/data changes.
Requested unified service restart succeeded on retry after a dependency warning;
actual API5000 health/db and all33 HTTP regressions passed. Both-account/browser
acceptance remains pending, not inferred from this server delivery result.

USER-08/TSM-10 feedback security follow-up (2026-12-11): no review was published,
changed or deleted. Actual review a465bd10-08c6-487e-9cd1-9a1ebd462f30 remains
pending. Author can see own pending content; recipient sees only pending existence
and published content. SQL requires the real owner/solver author-subject pair,
completed account review scope and immutable current actor. Unrelated workroom
and account query scopes are empty. Auth/profile/suspension/rate-limit boundaries
remain server-side; supplied query/tab/page never sets an account identity.
No browser receives SecretKey. Effective .NET presence check still reports false
for the current project's User Secrets; secure stdin setup was supplied again.
Browser tool remains blocked before navigation, so no JWT/visual acceptance claim.

FORGE manual acceptance security follow-up (2026-12-11): extensionless object
paths now use a dedicated UUID/UUID validator; seller-media validation is unchanged.
Private file delivery still requires immutable owner/selected-solver assignment
gate, correct task/assignment linkage, private bucket/asset and nondeleted metadata.
Uploader reads use existing owner Storage RLS; other participant reads require
server-only key after authorization. No public bucket, signed public URL, grants,
role/policy change or schema deployment. Modern secret API keys are never treated
as user JWTs. Bounded 5 MiB buffering and no-store/nosniff are enforced.
14 simulated request/response checks passed; they do not prove authenticated
publisher/solver/BOLA acceptance. Presence-only local configuration inspection
confirmed SecretKey absent in User Secrets and environment, project URL correct.
Cross-participant delivery remains blocked until the approved key is configured
securely. No key value was printed or placed in a command argument/source file.

Manual acceptance corrections (2026-12-11): analytics SQL token joins caused
42601 and the generic 500 response. Fixed syntax without changing JWT/profile
resolution, owner checks, solver identity or SQL parameterization. READ ONLY
production-query tests verify solver/owner sets and empty foreign scopes, then
the real FastAPI contract. This is not an authenticated HTTP BOLA certification.
Frontend collaboration permissions now include the persisted active assignment;
server Gate/CanNote, task lock/version and participant checks remain authoritative.
Progress text is React-escaped; markup tests include author/time and script-like
content. Stale analytics reads are aborted and malformed/non-finite responses
become visible errors with retry, never fabricated zeros. No migration, role,
Storage policy, shared auth or notification infrastructure was modified.

Hosted deployment checkpoint (2026-12-11): repaired OAuth exposed project-scoped
MCP, enabling full history/schema/default-privilege/Storage preflight. Applied
`20261211084837` and `20261211084847` once; no runtime grant, owner credential,
bucket visibility or Storage policy changed. Preflight found attachment UPDATE
already present, so removed the draft grant before apply. API login remains
non-superuser/non-BYPASSRLS. Ten rollback-only integrity checks passed through
that actual connection; no smoke fixture committed. Full anonymous 200/401 smoke
and health/db 200 passed. Shared notice references and stored isolation checks
pass; actual authenticated write/BOLA/file delivery and browser acceptance remain
pending. This supersedes earlier MCP/migration-access blockers below.

Before/after project issue checks were unchanged: existing [password protection](https://supabase.com/docs/guides/auth/password-security#password-strength-and-leaked-password-protection),
[promotion duplicate index](https://supabase.com/docs/guides/database/database-linter?lint=0009_duplicate_index),
[extension schema](https://supabase.com/docs/guides/database/database-linter?lint=0014_extension_in_public)
and [promotion function search path](https://supabase.com/docs/guides/database/database-linter?lint=0011_function_search_path_mutable)
warnings were left outside FORGE scope; no new warning was introduced by these migrations.

Latest preflight (2026-12-11): validated hosted shared review constraint limits
all modes to 2000 characters. FORGE API/form now match that constraint with
rating/comment boundary tests; no schema/security rule was weakened. Existing
participants are Auth-linked with profiles but app status pending. Preserve
upstream ProfileStore activation and suspended/deleted protections when the lead
integrates main `d0819f3`. Its shared notification API still requires mapper
registration and historical null-mode compatibility; no cross-account retrieval
or mark-read test is claimed. Missing Supabase MCP tools block history/default
privilege/Storage preflight and deployment. Full evidence and pending three-user
acceptance: [consolidated report](../database/BE_TSM_06_08_DELIVERY_REPORT.md).

## BE-TSM-06–08 candidate - 2026-12-11

Status: Implemented — Verification Pending (hosted migration and authenticated acceptance). New workroom/file routes require Supabase JWT, active shared account and a joined task/assignment/proposal participant check with immutable IDs. Task-owner/solver decisions are server-derived. Version checks and task/assignment locks guard execution transitions; SQL is parameterized. Activity is keyset-paged and competing solvers' private proposal actors are excluded from the selected solver's view. Submission IDs/attachment IDs must match the authorized task and assignment; revised submissions gain an explicit revision relationship. Unique task/version, revision, completion and shared-review constraints prevent repeated domain transitions. Rate limiting is 60 authenticated FORGE requests/minute.

Private files use the existing bucket, bounded multipart/file sizes, extension/MIME/signature checks and opaque UUID object paths. Only owners can logically remove their unsubmitted execution files; submitted evidence remains. Cross-participant delivery requires the existing server-only Supabase key behind the API gate, with no browser secret/public URL. Failed-before-commit uploads attempt cleanup; ambiguous commits retain private objects pending reconciliation. Antivirus scanning, real upload/download isolation and failure injection are unverified.

Feedback uses shared app.review, derives subject from the other participant and retains pending moderation. Own pending/published-only visibility prevents disclosure of another participant's unpublished feedback. Analytics is bounded, scoped by authenticated identity/public publication rules and sends no credentials to Python. No solver ranking or separate auth/notification center is added. Shared notification retrieval remains pending.

Actual read-only hosted checks: runtime `conflumix_api_login` can read/insert/update existing execution tables; assignment/task/participant, submission/assignment and revision/submission mismatch counts are zero. anon/authenticated have no app schema usage or private submission/activity SELECT. Required new execution columns are absent; history/Storage catalog returned `42501`. No migration, grant, policy or hosted marketplace write was performed. Named reference types for submission/revision/completion exist; proposal rejection/withdrawal types remain absent. Compilation, policy matrix, Python tests and anonymous 401 smoke checks passed; these do not certify authenticated BOLA, concurrency, transaction fault injection, browser rendering or post-merge behavior. Details in [06](../database/BE_TSM_06_VERIFICATION.md), [07](../database/BE_TSM_07_VERIFICATION.md), [08](../database/BE_TSM_08_VERIFICATION.md).

## FORGE notification migration preflight follow-up - 2026-12-10

User authorization to deploy the reference-data fix is recorded, but the available `conflumix_api_login` cannot inspect migration history (`42501`) and no authenticated migration connector/CLI or migrator credential is configured. No migration was applied and no runtime grant was elevated. The new `tests/backend/ForgeNotificationChecks` uses a READ ONLY transaction to inspect reference codes, recipient/source integrity, persisted counts and duplicate groups; this is distinct from authenticated retrieval isolation or event-mutation testing. Hosted migration status and missing-type postflight remain blocked until approved migration access is supplied. See [deployment decisions and evidence](../database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

## BE-TSM-04/05 notification investigation - 2026-12-10

Read-only restricted-role queries verified three receipt/selection notifications with correct publisher/solver recipient relationships, null read timestamps and zero duplicate recipient/type/source groups. Shared notification page/bell use browser-local activity; no persisted list/mark-read API was found, so authenticated retrieval isolation remains unimplemented/unverified. Missing rejection/withdrawal reference codes were confirmed; migration history access returned `42501` and no migration was applied. Selection now creates rejection notices from only newly rejected pending rows inside the existing transaction, guarded by the deployed type lookup. Details, record IDs, deployment limitations and Zeeshan handoff: [verification](../database/BE_TSM_04_05_NOTIFICATION_VERIFICATION.md). Existing owner checks and JWT authentication are preserved; no grants or hosted writes changed.

## BE-TSM-05 assignment inspection - 2026-12-10

Live read-only inspection confirmed an accepted proposal, active assignment and `solver_selected` task, matching task/solver/owner references and exactly one assignment. Source selection verifies JWT-derived publisher ownership and lifecycle, locks rows and commits all selection writes in one transaction. See [record evidence and limits](../database/BE_TSM_05_ASSIGNMENT_VERIFICATION.md). The workroom still uses browser-local records and prototype email/name checks; participant-authorized persisted workroom retrieval is pending BE-TSM-06. No new concurrency, fault-injection or cross-account browser test was performed. No application authorization, credentials, grants or hosted records changed in this investigation.

## FORGE integration restoration — 2026-12-10

`Program.cs` maps the existing FORGE endpoint families again after PR #16 omitted them. Public discovery/references remain anonymous; `/api/tasks/mine` and `/api/auth/me` correctly returned 401 without a bearer token. No authentication, CORS, role, schema, grant, or migration change was made. Authenticated two-account acceptance remains pending.

### BE-TSM-04 / BE-TSM-05 persistent proposal boundary â€” 2026-12-10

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

## FORGE final independent audit ? 12?13 December 2026

- VERIFIED: 33 private FORGE route templates reject no-token/invalid-token proper-contract requests; 100 read-only HTTP assertions passed. Parameterized SQL, UUID ownership/participant scope, decimal/range checks, task-first locks and immutable agreement snapshots inspected.
- VERIFIED: 23 enhancement and 10 constraint checks fully rolled back; 30 profile SQL scopes, 9 workroom feedback scopes, 12 account-tab queries and 6 actual private workroom file deliveries passed. Browser app/ref schema/table/column grants absent; restricted API role has no superuser/BYPASSRLS; private buckets/policies unchanged.
- CORRECTED: frontend early monetary validation and cents display only; API safeguards unchanged. 45 pricing regression assertions and post-fix typecheck/lint/build passed.
- OPEN: authenticated browser, valid-session two-account HTTP, valid-signed expiry and simultaneous request races. Exact browser tool failure and affected acceptance tests in the final delivery report.
- HARDENING REVIEW: rate-limit attachment is not uniform; profile/task request-size limits rely on defaults beyond file validation; production private analytics service boundary unverified. No shared security architecture was changed during this audit.
- DEFERRED: lead-owned shared notification retrieval/bell integration; generation preserved. No new migration, credential update, Git operation or permanent smoke records.

Authoritative audit matrix/results/remaining limitations: `docs/database/FORGE_APPROVED_ENHANCEMENT_20261212.md`, final independent audit section.

## FORGE pending DS completion - 13 December 2026

- VERIFIED: profile declaration SQL selects eligible solver profiles and exposes only aggregate key/label/count, with no participant IDs or contacts.
- VERIFIED: publisher ownership check precedes task comparison retrieval/forwarding; SQL foreign-owner probe returns no rows; unauthenticated updated API requests return 401.
- VERIFIED: read-only inline SQL fixtures and live SQL/FastAPI checks, no persistent hosted records, migrations or permission changes.
- OPEN: valid-session two-account HTTP and authenticated browser acceptance; initialization still fails with missing sandboxPolicy. No false browser acceptance claim.
- PRESERVED: existing shared auth, navigation, role onboarding, negotiation/workroom/feedback and deferred shared notifications. Earlier unrelated hardening observations remain unchanged.
