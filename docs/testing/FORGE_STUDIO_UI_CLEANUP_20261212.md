# FORGE final Studio UI cleanup â€” 12 December 2026

## Changes and verified causes

- Removed `TaskDashboardNav` imports/render sites from Manage Tasks, My Proposals, publisher proposal review and the participant workroom. These were the four production render sites; all are inside the existing persistent Studio layout. The row is removed from markup, not hidden with CSS. Its margins therefore no longer reserve space. Sidebars, route adapters, filters, records, charts and API calls remain in place.
- Publisher task-management eyebrow is now **Publisher Studio** and its page/document title is **Manage Tasks**. Solver proposal eyebrow is **Solver Studio** and its heading remains **My Proposals**. Publisher breadcrumbs and the Studio overview shortcut use Manage Tasks consistently; URLs are unchanged.
- Reproduced the logo defect on the running frontend: `/CONFLUMIX_nav.png` returned a valid 144,857-byte PNG, 1001 Ã— 191. The cached `/_next/image?url=%2FCONFLUMIX_nav.png&w=256&q=75` response returned HTTP 200 / `image/webp`, but **all 6,678 bytes were zero** (`x-nextjs-cache: HIT`). Both Pillow and Sharp rejected it. The 384-pixel optimized variant decoded normally. This explains a broken-logo icon despite HTTP 200 and differing results by responsive image variant/browser cache. The cause of the cache corruption itself cannot be established from this evidence.
- Existing shared PublicShell header/footer images now use the same original PNG directly (`unoptimized={isForgeContext}`) on FORGE routes. No new logo, duplicate navbar, image fallback loop, credential change or auth workaround was added. Other marketplace image optimization is unchanged. Updated `/tasks` HTML was verified to contain direct logo `src` values and no optimized `srcset`; the cookie-free PNG response decoded successfully. Existing unused optimizer artifacts were not deleted.
- Oversized submission controls came from `.submission-form input` assigning `width:100%`, `min-height:46px` and text-field padding to every input, including file-selection checkboxes. That selector now excludes checkbox/radio/file inputs. Scoped execution-file classes provide an 18-pixel checkbox, a 44-pixel label touch area, bounded file-input width and a compact 36-pixel file-selector button. Upload/select/download handlers, allowed MIME types, attachment IDs and lifecycle operations are unchanged.

## Exact changed files

Implementation (nine files):

- `apps/web/src/components/tasks/posted-tasks-page.tsx`
- `apps/web/src/components/tasks/my-proposals-page.tsx`
- `apps/web/src/components/tasks/proposal-review-page.tsx`
- `apps/web/src/components/tasks/task-workroom-page.tsx`
- `apps/web/src/components/tasks/task-execution-files.tsx`
- `apps/web/src/components/tasks/forge-studio-page.tsx`
- `apps/web/src/app/dashboard/tasks/posted/page.tsx`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/app/forge.css`

Verification:

- Added `tests/frontend/forge-studio-ui.cjs`: rendered headings, four removed row sites, retained checkbox/upload/download markup, scoped CSS constraints, and actual Next Image direct-source props.
- Updated `tests/frontend/forge-acceptance-regressions.cjs` only so its Next Image adapter consumes the `unoptimized` prop instead of leaking that non-DOM property onto its test `<img>`.

Documentation:

- `docs/testing/FORGE_STUDIO_UI_CLEANUP_20261212.md` (this report)
- `docs/structure.md`
- `docs/frontend-flow.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/database/BE_TSM_06_08_DELIVERY_REPORT.md`
- `workflow.md`

Task baseline copies/hashes: ignored `tmp/forge-studio-cleanup-20261212/`. No Git/index commands were used. No database operations/migrations, approved academic document edits, business-rule changes, dependency installation or shared notification work were performed.

## Verification

| Check | Actual result |
|---|---|
| `node tests/frontend/forge-studio-ui.cjs` | Passed: headings/row absence, file-control markup/CSS and Next Image original-source props |
| `node tests/frontend/forge-role-navigation.cjs` | Passed: all four role combinations and controlled navigation lifecycle cases |
| `node tests/frontend/forge-acceptance-regressions.cjs` | Passed: existing analytics, permission, feedback, download, 360 navbar cases and Studio/sidebar checks |
| Frontend typecheck | Passed |
| ESLint on all eight changed TS/TSX implementation files | Passed; no errors/warnings |
| Production build | Passed: 81 static pages generated; existing dynamic routes retained; isolated candidate matches current frontend source |
| Logo resource investigation | Actual raw/optimized HTTP responses and Pillow/Sharp decoding; no cookies/credentials used |
| Updated live FORGE logo markup | Direct PNG header/footer sources, no optimizer srcset; PNG HTTP 200 and decode passed |
| Authenticated browser / Incognito viewport acceptance | Not performed; browser skill bootstrap failed before connecting a tab |

Production verification uses the existing isolated source candidate/dependency junction, one worker and a 1536 MiB Node heap. Free space before build: 3.81 GiB. Application configuration was not changed for verification. Existing running development services were reused for read-only resource checks; none was started/stopped by this task.

The browser tool returned `Mcp error -32602: js: codex/sandbox-state-meta: missing field sandboxPolicy`. Resource checks without cookies reproduce the image failure condition relevant to a fresh Incognito session; they are not a claim of operating an actual Incognito browser or testing an authenticated viewport. No cookies/tokens were extracted or forged.

## Manual verification URLs

1. Publisher: [Manage Tasks](http://localhost:3000/dashboard/tasks/posted). Confirm Publisher Studio eyebrow, Manage Tasks heading, no horizontal personal-dashboard row, unchanged sidebar/filters/charts.
2. Solver: [My Proposals](http://localhost:3000/dashboard/tasks/proposals). Confirm Solver Studio eyebrow, unchanged My Proposals heading, no horizontal row and a working navbar logo after refreshing the current page. Cache clearing/sign-out is not required by the fix.
3. Open a task's publisher proposal-review page and participant workroom through their existing sidebar/contextual links. Confirm no old navigation row or leftover gap, and unchanged navigation destinations.
4. From an authorized selected solver's workroom, open Submit Work. Upload selection and Include with deliverable controls should fit at desktop/mobile widths. Confirm keyboard focus and label touch targets, preserved file download/selection and ordinary submission behaviour. Do not create artificial task activity solely to check presentation.
5. Repeat in a normal and fresh Incognito session using existing authorized accounts. Verify the logo request uses `/CONFLUMIX_nav.png`, responds `image/png`, and no 256-pixel optimizer request is used for the FORGE logo.

Remaining acceptance: actual signed-in desktop/mobile and Incognito visual checks. Existing records and routes were preserved; no database blocker was identified.


## Final services

Existing developer-owned services remain running and were not restarted/stopped: web3000 PID1164, API5000 PID7912, analytics8000 PID8888. Live FORGE page/image responses returned200; API `/health` and analytics `/health` returned200. The production build retained the existing multiple-lockfile workspace-root warning; no unrelated configuration change was made to suppress it.
