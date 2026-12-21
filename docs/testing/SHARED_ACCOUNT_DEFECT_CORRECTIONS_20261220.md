# Shared account corrective verification — 20 December 2026

**Commit-readiness: NOT READY pending authenticated retest.** Confirmed causes have been corrected and tested at their available boundaries. Genuine signed-in browser acceptance, address persistence and lifecycle HTTP acceptance must not be inferred from controlled screenshots or database-role tests. Lifecycle mutations remain disabled. Both applied migrations are preserved; neither was replayed.

## Root causes and fixes

1. **Shared account summary/analytics/history SQL failed with42501.** `AccountReadModels.Activity` directly joined `app.donation_handover_event`, which the normal restricted API login cannot SELECT. Because PostgreSQL checks the entire UNION, even TROVE/FORGE filters failed. Summary and analytics also consume this read model. Replaced that join with HAVEN's existing `app.haven_handover_records(scope)` reader over its five applicable scopes, retaining its actor/eligibility checks and deduplicating handovers before expanding recorded events. Shared output selects only title/status/date/record link, not the reader's private contact fields. No grant, policy, function, HAVEN handler or SQL migration changed.
2. **Authenticated acquisitions failed while opening the connection.** The live API log identifies `GET /api/account/owned-items` failures in `ProfileStore.EnsureAsync` / `OwnedItemEndpoints.Read`, SQLSTATE XX000/EMAXCONNSESSION. No acquisition SQL or JSON serialization had run at that point. The API used Npgsql's default maximum100 against the hosted15-session limit; hosted inspection showed15 idle runtime connections, and a separate normal-login diagnostic reproduced the refusal. Added a local default pool budget8, honoring lower connection-string limits, bounding minimum reservations and shortening idle retention. The budget is configurable as `Database:MaxPoolSize`; no hosted limit or permission was increased. Specific capacity failures now produce503 and Retry-After5, not generic500 or zero data. One startup/drain capacity warning was handled; subsequent12 concurrent public reads all returned200 with no new capacity log entries. A per-process cap cannot reserve capacity against other developers' independently running clients; budgets must be coordinated.
3. **Exchange event text occupied the legacy marker column.** Existing `.exchange-record` expects a marker plus a content child:60px desktop /42px mobile. The persisted-read cards have only a content group, so it occupied the marker track while the second track remained empty. Added an explicit text-card modifier with one `minmax(0,1fr)` track, proper content width, compact status metadata and natural text wrapping. No global grid override. Acquisitions and events load independently, so a failure in one does not suppress the other or become a zero count. Acquisitions honor marketplace/date filters and remain physical TROVE/RELAY evidence; FORGE stays in event history.
4. **Review actions and pagination reused mismatched styles.** Tabs now supply the existing `is-active` state. Filter actions are grouped instead of stretching into grid tracks. Shared `AccountPagination` is reused on activity, transactions, reviews, exchange history and notifications; buttons have equal96px widths and44px minimum height, clear disabled states, separate count/page labels and singular/plural copy. Cards/notices have consistent separation.
5. **Profile additions lacked structured controls.** Replaced the visible native file chooser with an accessible button-triggered input, selected-file actions and aligned photo removal. Saved addresses have cards, a subtle default badge, distinct Edit/Set Default/Remove actions and a native modal confirmation with focus management. The existing POST/PUT/DELETE address APIs and archive mechanism are reused; no second address store exists. Photo and address persistence rules were not rewritten. Scoped account CSS standardizes controls, charts/legends/retry actions and spacing. Existing identity-change guards now also clear exchange/saved-item private state on account changes.

## Why earlier layout tests missed the defect

The populated exchange fixture already rendered the faulty production component and authored CSS. Its checks asserted no document overflow or clipped text. `overflow-wrap:anywhere` allowed text to wrap into the marker column without overflowing, so those assertions passed while the card was visibly wrong. Dashboard title-width checks did not apply to exchange cards. This was insufficient coverage.

The revised matrix asserts that each exchange body fills its card's content area, that titles have a usable width, and that realistic populated rows remain under450px. It also checks equal pagination dimensions, focus, address confirmation and independent acquisition-failure rendering, and saves screenshots for visual inspection. Controlled data is explicitly labeled and is not authenticated acceptance.

At390px the fixed exchange body/title is328px inside a358px card; tested event heights are233–303px. At1440/1920px the body is1194px inside a1240px card. The old mobile text width was42px. Mobile profile, review and exchange screenshots were visually inspected, in addition to geometry assertions.

## Actual verification

| Check | Actual result |
|---|---|
| Backend isolated build | PASS,0 warnings/errors; current pool-policy API loaded on5000. |
| Shared-account pure checks | PASS32, including pool-budget/capacity classification and existing profile/photo/security/date checks. |
| Real persisted account read models | PASS18 queries under normal `conflumix_api_login`, READ ONLY transaction: summary, analytics, activity, transactions, acquisitions, all five exchange-mode selections and their date filters, three review tabs. No identity/session bypass or private data printed. |
| Persisted source data |44 activity records;43 exchange events (41 FORGE,2 HAVEN);3 transactions;1 received review,3 given,0 pending. The lead also manually reported43 authenticated exchange events after the first fix. These are not fabricated fixtures. |
| Actual Python calculation |HTTP200, `state=ready`,3 activity groups,0 recorded payment months for that account. No payment series was invented. This DB→Python test is not a signed-in browser/API request. |
| Concurrent API reads |12/12 public reference requests HTTP200; no increase in EMAXCONNSESSION log occurrences during probe. |
| Shared discovery regression |PASS23 read-only public discovery/auth-boundary HTTP checks after the pool change. |
| Account analysis Python tests |PASS4. No Python formulas changed. |
| Account analytics recovery |PASS deadline/cancellation/session/failure/retry/empty/single-month and actual Python ready/empty checks, plus anonymous API401. |
| Review semantics/layout |PASS60 controlled populated cases; roles, names/privacy, tabs/context and missing-data handling retained. |
| Shared layout audit |PASS50 controlled captures:10 pages ×1920/1440/1024/768/390. Covers dashboard, profile, public profile, activity, transactions (including personal insights), reviews, settings, exchange, saved items and notifications. |
| Address UI interactions |PASS controlled POST/PUT/DELETE routing, default update, If-Match version header, Escape/cancel and initial cancel-button focus in modal; screenshots at all five widths. Not actual authenticated address persistence. |
| Notification regression |PASS navigation, account isolation, stale responses, coalescing/failure preservation, visibility/broadcast/logout checks. |
| Frontend type/lint |TypeScript and targeted ESLint PASS; no remaining changed-file warning. |
| Production build |PASS final production snapshot build, exit0;118 prerendered pages. |
| Git whitespace |`git diff --check` PASS. No Git writes. |

Earlier public category refinements and approved marketplace/workspace files are preserved. No new authenticated marketplace visual acceptance is claimed. The previous combined category navigation timeout remains historical unresolved acceptance evidence; current public HTTP checks are not a substitute for that browser test.

## Lifecycle runtime verification — now executed

Execution permission was granted in this continuation. The normal API login harness passed31 rollback assertions plus two separate-session fence checks (55P03 wait timeout and40001 stale snapshot rejection). Extended tests passed14 assertions, including eight actual competing-writer schedules across TROVE/RELAY sources: quantity, duplicate request, return and refund. Each contender was observed waiting in PostgreSQL and rejected23514 after its winner committed. Both source modes also reject refund resolution while provenance is committed and allow return/refund inserts after release inside rollback-only tests. No provider call or real refund/payment occurred.

The first extended attempts exposed harness cleanup bugs (pooler protocol PID differs from transaction backend PID; rollback issued on an in-flight/completed transaction). These were corrected without changing SQL/security rules. Failed attempts are not counted as product passes. Final run exited0. Eight marked journal fixtures were cancelled through the owner path, then removed through narrowly scoped MCP cleanup with exact marker/count/state checks. Verified journal/test destinations/test refund rows0 afterward. No genuine source record was committed or deleted by tests.

Database invariants now have runtime evidence. Authenticated lifecycle request replay/other-owner HTTP, destination-authoring UI and genuine account switching still require the checklist. Consequently the write flag remains disabled; this corrective pass does not enable it.

## Changed files in this continuation

- API: `AccountReadModels.cs`, `AccountHistoryEndpoints.cs` (reusable exact read-query builders for diagnostics), `DatabaseConnectionPolicy.cs`, `Program.cs`, `appsettings.json`.
- Account UI: `profile-page.tsx`, `saved-addresses.tsx`, `account-history-page.tsx`, `account-analytics.tsx`, `exchange-activity-page.tsx`, `exchange-activity.css`, `account-pagination.tsx`, `notifications-page.tsx`, `saved-items-page.tsx`, `shared-account-layout.css`.
- Tests: `SharedAccount.Tests/Program.cs`, `AccountReadAcceptance.cs`; `SharedLifecycle.Tests/Program.cs`, `ExtendedLifecycleTests.cs`; `tests/frontend/shared-account-layout.cjs`. Existing accepted implementation files from prior checkpoints remain uncommitted and preserved.
- Checkpoint, flow, security and acceptance documentation updated. No dependency version, marketplace taxonomy, HAVEN workspace design or approved migration changed.

## Evidence and manual retest

Evidence directory: `tmp/account-acceptance-defects-20261220/`. `before-exchange-grid-{width}.png` preserves the vertical-column failure; `after-exchange-{width}.png`, `after-profile-{width}.png`, `after-reviews-{width}.png`, address-dialog captures and `after-results.json` show the corrected controlled layouts. Earlier before-profile/review captures are retained. Do not label these screenshots as genuine authenticated records.

Follow the [updated manual checklist](SHARED_AUTHENTICATED_ACCEPTANCE_CHECKLIST_20261220.md). Refresh both failing pages against the current API. Verify the acquisition response independently, all review tabs/filters/pagination, and disposable-address creation/edit/default/archive followed by a real browser refresh. Verify photograph upload/removal and account switching using existing approved accounts. Report actual HTTP status/reference for any remaining failure; do not send tokens or credentials. These acceptance items remain pending, not passed.

## Services and operational notes

Current listeners: web3000 PID8292, API5000 PID17168, analytics8000 PID14724. All three health checks returned200; API process details/logs are in `tmp/account-pool-api-process.json`. Services remain running for manual acceptance.

The original root launcher uses `concurrently -k`; replacing its API child stopped web/analytics too. This was corrected by restoring verified free ports with separate hidden processes, then restarting only the task-owned standalone API to load the pool fix. No unrelated process was terminated. Do not launch another root development group while these ports are occupied. Next emitted a security-upgrade notice on startup and required a normal startup retry; no upgrade/Git/worktree instruction from that output was executed and dependencies remain unchanged.

The connected-browser bootstrap still fails with missing sandboxPolicy metadata; approved automated sign-in configuration is unavailable. Therefore no genuine authenticated browser pass is claimed. **BE-SHR-04/05 remain implemented but not finally accepted; commit and lifecycle enablement stay gated by authenticated retest.**


## System analytics corrective checkpoint — 20 December 2026

See [system analytics verification](SYSTEM_ANALYTICS_VERIFICATION_20261220.md) in docs/testing for exact scope: restricted-role HAVEN readers corrected without grants; receipt versus handover evidence distinguished;174 Python tests and22 public/privacy HTTP checks passed. Authenticated browser acceptance, legacy RELAY/HAVEN public Insights integration and intermittent database TLS connectivity remain blockers. Lifecycle writes remain disabled; migrations were not replayed. Current services:3000/web8292,5000/API17168,8000/analytics14724.
