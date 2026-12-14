# FORGE role-aware landing and navbar correction â€” 12 December 2026

## Scope and cause

The landing hero rendered four fixed actions. PublicShell reused the broader TaskDashboardNav link list, which includes the posted-task/proposal pages and both Studios regardless of onboarding. Those lists did not consume persisted role completion.

This correction is frontend-only. Existing profile, identity, role completeness, Studio routes/sidebar links, task discovery, authentication redirects and backend authorization remain in place. No database/API implementation, migration, negotiation, assignment, workroom, feedback, analytical calculation, notification infrastructure, dependency, private configuration or approved academic document was changed. No Git/GitHub operation was executed.

## Current behaviour (final approval)

Landing and navbar use separate policies. This table supersedes the earlier mixed action list.

| State | Landing first | Landing second | My Dashboard entries, in order |
|---|---|---|---|
| Guest | Browse Tasks | Post a Task | Hidden |
| Authenticated, no completed role | Browse Tasks | Post a Task | Hidden |
| Publisher only | Browse Tasks | Publisher Studio | Publisher Studio |
| Solver only | Solver Studio | Post a Task | Solver Studio |
| Both | Solver Studio | Publisher Studio | Publisher Studio; Solver Studio |

Final acceptance checklist: [comprehensive testing criteria](FORGE_FINAL_COMPREHENSIVE_TESTING_CRITERIA.md). Marketplace actions never appear in My Dashboard.

Guests receive Browse Tasks/Post a Task after the existing session check; the authenticated dashboard dropdown remains hidden for guests. Public task cards, categories, search and browse links remain available. The lower publisher CTA follows the publisher completion state too. Publisher Studio's existing prominent Post a Task action and Solver Studio's existing Browse Tasks action are unchanged.

The navbar no longer imports the broad dashboard link list. Browse Tasks, Post a Task, My Posted Tasks and My Proposals are absent from both desktop/mobile dropdown markup. Their routes, pages, contextual shortcuts and Studio sidebar entries are retained. Active Studio navigation recognizes the corresponding existing posted/proposal route family without matching similar-prefix routes.

## State and security

- PublicShell continues to own the existing authenticated session. A FORGE-only loader requests the existing bearer-authenticated `GET /api/tasks/profiles/me`; it derives completion using the existing `forgeRoleComplete` function and backend profile fields.
- One context supplies the header and landing action children. It does not create a second session/authentication system. No localStorage/sessionStorage role flags or client authorization were added.
- Initial authentication/profile resolution renders placeholders rather than guessing that an authenticated user has no completed role. Errors hide My Dashboard and retain landing retry controls; they never masquerade as incomplete onboarding.
- Snapshot ownership follows the current session object. Account changes and subsequent login cannot reuse an earlier session's role snapshot. Cleanup cancels requests; aborted/late results are ignored.
- Successful `saveForgeProfile` emits a local invalidation event only after the backend response succeeds. Mounted navigation immediately reloads persisted completion. Focus revalidates changes made in another tab; remount/page refresh reads the backend again. Failed saves do not emit a completion event or optimistically grant a Studio link.
- Loading state reserves two hero action positions and uses existing button classes. Desktop dropdown/mobile drawer markup and Studio sidebar styling are reused. No unrelated marketplace navigation is changed, and non-FORGE pages do not request FORGE role data.

## Exact changed files

Implementation added:

- `apps/web/src/services/forge-navigation-policy.ts`
- `apps/web/src/components/tasks/forge-navigation-state.tsx`
- `apps/web/src/components/tasks/forge-landing-actions.tsx`

Implementation modified:

- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/components/tasks/task-landing.tsx`
- `apps/web/src/services/forge-profile-api.ts`

Tests:

- Added `tests/frontend/forge-role-navigation.cjs`.
- Updated `tests/frontend/forge-acceptance-regressions.cjs` to check Studio-only dropdown destinations and all role/loading/error states.
- Updated only the landing SSR assertion in `tests/analytics/forge-enhancement-http.py`: initial HTML now waits for session/profile resolution instead of claiming four universal actions. Its analytics/API checks were not changed or rerun for this UI-only correction.

Documentation:

- `docs/testing/FORGE_ROLE_NAVIGATION_20261212.md` (this report)
- `docs/structure.md`
- `docs/frontend-flow.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/database/BE_TSM_06_08_DELIVERY_REPORT.md`
- `workflow.md`

File-only pre-change copies/hashes are in ignored `tmp/forge-role-navigation-20261212/`; no Git/index inspection was used. The persistent Studio sidebar, Studio overview components, dashboard page adapters and shared authentication implementation were not edited.

## Verification evidence

| Check | Actual result |
|---|---|
| `node tests/frontend/forge-role-navigation.cjs` | Passed all four role combinations; incomplete required shared/solver fields; exactly two hero destinations; contextual lower CTA; loading/error rendering; active route boundaries |
| Real role-loader controlled lifecycle tests | Passed guest/no-fetch, backend response loading, successful onboarding invalidation, focus refresh, account switch/aborted stale result, logout/relogin, error/retry, non-FORGE no-fetch and failed-save isolation |
| Existing FORGE frontend regressions | Passed, including 360 header session/context/role/drawer cases, 6 Studio/sidebar cases, existing analytics/permission/feedback/download checks |
| `npm.cmd --prefix apps/web run typecheck` | Passed |
| ESLint on all six changed/added implementation files | Passed, no errors/warnings |
| Production build | Passed: 81 static pages generated; all existing dynamic routes retained |
| Actual authenticated browser/viewport tests | Not performed: browser initialization failed before a tab could be connected |

The lifecycle tests inject controlled backend responses and use a small effect scheduler; they are not claims of signed-in browser verification or changes to real accounts. Desktop/mobile checks cover actual rendered React markup, link policy and disclosure/drawer branches; viewport layout/touch interaction remains manual acceptance.

The browser skill bootstrap returned `Mcp error -32602: js: codex/sandbox-state-meta: missing field sandboxPolicy`. No credentials/cookies were extracted and no authentication workaround was used.

Production verification uses the existing isolated source copy with the installed dependency junction, single worker and 1536 MiB Node heap. Free space before starting: 4.78 GiB. Source parity was checked against the current `apps/web/src`; no application configuration was changed for the build.

## Manual acceptance

With existing services running, open [FORGE](http://localhost:3000/tasks). Verify the table above as a guest and with existing no-role, publisher-only, solver-only and dual-role accounts. A role is complete only when the existing required shared fields and that role's extension are complete; a role row alone is insufficient.

1. On a slow connection, verify placeholders during session/profile loading, with no briefly incorrect Studio/entry links. On profile failure, verify Retry actions and successful recovery.
2. Save [Publisher Profile](http://localhost:3000/dashboard/tasks/publisher/profile) or [Solver Profile](http://localhost:3000/dashboard/tasks/solver/profile). Confirm the mounted header updates without reloading. Return to FORGE: only the corresponding entry action should be replaced.
3. Refresh, logout, and login again; switch accounts. Confirm an earlier account's role actions do not appear. Saving an invalid profile must not change navigation.
4. Open both header desktop dropdown and mobile drawer. Verify no My Posted Tasks/My Proposals entries and no duplicate Studio entries. Check keyboard focus/Escape and mobile touch behaviour.
5. Confirm [Publisher Studio](http://localhost:3000/dashboard/tasks/publisher) still prominently links to Post a Task and its sidebar opens [My Posted Tasks](http://localhost:3000/dashboard/tasks/posted).
6. Confirm [Solver Studio](http://localhost:3000/dashboard/tasks/solver) still prominently links to Browse Tasks and its sidebar opens [My Proposals](http://localhost:3000/dashboard/tasks/proposals).
7. Verify existing direct URLs/auth redirects and discovery/search, then visit TROVE, RELAY and HAVEN to confirm no FORGE dropdown is introduced there.

No database migration or backend blocker was identified. Remaining acceptance is the actual signed-in browser and viewport sequence above, blocked in this agent session by browser tool initialization.

## Final service status

No development services were started or stopped for this correction. Final read-only inspection found no listeners on ports 3000, 5000 or 8000. The build completed successfully with the isolated candidate source matching the current frontend source. The existing multiple-lockfile workspace-root warning remains; no unrelated configuration was changed.
