# TROVE-specific HAVEN contribution refinement

Date: 2026-12-19 (Asia/Karachi). Scope: TROVE contributor procedures following BE-DON-07/08. BE-DON-09 receipt/handover completion is excluded.

## Root causes and corrected boundaries

Earlier contributor routes reused a generic marketplace screen. Its source lists could be scoped, but record detail/mutation requests did not consistently carry that scope. Generic matching cards did not supply the selected listing, opportunity ID and fingerprint to the physical offer form. The seller-sponsored-sales view represented purchases made by a sponsor rather than orders involving the seller's own products. Seller sponsorship consent had no persisted contract. The existing payment return reached the independent donor screen without resolving the saved contribution context.

The correction reuses the shared database, matching, claim, allocation and commercial/payment engines. `HavenScopedContributionFilter` enforces the closed workspace vocabulary and authenticated source ownership before detail/mutation handlers run. `/api/haven/trove/contributions` aliases the existing handlers and forces TROVE even when the query parameter is absent; a conflicting query is rejected. Physical input requires a TROVE donor offer and a current selected opportunity/fingerprint. Financial input requires TROVE provenance and direct money or `trove_seller`. Seller participation uses its own opportunity endpoint; outgoing third-party sponsored purchases stay in the public/independent sponsor flow. Actor and marketplace predicates remain server-side, supplementing participant RLS.

TROVE sponsored sales are read through a narrow fixed-search-path definer function that joins the actual product seller. It returns order/payment states without private sponsor identity or delivery addresses. Legacy unclassified direct money stays independent; no historical attribution is guessed. RELAY/FORGE recipient and contributor flows remain separate.

## Frontend and workflows

Existing TROVE sidebar entry: **HAVEN Contributions** at `/dashboard/new-products/haven`. Six tabs use `?tab=overview|matched|physical|sponsorships|financial|history`. No organization onboarding is required for a seller.

- **Matched Needs:** authenticated seller-owned TROVE opportunities; public organization/authenticity, need description/purpose/quantity/unallocated requirement/specifications/date/locality; product proxy image, categories, attributes, promotion/reference price, variants, actual stock/reservations and status; genuine deterministic matching evidence. Stale/missing evidence disables actions and offers matching refresh. Matching is relevance, not certification or probability.
- **Physical donation:** Donate Products opens `?tab=matched&donate={opportunityId}`. Need and listing remain tied to that opportunity. The source endpoint filters that listing before its bounded scan. Current stock and unallocated need determine the full/partial maximum; preview and confirmation revalidate both plus actor/fingerprint. The explicit consent digest includes opportunity identity. Submission creates a pending offer and recipient notification, with no merchandise order/payment or stock reservation. Review in `/dashboard/donations/claims` preserves versioned full/partial approval, rejection and reasons. Existing atomic allocation locks and inventory updates reserve only approved quantities; cancellation releases once. Seller history includes ID, product, organization, need, offered/approved/currently allocated quantities and dates. Received remains unavailable without evidence. Search/status/sort and ten-record pagination operate on the bounded authorized result; datasets above the server cap fail explicitly.
- **Sponsored Purchases:** seller explicitly enables a quantity cap for a matching opportunity, after seeing price and delivery policy. This does not reserve stock. Consent is fingerprint-bound; changed evidence or a decline disables public eligibility. Compatible variants are revalidated. Public need detail lists enabled products and links to `/donations/contribute?needId={id}&mechanism=sponsored_purchase&sourceId={listing}`. The sponsor requests recipient consent; recipient chooses a saved address; the existing commercial quote supplies actual current price, promotion and delivery total. Explicit commercial checkout retains sponsor as payer and organization as beneficiary, using existing inventory/order/Safepay/idempotency/reservation contracts. The seller sees its actual sponsored sales and links to `/dashboard/new-products/orders/{orderId}`. Historical sponsorships with no new participation reference retain their old contract; new TROVE requests require explicit participation.
- **Financial Contributions:** direct money requires an eligible matching owned TROVE opportunity. Percentage contributions use only the actor's eligible completed TROVE merchandise reference; 0%, or 1–3% with decimal rates, recommended 2% never preselected. Delivery/refund-affected references remain excluded by the existing basis function. This is an independent payment, not evidence of settled seller income or an automatic deduction. Authoritative decimal minor-unit snapshots and existing shared Safepay verification remain in force.
- **Payment return:** the unchanged shared provider returns to `/account/donations/contributions?verifyPayment={id}`. A HAVEN-only return component reads the authorized record and routes to its server-selected workspace/history. Both server and client use closed destination sets; no arbitrary return URL is accepted. Returning does not automatically confirm or initiate a payment. The seller uses the existing Verify payment status action.
- **Notifications:** existing unified notification storage, recipient isolation, seen/read state and deduplication remain. Historical opportunity/claim/financial links resolve from authoritative source facts to TROVE tabs; physical review links carry the claim ID and open its filtered history, and financial links retain the contribution anchor; recipients retain Studio. A TROVE seller sponsoring another seller's product is an independent sponsor rather than an outgoing TROVE seller-funded donation. Commercial seller notices still open existing orders. Existing professional RELAY sponsor notification context is preserved for its later refinement.

## API inventory

New TROVE projection/participation routes:

| Method | Route | Contract |
|---|---|---|
| GET | `/api/haven/trove/opportunities` | Owned TROVE rich cards; optional opportunity ID, bounded results, global/per-row freshness |
| POST | `/api/haven/trove/opportunities/{id}/sponsorship` | Explicit seller consent, quantity cap, current fingerprint, eligible stock/need/shipping; no stock/payment change |
| GET | `/api/haven/trove/sponsored-sales` | Own-product seller projection only; private/no-store |
| GET | `/api/haven/needs/{needId}/sponsored-products` | Public minimal enabled product availability; current stock/requirement cap; final commercial quote required |

Existing contribution handlers are also available under `/api/haven/trove/contributions`: `sources`, `physical/preview`, `physical`, `claims`, `claims/{id}`, `claims/{id}/{operation}`, `claims/analytics`, `financial/options`, `financial/preview`, `financial`, `financial/{id}`, `financial/{id}/{operation}`. They are aliases, not new transaction engines. TROVE alias sponsored purchase requests are rejected in favor of explicit seller participation and the public sponsor workflow. Matching decisions use the existing `/api/haven/matching/{id}/decision?workspace=trove`, with mode/owner/fingerprint/freshness checks. Decline clears sponsorship participation; reconsideration does not silently re-enable it.

## Applied database change and security

The lead explicitly approved the exact reviewed migration after automatic approval initially rejected it for missing exact approval. Supabase MCP applied **20261219091415_haven_trove_sponsorship_participation** once to project `ddjwwkhvtcmuwkjjukbk`. Retained SQL: `supabase/migrations/20261219091415_haven_trove_sponsorship_participation.sql`; review copy: `docs/database/migrations/TROVE_HAVEN_PARTICIPATION.sql`.

It adds four opportunity consent fields, consistency constraints and a partial TROVE/need index; a sponsorship opportunity reference; seller-consent and new-sponsored-checkout guards; minimal public and actor-bound seller projections. Fixed search paths and explicit revocations exclude PUBLIC/browser/analytics roles. Existing participant RLS, runtime role membership/default ACL and Storage policies remain. No genuine inventory quantity or payment record is changed by the migration, and no old migration is reapplied. Private product media still uses the existing server-only media proxy.

The actual hosted migrations, constraints, triggers, grants, default privileges and Storage policies were inspected. The new DDL passed a rollback test before approved application. Runtime tests use the restricted application role, without superuser/RLS bypass, and rollback all fixture copies.

## Academic and analytics evidence

Traceability: approved HAVEN DON-08/DON-09 contribution/claim surfaces and DON-12 management; TROVE seller contribution context; BE-DON-06 matching and BE-DON-07/08 contribution contracts. SRS, Blueprints, Data Science Enhancement extracts, security/DSA trackers and payment handover were reviewed. This does not implement later BE-DON-09 handover completion.

PostgreSQL performs actor/mode retrieval, indexed opportunity lookup and transactional allocation. Selected-listing source filtering occurs before bounded candidate evaluation. C# retains deterministic mandatory-evidence matching, decimal percentage calculations and finite lifecycle/version checks. Python deduplicates authorized observations and computes distributions, valid decision durations, category/unit quantity groups, monthly offered quantities and current allocation-versus-recorded-receipt comparisons. The TROVE cohort adds actual own-product sponsored sales, excluding purchases sponsored from other sellers. React reuses existing chart components; no duplicate analytics panels appear in history. Missing receipt evidence stays null, outages are not zeros, Sandbox confirmation is not disbursement or impact.

For n authorized rows: client search is O(n), sort O(n log n), pagination O(page size); Python natural-ID deduplication/grouping is expected O(n), plus group/date sorting. SQL indexed lookup and row locking are database-plan dependent. Private contribution and analytical caps fail explicitly; public candidate pickers expose truncation, and selected listing filters run before their bounds. No predictive model, synthetic social impact or new financial engine is introduced.

## Verification (executed unless marked pending)

- API isolated Release build: zero errors/warnings.
- Frontend typecheck and production build: passed; 117 static pages. Lint: zero errors, four existing warnings outside this refinement (review/media effect cleanup and unused seller variables).
- Python full suite: **169 passed**, including new distinct category/unit physical trend and missing-receipt tests. Existing Starlette/httpx and cache warnings remain.
- Dedicated authenticated two-account TROVE API suite: **79 assertions passed**. Includes real rich opportunities, forced alias scope, rates, owned financial history/analytics, full/partial previews, invalid quantities, stale fingerprint, source/context tampering, real RELAY opportunity denial through TROVE decision/enablement, anonymous/nonexistent record rejection. Random nonexistent-ID checks are not presented as positive durable cross-account history fixtures.
- Restricted-runtime TROVE rollback: passed seller consent/outsider denial/public availability/cap/reference guards/narrow seller history/evidence invalidation; pending physical offer, unauthorized self-review, partial allocation, duplicate prevention and exact release; cloned sponsored commercial order, distinct sponsor/beneficiary, actual need hold and simulated payment funding; exact independent money snapshot, payment state sync/tamper/downgrade protection. All SQL fixture rows rolled back, no real inventory change.
- Contribution policy: **62 assertions passed**, including zero/decimal TROVE rates and exact amounts. Read-only route/predicate/SQL-cohort/return mapping suite: **31 passed**.
- Shared provider transport contract: **21 passed** with an in-process fake HTTP handler only, across TROVE/RELAY/FORGE/HAVEN metadata, amount, return/cancel and reporter response contracts. No genuine provider request, payment or refund.
- Shared notification/navigation, FORGE roles/notification store and HAVEN navigation controlled regressions: passed.
- Broader two-account contributor API matrix: **154 assertions passed** across contributor scopes, recipient reads, existing needs and notifications.
- Real completed TROVE transaction-reference previews: **26 assertions passed**, covering zero, 1/2/2.25/3 percent, exact minor-unit arithmetic, independent basis, invalid rates and zero-confirm rejection without persistence.
- Final authenticated TROVE browser acceptance: **passed**, including six tabs; fresh real matching; 1920/1440/1024/768/390 widths without horizontal overflow; selected-product full/partial previews; explicit seller/physical consent controls; real completed-sales zero/2.25 percent previews; claim-ID search targeting; sponsored-sales history; public sponsored-products section; and trusted payment-return routing (controlled authorized record). Operational contribution, inventory and payment writes were blocked. The existing derived matching refresh was explicitly exercised; four automatic seller-engagement refresh requests were intercepted.
- Final paced cross-marketplace authenticated browser regression: **passed** TROVE, professional RELAY, community RELAY, FORGE publisher and FORGE solver; correct marketplace shells, no Organization Studio shell, community physical-only options, separate FORGE financial policies, and 1440/768/390 widths without horizontal overflow. No browser runtime errors; one automatic operational request was intercepted. This covers the contributor integration surfaces, not every marketplace lifecycle.

Initial attempts exposed a source encoding issue (corrected), a developer Debug apphost lock (isolated Release output used), and unavailable local services after resume (owners/ports rechecked, services restarted only on free ports). Only final passing executions count. No Git command was executed; source whitespace/conflict scans are separate from Git verification.

## Manual acceptance with the existing dataset

Use the approved local account configuration privately; never paste passwords/tokens. Recipient is **skill.learn1603@gmail.com**, organization **Khidmat-e-Khalq**, profile completed but authenticity unverified. Current TROVE products below belong to seller user `d530592b-28f3-4ac7-8ccf-696046df0bff`, store **Rehan Arena of Smartphones**. Matching and stock must be refreshed before acting.

| Need | Existing TROVE listing | Inspected stock / initial compatible offer maximum |
|---|---|---|
| Samsung learning tablet `9960d274-c954-4a43-bb66-84a13ae7378b` (3 items) | Galaxy Tab A9 `00bf7559-112c-5cb7-999d-7feabf629904` | 15 / 3 |
| Same tablet need | Galaxy Tab S9 FE `22a42bfb-2bb6-5c68-b825-d13154f2da74` | 3 / 3 |
| Combined reading `d7a62cb0-b53b-4d86-9a21-8978d7135cf6` (4 items) | Same A9 / S9 FE; also iPad `290dbcf2-0495-5ccb-9c18-6a7168bccafb` | A9 15 / 4; S9 FE 3 / 3; iPad revalidate current stock |
| Minimum-spec smartphone `8c7a4bfb-d3a1-4078-b636-26fcb7714e3d` (5 items) | Infinix Hot 40i `db88c278-8352-5afb-a955-dcf797ef43c3` | 18 / 5 |
| Same smartphone need | Infinix Note 40 Pro `997dd0a1-4b1c-5ebd-b373-4f816ed6d9f1` | 3 / 3 |

1. Sign in as the actual TROVE source seller. Open `/dashboard/new-products/haven?tab=matched`. Confirm TROVE-only cards; combined reading may accept RELAY publicly, but no RELAY product belongs in this workspace. Check a historical matching notification opens this TROVE workspace, not Studio.
2. Open Donate Products for the A9 tablet need. Confirm locked need/listing, stock 15, unallocated 3 before any later actions, partial 1 and full eligible 3. Preview shows current facts and possible reserve implications. Back/Edit makes no offer. Explicit Confirm persists a real pending offer; this step is manual acceptance and changes business history. Do not repeatedly confirm for testing without coordinating cleanup with the lead.
3. As the recipient, review the exact offer in `/dashboard/donations/claims`, approve a permitted smaller amount, reject a separate deliberate offer, or cancel the approved allocation while eligible. As seller inspect Physical Donations status, quantities and history. No received quantity should appear. Tests already cover allocation/release on clones; do not use real stock merely to repeat automated tests.
4. To accept sponsorship deliberately, enable a cap on a matching product and confirm the non-reservation explanation. Sign in as a different ordinary sponsor, open the need's Seller-enabled sponsored products section, request that product, then have the organization approve saved delivery. Sponsor reviews actual price/promotion/delivery/total before any hosted checkout. The seller later sees the real order in Sponsored Purchases and existing TROVE orders. Automated verification does not perform a genuine Sandbox payment; only initiate one under separate lead approval.
5. Financial Contributions: select direct money for one of these matching needs, inspect PKR preview and consent, then confirm a real intent only when desired. Verify payment return routes to TROVE history. Do not infer paid status from redirect. For percentages select the actor's genuine completed eligible TROVE reference if one exists; test 0%, 1%, 2.25%, 3% and rejected out-of-range values. If no eligible reference exists, the unavailable explanation is correct; never fabricate a completed transaction or settlement.
6. Decline an eligible opportunity and inspect its persisted declined state; identical notifications stay deduplicated. Reconsider the same record without creating a duplicate or silently restoring sponsorship consent.
7. Confirm all six original need IDs remain in the external reference `F:/CONFLUMIX-DEMO/haven/HAVEN_TESTING_REFERENCE.md`. No new persistent needs/products were created by this refinement.

## Shared coordination and reusable RELAY contracts

This repository handover is the coordination record for Faria/Zeeshan. Shared impact is limited to HAVEN endpoint scope filtering, source-owned projection, notification destination resolution and record-based HAVEN callback routing. `Program.cs` adds one HAVEN endpoint registration. Safepay transport, signed receiver, provider event worker, TROVE checkout/inventory algorithms, shared authentication/profile and other marketplace UI are unchanged. The HAVEN payment handler now accepts only the established `workspace` query key needed by scoped clients; provider request/verification semantics remain unchanged.

Future RELAY refinement can reuse the closed workspace filter, selected-source opportunity/fingerprint input, preview/consent workflow, genuine seller-sale projection pattern, return mapping, versioned allocation and reporting-unit analytics. It must retain personal/professional seller distinction and use an explicitly approved RELAY consent policy; TROVE consent must not be inferred for RELAY. No RELAY redesign or BE-DON-09 was done here.

## Changed source groups

- API: `HavenTroveEndpoints.cs`, `HavenScopedContributionFilter.cs`, `HavenWorkspaceScope.cs`, `HavenMatchingEndpoints.cs`, `HavenPhysicalContributionEndpoints.cs`, `HavenContributionSource.cs`, `HavenFinancialEndpoints.cs`, `HavenContributionHistory.cs`, `HavenSponsorshipEndpoints.cs`, `HavenPaymentLifecycle.cs`, `HavenNotificationDestinations.cs`, `Program.cs`.
- Web routes: `dashboard/new-products/haven/page.tsx`, `account/donations/contributions/page.tsx`, `donations/contribute/page.tsx`.
- Web services: `haven-trove.ts`, `haven-workspace.ts`, `haven-contributions.ts`.
- Web components/styles: `trove-haven-workspace.tsx`, `trove-haven.css`, `haven-contribute.tsx`, `haven-claims.tsx`, `haven-contribution-activity.tsx`, `haven-contribution-history.tsx`, `haven-claim-analytics.tsx`, `haven-financial-return.tsx`, `haven-sponsored-products.tsx`, `haven-needs.tsx`.
- Analytics: `services/analytics/src/haven_claims.py`, its tests.
- Verification: dedicated TROVE API/browser scripts, shared payment contract executable, extended contribution policy/workspace/runtime checks and rollback SQL, updated contributor workspace browser expectations.
- Database/docs: approved migration and review copy, this report and linked project flow/security/DSA/Data Science/payment handover notes.

## Limits and delivery state

No genuine Sandbox payment/refund or new provider-origin webhook was initiated. Positive browser payment return uses a controlled authorized-record response; actual server return mapping is tested separately. Sponsored commercial/payment synchronization is a rollback fixture, not evidence of a real purchase or delivery. BE-DON-09 remains later. Historical records without trustworthy marketplace provenance stay unclassified.

Final acceptance reruns encountered intermittent Auth transport availability, an expired matching snapshot (the UI correctly withheld action), and a test assertion racing React checkbox state. Network-enabled execution, the existing explicit matching refresh and a state-aware test wait resolved these; the final TROVE browser execution passed. No application security/freshness rule was weakened. Process inspection needs elevated read permission in this environment: an initial restricted port query was denied and incorrectly appeared empty; attempted duplicate launches exited with address-in-use and were not retained. Elevated ownership inspection confirmed the existing task services were healthy and reused.

Final local service check (2026-12-19): web `3000` PID `3764`, API `5000` PID `6972`, analytics `8000` PID `10452`; web login, API health, API `/health/db` and analytics health all returned HTTP 200. These identified CONFLUMIX services remain available for lead acceptance. No listeners remained on task-only ports `3001`/`5001`. No unrelated process was stopped. The final 43-file source scan passed UTF-8/conflict-marker checks and verified byte-identical approved migration copies; it is not a Git diff check. All changes remain uncommitted for lead review.

No remaining implementation blocker was identified within this refinement. Live payment/provider-origin webhook execution and BE-DON-09 physical receipt are explicit out-of-scope limitations, not completed acceptance claims.


## 2026-12-20 - TROVE matched HAVEN needs UI

Presentation follow-up: scoped Matched Needs cards, filters and independent activity-feed failure handling. Existing schema, participation, allocation, payment and private-media contracts remain unchanged; no database operations. [Verification and limits](../testing/TROVE_HAVEN_MATCHED_UI_20261220.md).
