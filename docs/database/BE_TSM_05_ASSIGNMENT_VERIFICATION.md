# BE-TSM-05 assignment verification - 2026-12-10

Branch: `feature/forge-ui-api-restoration`. Live inspection used a read-only PostgreSQL transaction through the existing local API connection. No selection replay or hosted write occurred.

## Supabase evidence

Dashboard: https://supabase.com/dashboard/project/ddjwwkhvtcmuwkjjukbk/editor . Choose schema `app`, select the table and filter `id` using these identifiers.

| Table | Record ID | Verified state |
| --- | --- | --- |
| `task` | `d8259d74-df89-4764-bb35-75e852f4744f` | `status=solver_selected` |
| `task_proposal` | `2834bcaf-54a5-4e35-9145-58c86bf63931` | `status=accepted`; same `task_id` |
| `task_assignment` | `ce551b4e-74cc-471d-871f-f70757fd14d4` | `status=active`; same `task_id` and `proposal_id`; `assigned_at=2026-12-10T13:07:55.672767Z` |

Selected solver: `7edeca35-128b-401f-a2c6-92ea3259e8d9`; publisher: `a74e0f4d-b28f-43a4-bf30-7eebc2461f64`. The query verified assignment/proposal `solver_user_id` equality, assignment/proposal `task_id` equality and assignment/task `owner_user_id` equality. The solver exists in `app.app_user` with a non-null `auth_user_id`. Exactly one assignment exists for this task.

## Source trace and root cause

`TaskProposalEndpoints.Resolve` checks the JWT-derived active publisher, locks the task, verifies ownership and review eligibility, locks the proposal and checks task membership/pending state. Proposal acceptance, rejection of other pending proposals, assignment insertion, task `solver_selected`, activity and notification writes share one transaction before commit. Source schema declares unique assignment task/proposal constraints. New concurrency and fault-injection tests were not performed.

`ReadList` joins assignment by proposal ID and returns `assignmentId`/`assignmentStatus`. `ProposalReviewPage` shows View assignment when `assignmentId` exists. Its URL correctly uses the task UUID expected by `/dashboard/tasks/work/[taskId]`; My Proposals also uses the task UUID.

The route passes the task UUID to `TaskWorkroomPage`, which calls synchronous `getWorkroomContext` in `services/task-workroom.ts`. That function reads browser-local authored tasks and accepted proposals, with prototype email/name participant checks. `getEffectiveWorkroom` requires local `authored.selectedProposalId`; local workrooms use `conflumix.tasks.workrooms.v1`. No assignment API read is made. The missing-local-selection condition produces the reported message despite the valid hosted assignment.

Conclusion: the inspected BE-TSM-05 selection is correctly persisted. BE-TSM-06 workroom integration is pending. Do not reselect, duplicate assignments or mirror database assignments into localStorage to activate prototype execution.

## Tests and remaining boundary

Passed: live read-only relationship join, identity-link existence, lifecycle values and assignment count; source inspection of transaction/ownership/eligibility, navigation IDs and local workroom retrieval. Authenticated browser reproduction, cross-account workroom access, conflicting-selection and rollback injection tests were not run. No application code or CSS changed; no application rebuild was needed.

BE-TSM-06 must implement participant-authorized persisted assignment/workroom retrieval using immutable account IDs and approved execution/submission/history contracts. It was not implemented here.

Current prototype route: http://localhost:3000/dashboard/tasks/work/d8259d74-df89-4764-bb35-75e852f4744f .
