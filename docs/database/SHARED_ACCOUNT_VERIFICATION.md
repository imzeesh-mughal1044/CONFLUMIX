# Shared account experience — implementation and verification

Date: 2026-12-18. Branch inspected: `feature/shared-profile-activity-transactions`, initially clean at `560ce6a`. The lead replaced the earlier BE-SHR-01/03 group prompts with four integrated capabilities. This report follows that revised scope. Changes remain uncommitted; Git operations were local/read-only.

## Delivery status

Implemented in source: common persisted profile/settings, private/public profile contracts, shared photograph controls, address editing/default selection, account dashboard, retained lifetime activity, transaction/financial summaries, unified received/given/pending feedback and descriptive account analytics. **This is not full authenticated acceptance:** the approved demo directory is unavailable. Address removal is gated on a reviewed, unapplied migration; the lead explicitly instructed that it remain unapplied.

Existing identity, seller participation, FORGE role profiles, organization membership, private Storage, payments, order snapshots, notifications and review submission rules are reused. No new account, wallet, payment gateway, notification engine or review engine was introduced. No business fixtures, payments, refunds or hosted migrations were created by this task.

## Routes and contracts

| Website | Implementation |
| --- | --- |
| `/dashboard` | Shared profile, retained participation/recent events, the same lifetime financial/review summaries as detailed pages, shared notification snapshot and eligibility-based workspace shortcuts |
| `/account/profile` | Existing profile layout, edit/save/cancel, unload protection, private contacts/general location, image selection/preview/upload/remove and saved-address controls |
| `/users/[userId]` | Immutable internal account UUID; public-safe profile, eligible listings/stores and separate marketplace feedback aggregates; disabled/unknown accounts return unavailable |
| `/account/settings` | Persisted general location/public-profile choice, existing Supabase recovery and sign-out workflows; no decorative delivery preferences or account deletion |
| `/account/activity` | Retained chronological domain history with mode/type/status/Pakistan-date filters and server pagination |
| `/account/orders` | Lifetime summaries plus mode/type/direction/payment-status/date filters, original record links and separate business/payment status |
| `/account/reviews` | Received, given and eligible pending records with marketplace/date filters |
| `/account/reviews/trove` | Existing TROVE review submission/return management retained; FORGE Studio feedback routes and RELAY order review routes remain their existing submission destinations |

All `/api/account/*` endpoints require validated bearer authentication and a server-resolved active immutable account. New routes:

- `GET, PUT /api/account/profile`. PUT accepts only `fullName, displayName, bio, phone, locality, publicProfileEnabled, version`; unknown fields are rejected. Email/role/business/organization fields cannot be changed here. Version is an opaque `profile.xmin:settings.xmin` token; both rows lock before comparison/update. Ordinary authentication seeds missing rows once and no longer rewrites profile fields/timestamps on each read.
- `GET, POST, DELETE /api/account/profile/photo`. Upload accepts one PNG/JPEG/static WebP up to 5 MiB, checks declared MIME and raster container structure, constructs UUID/UUID object paths and reuses private `forge-profile-media`. PNG CRC/chunk/size checks, JPEG segment/frame bounds and WebP RIFF/chunk checks reject malformed containers. This is structural validation, not antivirus scanning or image re-encoding. Metadata is attached only after successful Storage upload; database failure attempts cleanup without replacing the prior reference. Removal clears only the owned profile reference. Replaced/unlinked private objects are retained; permanent orphan-object deletion requires a separate reviewed retention policy.
- `GET /api/users/{id}`, `GET /api/users/{id}/photo`: public-profile opt-in and active account enforced server-side. Private email, phone, addresses, authentication data, documents and object paths are omitted. Public photo delivery requires the server-only Storage secret and rechecks visibility on every request; no public bucket grant is added.
- Existing `GET, POST /api/account/addresses` remain compatible. GET adds an opaque `version`. `PUT /api/account/addresses/{id}` validates ownership/version under an account lock and supports default selection. `DELETE` uses `If-Match` and soft archive only when the approved column exists. Without it, removal returns explicit 503 while other operations remain available. Address limits/default updates serialize on the owning account. Historical order snapshots are never updated.
- `GET /api/account/activity`, `/transactions`, `/reviews`: `{items,total,page,pageSize}`. Filters: `page` 1–10000, `pageSize` 1–50, mode, status, kind, direction, from/to (`YYYY-MM-DD`), review tab. Dates are inclusive Pakistan-local days, converted to a UTC half-open interval. Stable order: source timestamp descending then namespaced source ID descending. Unbounded history is not downloaded for browser filtering. No date cutoff is imposed by default; offset pagination retains the documented page cap and can shift when new records arrive.
- `GET /api/account/summary`: lifetime financial groups by currency, six recent events, participation/review counts, existing seller access and actual FORGE/HAVEN workspace eligibility.
- `GET /api/account/analytics` -> internal `POST /v1/account/analysis`: PostgreSQL sends account-scoped monthly payment/activity/rating aggregates; Python/Pandas/NumPy validate and summarize them. Failure is a service failure, never zero activity.

Read models use parameterized SQL and the existing restricted database login. HAVEN reads set the existing transaction-local actor context. No browser business-table grant or runtime-role expansion was made. Authenticated fetches compare immutable Supabase user IDs before publishing responses. Account changes clear private history/form state; cross-tab invalidation carries no profile content. Photograph/name changes announce the existing shared/FORGE change signals.

## Record coverage and financial definitions

Activity projects account creation, TROVE listing/order/status/refund records, RELAY listing/negotiation/reservation/order/refund records, FORGE retained participant activity, HAVEN organization/need/matching-opportunity/resource/claim/handover records, shared feedback and recorded item transitions. Payment rows appear as explicitly labeled **current persisted payment state snapshots**, not invented provider-event histories. Listing creation rows explicitly identify current status. There is no claim that an unrecorded past edit or missing/deleted historical event can be reconstructed. FORGE solver reads include their own activity and applicable selected-assignment execution events without exposing another solver's proposal. Physical donation/claim states are never financial amounts.

Transactions have one row per TROVE order, professional RELAY transaction or FORGE assignment. Payment attempts are not joined, preventing retry multiplication. Refund rows are aggregated per original order; only `offline_recorded` / `provider_confirmed` refund amounts count. Community RELAY sales are excluded. Missing HAVEN monetary producers are disclosed, not represented as real zero donations. Supported currencies remain grouped separately.

| Lifetime metric | Calculation |
| --- | --- |
| Confirmed outgoing | Sum existing payment amount in `offline_recorded` or `sandbox_confirmed`, outgoing direction |
| Recorded incoming | Same confirmed states, counterparty direction; does not assert bank settlement or solver payout |
| Purchase order value | Non-cancelled/non-failed purchase record totals; not synonymous with paid spending |
| Completed commercial sales value | Incoming commercial sale totals where business status is completed; gross, before separately displayed refunds |
| Recorded refunds | Sum eligible recorded refund minor units / 100 once per order |
| Pending outgoing obligations | Uncancelled/unfailed outgoing record amounts not confirmed; FORGE included only after completed work, while other agreed compensation stays separate |
| Agreed FORGE compensation | Non-cancelled assignment contract value; not paid earnings |
| Sandbox confirmations | Confirmed Sandbox amounts, both directions, separately identified from offline payments |
| Recorded offline incoming | Incoming offline-confirmed payment amounts only |
| Record count | Order/assignment count, including cancelled records retained in history |

Record creation dates and payment-record update dates are distinct. Monthly payment observations use the saved payment-update timestamp; these are not provider-origin timestamps or bank posting times. Python mean/median/std use observed months only, not fabricated inactive months. Decimal SQL/Python arithmetic preserves calculation precision; monthly payment aggregates travel to Python as decimal strings; browser currency formatting displays two decimals. No net bank balance, wallet balance, payout or real-money assertion is inferred.

Reviews reuse `app.review`. Received rows are published only; authors may see their own submitted moderation state. Pending TROVE feedback requires completed/delivered eligible paid-or-COD order items; professional RELAY uses the existing completed-purchase policy; FORGE verifies task/assignment/proposal participants and retains mandatory publisher rating versus optional solver feedback. Community listings and unsupported HAVEN interactions receive no new review actions. Product/purchase feedback is labeled separately from personal performance; there is no universal reputation score.

## Profile reuse and privacy

Seller onboarding prefills missing personal name/phone while keeping saved draft/business details. Checkout prefills empty personal contact fields and retains existing saved-address selectors. Community RELAY copies contact information only through an explicit user action and retains separate listing-specific publication consent. FORGE and HAVEN already read shared profile/representative defaults; those contracts are retained. FORGE edits no longer reset an independently chosen shared display name. Shop identities, organization logos/documents, professional introductions and historical contacts/addresses remain independent. Completion uses required name information only; optional private fields and photographs do not lower it, and it never implies authenticity or workspace eligibility.

## UI preservation and inherited defects

Permanent preservation instructions were added to `AGENTS.md`. No marketplace/global CSS file was modified. Existing account CSS/classes and marketplace form layouts are reused. The baseline HAVEN screenshot contained an application error; the updated checkout had missing `HavenChart` exports, stale removed `NeedSection` references, inaccessible HAVEN helpers, an incomplete Storage helper signature, unregistered need/matching routes and missing Python imports/routes/need-summary wiring. These connections were repaired using the existing components/contracts, not a new HAVEN design. Existing broken brand/logo assets and some unloaded fixture images remain visible; this task does not claim to repair unrelated asset availability.

Public live browser layouts passed at **1920, 1440, 1024, 768 and 390** for `/new-products`, `/reuse`, `/tasks`, `/donations`, `/donations/needs`, with no horizontal overflow. Controlled activity/transaction/review ready/empty/loading/failure markup passed the same widths. These controlled screenshots are **not authenticated page acceptance**. HAVEN Studio/sidebar, registration/profile/need editing and matching with a signed-in organization remain manual verification. The errored initial HAVEN baseline cannot establish pixel-equivalent before/after acceptance.

Local evidence: `tmp/shared-testing/baseline`, `tmp/shared-testing/visual`, `visual-results.json`, `readonly-results.json`. These are ignored local artifacts; recreate with the committed tests and existing local Playwright tooling. The in-app browser connection failed on environment `sandboxPolicy` metadata; the repository's headless Chrome/Playwright approach was used after that failure.

## Executed checks and remaining acceptance

- API build passed with zero warnings/errors; 41 shared-account C# / read-only hosted checks passed, including real SQL planning, inline exact-money reconciliation and private profile/payment table denial for browser roles. Inline rows existed only inside read-only SELECTs; no fixtures were inserted.
- 160 Python tests passed (two existing dependency deprecation warnings), including four account analytical tests.
- 22 anonymous/read-only HTTP checks passed: API/database/analytics health, account/private/photo/update rejection, public TROVE/RELAY/HAVEN reads and unavailable unknown public profile.
- 13 controlled account React render cases passed; the existing FORGE cumulative render/contract/navigation/download suite passed (including 360 navbar contexts and 84 role/lifecycle cases).
- Frontend lint passed with zero errors and four existing warnings. Frontend typecheck and production build passed. Final shutdown/port results are recorded in the dated workflow entry.

Unavailable: genuine profile save/refresh/logout-login, real photograph upload/replace/remove, two-account mutation/privacy/race acceptance, actual address default/edit acceptance and authenticated marketplace/Studio visual regression. No Google sign-in, new payment, refund or real account credential flow was exercised. Existing real users were not modified to substitute for missing demo accounts.

The lead declined migration application in this task. Candidate SQL: [address archive](migrations/SHARED_ACCOUNT_ADDRESS_ARCHIVE_PENDING.sql). It is not under applied `supabase/migrations`, adds no grants and requires explicit approval plus the mandated Supabase MCP hosted-history/constraints/default-ACL/Storage-policy preflight. Supabase MCP is currently unavailable. Until approved/applied, address removal remains an explicit dependency. All other implementation limitations above must remain visible during review.

Manual acceptance: sign in with approved accounts, open the seven account URLs above, edit private/public profile fields, check real save/refresh/re-login, media replacement/failure/removal, visibility gating and account switching. Verify addresses in both checkout flows without placing orders, review original-record destinations, reconcile summaries against authorized payments/refunds and exercise two-account denial. Check HAVEN Studio/profile/need edit/matching and all marketplace navigation at the five widths. Do not initiate payments/refunds during this acceptance.

Complete working-tree file list: [changed-file inventory](../testing/SHARED_ACCOUNT_CHANGED_FILES.md).


## Shared-account follow-up and HAVEN deferral (2026-12-19)

Latest shared-account status is consolidated in the handover report. Profile/avatar interaction privacy and field-label corrections passed controlled browser tests;41 existing-artifact backend/read-only hosted checks and22 anonymous HTTP checks passed again. No migration applied, no authenticated account mutation acceptance claimed. Historical build statements above must be read with the latest isolated-build outcome in workflow. HAVEN source is frozen and sidebar restoration is deferred to Zeeshan. [Final handover](../testing/SHARED_ACCOUNT_HANDOVER_20261219.md).


## Shared review relationship correction (2026-12-19)

Review GET metadata now joins persisted assignment/order/transaction context through unchanged account eligibility. Fresh SQL plans and SELECT-only virtual role/privacy fixtures passed as part of 70 cumulative backend checks. No schema/policy/grant/migration or operational write; pending address archival remains unapplied. [Evidence and limitations](../testing/SHARED_REVIEW_SEMANTICS_20261219.md).


## Approved HAVEN / shared-account integration (2026-12-19)

Shared account/HAVEN integration applies no migrations or grants. Fresh read-only profile/history/review/financial checks pass70 assertions; existing supplied HAVEN need remains published/version1 while integrated authorized extraction returns1 active need. Authenticated automated tests unverified; manual acceptance belongs to lead. [Current evidence and manual checklist](../testing/SHARED_HAVEN_INTEGRATION_20261219.md).


## Logo/card image recovery (2026-12-19)

Media helper now permits the existing HAVEN resource-media bucket; no new bucket, migration, grant/policy, uploaded asset or operational row change.75 cumulative read-only backend checks passed. [Evidence](../testing/IMAGE_RECOVERY_20261219.md).


## HAVEN analytics/layout recovery (2026-12-19)

HAVEN analytics recovery introduces no SQL or migration. Read-only tracing of the existing supplied need returns one persisted need, one active need and one publication-week group after analytics service restoration; no record was edited/closed. [Evidence and manual acceptance](../testing/HAVEN_ANALYTICS_LAYOUT_RECOVERY_20261219.md).


## Complete integration verification (2026-12-19)

76 read-only shared checks pass, including publication-filter fixture and existing need match. Relevant visible-scope duplicate groups are zero. Archive column absent; prepared migration remains unapplied. See [complete regression report](../testing/COMPLETE_INTEGRATION_REGRESSION_20261219.md).


### 2026-12-21 - Shared address / HAVEN delivery consent correction

Targeted shared-address verification passed ownership, stale-version, input validation, sole-default and archive checks. Existing hosted archive support was reused; no migration applied. Two bounded temporary addresses were archived and removed through guarded exact-ID cleanup. Genuine sponsorship A7609F56 remains Requested/version 1 with no delivery snapshot and no recipient address configured. See [verification](../testing/SHARED_ADDRESS_HAVEN_FIX_20261221.md).


### 2026-12-21 - HAVEN financial payment correction

HAVEN payment runtime correction adds no schema, grants, policies or migration. Restricted-runtime rollback fixtures tested payment preparation, same-tracker resume and duplicate initializing denial; original financial snapshots remain unchanged. Shared address and archive contracts retained. [Verification](../testing/HAVEN_FINANCIAL_PAYMENT_FINAL_CORRECTION.md).

## BE-SHR-04/05 checkpoint (2026-12-19, incomplete)

Persisted unified discovery/acquisition integration is in source; not final acceptance. Hosted lifecycle preflight stopped on42501 migration-history permission denial; Supabase MCP unavailable. Approved SQL remains unapplied, transition write flag disabled. No privilege or record changes. Backend compile and frontend type/lint pass; cumulative/browser/security/concurrency acceptance remains outstanding. [Exact changes, risks and continuation](../testing/SHARED_PLATFORM_IMPLEMENTATION_CHECKPOINT_20261219.md).


## Shared migration preflight (2026-12-20)

MCP connectivity restored to the approved project. Address archive migration20261219195149 applied and schema/grant postflight verified; do not replay the pending proposal. Lifecycle migration remains unapplied because post-link quantity, concurrent returns/refunds and linked-cancellation integrity are not established. Transition flag stays disabled; no role/Storage broadening. [Actual results and remaining acceptance](../testing/SHARED_MIGRATION_PREFLIGHT_20261220.md).


## Hosted lifecycle application checkpoint (2026-12-20)

Supabase MCP restored to the approved project. Unchanged revised lifecycle SQL applied as20261220090634; canonical migration retained byte-for-byte. Address archive20261219195149 preserved/reverified. Catalog grants/RLS/constraints/triggers postflight passes; no runtime or Storage permission broadening. Runtime matrix blocked by MCP SET ROLE42501 and sandbox NU1301; outside-sandbox test execution was rejected, without workaround. Prepared rollback/fence tests are UNEXECUTED, authenticated acceptance unverified; lifecycle flag remains disabled and commit verdict NOT READY. Public discovery/auth-boundary acceptance passes23 read-only HTTP checks. Existing analytical calculations and marketplace designs unchanged. Current evidence: docs/testing/LIFECYCLE_HOSTED_ACCEPTANCE_20261220.md; manual gates: docs/testing/SHARED_AUTHENTICATED_ACCEPTANCE_CHECKLIST_20261220.md. Supersedes earlier missing-MCP/unapplied lifecycle status only.


## Shared account authenticated-defect corrections (2026-12-20)

Both approved migrations remain applied; no replay or new migration. Restricted-role lifecycle tests now pass47 assertions including8 competing-writer schedules, with verified fixture cleanup. Manual account failures exposed unauthorized direct handover-event SELECT in the shared read UNION; use the existing participant-scoped HAVEN reader, without changing grants or HAVEN functions. Actual acquisition errors were EMAXCONNSESSION at connection opening. API Database:MaxPoolSize now defaults8 (respects lower existing limits) against observed hosted15-session budget; specific capacity failures return503/Retry-After5, never zero data. Coordinate budgets across developer processes; no hosted quota increase. Read-model queries pass18 cases and Python returns real ready data. Scoped account CSS fixes marker-column text wrapping, controls, modal address confirmation and shared pagination;50 controlled screenshots now assert body/title width and card height. Not authenticated browser acceptance: photo/address persistence and lifecycle HTTP acceptance remain manual gates. Writes disabled; commit NOT READY. Full results/files/evidence: docs/testing/SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md. Original root concurrently -k links child lifetimes; do not restart one child without accounting for sibling cleanup, and do not duplicate current standalone listeners.


## Shared/HAVEN content reconciliation - 2026-12-20

Both branch histories are preserved above. Later applied-migration evidence supersedes historical pending notes. Lifecycle mutations remain disabled; authenticated mutation acceptance is still pending. Current reconciliation and exact verification: [merge verification](../testing/SHARED_HAVEN_MERGE_RESOLUTION_20261220.md).


## Shared appearance and FORGE ratings — 2026-12-25

Existing app.user_setting schema inspected; additive theme column proposal is outside migration history and requires lead approval. API safely defaults read/explicitly rejects persistence before application. No hosted schema, grant, policy or record was changed. [Implementation, tests and approval limits](../testing/SHARED_APPEARANCE_FORGE_RATINGS.md).
