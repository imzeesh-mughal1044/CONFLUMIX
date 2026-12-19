# Shared account changed files ? 2026-12-18

Working-tree changes only; no staging, commits or remote operations. Includes inherited-defect repairs described in [verification](../database/SHARED_ACCOUNT_VERIFICATION.md).

- `AGENTS.md`
- `apps/api/AddressEndpoints.cs`
- `apps/api/ForgeProfileEndpoints.cs`
- `apps/api/HavenAnalyticsSource.cs`
- `apps/api/HavenOrganizationEndpoints.cs`
- `apps/api/ProfileStore.cs`
- `apps/api/Program.cs`
- `apps/web/next-env.d.ts`
- `apps/web/src/app/account/activity/page.tsx`
- `apps/web/src/app/account/reviews/page.tsx`
- `apps/web/src/components/account/account-settings-page.tsx`
- `apps/web/src/components/account/activity-page.tsx`
- `apps/web/src/components/account/orders-transactions-page.tsx`
- `apps/web/src/components/account/profile-page.tsx`
- `apps/web/src/components/account/public-user-profile.tsx`
- `apps/web/src/components/account/trove-reviews-page.tsx`
- `apps/web/src/components/donations/donation-landing.tsx`
- `apps/web/src/components/donations/organization-analytics.tsx`
- `apps/web/src/components/products/trove-checkout-page.tsx`
- `apps/web/src/components/public/personal-dashboard-page.tsx`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/components/reuse/reuse-checkout-page.tsx`
- `apps/web/src/components/reuse/reuse-listing-form.tsx`
- `apps/web/src/components/seller/seller-setup-page.tsx`
- `apps/web/src/services/account-profile.ts`
- `apps/web/src/services/forge-profile-api.ts`
- `apps/web/src/services/haven-organization.ts`
- `apps/web/src/services/shared-navigation.ts`
- `apps/web/src/types/account.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/DEVELOPMENT.md`
- `docs/DSA_IMPLEMENTATION.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/ANALYTICS_DATA_DESIGN.md`
- `docs/database/MIGRATION_PLAN.md`
- `docs/frontend-flow.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `services/analytics/src/main.py`
- `workflow.md`
- `apps/api/AccountAddressManagement.cs`
- `apps/api/AccountHistoryEndpoints.cs`
- `apps/api/AccountProfileEndpoints.cs`
- `apps/api/AccountReadModels.cs`
- `apps/api/ProfilePhotoRules.cs`
- `apps/web/src/app/account/reviews/trove/page.tsx`
- `apps/web/src/components/account/account-analytics.tsx`
- `apps/web/src/components/account/account-financial-summary.tsx`
- `apps/web/src/components/account/account-history-page.tsx`
- `apps/web/src/components/account/saved-addresses.tsx`
- `apps/web/src/components/account/shared-avatar.tsx`
- `apps/web/src/components/account/shared-personal-dashboard.tsx`
- `apps/web/src/components/account/use-account-data.ts`
- `apps/web/src/components/account/use-account-identity-guard.ts`
- `apps/web/src/services/account-api.ts`
- `docs/database/SHARED_ACCOUNT_VERIFICATION.md`
- `docs/database/migrations/SHARED_ACCOUNT_ADDRESS_ARCHIVE_PENDING.sql`
- `docs/testing/SHARED_ACCOUNT_CHANGED_FILES.md`
- `services/analytics/src/account.py`
- `services/analytics/tests/test_account.py`
- `tests/backend/SharedAccount.Tests/Program.cs`
- `tests/backend/SharedAccount.Tests/SharedAccount.Tests.csproj`
- `tests/frontend/shared-account-render.cjs`
- `tests/frontend/shared-account-visual.cjs`
- `tests/integration/shared-account-readonly.py`

## Review semantics follow-up (2026-12-19)

Additional implementation: `apps/api/AccountReviewReadModels.cs`, `apps/web/src/components/account/account-review-card.tsx`. Integration changes: `AccountHistoryEndpoints.cs`, `account-api.ts`, `account-history-page.tsx`, `shared-account-layout.css`. New tests: `tests/backend/SharedAccount.Tests/ReviewProjectionChecks.cs`, its existing `Program.cs`, and `tests/frontend/shared-review-semantics.cjs`. Full explanation, synchronized documentation list, checks and limitations: [review semantics report](SHARED_REVIEW_SEMANTICS_20261219.md).


## Approved HAVEN / shared-account integration (2026-12-19)

Current integration reconciles16 conflicted source/documentation files and the local legacy route boundary, while keeping the approved sidebar intact. Exact file inventory, checks and limitations are in the integration report. [Current evidence and manual checklist](SHARED_HAVEN_INTEGRATION_20261219.md).
