# Sponsorship participation correction — 2026-12-20

## Confirmed cause and correction

The seller could read an eligible opportunity, but confirmation returned HTTP 404. Both `SetTroveParticipation` and `SetRelayParticipation` selected the opportunity `FOR UPDATE` before setting the existing transaction-local `app.haven_matching` context. PostgreSQL applies the UPDATE policy to a locking SELECT; `haven_opportunity_update` requires this context. The row was therefore invisible to the lock despite ordinary seller SELECT access. The context was previously set only after the lock and eligibility checks.

Both handlers now establish that same transaction-local context before locking. The authenticated actor, explicit owner, mode, fingerprint, professional RELAY owner-null/version predicates, quantity, current supply, delivery, consent and database trigger checks remain. No grants, policies, migrations, payment engines or database architecture changed.

The frontend caught errors into a page notice outside the modal. Native dialog modality hid that feedback, making the button appear unresponsive. TROVE and professional RELAY now use `HavenParticipationDialog`: an accessible heading, structured listing/recipient and price/delivery summary, integer quantity control, fresh unchecked consent, teal primary action, Back, saving indicator, inline live error, and a synchronous submission lock. Errors propagate to the dialog instead of disappearing behind it. Successful saves retain each workspace's existing success notice and reload its persisted opportunities.

## Scope and fixtures

The genuine Samsung Tab A9 / HAVEN-DEMO-03 opportunity was inspected in the actual authenticated browser. Its cap-two/explicit-consent request was intercepted before server delivery. No genuine participation was confirmed.

Two temporary listing/opportunity copies reused existing needs and store policies. Only their participation endpoints were permitted to receive successful test mutations:

| Mode | Temporary listing | Temporary opportunity |
| --- | --- | --- |
| TROVE | `d885eb74-d30e-4705-83c4-e4065231073e` | `62f6b208-0c80-439b-9aae-19f2ea58a200` |
| Professional RELAY | `033f0270-39bc-4907-8357-1147eef75139` | `b9826169-a0f8-4d10-b6ca-8c794e57742d` |

Before the fix, the actual authenticated TROVE fixture POST reproduced 404 after a successful opportunity GET. After the fix, authenticated TROVE cap-two and professional RELAY cap-one POSTs returned 200, fresh opportunity reads retained enabled consent/caps, and public sponsor projections included the temporary listings. Stock and unallocated need quantities did not change. Missing consent returned 400; the other seller returned 404. Initial fixture fingerprint refresh did not cure the pre-fix 404, confirming this was not merely stale client evidence.

No sponsorship request, donation, sale, payment or inventory reservation was submitted. A genuine pre-existing claim existed before these tests and must be preserved.

## Verification

API build: passed, zero warnings/errors. Frontend typecheck: passed. Lint: passed with zero errors and four existing warnings in reviews-page, resource-preview, seller-dashboard-page and listing-management.

Authenticated API regression: **14/14 checks passed**. Actual authenticated browser regression: **37 checks passed** (18 TROVE, 19 professional RELAY). Both dialogs were checked at 1920, 1440, 1024, 768 and 390 pixels without page/dialog horizontal overflow. Fresh unchecked consent, loading/back locking, visible controlled error feedback, synchronous duplicate prevention, actual fixture enable/disable success notices and persistence through browser refresh passed. No browser runtime errors were recorded. Error-response injection was local browser interception, not a claim that a real consent failure persisted.

The professional browser run initially could not locate its expected action; later inspection and a fixture-specific rerun completed successfully. One API profile request logged a transient database TLS-handshake timeout during browser testing. No database architecture change was made. This remains a connectivity risk outside the confirmed row-lock bug; eventual successful requests do not establish uninterrupted database reliability.

Exact-ID guarded cleanup acquired the matching worker's advisory lock, checked that neither fixture had any sponsorship/claim activity, and deleted only fixture matching notifications, opportunities and the two listing copies. Hosted verification: temporary products **0**, RELAY listings **0**, opportunities **0**, product attributes **0**, matching notifications **0**. Genuine tablet consent remains **false**, tablet stock **15**, professional RELAY stock **1**. Existing business counts remain payments **6**, claims **1**, allocations **0**, sponsorships **0**. All six demonstration needs remain published, received **0**, and required quantities remain **3, 2, 4, 8, 5, 1** for DEMO-01 through DEMO-06.

Final health: web login **200**, API health **200**, analytics health **200**, and three consecutive API database-health reads **200/200/200**. Services remain running: web port 3000 PID 16568, API port 5000 PID 21676, analytics port 8000 PID 8488. The previous shared development launcher stopped web when its API child was replaced; web was restored, and the API uses the previously approved bounded session-pool launcher. No payment, migration or Git operation was performed.

Evidence: [API results](evidence/haven-sponsorship-20261220/api-results.json), [TROVE browser checks](evidence/haven-sponsorship-20261220/trove-results.json), [RELAY browser checks](evidence/haven-sponsorship-20261220/relay-results.json), [cleanup](evidence/haven-sponsorship-20261220/cleanup.json), [service checks](evidence/haven-sponsorship-20261220/final-health.json).

### Actual rendered screenshots

| State | Desktop | Mobile |
| --- | --- | --- |
| Original TROVE dialog | [Before](evidence/haven-sponsorship-20261220/before.png) | — |
| Updated TROVE dialog | [1440px](evidence/haven-sponsorship-20261220/trove-after-1440.png) | [390px](evidence/haven-sponsorship-20261220/trove-after-390.png) |
| Updated professional RELAY dialog, temporary copy | [1440px](evidence/haven-sponsorship-20261220/relay-after-1440.png) | [390px](evidence/haven-sponsorship-20261220/relay-after-390.png) |

Both desktop and mobile rendered dialogs were visually inspected. [TROVE error state](evidence/haven-sponsorship-20261220/trove-after-error.png) and [RELAY error state](evidence/haven-sponsorship-20261220/relay-after-error.png) show locally controlled request failures, with genuine consent preserved.

### Changed source files

- `apps/api/HavenTroveEndpoints.cs` — establish transaction-local update context before the seller's row lock.
- `apps/api/HavenRelayEndpoints.cs` — equivalent professional RELAY fix, retaining professional mode, owner and version checks.
- `apps/web/src/components/donations/haven-participation-dialog.tsx` — shared accessible consent form and submission feedback/lock.
- `apps/web/src/components/donations/haven-participation-dialog.css` — scoped responsive dialog presentation.
- `apps/web/src/components/donations/trove-haven-workspace.tsx` — integrate the dialog; let request errors reach it.
- `apps/web/src/components/donations/relay-haven-workspace.tsx` — equivalent integration; community sponsorship remains excluded.

Documentation synchronized: this report, `docs/backend-flow.md`, `docs/frontend-flow.md`, `docs/structure.md`, `docs/CONFLUMIX_SECURITY.md`, `docs/data-science/IMPLEMENTATION_CHECKLIST.md`, `docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md` and `workflow.md`. Sanitized JSON/screenshots are under `docs/testing/evidence/haven-sponsorship-20261220/`.

No remaining blocker for this targeted participation correction. Genuine opportunity confirmation is deliberately left to the lead. This is not comprehensive HAVEN acceptance, payment testing or a claim that intermittent hosted connection risk has been eliminated.

## Manual retest

1. Sign in as `rehan1159ravian@gmail.com`.
2. Open **Shop Manager → TROVE → Manage Contributions → Matched Needs**.
3. Find **Samsung Galaxy Tab A9 4GB/64GB** against **Samsung Galaxy Tab or Apple iPad reading stations [HAVEN-DEMO-03]**, Khidmat-e-Khalq.
4. Click **Enable Sponsored Purchases**, set **Eligible quantity cap** to **2**, and select the explicit seller confirmation checkbox.
5. Click **Confirm participation**. Expect **Saving participation…**, then a success notice and **Manage Sponsored Purchases** on the opportunity.
6. Refresh the page and verify participation remains enabled. Eligible independent sponsors can now see this seller-enabled opportunity. Do not proceed to sponsorship purchase or checkout as part of this retest.

Professional RELAY follows **Shop Manager → RELAY → Manage Contributions → Matched Needs**, with the same dialog and quantity limited to current eligible stock. Community RELAY remains outside commercial sponsorship.
