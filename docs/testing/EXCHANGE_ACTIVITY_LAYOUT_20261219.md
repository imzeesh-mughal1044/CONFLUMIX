# Exchange Activity presentation — 19 December 2026

Route: `/account/exchange-activity`. Root cause: the existing component used `exchange-*` classes, but no corresponding stylesheet existed. The screenshot consequently showed native unspaced headings, counters, controls and records.

Added `apps/web/src/components/account/exchange-activity.css`, imported by `exchange-activity-page.tsx`. Every selector is scoped beneath `.exchange-page`. Existing theme tokens, typography, buttons, borders, radii, quiet surfaces and visible focus are reused. Presentation includes a compact hero, four summary cards, labeled filter panel, readable record/status/action cards and a connected timeline. Desktop uses a record/timeline grid; tablet/phone layouts stack when necessary. Flexible tracks, `min-width:0`, wrapping metadata and long-text fallback avoid clipping and document overflow. User-facing mode names now use TROVE, RELAY, FORGE and HAVEN; route keys remain unchanged.

The page still calls its existing `readExchangeActivity` service. It is a browser-local aggregation, not the new persisted account-history API. A visible source note clarifies this limitation and points to the existing retained activity/transaction pages. No new source records, server endpoints, inferred payments, analytics, migration, business-state rule or HAVEN ownership assumption was introduced. The existing integration boundary remains. HAVEN-owned layouts, forms, navigation and CSS were not changed.

## Verification

- `node tests/frontend/shared-account-layout.cjs --exchange --before`: five populated controlled baseline captures.
- `node tests/frontend/shared-account-layout.cjs --exchange`: five populated responsive checks at 1920/1440/1024/768/390, without document overflow or tested content clipping. Real component with controlled identity, service records and shell; not authenticated acceptance. Also passed mode/lifecycle filters, filtered timeline, clear/reset, empty state, invalid-date alert/recovery and preserved action destination checks. Fixtures include long records from all four modes; their HAVEN entries are explicitly controlled, not proof of real HAVEN integration.
- Existing seven-page controlled layout suite: 35 combinations plus five profile-edit captures passed again.
- Navigation: 576 assertions passed. Shared notification suite passed. Cumulative FORGE render/contract suite passed, including 360 shared-header contexts and 84 role/lifecycle cases.
- Frontend typecheck passed. Lint: zero errors and four existing warnings. No new dependency or production build; prior disk-capacity build limitation remains.

Visual artifacts are ignored local review files under `tmp/exchange-layout-review/`:

- [Before desktop](../../tmp/exchange-layout-review/before-exchange-1440.png), [after desktop](../../tmp/exchange-layout-review/after-exchange-1440.png).
- [Before phone](../../tmp/exchange-layout-review/before-exchange-390.png), [after phone](../../tmp/exchange-layout-review/after-exchange-390.png).
- All five widths and measurements: `before-results.json`, `after-results.json`, `*-exchange-*.png` in that directory. Desktop/tablet/mobile screenshots were inspected. No real signed-in acceptance is claimed because approved demo configuration is unavailable.

## Files and boundaries

Application changes: `apps/web/src/components/account/exchange-activity-page.tsx` and new `exchange-activity.css`. Test changes: `tests/frontend/shared-account-layout.cjs` gains an isolated `--exchange` fixture mode, screenshots and filter assertions. Existing seven-page mode remains available. Documentation: this report, structure/frontend/backend-flow notes, security tracker, Data Science checklist and workflow journal.

Shared-page academic boundary: existing exchange counters and filters retain their definitions; no Data Science computation or new backend requirement is claimed by a styling change. A dedicated Exchange Activity analytical page ID was not identified in the inspected checklist/PRD; no ID was invented. Persisted lifecycle integration remains a separate functional dependency.

Git operations remained read-only. Address archive SQL remains unapplied. No service started/stopped for this task. Existing web 3000 PID14448, API 5000 PID7300 and analytics 8000 PID15364 remained healthy (HTTP 200 at `/privacy`, `/health`, `/health`). All remain available for manual review.
