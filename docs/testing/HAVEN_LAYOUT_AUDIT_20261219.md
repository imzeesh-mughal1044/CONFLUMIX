# HAVEN-wide layout stabilization — 19 December 2026

The lead explicitly expanded presentation scope from individual page repairs to all HAVEN pages. Inspected the actual route tree, public donation components, Organization Studio/needs/profile/matching components, existing CSS, UX brief, operational flow/security notes and installed Next.js CSS guidance. Existing working-tree changes were retained. Git remained read-only.

## Shared correction

HAVEN combines an older donation/demo interface with newer persisted organization/need/matching pages. Their separate styles had inconsistent heading scales, sidebar breakpoints, filter alignment, form/fieldset spacing and chart-table sizing. The closed mobile resource filter drawer could appear during viewport transitions and still needed reliable focus containment/restoration. Chart rendering also placed normal comparison series on top of one another as if stacked, and a one-observation line had no visible point.

Added **HavenLayout**, reused by layouts under `/donations`, `/dashboard/donations` and `/insights/donations`. Its shared stylesheet is strictly scoped beneath `.haven-layout`; styles may remain loaded after client navigation without targeting another marketplace. Existing global/public/FORGE stylesheets are untouched.

- Consistent 28–38px page headings, compact discovery sections, readable body text and natural long-text wrapping.
- Consistent desktop workspace columns and compact mobile Studio navigation, with every original destination retained.
- Stable form grids, fieldsets, labels, textareas, file controls, filters, notices, action rows, metrics and need cards.
- Readable chart-table columns with internal scrolling and visible keyboard focus; private document icons retain their small width so filenames have room.
- Mobile resource filters remain hidden when closed, contain Tab/Shift+Tab, close on Escape and restore focus; resizing to desktop releases the scroll lock.
- Existing chart data/calculations stay unchanged. Standard comparison bars are now grouped, explicitly stacked charts remain stacked, and line charts show single-observation markers. Tables remain the accessible numeric representation.
- Removed internal `DON-xx` requirement IDs from remaining user-facing HAVEN labels, including legacy retained components. Requirement IDs remain in specifications and traceability documents.

No routes or features were removed; no matching eligibility, ranking, allocation, claim, handover, quantity, verification, payment, API, database or Python business rule changed. Demo limitations and unavailable persistence remain visible. A layout improvement does not make a demo workflow production-ready.

## Route/component coverage

All rows below were captured and geometrically checked at **1920, 1440, 1024, 768 and 390px**. Dynamic identifiers use existing demonstration records or explicitly controlled private responses.

| Surface | Route |
| --- | --- |
| HAVEN landing | `/donations` |
| Resource discovery | `/donations/resources` |
| Resource detail | `/donations/resources/[resourceId]` |
| Resource request | `/donations/resources/[resourceId]/claim` |
| Resource authoring | `/donations/new` |
| Resource edit | `/donations/[resourceId]/edit` |
| Public need discovery | `/donations/needs` |
| Public need detail | `/donations/needs/[needId]` |
| Need authoring | `/donations/needs/new` |
| Organization registration | `/donations/organization/register` |
| Studio overview | `/dashboard/donations` |
| Organization profile | `/dashboard/donations/profile` |
| Organization needs | `/dashboard/donations/needs` |
| Managed need detail | `/dashboard/donations/needs/[needId]` |
| Need edit | `/dashboard/donations/needs/[needId]/edit` |
| Matching, organization view | `/dashboard/donations/matching` |
| Matching, seller view | `/dashboard/donations/matching?role=seller` |
| Claims management | `/dashboard/donations/claims` |
| Bulk workspace | `/dashboard/donations/bulk` |
| Import/export | `/dashboard/donations/import-export` |
| Handover | `/dashboard/donations/handover/[handoverId]` |
| HAVEN insights | `/insights/donations` |

## Verification and evidence

`tests/frontend/haven-layout-audit.cjs` passed **110 route-variant/viewport cases**, with no document overflow, no tested narrow heading, bounded heading sizes and correctly sized profile document icons. Creation forms were checked in their initial ready state; edit forms and record-driven pages used populated records. Additional checks passed for empty need lists, profile/Studio/need/form/matching service errors, keyboard category search/selection/Escape, resource preview/close, and mobile filter visibility, focus containment, Escape/focus return and desktop resize unlock.

The harness mounts real routed component families, OrganizationShell, forms and charts. It uses existing local demonstration data, controlled private API/auth responses, and an outer shell/navigation adapter. Local image assets are served from the repository. It blocks external requests and operational API writes. This is **controlled browser acceptance, not genuine authenticated acceptance** or proof of persisted ownership/fulfillment. The full global authenticated header is separately covered by existing navigation tests. Representative desktop/mobile captures were visually inspected; all 110 combinations received automated geometry checks.

Other checks:

- `tests/frontend/haven-chart-layout.cjs`: grouped bars stay inside the plot, stacked geometry stays distinct, single-observation lines have markers, keyboard table regions and loading/error/empty frames passed.
- Matching-specific populated/state suite: six groups passed, including five widths and seller/search/refresh/empty/failure/analytics behavior using mocked services.
- Navigation: 576 checks passed; shared notification suite passed; cumulative FORGE render/contract suite passed, including 360 header contexts and 84 role/lifecycle cases.
- Fresh live public smoke run passed HTTP/headings/no-document-overflow at five widths for TROVE, RELAY, FORGE, HAVEN landing and HAVEN needs. This does not certify asynchronous private data/media loading or protected workflows.
- Frontend typecheck passed. Lint: zero errors, four existing warnings. `git diff --check` passed.
- No production build attempted: disk free space measured approximately **0.12 GiB**. The earlier clean-build limitation remains open. No unrelated files or caches were deleted to conceal this constraint.

Artifacts: ignored `tmp/haven-layout-audit/` contains `before-results.json`, `after-results.json`, full captures for every variant/width, current top-of-page previews and empty/error/preview examples. Initial baseline captures did not serve local images correctly; compare baseline layout, not image-loading behavior. Later captures use the actual local assets. This task does not claim to fix the production media pipeline.

Examples: [Resource browser, phone](../../tmp/haven-layout-audit/after-top-resources-390.png), [need authoring, desktop](../../tmp/haven-layout-audit/after-top-need-new-1440.png), [Studio profile, phone](../../tmp/haven-layout-audit/after-top-profile-390.png), [claims, phone](../../tmp/haven-layout-audit/after-top-claims-390.png), [import/export, phone](../../tmp/haven-layout-audit/after-top-transfer-390.png).

## Changed files and boundaries

New application files: `components/donations/haven-layout.tsx`, `haven-layout.css`, and `layout.tsx` under the three route families above. Functional UI changes: `donation-browser.tsx` for drawer focus/resize handling; `organization-analytics.tsx` for chart presentation/accessibility. Copy-only requirement-label cleanup: `donation-bulk-management.tsx`, `donation-claims-management.tsx`, `donation-dashboard-page.tsx`, `donation-handover-page.tsx`, `donation-import-export.tsx`, `donation-matching-page.tsx`, `donation-resource-claim.tsx`. Earlier changes to landing, matching and other working-tree files predate this HAVEN-wide group and are preserved.

New tests: `haven-layout-audit.cjs`, `haven-chart-layout.cjs`. Documentation: this report, structure/frontend/backend flow notes, security tracker, Data Science checklist and workflow journal. DON-01–DON-14 presentation and existing analytical surfaces retain their source/denominator/availability boundaries; no new server-side academic completion is claimed. No migration is needed or approved; address archival remains unapplied.

No application service was started/stopped/restarted by this group. Existing web port 3000 PID1916, API port 5000 PID19084 and analytics port 8000 PID15364 remained available; `/privacy`, `/health`, `/health` returned HTTP 200. Task-owned browser processes closed. Genuine authenticated owner/member/other-account workflows remain pending approved account access and project-lead manual testing.
