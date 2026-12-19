# RELAY–HAVEN contribution refinement

Date: 2026-12-19. Scope: professional and community RELAY contributor refinement of BE-DON-07/08, preserving the uncommitted TROVE refinement. **Both exact migrations were separately approved and applied; restricted-runtime allocation and sponsorship/commercial rollback acceptance passed.** BE-DON-09 receipt completion remains excluded.

## Inspection and initial gaps

Reviewed AGENTS/CONTEXT, structure and frontend/backend flows, security/DSA/Data Science trackers, the actual SRS/Blueprint/Data Science extracts under `.tmp/haven-sources`, BE-DON-06/07/08 and BE-RUS-06/07/10 verification, the payment handover, completed TROVE report/source/migration, and the existing external six-need testing reference. Current source supersedes historical scaffold notes. Applicable pages: DON-08/09 (claim/contribution and review), DON-07 (need details), DON-11 (deterministic opportunities), DON-12 B.2 (authorized descriptive contribution/allocation statistics); RELAY RUS-03/04/05/06/07 commerce and RUS community rules remain their existing contracts. B.6 claim analysis and DS-05 evidence definitions continue to apply; no predictive model or fabricated impact is introduced.

The older RELAY UI reused a generic contributor screen rather than TROVE's actionable listing-specific architecture. Scoping existed for many reads, but selected-opportunity validation, condition/ownership consent and professional-only mutations needed tightening. Sponsored-purchase history described a seller's own outgoing purchases rather than sponsored sales of that seller's stock. The persisted sponsorship consent constraint/trigger only allowed TROVE. A rollback test also established a genuine community allocation defect: the existing HAVEN trigger subtracted quantity to zero, conflicting with `ck_reuse_personal_item` (community quantity must equal one).

## Reused architecture and source changes

No separate matching, claim, allocation, notification or payment engine. `HavenRelayEndpoints.cs` adds rich authorized opportunity projections and narrow seller participation/history/public projections. Existing contribution handlers are mapped through `HavenScopedContributionFilter` at fixed professional/community aliases, using the same preview, digest, idempotent confirmation, participant history and versioned decisions as TROVE. Existing claims, activity, analytics, account-boundary and PublicShell/sidebar components are reused. `relay-haven-workspace.tsx` reuses the TROVE workspace CSS/tokens without replacing TROVE's implementation.

Routes:

- Professional: `/dashboard/reuse/haven` with Overview, Matched Needs, Physical Donations, Sponsored Purchases, Financial Contributions and Contribution History.
- Community: `/account/reuse/listings/haven` with Overview, Matched HAVEN Needs, Physical Donations and Contribution History. No professional onboarding or Organization Studio requirement. Independent money links to the HAVEN donor interface.
- Recipient: existing `/dashboard/donations/claims` and `/dashboard/donations/contributions`.
- Public: existing need detail gains a separate explicitly seller-enabled professional RELAY section; the TROVE section is preserved.

API contracts:

- GET `/api/haven/relay/opportunities`, `/api/haven/community/opportunities`, optional `opportunityId`.
- POST `/api/haven/relay/opportunities/{id}/sponsorship`: explicit consent, integer cap, matching fingerprint and current listing version. No inventory/order/payment effect.
- GET `/api/haven/relay/sponsored-sales` (own professional listings only; migration-gated).
- GET `/api/haven/needs/{needId}/sponsored-relay` (minimal opt-in public data; migration-gated).
- `/api/haven/relay/contributions/*` and `/api/haven/community/contributions/*`: the existing contribution routes with forced `reuse`/`community` scopes. A conflicting `workspace` query is rejected. Existing generic routes also use the strengthened filter.
- Existing `/api/haven/matching/refresh` and `/{id}/decision?workspace=reuse|community`; decisions now enforce selling-mode predicates rather than only the old TROVE special case.

Rich cards show genuine need/organization information, accepted conditions, mandatory specification evidence, current listing condition/disclosures, private-media proxy URLs, asking price, stock/HAVEN allocation, reservation availability, arrangements, and actual matching scores. Asking price is not labeled a completed agreed price. Another buyer's negotiated terms are never returned. Existing RELAY categories are reused; no category hierarchy is invented.

## Isolation and security

The backend derives ownership through `owner_user_id` for community, or the joined seller profile with `owner_user_id IS NULL` for professional. A dual-mode account is split by this persisted fact, never a client assertion. Claims/financial/sponsorship details and mutations supplement participant RLS with closed workspace SQL predicates. Fixed aliases cannot be changed through query parameters. Community financial and sponsorship mutations are rejected; professional financial input must declare `reuse` plus direct money or `reuse_seller`. Seller aliases cannot request an outgoing third-party sponsored purchase.

Physical RELAY previews require a current owned matching opportunity, fingerprint, declared-condition confirmation and an ownership/authorization attestation. Ownership attestation records the donor's statement, not independently verified possession. The consent digest includes condition, defect/description snapshot, selling mode, source version and attestations. Recipient history displays that snapshot. Approval reevaluates current mandatory specifications/conditions, current quantity and need, and rejects a changed source version instead of approving stale disclosures.

Matching now includes RELAY condition disclosures in change detection. Initial enrichment of unchanged legacy evidence retains the old fingerprint and declined state; repeated identical evaluations retain the same fingerprint. A genuine disclosure change invalidates old consent. Public participation functions also compare the stored disclosure with current listing disclosure, so the automatic refresh interval does not authorize stale defect information. TROVE fingerprint calculations are preserved.

Private media continues through `/api/reuse/listings/{id}/images/{mediaId}`. No bucket/policy/secret changes. No privileged browser database access or broadened runtime table grants. The applied fixed-search-path definer projections expose only public opt-in facts or the actual seller's redacted sponsored-sale state, not sponsor addresses or private negotiations.

## Physical offers and allocation

Matching card → selected need/listing → full eligible or partial integer quantity → ownership and actual condition/defect confirmation → optional message → server preview → separate explicit final consent → pending offer. Submission creates no merchandise order/payment and reserves no stock. Recipient full/partial review, rejection, withdrawal and eligible cancellation reuse existing history and notification contracts. Allocated is not received.

Commercial availability is conservative: an existing active reservation excludes that listing; no accepted agreement is cancelled or stolen. Pending checkout reservations and existing HAVEN stock deductions remain authoritative. Allocation locks the listing and need and checks current availability/ownership; the unique active allocation and exact release guards remain.

Community listings are genuinely single items under the current RELAY constraint. Partial fractions or artificial multi-quantity community items are disallowed. **The applied migration corrects HAVEN's community branch to keep quantity one, mark the listing `reserved`, and restore `active` once on eligible cancellation.** It preserves identity/history and the community direct-contact model. No community commerce, order, payment, shipping charge or verified sale is introduced. Both professional and community allocation, duplicate rejection and exact cancellation release passed after application, with all fixture rows rolled back.

## Sponsored purchases and commercial boundary

Professional seller explicitly enables a current compatible opportunity with cap and consent; the public need can then expose that listing. Ordinary independent sponsor requests recipient delivery consent through the existing donor workflow. After recipient approval the sponsor reviews the authoritative existing RELAY quote and explicitly invokes the existing Safepay Sandbox commercial checkout. Seller, sponsor and recipient remain distinct. The seller sees own-listing sponsorship/order/payment/inspection state and the existing order fulfillment route. Neither consent nor payment proves receipt.

Existing sponsored RELAY checkout supports direct listing purchases at the authoritative current asking price. It explicitly rejects a reservation ID in sponsorship context; it therefore does **not** support converting a previously negotiated reservation into a sponsorship. Normal negotiated checkout and its immutable sponsor/buyer-specific agreed prices remain unchanged. No new negotiation engine or silent conversion was added. Supporting that additional conversion would require a separately approved shared checkout contract with Faria; no claim is made that this unsupported path was implemented.

Consent-only revalidation during attachment permits the reservation created by the same commercial checkout; public discoverability and initial request still require current unreserved stock. New requests require current seller consent. Legacy sponsorships without a participation reference retain their historical read/processing contract. No genuine payment or refund is permitted by automated tests. Shared Safepay adapter, signed receiver, payment worker and commercial checkout implementations remain unchanged.

## Financial contributions

Professional direct money uses the existing independent monetary preview/confirmation/history and saved `workspace=reuse` return mapping. Percentage contributions use centralized policy: 0%, or 0.5–2% with 1% suggested and never preselected. Permitted two-decimal rates and minor-unit rounding use the existing decimal policy. Eligible basis uses the actual completed professional RELAY transaction's `agreed_price * quantity`, excluding delivery and return/refund-affected records; community owner-reported Sold is never a source. Pending COD is excluded by the authoritative basis function. A Sandbox-confirmed reference is not proof of seller payout: the contribution is an independent payment, not a deduction.

Physical, sponsored-sales and financial histories provide source/need/state/quantity/payment information and applicable search/status/sort/ten-record pagination. Data over the existing bounded API limits remains unavailable rather than silently presented as complete. Financial return comes from the authorized saved record and closed destination whitelist; arbitrary return URLs are rejected.

## Notifications

Historical matching notices resolve to the professional/community workspace and exact opportunity anchor. Physical review notices target `tab=physical&claimId=...`. Professional financial notices target the history contribution anchor. Recipient notices retain Studio. Outgoing independent sponsorship notices remain donor-side even if the sponsor also has a professional seller profile; actual seller commercial notifications retain existing order routes. No notice IDs, recipient boundaries, seen/read states or event keys are rewritten.

## Analytics, DSA and academic evidence

ASP.NET extracts only the authenticated marketplace/selling-mode cohort; Python computes condition/category offer counts, UTC Monday-week offer submissions, existing category/unit quantity trends and allocated-versus-explicit-received groups. Matching conversion uses distinct current eligible, non-declined opportunities as denominator and distinct linked opportunities with a recorded physical offer as numerator, including later cancellations; stale matching yields unavailable, not zero. Mechanism/status distributions, monthly contribution record counts, independent confirmed monetary distributions and real own-listing sponsored-sales activity remain separate. Community has no professional revenue/percentage cohort. Missing receipts stay null; no resale-price impact, environmental savings or beneficiaries are fabricated.

Existing indexed mode/owner/reference retrieval, transactional listing/need locks, integer quantities, idempotency keys, unique allocations and notification event deduplication are reused. Application matching filters use bounded linear scans; evidence dictionaries/sets support expected constant-time lookups, matching sort is O(m log m), in-memory history filtering O(n) and sorting O(n log n), followed by ten-record pagination within explicit server caps. PostgreSQL queries retain parameterized actors/identifiers and closed SQL predicates. No claim of a production query-plan benchmark or unexecuted concurrency test is made. Networks evidence is authenticated HTTPS Auth/JWKS plus local REST API/Python integration, not a new protocol.

## Approved database migrations

Supabase MCP applied the separately lead-approved exact files to project `ddjwwkhvtcmuwkjjukbk`:

- [Participation review SQL](migrations/RELAY_HAVEN_PARTICIPATION.sql), retained identically as `supabase/migrations/20261219145425_haven_relay_sponsorship_participation.sql`.
- [Consent argument correction](migrations/RELAY_HAVEN_CONSENT_ARGUMENT_FIX.sql), retained identically as `supabase/migrations/20261219145940_haven_relay_consent_argument_fix.sql`.

The first extends existing consent/guards for professional RELAY, adds a partial index and three narrow projections, and corrects community allocation without relaxing quantity=1. Deeper commercial rollback testing discovered that an unqualified `quantity` resolved to listing stock rather than the requested argument. The separately approved correction qualifies only two references; signature, permissions and security checks remain unchanged. Both hosted versions were confirmed. No existing migration was reapplied or edited.

Hosted history, constraints, default ACLs and Storage policies were inspected before application. Post-application projections retain fixed `search_path=pg_catalog, app`; anon/authenticated execution is denied and runtime execution is narrowly granted. RLS and private media remain intact. No new payment infrastructure or broad runtime table grants.

## Executed checks and acceptance limits

- API isolated Release build: passed, zero warnings/errors.
- Frontend typecheck and final production build: passed, 117 static pages. Full lint: zero errors and exactly the four existing warnings outside this refinement (review/media effect cleanup and unused seller variables).
- Full Python analytics: **171 passed**, with existing Starlette/httpx and cache warnings.
- Existing contribution policy: **62 passed**; shared fake-provider transport: **21 passed**, no provider/database write.
- Shared navigation/auth-state, FORGE role/navigation/notification and HAVEN navigation controlled regressions: passed.
- Authenticated two-account RELAY read/preview matrix: **80 assertions passed after both migrations**, real professional/community ownership, rich cards, condition/ownership attestations, stale/excessive quantity rejection, fixed alias and cross-selling-mode rejection, direct money, centralized 0.5/1/2 rates and empty community commercial lists. Only the existing derived matching refresh was written; no offers/orders/payments submitted.
- Restricted-runtime professional physical rollback: passed pending/no-stock-effect, unauthorized self-review rejection, partial approval, allocation, duplicate rejection and exact cancellation release. All cloned fixtures rolled back. The initial community constraint failure was corrected by the approved migration; the full professional/community rollback then passed.
- Workspace/SQL classification/return and source-row lock checks: **36 passed**, including a real second-connection `FOR UPDATE NOWAIT` conflict and successful reacquisition after rollback. No row was modified by the locking probe; this is lock-contract evidence, not a claim of a full concurrent community allocation race test.
- Final authenticated professional/community browser acceptance: **passed** both genuine source owners at 1920/1440/1024/768/390 widths, exact tab sets, matching-only listing selection, no Studio shell, ownership/condition controls, quantity-one preview, direct monetary preview, zero-default professional policy and claim-ID targeting. No operational writes or payments submitted. Screenshots are ignored `.tmp/relay-haven-*` artifacts. Applied-schema browser consent controls are checked separately; no genuine participation mutation is submitted.
- Final TROVE authenticated browser regression: **passed** its six tabs, matching, five widths, physical consent/preview, genuine completed-source financial previews and trusted return checks. A transient database read timeout produced one sponsored-history 503 during navigation; subsequent isolated authorized TROVE sponsored-history and analytics reads returned 200, as did community analytics. Existing transport instability is not represented as a new domain failure or as zero activity.
- Final paced five-workspace authenticated regression: **passed** TROVE, professional/community RELAY and FORGE publisher/solver at 1440/768/390 widths, retaining correct sidebars and role-specific sections, with zero browser runtime errors and one automatic business request intercepted. This broad run preceded application and observed the then-expected schema-gate 503s; post-application endpoint checks are reported separately.
- Existing TROVE restricted-runtime consent/allocation/simulated financial and commercial funding regression: **passed**, all cloned rows rolled back. Shared Safepay HTTP was intercepted by the separate 21-contract suite; no genuine provider request.
- Final 60-file UTF-8/conflict-marker scan: passed; the original applied TROVE migration and review copy remain byte-identical. JavaScript acceptance scripts parse successfully. No Git command was used.
- Post-application browser acceptance: community passed five widths and physical preview. The first professional run timed out waiting for actions during concurrent matching/database SSL transport instability. A diagnostic professional-only retry received two explicit refresh 409s followed by 200, then passed five widths, the real participation dialog/cap/mandatory consent, selected-listing preview, direct money, zero-default rate and claim targeting. The test now waits for refresh responses and retries only documented concurrent-evaluation conflicts, at most three times; no domain guard is weakened. No participation mutation or genuine commercial checkout was submitted.
- Hosted read-only integrity check: all six original needs remain published with original required quantities and zero receipt; zero `rollback-*` listings remain; both approved RELAY migrations are applied.
- Post-application professional/community physical rollback: **passed**, including pending/no-stock-effect, partial professional approval, indivisible community reservation, duplicate rejection and exact release.
- Post-application sponsorship rollback: **passed** actor/cap/reference guards, private/public projections, disclosure invalidation, decline/reconsider, recipient delivery consent, the same checkout reservation, distinct sponsor/recipient commercial snapshots, need hold and simulated Sandbox funding synchronization. All clones rolled back; no provider HTTP or receipt. Existing TROVE consent/allocation/commercial/financial rollback passed again after both migrations.

Executed rollback commands: `dotnet run --project tests/backend/HavenContributionRuntimeChecks -c Release --no-build -- --transaction-pool --relay`, the same with `--relay-sponsorship`, and the existing TROVE suite. These exercise actual database rules with rollback; they do not establish a genuine provider-originated payment or completed physical handover.

Final services: web `3000` PID `18312`, API `5000` PID `6816`, analytics `8000` PID `2656`. Web login, API `/health`, `/health/db` and analytics `/health` returned HTTP 200 after both migrations. Standard services remain available for lead acceptance; temporary API `5001` was stopped. No Git operation was used.

## Manual acceptance using existing records

Use approved local credentials privately. No new persistent needs/products. Recipient: `skill.learn1603@gmail.com`, Khidmat-e-Khalq, completion-eligible and authenticity unverified. Source ownership is a platform account fact, not proof of sample possession.

| Need | Actual RELAY listing(s) and owner | Inspected condition / quantity / relevance |
|---|---|---|
| Dell `65ffed46-0a7c-4a0d-b708-d74b0507f118` | Professional seller `e4aaa47d-92e9-4e69-b3fb-4b3666074920`: `2050474c-2857-5167-af6f-8dd2bb0e0cfa`, `7d3063c1-71f6-567d-8a7b-1104803a9cfd` | like_new / good; each 1; 0.665556 |
| Reading devices `d7a62cb0-b53b-4d86-9a21-8978d7135cf6` | Same professional seller: iPad `7d09e655-0cdd-5de0-af2d-beaef8721735`, S6 Lite `d6ed0c11-154c-5de5-9c91-df752368d7f8` | good / like_new; each 1; 0.587672 / 0.622346. TROVE alternatives must remain absent in RELAY. |
| Laptop pool `614976da-ae93-4a35-8faf-bba8110136fd` | Same professional seller: `cfc9b3d6-356b-4c2a-b620-9a14d8699365`; community owner `d530592b-28f3-4ac7-8ccf-696046df0bff`: `3dbcc1fb-d6c0-4e7c-9b75-3e65f569b07a` | fair; each 1; professional 0.2075 / community 0.049 |

1. As actual source owner open the appropriate contributor route, Matched Needs, and explicitly Refresh matching. Inspect correct mode, real disclosures and current eligibility. Existing one-item samples cannot demonstrate a partial fraction; use rollback multi-stock copies for automated partial-stock tests.
2. Donate Item/Products locks the correct need/listing. Confirm ownership/authorization and condition/defects, optional message, integer full/partial permitted maximum, then inspect server preview. Back/Edit is read-only; explicit final Confirm persists a real offer and must only be used intentionally.
3. Recipient reviews the exact record in Studio, approves/rejects or partially approves professional multi-unit offers. Inspect the contributor physical history and private snapshot. Community allocated item must remain quantity one but reserved/unavailable; eligible cancellation restores active once. Never claim receipt.
4. Professional seller explicitly enables current participation/cap. An ordinary independent sponsor opens the public need, selects that product, requests recipient delivery consent and reviews the existing authoritative direct listing quote. Stop before any genuine payment unless separately approved. Existing accepted reservations must block competing donations/sponsorship; no private negotiated price is inherited.
5. Professional Financial Contributions: direct PKR 101.25 preview, or own eligible completed professional transaction reference at 0/0.5/1/2 percent (plus permitted decimal 0.75). Zero creates no intent. Invalid rates must fail. If no genuine completed eligible reference exists, preserve that unavailable state; do not fabricate one or mark COD settled. Verify trusted return uses RELAY history, not Studio.
6. Decline/reconsider a real current opportunity only deliberately; reread persisted decisions and unchanged-notice deduplication. Reconsider must not silently reenable sponsorship. Historical matching/review/financial notices must resolve to the exact appropriate record while seen/read state stays unchanged.
7. Reverify all six existing needs and stock. The other original IDs remain tablet `9960d274-c954-4a43-bb66-84a13ae7378b`, smartphone `8c7a4bfb-d3a1-4078-b636-26fcb7714e3d`, books `f0584a30-9cd2-4470-ac26-be820e3d619a`. Do not rerun seed/create scripts.

## Changed files and later reuse

New: `apps/api/HavenRelayEndpoints.cs`, `apps/web/src/services/haven-relay.ts`, `apps/web/src/components/donations/relay-haven-workspace.tsx`, RELAY API/browser/rollback tests, this report and review migration. Adapted HAVEN source/scope/filter/matching/claims/sponsorship/notification extraction, services/contribute/claims/activity/analytics/public-sponsored-product components and the two existing route adapters. `Program.cs` registers the new HAVEN routes once. Python claim analysis/tests and runtime-test runner extended. Linked structure/flow/security/DSA/Data Science journals updated.

Reusable later FORGE contracts: closed actor/workspace filters, preview→immutable digest→explicit confirmation, policy-based decimal independent contributions, trusted saved-record returns, participant history and authorized Python cohort analysis. This task does not refine FORGE, add its merchandise workflow or change its role policies. No Git operations, deployment, new payment/refund or genuine inventory edits. No automatic approval or receipt completion.
