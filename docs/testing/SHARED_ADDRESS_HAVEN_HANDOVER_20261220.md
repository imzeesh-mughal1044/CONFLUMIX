# Shared address / HAVEN delivery handover for Faria — 2026-12-20

Lead-authorized targeted shared scope: expose the existing SavedAddresses component from Settings, retain its Profile entry, open the add form without a blocking profile-default fetch, preserve authenticated shared CRUD/default/version/archive contracts, and add a validated HAVEN sponsorship return link. Settings must render the address form outside its existing preferences form. HAVEN will explain missing addresses and reopen the original requested sponsorship after return, without selecting an address or checking recipient consent automatically.

No duplicate address system, new organization-address entity, payment change, migration or permission change is planned. The existing contract uses a recipient-owned account address as the explicitly authorized organization delivery destination and snapshots it at consent. Genuine request A7609F56 and its state must remain unchanged. Shared owner: Faria; this repository handover is the approved coordination channel. Final evidence and changed files will be appended after verification.


### 2026-12-21 - Shared address / HAVEN delivery consent correction

Completed 2026-12-21: Settings reuses SavedAddresses outside the preferences form; Profile remains supported. Validated local return links reopen the same requested sponsorship without automatic address selection/consent. HAVEN approval now excludes archived addresses using the existing archive-readiness contract. API build, typecheck, lint, 18 authenticated API checks and 51 browser assertions passed across bounded runs. Temporary address rows were removed; A7609F56 remains Requested/version 1 without a snapshot. Original-owner final consent remains manual. Full changed files, coverage limits and screenshots: [final report](SHARED_ADDRESS_HAVEN_FIX_20261221.md). No migration/payment/Git operations.
