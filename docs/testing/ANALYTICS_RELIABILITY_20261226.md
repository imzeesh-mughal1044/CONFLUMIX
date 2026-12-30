# Analytics availability correction — 26 December 2026

## Reported failure and observed causes

The lead reported persistent RELAY seller dashboard and TROVE analytical failures despite Retry/refresh. Initial listener inspection found web3000 and API5000, database health200, **no Python listener on8000**. The running API was started through raw `dotnet run`; the earlier combined launcher had exited and stopped its sibling services. No claim is made that every historical failure had the same cause.

Normal root startup previously launched bare uvicorn without loading the existing API User Secrets analytical key. That could leave Development Python without the intended service-key boundary, or cause authentication mismatch with separately configured environments. Older RELAY seller and TROVE dashboard/order/return/public analytical handlers also retained SQL leases while waiting on Python, needlessly occupying the shared four-connection budget.

During recovery, genuine hosted DNS/open/read timeouts and pool pressure caused additional profile/login/report failures. DNS/TCP and `/health/db` subsequently recovered without topology, credential or hosted changes. Three resolved pooler addresses were reachable in117–160ms at the measured check. This is a point-in-time observation, not a network availability guarantee.

Status-only browser tracing also identified an actual429 on analytical refresh. These reads shared the seller60/minute bucket with ordinary dashboard traffic, so repeated Retry/background reads could starve reports. The earlier generic unavailable message hid this distinction. This is separate from the observed hosted connection failures.

## Implemented correction

- `scripts/Start-ConflumixAnalytics.ps1`: existing shared key resolved privately from API configuration; missing/short/mismatched keys fail before startup; occupied port refused; loopback binding; unexpected process exits restart after bounded1–15second delay. Clean exit stops the launcher. No repository-root reload watcher; optional source-only reload. Parent environment restored on exit.
- Root `npm run dev` uses that launcher. `npm run dev:analytics` restores only the analytical service when healthy web/API instances already exist. No dependency/package version changes.
- RELAY seller analytics and five TROVE analytical handlers materialize existing authorized records, dispose active readers/commands where necessary, and release SQL before private Python HTTP. Owner/filter predicates, source caps, formulas and response schemas are unchanged.
- `fetchAnalytics` is used by existing TROVE dashboard/commercial and RELAY Professional/Community report boundaries. GET only, no-store, at most3 attempts for network errors or502/503/504, short backoff/Retry-After, a30second transport deadline and caller cancellation. No retries for400/401/403/404/429 or business writes; long server-directed waits remain explicit failure. No response caching or failure-as-zero fallback.
- Shared `useIntelligence` now bounds the complete load (session lookup, HTTP and JSON) to30seconds. Legacy TROVE/RELAY dashboards use the same whole-load boundary. Previously the transport timeout could never start if session lookup stalled. Existing HAVEN deadline wording/defaults remain compatible; shared report errors use neutral analytical wording. Sequence/cancellation guards and existing layouts remain intact.
- `AnalyticsRateLimiting` isolates authenticated TROVE/RELAY report GETs in their own20/account/minute budget. Seller commands/import-quality retain the original60/minute policy. Endpoint-specific metadata overrides inherited report-group policy; authorization remains required. Rejections expose the limiter's Retry-After duration and report UI explains429 without retrying it automatically. No limit was removed, no database connection budget grew, and no runtime data privilege changed. Other limiter rejection bodies/statuses are unchanged; their available Retry-After metadata is now forwarded too. See [ASP.NET rate limiter documentation](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0).

## Targeted evidence

| Check | Actual outcome |
| --- | --- |
| API build, separate task output | Passed,0warnings/0errors |
| Frontend typecheck and targeted seven-file ESLint | Passed |
| Bounded browser transport tests |11passed: transient/network recovery, max attempts, long Retry-After, authorization/validation/rate-limit denial, write rejection, cancellation |
| Whole-load TROVE/RELAY recovery tests |8passed: stalled session, network, body and subsequent success for both dashboards |
| Existing HAVEN request-boundary regression |19groups passed: session/network/body deadlines, cancellation, unavailable versus zero and unchanged write handling |
| Analytical rate limiter rules |32passed: actual20-permit exhaustion/rejection, Retry-After metadata, independent account partition and independent bounded seller/workspace buckets, workspace60-permit exhaustion and forwarded response header |
| Launcher configuration tests |3passed: valid private configuration, mismatch refusal, short-key refusal; no key output |
| Existing database startup tests |13passed; pool4/session5432/reset/TLS preserved |
| Python access tests |4passed; existing Starlette deprecation warning |
| Focused RELAY/TROVE numerical regressions |20passed; existing Starlette deprecation warning |
| Task-owned Python worker crash/recovery | Passed: listener changed19328→13360, healthy in11.9seconds, missing private key401 |
| Actual two-account read-only API acceptance |20/20passed:15successful reads plus5anonymous401; RELAY legacy/intelligence, TROVE dashboard/intelligence, account analytics; sequential reads and two rounds of2/3overlapping requests |
| Timings in that completed batch |15successful reports: median3.661s,p95=4.749s; local Development with hosted DB, not a production SLA |
| Separate C# Deployment.Tests run | Blocked: existing Npgsql10.0.0 restore failed against api.nuget.org (NU1301/socket access). Not claimed passed; API build used installed dependencies successfully |

An early browser attempt hit an absent frontend during recovery. The configuration test initially needed Windows PowerShell expected-stderr handling; an API harness initially assumed401 had a JSON body. Both harness issues were corrected. Two browser login attempts timed out during hosted database failure; a later RELAY page still rendered unavailable during a transient period. These failures remain part of the record. Final browser/service results are appended below.

## Scope, traceability and security

Applies to NPM-01/02/03 public analytical readers, NPM-08/DS-02 seller reports, NPM-14 order and NPM-15 return statistics; RUS-10 dashboard, RUS-12/DS-03 resale analytics and the existing Community extension. No invented new academic page ID. Python descriptive calculations and DSA/search/domain rules are preserved. Database contribution: shorter bounded lease lifetime; Networks: existing authenticated HTTP and failure recovery; Software Engineering: reproducible startup/regressions; Security: unchanged immutable identity/ownership, restricted SQL and private Python key. No migration, grants, disabled lifecycle writes, payments, accounts or artificial activity were introduced. Pre-existing chart label/workflow edits from the evidence collection remain preserved.

No database design change is required. Pool4, session5432, TLS and reset remain unchanged; no IP pinning, host-file edits, new credentials, service-role substitution or connection-budget increase. The existing built-in workers remain enabled. External connectivity and local machine/process availability prevent an honest “always accessible” guarantee. This development supervisor does not replace production hosting/monitoring.

## Manual recovery and verification

1. Reuse the currently healthy services. On a future clean startup, run `npm.cmd run dev` from the repository root. Keep that terminal open. Do not start duplicates.
2. If only Python is absent, run `npm.cmd run dev:analytics`. Missing configuration errors identify the existing shared setting; never put it in browser environment variables.
3. Sign in using an existing eligible Professional RELAY seller. Open `http://localhost:3000/dashboard/reuse`; expect actual listing/asking/negotiation indicators. Refresh once; report failures must never become zero activity.
4. With an existing eligible TROVE seller, open `http://localhost:3000/dashboard/new-products` and `/dashboard/new-products/analytics?section=audience`; expect persisted owner-scoped reports. Change a reporting filter and confirm later results replace earlier requests.
5. Ordinary Community listing owners use `/account/reuse/listings/analytics`; their reports must not acquire Professional commercial records.
6. Health checks: web3000, API `/health`, API `/health/db`, Python8000 `/health`. A failure of `/health/db` is a database path failure even if both process-health endpoints pass. A persistent error needs its service logs; repeated refreshes cannot repair a stopped dependency or provider outage.


## Workspace refresh diagnosis

After report quota isolation, dedicated RELAY and TROVE page loads and refreshes passed, followed by20/20HTTP checks (15successful reports, median2.798s,p95=4.645s;5anonymous401). No initial unavailable state occurred in this completed browser batch. The main RELAY workspace still failed on refresh before mounting the analytical panel. Full status-only tracing identified429 on category and listing-management GETs; authentication and other responses were200. This rules out the tentative auth-callback explanation for that trace; **auth callback/token-validation code was not changed**.

Selected existing owner workspace GETs (store/marketplace/onboarding summaries, category configuration and owned listing lists/management) now have a separate60/account/minute workspace budget, independent of reports20 and existing seller/background60. No business command was moved or raised. This addresses workspace starvation by background cart/saved/read traffic, rather than merely hiding its error. Only `Retry-After` is exposed through CORS to existing allowed origins, so browser recovery can read the server's delay; no origin or private-header expansion.

Final post-correction browser and service outcomes follow below.


## Final acceptance after all runtime corrections

- **Passed:** genuine `/dashboard/reuse` embedded analytics load and page refresh, plus `/dashboard/new-products/analytics?section=audience` load and refresh. Neither page required the explicit Retry fallback in the final batch. No browser JavaScript errors or HTTP failures were observed in its captured page requests. Status-only tracing was used; no intercepted responses, local business fixtures or screenshots were added.
- **Passed:** final20/20read/access assertions:15authenticated reports and5anonymous401. Sequential reads and2rounds of2/3concurrent analytical GETs covered both existing accounts. Final median3.628s; p95=31.717s because one RELAY intelligence read took31.717s. The other14were1.734–9.558s. The earlier dedicated-report batch median2.798s/p954.645s is retained above, not substituted for this slower final result. Source of the final outlier was not conclusively established; consistently low latency/guaranteed uptime is **not** claimed.
- **Passed:** final API build0warnings/0errors, frontend typecheck and targeted seven-file lint;11transport,8whole-load,19HAVEN request-regression groups,3launcher,13database-startup and32runtime quota/header assertions. The last2runtime assertions verify actual ASP.NET endpoint metadata overrides inherited group policies. Earlier blocked Deployment.Tests restore remains blocked and is not counted as passed. The full previous suite was not repeated.
- Only asynchronous recovery, runtime quotas, lease lifetime and startup changed. No chart markup/CSS/palette/layout/statistical definitions were redesigned. Current genuine browser coverage is1440px; a new all-mode desktop/tablet/mobile visual acceptance was not performed or claimed. Existing source/image baselines remain preserved.
- Current source inventory: root package scripts; canonical Python launcher; API rate helper/Program, existing TROVE/RELAY listing/report and seller store/category/onboarding read metadata; four analytical service readers, analytical fetch/deadline helpers and shared intelligence effect; dedicated runtime/startup/browser tests. Structure, frontend/backend flow, security, DS checklist/contracts, database migration-plan no-DDL note and development/service README were synchronized. The prior evidence-collection chart formatter edit was preserved.

Final health at2026-12-26 21:12:38 Asia/Karachi: web3000(PID12568), API5000(PID5936), API /health/db and Python8000(PID13360) allHTTP200. All three services remain running for the lead. Effective API runtime retains session5432, maximum4/minimum0, idle30s and reset-on-close. Current Python supervisor PID7620 owns the recovered worker. No task browser remains open; temporary logs/status-only traces are in ignored .tmp/analytics-reliability and the task TEMP folder. No authentication file or browser profile was saved in the repository. Changes remain uncommitted; no Git write/deployment/migration/payment/privilege change occurred.
