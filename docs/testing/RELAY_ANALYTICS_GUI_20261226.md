# RELAY analytics layout acceptance — 26 December 2026

Scope: RUS-10/RUS-12 and DS-03 presentation, all nine Professional analytics sections, the shared Community presentation, and the dashboard shop-settings panel. Existing Python calculations, source populations, suppression, ownership and lifecycle rules are preserved. This is a GUI correction, not a new analytical metric or database integration.

## Result

- Consistent KPI typography, borders, spacing and responsive grids; labelled 44px controls and locally styled checkboxes.
- Filters use a compact grid and grouped refresh/clear actions. Traffic-source options use readable event names and the merchandise chart labels its PKR series explicitly. Professional Reports retains its independent legacy filters and definitions.
- RELAY vertical category/histogram bars are capped at 48px, including legacy Professional charts. Horizontal activity comparisons retain their proportional lengths. Range graphics are bounded to 600px; chart plots retain fixed analytical heights.
- Methodology disclosures use compact plus/minus affordances. Definitions are grouped by topic instead of unlabelled paragraphs; observation tables and missing-data explanations remain accessible.
- The oversized dashboard shop-configuration disclosure is replaced by a compact Shop settings card and an explicitly opened, centered native dialog. The existing Store Settings anchor still works. Name, public contact, description, media controls, validation and save destination remain available. Persisted text—including the existing description shown in the request—was not rewritten. A description helper and character count clarify editing.
- Section-only changes use Next.js-supported native history integration. They retain the current report/filter state and update the shareable URL without a server navigation or another intelligence request. Initial page loads and actual data-filter changes retain their authenticated service boundary.

## Verification

Read-only Chrome tests use the existing approved local accounts through `tests/frontend/relay-resale-browser.cjs`. Credentials and tokens are neither printed nor included in captures/results. No accounts, records, events, payments, memberships or shop fields were created or changed.

| Check | Actual result |
| --- | --- |
| TypeScript `tsc --noEmit` | Passed after final TSX changes |
| Targeted ESLint, six changed TSX components | Passed |
| Professional: nine sections × 1440/1024/390px | 27/27 passed |
| Legacy Professional Reports: seven subreports × three widths | 21 states traversed/captured; no page overflow or JS errors in the containing traversal; representative visual spot-checks, not exhaustive pixel acceptance |
| Professional tab reuse/URL checks | Passed; no additional intelligence request per section change |
| Professional tab timings | Median 392ms, maximum 1725ms, including Playwright interaction/scrolling; not an API latency benchmark |
| Sparse vertical bars | All observed shared RELAY category/histogram widths ≤48px; legacy advanced bars capped at 48px; the existing legacy category cap was subsequently aligned from 56px to 48px in source |
| Methodology | Expand/collapse and Enter keyboard interaction passed at three widths |
| Trend checkbox | Checked/unchecked successfully against the real report |
| Shop dialog | Open, labelled fields, bounded width, keyboard isolation, Escape dismissal and trigger-focus restoration passed at all three widths; no save/upload submitted |
| Browser JavaScript errors / document overflow | None in the passed Professional traversal |
| Business API writes in Professional acceptance | Zero; 127 observed API requests were GET/OPTIONS |
| Community shared-component regression | Six sections × three widths: 18/18 passed, six-tab role distinction preserved, no JS errors/overflow or extra intelligence requests; methodology and checkbox checks passed |
| Community timings and writes | Median 456ms, maximum 1279ms; 25 GET/OPTIONS API requests, zero business writes |

Commands:

```powershell
node tests/frontend/relay-analytics-layout.cjs
node tests/frontend/relay-analytics-layout.cjs --community
```

The temporary baseline/after traversal additionally captured all Professional sections and seven legacy subreports at three widths. Final assertion results and visual captures are outside the repository under `%TEMP%\conflumix-relay-layout` (`verified.json`, `verified-community.json` and `verified-*.png`). They are diagnostic evidence, not generated analytical data or replacements for the separate eleven academic figures.

The baseline exposed an actual upstream report timeout and stalled server navigation on tab changes. Later Professional acceptance loaded real data and passed. The native-history change removes the unnecessary navigation dependency; it does not guarantee hosted Auth/database/Python uptime. Loading, zero activity, insufficient evidence and service failure remain distinct. No failure was replaced with zero or artificial observations.

Other marketplaces keep the default chart sizing and filter-action DOM: `maxBarSize` and `groupActions` are opt-in. TROVE/FORGE/HAVEN full visual suites were not repeated for this focused change. Community baseline captures were not collected before the shared RELAY edit; its post-change coverage is recorded separately. No build or complete previously passed backend/security suite was rerun. No migration, grant, dependency, privileged configuration, deployment or Git write operation occurred.

Final health check at 22:57 PKT: web `3000` (node PID 17492), API `5000` (Conflumix.Api PID 18868), and analytics `8000` (Python PID 13360) all returned HTTP 200; API `/health/db` also returned 200. Existing services were reused and left running. No service was started or stopped for this GUI group.

## Manual acceptance

1. Use an existing authenticated **RELAY Professional seller with a configured shop**. Open `http://localhost:3000/dashboard/reuse/analytics`. The report must show actual owned records, or an explicit loading/insufficient/service-error state; a failure must not become zero activity.
2. Visit the same base URL with the following query strings (or use the section buttons; the phone uses the Analytics section select):

| Query | Expected content |
| --- | --- |
| `?section=audience` | Consistent engagement KPIs, metric select, rolling/previous checkboxes, bounded trend/source charts and listing drill-down |
| `?section=pricing` | Compact owned-listing price rows, benchmark links, controlled condition evidence or an explicit insufficient-data explanation |
| `?section=negotiations` | Negotiation KPIs, outcome bars and bounded price/duration distributions; agreements remain distinct from sales |
| `?section=duration` | Publication-to-completion evidence and current active age, with compact range/distribution cards |
| `?section=performance` | Eligible category matrices or the explicit exposure/peer threshold explanation |
| `?section=geography` | Category supply and privacy-suppressed canonical listing-location charts; sparse bars do not fill the chart width |
| `?section=sales` | Settled/completed merchandise and inventory evidence; current asks are not revenue |
| `?section=reuse` | Recorded reuse evidence with the same KPI styling and no invented environmental estimate |
| `?section=reports` | Independent Professional filters and Sales, Inventory, Negotiations, Engagement, Pricing, Products and Reuse subreports |

3. Switch several sections without reloading. The URL and selected control must agree, current filters must remain selected, and switching alone must not refetch the intelligence snapshot. Change a real reporting filter separately to request fresh evidence. In Audience, toggle the two trend checkboxes; their state and trend overlays must respond.
4. Open **About this report**, **View observations and methodology**, and **Professional report definitions**. Expect labelled readable content, preserved exact observation tables and working Enter/Space disclosure controls, with no giant native triangle heading.
5. Check at desktop, 1024px tablet and 390px phone widths. KPI cards, filters and chart cards must wrap within the page. Dense observation tables/heatmaps may scroll within their own bounded area; the page must not scroll horizontally.
6. Open `http://localhost:3000/dashboard/reuse#reuse-shop-configuration`, or Seller Center → Store Configuration → Store Settings. Expect the compact card. Click **Edit shop details**: the centered editor must show the existing values. Use Tab/Shift+Tab; background page controls must remain unavailable. Press Escape or Close: focus returns to Edit shop details and no changes are saved. Save/upload behavior was deliberately not exercised in this read-only acceptance.
7. With the existing **ordinary Community account**, open `http://localhost:3000/account/reuse/listings/analytics`. Expect six sections and Community-specific contact/owner-reported semantics, without Professional Negotiations, Sales or Reports tabs.

## Changed implementation files

- `apps/web/src/components/reuse/reuse-resale-intelligence.tsx` and `.css`
- `apps/web/src/components/reuse/reuse-analytics-panel.tsx`
- `apps/web/src/components/reuse/reuse-advanced-analytics.tsx`
- `apps/web/src/components/reuse/reuse-seller-dashboard.tsx`
- `apps/web/src/components/reuse/reuse-workspace-polish.css` (new, scoped)
- `apps/web/src/components/intelligence/intelligence-charts.tsx` (optional sizing only; prior range-label edit preserved)
- `apps/web/src/components/intelligence/intelligence-controls.tsx` (optional grouped actions; prior deadline edit preserved)
- `tests/frontend/relay-analytics-layout.cjs` (new, read-only acceptance)

Documentation/traceability additions are in structure, frontend/backend flow, security, DS checklist, integration contracts, database migration plan and workflow. Earlier reliability changes remain uncommitted and preserved; they are documented separately in `ANALYTICS_RELIABILITY_20261226.md`.
