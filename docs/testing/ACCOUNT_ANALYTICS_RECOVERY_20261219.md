# Account analytics recovery — 19 December 2026

The account charts depend on authenticated ASP.NET `/api/account/analytics` → private loopback Python `/v1/account/analysis`. Before recovery, web 3000 and API 5000 were running, but port 8000 had no listener and returned connection refused. Started the existing analytics virtual environment with Uvicorn on `127.0.0.1:8000`, without reload or dependency changes. The server is intentionally left available for the lead's manual retest, PID 15364 (launcher PID 11868). Existing developer-owned web PID 14448 and API PID 7300 were not restarted or stopped.

Two source defects were corrected:

- `apps/web/src/components/account/use-account-data.ts`: session validation and HTTP reads now share a 25-second deadline. Timeout becomes the existing error/retry state. Requests abort on timeout/navigation; stale or cancelled responses cannot update the unmounted view. An unauthenticated result still redirects to the existing login route. The screenshot's exact pending authenticated operation could not be inspected, so the absent Python service is a confirmed dependency failure, not proof of which pending browser operation caused persistent Loading.
- `apps/web/src/components/account/account-analytics.tsx`: payment observations now have visible point markers, including a single recorded month, which a one-point polyline previously failed to display. Both directions share month-based horizontal coordinates. Month/value labels and string-only SVG tooltips make the retained observations readable. Existing colors, chart frames, loading/empty/failure states, underlying Python calculations and marketplace distinctions remain intact. No simulated data was added to the application.

## Verification

- `tests/frontend/account-analytics-recovery.cjs` passes real deadline-helper checks for successful reads, stalled session validation, stalled HTTP reads/abort, navigation cancellation, failure, retry and unauthenticated denial. Actual chart rendering checks distinguish loading/error/empty and show two incoming/outgoing points at the same single-month coordinate.
- The same test posts explicitly controlled aggregates to the **running** Python route, validates ready/empty outputs, and confirms anonymous access to the real ASP.NET account analytics route remains 401. These fixture computations do not write database records and are not a genuine authenticated API-to-Python acceptance test. Local response/render artifacts: `tmp/account-analytics-review/`.
- Full Python regression suite: **160 passed**, two dependency deprecation warnings.
- Seven-page populated controlled layout suite: **35 page/width combinations passed**, plus five profile-edit captures. Latest transaction screenshots show the previously invisible one-month payment point; artifacts under `tmp/account-layout-review/`.
- Existing account render suite: 13 passed. Navigation suite: 576 passed. Shared notification navigation suite passed.
- Frontend typecheck passed. Lint: zero errors, four existing warnings. No production build was repeated; the earlier disk-capacity limitation remains open.
- Final web `/privacy`, API `/health`, analytics `/health` each returned HTTP 200. All 22 anonymous/read-only integration checks passed, including database health, protected-route denials and existing TROVE/RELAY/HAVEN public API reads.

## Boundaries and manual retest

Refresh `/account/orders` or choose Retry analytics after a previous failure. An empty account displays explicit empty-chart states; payments appear only where eligible recorded observations exist. If session/network/API resolution stalls, a readable retry error appears after 25 seconds rather than an indefinite loading state.

Approved demo-account configuration remains unavailable, so the lead's signed-in account and live private extraction were not inspected. Do not interpret controlled populated screenshots as authenticated acceptance. No credentials, database changes, migration applications, Git mutations, HAVEN-owned layout/CSS changes, business-state changes or new payments/refunds. Python stays private on loopback; the browser continues through the authenticated API. SQL for address archival remains unapplied.

Documentation cross-references were updated in structure, frontend/backend flow, security tracker and Data Science checklist. This change adds no new academic calculation requirement: it restores the existing approved shared Python analytical path and accurately renders its observations.
