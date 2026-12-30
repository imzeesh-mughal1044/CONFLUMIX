> Methodology correction - 30 December 2026: the older routed browser harness disabled HTTP cache, so its warm-browser-cache label is not reliable. Historical measurements/failures below are retained but are not current cold/warm cache acceptance. Current unrouted five-pair traces, content-completeness failures and comparable per-route results are in the30December continuation section of FINAL_PERFORMANCE_BENCHMARKS.md. A fast heading/hero without completed primary content is not a successful full-content load.

# Initial non-functional baseline — 29 December 2026

Historical first-pass evidence follows. The continuation established comparable full-content production baselines and live restricted-role database measurements; use [the current final measurements](FINAL_PERFORMANCE_BENCHMARKS.md) for acceptance. Initial shell-only results are not content/performance acceptance.

Scope: the project lead's non-functional assignment, with the explicit **8-character** prospective password minimum overriding its proposed 15-character rule. This document describes measured evidence, not production sign-off.

Artifacts are outside Git under `F:\CONFLUMIX-DEMO\NON-FUNCTIONAL-VERIFICATION\`. Reproduce using `scripts/Measure-ConflumixNonFunctional.cjs --output=<external directory>`; add `--auth-only` for approved existing-account checks. Scripts never save credentials, browser profiles, cookies, tokens or response bodies. Prospective engagement and notification mutations are suppressed in browser measurement contexts. Signup/password UI fixtures are separately labelled and blocked before provider writes.

## Environment and method

Windows, Node 24.19.0, 8 logical CPUs, 7.9 GiB RAM, local web/API/analytics with remote Supabase. Normal services were absent at initial port inspection and started by this task. An isolated `CONFLUMIX_VERIFY_BUILD=1` Next production build used port 3100; it was stopped after its baseline. API pool remains maximum 4/minimum 0, session pooler and TLS unchanged. No second database-connected API instance was started.

Serial page observations use one fresh browser context per public route, followed by a same-context reload. The first route also includes a freshly started server; later cold-browser samples do **not** represent cold server startup. No inference about internet hosting, free-tier sleep or real-user traffic is justified.

- Development: 9 public routes × 2 observations = 18; existing-account workspace routes × 2 = 20 observations across the three configured account configurations. All recorded navigations completed without harness failures; authenticated samples recorded zero browser runtime errors.
- Production: 6 public routes × 2 = 12 observations, using the unchanged frontend build. Production-authenticated timing was not measured on port 3100: the normal API CORS configuration intentionally remains scoped to approved origins.
- API: 5 serial requests per path per batch. `/api/reuse/listings` is **404**, not a public-discovery performance result; it is retained in raw reports as a harness route-selection limitation.
- LCP/FCP/CLS are browser laboratory observations. Accumulated long-task blocking is a lab proxy, not standard Lighthouse TBT. INP, true content-usability time, SQL execution/acquisition distributions and reliable CPU/RAM distributions remain unmeasured.
- Cross-origin transfer sizes can be hidden by Resource Timing permissions. Observed transferred bytes are lower bounds, not complete network accounting.

## Principal measured findings

Development homepage observation: approximately 14.9 seconds cold-browser/first-route versus 2.6 seconds warm, including settling waits. TROVE browse: 17.5 versus 3.0 seconds. These are not SQL timings.

Production warm TTFB was 7–15 ms on the six sampled routes. Initial production homepage TTFB was 3,968 ms and LCP 8,256 ms; the warm observation was 15 ms / 360 ms. One pair is not a statistically reliable distribution. Carousel paints, process startup, filesystem and network caches can affect observations.

The initial production homepage recorded 89 resource/navigation requests; warm 90. Source review found broad automatic route prefetching through the shared GeographicLink. Repeated location selectors used uncached public reference requests. These findings justify bounded intent-based prefetching and public reference single-flight caching; they do not justify changes to financial queries or authorization caching.

Public TROVE list API baseline, n=5: median 227.7 ms, p95/max 339.4 ms, min 143.1 ms. Database readiness HTTP baseline median 120.4 ms, p95/max 208.1 ms. This includes network and application work and does not isolate PostgreSQL execution time. No index migration is justified from these samples alone.

See [final comparison](FINAL_PERFORMANCE_BENCHMARKS.md) for post-change evidence and regressions. Existing reports are historical, not substitutes for these measurements.
