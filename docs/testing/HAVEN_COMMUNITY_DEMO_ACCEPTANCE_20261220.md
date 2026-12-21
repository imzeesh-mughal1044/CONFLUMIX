# Community RELAY laptop and HAVEN matching — 2026-12-20

## Persistent demonstration reference

- Account: `rehan1159ravian@gmail.com`; existing TROVE seller, direct personal RELAY ownership. No professional RELAY shop was registered.
- Listing: **Lenovo ThinkPad T480 Laptop - 16GB RAM, 512GB SSD [HAVEN-COMM-DEMO-04]**.
- Listing ID: `615baf07-f8f5-54bb-806f-a6b1042e77d6`.
- Public URL: <http://localhost:3000/reuse/615baf07-f8f5-54bb-806f-a6b1042e77d6>.
- Published API state: `active`, availability `available`, quantity **1**, asking price **PKR 59,000**. Condition `good`, with explicit illustrative cosmetic wear, unknown repair/battery history and no assertion of device ownership, inspection, functionality or software licensing. Two existing, visibly labelled ThinkPad T480 demonstration illustrations were uploaded through owner-authorized private Storage and registered through the community media API.
- Need: **Laptop shared introductory computing pool [HAVEN-DEMO-04]**, ID `614976da-ae93-4a35-8faf-bba8110136fd`, Khidmat-e-Khalq, owner `skill.learn1603@gmail.com`.
- Actual need quantity is **8 requested, 0 received, 0 reserved, 8 outstanding**; the request's two-unit example does not describe this persisted need. The need remains unchanged, version 1.
- Requirements: Laptops parent category; RELAY accepted; `fair`, `good`, `like_new`; no mandatory attribute predicates or maximum unit price; Gulberg, Lahore. Location contributes relevance, not an invented delivery promise.

## Matching evidence

Opportunity `58bd32d3-1657-4b38-b7e9-f6829bec940c` is fresh, eligible and undecided. Score **0.452738 = 45.2738%**, displayed **45.3%**. Title overlap 0.4285714286, description overlap 0.3466666667, quantity coverage 0.125, locality 1; no attribute predicate applies. Existing weights renormalize across available components. Partial coverage is eligible; it does not represent allocation or receipt. Existing C# rules also independently accept one unit against two outstanding units, without creating or changing a need.

One `haven_listing_match` notification, ID `6befa1f3-ca23-4bd4-baad-6d145df3336a`, targets `/account/reuse/listings/haven?tab=matched&opportunity=58bd32d3-1657-4b38-b7e9-f6829bec940c`. Its opportunity/fingerprint deduplication key is correct; count remains one after reevaluation. No notification was invented or manually inserted.

## Navigation

- Organization Studio sidebar: **Resource needs → Matched Listings** (`/dashboard/donations/matching`). Page heading **Resource matching**; **Reevaluate matching**, **Search current opportunities**, then the RELAY opportunity's **View community listing**. This is an opportunity/view action, not a claim or sponsorship.
- Personal account: **My Listings** (`/account/reuse/listings`) → **HAVEN Contributions** → **Matched HAVEN Needs** → **Donate Item**. Exact matched URL: `/account/reuse/listings/haven?tab=matched`. Opening the form does not submit; community quantity is capped at one and the mechanism is physical donation only.
- Professional RELAY sidebar: **HAVEN Contributions → Manage Contributions** (`/dashboard/reuse/haven?tab=matched`), tab **Matched Needs**. This separate workspace does not show the community record.

## Scoped implementation

`relay-haven-workspace.tsx` reuses the existing TROVE matched-page CSS for filters, relevance, organization evidence, need/product columns, disclosure and action footer. Community and professional actions remain separate. Matching and contribution activity load independently; unavailable activity is not shown as zero.

The existing HAVEN matching read projection now exposes `sellingMode` from existing ownership. `haven-matching.ts` types the additive field; `haven-matching.tsx` renders **View community listing** for community records, preserving professional sponsorship actions. This corrects an organization-card action mismatch without changing matching rules, shared RELAY/TROVE endpoints, payments, schema, permissions or migration history.

## Verification

- Owner-authorized creation/publication, private media, public detail/discovery and personal ownership reads passed. Exactly one marker listing was created through existing APIs; deterministic ID and marker lookup prevent duplicate creation on rerun.
- Existing 40 TROVE products, shop, account profile/permissions, original community listing and target need compare unchanged to pre-task authorized API snapshots. Community owned-listing count increased by exactly one; professional opportunity feed excludes the new listing.
- Read-only database evidence: quantity 1, seller profile null, two media rows, claims 0, allocations 0, reservations 0; need remains version 1, requested 8/received 0; one correctly routed notification.
- API isolated build: passed, zero warnings/errors.
- Frontend typecheck and production build: passed; 119 pages generated. Full lint passed with four pre-existing warnings outside changed files; changed-file lint passed.
- Existing C# matching suite: 41 checks passed. Additional pure existing-rule checks: one unit for two and eight outstanding units both passed. NuGet advisory lookup was unavailable; it did not fail compilation/tests.
- Baseline and updated real authenticated community/professional matched pages captured. Both retained their opportunity counts (2 community, 5 professional), with no horizontal overflow at 1920, 1440, 1024, 768, 390 and 360 pixels.
- Final authenticated browser checks passed: public detail/discovery, My Listings navigation, exact eligible community card/score/quantities, no community commercial actions, search/clear/evidence, physical-only form with fixed need and maximum one, professional workspace isolation and retained sponsorship/eligible-sales controls. No browser runtime errors or attempted contribution/claim/payment/consent submission. An initial rapid suite hit the existing 60/minute read limit; the final form and professional checks passed in a fresh bounded run without changing limits.
- Controlled organization-card verification passed: community action opens the real listing and has no sponsorship/financial link; professional sponsorship action remains. Organization-owner credentials are unavailable; these controlled organization responses use real authorized matching evidence and do not establish a live organization-owner acceptance session.
- Final read-only database recheck confirms active/available, quantity one, no professional seller-profile ownership, eligible/undecided score 0.452738 and exactly one notification.
- Final service health: HTTP 200 on web 3000 (PID 6796), API 5000 (PID 17676), analytics 8000 (PID 15296). Identified CONFLUMIX web/API were restarted to activate the additive projection; existing analytics was reused. All remain running for manual acceptance. Production build used an isolated snapshot; final three frontend source hashes match that snapshot.

No donation, claim, reservation, allocation, checkout, payment, migration or Git operation was performed. Demonstration illustrations and disclosures are not proof of physical inventory; retain the listing for subsequent manual testing.

Task-local raw evidence is under `.tmp/relay-community-demo/` (ignored operational files, no credentials in this report). External manual reference: `F:\CONFLUMIX-DEMO\haven\HAVEN_TESTING_REFERENCE.md`.
