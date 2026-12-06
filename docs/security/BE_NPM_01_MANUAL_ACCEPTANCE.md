# BE-NPM-01 manual acceptance checklist

Run only with controlled accounts and synthetic identity images. Never upload a real CNIC for development testing.

1. Sign in as a buyer. Confirm Start selling, choose TROVE, save an incomplete draft, refresh/sign in on another browser, and resume the same draft.
2. Complete individual onboarding using two distinct synthetic images. Confirm one seller profile, one TROVE participation, one store, one pending identity request, and Shop Manager navigation after refresh.
3. Repeat with a separate business account and its conditional fields. Repeat RELAY-only (land in /dashboard/reuse) and both-mode (TROVE first, RELAY interest retained).
4. Try invalid credentials, invalid image signature/type/size, duplicate submission, stale draft version, another account's document path, another account's store/section ID, and 31st section. Confirm safe errors and no privilege gain.
5. Create, rename, reorder and delete shop sections. Refresh and confirm persistence. Confirm storefront shows actual shop identity, sections and public branding, but no fabricated products.
6. Upload and replace a shop logo/banner. Confirm only public shop media is visible at public URLs. Confirm private identity images are inaccessible anonymously and across accounts.
7. After a trusted reviewer is provisioned, verify ordinary buyers and the submitting seller cannot list/review evidence or decide their own request. Approve one synthetic request and confirm verified status; request corrections for another, reopen/resubmit, and confirm review history. Reject another and confirm workspace restriction.
8. Confirm pending sellers can manage their shop but cannot publish products; the API reports canPublishProducts: false. Confirm logout restores guest navigation.
9. Check browser console/network for auth errors, unexpected redirects and private data in public responses. Test small-screen and keyboard navigation.

Reviewer provisioning: use the project's approved administrative process to assign an existing trusted account the existing moderator or platform_admin role. Store the project's legacy service_role JWT only as API-side Supabase:SecretKey in .NET User Secrets or a secure server secret store. Do not place it in frontend environment variables, docs, logs or Git.

Known decision still required: retention and cleanup policy for submitted/replaced private identity evidence. The current owner Storage policy intentionally does not grant DELETE on private documents.
