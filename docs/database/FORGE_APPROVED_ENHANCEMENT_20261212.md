# FORGE approved workflow enhancement — 12 December 2026

Implementation and earlier automated evidence are recorded below. The **Final independent audit — 12–13 December 2026** section is the authoritative latest readiness assessment, including partial requirements and fresh test results. **Authenticated browser acceptance remains open**; it is not inferred from SQL, HTML, or HTTP health checks.

**Latest checkpoint:** the **Pending Data Science completion — 13 December 2026** section below supersedes the audit's two unfinished analytics findings. Other audit limitations remain explicitly open. The compensation comparison requirement belongs to TSM-09 Review Proposals, not TSM-08 My Proposals.

## Authority and integration boundary

The latest lead-approved workflow prompt supersedes the earlier feedback-moderation restriction. No Git/GitHub commands were executed. Existing local implementation was retained. No credentials, dependency versions, approved reference documents, or unrelated marketplace workflows were changed. The three `For Agents` DOCX hashes match the pre-change baseline; their existing ignore rule remains present.

The file-only baseline is in ignored `tmp/forge-approved-enhancement-20261212/`. The successful isolated production candidate has **no source-byte differences** from `apps/web/src`. Its single-worker/memory/cache settings are temporary verification settings, not application configuration changes.

## Findings and implemented changes

1. Existing FORGE pages had no persistent management frame or independent persistent role onboarding. Publisher Studio and Solver Studio now share the existing management layout styling and CONFLUMIX navbar. They provide profile, operational, analytics, review, and studio-switch navigation. Existing posted-task/proposal URLs remain available; query-based active/history/confirmation links select the relevant records.
2. Shared account UUID, name, photograph, phone and city are reused. `app.forge_role_profile` stores independent publisher/solver extensions, existing reference identifiers, and multiple normalized user-scoped custom categories/skills. Account email is read-only. No seller privileges or new account identities are created. New publication/draft-publication and proposal submission enforce profile completeness in the API. Historical published tasks and assignments remain accessible. Onboarding precedes editable forms; existing task drafts remain stored and return to their edit URL.
3. New tasks use one positive fixed PKR offer with two-decimal validation. Historical task/proposal/assignment amounts are preserved under a legacy contract marker. Historical hourly tasks keep their original compensation basis.
4. Proposals explicitly accept the offered price or supply minimum/preferred/maximum prices. Decimal validation and the approved deterministic preference formula are implemented in `ForgePricingRules`. Eligibility uses the submitted range, without a preference threshold or solver ranking.
5. Negotiated, legacy and changed-price selection creates a pending price confirmation. Only the relevant solver can decide, using the current confirmation UUID. Acceptance locks task → proposal → confirmation, revalidates lifecycle/price, creates exactly one assignment and rejects other open proposals in the same transaction. Decline withdraws only that proposal and preserves competing eligibility. Withdrawal/rejection cancel pending offers. Repeated/stale decisions return conflict. Only an explicitly accepted, unchanged offered amount can assign immediately.
6. Final agreed price, original offer and range values are copied to the assignment. A database trigger prevents later changes to agreement snapshots. Existing uniqueness constraints continue to prevent duplicate assignments; an additional open-proposal index includes pending confirmations.
7. Proposal review exposes scoped professional information, declared skill coverage, completed-task history and actual published reputation. Private account email/phone/WhatsApp are omitted. Photos are private and accessed through an authorized API proxy. Existing account avatars are reused; new images use the private `forge-profile-media` bucket with owner-scoped upload/read/delete policies.
8. Existing workroom progress, collaboration, deliverables, revisions, attachments and activity pagination are preserved. Task Journey presents actual chronological events. Studio role presentation follows the backend workroom role and is not an authorization mechanism.
9. Completion now requires the publisher's 1–5 rating and inserts the published review atomically with completion. Written publisher feedback is optional. Solver rating/comment are optional individually, but an entirely empty submission is rejected and creates no review. Existing shared review uniqueness prevents duplicates. Other marketplaces retain mandatory ratings and their existing publication rules.
10. The one eligible historical pending FORGE review was published without changing its ID, rating or content. Workroom, both studio review routes, shared Account Reviews and the Account Overview summary read persisted feedback. Studio reputation is scoped to the selected publisher/solver role and the correct completed-assignment reviewer pair; professional solver reputation includes publisher-to-solver feedback only. Unrated textual feedback is excluded from averages/rating denominators and is labelled as written feedback.
11. Existing analytical endpoints/chart components remain. Proposal analytics now include pending confirmations, pricing-mode counts, latest confirmation outcomes and descriptive agreed-minus-offered PKR values only where both immutable snapshots exist. Legacy snapshots are never reconstructed. Chart frames remain visible during loading/error/empty states. Profile skill declarations and free-text availability are not treated as maintained available-workforce capacity.
12. The previous discovery validation fix was already present and was preserved. Missing task identity and incorrectly typed skills return 422; legitimately optional missing/null/empty skills remain supported for valid records.

## Hosted migrations and retained records

Project verified through Supabase MCP: `ddjwwkhvtcmuwkjjukbk`.

Applied once, after hosted history/schema/data/grant/default-privilege/Storage-policy checks:

- `20261212142134_forge_role_profiles_and_price_confirmation.sql`
- `20261212142151_forge_direct_participant_feedback.sql`

Local filenames match the server-assigned migration versions. The feedback migration's audit text retains the original logical batch identifier `20261212121000`; it maps to hosted version `20261212142151`. Do not reapply either migration. The previously deployed notification/attachment migrations were not reapplied.

New role/confirmation tables have RLS enabled, no browser/PUBLIC access, and only SELECT/INSERT/UPDATE grants for `conflumix_api_login`; DELETE is not granted. Existing runtime membership/credentials were not changed. `app` remains unavailable to browser roles. The new Storage bucket is private. Existing TROVE/product/workroom buckets were not changed.

Final persistent counts: **4 tasks, 3 proposals, 2 assignments, 1 FORGE review**. No duplicate assignments. **0 role-profile and 0 price-confirmation test records** remain. All transactional fixtures rolled back, including test notifications/reviews.

Published existing review: `a465bd10-08c6-487e-9cd1-9a1ebd462f30`, rating 5, task `b448dfae-0597-48f2-8b10-3d5c9d619ed6`. Exactly one `feedback_published` audit entry records this transition. Hidden/removed/ineligible reviews were not published.

Additive recovery: preserve the new tables/history/snapshots and correct defects with a forward migration. Do not downgrade code to immediate selection or pending-only feedback while new workflow records exist. No destructive rollback/reset is part of this delivery.

## Actual verification

| Check | Result |
|---|---|
| API build | Passed, zero warnings/errors |
| Publisher/proposal rules | Passed: 13 task states, assignment guards, decimal/range/preference/equal-boundary and immediate-agreement cases |
| Execution rules | Passed: 13 task × 4 assignment × 2 role combinations; feedback and safe-link rules |
| Hosted transaction regression | 20 assertions passed using restricted API role and production final-selection helper; ALL fixtures rolled back |
| Profile/studio/professional SQL | 5 actual source SELECTs × 6 participant/role scopes = 30 passed; read-only |
| Proposal/marketplace SQL → FastAPI | Passed actual SQL scope, filters and response consistency; 3 solver proposal rows, 4 marketplace task rows |
| Feedback SQL | 6 workroom scopes and 12 account tabs passed, including privacy/counts/pagination; read-only |
| Private workroom Storage | 4 existing objects delivered by production helper; filename/MIME/size/signature passed; GET only |
| Python suite | 63 passed; two existing dependency deprecation warnings |
| pip check | No broken requirements |
| Nine analytics endpoints | All HTTP 200 for valid requests; malformed discovery HTTP 422 |
| Frontend typecheck | Passed |
| Targeted ESLint | Zero errors; one existing request-sequence cleanup warning in ReviewsPage |
| Frontend regression script | Passed analytics states, 84 permission combinations, feedback states, 60 navbar contexts, 6 Studio/query contexts, downloads and text-only reviews |
| Production build | Passed; 81 static pages generated, with existing dynamic routes retained |
| Final HTTP smoke | API health and health/db 200; 6 private API reads 401 without session; landing 200 with four actions; 6 protected Studio/dashboard pages redirect guests with 307 |
| Private references / candidate parity | All 3 approved DOCX unchanged; built frontend source matches current source |

The first build identified a missing Suspense boundary for Studio query navigation; the final build passed after correction. Initial TROVE import/promotion probes without their required fields returned expected 422 responses; requests with the proper existing payloads returned 200. A temporary API child retained its executable after a terminal interrupt; only that verified task-owned child was stopped before rebuilding. No unrelated process was terminated.

Reproducible commands from repository root:

```powershell
dotnet run --project tests/backend/TaskPublisherRules.Tests/TaskPublisherRules.Tests.csproj
dotnet run --project tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj
dotnet run --project tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj -- --profile-reads
dotnet run --project tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj -- --enhancement
dotnet run --project tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj -- --analytics
dotnet run --project tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj -- --feedback
dotnet run --project tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj -- --private-storage
services/analytics/.venv/Scripts/python.exe -m pytest services/analytics/tests -q
services/analytics/.venv/Scripts/python.exe -m pip check
npm.cmd --prefix apps/web run typecheck
node tests/frontend/forge-acceptance-regressions.cjs
services/analytics/.venv/Scripts/python.exe tests/analytics/forge-enhancement-http.py
```

SQL/Storage integration commands use existing User Secrets and require network access; they never print credentials. Stop the API before rebuilding its executable on Windows. The last HTTP smoke script requires all three services. Production verification used an isolated source copy with a shared dependency junction, one build worker, disabled temporary webpack cache and a 1536 MiB Node heap; free disk was checked first (5.27 GiB). Root source/config/dependencies were not rewritten for the build.

## Manual acceptance URLs and sequence

Start the existing three-service development command from the repository root:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'; npm.cmd run dev
```

1. Open [FORGE](http://localhost:3000/tasks). Verify Post a Task, Browse Tasks, Publisher Studio, Solver Studio. Guest studio access should lead to sign-in with the intended route preserved. Check TROVE/RELAY/HAVEN do not display the FORGE navbar menu.
2. With an existing account, open [Publisher Studio](http://localhost:3000/dashboard/tasks/publisher) and [Publisher Profile](http://localhost:3000/dashboard/tasks/publisher/profile). Save required identity/photo/contact/location; verify email is read-only and refresh persistence. A solver profile must not be created automatically.
3. Independently open [Solver Studio](http://localhost:3000/dashboard/tasks/solver) and [Solver Profile](http://localhost:3000/dashboard/tasks/solver/profile). Select several existing and custom categories/skills, enter introduction/WhatsApp and optional links. Verify duplicate normalization, validation, refresh persistence and unchanged seller authorization.
4. Open [Post a Task](http://localhost:3000/tasks/new). New tasks offer one fixed PKR amount. Save an actual intended task/draft and verify discovery and [My Posted Tasks](http://localhost:3000/dashboard/tasks/posted). Reopening an existing incomplete-profile draft should return to its stored edit route after onboarding.
5. From a different existing account, browse [Tasks](http://localhost:3000/tasks/browse), open the published task and propose. Test offered-price agreement and an intended negotiated proposal on separate tasks/accounts where needed; duplicate open proposals must be refused.
6. In the publisher's task proposal review, inspect the professional card, declared coverage, actual rating distribution/history and absence of private contact fields. Propose a price within the range. Verify no assignment or competitor rejection occurs yet.
7. Open [Pending confirmations](http://localhost:3000/dashboard/tasks/proposals?status=pending_confirmation). Accept the displayed amount, then refresh. Exactly one assignment and immutable agreed price should exist. On a separate intended proposal, decline: it becomes withdrawn and competitors remain eligible. Repeat/stale actions and unrelated accounts must fail.
8. Existing active assignment compatibility: [Website development workroom](http://localhost:3000/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f). Its historical agreed amount remains PKR 95,000. Verify both participants' progress, collaboration, private files and history. Do not change this genuine record just to manufacture test activity.
9. Complete the normal deliverable/revision journey on an intended assignment. Completion without a publisher rating must fail; a valid rating and optional comment publish atomically with completion. The solver may skip feedback or submit text alone. Repeated reviews must fail. Refresh/reopen to verify persistence.
10. Inspect the existing completed [Data Entry workroom](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6). Its published five-star review should be visible to its solver. Its historical agreed amount remains PKR 6,000.
11. Check [Publisher feedback](http://localhost:3000/dashboard/tasks/publisher/reviews), [Solver reputation](http://localhost:3000/dashboard/tasks/solver/reviews), [Account Reviews](http://localhost:3000/account/reviews), and [Account Overview](http://localhost:3000/dashboard). Valid FORGE feedback no longer needs an administrator. Hidden/removed records retain their visibility rules.
12. Check [Proposal analytics](http://localhost:3000/dashboard/tasks/proposals#proposal-analytics) and [Publisher analytics](http://localhost:3000/dashboard/tasks/posted#publisher-analytics), including loading/error/zero/insufficient/populated states. Repeat navigation at desktop and mobile widths, keyboard-only, and with both roles on the same account. The sidebar must retain its grouped links and the shared navbar must remain single.

## Supabase read-only verification

Use the expected project's SQL Editor. These queries do not modify records:

```sql
SELECT version, name FROM supabase_migrations.schema_migrations
WHERE name IN ('forge_role_profiles_and_price_confirmation','forge_direct_participant_feedback')
ORDER BY version;

SELECT user_id, role, completed_at, version,
       cardinality(category_ids) AS existing_categories,
       cardinality(skill_ids) AS existing_skills,
       cardinality(custom_categories) AS custom_categories,
       cardinality(custom_skills) AS custom_skills
FROM app.forge_role_profile ORDER BY updated_at DESC;

SELECT id,task_id,status,pricing_mode,offered_amount,minimum_amount,
       preferred_amount,maximum_amount,withdrawn_at
FROM app.task_proposal ORDER BY created_at DESC;

SELECT f.id,f.proposal_id,f.amount,f.status,f.created_at,f.decided_at,p.task_id
FROM app.forge_price_confirmation f JOIN app.task_proposal p ON p.id=f.proposal_id
ORDER BY f.created_at DESC;

SELECT id,task_id,proposal_id,status,agreed_compensation,pricing_mode,
       offered_amount,minimum_amount,preferred_amount,maximum_amount,price_confirmation_id
FROM app.task_assignment ORDER BY assigned_at DESC;

SELECT id,task_id,author_user_id,subject_user_id,rating,status,created_at
FROM app.review WHERE mode='forge' ORDER BY created_at DESC;

SELECT task_id,event_type,occurred_at,detail FROM app.task_activity
WHERE event_type IN ('price_proposed','price_accepted','price_declined','feedback_published','feedback_submitted')
ORDER BY occurred_at DESC;

SELECT task_id,count(*) FROM app.task_assignment GROUP BY task_id HAVING count(*)>1;
SELECT id,public FROM storage.buckets WHERE id IN ('forge-profile-media','forge-task-attachments','product-media');
```

Keep contact columns and Storage credentials out of screenshots/shared logs. New profile photos link through `app.user_profile.avatar_asset_id` → `app.uploaded_asset`; no public bucket URLs are required.

## Remaining acceptance limitations and dependencies

- Browser skill initialization failed with `Mcp error -32602: codex/sandbox-state-meta: missing field sandboxPolicy`. Actual desktop/mobile rendering, authenticated onboarding/photo upload, login return flows, concurrent HTTP decisions and both-account end-to-end acceptance remain to be performed with the sequence above. No credentials, cookie extraction, forged tokens or authentication bypass were used.
- The shared notification retrieval/header integration remains Zeeshan's separate dependency. Existing generation and records are preserved; price confirmations are discoverable directly in both studios. No shared notification center or new chat/moderation endpoint was implemented, and no message was sent to another person from tools.
- Private profile-media upload/read policies and owner/participant proxy code were verified structurally/through SQL; a newly uploaded genuine profile photo still needs signed-in browser acceptance. Existing private workroom delivery was verified separately.
- Skill declarations/optional free-text availability are not a maintained workforce-availability dataset. Availability ratios remain unavailable rather than fabricated.
- Two existing Python dependency deprecations and one existing ReviewsPage ESLint warning remain. No unnecessary dependency upgrades were made.

Final service status and exact changed-file inventory are recorded in the closing entries below and the consolidated delivery report.


## Final service status

Temporary verification services were stopped after testing. Ports 3000, 5000 and 8000 have no listeners. Last live checks before shutdown: frontend landing 200, API health/health-db 200, all nine analytics routes 200. Use the existing root startup command above for manual testing. No unrelated process was terminated.

## Exact changed-file inventory

This list combines pre-change content hashes and the explicit task creation/edit record; no Git/index inspection was used. Generated build/venv/private configuration files are excluded.

### Added

- `apps/api/ForgePricingRules.cs`
- `apps/api/ForgeProfileEndpoints.cs`
- `apps/api/TaskProposalPricingEndpoints.cs`
- `apps/web/src/app/dashboard/tasks/layout.tsx`
- `apps/web/src/app/dashboard/tasks/publisher/page.tsx`
- `apps/web/src/app/dashboard/tasks/publisher/profile/page.tsx`
- `apps/web/src/app/dashboard/tasks/publisher/reviews/page.tsx`
- `apps/web/src/app/dashboard/tasks/solver/page.tsx`
- `apps/web/src/app/dashboard/tasks/solver/profile/page.tsx`
- `apps/web/src/app/dashboard/tasks/solver/reviews/page.tsx`
- `apps/web/src/components/account/forge-feedback-summary.tsx`
- `apps/web/src/components/tasks/forge-profile-page.tsx`
- `apps/web/src/components/tasks/forge-studio-page.tsx`
- `apps/web/src/components/tasks/forge-workspace.tsx`
- `apps/web/src/components/tasks/solver-professional-card.tsx`
- `apps/web/src/services/forge-profile-api.ts`
- `docs/database/FORGE_APPROVED_ENHANCEMENT_20261212.md`
- `supabase/migrations/20261212142134_forge_role_profiles_and_price_confirmation.sql`
- `supabase/migrations/20261212142151_forge_direct_participant_feedback.sql`
- `tests/analytics/forge-enhancement-http.py`
- `tests/backend/TaskExecutionRules.Tests/EnhancementDatabaseChecks.cs`
- `tests/backend/TaskExecutionRules.Tests/ProfileReadDatabaseChecks.cs`

### Modified

- `apps/api/ForgePrivateStorage.cs`
- `apps/api/Program.cs`
- `apps/api/TaskAnalyticsEndpoints.cs`
- `apps/api/TaskEndpoints.cs`
- `apps/api/TaskExecutionEndpoints.cs`
- `apps/api/TaskExecutionRules.cs`
- `apps/api/TaskProposalEndpoints.cs`
- `apps/web/src/app/public.css`
- `apps/web/src/components/account/forge-feedback-content.tsx`
- `apps/web/src/components/account/reviews-page.tsx`
- `apps/web/src/components/public/personal-dashboard-page.tsx`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/components/tasks/my-proposals-page.tsx`
- `apps/web/src/components/tasks/posted-tasks-page.tsx`
- `apps/web/src/components/tasks/proposal-analytics-content.tsx`
- `apps/web/src/components/tasks/proposal-form-page.tsx`
- `apps/web/src/components/tasks/proposal-review-page.tsx`
- `apps/web/src/components/tasks/proposal-status-badge.tsx`
- `apps/web/src/components/tasks/task-authoring-form.tsx`
- `apps/web/src/components/tasks/task-dashboard-nav.tsx`
- `apps/web/src/components/tasks/task-execution-history.tsx`
- `apps/web/src/components/tasks/task-feedback-panel.tsx`
- `apps/web/src/components/tasks/task-landing.tsx`
- `apps/web/src/components/tasks/task-workroom-page.tsx`
- `apps/web/src/services/proposal-analytics-contract.ts`
- `apps/web/src/services/task-analytics-api.ts`
- `apps/web/src/services/task-api.ts`
- `apps/web/src/services/task-execution-api.ts`
- `apps/web/src/services/task-feedback-api.ts`
- `apps/web/src/types/tasks.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/DSA_IMPLEMENTATION.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/BE_TSM_06_08_DELIVERY_REPORT.md`
- `docs/frontend-flow.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `services/analytics/src/forge_insights.py`
- `services/analytics/tests/test_forge_insights.py`
- `tests/backend/TaskExecutionRules.Tests/Program.cs`
- `tests/backend/TaskPublisherRules.Tests/Program.cs`
- `tests/frontend/forge-acceptance-regressions.cjs`
- `workflow.md`

- Additional machine-readable inventory: `docs/database/FORGE_APPROVED_ENHANCEMENT_CHANGED_FILES_20261212.json`.

## Final independent audit — 12–13 December 2026

This section supersedes earlier completion claims where they differ. The preceding implementation inventory describes the wider enhancement operation; the audit-only file inventory below describes this operation. Evidence is fresh unless explicitly labelled source inspection, controlled rendering, or user-reported acceptance.

### A. Executive summary

**READY WITH DOCUMENTED LIMITATIONS.** The existing persisted FORGE workflow passed fresh builds, rule tests, rollback-safe database checks, scoped SQL analytics comparisons, private-file delivery checks and unauthenticated HTTP boundaries. Two narrow frontend price-validation/display defects were corrected. No blocking persisted relationship defect or exposed browser database privilege was found in the checks performed.

This is readiness for lead review with open acceptance items, not certification that every requirement is complete. Authenticated browser testing could not initialize; actual dual-role onboarding, concurrent authenticated HTTP transitions and desktop/mobile/Incognito acceptance remain unverified independently. The user reports prior manual functional acceptance; that is separate evidence. Approved analytical coverage has partial items described below, and shared notification retrieval remains deliberately deferred.

Authority: the final comprehensive audit prompt, current source, dated implementation records, approved private SRS/Blueprint/Data Science documents and latest lead-approved navigation/pricing/feedback rules. Private reference documents were read without modification; their SHA-256 values still match the pre-audit baseline. No Git/GitHub commands were used.

### B. Requirement verification matrix

| Requirement / prompt section | Actual implementation and evidence | Audit result |
| --- | --- | --- |
| Coverage / environment, §§3–4 | Existing route → component → typed service → API → SQL paths inspected; fresh .NET/Python/frontend checks below; Supabase MCP read-only checks operational. | Verified within stated boundaries. |
| Shared authentication, §5 | Existing Supabase cookie flow, proxy refresh, UUID subject parsing and JWT issuer/audience/signature/lifetime validation retained. All 33 private FORGE route templates reject unauthenticated and invalid-token requests. | HTTP boundary verified; password/Google OAuth/Remember Me/valid signed expiry need browser acceptance. |
| Independent roles, §6 | `app.forge_role_profile` primary key `(user_id, role)` allows both roles for one immutable account. Separate upserts do not activate a seller. Rollback test verifies two role rows, unchanged existing roles and unchanged seller-profile count. | Database/source verified; there are zero actual dual-role accounts in this snapshot, so real dual-role onboarding is not claimed. |
| Landing actions, §7 | Persisted backend completion state; two actions in the required order. Guest/new: Browse Tasks → Post a Task; publisher: Browse Tasks → Publisher Studio; solver: Solver Studio → Post a Task; dual: Solver Studio → Publisher Studio. | All four controlled profile combinations plus loading/error cases passed. |
| My Dashboard, §8 | Hidden for guest/no completed role/loading/error. Completed publisher then completed solver only; no Browse/Post/My Posted/My Proposals menu entries. | 360 controlled navbar context/session/drawer cases passed; not browser layout acceptance. |
| Studio switching, §9 | Existing cross-Studio links and persistent sidebars retained. Incomplete destination role shows profile-completion guidance; independent role records persist. | Source/markup and rollback coexistence verified; real account switching unverified. |
| Publisher onboarding, §10 | Shared identity and private photo reused; backend validates required role/profile data; email is not editable in request DTO; no seller grant. | Five production profile SELECTs across six scopes passed; real form/photo browser submission unverified. |
| Publisher Studio, §11 | Overview, profile, authoring, Manage Tasks, received proposals, assignment/history, analytics and reviews reuse existing routes/sidebar. | Source and controlled navigation verified. |
| Task authoring, §12 | Persistent create/edit/publish/draft/close endpoints, positive two-decimal offer, ownership and lifecycle validation. | Rule/source verified. Draft save requires the full validated contract; partially completed draft saving is not supported. Authoring UI is remote-only; broader locality authoring is partial. |
| Discovery, §13 | Server filters/search/sort/pagination and references; public DTO omits private owner/contact fields and unpublished drafts. | Fresh actual persisted five-task results, page-size-one traversal, filters/search and missing record checks passed. |
| Solver onboarding, §14 | Independent profile with normalized declared skills/custom references, availability text and private photo; same account UUID. | Source/profile SQL scopes/rollback coexistence passed; authenticated onboarding UI unverified. |
| Solver Studio, §15 | Browse Tasks, My Proposals, pending price confirmations, active work/history, analytics and reputation retained. | Existing controlled sidebar/active-query checks passed. |
| Latest UI cleanup, §16 | Four redundant horizontal dashboard rows removed; role eyebrows; Manage Tasks publisher heading; My Proposals retained; direct shared logo delivery for FORGE; scoped checkbox/file controls. | Controlled markup/CSS and valid raw PNG delivery passed; actual Incognito and mobile geometry unverified. |
| Exact offer, §17 | Only explicit unchanged offered price can assign immediately; legacy/changed prices require solver confirmation. API decimal checks remain authoritative. | Source, publisher rules and transactional SQL checks passed. |
| Negotiation, §§18–19 | Positive two-decimal `L <= W <= U`, eligibility `L <= P <= U`, deterministic preference with equal-bound handling; no ranking or automatic solver choice. | Seven extra eligibility and four exact preference-point cases passed for L=2500, W=3500, U=4000; frontend boundaries also passed. |
| Final confirmation, §20 | Owner selects; current confirmation UUID and selected solver required; locks task → proposal → confirmation; accept finalizes once, decline withdraws; stale/repeat conflicts. | Production source and rollback SQL integrity verified; concurrent multi-request acceptance not executed. |
| Assignment/workroom, §21 | Persisted task/proposal/solver links, immutable agreement snapshots, participant checks and lifecycle operations. Progress/collaboration show author/time/content. | Existing three assignments have no checked link/state violations; 104 execution state/assignment/role combinations and 84 render permissions passed. |
| Private files, §22 | Owner/participant API delivery; private buckets; signatures, MIME, limits, path and parent-state authorization. | Six existing workroom files actually downloaded and validated by production helper; negative storage/response tests passed. Real browser upload/download interaction unverified. |
| Delivery/revision, §23 | Persisted submission versions, links/attachments, revision and atomic completion; terminal restrictions and version conflict handling. | Rules, ten rollback constraint checks and current record links passed; full fresh browser lifecycle not replayed. |
| Feedback, §24 | Mandatory publisher rating at completion; optional written text; solver rating/text optional individually, empty review forbidden. Participant pair, completion and uniqueness enforced; null ratings excluded from averages. | Nine workroom actor scopes and twelve account tab queries passed; all three existing FORGE reviews published; earlier migration audit retained. No moderation workflow introduced in this audit. |
| History, §25 | Actual task activity, ordered submission versions and paginated history retained. | Source, existing 50 activities and relationship checks; browser reopen persistence not independently replayed. |
| Data Science, §26 | Python computes from API-scoped persisted rows; React renders charts and distinct loading/error/empty states. No fabricated zero activity. | Actual SQL/FastAPI comparisons passed. Profile-skill availability wiring and individual compensation comparison visualization remain partial (see J). |
| FastAPI, §27 | Four FORGE and five TROVE analytical endpoints registered; no separate workroom analytics route is invented. | Nine actual request responses 200; malformed discovery 422; complete 63-test suite passed. |
| DSA, §28 | Hash-set state membership, indexed scoped SQL search/filter/order/pagination, deterministic decimal eligibility, set-based competing rejection, grouping/aggregation and explicit lock order. | Source plus concrete rule/SQL tests; complexity qualifications in `docs/DSA_IMPLEMENTATION.md`. |
| Database, §29 | Two latest FORGE migrations already applied once; references, constraints, ACLs, triggers, history and Storage policies inspected. | Read-only MCP and rollback tests passed; no deployment during audit. |
| Security, §30 | Private API authorization, typed/parameterized SQL, explicit browser grants, private media and restricted runtime role. | Findings in F; valid-session cross-account HTTP tests remain open. |
| Shared regression, §31 | Existing shared identity, seller rules and other marketplaces retained; shared notification generation retained. | Five TROVE analytical requests and public TROVE/RELAY/HAVEN HTTP surfaces passed; not full authenticated marketplace acceptance. |
| Desktop/mobile, §32 | Responsive source and controlled render tests retained. | Actual authenticated browser blocked by exact initialization error below. |
| Fresh checks / documentation, §§33–36 | Tests/builds, hosted checks, report/flows/DSA/security/checklist synchronized. | Executed evidence and limitations below; no blanket all-requirements-complete claim. |

### C. Fresh automated results

All commands were run from the repository root unless a working directory is stated. Isolated .NET projects contain copied current source/project files and existing restore metadata; no secrets/configuration were copied. This avoids overwriting a running API executable. Global package caches were reused; no dependencies were installed or upgraded.

| Command / check | Actual result |
| --- | --- |
| `dotnet build tmp/forge-final-audit-20261212/isolated/apps/api/Conflumix.Api.csproj --no-restore -v minimal` | PASS, 0 warnings / 0 errors. .NET SDK 10.0.302. |
| `dotnet run --project tmp/forge-final-audit-20261212/isolated/tests/backend/TaskPublisherRules.Tests/TaskPublisherRules.Tests.csproj --no-restore` | PASS. Existing 13 task-state and proposal/decimal/range rules, plus seven new eligibility and four preference cases. Console assertion program, not an xUnit test-case count. |
| `dotnet run --project tmp/forge-final-audit-20261212/isolated/tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj --no-restore` | PASS. 13 task states × 4 assignment states × 2 role cases = 104 combinations; feedback/participant/link rules; storage tests: five path/key, two role-labelled responses, seven failure/size cases. |
| Same execution project, `--no-build -- --profile-reads` | PASS, 5 production SELECTs × 6 scopes = 30 reads. |
| Same execution project, `--no-build -- --enhancement` | PASS, 23 checks; full transaction rolled back, including dual-role coexistence/seller isolation. |
| Same execution project, `--no-build -- --constraints` | PASS, 10 rollback-safe persistence/constraint checks. |
| Same execution project, `--no-build -- --analytics` | PASS, actual restricted-role SQL → FastAPI comparison; four solver rows and five marketplace rows in this snapshot; owner and foreign scopes and filters checked. |
| Same execution project, `--no-build -- --feedback` | PASS, 9 workroom actor scopes + 12 account-tab queries. |
| Same execution project, `--no-build -- --private-storage` | PASS, 6 existing eligible workroom objects; production helper filename/MIME/signature/body checks. Secret presence checked without disclosure. |
| `dotnet run --project tmp/forge-final-audit-20261212/isolated/tests/backend/ForgeNotificationChecks/ForgeNotificationChecks.csproj --no-restore` | PASS recipient/source/duplicate integrity and four reference types. Runtime migration-history query denied with expected 42501; MCP separately verified history. |
| `npm.cmd --prefix apps/web run typecheck` | PASS after corrections. |
| `npm.cmd --prefix apps/web run lint` | PASS exit 0; 0 errors, 5 warnings, listed below. |
| `node tests/frontend/forge-pricing-regressions.cjs` | PASS, 45 assertions, including decimal rendered TaskCard and exact required negotiation boundaries. |
| `node tests/frontend/forge-studio-ui.cjs` | PASS controlled headings, four row removals, direct-logo props and file/checkbox CSS. |
| `node tests/frontend/forge-role-navigation.cjs` | PASS all four persisted-role combinations plus loading/error/incomplete profiles and controlled save/focus/logout/relogin/stale-response lifecycle. |
| `node tests/frontend/forge-acceptance-regressions.cjs` | PASS 360 navbar cases, 84 workroom permissions, 5 feedback states, 6 account feedback cases, 6 dashboard contexts, 6 Studio contexts, analytics states and mocked download boundaries. These overlap concepts and must not be added into a fictitious suite-wide total. |
| `npm.cmd run build` in `tmp/forge-candidate-f10e6f7a99814e8a99d31d86d7e85024/apps/web` | PASS after pricing corrections: compilation, TypeScript, 81 static pages, retained dynamic routes. Current `apps/web/src` has zero byte mismatches with built candidate. Temporary one-worker/cache/memory settings only; production application configuration unchanged. 2.76 GiB free checked before build. |
| `services/analytics/.venv/Scripts/python.exe -m pip check` | PASS: no broken requirements. |
| `services/analytics/.venv/Scripts/python.exe -m pytest services/analytics/tests` | PASS: 63 passed, 2 deprecation warnings (OpenTelemetry logging and Starlette/httpx TestClient). |
| `services/analytics/.venv/Scripts/python.exe tests/analytics/forge-enhancement-http.py` | PASS fresh replay: all 9 analytical endpoints 200, discovery malformed request 422, both API health endpoints 200, six private API probes 401 and six guest dashboard redirects 307. |
| `services/analytics/.venv/Scripts/python.exe tests/integration/forge_final_readonly_audit.py` | PASS, 100 assertions over 39 actual FORGE route templates (33 private), public pagination/filter/privacy, invalid token/no-token gates, CORS, public pages, guest redirects and decoded shared logo. No valid sessions or database writes. |

Installed runtime: Python **3.13.7**, FastAPI **0.165.0**, Uvicorn **0.54.0**, Pandas **3.1.1**, NumPy **2.5.5**, Matplotlib **3.11.2**, Seaborn **0.13.2**, Pytest **9.2.0**, Httpx **0.29.0**, Node **24.18.0**. Existing manifest versions were preserved.

Lint warnings retained: unused `diagnostic` in `app/auth/login/page.tsx`; ref cleanup in `account/reviews-page.tsx`; ref cleanup in `donations/resource-preview.tsx`; unused `submitted` in `seller/seller-dashboard-page.tsx`; unused `_state` in `services/listing-management.ts`. Build also reports the existing multiple-lockfile workspace warning. Unrelated warnings were not suppressed or edited.

Failed attempts, kept explicit: Windows execution policy rejected `task-discovery-smoke.ps1`; guarded later PowerShell smoke commands therefore did not run. No execution-policy bypass was used. The new Python audit exercises the actual API discovery/auth/CORS surfaces instead. An initial upload auth probe used JSON and correctly received 415; the fixture was corrected to multipart with invalid image bytes, and all proper-contract requests returned 401. This was a test-fixture correction, not a relaxed assertion. A retry encountered stopped original services; fresh audit-owned services were then started after confirming ports were free, and both complete HTTP scripts passed. No implementation defect is attributed to the original service shutdown without logs.

### D. Functional workflow and mathematical verification

The existing owner/solver/assignment identity chain is durable PostgreSQL data. Selection/confirmation uses transactions and task-first locking; accepted proposals and agreement snapshots are not frontend static data. Existing assignments remain accessible without requiring new role onboarding. Publisher and solver roles are independent extensions of the same account and do not imply TROVE/RELAY seller authorization.

For `L=2500, W=3500, U=4000`: final prices 500 and 2499 are ineligible; 2500, 3000, 3500 and 4000 are eligible; 4001 is ineligible. Preference is zero at L/U, 0.5 at 3000 and one at W. Equal-boundary cases avoid division by zero. Eligibility is separate from preference, and no worker ranking or automatic selection was introduced. UI validation now reports positive/precision/order/range errors before network submission; server `decimal` binding, validation and immutable assignment constraints remain authoritative.

Workroom start/progress/collaboration/submission/revision/completion/cancellation rules, actor permissions, feedback and file access were inspected against API source and existing records. Transaction tests prove relevant SQL constraints and scoped predicates, not a replay of every authenticated HTTP handler or a browser race. Existing backend exception handling returns conflicts for duplicate/stale transitions; actual concurrent owner/solver request interleavings remain a manual/integration acceptance item.

### E. Hosted database verification

Supabase MCP verified project URL `https://ddjwwkhvtcmuwkjjukbk.supabase.co`; `SELECT 1 AS connection_ok` succeeded. PostgreSQL **17.12**. There are **50 applied migrations**, **12 non-system schemas**, and **142 ordinary/partitioned tables across seven nonempty schemas**: app 92, ref 8, auth 27, storage 10, realtime 3, supabase_migrations 1, vault 1. Some schemas contain functions/views rather than ordinary tables.

Already-applied FORGE migrations, exactly once each:

- `20261212142134_forge_role_profiles_and_price_confirmation`
- `20261212142151_forge_direct_participant_feedback`
- `20261211084837_forge_proposal_notification_types`
- `20261211084847_forge_execution_attachment_links`

Newest overall migration is `20261212175130_be_rus_05_personal_selling_negotiation`; it was already present and was not applied by this audit. No migration was applied or reapplied here.

Snapshot: **5 tasks, 4 proposals, 3 assignments, 2 role profiles (one publisher, one solver), 1 accepted price confirmation, 4 submissions, 2 revisions, 2 completions, 7 task attachments, 50 activities and 3 published FORGE reviews**. Proposal statuses: accepted 1, completed 2, withdrawn 1. No pending confirmation or real dual-role account is currently available for live empty/pending/dual-role acceptance; controlled fixtures cover relevant logic instead.

Checked violations all zero: assignment task/proposal/owner/solver mismatch; self-assignment; assignment/task/proposal state inconsistency; duplicate assignments or open proposals; confirmation price/range/relationship mismatch; duplicate reviews or ineligible completed review pairs; missing mandatory publisher rating; unvalidated app constraints. Agreement immutability trigger is enabled. The earlier historical review-publication audit record remains present. Existing restricted-role SELECTs succeed; role/profile INSERT/UPDATE rights are limited as expected, DELETE absent on the two new tables.

Notifications: four `proposal_received` and three `proposal_selected` records persisted; no duplicate recipient/type/entity groups or invalid sources/recipients found. All four approved reference types exist. There are currently no saved rejection/withdrawal notifications to inspect; source/transaction logic and rollback checks provide the evidence for those paths, not fabricated persisted examples. Shared notification retrieval/bell/unread integration remains deferred to the lead.

For lead-only SQL Editor inspection, use read-only queries and keep identities/content private:

```sql
SELECT version, name FROM supabase_migrations.schema_migrations
WHERE name LIKE 'forge_%' ORDER BY version;
SELECT status, count(*) FROM app.task GROUP BY status;
SELECT status, count(*) FROM app.task_proposal GROUP BY status;
SELECT status, count(*) FROM app.task_assignment GROUP BY status;
SELECT role, count(*) FROM app.forge_role_profile GROUP BY role;
SELECT status, count(*) FROM app.forge_price_confirmation GROUP BY status;
SELECT status, count(*) FROM app.review WHERE mode='forge' GROUP BY status;
SELECT count(*) AS duplicate_assignments FROM (
  SELECT task_id FROM app.task_assignment GROUP BY task_id HAVING count(*)>1
) d;
```

The runtime API role is deliberately not a migration-history reader. Use existing authorized MCP/lead SQL Editor access for migration verification. Do not grant broader privileges merely to run the audit.

### F. Security and privacy findings

Verified controls: JWT issuer/audience/signature/lifetime requirements and expiration; GUID subject validation; participant/owner checks in API queries; parameterized Npgsql inputs and whitelisted SQL fragments; task-first transaction locks and unique constraints; private contact fields absent from professional/public DTOs; no runtime owner/superuser substitution; existing CORS accepts the configured local frontend and does not advertise an untrusted origin.

Browser `anon` and `authenticated` roles have **no app/ref schema USAGE and no SELECT/INSERT/UPDATE/DELETE table or column grants across the 100 app/ref tables**. No browser-reachable SECURITY DEFINER entry point in public/app/ref with both schema USAGE and EXECUTE was found. Runtime `conflumix_api_login` is not superuser and has no BYPASSRLS. Two app tables enable RLS and 90 do not; ref has eight without RLS. This architecture relies on explicit denied browser grants plus API authorization, not on a blanket claim that every private table has RLS. Existing default privileges and role membership were inspected, not changed.

`forge-profile-media`, `forge-task-attachments` and shared `product-media` are private. FORGE buckets retain 5 MiB limits and approved MIME types; six Storage INSERT/SELECT/DELETE policies scope the first path component to `auth.uid()` and the proper bucket. Existing two profile objects and seven task objects have no checked ownership/purpose/missing-object violations. Six assignment-linked workroom files were actually delivered through the production helper. Server secret presence was checked without printing its value; no key/token/private file body was copied into documentation.

Hardening observations, not silently implemented features:

- Named FORGE rate limiting is attached to workroom/feedback/analytics routes, but authoring/proposal/profile/task-attachment route groups do not consistently attach it. No global named-policy enforcement is inferred.
- Workroom upload routes set explicit 6 MiB request/form limits; profile/task uploads validate a 5 MiB file and signatures, but rely on the wider default server request limit. Streaming/resource-limit harmonization needs lead review.
- FastAPI currently binds to loopback and accepts already API-scoped payloads without independent authentication. Private production network/TLS/service identity deployment is unverified; never expose it publicly as an authenticated database API.
- The negative HTTP token is deliberately invalid/unsigned with an expired-looking claim. Its 401 does not independently prove expiration rejection for a validly signed token. Valid-session IDOR/expiry/concurrency acceptance remains open.

### G. UI and browser verification

Verified by controlled React render/source tests: final landing order and navbar rules; sidebar routes and active/query states; Studio headings; removal of the redundant personal-dashboard row; decimal compensation rendering; loading/error/empty chart structure; checkbox/file input scoping; direct shared-logo props. The fresh HTTP audit decoded the raw shared PNG successfully. These checks do not certify visual alignment, absence of horizontal overflow or Incognito behavior.

Actual browser runtime initialization failed with:

`Mcp error -32602: js: codex/sandbox-state-meta: missing field sandboxPolicy`

No sandbox restriction was bypassed. No browser cookies/tokens were extracted and no signed-in desktop/mobile acceptance is claimed. The error affects OAuth/password/Remember Me/session refresh/logout, two-account UI privacy, real onboarding and Studio switches, mobile geometry, console errors, upload/download interaction and Incognito logo acceptance. User-confirmed earlier manual acceptance remains separately labelled.

### H. Cumulative regression boundary

BE-TSM-01–08 rules, scoped queries, history, negotiation and existing private-file functionality passed the applicable fresh checks above. Public `/new-products`, `/reuse` and `/donations` surfaces returned 200; five registered TROVE analytics routes returned 200. Shared seller-profile counts were unchanged inside rollback role tests. No other marketplace business logic, shared auth, notification retrieval or dependencies were changed. These are compatibility checks, not complete authenticated TROVE/RELAY/HAVEN workflow certification.

All nine analytical POST routes returned 200 with valid contract payloads:

`/forge/discovery-summary`, `/forge/publisher-summary`, `/forge/proposal-summary`, `/forge/insights`, `/v1/trove/browse-analysis`, `/v1/trove/product-analysis`, `/v1/trove/seller-dashboard-analysis`, `/v1/trove/import-quality`, `/v1/trove/promotion-analysis`.

Real SQL comparisons exercise authorized proposal/marketplace aggregations and owner/foreign scopes. Discovery request validation preserves missing/null/empty skills for valid task identities while malformed task objects or incorrectly typed skills return 422. Empty, insufficient, failure and populated states remain distinct; no fictional analytical values were inserted. Existing assignment/completion metrics are calculated through the registered summaries/insights, not a nonexistent tenth endpoint.

### I. Defects corrected and exact audit file inventory

1. **Client pricing validation gap:** the proposal form uses `noValidate`, and publisher final-price selection is a manual action, so HTML numeric attributes did not enforce the API's amount/range rules. Old offered-mode validation could consider stale unused range input. Added an existing-contract helper and explicit validation before submission/selection, with existing inline error handling. Backend safeguards already existed and were preserved.
2. **Decimal display loss:** seven FORGE renderers used zero maximum fractional digits, rounding valid two-decimal stored amounts in the UI. A shared PKR formatter preserves up to two fractional digits without forcing `.00`. Price-review range separator copy was also corrected.

Audit production files (seven modified, one added):

- `apps/web/src/lib/forge-pricing.ts` (added)
- `apps/web/src/components/tasks/proposal-form-page.tsx`
- `apps/web/src/components/tasks/proposal-review-page.tsx`
- `apps/web/src/components/tasks/task-workroom-page.tsx`
- `apps/web/src/components/tasks/task-detail-page.tsx`
- `apps/web/src/components/tasks/task-card.tsx`
- `apps/web/src/components/tasks/proposal-detail-content.tsx`
- `apps/web/src/components/tasks/my-proposals-page.tsx`

Audit tests (two modified, two added):

- `tests/backend/TaskPublisherRules.Tests/Program.cs`
- `tests/backend/TaskExecutionRules.Tests/EnhancementDatabaseChecks.cs`
- `tests/frontend/forge-pricing-regressions.cjs` (added)
- `tests/integration/forge_final_readonly_audit.py` (added)

Audit documentation updated: this report, `docs/structure.md`, `docs/frontend-flow.md`, `docs/backend-flow.md`, `docs/DSA_IMPLEMENTATION.md`, `docs/CONFLUMIX_SECURITY.md`, `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`, `docs/data-science/IMPLEMENTATION_CHECKLIST.md` and `workflow.md`. Earlier cumulative enhancement inventories above remain historical; they are not a claim that this audit edited every listed file.

### J. Remaining limitations and acceptance tasks

**Blocked/unverified:** authenticated browser initialization; real dual-role onboarding/Studio switching and session persistence; actual publisher/solver cross-account HTTP IDOR and signed-expired-token tests; simultaneous selection/confirmation/completion HTTP races; actual viewport/Incognito/upload interaction. Existing rollback/source/controlled tests provide partial evidence, not a substitute. No failing production test was suppressed.

**Partial specification coverage:**

- DS-04 profile-skill availability/demand ratio is not wired: the marketplace API still sends `availability=null` even though declared profile `skill_ids` now exist. Counts of profiles declaring a skill are distinct from real-time available workforce; neither should be fabricated from task counts. Availability ratios remain unavailable until the approved definition is wired and verified.
- The approved TSM-09 Review Proposals per-proposal compensation comparison bar visualization was not present at the audit checkpoint. Its earlier attribution to My Proposals was incorrect. Existing status/activity/mode/confirmation charts and grouped compensation statistics/box plots are implemented; they do not represent that missing visualization.
- Task authoring currently supports remote digital work in the UI. Broader local/hybrid authoring with locality persistence is not end to end, although discovery can filter persisted locality data.
- Draft saving validates the complete task contract. Partial unfinished task drafts and optional proposal drafts are not supported (Blueprint proposal draft is conditional on support).

These are explicit coverage gaps for lead disposition, not features added under an audit-only mandate. Production deployment/private FastAPI networking and the rate/upload hardening observations above also need review. Shared notification retrieval/bell/unread display is intentionally deferred; existing generation remains intact. No separate FORGE notification center or chat was created.

### K. Handover and manual acceptance

From the repository root, first inspect ports 3000/5000/8000 and reuse healthy CONFLUMIX services. Do not terminate another developer's processes. With existing private configuration and Python environment, the existing single PowerShell startup command is:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'; npm.cmd run dev
```

Exact entry URLs:

- [FORGE landing](http://localhost:3000/tasks), [public discovery](http://localhost:3000/tasks/browse), [task authoring](http://localhost:3000/tasks/new)
- [Publisher Studio](http://localhost:3000/dashboard/tasks/publisher), [publisher profile](http://localhost:3000/dashboard/tasks/publisher/profile), [Manage Tasks](http://localhost:3000/dashboard/tasks/posted), [publisher reviews](http://localhost:3000/dashboard/tasks/publisher/reviews)
- [Solver Studio](http://localhost:3000/dashboard/tasks/solver), [solver profile](http://localhost:3000/dashboard/tasks/solver/profile), [My Proposals](http://localhost:3000/dashboard/tasks/proposals), [solver reviews](http://localhost:3000/dashboard/tasks/solver/reviews)
- [FORGE insights](http://localhost:3000/insights/tasks), [account reviews](http://localhost:3000/account/reviews), [account overview](http://localhost:3000/dashboard)
- [API health](http://localhost:5000/health), [database health](http://localhost:5000/health/db), [analytics health](http://localhost:8000/health)

Use a real task UUID obtained through the existing Manage Tasks/My Proposals links for `/tasks/{taskId}`, `/dashboard/tasks/posted/{taskId}/proposals`, `/dashboard/tasks/work/{taskId}`, `/dashboard/tasks/work/{taskId}/submit` and `/dashboard/tasks/work/{taskId}/history`. Do not use a title slug where the API requires the persisted UUID.

Manual checklist for the lead:

1. In separate normal/Incognito sessions, verify guest and no-onboarding navigation; then publisher-only, solver-only and same-account dual-role states against B. Refresh/logout/login and check no transient incorrect entries. Complete the second role intentionally and confirm immediate landing/navbar refresh and unchanged first role/seller authorization.
2. Switch Studios; check sidebar active items, Manage Tasks/My Proposals headings, absence of the redundant row, shared logo, phone-width drawer, labels, file input sizing and horizontal overflow. Check browser console/network failures rather than inferring success from HTML 200.
3. With authorized test users/data, exercise unchanged-price immediate selection and changed/range final confirmation. Verify no assignment until confirmation, duplicate/stale 409 behavior, and final immutable snapshot in SQL Editor. Avoid altering historical tasks merely to retest.
4. On an eligible assignment, verify progress/collaboration author/time/content, authorized attachment download, submission/revision history and completion feedback; refresh and reopen both participants' pages. A third account must not retrieve or mutate private records.
5. Verify real proposal charts (loading/error/empty/populated), no fabricated values, completed feedback in workroom/role reviews/account views and exclusion of unrated text from averages. Note the partial analytics items in J rather than marking them complete.
6. For concurrency or write replay, use a dedicated approved disposable fixture environment or rollback harness. Do not leave smoke-test records or mutate existing hosted participants. Shared notification display is not an acceptance gate until its lead-owned dependency is delivered.

Final service lifecycle: audit-owned web PID 16236, isolated API PID 14660 and analytics PID 7380 were stopped with Ctrl+C after verification. A subsequent elevated listener/process check found no listeners on ports 3000, 5000 or 8000 and none of those processes remaining. No unrelated process was terminated. Original developer services had exited earlier for an unestablished reason; this audit did not stop them. Restart with the command above when manual testing resumes. During successful verification, localhost 3000, 5000 and 8000 were healthy; production candidate source matched current frontend byte for byte.

The audit changed 21 source/test/documentation files: eight production frontend files, four tests and nine technical documents, all enumerated in I. Source hashes were compared with the pre-audit file baseline without Git; private DOCX hashes remain unchanged. No Git/GitHub operations, new migrations, destructive database operations, academic document edits, unauthorized features, dependency changes or credential changes were performed. Shared notification retrieval remains deferred.

### Actual FORGE route inventory (source-derived)

| HTTP method | Route template | Source |
| --- | --- | --- |
| GET | `/api/tasks/analytics/marketplace` | `TaskAnalyticsEndpoints.cs` |
| GET | `/api/tasks/analytics/proposals` | `TaskAnalyticsEndpoints.cs` |
| GET | `/api/tasks/{taskId:guid}/attachments` | `TaskAttachmentEndpoints.cs` |
| POST | `/api/tasks/{taskId:guid}/attachments` | `TaskAttachmentEndpoints.cs` |
| GET | `/api/tasks/{taskId:guid}/attachments/{attachmentId:guid}` | `TaskAttachmentEndpoints.cs` |
| DELETE | `/api/tasks/{taskId:guid}/attachments/{attachmentId:guid}` | `TaskAttachmentEndpoints.cs` |
| GET | `/api/tasks/discovery` | `TaskDiscoveryEndpoints.cs` |
| GET | `/api/tasks/discovery/analytics` | `TaskDiscoveryEndpoints.cs` |
| GET | `/api/tasks/discovery/references` | `TaskDiscoveryEndpoints.cs` |
| GET | `/api/tasks/public/{identifier}` | `TaskDiscoveryEndpoints.cs` |
| GET | `/api/tasks/categories` | `TaskEndpoints.cs` |
| GET | `/api/tasks/skills` | `TaskEndpoints.cs` |
| POST | `/api/tasks` | `TaskEndpoints.cs` |
| GET | `/api/tasks/{taskId:guid}/edit` | `TaskEndpoints.cs` |
| PUT | `/api/tasks/{taskId:guid}` | `TaskEndpoints.cs` |
| GET | `/api/tasks/{taskId:guid}/workroom` | `TaskExecutionEndpoints.cs` |
| GET | `/api/tasks/{taskId:guid}/workroom/activity` | `TaskExecutionEndpoints.cs` |
| POST | `/api/tasks/{taskId:guid}/workroom/{operation}` | `TaskExecutionEndpoints.cs` |
| GET | `/api/tasks/feedback` | `TaskExecutionEndpoints.cs` |
| POST | `/api/tasks/{taskId:guid}/proposals` | `TaskProposalEndpoints.cs` |
| POST | `/api/tasks/{taskId:guid}/proposals/{proposalId:guid}/confirm-price` | `TaskProposalEndpoints.cs` |
| GET | `/api/tasks/proposals` | `TaskProposalEndpoints.cs` |
| PATCH | `/api/tasks/proposals/{proposalId:guid}/withdraw` | `TaskProposalEndpoints.cs` |
| GET | `/api/tasks/{taskId:guid}/proposals` | `TaskProposalEndpoints.cs` |
| POST | `/api/tasks/{taskId:guid}/proposals/{proposalId:guid}/reject` | `TaskProposalEndpoints.cs` |
| POST | `/api/tasks/{taskId:guid}/proposals/{proposalId:guid}/select` | `TaskProposalEndpoints.cs` |
| GET | `/api/tasks/mine` | `TaskPublisherEndpoints.cs` |
| POST | `/api/tasks/{taskId:guid}/close` | `TaskPublisherEndpoints.cs` |
| GET | `/api/tasks/mine/analytics` | `TaskPublisherEndpoints.cs` |
| GET | `/api/tasks/{taskId:guid}/workroom/attachments` | `TaskExecutionAttachments.cs` |
| POST | `/api/tasks/{taskId:guid}/workroom/attachments` | `TaskExecutionAttachments.cs` |
| GET | `/api/tasks/{taskId:guid}/workroom/attachments/{attachmentId:guid}` | `TaskExecutionAttachments.cs` |
| DELETE | `/api/tasks/{taskId:guid}/workroom/attachments/{attachmentId:guid}` | `TaskExecutionAttachments.cs` |
| GET | `/api/tasks/profiles/me` | `ForgeProfileEndpoints.cs` |
| PUT | `/api/tasks/profiles/{role}` | `ForgeProfileEndpoints.cs` |
| POST | `/api/tasks/profiles/photo` | `ForgeProfileEndpoints.cs` |
| GET | `/api/tasks/profiles/{accountId:guid}/photo` | `ForgeProfileEndpoints.cs` |
| GET | `/api/tasks/profiles/solver/{proposalId:guid}` | `ForgeProfileEndpoints.cs` |
| GET | `/api/tasks/profiles/studio/{role}` | `ForgeProfileEndpoints.cs` |

`{operation}` expands to the existing allowed lifecycle operations; unknown operations do not create new endpoints. All GUID route identifiers must be persisted UUIDs. Public GET templates are references/categories/skills/discovery/discovery analytics/public detail; the other 33 require API authorization.

Actual FORGE frontend route adapters:

- `/tasks/[taskId]/edit`
- `/tasks/[taskId]`
- `/tasks/[taskId]/propose`
- `/tasks/browse`
- `/tasks/new`
- `/tasks`
- `/dashboard/tasks/posted/[taskId]/proposals`
- `/dashboard/tasks/posted`
- `/dashboard/tasks/proposals`
- `/dashboard/tasks/publisher`
- `/dashboard/tasks/publisher/profile`
- `/dashboard/tasks/publisher/reviews`
- `/dashboard/tasks/solver`
- `/dashboard/tasks/solver/profile`
- `/dashboard/tasks/solver/reviews`
- `/dashboard/tasks/work/[taskId]/history`
- `/dashboard/tasks/work/[taskId]`
- `/dashboard/tasks/work/[taskId]/submit`

## Pending Data Science completion - 13 December 2026

### Scope and final status

Both authorized pending requirements are **implemented and verified through SQL fixtures, live persisted SQL/FastAPI comparisons, automated response/render tests and fresh builds**. Authenticated visual/browser acceptance is not claimed. No schema migration or new business-rule decision was required. This checkpoint supersedes the two partial analytics findings in the earlier audit, without converting its other unverified items into passed tests.

**Attribution correction:** the individual compensation comparison bar chart is specified by Data Science Enhancement B.4, **TSM-09 Review Proposals**, `/dashboard/tasks/posted/[taskId]/proposals`. B.3 TSM-08 My Proposals specifies status bars and a compensation box plot; its existing analytics remain intact. The earlier audit incorrectly assigned the missing comparison chart to My Proposals.

### DS-04 recorded demand and declared-skill profiles

`TaskAnalyticsEndpoints.SkillAvailabilitySql` selects eligible solver-role records using the existing completion criteria: non-blocked account, shared name/phone/city, undeleted owned profile-avatar asset, solver introduction/WhatsApp, category and skill declarations. It does not change onboarding or mark incomplete profiles complete. Publisher-only, suspended/deleted, incomplete and invalid-photo profiles are excluded.

Reference declarations unnest `skill_ids`, join `ref.skill` and use `ref:<UUID>` keys shared with the task SQL's new `skillDeclarations` field. UUID keys prevent equal names on different reference records from merging. Custom declarations use a separate `custom:` namespace with trim, whitespace-collapse and lowercase normalization. Duplicate declarations count once per profile/skill using UNION/distinct and `count(DISTINCT user_id)`. Punctuation is preserved: C++ and C# remain different. Custom text is deliberately not inferred to be a reference skill without an authoritative mapping; custom labels explicitly say `(custom)`.

Only aggregate skill keys, labels and profile counts cross the analytical boundary. No profile UUID, author name, contact information or avatar path is returned. The authenticated existing marketplace endpoint supplies the real SQL aggregates to the existing `/forge/insights` route. Successful empty SQL results are `availability=[]`, distinct from unavailable `null`; SQL/service failures are not converted into zero profile counts. Existing supported 10,000-group/record bounds return 503 when exceeded rather than silently truncating analytics.

Python uses one distinct task per skill key and unions demand keys with declared-profile keys. For each key: `demand / eligible task cohort * 100` where cohort is positive; `demand / distinct declared profiles` only where profiles > 0. Verified absent profile keys become zero when the aggregate query succeeded; denominator zero yields null ratio, not infinity. Declared-only skills show zero task demand and a zero ratio with positive profile denominator. A missing analytical dataset remains unavailable. Existing task cohort filters and non-skill EDA formulas remain unchanged.

Scope is explicit: task demand follows selected publication-date/category/skill/status/locality filters, while profile counts describe the current platform-wide eligible solver declarations. They are not historical availability snapshots or a claim of current workforce capacity. Existing demand heatmaps remain; a grouped task-count/profile-count chart was added with axes, units, series legend, keyboard-focusable tooltip bars, full labels and exact tabular values. The original demand/profile/ratio table is preserved. Outdated no-profile-dataset copy was replaced with a declaration/capacity disclaimer.

### TSM-09 individual compensation comparison

The existing owner-scoped proposal analytics API still checks task ownership before reading rows; wrong owners receive 404 and unauthenticated callers 401. Only an authorized request carrying `taskId` sets the internal `includeComparison=true` flag. My Proposals requests do not enable it. The private FastAPI route computes `compensationComparison` from the already scoped non-draft/submitted proposal records, without a second data pipeline or database connection.

Each observation contains a stable ordinal proposal label and proposal ID, currency, fixed/hourly basis, proposal/pricing/confirmation status, plus nullable amounts: original offered, recorded requested, solver minimum/preferred/maximum, latest negotiated offer and assignment-backed agreed compensation. These are existing persisted SQL fields. An unassigned pending offer never becomes an agreed price; legacy snapshots are not inferred. Existing status, rate, statistics, box-plot and negotiation-summary formulas are unchanged.

The frontend contract validates the optional series and finite positive/null monetary values. Only task-scoped Review Proposals renders it. Separate currency/basis groups prevent incomparable historical compensation from merging; PKR task values are labelled PKR. The grouped SVG chart preserves two-decimal display, describes pending/declined/cancelled offer status, provides legends/focusable title tooltips/exact accessible tables, and scrolls horizontally on small containers. Loading, empty and service-error chart frames remain visible. My Proposals has no individual comparison chart and retains its existing summaries.

### Exact implementation files for this completion

Production:

- `apps/api/TaskAnalyticsEndpoints.cs`: eligible distinct-profile SQL, keyed task skill declarations, aggregate forwarding and owner-only comparison flag.
- `services/analytics/src/main.py`: optional internal comparison request flag on the existing endpoint.
- `services/analytics/src/forge_insights.py`: keyed skill union/ratios and per-proposal descriptive series; existing formulas retained.
- `apps/web/src/services/task-analytics-api.ts`: additive comparison and skill-key types.
- `apps/web/src/services/proposal-analytics-contract.ts`: comparison response validation.
- `apps/web/src/components/tasks/forge-grouped-bar-chart.tsx`: reused grouped SVG/table presentation for both requirements.
- `apps/web/src/components/tasks/proposal-analytics-content.tsx`: publisher-task-only monetary comparison, preserving existing charts.
- `apps/web/src/components/insights/task-marketplace-analytics.tsx`: skill comparison chart, retained table and accurate explanation.

Tests:

- `services/analytics/tests/test_forge_pending_ds.py` (new): six tests covering skill-key identity/dedup/zero/unavailable/custom union, exact/range/pending/agreed/legacy/decimal comparisons and both FastAPI contracts.
- `tests/backend/TaskExecutionRules.Tests/PendingDsDatabaseChecks.cs` (new): complete production aggregation SQL against inline read-only eligibility relations, plus real restricted-role SQL/FastAPI comparison and foreign-owner isolation.
- `tests/backend/TaskExecutionRules.Tests/Program.cs`: dispatch for `--pending-ds`.
- `tests/frontend/forge-pending-ds.cjs` (new): 41 render/contract assertions, including correct page placement, decimal/pending/agreed display, invalid responses and loading/error/empty states.

Technical documentation: this report, structure, frontend/backend flow, security document/tracker, Data Science checklist, DSA record and workflow journal. No approved academic specifications were edited.

### Fresh targeted verification

| Command / evidence | Result |
| --- | --- |
| `dotnet build tmp/forge-final-audit-20261212/isolated/apps/api/Conflumix.Api.csproj --no-restore -v minimal` | PASS: 0 warnings, 0 errors. Current API sources copied into the existing ignored isolated project; no credentials copied. |
| `dotnet run --project tmp/forge-final-audit-20261212/isolated/tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj --no-restore -- --pending-ds` | PASS: nine inline fixture profiles produce six exact expected skill-key counts. Checks duplicates, multiple skills, custom namespaces/normalization and incomplete/wrong-role/suspended/deleted/deleted-avatar exclusions. Production SQL used, no temp tables or persistent test records. |
| Same targeted SQL check, persisted data | PASS: actual restricted role `conflumix_api_login`; two live skill groups; every profile count and demand ratio matches SQL. One existing owner-scoped proposal row has all seven monetary fields compared with persisted SQL values, including decimals. Foreign task/owner query returns no rows. |
| `services/analytics/.venv/Scripts/python.exe -m pytest services/analytics/tests -q` | PASS: **69 passed**, two existing dependency deprecation warnings. All six new tests passed. |
| `node tests/frontend/forge-pending-ds.cjs` | PASS: **41 assertions**. Controlled rendering, not browser acceptance. |
| `npm.cmd --prefix apps/web run typecheck` | PASS. |
| Existing `forge-pricing-regressions.cjs`, `forge-studio-ui.cjs`, `forge-role-navigation.cjs`, `forge-acceptance-regressions.cjs` under `tests/frontend` | PASS: existing 45 pricing assertions, four-role navigation/lifecycle cases, 360 navbar cases, 84 workroom permission combinations and existing feedback/file/Studio/analytics render regressions. |
| `npm.cmd --prefix apps/web run lint` | PASS: zero errors, same five unrelated existing warnings. No warning fixes or suppression. |
| `npm.cmd run build` in existing isolated frontend candidate | PASS: compile, TypeScript, 81 generated static pages and retained dynamic routes. Current frontend source has zero byte differences from built candidate. Single-worker/cache/memory settings stay isolated. Free space checked before build: 3,070,439,424 bytes (about 2.86 GiB). Existing multiple-lockfile warning remains. |
| `services/analytics/.venv/Scripts/python.exe tests/analytics/forge-enhancement-http.py` | PASS: all nine existing analytics routes returned 200; malformed discovery 422; existing API health/database 200 and private probes/guest redirects unchanged. |
| Newly built isolated API on port 5001 | `/health` 200, `/health/db` 200; marketplace analytics and proposal analytics with/without task UUID all returned 401 without credentials. Valid-session publisher HTTP acceptance remains unverified. |
| Supabase MCP read-only postflight | 50 migrations, 5 tasks, 4 proposals, 3 assignments and 2 role profiles retained. No migration or hosted fixture writes. |

All nine unchanged route registrations were exercised: `/forge/publisher-summary`, `/forge/discovery-summary`, `/forge/insights`, `/forge/proposal-summary`, `/v1/trove/browse-analysis`, `/v1/trove/product-analysis`, `/v1/trove/seller-dashboard-analysis`, `/v1/trove/import-quality`, `/v1/trove/promotion-analysis`.

Test-fixture correction: the new frontend Node runner initially tried to parse an imported CSS file; it now uses the same CSS-module no-op approach appropriate to markup tests. Assertions were not weakened. Port 3000/5000 became occupied after the initial free-port inspection, so attempted audit starts exited with address-in-use; no existing process was terminated. The updated API was verified separately on port 5001. This is not a source regression.

### DSA, privacy and remaining limitations

SQL unnests declarations and performs set/group aggregation; approximate hash aggregation is O(D) time and O(U) distinct declaration storage, with actual costs dependent on PostgreSQL joins/plans/sorts. Python key maps and deduplication are linear scans with O(K) skill storage and sorting O(K log K); proposal series uses O(P) time/storage. Frontend grouping is O(P), chart/table generation O(P*S) for seven fixed monetary series (or two skill series). No solver ranking, predictive matching or synthetic DSA exercise was added. API ownership checks precede proposal dataset forwarding; skill responses contain aggregates only. Existing ACLs, Storage, roles and credentials were not changed.

Browser skill connection was retried and still failed with `Mcp error -32602: js: codex/sandbox-state-meta: missing field sandboxPolicy`. No actual authenticated desktop/mobile/Incognito chart verification is claimed. Valid-session cross-account HTTP and concurrent request testing remain the earlier audit limitations; source and read-only SQL isolation passed. These two DS requirements no longer have a known implementation gap under their approved contract. Broader audit items such as remote-only authoring, partial-draft behavior and shared notification retrieval are unchanged.

Manual verification URLs:

- [DS-04 recorded skill demand and declared profiles](http://localhost:3000/insights/tasks): sign in, apply a scope; verify distinct task/profile bars, declared-only skills, preserved ratio table, zero versus unavailable values and declaration disclaimer. A skill with no eligible profile must show profile count zero and unavailable ratio, not an invented worker count.
- [TSM-09 existing task proposal comparison](http://localhost:3000/dashboard/tasks/posted/38933c64-b67e-4219-921e-5443723daa19/proposals): sign in as that task's publisher. Verify actual existing proposal values and any recorded snapshots; historical missing fields remain Not recorded. Use an approved test environment for additional exact/range/pending/agreed fixtures rather than mutating the historical task.
- [Manage Tasks](http://localhost:3000/dashboard/tasks/posted): open another owned task with proposals for its corresponding scoped chart.
- [My Proposals](http://localhost:3000/dashboard/tasks/proposals): verify its existing charts remain and the publisher-only individual comparison is absent.

The developer-owned API on port 5000 was preserved. Restart that API normally to load this source before browser acceptance; the targeted new-code HTTP checks used isolated port 5001. After testing, only audit-owned analytics/isolated API processes are stopped; final ports/status recorded below.

**Readiness: READY WITH DOCUMENTED LIMITATIONS.** Both pending DS requirements are implemented and verified at the recorded automated/SQL levels. Authenticated visual acceptance and previous broader audit limitations remain open. No Git/GitHub operations, migrations, destructive database operations, hosted test records, shared authentication/onboarding/navigation/workflow/notification changes, academic-document changes or dependency installations were performed.

Final service postflight: developer-owned web port 3000 (PID 11176) and API port 5000 (PID 8796) preserved; web /tasks and API /health and /health/db returned 200. Audit-owned analytics PID 15728 and isolated API port 5001 were stopped with Ctrl+C; ports 8000 and 5001 are free. For manual chart testing, restart the existing API to load updated code and start analytics in a separate terminal with `services/analytics/.venv/Scripts/python.exe -m uvicorn src.main:app --app-dir services/analytics --host 127.0.0.1 --port 8000`. Do not start duplicate web/API services.


### Publisher-only custom required skills ? 16 December 2026

Task authoring/editing accepts free-text skills with optional verified-label suggestions, Add/Enter, chips, normalized dedupe and neutral pristine validation. Solver UI/client and complete role rows are unchanged. Approved hosted migrations 20261216070011 (private task_custom_skill + unified invoker view) and 20261216070344 (narrow inherited view writes) are aligned locally. Existing UUID/custom declarations feed read-only normalized coverage and DS-04 extraction without taxonomy/profile writes; Python response/formulas unchanged. Frontend/real-helper persistence/coverage/notification checks and 86 Python tests pass; signed-in browser acceptance remains manual. [Changes, fingerprints, security, exact tests and acceptance](../testing/FORGE_PUBLISHER_SKILLS_20261216.md).
