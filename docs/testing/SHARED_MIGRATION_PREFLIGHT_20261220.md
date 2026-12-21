# Shared migration verification ? 20 December 2026

Supabase MCP now connects to `https://ddjwwkhvtcmuwkjjukbk.supabase.co`. Hosted history, role membership, required source columns, default ACLs, Storage buckets/policies and current source triggers were inspected read-only. The previous MCP/history-access blocker is resolved. No application credential workaround was used.

## Address archival: applied

Explicitly approved SQL applied successfully through `apply_migration`, name `shared_account_address_archive`, hosted version **20261219195149**. Canonical local SQL: `supabase/migrations/20261219195149_shared_account_address_archive.sql`. The older PENDING proposal is historical; **do not replay it**.

Postflight confirms nullable timestamptz `archived_at`, no default; validated `ck_archived_address_not_default`; zero archived addresses immediately after application. Existing runtime UPDATE remains available, anon/authenticated SELECT remains denied. The migration adds no role or Storage grants and does not alter historical order address snapshots. Existing API readers detect the column, exclude archived rows and archive with owner/version checks and account-row locking, clearing is_default atomically. Real-account archival, stale-version and competing default/archive HTTP tests remain UNVERIFIED; no genuine address was archived just to demonstrate the feature.

## Lifecycle: preflight blocked; not applied

The exact approved proposal still has SHA256 `3B8E929820188F6C28B4AA35F8DB9BB815469BA651578879D292575EB01A9058`. `app.acquisition_transition` remains absent. Its required source columns and advisory/hash functions exist. Runtime inherits conflumix_app; neither role has superuser/BYPASSRLS/create-role/create-db privileges. No browser grants were found on the inspected private transaction tables. Existing private product-media and HAVEN media/document buckets remain private; seller-shop-media was already public and was not changed.

Preflight integration review cannot pass as written:

1. Proposed quantity validation runs on acquisition_transition INSERT/UPDATE only. Existing HAVEN resource updates may change total/available quantity before claims or allocations exist. The hosted haven_resource_guard checks HAVEN commitments, not acquisition provenance; it cannot prevent a linked draft from exceeding the acquired quantity afterward.
2. Source return/refund writes do not participate in the proposed acquisition advisory lock. Checking source eligibility at initial/link time alone does not establish concurrent return/refund safety or revalidation at destination publication.
3. The proposed state/constraint design permits cancellation only from pending, with no destination ID. It cannot safely release a linked-but-withdrawn unused draft while retaining its destination reference. Cancellation integration therefore needs a reviewed revision rather than deletion/rewrite of historical provenance.

These are source/hosted-trigger inspection findings, not claimed successful exploit or concurrency tests. Per the lead's stop-on-failed-preflight instruction, the lifecycle proposal was NOT applied or silently amended. `SharedLifecycle:EnableTransitions` remains disabled. Applying it solely because approval exists would not satisfy the required integrity checks. A corrected lifecycle design/SQL and participating API guards need review before a new preflight/application attempt. No restricted-role broadening was performed.

## Independent BE-SHR-04 progress

Continued existing discovery integration: persisted locality choices, price/budget fields, deterministic pagination, stale request cancellation/focus refresh, proper loading/error/empty states and keyboard/scroll handling for the existing mobile filter panel. Shared cards use real detail destinations, independent Save/seller controls and real public media/fallbacks. Existing private community seller photo/public-name eligibility is reused. Public readers suppress unpublished/suspended-owner records. TROVE active variants are now exposed to its existing option selector; card stock/price distinguishes options from a single stock pool. Actual shop logos use the constrained server proxy. No HAVEN workspace/sidebar/CSS redesign or source-record fabrication.

Current API builds successfully, zero warnings/errors; TypeScript passed. Final ESLint outcome and service status are recorded below. A 20-case live guest marketplace baseline across1920/1440/1024/768/390 passed before the latest independent refinements. That baseline is not final visual acceptance. In-app browser remains unavailable due its connection metadata error; existing Chrome harness remains usable. Authenticated acceptance config remains unavailable. Full post-change responsive, backend, Python and production-build regression acceptance has NOT been completed. BE-SHR-04 and BE-SHR-05 must not be reported complete.

Existing shared account and marketplace changes remain uncommitted. Git operations were read-only. See `SHARED_PLATFORM_IMPLEMENTATION_CHECKPOINT_20261219.md` for the prior inventory; this report supersedes its statement that MCP is unavailable and the address migration remains pending.

Final verification: API build exit0, zero warnings/errors; TypeScript exit0; full ESLint exit0 with six existing warnings plus one new focus-ref cleanup warning, subsequently corrected and checked separately. Web3000, API5000 and analytics8000 returned HTTP200. No services were started/stopped during this continuation. Full post-change production/browser/Python/authenticated regression acceptance remains outstanding.
