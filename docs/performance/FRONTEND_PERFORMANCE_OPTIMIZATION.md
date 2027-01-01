# Frontend non-functional corrections — 29 December 2026

The approved marketplace layouts/theme/navigation/chart definitions remain. There is no parallel design system or predictive ranking. Current source builds in production; representative screenshots and CSP/runtime acceptance are reported separately from whole-site visual certification.

| Change | Purpose / boundary | Evidence |
|---|---|---|
| Intent-based GeographicLink prefetch | Avoid every visible card prefetching its destination; focus/pointer intent and explicit caller settings retained | Existing shared-reference fixtures and public before/after JSON |
| Public location/FORGE reference caches | Bounded15minute LRU/singleflight/deadline; stable references only | Cache contract/fixtures |
| Identity and account metadata in-flight coalescing | Immutable account+resource, clones/cancel isolation,20sdeadline; no completed private cache | identity9/metadata11 assertions |
| HAVEN Studio dynamic modules | Legacy charts/authoring load on disclosure; existing analytical definitions/CSS retained | Production build and HAVEN read acceptance |
| Public image optimization | Exact eligible GUID proxy,WebP,6MiB/no-redirect bound; no private/signed source | public-media-CSP16 and network records |
| Owner media-signing batches | Deduplicate and serialize batches of100paths,1000reference bound; existing3600s lifetime and RLS | private-product-media8fixtures; real owner access separately |
| Enforced nonce CSP | Fresh16random-byte nonce; request-time HTML,no unsafe inline/eval scripts; styles allowance documented |7 pages+client navigation, authenticated security19 |
| Optional account security UI | Existing settings disclosure, labelled inputs, keyboardfocus,44px targets,5widths; policy minimum 8 | Genuine identity/browser checks; factor/password mutations intercepted |

Nonce HTML is dynamic/no-store, adding rendering work. Public full-content measurements show both improvements and regressions; [exact results](FINAL_PERFORMANCE_BENCHMARKS.md) supersede earlier shell-only findings. JavaScript bytes and request counts did not uniformly fall. Synthetic key-paint latency is not field INP; no blanket performance-target claim.

Account profile metadata is allowlisted by the coordinator but not every profile consumer was migrated. Independent signed-media callers outside the three wired authoring/grid surfaces remain. Existing provider-backed login/session architecture remains; optional security UI is not a mandatory-MFA/BFF rollout.


## Measured final continuation - 30 December 2026

Root search-parameter suspension, redundant homepage federation, broad prefetch and lazy RELAY LCP image scheduling were corrected with the existing layout/design. The first2 RELAY browse images become eager/high; private source exclusions and public byte optimization remain. A preexisting mobile/tablet toolbar character-column defect was visually found despite no horizontal overflow: the summary spans both mobile grid columns and Sort stays on one line at every width. No marketplace palette, sidebar or chart redesign. Desktop1440 performance traces and actual5width workspace/3width public screenshots are separate acceptance.

TROVE/RELAY cold and warm LCP medians improved. The earlier RELAY warm p95 worsened80ms; a separate final-layout repeat improves it and retains all older observations. One homepage observation remains incomplete at8s and old home baselines had0cards, so no whole-home speedup or all-target sign-off. See FINAL_PERFORMANCE_BENCHMARKS.md for exact n5median/p95/phase/CPU measurements and unfavorable runs. Current source/role/visual limits remain in the A-M handover.
