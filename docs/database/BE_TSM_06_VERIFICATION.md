# BE-TSM-06 - Task workroom and collaboration

Latest secure configuration checkpoint (2026-12-11): user configured the existing
server key through hidden-input/stdin User Secrets setup; effective .NET presence
is True. Live production-helper Storage GET checks passed for four existing
assignment-linked private objects, preserving filename/MIME/size/signature. No
secret value or file content emitted; DB READ ONLY, no policies/grants/data changes.
Requested unified service restart succeeded on retry after a dependency warning;
actual API5000 health/db and all33 HTTP regressions passed. Both-account/browser
acceptance remains pending, not inferred from this server delivery result.

Manual acceptance follow-up (2026-12-11): approved SRS 8.11 allows task-linked
communication through available platform functionality; Blueprint TSM-10 retains
lightweight execution/progress/activity. The visible top progress/collaboration
panel supports both participants using the existing note operation and activity
history. No standalone chat/messaging system or schema was added.
Read-only hosted inspection confirms four nonempty genuine progress_note rows.
All five private attachment objects exist but the original workroom download
validator rejected their extensionless paths. Dedicated FORGE path validation,
uploader-policy reads, authorized server-proxy participant reads and browser
Blob handling are corrected. Missing server SecretKey is a separate local blocker.
See consolidated delivery report for exact IDs, routes and unexecuted acceptance.

## Status and source baseline

2026-12-11, branch `feature/forge-be-tsm-06-08`, based on merged main `6dfc4e2` (PR #17). The prior feature commit `b422bc0` was squash-merged: ancestry differs, but `git diff HEAD origin/main` was empty before branch creation. No upstream changes were merged locally.

Implementation and authorized hosted migrations are present; authenticated acceptance is pending. Do not label this production-complete. Approved private sources were inspected in ignored `For Agents`: SRS section 8.7/8.11/8.16 and FR-FG-106–122/154–162/209–216; Blueprints TSM-10 and BE-TSM-06. The master request sections 3/4/12–15 supply integration policy. Private Word documents remain excluded from Git.

## TSM-10 contract

Manual acceptance correction: existing progress/files controls were buried below
long task content, with no action beside status/history/Submit Work. They are now
first in the workroom main column with direct status-card anchors. The recent
progress preview shows actual content/author/time; eligibility uses persisted
assignment status as well as role/task state. The existing server-gated note
transaction remains unchanged. Supabase read-only evidence includes genuine note
5cab5340-38d5-497c-9c1a-8ae14c868850 on active task
b448dfae-0597-48f2-8b10-3d5c9d619ed6, with content, author and timestamp present.
No record was fabricated. [Retest instructions](BE_TSM_06_08_DELIVERY_REPORT.md).

Route `/dashboard/tasks/work/[taskId]`; component `task-workroom-page.tsx`; service `task-execution-api.ts`; backend `TaskExecutionEndpoints.cs`, `TaskExecutionAttachments.cs`, `TaskExecutionRules.cs`.

| Endpoint | Contract |
| --- | --- |
| GET `/api/tasks/{task UUID}/workroom` | JWT and active account; task-owner/selected-solver gate; snapshot of task, agreed assignment, selected proposal, submissions, revisions, visible activity and eligible shared reviews. Existing assignment is the room identity; no assignment/workroom is inserted by this read. |
| GET `.../workroom/activity?before={UTC timestamp}&beforeId={UUID}` | Same participant gate; 200-row keyset pages ordered by timestamp and UUID; `hasMore` and ascending display order. |
| POST `.../workroom/start` | Selected solver; active assignment and solver_selected task; body `{version}`; transitions to in_progress. |
| POST `.../workroom/note` | Either participant on an active, nonterminal assignment; `{version,message}`; 1–4000-character progress note persisted in task_activity. |
| POST `.../workroom/cancel` | Owner, only solver_selected/in_progress/revision with active assignment; `{version,message}` requires a 10–4000-character reason. Task, assignment, cancellation outcome and history commit together. |
| GET/POST `.../workroom/attachments` | Participant list/upload; upload uses multipart `file`, supported signatures/extensions/MIME, 1 byte–5 MiB, at most ten pending owned files. |
| GET/DELETE `.../workroom/attachments/{attachment UUID}` | Authorized participant download; removal limited to uploader's unsubmitted execution files on a mutable assignment. Removal is logical; submitted/original authoring files are retained. |

The original issue was a source mismatch: selection persisted in PostgreSQL, while workroom reads required browser-local accepted proposals and selectedProposalId. The page now reads the persisted assignment. Display compatibility fields are projected from that read; no localStorage assignment is manufactured, and client email/name never grants access. Progress notes are the lightweight supported coordination mechanism, not a new chat/video subsystem.

All mutations require the displayed task version and lock task/assignment rows. Stale requests return 409. Named FORGE rate limiting is 60 authenticated requests/minute; existing policies and marketplace routes remain. The selected solver's activity view excludes other solvers' private proposal actors. Owners retain their own task activity scope. Read/unavailable/unauthorized/empty states are distinct; dates without values show Not recorded.

## Schema, deployment and storage

Existing tables verified through the restricted API login: `app.task`, `task_proposal`, `task_assignment`, `task_activity`, `task_submission`, `task_revision`, `task_completion`, `review`, `task_attachment`, `uploaded_asset`; shared identities remain app_user/user_profile.

Deployed `20261211084847_forge_execution_attachment_links.sql` adds nullable assignment/submission attachment links, a nullable revision link on submissions, same-task composite FKs/unique constraints, a unique revised-submission-per-revision index and a keyset activity index. Hosted preflight established that the API already inherits the required attachment UPDATE privilege, so the draft grant was removed before apply; no runtime grant was expanded. It reuses the existing private bucket and owner policies. Original candidate `20261210150000` was unrecorded and renamed to the actual MCP-assigned version.

Successful OAuth plus server restart exposed MCP. Project URL/history, actual constraints, default privileges, table ownership and Storage policies were inspected before apply. Neither pending FORGE name/version/effect existed. Execution and notification migrations were each applied once. Postflight verified three columns, ten validated constraints, three indexes, required runtime privilege and the unchanged private 5 MiB bucket/policies. All domain counts remain 4 tasks, 2 proposals, 1 assignment, 3 legacy attachments, 0 submissions/revisions/completions/FORGE reviews and 3 saved proposal notifications. Existing relationship mismatch counts remain zero. The restricted login still lacks history/Storage catalog privileges (`42501`), as intended; management MCP handled migration inspection/deployment.

Postflight through the actual restricted connection passed ten rollback-only integrity checks in `tests/integration/forge_execution_constraints.sql` (valid revision/file chains; invalid version/revision duplicates, cross-task links, missing assignment/submission and overlong review). No fixture committed and no Storage object was created. This is database integration evidence, not authenticated HTTP/file acceptance. The MCP management role could not assume the API login; no membership was granted, and tests instead used the actual configured API connection. `/health/db` and the complete public/anonymous 200/401 smoke matrix passed on a temporary candidate API.

Upload authenticates to the existing owner policy with the caller's JWT. Participant download first checks server-side task/assignment membership, then uses server-only `Supabase:SecretKey`, matching the existing private-media proxy pattern. Object paths use existing `<auth UUID>/<asset UUID>` convention; names are metadata only. Failed uncommitted uploads attempt cleanup; ambiguous commit outcomes retain private objects for reconciliation instead of risking deletion of a committed asset. Antivirus scanning is not claimed.

## Verified existing record and Supabase inspection

Dashboard: https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor . Schema `app`:

- `task.id=d8259d74-df89-4764-bb35-75e852f4744f`: status solver_selected.
- `task_proposal.id=2834bcaf-54a5-4e35-9145-58c86bf63931`: accepted.
- `task_assignment.id=ce551b4e-74cc-471d-871f-f70757fd14d4`: active; same task/proposal; owner `a74e0f4d-b28f-43a4-bf30-7eebc2461f64`, solver `7edeca35-128b-401f-a2c6-92ea3259e8d9`.

Use app_user.auth_user_id to map Auth > Users identity to internal participant IDs. Activity columns: task_id/event_type/actor_user_id/detail/occurred_at. Attachment columns after migration: id/task_id/asset_id/assignment_id/submission_id/created_at; uploaded_asset provides owner_user_id/bucket/object_path/original_filename/mime_type/byte_size/visibility/deleted_at. Storage > forge-task-attachments is the intended existing private bucket; its current policy/catalog state could not be independently inspected with this role. No new object paths or upload IDs were generated during this session.

Test URL after approved schema deployment and API restart: http://localhost:3000/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f . Existing assignment must be used, not recreated.

## Test evidence and remaining acceptance

API compilation and rule tests passed. The rule matrix checks 13 task states × four assignment states × two role eligibility cases, plus participant membership and safe links; these are policy tests, not hosted BOLA/concurrency certification. Read-only metadata checks confirmed the runtime role and existing record compatibility; anon/authenticated lack app schema usage and private submission/activity SELECT. Anonymous HTTP workroom/file/activity and write requests returned 401 on a temporary API. Existing web/API processes were preserved. Browser automation failed to initialize in the available tool session; HTTP 200 pages do not establish visual correctness.

Required after deployment: publisher and selected solver read the same existing assignment; unrelated/rejected solver gets 404; refresh/logout/relogin/server restart preserve notes; stale versions and concurrent starts conflict; 201+ events paginate without ties/duplicates; private upload/download/removal and cross-account ID manipulation; retained submitted files; failed upload cleanup and ambiguous-commit reconciliation. No authenticated write, file delivery, cross-device or rendered visual acceptance was executed. Shared notification retrieval remains the Zeeshan dependency in [notification verification](BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).
