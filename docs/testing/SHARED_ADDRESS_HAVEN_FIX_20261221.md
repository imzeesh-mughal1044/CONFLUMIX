# Shared saved addresses and HAVEN delivery consent — 2026-12-21

## Confirmed causes

Settings did not render the existing `SavedAddresses` manager or offer an address navigation entry. That manager was mounted only on Profile, while HAVEN's Manage saved addresses link opened Settings. This was a genuine navigation/integration dead end, not a missing address API.

The recipient of sponsorship `a7609f56-7ddf-459f-80fc-6fc2c27175a7` genuinely has **zero saved addresses**. Hosted inspection confirmed Khidmat-e-Khalq, quantity 1, Requested/version 1, no delivery snapshot. The consent dialog offered an empty select without a useful add/return flow. Its read preparation also reused the activity mutation/reload wrapper, which could reset dialog preparation; preparation now has its own loading/error handling and request-preserving route.

The existing Add Address control awaited a separate profile-default request before opening its form. It now opens immediately using the already-loaded authorized profile, and still permits users to edit every delivery field.

The address archive column is present in the hosted database. Shared address list/edit/remove already respected it, but HAVEN's address lookup did not filter archived rows. Approval preparation now reads only an active, recipient-owned saved address. No migration, grant, role, payment or address-table design changed.

## Result and navigation

1. **HAVEN → Organization Studio → Contributions → A7609F56 → Review delivery consent**.
2. Click **Add Delivery Address**. This opens the existing **Account Settings → Saved addresses** form, with a validated local return link carrying the original sponsorship UUID.
3. Enter the real authorized delivery/contact details and click **Save address**. Default address is optional. The one-time Add action is consumed so refreshing does not open another draft.
4. Click **Return to delivery consent**. The same requested sponsorship reopens with freshly loaded eligible addresses.
5. Explicitly select the address, check the recipient authorization checkbox, and click **Confirm** only when the lead is ready.

The ordinary route is `/account/settings#addresses`; the existing Profile saved-address entry remains. Preferences and address forms are separate forms. Return destinations reject external/malformed URLs and are limited to the supported organization sponsorship flow.

The approved contract remains a private **recipient-owned account address**, explicitly authorized for this organization/request. No separate organization-address registry or automatic authorization was invented. The default address is not automatically selected for HAVEN and consent is never prechecked. Existing commercial fulfillment receives its authorized snapshot; the sponsorship listing still omits private delivery snapshots.

## Edited source

- `apps/web/src/components/account/account-settings-page.tsx`: expose Saved Addresses, navigation and safe return context; isolate the preferences form.
- `apps/web/src/components/account/saved-addresses.tsx`: immediate add/edit forms, loaded-profile defaults, single submission lock, truthful loading/error/list states, one-time Add action and return link; retain versioned CRUD/default/archive APIs.
- `apps/web/src/components/account/saved-addresses.css`: scoped accessible responsive form/card presentation.
- `apps/web/src/components/account/profile-page.tsx`: retain existing manager, supply loaded profile defaults.
- `apps/web/src/services/account-address-navigation.ts`: canonical, allowlisted Settings/sponsorship return links.
- `apps/web/src/components/donations/haven-contribution-activity.tsx`: missing/loading/error address states, complete-address selection, explicit consent, stable read preparation and same-request resume.
- `apps/web/src/components/donations/haven-contributions.css`: scoped missing-address guidance.
- `apps/api/HavenSponsorshipEndpoints.cs`: exclude archived addresses while preserving owner, locking and snapshot checks.
- `tests/frontend/account-address-navigation.mjs`: valid return and malicious/malformed destination checks.

Shared-owner coordination is recorded in [Faria's handover](SHARED_ADDRESS_HAVEN_HANDOVER_20261220.md); no external message or unapproved shared infrastructure change was made.

## Targeted verification

- API build passed, zero warnings/errors. Frontend typecheck passed. Full lint passed with zero errors/four pre-existing warnings; final changed-file lint also passed cleanly.
- **18/18 authenticated API checks** passed: owned address reads; foreign read isolation and edit/removal denial; stale edit/removal protection; input validation; exactly one default; archival and list exclusion; archived edit rejection; archived HAVEN address lookup rejection; primary account addresses unchanged.
- **51 successful browser assertions** across bounded runs cover actual frontend create/edit/default, persistence on refresh and fresh sign-in, missing address, original-reference return, no automatic selection/consent, explicit consent preparation without submission, desktop/mobile layouts at 1440/1024/768/390, both checkout address-fill consumers, error/retry separation and ordinary Add Address behavior.
- Navigation helper checks passed. No browser runtime errors were recorded.
- Early development hot reload interrupted dialog checks; after stabilizing preparation, the flow passed. One test assertion raced asynchronous capture of the successful POST response, so verification resumed the already-created ID rather than creating a duplicate. The checkout harness initially used an empty quote, then used controlled populated/ineligible quotes to inspect the existing address selectors. These were harness corrections, not genuine checkout operations.

Actual address mutations used approved account `ravianzeeshan036@gmail.com`, which initially had no active addresses. The lead's organization session was not available to the harness: recipient UI responses were controlled in-browser, while shared address CRUD/persistence and ownership checks used actual authenticated APIs. Checkout quotes were browser-only controlled responses; the saved address consumed by each checkout was real temporary persisted data. No order/reservation/payment was created, and no genuine recipient consent was submitted.

Temporary IDs: `a2ee86fe-eb95-4850-baba-c851c36a13a1` and `cfcd2145-50bc-4074-abac-2a431a9e77fa`. After testing their archive behavior, guarded exact-ID cleanup removed both test rows. Test account active addresses returned to 0. Primary account remains at 2 active addresses/1 default, with the API payload fingerprint unchanged.

The original sponsorship's complete row fingerprint remained **285ab5d1bba9f19e635b5528203d8d2d** before/after cleanup: Requested/version 1, quantity 1, no delivery snapshot. Its recipient still has zero configured addresses. No permanent address was configured for the lead.

Final Settings/API/analytics health: **200/200/200**. Three consecutive database-health checks: **200/200/200**. Services on 3000, 5000 and 8000 remain available. API was refreshed through the approved bounded session-pool launcher; the old combined launcher stopped web when its API child exited, so web was restored. Its first startup stopped for the existing Next.js security advisory; unchanged retry succeeded. That existing dependency advisory remains a separate deployment concern; no dependency or Git changes were made.

No remaining correction blocker. Genuine original-owner address entry and consent are deliberately the lead's next manual actions. No migration, new sponsorship, payment, permanent address or Git operation was performed.

## Visual evidence

- Missing address: [desktop](evidence/shared-address-haven-20261221/missing-address-1440.png), [mobile](evidence/shared-address-haven-20261221/missing-address-390.png).
- Existing shared form with explicit temporary data: [desktop](evidence/shared-address-haven-20261221/address-form-1440.png), [mobile](evidence/shared-address-haven-20261221/address-form-390.png).
- Ready for explicit consent, never submitted: [desktop](evidence/shared-address-haven-20261221/ready-consent-1440.png), [mobile](evidence/shared-address-haven-20261221/ready-consent-390.png).
- [Controlled service failure](evidence/shared-address-haven-20261221/address-error.png).
- Sanitized checks: [API](evidence/shared-address-haven-20261221/api-results.json), [browser phase 1](evidence/shared-address-haven-20261221/phase1-results.json), [browser phase 2](evidence/shared-address-haven-20261221/phase2-results.json), [checkout compatibility](evidence/shared-address-haven-20261221/checkout-results.json), [state handling](evidence/shared-address-haven-20261221/state-results.json), [health](evidence/shared-address-haven-20261221/final-health.json).
