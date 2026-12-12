# BE-TSM-07 - Deliverables, revision and completion

Received-feedback follow-up (2026-12-11): real review
 a465bd10-08c6-487e-9cd1-9a1ebd462f30 on completed task
 b448dfae-0597-48f2-8b10-3d5c9d619ed6 is pending, explaining recipient invisibility.
The shared Account Reviews UI was also an unconnected zero-count placeholder.
Both existing pages now show real scoped FORGE data/state, preserving moderation.
No record was auto-published or changed. TaskFeedbackSql/FeedbackDatabaseChecks
verify pending privacy, author/time, 6 workroom scopes and 12 account tabs.
Published rendering is covered with React fixtures; no real pending review was
published merely for testing. Authenticated browser acceptance remains pending.

Manual acceptance attachment follow-up (2026-12-11): two real deliverable file
links (submissions 708a9cec-3ccb-46ef-b6a0-f4946e7a3809 and
2e9b5048-459e-437c-ba90-4eebe9743782) retain their assignment/task/private object
relationships and existing bytes. The workroom download fix covers both original
and submitted files through the same authorized metadata lookup. No submission,
revision/completion/feedback rule or stored file was changed. File-response
regressions pass with simulated Storage; actual two-account downloads/open-file
checks and terminal lifecycle acceptance remain pending, not certified complete.

2026-12-11. Implementation and approved hosted migrations present; authenticated acceptance pending. Sources inspected: private SRS 8.8–8.12/8.16, Blueprints TSM-11/12 and BE-TSM-07, existing database lifecycle notes and prototype permissions. Private sources remain ignored. See [BE-TSM-06](BE_TSM_06_VERIFICATION.md) for branch, participant gate, existing assignment IDs, deployed migrations and storage preflight.

Latest postflight: `20261211084847` execution links and `20261211084837` proposal types are recorded and verified hosted. Ten rollback-only constraint checks passed using the actual restricted API login; all fixtures were removed by ROLLBACK and business counts are unchanged. No authenticated submission/revision/completion/review/file transfer was executed. Browser startup still fails before opening a page, so database checks must not be described as successful end-to-end acceptance.

## Pages and endpoints

| Page | Route/component | Backend |
| --- | --- | --- |
| TSM-11 | `/dashboard/tasks/work/[taskId]/submit`, `submit-work-page.tsx` | GET workroom; execution-file operations; POST `/api/tasks/{taskId}/workroom/submit` |
| TSM-10 review | `/dashboard/tasks/work/[taskId]`, `task-workroom-page.tsx` | POST `.../revision`, `.../complete`, `.../review` |
| TSM-12 | `/dashboard/tasks/work/[taskId]/history`, `task-history-page.tsx` and `task-execution-history.tsx` | Persisted workroom snapshot and keyset activity pages; no browser-local business records |

All action payloads carry the displayed `version`. Submit additionally carries message/description (20–8000 chars each), up to five HTTPS links (no credentials, at most 2048 chars each), optional completionNotes up to 4000 chars, and up to ten distinct owned pending attachment IDs. Server gate requires selected solver, active assignment and solver_selected/in_progress/revision task state. Version allocation uses max persisted version + 1 under the task lock and existing `(task_id,version)` uniqueness. Assignment ID and submitted_by are server-derived.

Revision requires the task owner, submitted/active state, an eligible submission ID from this task/assignment and 10–4000-character instructions. It changes the submission to revision_requested, records task_revision and transitions task to revision in one transaction. Resubmission requires exactly one unresolved revision, records its resolution and a new submission referencing that revision. Previous submissions remain unchanged as historical versions. Candidate constraints enforce task/assignment/revision consistency and prevent multiple new submissions per revision.

Accept and Complete requires owner review of a submitted deliverable. It accepts that submission, completes task and assignment, marks the accepted proposal completed, inserts one task_completion and records history/notification within the same transaction. Stale/terminal repeats return 409; existing unique completion task/assignment constraints are retained. Recorded completion is not proof of payment. Cancellation stays within the previously supported owner/working-state policy; no speculative dispute, cancellation-during-review or solver assignment-withdrawal rules were invented.

Completed participants may submit one rating (1–5) plus 1–2000-character feedback through the shared app.review with mode forge and task context. Hosted preflight verified that `ck_trove_review_comment` applies the 2000-character bound to all modes; FORGE API/form validation now matches it without changing the shared constraint. Boundary tests cover valid limits, over-limit comments, empty/null input and invalid ratings. The server derives the other participant as subject; shared uniqueness blocks a second review per author/task. Status remains pending under the existing moderation model. Authors see their pending feedback; the other participant sees only published feedback. No reputation score, automatic ranking or moderation bypass is introduced.

## Persistent data and notifications

Schema `app`, Table Editor:

- `task_submission`: id/task_id/assignment_id/version/submitted_by/message/deliverable_description/completion_notes/links/status/submitted_at; candidate revision_id links revised submissions.
- `task_revision`: id/task_id/submission_id/requested_by/instructions/requested_at/resolved_at.
- `task_completion`: id/task_id/assignment_id/confirmed_by/outcome/completed_at; unique task and assignment.
- `task_activity`: task_id/event_type/actor_user_id/detail/occurred_at, ordered by timestamp plus UUID. Progress, submission, review and completion events are actual writes; no missing historical event is fabricated.
- `review`: author_user_id/subject_user_id/mode/task_id/rating/comment/status/created_at.
- `notification`: recipient_user_id/type_code/entity_type/entity_id/deep_link/read_at. Submission/resubmission -> owner, source task_submission; revision -> solver, source reviewed task_submission; completion -> solver, source task_completion. Revision/resubmission versions have distinct source identities. State/version gates prevent repeated requests from inserting a duplicate notice for the same transition.

Existing hosted submission_received/revision_requested/task_completed reference types were verified. Missing optional controlled types are logged and skipped without bypassing the FK; all successfully generated notices share the domain transaction. There is no separate FORGE inbox. Historical notifications and shared list/unread/mark-read remain the [documented shared dependency](BE_TSM_04_05_NOTIFICATION_VERIFICATION.md).

No new hosted submission, revision, completion, feedback, notification or Storage object was created in this session. Accordingly no fabricated record IDs or successful persistence-after-refresh claim is provided. Inspect the existing task/assignment from BE-TSM-06, then filter the tables by that task after approved manual acceptance writes.

## Verification and manual matrix

Compilation, backend policy matrix, frontend typechecking/lint and anonymous boundary smoke checks passed. Browser-controlled authenticated testing is unavailable. The migration is not deployed, so lifecycle mutation persistence, rollback injection, concurrent submission/review, uploaded deliverables and completed-review eligibility are not verified live.

After deployment, use separate publisher, selected solver and unrelated accounts on dedicated test tasks: submit v1; verify task/assignment/submission and owner's notice; reject unrelated submission/read attempts; request revision; verify old version and unresolved revision; submit v2 referencing/resolving it; verify history after refresh/relogin; accept v2; verify task/proposal/assignment/completion rows and exactly one completion notice; replay each old request and expect 409 with unchanged counts; submit participant reviews and reject duplicate/cross-account review. Test cancellation on a separate eligible task. Verify failed multi-record actions roll back in an approved isolated test environment. Do not modify another contributor's live task to complete this matrix.

No separate statistical module is assigned to TSM-11/12 in the inspected Data Science report B.1–B.5. Their normalized records feed the BE-TSM-08 completion/lifecycle analyses. Event times remain actual timestamps, not an invented extra chart or browser-estimated work hours.
