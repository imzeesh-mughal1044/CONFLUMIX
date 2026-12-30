# Backend / CRUD review — 29 December 2026

Current source is a substantial modular ASP.NET API, not the historical health-only scaffold. Existing typed validation, parameterized queries, ownership predicates, lifecycle checks, idempotency, row locking and restricted-role transactions remain authoritative. No business SQL, amount calculation, stock rule, reservation, allocation or FORGE selection algorithm was rewritten.

`ApiRequestProtection` adds per-process baseline quotas after authentication and before authorization: authenticated account 240/minute, anonymous network peer 600/minute, separate database readiness 30/minute. Cheap `/health` liveness is exempt. Existing seller/workspace/report/webhook budgets remain additional independent policies. Untrusted forwarded headers do not choose a partition. Behind a shared proxy, anonymous peers can share one budget; trusted proxy topology and multi-replica enforcement require deployed review. This is not distributed bot/DDoS protection.

Kestrel's default request-body cap is now 8 MiB; stricter route limits remain. Current inspected single-file flows cap at 5 MiB; the default covers multipart overhead and does not authorize an 8-MiB stored file. JSON nesting is capped at 32. Domain validation and file signatures remain necessary.

API response protection supplies nosniff/framing/referrer headers and private/no-store for authenticated, authorization-marked, auth, health and non-GET responses. Structured request timing logs route templates, method, status, elapsed time and a correlation reference. It does not record bodies, query strings, bearer credentials, cookie contents or concrete path identifiers. Existing exception/business logging is separate and not certified by this middleware alone.

Python admission checks the shared key before body reads, caps bodies at 16 MiB / 4,096 ASGI chunks and active non-health requests at two per worker. Excess capacity returns 503/Retry-After 2; oversize returns 413. GET `/health` remains available. Failed computation is not zero activity. Legitimate future payloads exceeding this cap need measured source reduction or an explicitly reviewed limit; successful small showcase tests do not prove every maximum-size population fits a free host.

The four-connection pool, restricted credentials, TLS, session topology, transaction-local actor handling, existing source-reader gates and connection release before Python are preserved. No extra database-connected benchmark replica was started. No blind retry of a business write was introduced.

Public TROVE list baseline already met the proposed 500-ms p95 target in a five-request sample. This does not establish all CRUD/analytics targets. Representative write persistence/concurrency and exhaustive BOLA acceptance were not repeated against genuine records; restricted-role live plan/grant review was completed in the continuation; see the dated read-only audit. See [database review](../database/INDEXING_AND_PERFORMANCE.md) and [verification](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md).


TROVE analytical reader follow-up (29 December 2026): a reproduced browse HTTP 500 traced to a reader explicitly disposed while still held by an outer await-using scope. A lexical scope now disposes reader/command/connection once before Python forwarding. No SQL predicate, privilege, pool budget or calculation changed. Rebuild passed; five final serial reads returned 200 and the final cold/warm browser pair recorded no HTTP errors. See the non-functional handover for raw evidence and remaining capacity limits.


## Verified continuation

The new report supersedes initial access-dependent assertions. Restricted-role catalog/ACL/Storage/Auth reads, four actual public SQL plans and rollback-only unpublished CRUD fixtures across all four modes completed. No hosted migration, grant or genuine marketplace row was modified. Every fixture was absent after rollback; stale-version and foreign-owner predicates rejected updates. This is not full HTTP lifecycle/concurrency/load acceptance.

TROVE/RELAY public product media, personal/store/account/FORGE photos, HAVEN resource/organization/need documents and FORGE task/execution downloads now finish read-only authorization/metadata scopes before Storage HTTP. RELAY public search, FORGE discovery and HAVEN organization/FORGE contribution analytics similarly release materialized read-only scopes before Python. Existing bounded download behavior replaces one unbounded per-request HttpClient path. No upload/mutation transaction scope was shortened.

The identical four-image/one-reference overlap experiment retained all image byte hashes and reduced reference median1336.8→364.6ms(n5); serial timings varied. The safe steady pool budget stays API4+web0+Python0, with maintenance reserved separately and replicas multiplying API slots. TLSRequire is encrypted but VerifyFull failed; do not report certificate validation or proven hosted capacity.

Actual Npgsql10metrics now report used/idle/max using the installed SDK's real tag names. Shared Python cache requires server-derived identity and exact input digest after fresh authorization/source reads; meaningful analytical outputs remain mathematically equal. FullPython413tests and livecache7passed. Safe public anonymous compression excludes Cookie/Bearer/private responses. See the final benchmark/security handover for unfavorable latency503/499/rate-limit observations and operational gaps.

## Continuation evidence - 30 December 2026

New lease telemetry exposed concurrent initialized-profile transactions holding the same account row while performing repeated WAN reads. ProfileStore now performs the initialized-account touch/profile/seller projection as one atomic CTE; linking/new/uninitialized paths retain their previous flow. It preserves existing last_seen/status/email semantics, suspended/deleted handling and seller participation. Read-only EXPLAIN (no ANALYZE) and3 exact persisted profile/seller projection comparisons pass. Normal authenticated calls retain their preexisting account-touch writes; diagnostics themselves were read-only.

Seller category selection now uses three result sets instead of category-times-attribute rows; all3 saved selection sets agree exactly. Two protected no-query completion-status routes use fresh existing seller/participation/store ownership and no-store. The layout guard requests this small response, while authoring keeps full taxonomy.3 real-account checks validate equality, wrong-mode403 and query400. No schema, eligibility or lifecycle rule changes. Remote payment reporter/start/resume lease contracts still need isolated ambiguous-outcome acceptance before financial refactoring; no genuine payment was initiated.
