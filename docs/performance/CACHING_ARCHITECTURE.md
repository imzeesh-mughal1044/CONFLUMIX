# Cache contract — 29 December 2026 continuation

This continuation supersedes the first pass's public-location-only inventory. Cache keys never contain passwords, raw JWTs, refresh tokens or personal contact values.

| Newly implemented layer | Key / lifetime | Bounds and invalidation | Verification |
|---|---|---|---|
| Browser standard FORGE references | Exact API origin plus `/api/tasks/categories` or `/api/tasks/skills`;15min from completion | Eight LRU entries,512KiB streamed response,4,096 chunks,20s deadline; public-cache implementation reused | Shared expiry/cloning/capacity fixtures; exact allowlist source |
| Browser identity reads | Operation plus immutable user ID where applicable; in-flight only |32 pending; generation invalidation on account switch/logout/user update; settled promises removed; server-runtime bypass | `identity-singleflight.cjs`,9 assertions |
| Browser seller/organization metadata | Account ID plus exact five-resource allowlist; in-flight only | Same coordinator implementation; independent cancellation/clones; successful seller/onboarding/org/profile mutations invalidate; auth switch/logout clears; server bypass | `account-metadata-reads.cjs`,11 assertions |
| Python computation | Endpoint + server-derived account UUID/public scope + SHA256 of complete analytical input;30s |32 entries,4 MiB total response bytes,256KiB/entry,1MiB cacheable input,16 pending; LRU, expiry, generation clear; only200 JSON, no cookies |11 cache fixtures and four real analytical-equivalence cases |
| Public card image optimization | Exact eligible TROVE/RELAY GUID proxy URL + Next width/quality key | Existing public60s freshness retained; WebP,6MiB upstream body, no redirects; private/signed URLs excluded | `public-media-csp.cjs`; production network acceptance separately recorded |

For Python, ASP.NET validates JWT/ownership and rereads persisted inputs **before every cache lookup**. `AnalyticsContextHandler` removes caller-supplied scope and derives it from the verified principal. Period, seller/org/resource, role-sensitive projections, currency, filters and source versions are represented by endpoint/account and the complete input digest. Semantically equivalent JSON formatting may miss; that is a safe efficiency limitation. A committed mutation changes the next eligible input digest; failed/rolled-back writes do not create a new snapshot. Permission withdrawal is rejected before a cached computation is considered. This does not cache inventory, reservations, payment or allocation authority.

Private computations require a canonical account UUID; anonymous caching has three explicit public analytical routes. Service-key/body/admission controls precede cache lookup. Errors and oversized results bypass storage. One pending computation is shared per key; cancellation/failure releases waiters. `ANALYTICS_RESULT_CACHE_ENABLED=false` disables it for comparison/rollback. Old inputs expire within30s; restart clears memory. Identical inputs from two accounts still occupy distinct private entries.

Every browser/Python process owns its cache. Multiple API instances reauthorize/reread; Python workers may independently compute the same input. There is no distributed coherence claim, Redis or new service. Reference administration may take15min to appear in an existing browser; submitted IDs are revalidated. Signed URLs retain their existing3,600s validity, are generated in bounded batches, and are never persisted/cached by the new helper.

## Mechanisms evaluated and excluded

- Browser HTTP caching: hashed assets/already-public60s media only; private/auth/mutation responses stay no-store.
- Next Data/Full Route caching: production script nonces require request-time HTML/no-store. Never cache nonce HTML; image/static caches remain separate.
- Server request memoization: no module-level private sharing; browser coalescing explicitly bypasses server execution.
- ASP.NET IMemoryCache/output caching: not added for business discovery/shop payloads because availability, visibility, moderation and category counts require fresh validation; no reliable cross-instance invalidation source exists.
- TROVE/RELAY category/attribute responses include seller definitions/counts and are not treated like stable FORGE standard references. Public shops/listing metadata stay fresh.
- Dashboards, saved entities, preferences, messages and financial details have no new shared completed HTTP-response cache.

## Preserved first-pass reference layers

| Layer/data | Lifetime and key | Bound / invalidation | Security boundary |
|---|---|---|---|
| Public geographic metadata in a JS runtime | 15 minutes after successful completion; API origin + allowed location path + sorted query parameters | 128 LRU entries, 16 pending loads, 20-second underlying fetch timeout; expired/evicted/cleared entries reload | Only `/api/v1/locations` public reference data; no authorization header or private address query |
| Concurrent matching location reads | One in-flight promise per exact normalized URL | A cancelled consumer does not abort another consumer's shared read; failure removes the entry | Each consumer gets a structured clone; no mutable shared object |
| Existing public published-media HTTP cache | Existing endpoint policy (some media max-age 60 seconds) | Existing publication/media checks remain | Private bucket remains private; server proxy authorizes eligible public assets |
| Authenticated / auth / mutation / health API responses | private, no-store | Fresh server decisions | No new shared response cache |
| Inventory, reservations, checkout, payments, contributions and allocations | No new cache | Existing transactional fresh reads | Never decided from cached reference/browser values |
| Private analytical computations | Scoped input-digest cache above | Fresh authorization/source reads first | No route-only, token-keyed or cross-account entry |

Reference rows are not edited by normal marketplace mutation handlers, so there is no invented after-commit invalidation hook for them. An administrative catalogue update can be visible up to 15 minutes later in an already open browser. Page reload/runtime restart clears memory; explicit `clear()` exists. The API revalidates submitted location IDs against current data; cached labels never authorize a write or resurrect a retired location.

Equivalent reference query ordering shares a key. Distinct origins, paths, filters and pagination remain distinct. Reference keys contain no account or token values. Private computations and simultaneous metadata reads instead include immutable account identity and the guards above.

There is no Redis, shared process cache or distributed coherence claim. Each browser/server JS runtime owns its own bounded cache; a new API replica does not inherit it. Tests cover deduplication, one-consumer abort, expiry, errors, capacity eviction, cloning and clear behavior. [Measured lookup comparison](FINAL_PERFORMANCE_BENCHMARKS.md) distinguishes an intentional warm-cache hit from a faster database query.

## Continuation evidence - 30 December 2026

Public RELAY browse analysis joins the existing bounded Python computation allowlist, with the same complete-input digest, owner/public scope, TTL and memory limits. The latest full Python suite passes415 tests including numerical equivalence and every registered protected route. Cache telemetry now distinguishes hit/miss/coalesced computation; cache-hit ASGI requests can remain unmatched in endpoint telemetry because no endpoint executes. Real as-of/observedThrough changes deliberately produce different keys, so synthetic warm pairs are not evidence of actual dashboard hit rates. No clock/denominator field was removed to manufacture hits. No authoritative payment/inventory/ownership cache was introduced.
