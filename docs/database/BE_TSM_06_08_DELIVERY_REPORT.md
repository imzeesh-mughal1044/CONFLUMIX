# FORGE BE-TSM-06–08 consolidated verification and integration report

## 2026-12-12 finalized FORGE role navigation

Marketplace actions and role management now use separate presentation policies over the unchanged persisted backend completion state. Landing order is always solver/browse then publisher/post. My Dashboard is hidden for guests, no completed role, loading or error; otherwise it includes only completed Publisher Studio then Solver Studio. No Browse/Post/Posted Tasks/My Proposals entries appear in the dropdown. Existing Studio sidebars, routes and business functionality are untouched. [Final testing criteria](../testing/FORGE_FINAL_COMPREHENSIVE_TESTING_CRITERIA.md) and [correction evidence](../testing/FORGE_FINAL_ROLE_NAVIGATION_20261212.md).

## 2026-12-12 final FORGE Studio presentation cleanup

Removed the redundant horizontal personal-dashboard row from all four production Studio render sites. Publisher task management is labelled Publisher Studio / Manage Tasks; Solver Studio / My Proposals is retained. Existing sidebar, routes, filters, API calls and charts remain. Corrected submission checkbox/file styling by excluding those input types from full-width text-field rules. A reproduced cached 256px logo optimizer response was entirely zero-filled despite HTTP 200; the existing shared logo now uses its valid original PNG directly on FORGE routes only. No business/backend/database changes. [Exact files and verification](../testing/FORGE_STUDIO_UI_CLEANUP_20261212.md).

## 2026-12-12 role-aware FORGE navigation correction

The landing hero and authenticated desktop/mobile navbar now derive their two destinations from existing persisted publisher/solver completion. New `forge-navigation-policy.ts` and `forge-navigation-state.tsx` share the backend profile projection through PublicShell; `forge-landing-actions.tsx` renders the hero/contextual CTA. Successful profile saves invalidate navigation; loading/error/session-change guards prevent incorrect role links. The navbar omits My Posted Tasks/My Proposals while existing Studio sidebars/routes retain them. No backend/database/auth implementation or analytical formula changed. See [navigation verification](../testing/FORGE_ROLE_NAVIGATION_20261212.md).

## Latest lead-approved extension ? 2026-12-12

The newest approved prompt supersedes earlier pending-only FORGE feedback and navigation-only limitations. Independent role onboarding, fixed new-task pricing, negotiated solver confirmation, persistent Studios, immutable agreement snapshots and direct participant feedback are implemented. Hosted migrations `20261212142134` and `20261212142151` applied once; original 4 tasks/3 proposals/2 assignments/1 review preserved. Existing eligible review published with one audit entry. No test fixtures remain. Previous applied FORGE migrations were not replayed.

Full consolidated enhancement report, exact file inventory, test counts, URLs, SQL instructions and acceptance limitations: [FORGE_APPROVED_ENHANCEMENT_20261212.md](FORGE_APPROVED_ENHANCEMENT_20261212.md). Production build/typecheck, 63 Python tests, restricted-role hosted checks and localhost health/HTTP regressions passed. Browser initialization failed, so both-account end-to-end desktop/mobile acceptance remains open. Notification retrieval remains Zeeshan's separate shared dependency. No Git/GitHub operations were performed.

## Lead-approved final FORGE navbar navigation - 2026-12-11

Latest scope supersedes the interrupted feedback/Account Overview request:
ONLY FORGE-specific dashboard navigation is approved. Shared review moderation
remains with Zeeshan. No review-publication endpoint or moderation system was
implemented, and no feedback/database/migration operation was performed.

Root cause: the existing PublicShell navbar had no contextual personal FORGE
entry. The attempted fix added a homepage-only bar and a second auth subscription,
which did not satisfy reuse/consistency requirements. The final fix extends the
existing PublicShell header and mobile drawer, using its existing authenticated
session. There is no new navbar, dashboard, route, auth hook or navigation component.

At desktop sizes, authenticated FORGE users see My Dashboard with My Posted Tasks
and My Proposals. On compact/tablet/mobile widths, the same two destinations are
inside the existing navigation drawer under My Dashboard. Route matching uses
/tasks or /dashboard/tasks with explicit path boundaries; similarly prefixed or
unrelated TROVE/RELAY/HAVEN routes never expose the entry. Seller access and prior
task/proposal counts are irrelevant. Nested Posted Tasks review routes retain
selected state; the existing workspace nav reuses the same link data and active
predicate. The header FORGE identity remains selected on dashboard routes.

Native details/summary provides the desktop disclosure. It closes on outside
pointer, Escape (returning focus to summary), focus leaving the control, route
change, drawer toggle and destination selection. Existing icons/tokens/typography,
44px controls, hover/current/focus styles and compact-width drawer behaviour are
reused. The scoped breakpoint adjustment prevents extra header width from hiding
mode access; all modes remain in the existing drawer. Manage/View Assignment,
workspace pages, layouts, chart components and all server authorizations remain.

Selective recovery: backed up the interrupted files under ignored
`tmp/forge-navigation-isolation-20261211/` before editing. Restored the previous
verified bytes for personal-dashboard-page, forge-feedback-content, reviews-page,
task-landing and forge.css. Removed ONLY the abandoned ForgeFeedbackSummary and
its Account Overview import/mount/copy/styles/tests. Removed the two newly created
unapproved helpers forge-feedback-overview.tsx and task-dashboard-menu.tsx; backups
remain. Existing workroom feedback, Account Reviews retrieval/pending visibility,
private file delivery, progress/collaboration and proposal charts are preserved.
The reported JSX error is resolved by removing the unfinished summary function;
the earlier verified feedback presenter is restored, not rewritten.

Final navigation source changes:
- apps/web/src/components/public/public-shell.tsx
- apps/web/src/components/tasks/task-dashboard-nav.tsx
- apps/web/src/app/public.css (navbar-scoped selectors only in this fix)
Verification: tests/frontend/forge-acceptance-regressions.cjs retains earlier
checks, removes tests for the rejected summary, and adds shared-navbar scope tests.
Recovery changes above are deliberate reversions of the interrupted operation,
not removal of earlier working functionality. Documentation updated: this report,
structure, frontend flow, security tracker and workflow. The existing staged index
hash is compared against its pre-task SHA256; no staging/commit/push/branch action.

Testing URLs and exact paths:
- [FORGE homepage](http://localhost:3000/tasks): sign in, My Dashboard > My Posted Tasks / My Proposals.
- [Posted dashboard](http://localhost:3000/dashboard/tasks/posted)
- [Proposal dashboard](http://localhost:3000/dashboard/tasks/proposals)
- [Browse](http://localhost:3000/tasks/browse): same contextual navbar.
- [Existing workroom](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6): same contextual navbar for authorized participants.
- [TROVE](http://localhost:3000/new-products), [RELAY](http://localhost:3000/reuse), [HAVEN](http://localhost:3000/donations): no FORGE My Dashboard entry.

Manual desktop: at 1440px sign in with an existing publisher or solver; open
My Dashboard, test both destinations, nested selected state, Escape, Tab/outside
click and logout. At compact widths use the existing Open navigation button and
My Dashboard group. At 390px/360px verify both links, drawer closing, focus/touch
targets and no horizontal overflow. Test an existing/new account with no task or
proposal history: both links remain available and the existing dashboard empty
states appear. No new account, activity or rating was fabricated for these tests.

Final navigation verification:
- Frontend typecheck: PASS.
- Targeted PublicShell/TaskDashboardNav ESLint: PASS, zero warnings/errors.
- Full lint: zero errors, five existing warnings (login diagnostic, account review
  request-counter cleanup, donation preview ref, seller dashboard unused variable,
  listing-management unused variable). No new navbar warning.
- Existing frontend regressions: four analytics states, 84 role/lifecycle cases,
  five workroom feedback states, six account feedback cases, Blob filename/MIME/
  content/cleanup and six error cases PASS; abandoned Overview tests removed.
- Shared workspace nav: six route/current-state/prefix-isolation cases PASS.
- PublicShell: 60 controlled React session/context/drawer cases PASS, covering
  guest/authenticated FORGE routes, nested workspace routes, other marketplaces
  and lookalike prefixes. Both links are present independently of prior activity.
- Production build: PASS exit0, TypeScript and all75 static pages; final application
  source bytes exactly match the verified export. No deployment was performed.
- Actual HTTP: /tasks200; both dashboard URLs lead anonymous requests to /auth/login
  with final200. These redirects are authentication evidence, not signed-in UI proof.
- Source recovery: prior personal dashboard, existing review presenter/reviews page,
  task landing and FORGE stylesheet match the earlier verified bytes. Both rejected
  helpers remain backed up and removed from active source. No unfinished summary JSX.
- Staged index: final SHA256 matches the captured pre-task value exactly.

Build/disk note: a transient preflight found1.69GiBfree; the shell initially
continued after the Python guard, so only the task's isolated build tree processes
were stopped. The corrected shell exits on guard failure. After transient usage
released, the actual guarded build began with3.15GiBfree and one worker/1536MiB/
cache-disabled export-only settings. Final generated isolated.next was removed
using a verified exact workspace path; exportconfig restored; final3.13GiBfree.
No original dev cache, dependencies, source, environment or recovery backup deleted.
No extra free space is currently required.

Final services: existing frontend3000 PID17968, API5000 PID14156 and analytics8000
PID9444 reused and left running. API/analytics health200, frontend/tasks200.
Temporary5106 is free; no additional app server started or stopped. The only
terminated processes belonged to the disposable canceled build. No database,
Storage, migration, secret/configuration, API, dependency, Git branch/index/history,
commit or push operation was performed by this limited navigation fix.

Documentation files changed: docs/database/BE_TSM_06_08_DELIVERY_REPORT.md,
docs/structure.md, docs/frontend-flow.md,
docs/security/SECURITY_IMPLEMENTATION_TRACKER.md and workflow.md.

Browser connector still fails before navigation with missing sandboxPolicy;
controlled React render cases are not a claim of signed-in or visual/mobile
browser acceptance. No alternative browser/cookie extraction or auth bypass.

## Final secure configuration and restart checkpoint - 2026-12-11

This checkpoint supersedes the earlier missing-key/restart-blocked statements
below. After the user ran the supplied hidden-input command and confirmed success,
the effective .NET configuration reports SecretKey configured=True. No secret
value was printed, logged, placed in process arguments, committed or returned to
the browser. The existing project and restricted database credentials are intact.

LiveStorageDatabaseChecks --private-storage passed: FOUR existing private objects
belonging to valid assignments (original task attachments and deliverable links)
were fetched through the production ForgePrivateStorage helper. Metadata filename,
MIME, byte size and independent file signatures matched. PostgreSQL access was
restricted-role READ ONLY, Storage operations GET only. No object or record was
written/deleted. This validates actual server delivery with the configured key;
it is not a claim of authenticated publisher/solver API or browser acceptance.
The fifth attachment belongs to a task without an eligible assignment and was
not fetched by this workroom verifier.

The user explicitly requested API restart. Verified API PID5192 and its exact
CONFLUMIX concurrently-k supervisor were stopped; its three application ports
were released before starting the same root command with Development environment.
The first attempt stopped at a Next.js dependency security warning, and the
supervisor stopped sibling services. Retrying the same startup succeeded. No
package, lockfile, version or auth/proxy change was made. The dependency warning
should be assessed in a separately approved security update; it did not authorize
an automatic upgrade during this task.

The actual restarted API passed ALL 33 checks again (29 smoke, three anonymous
feedback tabs, actual private attachment anonymous401). /health and /health/db
returned200, FastAPI health and four FORGE contracts200, and protected reads and
writes rejected anonymous requests401. These are real running-port5000 results,
not only the earlier temporary-port5106 checks. Current listeners:
frontend3000 PID17968, API5000 PID14156, analytics8000 reloader PID9444 (worker11516).
Frontend GET /tasks also returned200; final free space is 3.26 GiB.
Unified startup is left running as the requested persistent application restart;
temporary API5106 is stopped/free. Do not start a duplicate root command. Use
Ctrl+C in the current unified session to stop services when desired.

The completed fifth-issue UI/API changes and preceding four corrections passed
production build/TypeScript/75pages, typecheck, backend policies, 26 Python tests,
real SQL/FastAPI checks and structural/contract/DOM regressions as detailed below.
No production rebuild was repeated for secret-only configuration changes.

Remaining acceptance: browser connector still fails before navigation with
missing sandboxPolicy, so actual signed-in two-account download clicks/open-file,
progress posting/refresh, responsive chart/feedback rendering and logout/relogin
are awaiting manual confirmation. The user has been asked to test both accounts
on the restarted services. Existing review a465bd10-08c6-487e-9cd1-9a1ebd462f30
remains pending; recipient rating/comment must wait for authorized shared review
publication. This checkout has no connected shared review-publication operation;
coordinate that moderation dependency with the lead, do not manually publish a
record or build a second moderation system merely to pass acceptance. Existing
shared notification retrieval/history integration remains separately coordinated.
No fully accepted BE-TSM-06-08 or integrated-main regression claim is made.

## Resumed acceptance: received feedback and secure configuration - 2026-12-11

User requested continuing all five issues and clarified received feedback must
appear in BOTH the workroom and Account > Reviews & Feedback. Previous four
source corrections are preserved. User Secrets inspection was presence-only,
including case-insensitive flattening and actual .NET ConfigurationBuilder.
The current API project still reports Supabase:SecretKey NOT configured; no
value/credential was printed. Project URL is correct; UserSecretsId remains
358379f0-303c-4c1f-93b2-43f9d9d8cb9e. User requested the secure setup command again,
which was supplied using hidden Read-Host input and JSON stdin to dotnet. Configure
it for apps/api/Conflumix.Api.csproj, then rerun --private-storage. Do not repeat
OAuth or migrations. The old parent concurrently -k supervises all three services;
stopping only its API child would also stop the frontend/analytics. User services
were therefore preserved while corrected API5106 was used for independent tests.

**Fifth root cause and correction:** the genuine persisted review
 a465bd10-08c6-487e-9cd1-9a1ebd462f30 on completed task
 b448dfae-0597-48f2-8b10-3d5c9d619ed6 is pending, not published. Existing workroom
SQL correctly hid another author's pending rating/comment but UI supplied no
received/moderation explanation. The shared account review page was separately
an unconnected static placeholder with hardcoded zero counts and disabled copy.
The completed workroom now prominently separates Received feedback / Your
feedback, published author/time/content, own moderation status and pending-received
explanation. Submission success explains publication. The existing account page
now loads FORGE submitted/published-received/eligible-completed task tabs, real
counts, pagination, retry/loading/error/empty/focus states and stale-read guards.
Other marketplace review integrations remain explicit dependencies.

TaskFeedbackSql centralizes immutable participant-pair/task/assignment/proposal
scope. GET /api/tasks/feedback uses the existing execution mapper registration,
authentication/ProfileStore/suspension checks, restricted runtime login, FORGE
rate policy and repeatable-read count/page transaction. No new database table,
moderation endpoint or automatic publication. Pending recipient count reveals
neither rating nor comment. Workroom gate and shared auth/notification code are
unchanged; Program.cs registrations are preserved. USER-08/TSM-10 references were
read; no new USER-08 analytical visualization is specified in the DS document.

Changed files in this follow-up:
- apps/api/TaskFeedbackSql.cs (new), TaskExecutionEndpoints.cs
- apps/web/src/services/task-feedback-api.ts (new), task-execution-api.ts
- apps/web/src/components/tasks/task-feedback-panel.tsx (new), task-workroom-page.tsx
- apps/web/src/components/account/forge-feedback-content.tsx (new), reviews-page.tsx
- apps/web/src/app/public.css (scoped appended rules only)
- tests/backend/TaskExecutionRules.Tests/FeedbackDatabaseChecks.cs (new),
  LiveStorageDatabaseChecks.cs (new), Program.cs
- tests/frontend/forge-acceptance-regressions.cjs
- structure, frontend/backend flows, security tracker, DSA, DS checklist,
  BE-TSM-07 report, this report and workflow journal.

Exact additional manual URLs:
- [Received feedback](http://localhost:3000/account/reviews?tab=received)
- [Submitted feedback](http://localhost:3000/account/reviews?tab=submitted)
- [Eligible feedback tasks](http://localhost:3000/account/reviews?tab=pending)
- [Completed workroom feedback](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6#workroom-feedback)
- [Active original workroom for progress/collaboration](http://localhost:3000/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f)

Publisher: submitted tab must show own real pending feedback and its moderation
state; selected solver: received tab/workroom must show the awaiting-moderation
explanation without pending rating/comment. After publication through the approved
shared moderation workflow, refresh both pages and check published author/time/
rating/content against app.review. Do not manually change a review status to make
tests pass. Pending Requests must list only completed eligible assignments with
no own review; action opens the existing workroom feedback control, not a second
submission system. Test retry, tab/page navigation, logout/relogin and mobile.
Unrelated accounts must see neither private task feedback nor unpublished content.

Supabase inspection: app.review.id above, task_id, author_user_id, subject_user_id,
status, rating, comment, created_at; app.task_assignment joins task/proposal and
immutable participants. Keep status pending unless an authorized moderation
operation publishes it. No record or object was written/deleted by this follow-up.

Final resumed verification checkpoint:

| Check | Result |
| --- | --- |
| Isolated ASP.NET build | PASS after correcting a test-only attempt to call an internal signature helper; no API compile errors |
| Existing execution/feedback and private Storage simulated rules | PASS: 104 task/assignment/role combinations, feedback boundaries and 14 simulated Storage cases |
| Existing publisher/proposal policy suite | PASS: 13 states with/without assignment and proposal/filter checks |
| Actual production feedback SQL | PASS: 6 workroom identity scopes + 12 account tabs, pending-content privacy, count/page consistency, foreign isolation; READ ONLY |
| Actual production analytics SQL/FastAPI | PASS: 3 real solver proposals, 4 marketplace records, owner/solver/foreign/filter scopes; READ ONLY |
| Frontend structural/contract/DOM checks | PASS: 4 analytical states, 84 permissions, 5 workroom feedback states, 6 account feedback cases, download Blob/filename/MIME and 6 failure cases |
| Python analytics | 26 passed; 2 existing dependency deprecation warnings |
| Frontend typecheck | PASS after correcting a JSX fragment in the new account presenter |
| Full lint | 0 errors, 5 warnings: 4 existing and one request-sequence ref cleanup warning in account reviews; not a failed check |
| Final isolated production build | PASS exit 0; TypeScript and 75 static pages; all application source bytes match verified export |
| Corrected temporary API HTTP | 33 passed: 29 existing smoke checks, 3 account feedback anonymous denials, 1 actual attachment anonymous denial |
| Effective .NET Storage configuration | BLOCKED: SecretKey configured=False; no secret value emitted and no live Storage GET attempted |
| Authenticated/browser/manual acceptance | UNVERIFIED: browser bootstrap still fails before navigation; pending secret and approved moderation remain explicit dependencies |

The additional build was required by real fifth-issue source changes. It used
the same export-only 1536 MiB / one-worker / cache-disabled settings, with 3.20 GiB
free checked first. The task-created isolated .next output was removed after
success; source next.config and user dev output/environment were preserved.
Final free disk 2.92 GiB. No additional disk space is currently required.

Read-only hosted postflight: 4 tasks, 3 proposals, 2 assignments, 5 attachments,
1 FORGE review. Existing shared uq_review_author_context partial unique index
already prevents duplicate non-TROVE feedback per author/context; no new index or
migration is needed. The actual review still has pending status. No business,
notification, object or moderation record was inserted/updated/deleted.

Final listeners remain user frontend3000 PID7004, API5000 PID5192, analytics8000
PID576. API /health and /health/db and analytics /health returned200. Temporary
API5106 was stopped gracefully. The user API is still the original process;
restarting that child under concurrently -k would also stop its frontend/analytics
siblings, so it was not killed while key configuration is unresolved. After the
user confirms secure configuration, restart the existing unified command in its
own terminal, then rerun --private-storage and authenticated acceptance. Do not
start a duplicate API on occupied port5000.

Git branch/index and earlier staged work are preserved. New changes stay unstaged
and new files untracked for explicit inclusion in review; no commit/push/reset/
merge/stash/migration operation. Private For Agents references remain ignored.
No claim of fully accepted BE-TSM-06-08 or integrated-main regression is made.

Verification evidence and final service/build checkpoint follow below. Published
rendering is tested using React fixtures, not by publishing the user's real record.
Browser bootstrap still fails before navigation with missing sandboxPolicy; actual
signed-in workroom/account rendering and two-account downloads are unverified.

## Additional manual acceptance fixes: collaboration and downloads - 2026-12-11

This section supplements the progress/analytics correction below and supersedes
older claims that private participant file delivery was operational.

**Collaboration:** SRS 8.11 (FR-FG-154-162) requires task-associated, authorized
communication through available functionality. TSM-10 specifies lightweight
execution/progress/activity. The existing progress_note mechanism is the approved
coordination surface; there is no requirement for an independent realtime chat.
Its previously buried control is now first in the workroom, explicitly labelled
Progress updates and collaboration, and offers questions/coordination for both
participants. Recent notes and full history preserve chronological ordering,
content, author and time. Existing version/lifecycle locks and immutable
participant authorization are unchanged. No new communication schema or inbox.

**Download root causes:** DownloadAttachment reused SellerDocumentVerifier's
image-extension regex, while both FORGE uploaders create UUID/UUID keys without
extensions. Hosted read-only comparison confirms ALL FIVE current attachments
have existing private objects, valid FORGE paths and invalid seller-image paths.
Consequently the old route returned 404 before calling Storage. A separate
configuration defect would then return 503 for all downloads: Supabase:SecretKey
is absent in local User Secrets and the current environment (presence-only check;
project URL matches ddjwwkhvtcmuwkjjukbk). Uploads use the caller JWT/publishable
key, explaining their success. No missing file or corrupted database link was
found. No live authenticated download status is claimed because browser setup
fails before navigation.

**Download implementation:** dedicated FORGE path validation; uploader reads
use the existing owner SELECT policy and validated JWT; another participant uses
the server-only key only after the unchanged task/assignment gate and private
nondeleted metadata lookup. Modern sb_secret keys go in apikey, not Bearer JWT;
legacy service-role JWT format remains supported. Bounded object reads preserve
bytes, filename, MIME and extension; responses use private/no-store and nosniff.
Missing objects return 404; configuration/Storage authorization/network/timeout
failures return meaningful 503. The browser uses its existing bearer API request,
then a document-attached Blob download anchor with metadata filename and delayed
URL revocation. No secret/private object URL is exposed to the frontend. Download
errors retain the file list, and every file has an explicit Download label.

Additional changed application files:
- `apps/api/ForgePrivateStorage.cs` (new)
- `apps/api/TaskExecutionAttachments.cs`
- `apps/web/src/services/execution-file-download.ts` (new)
- `apps/web/src/services/task-execution-api.ts`
- `apps/web/src/components/tasks/task-execution-files.tsx`
- `apps/web/src/components/tasks/workroom-progress-panel.tsx`
Additional tests: `tests/backend/TaskExecutionRules.Tests/PrivateStorageChecks.cs`,
its `Program.cs`, and `tests/frontend/forge-acceptance-regressions.cjs`.
Structure, both flow docs, security tracker, DSA, BE-TSM-06/07 reports and workflow
are synchronized. The existing analytics fix/file list below remains applicable.

Final verification for all four manual corrections:

| Check | Actual result |
| --- | --- |
| ASP.NET build through isolated test project reference | PASS, no build warnings/errors |
| Existing execution/feedback policies | PASS: 13 task x 4 assignment x 2 role combinations and feedback boundaries |
| Private Storage unit regressions | PASS: 5 request/path cases, 2 role-labelled simulated file responses, 7 failure/size cases; not JWT/participant HTTP tests |
| Existing publisher/proposal policies | PASS: all 13 task states with/without assignment and proposal/filter checks |
| Frontend React/contract/DOM regressions | PASS: 4 analytics states, malformed/insufficient contracts, progress author/time/content, 84 role/lifecycle cases, download filename/MIME/bytes/cleanup and 6 error cases |
| Python analytics suite | 26 passed, 2 existing dependency deprecation warnings |
| Actual restricted-role production SQL/FastAPI comparison | PASS: solver/owner/foreign scopes and market filters; 3 solver proposals, 4 marketplace rows; READ ONLY |
| Frontend typecheck and targeted lint | PASS |
| Full ESLint | 0 errors, 4 pre-existing warnings in login diagnostic, donation preview, seller dashboard and listing-management |
| Final isolated production build | PASS exit 0, TypeScript and 75 static pages; application source bytes match working tree |
| Corrected temporary API HTTP checks | 29 smoke checks + real attachment anonymous denial = 30 passed; health/db 200, protected routes 401 |
| Browser/authenticated attachment tests | BLOCKED before browser navigation by missing sandboxPolicy; no authenticated publisher/solver download claim |

The isolated build used export-only cpus=1, webpack memory optimization/cache off
and NODE_OPTIONS 1536 MiB. Original repository next.config, user .next and Python
environment were preserved. Free space before build 3.47 GiB; generated isolated
.next removed afterward, export config restored; final free space 3.20 GiB (the
existing dev frontend also compiled during checks). No extra free space required.

Git remains feature/forge-be-tsm-06-08, tracking origin/main and behind 1.
Pre-existing staged changes are intact; these acceptance corrections remain
unstaged, with new helper/test/component files untracked for explicit review.
No stash, branch, index, commit, push, merge or migration operation was performed.
Do not commit only the prior index and omit these required new files. Neither
full BE-TSM-06-08 acceptance nor an integrated-main regression pass is claimed.

Final user-owned listeners: frontend 3000 PID7004; API5000 PID5192;
analytics8000 PID576. GET /tasks returned 200 after retry (the first 20-second
check timed out while verification was running); API /health and /health/db
and analytics /health all returned 200. Temporary API5106 was stopped gracefully;
port5106 is free. The user API remains the old process and requires a deliberate
restart to load corrected C#; no user process was terminated. Restart and secure
configuration instructions follow below.

Endpoints: GET `/api/tasks/{taskId}/workroom`, POST
`/api/tasks/{taskId}/workroom/note`, GET `/api/tasks/{taskId}/workroom/activity`,
GET/POST `/api/tasks/{taskId}/workroom/attachments`, GET/DELETE
`/api/tasks/{taskId}/workroom/attachments/{attachmentId}`; analytics GET
`/api/tasks/analytics/proposals` forwards authorized rows to FastAPI POST
`/forge/proposal-summary`. No duplicate endpoint or notification API was added.

Storage/data verification (read-only; migrations already applied, do not replay):
Use [Supabase Table Editor](https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor)
with schema app. Filter task_id to b448dfae-0597-48f2-8b10-3d5c9d619ed6.
Inspect task_activity (event_type=progress_note, detail, actor_user_id, occurred_at),
joining user_profile.user_id for display_name. Four existing nonempty notes were
verified across assignments; do not alter them merely to populate charts.
For files, task_attachment.asset_id joins uploaded_asset.id; inspect task_id,
assignment_id, submission_id, bucket, object_path, original_filename, mime_type,
byte_size, visibility=private and deleted_at IS NULL. Cross-check storage.objects
by bucket_id/name. Bucket forge-task-attachments remains private with 5242880-byte
limit; all five existing object links resolve. Two actual submission attachment
rows are 59a5794b-313b-4319-a955-a35d0b553f0b and
5e830a02-3c03-4a92-aafd-7b4fdc465312; original authoring row on this task is
00030c88-68a5-43f7-851a-faf480eec7c6. No test record/object was inserted/deleted.

Separate-account manual acceptance after restarting the old API:
1. Solver: open [active workroom](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6).
   On an eligible active assignment post an update/question, then refresh. Check
   saved text/author/time in the panel and [Work History](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6/history).
2. Publisher in a separate session: open the same room, verify that update, reply,
   refresh both sessions and verify the reply persists. Logout/relogin and reopen.
3. Each participant: download an original authoring attachment and both existing
   deliverable attachments, verify original filename/PDF MIME/byte size and that
   files open. Upload one approved small test file and check own/cross-participant
   downloads, refresh, and submitted-file retention. Do not duplicate a real
   submission or remove someone else's stored files for testing.
4. Unrelated account: same room/file IDs must return 404/403; anonymous requests
   401. Changing task/assignment/attachment IDs must never disclose private bytes.
5. Solver: open [My Proposals](http://localhost:3000/dashboard/tasks/proposals).
   Verify status bars, UTC-week activity and comparable-compensation box structure
   against actual scoped records. Verify loading/retry/service-error (not zero),
   empty/insufficient states, desktop/mobile and no horizontal overflow.
6. Check [Submit Work](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6/submit)
   remains available only for its approved role/lifecycle. Complete terminal
   revision/completion/feedback tests only on an approved disposable test task.

Remaining blockers: cross-participant delivery requires the approved server-only
Storage key configured locally; do not paste it into chat, NEXT_PUBLIC, source or
shell history. The browser connector still fails before a page opens with
`missing field sandboxPolicy`; authenticated publisher/solver/BOLA and actual
rendered desktop/mobile acceptance are NOT verified. No OAuth retry is needed.
Shared notification retrieval/history compatibility remains a coordinated lead
dependency documented below; existing persisted notifications are untouched.
BE-TSM-06-08 is not declared fully accepted.

Secure local setup, only after the lead supplies the approved project's server
key through the existing secure channel. Run at repository root; the prompt hides
input, JSON travels through stdin rather than process arguments, and existing
User Secrets are merged. This is a development-machine secret store, not a
production vault. Do not use the database password, anon/publishable key or OAuth
token here. No key was obtained or configured by the agent.

```powershell
$forgeStorageKey = Read-Host 'Approved Supabase server secret key' -AsSecureString
try {
    $forgeCredential = [System.Net.NetworkCredential]::new('', $forgeStorageKey)
    @{ 'Supabase:SecretKey' = $forgeCredential.Password } | ConvertTo-Json -Compress | dotnet user-secrets set --project apps/api
} finally {
    Remove-Variable forgeCredential, forgeStorageKey -ErrorAction SilentlyContinue
}
```

After configuration, stop the existing unified dev command with Ctrl+C in its
own terminal and restart from root (the old API does not hot-reload C# changes):

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'; npm.cmd run dev
```

Do not start another copy while ports 3000/5000/8000 are occupied. Verify
[API health](http://localhost:5000/health),
[database health](http://localhost:5000/health/db) and
[analytics health](http://localhost:8000/health), then the separate-account checks
above. Secret configuration does not grant a browser direct Storage access.

## Manual acceptance corrections — 2026-12-11

These latest corrections are working-tree changes over the preserved staged
candidate. The index was not reset or overwritten. Both hosted migrations remain
applied; this follow-up performs no migration, schema or business-record writes.

**Progress control root cause:** the existing note form/files were below the
full scope, requirements and submission history in the main column, while the
visible status/action area exposed only status/history/deliverable actions.
There was no direct progress/files entry in that area, and eligibility reused
generic task-only readOnly logic instead of the persisted assignment status.
Moved progress and files to the beginning of the workroom main column, added
status-panel anchors, explicit active-participant permissions and a recent-update
preview with escaped content, author and timestamp. Terminal/ineligible rooms
retain recorded updates with a clear explanation. Start Work, Submit Work,
revision/completion/feedback and the full activity timeline remain intact.

The backend note transaction was already implemented and persists progress_note
in app.task_activity under the immutable owner/selected-solver gate, task lock
and displayed version. Read-only inspection confirms four genuine stored notes
with content, author names and participant actors. Examples: note
5cab5340-38d5-497c-9c1a-8ae14c868850 on task
b448dfae-0597-48f2-8b10-3d5c9d619ed6 (2026-12-11T12:59:24.552366Z), and
96570956-c409-48e3-b324-4a9a4ea71b03 on the original task. These are user-created
records, not test fixtures; no note was inserted by this fix.

**Analytics root cause:** the actual authenticated page showed the API's generic
unexpected-server-error message. C# raw multiline string concatenation removed
the final newline before appending a predicate, producing ANDp.solver_user_id
in the proposal query and WHEREt.published_at in marketplace analytics. The
malformed proposal SQL reproduced PostgreSQL 42601 at ANDp. The previous anonymous
401 checks never executed those protected SQL statements. Fixed both queries by
interpolating only server-built predicate fragments inside complete SQL literals;
all client values remain parameters. The new read-only integration check invokes
the same production SQL builders, checks solver/owner/foreign scopes and filters,
then validates the actual scoped result through FastAPI. It passed with three
solver proposals and four published marketplace tasks at the test checkpoint.

The proposal panel now waits for the existing session check, aborts stale reads,
supports retry/refresh/focus refresh and validates the response contract. Its
chart presenter is independent of the publisher page, with intrinsic SVG sizes
and FORGE-scoped responsive grid styling. Loading/error/empty/populated states
retain status, weekly-activity and compensation chart frames with axes/labels.
Errors are not represented as zero proposals. Missing/insufficient comparable
compensation remains explicit; no analytical values are invented. Publisher
chart imports remain compatible through the preserved Chart re-export.

Changed application files: apps/api/TaskAnalyticsEndpoints.cs;
apps/web/src/app/forge.css; apps/web/src/types/tasks.ts;
apps/web/src/services/task-execution-api.ts, task-workroom-permissions.ts,
task-analytics-api.ts, proposal-analytics-contract.ts;
apps/web/src/components/tasks/task-workroom-page.tsx, workroom-progress-panel.tsx,
my-proposals-page.tsx, proposal-analytics-panel.tsx, proposal-analytics-content.tsx,
forge-count-chart.tsx, forge-statistics.tsx and posted-tasks-page.tsx.
Verification additions: tests/frontend/forge-acceptance-regressions.cjs,
tests/backend/TaskExecutionRules.Tests/AnalyticsDatabaseChecks.cs and Program.cs.
Relevant structure/flow/security/DSA/Data Science/group reports and workflow are
updated. No shared auth, notification code or unrelated marketplace changed.

Checks so far: frontend typecheck and targeted lint passed; 26 Python tests
passed (two pre-existing dependency deprecations); existing execution and
publisher/proposal backend suites passed. The initial sandbox restore attempt
was network-blocked; rerun with approved network access passed. React structural
tests pass for four analytics states, malformed data, author/time/content and
84 role/lifecycle combinations. The existing 29 HTTP smoke checks passed on the
user's running services, but that old API process needs restart to load the SQL
fix. Production verification and final source checks are recorded in workflow.
Browser automation still fails before opening a page (missing sandboxPolicy
metadata); markup checks are not a claim of rendered desktop/mobile acceptance.

Manual retest after restarting the existing API (plain dotnet run has no hot
reload; the agent preserves the user's running processes):

Final technical checkpoint for these corrections: production build exit 0,
TypeScript pass, full lint zero errors/four pre-existing warnings, 26 Python
tests pass, backend policy suites pass, read-only actual production SQL/FastAPI
regression pass, and all 29 smoke checks pass against corrected temporary API
5106. Four-state markup/contract and 84-role/lifecycle checks pass, including
sufficient and insufficient box data. The final isolated build used one worker,
1536 MiB heap and memory optimization/no disposable cache; real repository build
config and user services were preserved. Actual rendered/mobile and authenticated
post-restart results remain pending; no migration or record write was performed.

1. Restart the existing root development command with Development environment,
   then open [My Proposals](http://localhost:3000/dashboard/tasks/proposals) as
   the solver. Expect HTTP 200 for /api/tasks/analytics/proposals, recorded KPI
   values, status bars, weekly activity and a compensation box or its explicit
   insufficient-data explanation. Retry analytics must recover from a stopped/
   restarted analytical service. Verify no zero-data copy appears on failure.
2. Open the active [Data Entry workroom](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6).
   Assignment 0cb267a3-1896-4e00-812b-e2ef551a608d is active and task in_progress.
   The Progress updates form/files now appear before the long scope text; the
   status card links directly to them. Submit a short solver note, refresh,
   close/reopen, then sign in as publisher separately and verify the same content,
   author and timestamp. Do not alter the assignment just to expose controls.
3. Open [Work History](http://localhost:3000/dashboard/tasks/work/b448dfae-0597-48f2-8b10-3d5c9d619ed6/history)
   and confirm the note remains in the full timeline. Verify private file controls
   on an active assignment and retained read-only history/files after completion.
   An unrelated account must not read/write the room or files.
4. Test the analytics page at desktop width and around 390px mobile width. All
   frames must remain visible without page overflow. The grid switches to one
   column at 700px. Check keyboard focus, retry and the ineligible-workroom copy.

Database inspection: in the [Supabase Table Editor](https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor)
choose app.task_activity and filter task_id=b448dfae-0597-48f2-8b10-3d5c9d619ed6,
event_type=progress_note. Inspect id/detail/actor_user_id/occurred_at; join actor
to app.user_profile.user_id. app.task_assignment must retain that task's owner/
solver relationship. Files remain in app.task_attachment/app.uploaded_asset and
the existing private bucket. Proposal analytics reads app.task_proposal scoped
to the authenticated solver, app.task budget basis and app.task_assignment; it
does not write chart totals to a separate table. No migration reapply is needed.

2026-12-11. This is a candidate handoff with explicit acceptance blockers, not a declaration of completed hosted delivery. Detailed evidence: [06](BE_TSM_06_VERIFICATION.md), [07](BE_TSM_07_VERIFICATION.md), [08](BE_TSM_08_VERIFICATION.md), [notifications](BE_TSM_04_05_NOTIFICATION_VERIFICATION.md), [workflow](../../workflow.md).

## 1. Implementation status

| Group | Implemented | Verified | Pending |
| --- | --- | --- | --- |
| BE-TSM-06 / TSM-10 | Assignment-based workroom, participant access, progress notes, private attachments, paged activity | Compilation, policy tests, anonymous API boundaries, hosted migrations and restricted-role rollback integrity checks | Actual authorized writes/files and rendered browser acceptance |
| BE-TSM-07 / TSM-11–12 | Versioned submissions, revision/resubmission, owner completion, cancellation, shared feedback, retained history | Compilation, lifecycle policy tests, shared review bounds, deployed relational constraints tested | Authenticated end-to-end transactions, concurrency/fault injection, persisted result IDs |
| BE-TSM-08 / DS-04 and associated TSM pages | Scoped SQL inputs, private Python calculations, React statistical displays | 26 analytical tests, existing discovery/API integration, production compilation | Authorized new cohort requests, chart rendering, maintained shared profile-skill availability |

The candidate remains on `feature/forge-be-tsm-06-08`, based on `6dfc4e2` (merged BE-TSM-04–05). Remote reference inspection found newer approved main `d0819f3` (PR #18). No merge, rebase, reset, commit, push or deployment was performed. Successful prior isolated builds used the candidate baseline, not the new main. Actual merged-main verification is pending project-lead integration.

## 2. Changed files and purposes

Paths are relative to repository root. This inventories the candidate against its baseline, including final corrections. Required source, actual hosted-version migrations, tests and reports are included in the staged candidate; no unstaged changes remained at final verification. No commit or push was performed. Review the cumulative staged diff before any lead-controlled commit.

| Area | Exact files | Purpose |
| --- | --- | --- |
| API registration | `apps/api/Program.cs` | Preserve prior mappers, register execution/analytics and rate policy; safe transient database response |
| Execution | `apps/api/TaskExecutionEndpoints.cs`, `TaskExecutionRules.cs`, `TaskExecutionAttachments.cs` | Participant gates, locked lifecycle transactions, history, shared feedback and private files |
| Existing attachment boundary | `apps/api/TaskAttachmentEndpoints.cs` | Reuse existing content-signature validation |
| Analytics/summary | `apps/api/TaskAnalyticsEndpoints.cs`, `TaskProposalEndpoints.cs` | Authorized data projections and filter/page-independent proposal summary |
| Workroom UI | `apps/web/src/components/tasks/task-workroom-page.tsx`, `submit-work-page.tsx`, `task-history-page.tsx`, `task-execution-history.tsx`, `task-execution-files.tsx` | Replace local execution reads/actions with real API; retain layouts and history |
| Operational UI/analysis | `apps/web/src/components/tasks/my-proposals-page.tsx`, `posted-tasks-page.tsx`, `proposal-review-page.tsx`, `proposal-analytics-panel.tsx`, `forge-statistics.tsx` | Persisted summaries, assignment navigation, shared statistical displays |
| Insights | `apps/web/src/app/insights/tasks/page.tsx`, `apps/web/src/components/insights/task-marketplace-analytics.tsx` | Actual filtered analytical route |
| Frontend boundaries | `apps/web/src/services/task-api.ts`, `task-execution-api.ts`, `task-analytics-api.ts`; `apps/web/src/types/tasks.ts` | Typed authenticated requests, snapshot/action mapping and error states |
| Styling | `apps/web/src/app/forge.css` | Scoped responsive additions; existing global/public imports retained |
| Python | `services/analytics/src/main.py`, `forge_insights.py` | Preserve existing routers, restore discovery, add bounded FORGE summaries |
| Python verification | `services/analytics/tests/test_forge_insights.py`, `test_forge_routes.py`, `services/analytics/pytest.ini` | Analytical contract/quality checks; reliable source imports |
| Deployed schema | `supabase/migrations/20261211084847_forge_execution_attachment_links.sql`, `20261211084837_forge_proposal_notification_types.sql` | Additive execution relationships/indexes and two controlled notice types; recorded hosted, no new runtime grant |
| Backend/integration verification | `tests/backend/TaskExecutionRules.Tests/TaskExecutionRules.Tests.csproj`, `Program.cs`, `ExecutionDatabaseInspection.cs`; `tests/backend/ForgeNotificationChecks/Program.cs`; `tests/integration/be_tsm_06_08_smoke.ps1`, `forge_execution_constraints.sql` | Policy/feedback boundaries, hosted preflight, rollback-only actual-role constraint tests, name-based migration lookup and 200/401 smoke matrix |
| Group reports | `docs/database/BE_TSM_06_VERIFICATION.md`, `BE_TSM_07_VERIFICATION.md`, `BE_TSM_08_VERIFICATION.md`, `BE_TSM_04_05_NOTIFICATION_VERIFICATION.md`, `BE_TSM_06_08_DELIVERY_REPORT.md` | Contracts, evidence, preflight, limitations and integration instructions |
| Authoritative documentation | `CONTEXT.md`, `workflow.md`, `docs/structure.md`, `docs/frontend-flow.md`, `docs/backend-flow.md`, `docs/DSA_IMPLEMENTATION.md`, `docs/data-science/IMPLEMENTATION_CHECKLIST.md`, `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`, `docs/DEVELOPMENT.md`, `services/analytics/README.md` | Current implementation, academic/security evidence and reproducible setup |

Original baseline `20261209120000_forge_proposal_notification_types.sql` and unexecuted execution candidate `20261210150000` were absent from hosted history. After authorized MCP deployment, both local files were renamed to the returned hosted versions above. Their deletions/renames and new files are included together in the staged candidate for lead review. Earlier statements calling the proposal SQL untracked/not deployed are historical. Private references, credentials, `.venv` and build artifacts remain excluded.

## 3–4. Routes and exact testing URLs

Use the current source API and existing shared authentication. These are testing destinations, not claims of authenticated acceptance. The execution migration is now deployed; use the candidate API source and the existing assignment without recreating it.

| Purpose | Clickable URL |
| --- | --- |
| FORGE landing | [localhost:3000/tasks](http://localhost:3000/tasks) |
| Search/filter/browse | [Browse tasks](http://localhost:3000/tasks/browse) |
| Author a controlled test task | [Post task](http://localhost:3000/tasks/new) |
| Existing selected task | [Task detail](http://localhost:3000/tasks/d8259d74-df89-4764-bb35-75e852f4744f) |
| Publisher dashboard / TSM-07 | [My Posted Tasks](http://localhost:3000/dashboard/tasks/posted) |
| Owner review / TSM-09 | [Existing task proposals](http://localhost:3000/dashboard/tasks/posted/d8259d74-df89-4764-bb35-75e852f4744f/proposals) |
| Solver tracking / TSM-08 | [My Proposals](http://localhost:3000/dashboard/tasks/proposals) |
| Workroom / TSM-10 | [Existing workroom](http://localhost:3000/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f) |
| Deliverable / TSM-11 | [Submit work](http://localhost:3000/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f/submit) |
| History / TSM-12 | [Execution history](http://localhost:3000/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f/history) |
| Marketplace analysis / DS-04 | [FORGE insights](http://localhost:3000/insights/tasks) |
| Shared notifications | [Saved notifications](http://localhost:3000/account/notifications) |
| Shared login | [Sign in](http://localhost:3000/auth/login) |
| API health | [Health](http://localhost:5000/health), [database health](http://localhost:5000/health/db) |
| Private analytical service health | [FastAPI health](http://127.0.0.1:8000/health) |

Existing UUID routes are supported; normal discovery links retain the persisted task slug. Assignment navigation uses the **task UUID**, not the assignment or proposal UUID. Do not submit a new proposal on an already assigned task merely to test navigation.

## 5. Backend endpoint inventory

Execution prefix `/api/tasks/{taskId:guid}/workroom`: GET snapshot; GET `/activity?before={timestamp}&beforeId={uuid}`; POST `/start`, `/note`, `/submit`, `/revision`, `/complete`, `/cancel`, `/review`; GET/POST `/attachments`; GET/DELETE `/attachments/{attachmentId:guid}`. Mutation JSON includes the displayed `version`; detailed payloads are in group reports. File POST is bounded multipart.

Analytics: authenticated GET `/api/tasks/analytics/marketplace` (date/category/skill/status/locality filters), GET `/api/tasks/analytics/proposals` (current solver, or publisher-owned `taskId`). Existing GET `/api/tasks/mine/analytics` and `/api/tasks/discovery/analytics` remain registered.

Private FastAPI POST routes: `/forge/publisher-summary`, `/forge/discovery-summary`, `/forge/insights`, `/forge/proposal-summary`. Preserve all `/v1/trove/*` routers; the candidate has no direct browser-to-Python or privileged browser-to-database path.

Existing proposal POST/list/withdraw/reject/select routes and task create/edit/discovery/publisher routes remain registered. Shared notification endpoints are **upstream source**, not registered in this candidate; see section 11.

## 6. Migrations and deployment

OAuth login and server restart succeeded: `get_project_url`, `list_migrations`, SQL and migration tools now work against `ddjwwkhvtcmuwkjjukbk`. The former startup refresh failure is resolved. Management MCP, not the runtime connection, was used for approved deployment. The API remains on `conflumix_api_login`, without superuser/BYPASSRLS or added privileges. That restricted role still receives `42501` for migration history/Storage catalog; this is separate from management connectivity.

Full hosted history showed neither pending FORGE name/version, and schema inspection showed neither effect. Applied once each through MCP: `20261211084837` proposal notification types and `20261211084847` execution links. Postflight confirms both recorded versions, both codes, all three columns, ten validated constraints and three indexes. Local filenames now match the MCP-assigned timestamps. Name-based local/hosted comparison finds no local-only migration. Seven hosted TROVE migrations are absent from this older checkout; an unrelated seller-storage migration has local timestamp `20261206070000` versus hosted `20261206065757`. These pre-existing differences were documented and left untouched; no blanket push or history repair occurred.

Preflight inspected project identity, full history, actual columns, constraints/indexes, ownership/default privileges and the private bucket/policies; no collision or relationship mismatch existed. No local PostgreSQL/Docker test environment was available, and no paid development branch was created. Exact SQL was reviewed against hosted catalog/data before transactional apply; post-deployment integrity was tested under the actual restricted role with ten rollback-only checks. This is not a claim of pre-deployment execution in separate staging. Future runs must do postflight only when history/schema match; investigate drift with a reviewed forward migration instead of replay. No reset, runtime owner substitution, privilege expansion, history repair or destructive backfill occurred.

Execution migration adds nullable `task_submission.revision_id`, `task_attachment.assignment_id/submission_id`, composite same-task FKs, uniqueness for version/revision links and activity/file indexes. Preflight found the required attachment UPDATE privilege already present, so the draft grant was removed before apply. Existing rows, private bucket and owner policies are retained. Do not replay this recorded migration.

## 7. Supabase verification instructions

Open [project Table Editor](https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor). Choose schema **app**, then use UUID filters rather than display names. [SQL Editor](https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/sql/new) is for authorized read-only inspection; deployment follows section 6.

| Table | Filter/relationships and columns |
| --- | --- |
| `app_user`, `user_profile` | Map authenticated `auth.users.id` through `app_user.auth_user_id`; `user_profile.user_id=app_user.id`. Existing owner `a74e0f4d-b28f-43a4-bf30-7eebc2461f64`; solver `7edeca35-128b-401f-a2c6-92ea3259e8d9`. Both Auth-linked profiles exist; current app status is pending. |
| `task` | `id=d8259d74-df89-4764-bb35-75e852f4744f`; owner above, status solver_selected; inspect version/published_at/updated_at. |
| `task_proposal` | `id=2834bcaf-54a5-4e35-9145-58c86bf63931`; same task and solver, status accepted. |
| `task_assignment` | `id=ce551b4e-74cc-471d-871f-f70757fd14d4`; task/proposal/owner/solver match, status active. Exactly one assignment per task. |
| `task_activity` | Filter task_id; inspect id/event_type/actor_user_id/detail/occurred_at; chronology uses occurred_at plus id. Notes are persisted here. |
| `task_submission` | Filter task_id; assignment_id must match; inspect id/version/submitted_by/message/deliverable_description/completion_notes/links/status/submitted_at and candidate revision_id. |
| `task_revision` | Filter task_id; submission_id references reviewed deliverable; inspect id/requested_by/instructions/requested_at/resolved_at. Revised submission must reference this request. |
| `task_completion` | Filter task_id; assignment_id and confirmed_by match; outcome completed/cancelled; completed_at is actual timestamp. |
| `review` | Filter mode=forge, task_id; author/subject are opposite participants; rating/comment/status/created_at. Shared maximum comment length is 2000. Pending feedback is not published reputation. |
| `task_attachment`, `uploaded_asset` | Filter task_id; join asset_id to uploaded_asset.id. After migration check assignment_id/submission_id. Asset owner/purpose/bucket/object_path/MIME/size/visibility/deleted_at provide private evidence. |
| `notification` | Filter recipient_user_id; inspect id/type_code/entity_type/entity_id/deep_link/read_at/created_at plus hosted mode/dedupe_key. Never infer delivery merely from task status. |

Storage: **Storage → forge-task-attachments**, private. Object path convention is `<authenticated Auth UUID>/<asset UUID>`. No object was uploaded in this verification, so there is no new real object path to report. Never make the bucket public. Real submission/revision/completion/review IDs must be collected after authorized acceptance; none are fabricated here.

Persisted notifications reverified: `proposal_received=2` (two unread), `proposal_selected=1` (one unread), duplicate groups=0, invalid source/recipient rows=0. Exact historical IDs are in the notification report. The withdrawn proposal `7e85a059-6076-4489-84d2-7868ed3e4ef0` has no saved withdrawal notice; it must not be represented as an existing notification.

Read-only constraint inspection found existing assignment/proposal/completion uniqueness and submission task/version uniqueness validated; cross-record mismatch, duplicate assignment task, missing participant account and missing participant profile counts are all zero. This proves existing compatibility checks, not successful application of the candidate FK changes.

Analytics is calculated dynamically, not inserted into an analytics table. SQL sources are task publication/status/budget/category/skills, proposal counts/submitted_at, assignment identity and actual completed outcomes/completed_at; proposal analysis additionally uses authorized proposed compensation and status. Python computes summaries; React renders them. Profile-skill availability has no maintained source (`app.user_skill` absent).

## 8. DSA evidence

[DSA implementation](../DSA_IMPLEMENTATION.md) records exact methods, pseudocode and assumptions. Fixed allowed-state HashSet: expected O(1) membership, fixed space. Bounded link traversal: O(L×U), L≤5/U≤2048. Feedback validation: O(C) trim/length worst case and bounded comment input. Attachment duplicate detection uses a HashSet through Distinct: expected O(F) time/space, F≤10. Task/assignment locks and uniqueness are transaction integrity controls, not classical DSA.

Activity uses indexed timestamp/UUID keyset retrieval, approximately O(log A+k) with suitable plan and k≤201; API page space O(k). Renderer ordering is O(V log V)/O(V), submissions O(S log S), revisions O(R log R). Analytics groups/deduplicates scoped rows and sorts statistical samples, typically O(N log N)/O(N), with explicit row/cell limits. No artificial tree/graph/queue or solver-ranking algorithm was introduced. Hosted pagination/concurrency tests remain pending.

## 9. Data Science traceability

| Approved page | Present implementation | Limitation |
| --- | --- | --- |
| TSM-02 browse | Separate currency/basis budgets, distribution summaries, skill/category frequencies | Public filtered cohort; no proposed-price-as-paid claims |
| TSM-07 publisher | Proposal mean/median/min/max/range/population SD; receipt/selection/completion/expiry rates; completion quantiles; status, two histograms, weekly charts | Existing owner gateway retained; final authorized/rendered acceptance pending |
| TSM-08 solver proposals | Distinct submitted count; accepted/rejected decided denominator; pending share; comparable compensation stats/box plots; status and weekly charts | Pending/withdrawn excluded from decided denominator; completed acceptance retained |
| TSM-09 owner review | Owned-task compensation/range/quantiles/status/week summaries | No solver score/ranking/recommendation |
| DS-04 marketplace | Task/category/skill/status/time/outcome summaries, mean/median/variance/SD/quartiles/IQR/percentiles/skewness, histograms, KDE, category boxes, scatter, pair counts/correlation and multivariate matrices | Box n≥4; KDE n≥3/distinct≥2; Pearson≥3 valid pairs/variable columns. Missing inputs stay null/unavailable; IQR outliers retained |
| TSM-10–12 | Actual task/assignment/activity/submission/revision/completion events provide metric inputs | No separately approved chart module invented for deliverable/history pages |

The shared skill-profile availability ratio remains blocked, never inferred from proposals. Live persisted-data comparison through FastAPI matched SQL: 4 published tasks, mean proposal count 0.5, 2 existing solver proposals, 1 decided/accepted proposal, acceptance rate 100%, completed-task rate 0%. Availability correctly reports unavailable. This verifies calculations/service contracts over actual records, not authenticated analytical gateway access or rendered charts. Zero, empty, insufficient, unauthorized and service failure have distinct representations; no fake persisted data is introduced. Definitions are in [08](BE_TSM_08_VERIFICATION.md).

## 10. Security and authorization evidence

Shared JWT/ProfileStore identity and restricted API role are retained. Server derives participant/subject/assignment IDs; all values are parameterized; task/assignment locks plus displayed versions protect transitions. Private attachment size/signature/MIME/extension/path checks and participant-gated delivery reuse existing Storage. Feedback remains pending moderation with own-pending/other-published visibility. Analytics carries no credentials to Python and has bounded authorized inputs. Browser database roles lack app schema/private execution-table access.

Policy matrices and anonymous HTTP 401 boundaries passed. Actual publisher/solver/unrelated-user BOLA, cross-account file retrieval/mark-read, stale concurrent requests and rollback fault injection are **not yet verified**. No forged tokens, auth bypass, owner-role runtime connection, password reset or account recreation was used. The hosted shared comment bound exposed a real candidate mismatch; API/form now enforce 2000 with boundary tests, preserving schema.

## 11. Notification integration, including historical records

Fresh remote inspection found shared `apps/api/NotificationEndpoints.cs`, frontend `trove-commerce-api.ts`, notification-page integration and header unread integration in `d0819f3`. These supersede the earlier claim that no shared implementation exists anywhere; they are not yet integrated into this older candidate checkout.

Two source-level defects require coordinated integration: main's Program has no call to `MapNotificationEndpoints` (the only occurrence is the mapper declaration), and List filters `mode=@mode` while legacy FORGE writers omit the now-hosted nullable mode column. Existing null-mode notices are returned as account in unfiltered reads and disappear from the forge filter. Preserve all records: infer effective FORGE mode from recognized existing task entities/types in the shared read/filter, or agree a narrowly verified compatibility migration; do not fabricate missing events. Verify future FORGE events use correct shared mode/deduplication semantics. Keep existing receipt/selection records readable without recreating users or assignments.

Upstream notification Resolve requires active accounts. Both existing assignment participants are currently pending. Preserve upstream ProfileStore's pending-to-active synchronization during lead integration, while retaining suspended/deleted enforcement; do not manually activate unrelated accounts. Otherwise authenticated notification retrieval may return 401 even after route registration.

Shared routes to wire/test are GET `/api/notifications`, GET `/unread-count`, POST `/{id}/read`, POST `/read-all`, scoped by immutable recipient ID. Preserve the shared UI and server authorization; do not build another FORGE inbox. Rejection/withdrawal reference types are now deployed and the stored-recipient/duplicate/reference verifier passes. No missing historical notice was fabricated or backfilled. New lifecycle notices are transactional with version/source identities; actual event-write/deduplication and authenticated retrieval tests remain pending. Handoff is documented; no external message to Zeeshan was sent.

## 12–15. Cumulative regression, shared compatibility and technical checks

| Group/check | Actual evidence | Outstanding acceptance |
| --- | --- | --- |
| BE-TSM-01 | Existing category/skill routes, source registrations, schema/record reads and compilation | Authenticated task create/edit/attachments and refresh |
| BE-TSM-02 | Publisher lifecycle rules across 13 states, original analytics router/tests preserved; assignment display route source | Owner dashboard counts/filter/close and persisted SQL comparison |
| BE-TSM-03 | Discovery/references/analytics HTTP 200; production landing/browse/existing-detail HTTP 200 | Rendered search/filter/sort, slug navigation and mobile layout |
| BE-TSM-04 | Proposal policy/filter tests, full-scope status summary, existing withdrawn record and stored receipt notice | Authenticated submit/withdraw/duplicate and solver isolation |
| BE-TSM-05 | Existing accepted proposal/active assignment relationships; zero mismatch/duplicate groups | New selection/rejection races, transaction rollback, new notices |
| BE-TSM-06 | Execution policy matrix, compiled routes, anonymous reads/writes rejected | Participant workroom/files, real progress persistence, 201+ history pagination |
| BE-TSM-07 | Lifecycle source/constraint inspection and feedback boundary tests | Submit→revision→resubmit→complete→feedback, reload/relogin and invalid replays |
| BE-TSM-08 | 26 Python tests; discovery service integration and strict empty-data contracts | Authorized page metrics vs SQL and actual rendered charts |
| Shared compatibility | Auth/proxy/layout preserved, existing FORGE/TROVE registrations retained; production TROVE/RELAY/HAVEN/login HTTP 200 | Existing email/Google sessions, TROVE purchase flows from newer main, saved notices and actual rendered navbar |
| Technical | Earlier API build and publisher/execution tests passed; full lint zero errors/four existing warnings; production build exit 0 including TypeScript/75 static pages | Final feedback correction checks recorded in workflow; no claim of an unrun integrated-main build |
| Browser | Browser setup attempted using required skill; failed before a page opened due tool metadata error | All visual/authenticated browser checks remain unexecuted; HTTP 200 is not visual evidence |

Post-deployment checkpoint: candidate API `/health` and `/health/db` returned 200;
the full public/protected-anonymous smoke matrix passed, with all seven execution
operations rejected as 401 without a token. FastAPI health and four FORGE empty
contracts passed. Ten actual restricted-role database integrity checks passed;
ROLLBACK removed every fixture and no Storage object was created. The management
role's attempt to assume the runtime login was denied, so the verifier used the
real configured runtime connection without adding role membership. Post-rollback
counts remained 4 tasks/2 proposals/1 assignment/3 legacy attachments and zero
submissions/revisions/completions/FORGE reviews. This is not authenticated write,
file delivery, concurrent API or rendered browser acceptance.

The expanded verifier first hit MSB3027 in the normal output directory because the user's existing API executable was locked; it was rerun successfully in isolated output without stopping that API. This was an execution-location failure, not a passed build or evidence of an application defect. No unnecessary production rebuild was triggered by documentation changes; the genuine feedback source correction requires its own final check.

Final feedback-correction verification: isolated backend run passed without
warnings, including comment/rating boundaries and execution matrix. The updated
frontend production build exited 0 with TypeScript and 75 static pages passing;
only export-local webpack caching was disabled. This supersedes the preceding
statement that that correction's final check was still required. The new
consolidated report's local links and Git whitespace checks passed. The current
working-tree corrections are deliberately not auto-committed or auto-pushed.
Targeted ESLint for the changed workroom component also passed. Final listener
inspection found no service listening on 3000, 5000, 8000, 3106 or 5106; no test
servers were started in this follow-up. Start configured services before using
the testing URLs. Disposable export build output was removed after verification.

The later post-migration temporary API 5000 and FastAPI 8000 were also stopped
gracefully after their successful checks. No listeners remain on 3000, 5000,
8000, 3106 or 5106. The ignored real-data calculation input was removed; no
credentials, private configuration or virtual environment was committed.

## 16. Reproducible startup

After the lead integrates the candidate and reviewed schema is deployed, inspect existing port owners first. Preserve another developer's running processes. Run from repository root:

```powershell
if (!(Test-Path services/analytics/.venv/Scripts/python.exe)) { python -m venv services/analytics/.venv }
services/analytics/.venv/Scripts/python.exe -m pip install -r services/analytics/requirements-dev.txt
services/analytics/.venv/Scripts/python.exe -m pip check
$env:ASPNETCORE_ENVIRONMENT='Development'; npm.cmd run dev
```

The last line is the single three-service startup command. Frontend 3000, API 5000, FastAPI loopback 8000. Existing local API User Secrets and frontend public Supabase configuration remain required. Analytics BaseUrl is `http://127.0.0.1:8000`; private participant delivery needs server-only Supabase SecretKey. Never put it in NEXT_PUBLIC or commit local configuration. Python 3.13.7 and existing pinned versions were verified; no upgrades were made. Individual commands and cleanup rules: [DEVELOPMENT](../DEVELOPMENT.md).

## 17–18. Blockers and Zeeshan integration handoff

1. Supabase MCP/history/default privileges/Storage preflight and both authorized FORGE migrations are complete. Do not replay the recorded migrations; preserve the aligned local filenames and existing runtime credentials. Remaining blockers below are independent of Supabase OAuth.
2. Project lead must integrate with `d0819f3` (or later approved main). Preserve both Program mapper/rate/middleware/service additions, both FastAPI router sets, ProfileStore account synchronization, existing public-shell/cart/notification work and FORGE style imports. Shared overlaps include Program, analytics main, DEVELOPMENT, structure/flow/security/DSA/Data Science notes and workflow. Do not overwrite whole shared files from either side.
3. Register/reconcile the shared notification API, historical null-mode compatibility and header/page error handling. Verify stored older notices and new notices separately.
4. Restore browser tool connectivity and obtain three existing authorized test sessions (owner, selected solver, unrelated account); use secure sign-in, never token fabrication or account recreation.
5. Run exact migration compatibility/postflight and authenticated lifecycle/attachment/analytics acceptance. A maintained shared profile-skill source is still absent.
6. Repeat cumulative checks on actual merged main after the lead's PR merge. No successful post-merge delivery or readiness-to-commit certification is claimed.

## 19. Manual acceptance checklist

- [ ] Verify current API build and `/health/db` 200; complete history/schema/storage postflight and retain migration version evidence.
- [ ] Sign in existing owner and solver in separate sessions; refresh/logout/relogin; check `/api/auth/me` and shared navbar without repeated login.
- [ ] Open existing assignment for both; unrelated account receives 404/403; no assignment count increase from GET.
- [ ] Use a separately approved test task for terminal completion/cancellation. Do not complete someone else's real assignment merely to pass tests.
- [ ] Start as solver; save notes as both; refresh both pages; inspect actual activity UUID/time/actor.
- [ ] Upload a small valid PDF/image; test own pending removal, cross-account access rejection, participant download, invalid/oversized file, submitted-file retention and unavailable private key.
- [ ] Submit version 1 with actual owned file; owner requests revision; solver submits version 2 referencing exactly that revision; inspect preserved v1 and resolved request.
- [ ] Owner completes latest submitted version; inspect task/proposal/assignment/submission/completion/notice consistency; repeat and stale actions must not create duplicate rows.
- [ ] Submit one 1–5 rating/≤2000-character feedback per participant; reject over-limit/duplicate/ineligible feedback; own pending only, other published only.
- [ ] Compare TSM-07/08/09 and DS-04 numbers against authorized SQL, denominators and scopes; test zero/empty/insufficient/service-stopped separately; inspect desktop/mobile charts and keyboard focus.
- [ ] Verify existing receipt/selection notices and new rejection/withdrawal/submission/revision/completion notices; exact recipient, source, deep link, unread count and mark-read persistence; other account cannot read/mark them.
- [ ] Regression-test earlier task authoring/edit/discovery/proposal/selection flows and existing TROVE/RELAY/HAVEN navigation with all shared integrations preserved.
- [ ] Retain actual screenshots, HTTP statuses and new record/object IDs; remove only authorized smoke-test data through the approved cleanup workflow. No synthetic production history for chart population.

## 20. Recommended dependency-safe commit boundaries

Project lead only; these are review recommendations, not executed Git actions: (1) reviewed migration plus preflight/compatibility documentation; (2) execution policy/endpoints/attachment boundary and backend tests; (3) typed execution client, TSM-10–12 components and scoped CSS; (4) analytical API/Python/contracts/tests and associated operational/insight UI; (5) coordinated shared notification integration on approved main with historical compatibility; (6) consolidated documentation and final actual acceptance evidence. Do not ship an isolated UI commit whose required API, schema or shared registration is absent. Private references/env/venv/builds must stay excluded.
