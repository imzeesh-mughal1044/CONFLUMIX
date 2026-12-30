> Methodology correction - 30 December 2026: the older routed browser harness disabled HTTP cache, so its warm-browser-cache label is not reliable. Historical measurements/failures below are retained but are not current cold/warm cache acceptance. Current unrouted five-pair traces, content-completeness failures and comparable per-route results are in the30December continuation section of FINAL_PERFORMANCE_BENCHMARKS.md. A fast heading/hero without completed primary content is not a successful full-content load.

# Final performance evidence — 29 December 2026

This report supersedes the earlier shell-only port3100 observations. The continuation baseline and accepted production build use the same verification-only same-origin API rewrite, loading real API content without changing normal API CORS. No BFF session migration was activated. The verification proxy skips a redundant provider lookup only for API forwarding; ASP.NET independently validates bearer tokens and domain ownership.

Environment: Windows, Node24.19.0, 8 logical CPUs, 7.9GiB RAM; Next production build/start on3100, API5000, Python8000, remote Supabase. Serial browser cold/warm pairs, n=1 per route/state; no browser sessions, headers or response bodies exported. API sample n=5. Cold browser cache does not mean cold remote DB/process. Screenshots/resource records accompany JSON outside Git. These are laboratory observations, not field INP/Core Web Vitals, Lighthouse TBT, load capacity, causal experiments or hosted SLOs.

## Comparable full-content public workload

22 observations per run;11 routes × cold/warm browser. Both have0 harness failures and0 runtime errors. The accepted frontend run predates the final backend lease-only correction; the separate identical media experiment measures that correction. Normal marketplace queries/permissions/formulas are unchanged.

| Metric, median across22 observations | Before | Accepted frontend |
|---|---:|---:|
| ttfbMs | 10.450 | 24.800 |
| lcp | 464.000 | 652.000 |
| cls | 0.053 | 0.053 |
| requestCount | 51.000 | 54.500 |
| jsBytesObserved | 275,911.000 | 273,821.000 |
| imageBytesObserved | 485,218.500 | 285,853.000 |
| longTaskBlockingMs | 0.000 | 26.500 |
| totalObservedMs | 3,461.338 | 4,303.304 |

No universal improvement is claimed: request counts, JS bytes, layout shift, blocking or TTFB may regress. Nonce CSP forces request-time HTML, adding work and disabling Full Route HTML caching. LCP also depends on image/network/process state. Transfer figures are browser-observed lower bounds; CDP adds byte/heap/task-CPU detail only in later runs, so those are not before/after savings.

| Route | Browser cache | TTFB before/after ms | LCP before/after ms | CLS before/after | Requests before/after |
|---|---|---:|---:|---:|---:|
| `/` | cold-browser-cache | 4390.2/2289.1 | 5236/3660 | 0.1870/0.1870 | 53/55 |
| `/` | warm-browser-cache | 9.0/33.7 | 240/292 | 0.1870/0.1870 | 52/54 |
| `/new-products` | cold-browser-cache | 77.2/129.0 | 792/2196 | 0.4017/0.4011 | 38/39 |
| `/new-products` | warm-browser-cache | 5.6/23.3 | 480/860 | 0.4015/0.4011 | 38/39 |
| `/new-products/browse` | cold-browser-cache | 115.8/85.9 | 2724/1916 | 0.0961/0.0961 | 57/59 |
| `/new-products/browse` | warm-browser-cache | 5.9/52.7 | 820/1316 | 0.0961/0.0961 | 57/59 |
| `/reuse` | cold-browser-cache | 272.3/71.9 | 484/400 | 0.0027/0.0021 | 40/41 |
| `/reuse` | warm-browser-cache | 9.0/21.3 | 144/212 | 0.0027/0.0021 | 40/41 |
| `/reuse/browse` | cold-browser-cache | 97.6/47.0 | 1344/1064 | 0.0207/0.0207 | 55/56 |
| `/reuse/browse` | warm-browser-cache | 6.6/19.8 | 1020/936 | 0.0207/0.0207 | 55/56 |
| `/tasks` | cold-browser-cache | 34.7/47.4 | 288/296 | 0.0419/0.0412 | 47/44 |
| `/tasks` | warm-browser-cache | 5.4/11.7 | 164/164 | 0.0419/0.0412 | 47/44 |
| `/tasks/browse` | cold-browser-cache | 6.0/23.2 | 400/324 | 0.0531/0.0531 | 34/35 |
| `/tasks/browse` | warm-browser-cache | 5.3/17.4 | 200/220 | 0.0531/0.0531 | 32/33 |
| `/donations` | cold-browser-cache | 50.9/69.2 | 352/444 | 0.0053/0.0046 | 83/80 |
| `/donations` | warm-browser-cache | 6.4/19.9 | 172/228 | 0.0053/0.0046 | 83/80 |
| `/donations/needs` | cold-browser-cache | 117.3/22.8 | 368/292 | 0.1761/0.1761 | 50/52 |
| `/donations/needs` | warm-browser-cache | 16.7/19.7 | 144/224 | 0.1761/0.1761 | 50/52 |
| `/donations/resources` | cold-browser-cache | 5.5/22.3 | 2464/5440 | 0.0940/0.0933 | 70/68 |
| `/donations/resources` | warm-browser-cache | 11.9/26.3 | 2236/5052 | 0.0940/0.0933 | 70/68 |
| `/search` | cold-browser-cache | 57.6/29.8 | 448/7604 | 0.0155/0.0021 | 46/58 |
| `/search` | warm-browser-cache | 4.0/22.2 | 3000/8360 | 0.0021/0.0021 | 68/59 |

Accepted-run synthetic Shift-key→two-animation-frame median: 13.5ms. This is a lab responsiveness proxy, not field INP. Usability is an upper-bound h1/control/no-page-skeleton observation after load/network idle, not a user study. Five screenshot widths are1920/1440/1024/768/390.

## Database connection contention correction

Materialize authorized media metadata or analytical source data, then dispose the reader/command/transaction/connection lexically before HTTP Storage/Python work. Mutation/upload transaction boundaries were preserved. Four TROVE public images plus one reference read, max5 simultaneous HTTP reads,5 overlap samples; all succeeded and every returned image byte hash was identical before/after.

| Reference latency | Before median / p95 ms | After median / p95 ms |
|---|---:|---:|
| serial | 360.3 / 2578.1 | 693.6 / 5966.6 |
| underMediaOverlap | 1336.8 / 1765.4 | 364.6 / 1247.5 |

At n5 p95 is the maximum. Serial startup/network timing worsened; the overlap result supports releasing scarce slots but does not isolate all remote-network variation. No pool-size increase was used.

## Analytical computation experiment

Five synthetic24-row cold/warm pairs per actual mode function; same output/chart payload exactly preserved. Cache32 entries/4 MiB/30s; no hosted records/network in this microbenchmark. Tracemalloc was separate from timing and excludes complete native/RSS memory.

| Mode | Cold median ms | Warm median ms | Exact output equality |
|---|---:|---:|---|
| trove | 406.6174 | 0.2443 | True |
| reuse | 1.9824 | 0.1034 | True |
| forge | 10.2227 | 0.1358 | True |
| haven | 69.2778 | 0.1592 | True |

Live service cache acceptance7 checks separately verifies per-account isolation, missing-key rejection before cache, changed-input freshness, expiry and exact output. Some real payloads include changing as-of timestamps and deliberately miss the digest cache. No all-endpoint warm speed claim.

## Database/CRUD evidence

Four actual default public SQL plans were measured once: TROVE22.368ms, RELAY58.217ms, FORGE52.887ms, HAVEN43.643ms execution. Network/connection acquisition is separate. Rollback-only synthetic SQL CRUD exercised all4 modes, stale-version and foreign-owner rejection, followed by absence checks;0 residual fixtures. This is not a full HTTP/lifecycle/stock/payment throughput benchmark.420current indexes inspected; one16 KiB duplicate index proposed for approval only, none applied. See the [audit](../database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md).

## Reproduction and limitations

Raw directories: `continuation-production-baseline`, `continuation-production-accepted`, `continuation-production-accounts-final`; JSON files `continuation-media-pool-before/after.json`, `continuation-analytical-cache-benchmark.json`, `continuation-four-mode-query-plans.json`, `continuation-rollback-crud.json`. All under the external verification directory. `scripts/Measure-ConflumixNonFunctional.cjs` supports explicit base,auth-only,role and interval flags. Authenticated reloads are paced30s to respect existing limits; earlier unpaced429 observations are retained and excluded from clean acceptance.

A separate earlier311-request log aggregate contained one analytics 503 and13cancelled499 responses, with p95 5,135ms. That unfavorable operational observation triggered the connection audit. It is not omitted or reclassified as zero activity. No measured basis exists for increasing pool4 or removing protections.


## Final paced authenticated run: failed acceptance retained

`continuation-production-accounts-final/measurements.json` contains16completed timing observations, eight HTTP500/503 responses and one HAVEN sign-in/navigation timeout. Twelve community observations completed without HTTP errors before the later failure interval. The overall run is **not clean acceptance** and is not used to claim that all three accounts or every report completed successfully. Some early screenshots show calculating states; h1/control visibility was only a shell readiness upper bound, not analytical completion.

The API logs show Npgsql connection/read TimeoutException events affecting independent metadata/background readers. Subsequent DB health returned200; configured pooler TCP5432 and Supabase HTTPS were reachable. The exact upstream/network cause is not established. No password, grant, role, pool-size, provider setting or transaction rule was changed in response. A separate bounded content harness waits for genuine analytical HTTP200, finished response bodies and cleared busy states; final outcomes are recorded in the handover. It does not erase this failure or establish production reliability.

Redacted failure evidence: `continuation-database-timeout-review.json`. One diagnostic physical-memory observation showed891MiB available of8072MiB; this single observation does not establish the cause or prove absence of paging. Warm normal frontend health is checked separately after development compilation.

## Production trace continuation - 30 December 2026

These results supersede the older cache labels above. Chrome desktop1440x1000/DPR1 on the same Windows laptop; no artificial network/CPU throttle. Five independent contexts per route, each cold browser navigation then normal same-context warm navigation. No Playwright route interception (it disables browser HTTP cache). Same-origin verification rewrite reaches the existing JWT-validating API; normal production auth/CORS is unchanged. Server/image caches were not forcibly reset. Eight-second fixed observation window; public engagement writes are suppressed in memory. No additional task-owned build/test/browser workload ran during the final30-observation run. Shared WAN, server cache, background services and physical-memory pressure are not controlled production capacity.

`continuation2/lcp-before` and `lcp-accepted` each contain30 observations. TROVE and RELAY retain exactly the same12 listed-ID fingerprints per observation across those builds. Median/p95 below are milliseconds, n5 per cell; nearest-rank p95 is the maximum at this small n. Do not use it as a statistically stable field p95. A later scoped toolbar correction fixes the label at all widths and spans the summary on mobile. Final RELAY measurements are repeated after that correction; TROVE/home layouts are unaffected.

| Page/cache | Before LCP median / p95 | Current LCP median / p95 | Completion qualification |
|---|---:|---:|---|
| TROVE browse cold |3168 /6220|2976 /3756|5/5 full primary content,12 unchanged IDs |
| TROVE browse warm |1252 /1408|704 /928|5/5 full primary content,12 unchanged IDs |
| RELAY browse cold |2120 /3040|1096 /2100|5/5 full primary content,12 unchanged IDs |
| RELAY browse warm |1432 /2408|852 /1352|5/5 full primary content after the final toolbar correction |
| Home cold hero only |1544 /4848|636 /2112|Before0cards vs current9; not equivalent full-content acceptance |
| Home warm hero only |584 /612|232 /276|Before0cards vs current9; one current observation still loading at8s |

The final harness exits1 for that incomplete homepage observation. It remains a genuine fixed-window completion failure, not an API500 claim, invented zero or clean30/30 pass. All30 observations have zero page runtime errors and zero CSP violation directives. Final RELAY repeats (`lcp-relay-readable-final`) add10 observations after the all-width toolbar correction,0failures,12unchanged IDs each. Its cold1096/2100 and warm852/1352 supersede only the earlier RELAY current-build cells; all previous30-observation runs remain. Current root medians include9 cards instead of the old incomplete0-card state, so the hero timings cannot be advertised as a controlled whole-page speedup. Current home medianCLS is0.110, TROVE0.096, RELAY0.020; not every target is met. TROVE cold median remains above2.5s. The preceding build had an unfavorable RELAY warm p95, retained below; the final corrected-layout repeat improves it. No overall performance sign-off.

### Actual LCP and rendering evidence

Home LCP is the existing sale-banner image; TROVE is an embedded descriptive chart image; RELAY is the first visible listing photograph. Public image byte optimization stays enabled and private media remains outside shared optimization. RELAY trace showed lazy/auto LCP; only the first2 browse card images now use eager/high priority, while the rest and all other default card consumers stay lazy. Final RELAY LCP candidates are eager/high in all10 observations. The dominant remaining discovery delay includes waiting for the authorized listing/API result, not just image scheduling.

| Page/cache | Median TTFB before -> current | Median LCP discovery before -> current | Median download before -> current | Median render delay before -> current |
|---|---:|---:|---:|---:|
| RELAY cold |31.4 ->40.7|1990.7 ->985.7|28.6 ->11.2|39.4 ->61.0 |
| RELAY warm |33.8 ->52.5|1307.7 ->701.6|0 ->0|88.0 ->71.3 |
| TROVE cold |49.7 ->53.0|not separately measurable|embedded image|not separately measurable |
| TROVE warm |39.0 ->36.6|not separately measurable|embedded image|not separately measurable |

The old embedded-chart residual3123.9ms/1192.3ms was NOT an isolated element-render delay: it includes API/data/image generation. The corrected harness returns null plus this reason. Blocking stylesheet/script resources, CDP priorities/cache/bytes, API waterfall and sanitized duration-only trace events are in each raw observation. No headers/bodies/session contents/raw trace arguments are exported. Individual phase medians need not sum to median LCP.

| Page/cache | Script CPU median before -> current | Task CPU median before -> current | Layout CPU median before -> current | Style CPU median before -> current |
|---|---:|---:|---:|---:|
| TROVE cold |427.3 ->343.4|1384.4 ->1032.2|183.1 ->153.5|135.6 ->61.4 |
| TROVE warm |225.6 ->218.5|675.0 ->545.6|17.5 ->14.3|46.0 ->31.4 |
| RELAY cold |350.9 ->284.6|1125.5 ->772.3|153.1 ->104.0|98.3 ->64.3 |
| RELAY warm |175.6 ->150.8|726.8 ->483.0|11.8 ->10.9|65.8 ->32.6 |

Current React-handler-observed medians: home cold919.7/warm294.3ms; TROVE712.7/325.6; RELAY647.6/327.3. This is a hydration-readiness proxy, not complete hydration duration. Fixed-window long-task blocking proxies are home172/1ms, TROVE133/0ms, RELAY150/0ms cold/warm; they are not LighthouseTBT. A trusted header-search toggle records EventTiming durations after the LCP snapshot; sub16ms entries may be absent. It is not field INP. No fabricated before distributions exist for these new proxy fields. Root CPU is not compared because baseline content was incomplete.

### Changes linked to measurements

The root route no longer suspends the entire hero on client search parameters. Home discovery uses4 source calls, max2concurrent and progressive results; the global top4 uses the exact existing date/mode/ID order rather than a fifth redundant federation.204 assertions cover ordering, partial failure and cancellation. Product/RELAY/seller links use existing intent prefetch to avoid unrequested RSC storms.

Actual lease-source metrics identified concurrent ProfileStore initialized-account reads holding one account-row lock across several WAN round trips. A one-statement atomic touch/profile/seller projection retains new/link fallback and existing eligibility rules. Read-only EXPLAIN and3 exact persisted profile/seller projections match. Category configuration now returns separate selection result sets instead of a category-times-attribute cross product;3 saved sets match. A measured full-category guard call took5971ms in one earlier waterfall; the guard now requests only fresh protected completion status. This is n1diagnosis, not a distribution.

`continuation2/content-accepted/results.json` has10 genuine content-ready passes across3 existing identities and50width observations. Actual n1 read-ready times: TROVEproducts16231ms, TROVEanalytics11338, personalRELAY5275, FORGEpublisher5922, FORGEsolver5451, saved2122, notifications2124, professionalRELAY12954, HAVENanalytics8883 and personalresources11313. Earlier profile-final resource time3832ms was faster; do not select favorable observations or call these controlled p95 gains. These still miss fast-dashboard targets. The harness suppresses engagement/notification mutations; before that exact refresh interception was added, the legacy seller sidebar could refresh derived notification summaries. No payment/order/contribution mutation was attempted.

### Unfavorable retained runs and boundary

`lcp-after` RELAY cold p954352ms and warm median1584ms were worse than baseline. `lcp-final` TROVE warm median1300/p951864 worsened and some RELAY paints had0cards, with5072/5732ms tails. The old harness did not flag incomplete content, so its zero failure counter is not completion acceptance. Raw directories remain unchanged. Earlier API timeout/500/503 and account-navigation failures above remain historical evidence; later10/10 access does not prove uninterrupted reliability. The30-observation pre-layout trace has one incomplete homepage observation and RELAY warm p952488ms versus baseline2408ms. Its later final-layout repeat has0incomplete, cold1096/2100 and warm852/1352; this repeat was triggered by the failed text-legibility assertion, not by a favorable-score selection. All runs remain, including the6/7 failed CSP/readability run. RELAY median TTFB remains slower than baseline, and cold element render delay rises; the phase table retains those unfavorable results.

Actual restricted same-connection SELECT1n10 median115.95/p95122.62ms establishes a network floor, not SQL execution latency. Four default SQL plans and rollback-only fixtures remain scoped evidence. Real as-of inputs change analytical cache keys; synthetic warm computation savings do not prove live dashboard hit rate. Payment remote-I/O leases retain their financial ambiguity contracts pending isolated outcome fixtures. No pool increase, speculative index, changed analytical denominator, hidden error or softened authorization was used.

Reproduce the unrouted trace against the isolated production3100 server with `node scripts/Measure-LcpBreakdown.cjs --samples=5 --settle-ms=8000 --output=<approved external directory>`. Restore/start only task-owned processes per the lifecycle helper. Missing historical entity/CRUD/load distributions, hosted proximity/capacity and isolated financial/factor/engine/recovery acceptance remain separate dependencies, not invented results.
