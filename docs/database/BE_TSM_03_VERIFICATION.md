# BE-TSM-03 — Discovery and details (2026-12-08)

Implementation on `feature/be-tsm-03-discovery`; prior uncommitted work retained. No commit/push or hosted write. Previous groups are user-accepted per the request. This report separates implemented contracts from pending browser/account acceptance.

## Requirements and data flow

Blueprint TSM-01/02/03, SRS §8.3.1 and §8.5.1/8.5.2 (FR-FG-053–078), PRD FR-TSM-002/007, database state model §4 and DS report §B.1 are the baselines. Landing, browser and detail routes now use ASP.NET public queries against the same app.task rows written by BE-TSM-01/02. No operational fixture/localStorage fallback is used by these three routes. Existing fixtures/services remain for unfinished proposal/workroom/account modules and must not be treated as their completed backend integration.

## API contracts

| Method/path | Contract |
|---|---|
| GET `/api/tasks/discovery` | Public paginated `{items,total,page,pageSize,hasMore}`. Optional valid bearer token adds owner flags; never accepts a client owner ID. |
| GET `/api/tasks/public/{identifier}` | Public detail by UUID or uniquely resolved legacy slug. Missing/private/ambiguous slug → 404. UUID is the canonical card/action link. |
| GET `/api/tasks/discovery/references` | Active FORGE category hierarchy, existing active skill references and recorded localities. No taxonomy changes. |
| GET `/api/tasks/discovery/analytics` | Public aggregates for the complete filter cohort. Server-scoped safe records go to FastAPI. Cohorts above 10,000 return an explicit refinement error rather than sampled analytics. |
| POST private FastAPI `/forge/discovery-summary` | Pandas/NumPy descriptive statistics for supplied public task rows; no database extraction access. API `Analytics:BaseUrl` configures the private/loopback service. |

Parameters: `q` literal case-insensitive substring (title, description, leaf/parent category, skill); `category` active UUID or slug (parent includes immediate children); `skills` comma-separated active UUIDs/slugs, ALL matching as in the previous frontend; `budget=under-5000|5000-10000|over-10000`; optional inclusive `minBudget`/`maxBudget` nonnegative decimals; `deadline=7-days|30-days|later`; `arrangement=remote|local|hybrid`; `locality` active UUID/slug; `status=open|reviewing|in-progress|closed|expired` plus supported persisted public status names; `sort=newest|deadline|budget-high|budget-low`; `page` 1–100000 and `pageSize` 1–48 (default 6). Invalid numeric combinations, ranges, statuses, reference filters and sorting return 400. Search is capped at 200 characters and uses bound parameters, so wildcard/SQL characters are literal. Multi-select aliases referring twice to the same skill are rejected rather than double-counted.

No budget is imputed to zero. Fixed/hourly are the only established DB compensation types; currency is returned as recorded. Deadline windows use server UTC now; missing deadlines do not enter date-range results. Calendar-date display preserves the BE-TSM-01 deadline date. Newest sorts by published_at descending; other sorts use deadline or budget with NULLS LAST, all with task UUID tie-break. Count and page use repeatable-read to avoid inconsistent totals within a response. Filters reset page; pagination stays in the URL.

## Visibility, privacy and actions

Public records require published_at and a status in published, receiving_proposals, under_review, solver_selected, in_progress, submitted, revision, completed, closed or expired. Draft/cancelled/disputed records are excluded from public queries and direct public detail. Default browse/recent includes visible historical records with explicit status, while open opportunities require published/receiving_proposals, no assignment and no passed deadline. Missing deadline is not treated as passed. `deadlinePassed` and `acceptingProposals` come from the backend; no DB expiry status is invented or written. Future proposal endpoints must recheck availability under task locking independently.

Public DTOs include task brief, category fields, compensation conditions, timestamps, recorded arrangement/locality, display_name and aggregate non-draft proposal count. They exclude emails, phone, auth UUID, internal owner_user_id, private proposal/assignment contents and storage paths. Optional authenticated ownership is derived through app_user.auth_user_id and validated JWT. Owner Edit/Close actions reuse BE-TSM-01/02 operations and eligibility; responses with owner flags use private/no-store cache headers. Normal users need no seller/shop/provider onboarding.

Submit Proposal uses `/tasks/{UUID}/propose` and the shared login return path, but its persistence remains a later group. No fake proposal submission is added. Public reviews/ratings/avatar verification are not fabricated. Solver attachment visibility is not specified in the inspected TSM-03 blueprint; private attachment upload/read/delete stays owner-only. No bucket/policy broadening is made. Owners use the editor for attachments. This is an explicit specification boundary requiring lead direction if public solver attachment access is desired.

## Page and DS coverage

TSM-01 retains hero/search/category/open/recent/locality sections using bounded API reads. Six parent groups are derived from actual category relationships. Category links filter descendants; no counts based on a three-card sample are displayed. Locality is chosen from DB references; no default Lahore, inferred user location or distance is used. The current saved tasks have no locality_id and correctly produce no locality matches.

TSM-02 retains responsive filters, mobile scrim/Escape/focus behavior, cards and URL navigation, replacing client filtering with server pages. DS report §B.1 assigns mean/median/min/max/range/quartiles budgets, skill and category frequencies, budget histogram and skill-frequency chart. These are implemented in `src/discovery.py` with missing budgets retained as missing, duplicate task IDs removed, skills counted once per task, and compensation groups separated by currency AND fixed/hourly type. Charts retain axes/grid/labels and distinct loading/error/empty messages. All matching records contribute, not merely the visible page. TSM-01/03 are not in the report's assigned enhancement page list (§2), so no new analytics are invented there.

## Hosted verification and migrations

Read-only MCP confirmed app.task/task_skill/task_proposal/task_assignment/user_profile/app_user/task_attachment/uploaded_asset and ref.category/skill/locality columns; current migration history includes the three prior FORGE migrations. No BE-TSM-03 migration, grant, policy or reference row was necessary. Existing task indexes include primary UUID, unique owner/slug, status/publication, category/status, open deadline and title trigram. No speculative index added for the current small dataset.

### Supabase inspection

https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor → schema app → task. Filter id or title. Publisher relationship: task.owner_user_id → app_user.id; app_user.auth_user_id maps Auth Users. Public display: task.owner_user_id → user_profile.user_id → display_name. Category: task.category_id → ref.category.id; parent_id → ref.category.id. Skills: app.task_skill(task_id,skill_id) → app.task.id/ref.skill.id. Budgets: task.budget_type/budget_amount/currency; deadline/duration/arrangement/locality_id → ref.locality.id. Details: description/expected_outcome/expected_deliverable/requirements/submission_expectation/category_fields/compensation_conditions. Publication/availability source: status,published_at,deadline plus app.task_assignment.task_id. Proposal count source: app.task_proposal.task_id/status excluding draft. Attachments: task_attachment.task_id/asset_id → uploaded_asset.id; original_filename,mime_type,byte_size,bucket,object_path,visibility,deleted_at. Storage bucket `forge-task-attachments` remains private; object path `<auth UUID>/<asset UUID>`. No search results or analytics are persisted in new tables/views.

Actual current public records: website d8259d74-df89-4764-bb35-75e852f4744f, birthday card 38933c64-b67e-4219-921e-5443723daa19, mobile app 34732859-c231-4ee2-a4ff-6d5d7e426873 (now closed by prior user testing). API open results exclude the mobile task; default historical browse retains it with acceptingProposals=false. Reference API returned 50 active category rows, six skills and five localities; no rows were added.

## Tests and limitations

Live user acceptance: after frontend restart, user answered “yes” when asked whether the real Website search record, persisted task detail and browse statistics/charts load visibly. This confirms those UI paths beyond HTTP-only checks. No authenticated mutation or second-account tests are implied by this confirmation.

API build passed with zero warnings/errors. Read-only `tests/backend/task-discovery-smoke.ps1` passed live DB-backed search/category/skills/ALL semantics/budget/pagination/closed exclusion/UUID-slug equivalence/privacy/invalid-filter/guest-boundary checks. Extra live checks passed description search, literal special-character no-match, parent category, deadline, remote, locality zero, combined filters and both budget sort directions. Public analytics returned sampleSize=2 for open tasks. Five analytics tests passed (including previous publisher tests). Targeted frontend lint and whitespace checks passed. Full typecheck still reports the pre-existing seller errors and no new discovery diagnostics. Earlier Python test invocation from repo root failed import resolution; rerun in services/analytics passed.

Frontend initially was not running; restored unrestricted Next.js startup after its one-time dependency-security advisory interrupted the first launch. Subsequent landing/browse/detail HTTP checks all returned 200. The advisory recommends a separate Next.js security update; no unrelated dependency change made here. Browser automation still fails with missing sandboxPolicy, so responsive visual, owner/second-account, create-draft/publish/edit/close regression and private-draft direct-URL tests remain pending live acceptance. No hosted test records were created. HTTP 200 is not a claim of visual/authenticated acceptance.

### Manual acceptance

Testing URLs (persisted identifiers and implemented parameters):

- Homepage: http://localhost:3000
- Landing: http://localhost:3000/tasks
- Browse: http://localhost:3000/tasks/browse
- Website detail: http://localhost:3000/tasks/d8259d74-df89-4764-bb35-75e852f4744f
- Closed mobile detail: http://localhost:3000/tasks/34732859-c231-4ee2-a4ff-6d5d7e426873
- Search: http://localhost:3000/tasks/browse?q=Website
- Category: http://localhost:3000/tasks/browse?category=web-development
- Parent category: http://localhost:3000/tasks/browse?category=software-development-group
- Skill: http://localhost:3000/tasks/browse?skills=816a1cae-2ac6-4122-b8fc-a1deb6cabbf5
- Budget: http://localhost:3000/tasks/browse?minBudget=5000&maxBudget=20000
- Deadline: http://localhost:3000/tasks/browse?deadline=30-days
- Locality (currently zero recorded matches): http://localhost:3000/tasks/browse?locality=dha-phase-6
- Combined: http://localhost:3000/tasks/browse?category=web-development&skills=web-development&minBudget=5000&status=open
- Sorting/page: http://localhost:3000/tasks/browse?sort=budget-high&pageSize=1&page=2
- Post: http://localhost:3000/tasks/new
- Publisher dashboard: http://localhost:3000/dashboard/tasks/posted
- Website edit: http://localhost:3000/tasks/d8259d74-df89-4764-bb35-75e852f4744f/edit

Open /tasks signed out: verify real cards and six category groups. Search Website, select category/skill/budget/deadline, combine filters and paginate with pageSize=1; refresh URL. Open website UUID and inspect saved category answers/conditions and absence of private profile fields. Closed mobile task must show unavailable proposals. Sign in once, create a clearly labelled draft (private), publish it, verify it appears, edit and verify updated brief, then close that new test task and verify open filter exclusion. Existing private PDF operations in editor and publisher charts must remain working. Another account may browse public detail but must not edit/close; mutation ownership is enforced by the unchanged domain endpoints. Future proposal backend and any broader attachment access remain explicit dependencies.
