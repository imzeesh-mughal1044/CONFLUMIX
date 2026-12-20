# Focused remaining-blocker resolution — 20 December 2026

Latest connection/matching status: [HAVEN matching recovery](HAVEN_MATCHING_RECOVERY_20261220.md). The cap-only session-mode fix below proved insufficient under actual use. Corrected transaction pooling, repeated identity/locking checks and the lead's authenticated charts pass supersede that historical reliability status.

**Verdict: NOT READY FOR COMMIT — authenticated acceptance is awaiting the lead's results.** The lead selected manual acceptance using two existing approved accounts. No approved automated account configuration is available, and the connected-browser bootstrap still fails with missing sandboxPolicy metadata. No credentials, sessions or elevated database identity were substituted.

| Reported blocker | Current status |
|---|---|
| Authenticated persistence and cross-account acceptance | Manual results pending; use only [remaining steps](REMAINING_AUTHENTICATED_STEPS_20261220.md). Not claimed passed. |
| Lifecycle HTTP/UI verification | Read ownership/manual and controlled mutation HTTP/UI acceptance pending. Prior47 successful database assertions retained; writes remain disabled. |
| Legacy RELAY/HAVEN public Insights | `/insights/reuse` and `/insights/donations` now consume persisted public-reader → ASP.NET → Python → React summaries. Numerical, public HTTP and live page checks pass. |
| Database connection reliability | Reproduced shared-pool exhaustion; reduced this API's default cap8→4 and idle lifetime60→30 seconds without changing hosted quota, role or TLS settings. Two subsequent12-request probes passed, including concurrent public Insights traffic. Authenticated organization confirmation remains in the manual steps. |

## Actual root causes and changes

The two legacy Insights components called synchronous browser-local/demo readers. Their filters, metrics and category choices therefore did not describe current PostgreSQL records. `PublicModeInsightsEndpoints.cs` now reuses existing RELAY, HAVEN resource and HAVEN need public readers in process, preserving their eligibility and privacy predicates. Only whitelisted public fields are sent to Python; no private contact, offer, matching or ownership data is exposed. Each source is capped at its established1000-record supported window, with duplicate/changing-total/incomplete-page detection. Source or analytical failure returns503 rather than zeros or silently truncated totals.

`public_mode_insights.py` performs the existing descriptive summaries: counts/frequencies, PKR asking-price statistics, true even-sample category medians, observed age buckets, public resource/need states and creation months. Date filters use Asia/Karachi, with inclusive custom end days. Unlike quantities are not combined. Public matching decisions are unavailable; the previous demo-derived unmatched count is now explicitly unavailable, while organization-private matching remains in Studio. Existing filter/card/chart components and styling are retained; taxonomy IDs/names come from persisted public records, including custom RELAY categories.

The restricted runtime role's hosted session pool is limited to15. A post-restart load probe reproduced EMAXCONNSESSION11/12 success at the former8-connection cap. Hosted read-only diagnostics showed15 idle Supavisor sessions; individual client attribution was unavailable, so none were terminated. A four-connection process budget leaves more shared capacity and queues work locally; idle reservations release sooner. Npgsql may wrap a handshake deadline in OperationCanceledException without IsTransient: it now produces explicit503; client-aborted requests are classified499. Permission and certificate-validation errors are not mislabeled or bypassed. No SQL/HTTP mutation is automatically retried. This is bounded verification, not a guarantee against another client's future quota exhaustion or network outage.

## Changed source

- API: new `PublicModeInsightsEndpoints.cs`; `HavenResourceEndpoints.cs` makes the existing public Browse method internal for reuse; `DatabaseConnectionPolicy.cs`, `Program.cs`, `appsettings.json`.
- Python: new `src/public_mode_insights.py`; one route registered in `src/main.py`.
- Web: `reuse-insights-page.tsx`, `donation-insights-page.tsx`, new `use-public-mode-insights.ts` and `services/public-mode-insights.ts`.
- Tests: shared account validation additions, Python public Insights numerical tests, public HTTP acceptance and controlled/live Insights browser checks. No dependency, schema, migration or marketplace business-rule change.

## Executed evidence

- API/test builds:0 warnings/errors.40 shared-account checks pass, including pool bounds, deadline/reset classification, negative permission/certificate checks and public filter validation.
- Python:10 new targeted tests pass, including empty frames, deduplication, invalid/future dates, Pakistan day boundaries, even medians, custom categories, record roles/priority and invalid filters. Existing174 successes retained without unrelated rerun.
- Actual public endpoint acceptance:13 cases pass, including persisted summaries, empty selection, input validation and rejection of actor/private-scope parameters.
- Controlled production-page checks:10 populated mode/width cases plus invalid-date,503-not-zero, retry and genuine-empty states pass.
- Actual public pages:10 live mode/width captures and refresh actions pass; displayed metrics reconcile to real API responses. Widths1920/1440/1024/768/390. These are guest/public, not signed-in acceptance.
- Pool4:12/12 read probes passed alone, then12/12 while the13 public Insights cases ran; latest mixed-probe maximum1.519s. The earlier failed run is retained in the old API log and is not counted as a pass.
- TypeScript and targeted ESLint pass. Final production build and additional affected-read regression results recorded below when collected.

Artifacts: `tmp/public-insights-acceptance.json`, `tmp/public-insights-recovery/results.json`, `tmp/public-insights-live/results.json`, `tmp/database-read-reliability-results.json`; earlier failure log `tmp/system-analytics-api-20261220-175453.stdout.log`, current API log prefix `tmp/reduced-pool-api-20261220-180032`.

## Remaining gates and preservation

Only the manual authenticated results and ensuing controlled lifecycle HTTP/UI acceptance remain pending for these reported blockers. No enablement occurred. Both approved applied migrations and their database security remain unchanged; prior47 integrity assertions were not replayed. Approved marketplace/workspace designs, HAVEN sidebar/forms/CSS, shared account fixes, category tiles and icon-only navbar are preserved. Git operations remained read-only.

API/analytics task-owned processes were identified before loading the fixes; the standalone frontend was left running. Current API PID17272 on5000, analytics parent11812 on8000 (listener PID rechecked in final status), frontend PID8292 on3000. Services remain available for the lead's manual acceptance.

## Final collected verification

Final production frontend build PASS, exit0,118 prerendered pages; snapshot source matches working tree. TypeScript, targeted lint and git diff --check PASS. Affected all-marketplace public discovery/auth-boundary regression23 PASS on the reduced-pool API. Final current API log counters:0 unexpected exceptions,0 EMAXCONNSESSION,0 permission errors. Web3000, API5000 database health and analytics8000 eachHTTP200. Actual listener PIDs8292/17272/16388 respectively; analytics launcher parent11812. Services remain running for manual acceptance. Free disk approximately1975MiB. No database migration, privilege change or Git write.

The earlier controlled-browser harness required fixture alias/locator corrections and had an overly strict unavailable-value assertion; the live harness initially counted Next route-announcer alerts outside the page. Those test-only failures were corrected; final controlled/live checks passed without suppressing page errors. No authenticated pass is claimed.
