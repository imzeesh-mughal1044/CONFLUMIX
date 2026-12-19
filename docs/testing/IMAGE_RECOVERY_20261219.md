# Logo and card-image recovery ? 19 December 2026

## Observed causes

The original `/CONFLUMIX_nav.png` was valid, but its browser-selected Next optimized256px WebP cache file contained zero-filled bytes despite HTTP200/image-webp. A second derived cached image was similarly corrupt. The optimizer's PNG variant and384px WebP were valid. HTTP status alone had missed this browser-decoding failure.

HAVEN public resource photos separately returned503. The restored `HavenOrganizationEndpoints.Storage` allowlist accepted organization/need documents but omitted the existing private `haven-resource-media` bucket used by `HavenResourceMedia`. Current upstream had a broader storage helper; the restored restrictive guard prevented the approved resource media proxy from constructing its request.

## Changes

- `apps/api/HavenOrganizationEndpoints.cs`: explicitly allow the existing `HavenResourceEndpoints.Bucket`, while retaining the document buckets, UUID object-path validation, HTTPS restriction and server-only credential handling. Public/owner endpoint eligibility and asset ownership/visibility predicates remain unchanged. No bucket was made public and no grants/policies/migrations changed.
- Removed only two positively identified corrupt derived image-cache files under the verified workspace `.next/dev/cache/images` directory. Source images, uploads and valid cache entries were preserved. The optimizer regenerated a valid256px WebP without disabling optimization or changing the logo/component/layout.
- `tests/backend/SharedAccount.Tests/Program.cs`: check all three allowed buckets, unknown-bucket rejection and resource-photo path-traversal rejection using dummy configuration without network/storage writes.
- `tests/frontend/marketplace-image-smoke.cjs`: real guest browser image decoding across all four marketplace logos at1920/1440/1024/768/390, plus actual card image decoding after lazy images enter view. Business writes are intercepted.

## Verification

Fresh API/test build passed, zero warnings/errors.75 cumulative backend/read-only hosted checks passed. The formerly503 HAVEN image now returns200/image-jpeg and fully decodes at437x457. Regenerated optimized logo returns200/image-webp and fully decodes at256x49.

Actual Chrome checks passed20 responsive logo decodes and11 real catalogue card photos (five TROVE, five RELAY, one HAVEN); zero attempted business writes. Evidence: `tmp/image-recovery/browser-results.json`, card/logo screenshots and `removed-corrupt-cache.json`. Initial test collection ran before asynchronous catalogue cards mounted; the corrected final test explicitly waits for real images and verifies decoding, not just HTTP200. Previously observed aborted image requests during page navigation were not treated as storage failures.

Existing layout/theme/sidebar/forms and shared-account frontend source are unchanged. No replacement/fabricated product photos, database rows, uploaded assets, payment or migration was created. Git remains read-only; existing unmerged index entries remain project-lead-owned. Genuine authenticated browser tests remain unverified under the lead's existing instruction.

The identified API was restarted to load the one-line storage fix; web and analytics were reused. Final service health/status is recorded below. Browser hard refresh (Ctrl+Shift+R) is appropriate for already-cached corrupt responses or cards retaining an earlier image-error state. Next's pre-existing security-upgrade advisory remains a separate maintenance item; no dependency upgrade was attempted.

Final health: web3000 /privacy, API5000 /health and analytics8000 /health each returned HTTP200; all remain running for manual acceptance.


## Recurring header/footer logo correction (2026-12-19)

The lead again reported a broken logo on the authenticated HAVEN analytics header and footer. At this investigation the original PNG and sampled optimized256/384px WebP responses decoded correctly; the exact current authenticated failure could not be reproduced without the unavailable test account. Earlier evidence above positively identified corrupt optimizer responses. Clearing derived cache alone did not provide lasting protection.

All six official logo instances now use Next Image `unoptimized`, serving the existing `/CONFLUMIX_nav.png` directly: public header/footer, both authentication logos, system-state header and administration boundary header. Dimensions, priority, alt text, CSS and links are retained. This bypasses derived-logo cache failures everywhere these shells are reused; product photos retain optimization. The tradeoff is the original approximately145KB logo instead of a smaller derived variant, reused from the same URL. No replacement artwork or layout/CSS/sidebar/business/API/database change.

Changed implementation: `public/public-shell.tsx`, `auth/auth-shell.tsx`, `system/system-state-page.tsx`, `admin/admin-boundary-page.tsx` under components. Existing `tests/frontend/marketplace-image-smoke.cjs` now checks both header and footer at all five widths and requires the original logo URL.40 live responsive logo decodes and11 actual card-image decodes pass.10 additional guest shell/viewport checks pass for auth/error routes and protected redirects; these are not signed-in HAVEN/admin acceptance.55 populated controlled HAVEN layouts plus empty/failure/recovery assertions pass. Approved organization shell/workspace CSS/navigation state still match HEAD. Screenshots and results: `tmp/image-recovery/`; controlled Studio captures: `tmp/shared-haven-integration/visual/`.

Hard-refresh the existing signed-in tab to load updated component code. Genuine authenticated browser acceptance remains UNVERIFIED. Git writes and database migrations remain prohibited and were not performed.

Final checks for the recurring-logo correction: TypeScript and changed-component ESLint both exit0; git diff --check passes. Existing web3000 PID7328, API5000 PID14404 and analytics8000 PID9836 were reused without restart; all three HTTP health checks return200. No temporary services were started. A full production build was not repeated for this logo-only prop change; the earlier comprehensive build applies to the pre-correction snapshot.
