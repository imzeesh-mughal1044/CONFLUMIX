# Shared account layout correction — 19 December 2026

Scope: correct populated account presentation alongside the [approved three-layer navigation](ACCOUNT_NAVIGATION_20261219.md). Current branch and all earlier uncommitted work were preserved. Git operations were read-only. No business logic, routes, APIs, database changes or migrations.

## Root cause and correction

`public.css` defines the older `.dashboard-feed > a` as a three-column grid: `14px minmax(0,1fr) auto`, with a 12px marker column on phones. The new dashboard supplied three direct children — title, description, metadata — without the marker expected by that layout. Consequently the title occupied the marker column. Existing wrapping rules broke it into individual characters. This was a fixed grid-track mismatch, rather than an intrinsic font or flex-shrink defect.

The dashboard now groups title/description as one content child and time/status as another. A dedicated `.account-journey-entry` rule, scoped beneath `.account-dashboard`, uses `minmax(0,1fr)` plus bounded metadata, explicit `min-width:0`, normal word breaking and emergency wrapping for unbroken content. At 768px and below metadata flows beneath the content and may wrap. No fixed row height, hidden overflow or text truncation is used. Existing borders, padding, typography and colors are retained; the legacy feed CSS remains untouched.

The seven-page inspection also exposed settings markup without matching CSS rules. Scoped `.settings-page` rules restore themed panels, labeled inputs, readable account details, section links, spacing and responsive columns using existing tokens and button styles. Dashboard financial cards now choose columns from available content width instead of squeezing four columns beside the sidebar. Notification title/time can wrap without shrinking each other excessively. Review tabs wrap within their account page instead of clipping the final label. Marketplace-owned selectors and stylesheets are unchanged.

## Populated visual evidence

Real React account components were mounted in Chrome with explicitly controlled identity, services and shell boundaries. Fixtures include four marketplaces, long titles/descriptions, reviews, financial records, notifications, saved addresses, public listings and settings. No real user data or writes were used. The test loads the authored global/public/FORGE styles and the new scoped stylesheet; it does not reproduce the complete authenticated Next.js runtime or compiled Tailwind output. The separate navigation browser suite mounts the real shared shell/hooks with controlled identity APIs.

| Page | 1920 | 1440 | 1024 | 768 | 390 |
| --- | --- | --- | --- | --- | --- |
| Personal Dashboard | Pass | Pass | Pass | Pass | Pass |
| My Profile | Pass | Pass | Pass | Pass | Pass |
| Public profile | Pass | Pass | Pass | Pass | Pass |
| My Activity | Pass | Pass | Pass | Pass | Pass |
| Orders & Transactions | Pass | Pass | Pass | Pass | Pass |
| Reviews & Feedback | Pass | Pass | Pass | Pass | Pass |
| Account Settings | Pass | Pass | Pass | Pass | Pass |

Pass here means populated **controlled** layout captures with no document overflow, tested text clipping or dashboard content/metadata overlap. The short dashboard row must have a readable title width and remain below 190px tall. Profile edit forms were additionally captured without overflow at all five widths. Screenshots were inspected, including all seven mobile pages and focused desktop/tablet dashboard and settings views; this is not authenticated acceptance.

Measured short-row results: desktop title width **14px → 578px** and row height **399px → 80px** at 1440px; phone title width **12px → 324px** and height **539px → 101px** at 390px. Measurements reflect these fixtures and the authored stylesheet harness.

Local ignored artifacts (retain with the working tree for review):

- [Before: dashboard 1440px](../../tmp/account-layout-review/before-dashboard-1440.png), [after: dashboard 1440px](../../tmp/account-layout-review/after-dashboard-1440.png), [after: focused activity feed](../../tmp/account-layout-review/after-feed-1440.png).
- [Before: dashboard 390px](../../tmp/account-layout-review/before-dashboard-390.png), [after: dashboard 390px](../../tmp/account-layout-review/after-dashboard-390.png).
- [After: settings 390px](../../tmp/account-layout-review/after-settings-390.png), [after: reviews 390px](../../tmp/account-layout-review/after-reviews-390.png).
- All page/width screenshots and before/after measurement JSON: `tmp/account-layout-review/`. Initial baseline captures predate the fix and omit FORGE global CSS; final captures include it. The reproduced 14/12px marker-grid cause is independently present in the supplied screenshot and source.

## Regression results

- `node tests/frontend/shared-account-layout.cjs`: 35 populated controlled page/width checks plus five profile edit captures; passed.
- `node tests/frontend/shared-account-render.cjs`: 13 controlled ready/empty/loading/failure and financial/feedback cases; passed.
- `node tests/frontend/account-navigation.cjs`: 576 eligibility/destination/active-state checks; passed.
- `node tests/frontend/account-navigation-browser.cjs`: 12 controlled browser checks; passed again, covering five-width dropdown positioning, internal scroll, keyboard/focus/outside dismissal, mobile parity, account switching, failures/recovery and logout.
- Shared notification navigation suite and cumulative FORGE acceptance render/contract suite: passed, including 360 shared-header contexts and 84 role/lifecycle cases.
- `node tests/frontend/shared-account-visual.cjs`: fresh live public heading/HTTP/no-horizontal-overflow smoke checks passed at all five widths for TROVE, RELAY, FORGE, HAVEN and HAVEN needs. These are public layout smoke checks; asynchronous record loading, media, organization authorization, protected Studio/forms and complete business workflows are not certified. Some screenshots retain pending content/images; they do not establish successful data/media loading.
- `npm.cmd run typecheck`: passed. `npm.cmd run lint`: zero errors, four existing warnings.
- No production build was repeated: the preceding navigation task's clean-build limitation from disk exhaustion remains open. No claim of a clean production build.

## Changed files for this correction

Application: `shared-personal-dashboard.tsx` (group activity content/metadata and import scoped styles), `account-history-page.tsx` and `account-settings-page.tsx` (style imports), and new `shared-account-layout.css`, all under `apps/web/src/components/account/`.

Tests: new `tests/frontend/shared-account-layout.cjs`; `shared-account-render.cjs` ignores CSS imports in its Node rendering adapter; `shared-account-visual.cjs` waits for document readiness/fonts rather than requiring background requests to become idle.

Documentation: this report; `docs/structure.md`, `docs/frontend-flow.md`, `docs/backend-flow.md`, `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`, `docs/data-science/IMPLEMENTATION_CHECKLIST.md`, and `workflow.md`. Navigation files and the final universal/context/workspace structure are separately inventoried in the linked navigation report. No HAVEN-owned file was changed for this correction.

## Remaining acceptance and services

Approved demo-account configuration is unavailable. Populated genuine authenticated layouts, private workspace/business workflows and real account switching remain pending project-lead testing. Controlled fixtures must not be described as successful authenticated tests. The approved navigation remains unchanged: ten neutral personal links including Exchange Activity and personal My Insights; marketplace-specific participation links in context; eligible Your Workspaces separately grouped. General Marketplace Insights stays separate.

Existing developer-owned web PID 14448 on port 3000 and API PID 7300 on port 5000 were reused, remained HTTP 200 at `/privacy` and `/health`, and were not restarted or stopped. No listener on 8000, no application service started, and task-owned browsers closed. Address archival SQL remains prepared and unapplied for project-lead review. No new migration approval is requested.
