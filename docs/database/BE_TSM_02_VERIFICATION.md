# BE-TSM-02 — Publisher management

Implemented on 2026-12-07 on `feature/be-tsm-02-publisher-management`. Existing uncommitted work is retained; no commit/push. BE-TSM-01 is user-accepted per the implementation request. This group is not marked acceptance-tested until the authenticated test matrix below is executed.

## Requirements and contracts

Blueprint PAGE TSM-07 and DS report §B.2 TSM-07 are the page baselines; PRD FR-TSM-001/007 and database STATE_TRANSITIONS §4 provide publication/lifecycle context. SRS §8.4/8.10/8.13/8.14/8.16/13.6 are the supplied traceability references. No proposal creation, solver selection or workroom backend is added.

| Operation | Contract |
|---|---|
| GET `/api/tasks/mine` | JWT required; current app_user resolved by ProfileStore. Returns owner tasks including draft/historical rows, category, version, publication/deadline timestamps, proposal count, assignment/solver and canEdit/canClose. No client owner parameter. |
| POST `/api/tasks/{UUID}/close` | JWT required; body `{version:number}`. Owner-scoped row lock, stale version → 409, prohibited state/assignment → 409, foreign/unknown ID → 404. Sets closed/closed_at, increments version and writes task_activity atomically. |
| GET `/api/tasks/mine/analytics` | JWT required; same owner-scoped read, server-to-server POST to configured Analytics:BaseUrl. Failure produces analytics error rather than zero metrics. |
| POST FastAPI `/forge/publisher-summary` | Private/loopback calculation service; receives API-scoped records and has no database extraction access. Browser must use authenticated ASP.NET endpoint. |

API runtime uses its existing restricted database role. No migration/schema/grant/storage change is necessary. Current hosted records retain existing UUIDs, categories, skills and PDF association. Public task discovery integration remains a later group; UUID View Task here resolves the owner-scoped persisted task through the existing edit read API rather than browser authoring storage.

## Definitions and lifecycle

Summary cards are calculated from the returned database rows, not stored. Disjoint buckets: draft; published; receiving_proposals; under_review; in-progress bucket (solver_selected,in_progress,submitted,revision); completed; closed/expired. Cancelled/disputed remain visible under All and in the mutually exclusive analytics status distribution. Receiving card uses persisted lifecycle status, not a duplicate overlapping published count.

Proposal count includes persisted statuses other than draft (pending,accepted,rejected,withdrawn,completed), so withdrawn records remain received proposal history. Correlated count avoids multiplicative assignment joins. Selected solver is from task_assignment.solver_user_id → user_profile.user_id, not guessed from local proposals. Missing display names remain unavailable.

TaskPublisherRules centralizes CanAuthor (unassigned draft/published/receiving_proposals) and CanClose (unassigned published/receiving_proposals/under_review). Closure preserves proposal, assignment and attachment records and does not reopen tasks. Assignment termination and cancellation during execution require later approved workflows. Future proposal acceptance must take the same task row lock and revalidate closed status. Review/workroom actions show explicit pending-integration boundaries so they do not imply authoritative localStorage workflows.

## Data Science

Python Pandas/NumPy deduplicate task IDs, parse UTC timestamps, exclude drafts/missing publication timestamps from the published cohort, include zero-proposal tasks, retain missing completion times, exclude negative completion durations, and calculate mean/median/min/max/range/population-standard-deviation proposals; receipt/completion/expiration/selection rates; completion duration mean/median/quartiles; status frequencies; ISO UTC weekly publication/completion counts; proposal and duration histograms. All recorded dates define the cohort. Rates are null for zero denominators. Selection denominator is published tasks with proposals. Completed duration is publication-to-completion days, not work effort. In-progress tasks remain in outcome denominators.

Four SVG charts have visible axes/grid/labels and empty frames: status donut, proposals histogram, activity line and duration histogram. Status segments are mutually exclusive; no overlapping receiving-proposal segment. Operational data remains usable when analytics is unavailable. Configure API `Analytics:BaseUrl=http://127.0.0.1:8000` and run analytics from services/analytics with `.venv/Scripts/python.exe -m uvicorn src.main:app --host 127.0.0.1 --port 8000`. Keep this calculation service private in deployment.

## Supabase manual verification

Open https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor → schema app. Use app_user.auth_user_id (Auth → Users UUID) to find app_user.id; filter task.owner_user_id by that internal ID. New publications: task.id/title/status/published_at/created_at. Edits: same id, version and updated_at. Closure: status=closed, closed_at and task_activity(task_id,event_type=task_closed,actor_user_id,occurred_at,detail). Proposals: task_proposal(task_id,status,solver_user_id,submitted_at). Selection: task_assignment(task_id,proposal_id,owner_user_id,solver_user_id,status,assigned_at,ended_at). Completion: task_completion(task_id,outcome,completed_at). Categories: ref.category.id ← task.category_id. Required skills: task_skill.task_id/skill_id → ref.skill.id. Attachments: task_attachment.task_id/asset_id → uploaded_asset.id; bucket/object_path/original_filename/mime_type/byte_size. Storage → private forge-task-attachments → `<auth UUID>/<asset UUID>`. No analytics values are stored in new tables/views.

Read-only hosted inspection found three published tasks with zero persisted proposals/assignments: 34732859-c231-4ee2-a4ff-6d5d7e426873, d8259d74-df89-4764-bb35-75e852f4744f, 38933c64-b67e-4219-921e-5443723daa19. These existing records are not modified for testing.

## Verification and acceptance

User subsequently confirmed: “Graphs and metrics are visible.” This verifies live authenticated dashboard list and analytical rendering. Closure/stale-write/second-account/PDF regression tests are still pending and are not implied by this confirmation.

Authenticated live analytics verification: after user clicked Retry analytics, ASP.NET logged `Analytics service returned HTTP 200 for 3 scoped tasks`. A separate calculation request using the read-only inspected real task records returned published=3, average proposals=0, weekly published=3/completed=0, duration sample=0 with null duration metrics. The initial user report of empty chart frames was made before the analytics service connection was verified; visual retry confirmation remains pending. Histogram bounds were corrected to stay nonnegative for all-zero count populations. The API service URL is set in the running process; restart using the documented Analytics:BaseUrl configuration to retain it.

Production frontend build was run and fails in the existing seller-setup-page.tsx:109 (`await` in a non-async function). Targeted lint on publisher page, persisted detail route and task API passes. No unrelated seller fixes were included.

Live user verification: publisher confirmed all three saved tasks appear using the existing session. Server logs record authenticated=true for repeated /dashboard/tasks/posted visits. Reported deadline mismatch was confirmed: saved deadlines are 2026-12-25 23:59:59 UTC (Mobile/Website) and 2026-12-15 23:59:59 UTC (Birthday); local PKT formatting shifted them one day. Dashboard now formats UTC calendar dates; rendering checks return 25 Dec / 15 Dec. User refresh confirmation remains pending. FastAPI is now running on loopback; real HTTP empty-cohort POST returns 200, cohortSize 0 and null completionRate. C# lifecycle harness passed all 13 states with/without assignment. Python compile checks and three analytic tests passed. New tests: tests/backend/TaskPublisherRules.Tests and services/analytics/tests/test_publisher.py.

API build passed, zero warnings/errors. Three Python calculation tests passed (empty/null rates; draft exclusion, deduplication, zero proposals and correct rates; invalid duration exclusion). Targeted frontend lint passed after fixing the effect initialization. Full frontend typecheck is blocked by existing seller-module errors; no FORGE diagnostics. API /health 200; anonymous mine and analytics 401. Additional authenticated closure, stale-version rejection, two-account isolation, browser responsiveness and BE-TSM-01 PDF regression remain pending; do not count these as passes.

Manual test: sign in once from homepage, open http://localhost:3000/dashboard/tasks/posted, verify the three real tasks, create a clearly labelled task at /tasks/new, return and refresh, edit by UUID, verify metadata/skills/PDF unchanged, close only the new test task with confirmation, refresh and inspect task/task_activity. Repeat close with the old version and expect 409. Second account must not list/read/close that task. An empty account must see seven zero counts; stopped API must show error/retry, not zero. Run Python service for analytical charts, then stop it to check independent service-error state. Review/workroom backend dependencies remain explicit.

## 2026-12-10 BE-TSM-04/05 correction follow-up

`PostedTasksPage` now renders `Review proposals (<count>)` as a link to `/dashboard/tasks/posted/{task UUID}/proposals` whenever the owner-scoped correlated proposal count is positive. The review endpoint independently checks `app.task.owner_user_id`; it never uses the publisher as a proposal solver. The FastAPI app now exposes `POST /forge/publisher-summary`, accepting only the API-scoped `{ tasks: [...] }` payload used by `TaskPublisherEndpoints.Analytics`. The calculation remains private and has no database credentials or browser access.

Withdrawal retains the pending-only, solver-owned and no-assignment checks. Its optional notification insert is conditional on the deployed controlled notification type, preventing a missing `proposal_withdrawn` reference row from rolling back the transaction. The reviewed migration remains unapplied and notifications are not claimed verified until that deployment is authorized. Python publisher tests passed 3/3; FastAPI HTTP startup is blocked locally because the active Python environment lacks FastAPI. Authenticated publisher/solver, database readback and cross-account tests remain pending.
