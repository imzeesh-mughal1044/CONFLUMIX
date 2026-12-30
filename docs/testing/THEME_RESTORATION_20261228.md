# Theme restoration — 28 December 2026

## A. Root cause

The preceding sidebar refinement introduced `@media (prefers-color-scheme: dark)` in `components/system/workspace-navigation.css`. It assigned dark analytical palette values to all management sidebars, workspace identities and management toolbars. An operating-system preference therefore recoloured navigation even though no global application dark theme existed. This was an unintended design change. The prior sidebar handover's description of that behavior as supported sidebar dark mode is superseded by this report.

Inspection covered the saved pre-refinement source in `.tmp/sidebar-standardization/before`, read-only Git diffs, root layout imports, global/Tailwind variables, original TROVE sidebar rules and both existing local analytical theme implementations. `globals.css` is byte-identical to its saved pre-refinement copy (SHA256 `C488EF40CD0667DB8858A386BC2C84F54A85BCCB40B0AB261A282943BF9911A8`). No global theme provider was replaced.

## B. Original tokens

| Element | Original value restored or retained |
|---|---|
| Sidebar surface | `#ffffff` |
| Navigation text | `#355457` |
| Workspace heading / active indicator | `#0b5d63` |
| Selected and hover background | `#e2f0f0` |
| Selected text | `#063a3e` |
| Section headings | `#6a7e80` |
| Sidebar edge | `#d4e0e0` |
| Identity divider | `#dfe8e8` |
| Section spacing / identity padding | `18px` / `8px 10px 18px` |

The existing 44px minimum navigation rows, 20px icons, original responsive sidebar width and thin scrollbar remain. Identity images stay 44px, aligned beside naturally wrapping names; names retain the compact 0.95rem/650 treatment from the branding improvement.

## C. Corrections

Removed the unsolicited OS-dark navigation override without adding a global light-mode override. Removed the new inline identity card background/padding and toolbar panel padding/background, and restored the existing primary Community action treatment. Shared management navigation retains TROVE teal states; the previous removal of RELAY's orange management overrides remains. Public marketplace branding, semantic status colours and chart palettes are untouched.

Existing FORGE `.fi-page` and HAVEN `.hi-page` light/dark/System selectors and their palettes remain. Inspection found their selected appearance previously existed only in component state and reset on refresh. A shared `useAnalyticalTheme` external-store hook now saves only the non-sensitive analytical appearance in `conflumix.analytical-theme`; both local panels reuse it. Server snapshots retain the original System default, browser hydration then reads the saved preference, and blocked Storage falls back to an in-memory preference. This does not theme the shell or grant access.

## D. Preserved improvements

Actual owner-scoped shop/profile images and names, genuine initials fallback, async identity isolation, long-name wrapping, semantic SVG icons, consistent icon dimensions, labels, routes, badges, role gating, keyboard focus and responsive drawer behavior are preserved. The organization API has no logo field; HAVEN continues to show genuine organization initials rather than inventing a logo or displaying a private document.

## E. Corrective files

- `apps/web/src/components/system/workspace-navigation.css`
- `apps/web/src/components/system/theme-select.tsx`
- `apps/web/src/components/tasks/forge-intelligence-page.tsx`
- `apps/web/src/components/donations/haven-intelligence.tsx`
- `tests/frontend/workspace-sidebar.cjs`
- `tests/frontend/theme-restoration.cjs`
- `docs/testing/THEME_RESTORATION_20261228.md`
- `docs/testing/WORKSPACE_SIDEBARS_20261228.md`
- `docs/testing/evidence/THEME_RESTORATION_20261228.json`
- `docs/testing/evidence/WORKSPACE_SIDEBAR_ACCEPTANCE_20261228.json` (marked historical/superseded)
- `docs/structure.md`, `docs/frontend-flow.md`, `docs/backend-flow.md`
- `docs/CONFLUMIX_SECURITY.md`, `docs/data-science/IMPLEMENTATION_CHECKLIST.md`, `workflow.md`

Next also regenerated its `apps/web/next-env.d.ts` type references during build/dev startup; this generated file was not manually edited and its final contents match HEAD. Local snapshots, diagnostics and browser artifacts remain in ignored `.tmp/theme-restoration/`.

Unrelated API, analytics reliability and other working-tree changes are preserved. No database/schema/migration, analytical calculation, business record, showcase dataset, credential, Git or deployment change is part of this correction.

## F–I. Acceptance evidence

Final results are recorded below from serial verification. Earlier interrupted runs and screenshots with loading content do not count as complete page acceptance. The first concurrent verification attempt exhausted the local machine's memory; its build failed with a native allocation error. Subsequent checks ran serially.

Completed code checks:

- `npm --prefix apps/web run typecheck`: PASS.
- Targeted ESLint on the three corrected TSX theme files: PASS, zero warnings.
- Isolated `CONFLUMIX_VERIFY_BUILD=1 npm --prefix apps/web run build`: PASS, 123/123 static pages. Existing multiple-lockfile/workspace-root warning remains.
- `forge-role-navigation.cjs`, `forge-studio-ui.cjs`, `account-navigation.cjs` (576 checks), `haven-navigation.cjs`: PASS. These are controlled source/lifecycle tests; authenticated browser coverage is recorded separately.

Browser scripts store sanitized results and screenshots under ignored `.tmp/theme-restoration/`. Final runs suppress prospective engagement collection in the test browser; existing application ingestion and analytical calculations remain unchanged. Sessions use ordinary Supabase website login with approved external credentials, without cookie/token export or manual sign-in requests.

### F. Authenticated workspaces

`node tests/frontend/workspace-sidebar.cjs`: PASS, 80/80 checks, zero browser exceptions and zero failures.

| Workspace | 1920 / 1440 / 1024 / 768 / 390, each under light and dark device preferences |
|---|---|
| TROVE Seller Center | PASS |
| RELAY Professional Seller Center | PASS |
| RELAY Community Listings | PASS |
| FORGE Publisher | PASS |
| FORGE Solver | PASS |
| HAVEN Organization Studio | PASS with saved secure HAVEN configuration |
| HAVEN Resource Workspace | PASS |
| HAVEN Contributor Workspace | PASS |

Computed CSS checks assert the exact white sidebar, original navigation text, pale active background, teal indicator and muted section heading. All 80 viewport checks found zero document overflow and zero broken identity images. Minimum measured navigation-link contrast was **7.61:1**. Image loading, distinct icons, keyboard focus, drawer trapping/Escape/reopening, scroll and existing destination/Back navigation checks passed. Contributor tabs retain their intentional contained horizontal scroll on small screens. Source preservation is not substituted for this rendered evidence.

Original TROVE and corrected screenshots were visually compared; mobile contact sheets for all eight roles were also inspected. Saved references are `.tmp/sidebar-standardization/baseline/trove-1440.png`, `.tmp/theme-restoration/workspaces/` and `.tmp/theme-restoration/review/`. The extra height required for real identity images remains; the original sidebar width and navigation sizing are preserved. Some workspace screenshots capture asynchronous body loading, so these prove navigation/identity acceptance rather than complete business-content acceptance.

Sanitized retained evidence: [theme restoration checks](evidence/THEME_RESTORATION_20261228.json). The old sidebar evidence is explicitly marked superseded.

### G. Existing analytical themes

`node tests/frontend/theme-restoration.cjs --group=analytics`: PASS, **27 checks**, zero browser/hydration errors, zero failed checks, zero overflow and zero remaining loading messages in captured pages.

FORGE Publisher and HAVEN Organization panels each passed explicit Light, Dark and System selection, computed surface-token checks, and persistence after refresh. FORGE also retained Dark after navigation to TROVE and back. Both actual analytical pages were captured under both OS preferences at all five requested widths, with settled cards/tables. Their original dark palette stays scoped to the analytical panel; the same rendered views retain white management sidebars and shared headers. Desktop light/dark analytical screenshots were visually inspected.

The test waits for actual React event handlers and the selected theme attribute before asserting CSS. An earlier attempt interacted with server-rendered controls before hydration and is not counted as a theme failure. An isolated public hydration diagnostic also passed all six sampled home/mode/login routes without warnings. Early mixed runs with warnings/timeouts are superseded by the final bounded batches; final public/account coverage is recorded below.

The appearance preference persists in this browser, shared between the two existing analytical consumers; there is no new global dark-mode provider or site-wide theme toggle. Browser Storage restrictions permit a session-only fallback.

### H. Whole-site sampling and final checks

All batches used actual local Chrome, the five requested viewport widths and both device preferences. Captures wait for loading messages to clear; complete page captures below contained no remaining loading messages or document overflow.

| Batch | Actual surfaces | Recorded checks | Result |
|---|---|---:|---|
| public1 | Homepage, TROVE landing, RELAY landing | 30 | PASS, no browser/hydration errors |
| public2 | FORGE landing, HAVEN landing, TROVE browse and an actual persisted product detail | 40 | PASS, no browser/hydration errors |
| public3 | RELAY browse and an actual persisted detail, public HAVEN resources, login form | 40 | Visual checks completed; warning gate exit1 for one login hydration warning |
| account | Authenticated profile/forms, notifications, mobile navigation dialog and account dropdown | 21 | PASS, no browser/hydration errors |

Together with workspace and analytical checks, **238 browser check records** are retained in the sanitized evidence summary. This is not a claim that every marketplace transaction or all application routes were exercised. Public cards/details, headings, search/filter inputs, buttons, semantic states, headers/context navigation, footers, analytical tables and charts, account controls and navigation overlays were inspected in rendered pages. Shared dialog/toast/status styles and unaffected public component source remain unchanged. The expanded sidebar icon map has zero collisions with existing public category icon names.

Manual visual review included the original/corrected TROVE reference, mobile contact sheets for all eight roles and public batches, desktop analytical panels in light/dark, and the open account dropdown. Screenshots and local contact sheets remain ignored under `.tmp/theme-restoration/` rather than being committed as browser artifacts. No Git write or deployment occurred.

Typecheck, targeted ESLint, production build and the four relevant existing frontend test scripts all passed as recorded above. `git diff --check` on corrective tracked files passed; Git emitted only existing CRLF normalization notices. No application source changed after the successful production build; subsequent changes refine browser timing/reporting and documentation.

### I. Limits and remaining findings

1. **Intermittent login hydration warning:** public3 recorded one React attribute-mismatch warning on `/auth/login`, so that batch's error gate returned1. No login/auth form source changed. Three subsequent fresh login-page loads, including the same viewport/device-preference cycle, did not reproduce it; focused diagnostics are in `.tmp/theme-restoration/hydration-diagnostics-final.json`. Normal approved account sign-in and all workspace authentication passed. This warning is reported, not claimed resolved. Theme switching/refresh/navigation checks themselves produced no hydration warnings.
2. **Existing RELAY mobile count wrapping:** at390px, the public browse listing-count label is cramped beside Filters. All12 `.reuse-toolbar` rules match the saved pre-refinement CSS after normalizing line endings, and `reuse-browser.tsx` is unchanged. This is outside the introduced navigation/theme regression and was left intact to preserve the requested scope. Zero horizontal overflow does not mean this text-layout issue is absent.
3. HAVEN's organization contract has no logo field; genuine organization initials remain. No fabricated organization image was added.
4. Coverage is Chrome viewport sampling, not physical-device/all-browser acceptance or exhaustive modal/transaction-state testing. Some navigation screenshots show asynchronous workspace-body loading; settled broader content is covered by the separate batches above. Existing non-blocking multiple-lockfile build warning remains.

The local machine's memory limit required serial tests and bounded batches. Controlled web configuration-watcher restarts released only the CONFLUMIX dev cache without changing source contents or restarting API/analytics. Temporary browser processes were closed. Final service status is recorded below.

| Established service | Port | Final PID | Final HTTP |
|---|---:|---:|---:|
| Next.js web | 3000 | 21256 | 200 at `/` |
| ASP.NET API | 5000 | 5344 | 200 at `/health` |
| FastAPI analytics | 8000 | 7212 | 200 at `/health` |

All three remain running for manual acceptance; status was checked at2026-12-28T10:47:14+05:00. The final check found no remaining task browser-test Node process. The user's browser was not stopped or accessed for session extraction. No migration, marketplace/showcase edit, payment, Git write or deployment was performed.
