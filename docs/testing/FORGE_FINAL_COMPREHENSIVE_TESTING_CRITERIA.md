# FORGE final comprehensive testing criteria

Final navigation approval: 12 December 2026. These criteria supersede earlier instructions that put marketplace entry actions in My Dashboard or placed Publisher Studio first on the dual-role landing page. This is an acceptance checklist, **not a claim that the comprehensive authenticated audit has been executed**.

## Mandatory navigation matrix

| Account state | Landing first button | Landing second button | My Dashboard | Dropdown entries, in exact order |
|---|---|---|---|---|
| Guest | Browse Tasks | Post a Task | Hidden | None |
| Authenticated, no completed FORGE role | Browse Tasks | Post a Task | Hidden | None |
| Publisher complete only | Browse Tasks | Publisher Studio | Visible | Publisher Studio |
| Solver complete only | Solver Studio | Post a Task | Visible | Solver Studio |
| Both complete | Solver Studio | Publisher Studio | Visible | Publisher Studio; Solver Studio |

For each row verify desktop header and mobile drawer. Compare exact link order and destinations, not only visible labels. A stored role row is not sufficient if its existing required shared/profile fields are incomplete. Use actual persisted onboarding completion through the existing authenticated profile API.

### Navigation acceptance checks

- [ ] All five account states match the matrix at [FORGE](http://localhost:3000/tasks).
- [ ] My Dashboard never contains Browse Tasks, Post a Task, My Posted Tasks or My Proposals.
- [ ] My Dashboard is absent during unresolved/loading/error role states; no completed-role link is guessed. Landing loading placeholders and error/retry states remain meaningful.
- [ ] Successful publisher onboarding replaces only Post a Task; successful solver onboarding replaces only Browse Tasks. No reload is required for a mounted navigation update.
- [ ] A failed onboarding save changes no navigation completion state.
- [ ] A user can complete the other role independently through normal discovery/publication entry actions, with the same account UUID and unchanged seller authorization.
- [ ] Refresh, logout/subsequent login, account switch and late requests do not show stale or another account's role links.
- [ ] Focus revalidation observes persisted changes from another tab; error/retry does not invent role availability.
- [ ] Guest protected links retain safe login return destinations; existing direct URLs still work under existing authorization.
- [ ] Desktop keyboard focus/Escape/active state and mobile disclosure/touch behaviour work. No horizontal overflow or duplicate global navbar.
- [ ] FORGE-specific My Dashboard remains absent in TROVE, RELAY, HAVEN and similarly prefixed routes.

### Studio and route preservation

- [ ] Publisher sidebar retains Overview, Publisher Profile, Post a Task, Manage Tasks, Received Proposals, Active Assignments, Task History, Analytics, Reviews and the studio switch.
- [ ] Solver sidebar retains Overview, Solver Profile, Skills/Portfolio, Browse Tasks, My Proposals, Pending Price Confirmations, Active Work, Work History, Analytics, My Reputation and the studio switch.
- [ ] [Publisher Studio](http://localhost:3000/dashboard/tasks/publisher) prominently offers Post a Task; [Solver Studio](http://localhost:3000/dashboard/tasks/solver) prominently offers Browse Tasks.
- [ ] [Manage Tasks](http://localhost:3000/dashboard/tasks/posted) and [My Proposals](http://localhost:3000/dashboard/tasks/proposals) retain their filters, real persisted data, charts and existing route compatibility.
- [ ] The removed horizontal personal-dashboard row stays absent from Studio pages. Manage Tasks/Publisher Studio and My Proposals/Solver Studio headings remain correct.
- [ ] The FORGE shared logo uses its valid direct PNG, including a fresh Incognito session; no corrupt optimized variant is requested.
- [ ] Deliverable checkbox/upload controls remain compact and accessible, with unchanged selection/upload/download behaviour.

## Remaining comprehensive FORGE audit gates

Execute these only as the subsequent approved audit, using the existing implementation and its current verification documents. Record actual pass/fail, account scope, record identifiers, response status and limitations. Do not invent successful browser, database or concurrency evidence.

| Area | Acceptance criteria / existing verification reference |
|---|---|
| Identity/profile | Independent UUID-keyed publisher/solver onboarding, required-field gates, shared identity reuse, private professional/contact/photo visibility; no seller privilege grant. See [approved enhancement](../database/FORGE_APPROVED_ENHANCEMENT_20261212.md). |
| Categories/authoring | Reference/custom values, drafts, fixed-price new tasks, historical compensation compatibility, task attachments, authorized publication/editing and persistence. See BE-TSM-01/02 verification. |
| Discovery/publisher management | Actual persisted task browsing, search/filter/sort/pagination, owner-only management, closure/expiry and real analytics. See BE-TSM-03 verification and publisher tests. |
| Proposals | Eligible submission, duplicate/self-proposal guards, ownership/withdrawal, decimal offered/range pricing, declared skill coverage and private professional review. See BE-TSM-04 and approved enhancement reports. |
| Selection/confirmation | Unchanged explicitly accepted offered-price fast path; negotiated/changed price requires solver confirmation; reject/decline/replay/stale/closed/concurrent guards, one assignment, immutable agreed snapshots, atomic competitor resolution. See BE-TSM-05 and enhancement tests. |
| Execution | Authorized workroom, actual progress/collaboration authors/timestamps, private attachment access, versioned deliverables, revisions/resubmission, completion/cancellation and persisted chronological history. See BE-TSM-06/07 verification. |
| Feedback/reputation | Atomic mandatory publisher rating, optional nonempty solver feedback, direct valid FORGE publication, duplicate protection, correct role-specific published rating denominators and visibility in workroom/studios/account pages. Preserve hidden/removed records. |
| Data Science | Existing discovery, publisher, proposal, completion and marketplace analytical contracts and SQL/FastAPI consistency. Visible loading/error/empty/insufficient/populated charts, no fabricated values, paid earnings or workforce availability. See BE-TSM-08 verification and Data Science checklist. |
| Notifications | Preserve generation, recipients, atomicity and duplicate guards. Shared retrieval/notification center remains a separately coordinated dependency; do not implement it during audit. |
| Cumulative integration | Preserve other marketplaces, authentication, CSS, API registrations, persistent records and existing private Storage. Reuse healthy developer services; stop only audit-owned temporary processes. |

## Evidence required before final acceptance

1. Authenticated manual/actual rendered-browser results for the navigation matrix and affected workflows, including desktop/mobile and Incognito where relevant.
2. Existing frontend regression tests, typecheck, applicable lint and production build. For business/analytics audit scope, run the appropriate existing C# and Python suites and authorized read-only/rollback-only integration checks.
3. Record hosted project/migration status read-only if relevant; do not reapply migrations, change schema/credentials, reset records, recreate accounts or leave synthetic smoke-test data.
4. Report exact changed files if an audit-approved correction is needed; avoid unrelated changes and approved academic-document edits. No Git/GitHub operation is authorized.
5. Distinguish automated markup/controlled lifecycle evidence from actual signed-in browser acceptance. The current agent browser initialization error is a limitation, not a pass.

Current navigation correction evidence: [final navigation report](FORGE_FINAL_ROLE_NAVIGATION_20261212.md). Checkboxes above remain manual audit gates until actual execution is recorded.
