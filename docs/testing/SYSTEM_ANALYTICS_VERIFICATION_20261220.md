# System analytics corrective verification — 20 December 2026

**Verdict: NOT READY for final acceptance.** The confirmed query failures are corrected, but comprehensive authenticated browser acceptance and legacy Insights integration remain outstanding. Exchange Activity was confirmed resolved by the lead; its original-record actions now use existing secondary-button styling. Shopping carts were outside this clarification.

## Root causes and changes

- `apps/api/HavenAnalyticsSource.cs` directly selected private `donation_handover` records, causing PostgreSQL42501 under the restricted API login. It now consumes the existing authorized `haven_handover_records('organization')` reader, filters the organization and started records, preserves available category evidence and refuses truncated aggregates. No permissions or database functions changed.
- `apps/api/HavenNeedEndpoints.cs` had another private handover/allocation query. It now uses the existing authorized `haven_need_receipt_evidence` reader. `services/analytics/src/haven_needs.py` distinguishes physical receipt counts, including partial receipts, from completed handovers. Legacy completed-handover callers retain their contract. Tests cover both evidence types; no fabricated quantities or dates.
- Shared account42501 failures and connection-pool exhaustion were corrected as documented in [the account report](SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md). The normal API pool is capped at8; hosted quotas and grants were not increased.
- No HAVEN sidebar, workspace CSS, forms, route adapters or marketplace layout was redesigned. Both applied migrations remain unchanged. Lifecycle writes remain disabled.

## Executed verification

| Boundary | Actual result |
|---|---|
| Analytics Python suite |174 passed;2 existing deprecation warnings. |
| Restricted-role persisted source → Python |HAVEN organization dashboard, actual published need progress and matching returned200/ready; FORGE marketplace/skill and proposal summaries returned200 with structured responses. Matching ran in a rollback-only transaction because its existing authorization gate locks the organization row. |
| Actual public HTTP analytics/privacy |22 passed: TROVE browse/product, RELAY discovery/benchmark, FORGE discovery and HAVEN resources/actual need progress;14 protected endpoints rejected anonymous requests401. A401 is not authenticated analytical acceptance. |
| Shared persisted account queries |18 passed; actual account analytics returned ready with3 activity groups and genuinely0 recorded payment months. |
| Shared populated layout matrix |50 captures across1920,1440,1024,768,390px. Controlled identities/services, production components/styles; not authenticated screenshots. |
| Other regression evidence |32 account checks;60 review cases;23 public discovery checks;47 lifecycle runtime assertions. See linked reports for scope and limitations. |

Test sources added: `tests/backend/SharedAccount.Tests/SystemAnalyticsAcceptance.cs` and `tests/integration/system_analytics_acceptance.py`; `services/analytics/tests/test_haven_needs.py` extended. Evidence: `tmp/system-analytics-verification-20261220/public-route-results.json` and `tmp/account-acceptance-defects-20261220/after-results.json`.

## Remaining blockers and manual checks

1. Genuine authenticated browser coverage remains unavailable: no approved automated account configuration; connected browser bootstrap fails with missing sandboxPolicy metadata. Refresh Organization Overview, Organization Analytics, Manage Needs, Matched Listings, account Orders/Insights and each applicable seller/studio analytics page using existing eligible accounts. Check actual network responses, filters, refresh and chart/table agreement. Do not interpret empty payment evidence as a service failure or manufacture payment months.
2. `/insights/reuse` and `/insights/donations` still consume prototype `mode-insights.ts` readers. Their presence does not establish persisted system-wide analytics. No new public aggregate/privacy contract was invented in this corrective pass.
3. Latest API log contains one organization identity request failing during PostgreSQL SSL handshake (cancellation), and worker connection diagnostics. No42501 appears in that latest log. Successful pipeline tests do not eliminate this intermittent connectivity blocker; capture timing/reference if it recurs. Do not disable TLS, relax roles or substitute zeros.
4. Lifecycle authenticated HTTP/UI acceptance remains pending; writes stay disabled despite47 successful database integrity assertions. No migration replay, payment or refund provider call occurred.

Current standalone listeners: web3000 PID8292, API5000 PID17168, analytics8000 PID14724. Services were left available for manual acceptance. Latest API assembly: `tmp/system-analytics-verification-20261220/Conflumix.Api.dll`; logs share prefix `system-analytics-api-20261220-154144`. Final health/build results are recorded in the account report addendum.

## Final build and service check

Production frontend build exited0 with118 prerendered pages; TypeScript/targeted lint and git diff --check passed. Final HTTP checks: web3000, API5000/health and analytics8000/health each200. Listener ownership rechecked:8292/17168/14724 respectively. Healthy health endpoints do not prove authenticated chart acceptance or eliminate the logged database TLS failure.
