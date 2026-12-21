# HAVEN BE-DON-07/08 — implementation and verification (2026-12-19)

The progress entries below are historical. The final implementation section supersedes their unapplied-schema and unfinished-feature statements; only explicitly executed checks are acceptance evidence.

## Approved scope and inspected baseline

The lead's Task 2 request approves physical donations, direct money, sponsored beneficiary purchases and voluntary seller/FORGE percentage contributions, with explicit consent and completion-based organization eligibility. Physical allocation is not receipt; BE-DON-09 remains later. New Sandbox payments/refunds require separate explicit approval.

The branch `feature/haven-resource-management-and-discovery` was clean after the lead finalized the prior merge. The actual Blueprints identify DON-03 resource details, DON-07 need details, DON-08 claims and DON-09 claim management. SRS FR-HV-083–115 covers reviewed partial contributions and sponsorship; the lead's current authorization/percentage rules supersede historical mandatory authenticity approval and the older conceptual percentage policy.

Existing schema inspection through the approved restricted connection retrieved 391 columns, 170 constraints, 30 policies, 56 grants, 29 default ACL entries and 13 triggers for the relevant HAVEN/payment/inventory scope. Claims/allocations exist but no implemented current API workflow; resource and need guards deliberately block unimplemented commitments. Payments support TROVE/RELAY/FORGE only, with shared Safepay adapter/receiver/worker and exact immutable amounts. No separate gateway or split-payout capability exists.

## Implementation decisions

- Reuse existing claim/allocation identities and states; extend with direction/source/consent/approved quantity and immutable review history.
- Authoritative approved percentage policy will live in one private policy table and be exposed by the API; frontend never repeats the bounds.
- Publisher/solver/seller contributions use independent explicit HAVEN payment subjects. Compensation and existing sale payments remain intact; proposed financial bases are not represented as settled seller income or actual solver receipt.
- Commercial physical allocation must lock/decrement the same stock row used by checkout and release the exact hold once; community RELAY remains noncommercial. Pending offers/claims do not reserve stock.
- Sponsored checkout must use the existing authoritative commercial quote/order/reservation/payment path with explicit recipient delivery consent, not dummy orders or estimated prices.
- BE-SHR-05 ownership transitions and HAVEN Saved Items remain owned by the shared team; preserve source references and do not fabricate ownership transfers or a parallel favorites subsystem.

## Current external dependency

Supabase MCP access was restored on resumption on 2026-12-19. `list_migrations` confirms the existing HAVEN versions through `20261218163752`. Read-only MCP inspection confirmed the current resource guard, resource history and need allocation guard definitions. No Task 2 migration has been applied and no previous migration was replayed.

The pending SQL remains an incomplete draft. Resource quantity/history integration, source ownership validation, reserved-need aggregation and immutable financial-intent guards are now drafted. Shared payment-state transitions, sponsorship contracts, concurrency and restricted-role verification remain incomplete. Do not apply this draft as a completed Task 2 migration.

## Work and verification status

### Resumption evidence — 2026-12-19

- Added `HavenPhysicalContributionEndpoints.cs`: authenticated physical preview/explicit confirmation, actor-scoped replay keys, participant claim reads, versioned review/withdraw/cancel, atomic approved allocation and shared notification production. New routes are schema-gated and return unavailable against the unchanged hosted baseline.
- Added participant-scoped `/api/haven/contributions/claims/analytics` extraction and Python `/v1/haven/claim-analysis`; quantities remain grouped by category/unit, decisions use the decided denominator, and Sandbox observations are separate from receipt or disbursement.
- Replaced the claim route's fixture lookup with `HavenResourceClaim` and the management route's demonstration records with `HavenClaims`. The form selects real published organization needs and requires a server preview plus explicit confirmation. No successful hosted claim UI acceptance is claimed while the schema remains unapplied. Existing demonstration components remain retained but are no longer these route adapters.
- `HavenContributionSource` now handles absent/null marketplace requirements without throwing. Draft claim guards reject legacy rows missing the new consent/participant contract; historical records remain intact.
- API isolated build passed with zero warnings/errors. The default output build was blocked by the already-running API executable; its process was preserved.
- Policy console suite: **60 assertions passed**. Full Python suite: **166 passed**, with an existing Starlette/httpx deprecation warning.
- Final frontend typecheck and production build passed, including all 109 static pages. Lint passed with zero errors and four existing warnings outside the new components. Build-only generated `next-env.d.ts` route paths were restored to their initial development values without Git operations.
- The subsequently added analytics HTTP contract/input-bound test passed: **7 targeted claim tests**. The complete suite ran before that addition with **166 passed**; no full-suite rerun is implied.
- Pending SQL plus `tests/integration/haven_claims_rollback.sql` executed through MCP and **rolled back**. Checks passed for pending/no hold, unauthorized review rejection, exact partial reservation, reserved aggregate, unchanged received quantity, exact cancellation release, duplicate-release rejection and actual reviewer history. These ran as the MCP owner role, not the runtime role.
- Repeating with `SET LOCAL ROLE conflumix_app` was denied by the hosted MCP session. No role membership/grants were broadened. Runtime RLS and concurrent API acceptance are outstanding.
- No durable Task 2 migration, business fixture, payment or refund was created. Existing migration history and business records are retained. No Git write operation was performed.
- Existing web port 3000 (PID 17596) and API port 5000 (PID 17552) returned HTTP 200. Port 8000 was unoccupied. No temporary service was started or stopped. Authenticated browser acceptance was not executed.

### Exact outstanding work

Direct-money and percentage intent APIs/UI, shared HAVEN payment subject/attempt constraints, minimal existing-adapter mode/return handling, existing-worker HAVEN reconciliation dispatch, sponsored commercial checkout/delivery consent and beneficiary allocation, matching/need/resource entry actions, final navigation, production deployment-equivalent authenticated tests, runtime isolation/concurrency tests and complete academic traceability remain. No financial capability is declared delivered.

The financial draft deliberately rejects all payment-state transitions until those authoritative contracts are implemented; it cannot fabricate confirmed payment or disbursement from an intent.

Final endpoint/table inventory, tests, manual acceptance records, precise shared hooks and BE-DON-09 handover contract will replace this progress section as implementation completes.

## Final implementation — 2026-12-19

All five approved mechanisms now have persisted API/UI contracts: physical claims/offers across HAVEN, TROVE and personal/professional RELAY; direct money; sponsored commercial purchases; voluntary seller percentages; and voluntary FORGE publisher/solver percentages. Completion-based organization eligibility remains distinct from authenticity verification. Server previews, explicit consent, participant isolation, version checks, immutable audit history, atomic source/need holds and exact single release apply. Allocated/funded never means physically received.

Private database policy is authoritative: TROVE 1/2/3%, RELAY 0.5/1/2%, FORGE publisher 1/4/5%, solver 1/3/5% (minimum/recommendation/maximum). Zero is optional and initially selected. Completed commercial merchandise after discount excludes delivery and return/refund-affected orders. FORGE agreed completed compensation is only a reference basis, never proof of payout or a compensation deduction.

### Applied migrations and contracts

Supabase MCP applied `20261218204605_haven_contributions_claims_sponsorships` and `20261218211037_haven_contribution_audit_notifications`. Corresponding local migration files are authoritative. The PENDING, SPONSORSHIP and AUDIT SQL documents are archived preparation inputs, not scripts to replay. All earlier migrations, including organization profiles, remain.

Existing claims/allocations were extended; legacy consent-incomplete claims remain read-only. New private policy/financial-contribution/sponsorship/allocation/event tables use RLS and narrow grants. Shared payment subjects have exact contributor/amount/currency foreign keys. No browser grants, default privileges, role memberships or Storage policies were broadened.

API modules: HavenContributionPolicy/Source, HavenPhysicalContributionEndpoints, HavenFinancialEndpoints, HavenPaymentLifecycle, HavenSponsorshipEndpoints and HavenContributionHistory. One mapper registers `/api/haven/contributions`: eligible sources, physical preview/confirmation, claims/detail/history/decisions/analytics, financial options/preview/intent/list/detail/cancel/checkout/verify, sponsorship preview/request/list/detail/approval/quote/cancel.

Web routes: `/donations/contribute`, `/account/donations/contributions`, `/dashboard/donations/contributions`, existing resource claim and Studio claims. Need/resource/My Donations/Studio entry actions are connected. Identity boundaries clear private activity on account changes. History excludes gateway trackers, consent digests, replay keys and private delivery details.

Shared changes are additive: optional sponsorship context in existing TROVE/RELAY quote/order paths, beneficiary redaction in buyer order/tracking responses, HAVEN mode and return URL in the existing Safepay adapter, and HAVEN dispatch in the existing worker. The same authoritative shipping/stock/reservation/payment functions run. Recipient delivery approval is required. Sellers retain fulfillment details. There is no wallet, parallel gateway, split settlement or automatic compensation deduction.

### Executed checks

- Final API isolated build: zero warnings/errors. Frontend final typecheck and production build passed (112 generated pages); lint zero errors and four preexisting warnings.
- Python full suite: **168 passed**, with existing Starlette/httpx deprecation and nonfatal pytest-cache permission warnings.
- HAVEN profile25, need70, matching41, resource11, contribution60 assertions passed. FORGE publisher/execution/pricing rules and shared payment adapter-only10 passed.
- Authenticated two-account API: **51 passed**, including one-success/one-conflict concurrent partial approvals, stale/unauthorized review, exact restoration, money consent/replay and persisted Python analysis.
- Restricted runtime-role rollback checks passed: unrelated-user RLS/history isolation, partial hold/release, real reviewer, unchanged receipt and immutable payment/amount constraints. Login is neither superuser nor BYPASSRLS; no role elevation was used.
- Fake transport only: **17** HAVEN payment checks, **5** sponsored commercial confirmation/privacy checks, **5** cancellation/audit/notification checks passed. Exact technical persisted records require guarded cleanup below. No genuine new provider payment or refund was initiated.
- Existing frontend shared notification/navigation, HAVEN navigation/import-export and FORGE role/pricing/notification/DS/acceptance regressions passed.
- Browser, final shared recheck, cleanup, diff and service evidence follow in the acceptance addendum.

### Honest boundaries and operational findings

BE-DON-09 receipt/handover/impact remains later. BE-SHR-05 ownership transfer and HAVEN Saved Items depend on shared-team contracts; references remain without inventing parallel workflows. Commercial sponsorship accepts eligible direct/unreserved TROVE/professional RELAY inventory; accepted negotiated reservations are not sponsored here. Personal RELAY supports physical offers. No legal authenticity, disbursement, real settlement or receipt is inferred. Real-provider end-to-end payment acceptance needs separate authorization.

Authorized API extraction feeds Python `/v1/haven/claim-analysis`: status/mechanism distributions, category/unit quantities, processing time, trends and percentage summaries; React renders charts. Loading, zero, insufficient data and outage differ. DON-12 owned-resource inventory excludes incoming allocations before handover.

Hosted session-mode pool exhaustion interrupted browser acceptance. Transaction-endpoint rollback passed, but local connection reuse timed out. Diagnostic connection overrides are process-only; no global UserSecrets, hosted pool size or unrelated sessions were changed. Final health appears below.

Supabase advisor retains three preexisting findings: promotion function mutable search path, pg_trgm in public, disabled leaked-password protection. Remediation: https://supabase.com/docs/guides/database/database-linter?lint=0011_function_search_path_mutable ; https://supabase.com/docs/guides/database/database-linter?lint=0014_extension_in_public ; https://supabase.com/docs/guides/auth/password-security#password-strength-and-leaked-password-protection . Installed Next16.4.2 emitted a startup security advisory; recommend a separate approved dependency patch. No unrelated upgrade was included.

One initial browser timeout printed a short-lived demo-session bearer in tool diagnostics. The harness now suppresses transport headers/errors; cleanup targets only that test-created refresh session. This does not instantly invalidate an issued JWT, and no privileged secret was printed.

## Acceptance addendum — 2026-12-19

Authenticated Chrome acceptance passed **8 checks**: real contribution activity; authoritative money preview and mandatory consent; 1440/768/390 layouts; donor logout/recipient login isolation; persisted claim review and partial approval dialog; responsive claims; recipient without payer checkout controls; logout removes private activity. The browser blocked persistent HAVEN writes and attempted none. Screenshots/results were retained locally under `.tmp/haven-task2-*`.

Final shared authenticated read-only acceptance passed **26 checks**, including Saved Items, authentication, notifications, carts/orders/offers/reservations, FORGE and HAVEN/matching plus service health. Earlier pool-related failures were real and were not counted as passing runs. Passing acceptance used a process-only transaction endpoint with local pooling disabled; no committed connection/security configuration changed. Runtime rollback passed on that endpoint. Reused local pooled connections had timeouts, so hosted/local connection-pool capacity remains an operational follow-up.

Exact-ID/prefix-guarded cleanup removed both temporary organizations, needs, physical resources/claims/allocations/history, cloned commercial listing, two technical commercial orders/reservations/payments/shipments, direct technical financial intent/payment, sponsorships/events/allocations, test notifications and the one saved test address. Counts for fixture identities are zero, and the original commercial source remains. The exact temporary app/Auth sponsor identity was removed. The exact accidentally logged test refresh session was removed without global signout. No test object was uploaded to Storage.

`git diff --check` passed and source/document/test/migration scans found no merge conflict markers. All edits remain unstaged/uncommitted; no Git write operation was executed.

### Endpoint matrix

All below require an active authenticated account and rate limiting under `/api/haven/contributions`:

| Method | Suffix | Meaning |
|---|---|---|
| GET | `/sources` | Eligible owned physical/commercial or sponsorship sources |
| POST | `/physical/preview`, `/physical` | Current consent snapshot, then explicit persisted request |
| GET | `/claims`, `/claims/{id}`, `/claims/analytics` | Participant records/history and authorized Python analysis |
| POST | `/claims/{id}/{operation}` | approve/reject/withdraw/cancel with current version |
| GET | `/financial/options`, `/financial`, `/financial/{id}` | Authoritative rates/bases and private records/history |
| POST | `/financial/preview`, `/financial` | Preview, then explicitly create financial intent |
| POST | `/financial/{id}/{operation}` | checkout or verify through existing Safepay adapter |
| POST | `/financial/{id}/cancel-intent` | Contributor cancels unpaid intent only |
| GET | `/sponsorships`, `/sponsorships/{id}` | Participant sponsorship/history |
| POST | `/sponsorships/{operation}` | preview or request |
| POST | `/sponsorships/{id}/approve`, `/sponsorships/{id}/cancel` | Recipient delivery consent or pre-order cancellation |
| GET | `/sponsorships/{id}/quote` | Current existing commercial quote for approved sponsor |

### State, storage and handover contract

Claims: pending -> approved/rejected/withdrawn/cancelled; approved -> cancelled before later handover. Pending has no hold. Approved quantity may be below requested quantity. Resource owner reviews resource claims; organization owner reviews donor offers. Notifications identify claim/domain records and actual participants.

Financial intents retain policy version, exact minor amount, contributor/recipient, eligible need, reference source/basis and immutable consent. Intent -> pending_payment -> sandbox_confirmed, with failed/expired/reconciliation_required states handled by the existing provider evidence path. Only unpaid intent cancellation is participant-controlled. Shared `app.payment`/`payment_attempt` identities reference `app.haven_financial_contribution`; HAVEN subject type is `haven_contribution`. Browser return is only a trigger to verify, never proof of payment.

Sponsorships: requested -> approved -> ordered -> sandbox_confirmed, with cancelled/reconciliation_required branches. Recipient consent stores a private immutable delivery snapshot. `haven_sponsorship` links exactly one actual sales_order or reuse_transaction; `haven_sponsorship_allocation` links the same need/quantity. Commercial cancellation releases its own hold and notifies participants; payment evidence remains without pretending a refund. Append-only sponsorship events identify participant or commercial-lifecycle transitions. Financial and physical quantities remain separate.

Existing donation_claim/allocation/resource/need and organization identities remain. New tables are `haven_contribution_rate`, `haven_financial_contribution`, `haven_sponsorship`, `haven_sponsorship_allocation`, `haven_sponsorship_event` (see authoritative migration for exact fields). BE-DON-09 must consume approved/funded allocations and actual commercial references, independently authorize receipt/handover and update fulfilled quantities only from real evidence. No Task 2 endpoint records receipt.

DSA evidence: consent canonicalization/hash and decimal arithmetic are linear in bounded preview size; source filtering is bounded (200, explicit truncation); claim state lookup is constant-size; indexed source/need lookup plus aggregate holds is proportional to allocations for that need. SQL row locks and version predicates enforce conservation under concurrent requests. Matching remains deterministic and unchanged. This is not predictive ranking.

### Manual review

1. Sign in with an ordinary donor account, open a published need, choose Support a need, inspect all five mechanisms. Zero percent must remain optional; positive intent requires a fresh preview and checked consent.
2. Offer an owned resource. As the other organization's completed-profile owner, inspect Claims and Allocation and review partial quantity. Pending must not hold stock; approval must hold only that quantity. Cancel before handover to release exactly once.
3. Inspect My contributions/history, account switch and logout. A recipient must not receive payer-only checkout controls.
4. Review a sponsor request as recipient using an existing saved address, then inspect the sponsor's current product/shipping quote. Stop before actual payment unless separately authorized. Neither address nor contact should appear to the sponsor.
5. Inspect charts with empty/insufficient/active datasets and unavailable analytics. No chart may treat service failure as zero, allocations as receipt, or Sandbox as disbursement.

Real-provider end-to-end acceptance and BE-DON-09 are excluded; fake transport checks do not replace them. Shared ownership-transition and HAVEN Saved Items contracts remain external dependencies.

### Final local service state

Primary review services were restored with the latest code and returned HTTP200: web3000 PID23112, API5000 PID9552 (including /health/db), analytics8000 PID8380. Port5001 is free; temporary acceptance API instances were stopped. Only identified CONFLUMIX/task processes were restarted. Primary services remain available for lead review. API uses a process-only transaction-pool override with local pooling disabled; restarting from the unchanged global session-pool configuration may reproduce hosted pool exhaustion. This configuration is not a production deployment change.

Final requirements polish connects eligible commercial and native matching cards directly to contribution/claim review, retains existing Interested/Decline decisions and stale-source revalidation, removes obsolete contributions-unavailable copy, and makes the donor's additional message optional. Mechanism deep links only select a form; they do not create consent, a hold, intent or payment. These changes receive final frontend rechecks below.

### Working-tree file inventory

- `AGENTS.md`
- `apps/api/HavenAnalyticsSource.cs`
- `apps/api/HavenContributionHistory.cs`
- `apps/api/HavenContributionPolicy.cs`
- `apps/api/HavenContributionSource.cs`
- `apps/api/HavenFinancialEndpoints.cs`
- `apps/api/HavenNeedEndpoints.cs`
- `apps/api/HavenPaymentLifecycle.cs`
- `apps/api/HavenPhysicalContributionEndpoints.cs`
- `apps/api/HavenSponsorshipEndpoints.cs`
- `apps/api/Program.cs`
- `apps/api/ReuseCheckoutEndpoints.cs`
- `apps/api/ReuseOrderEndpoints.cs`
- `apps/api/SafepayEventWorker.cs`
- `apps/api/SafepaySandboxClient.cs`
- `apps/api/TroveCheckoutEndpoints.cs`
- `apps/api/TroveOrderEndpoints.cs`
- `apps/api/TroveShipmentEndpoints.cs`
- `apps/web/src/app/account/donations/contributions/page.tsx`
- `apps/web/src/app/dashboard/donations/claims/page.tsx`
- `apps/web/src/app/dashboard/donations/contributions/page.tsx`
- `apps/web/src/app/donations/contribute/page.tsx`
- `apps/web/src/app/donations/resources/[resourceId]/claim/page.tsx`
- `apps/web/src/components/donations/haven-account-boundary.tsx`
- `apps/web/src/components/donations/haven-claim-analytics.tsx`
- `apps/web/src/components/donations/haven-claims.tsx`
- `apps/web/src/components/donations/haven-contribute.tsx`
- `apps/web/src/components/donations/haven-contribution-activity.tsx`
- `apps/web/src/components/donations/haven-contribution-history.tsx`
- `apps/web/src/components/donations/haven-contributions.css`
- `apps/web/src/components/donations/haven-matching.tsx`
- `apps/web/src/components/donations/haven-needs.tsx`
- `apps/web/src/components/donations/haven-resource-claim.tsx`
- `apps/web/src/components/donations/haven-resources.tsx`
- `apps/web/src/components/donations/organization-shell.tsx`
- `apps/web/src/components/donations/organization-studio.tsx`
- `apps/web/src/services/haven-contributions.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/TRD.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/BE_DON_07_08_AUDIT.sql`
- `docs/database/BE_DON_07_08_PENDING.sql`
- `docs/database/BE_DON_07_08_SPONSORSHIP.sql`
- `docs/database/BE_DON_07_08_VERIFICATION.md`
- `docs/database/CONFLUMIX_PAYMENTS_HANDOVER.md`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/requirements/PRD.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `services/analytics/src/haven.py`
- `services/analytics/src/haven_claims.py`
- `services/analytics/src/main.py`
- `services/analytics/tests/test_haven_claims.py`
- `supabase/migrations/20261218204605_haven_contributions_claims_sponsorships.sql`
- `supabase/migrations/20261218211037_haven_contribution_audit_notifications.sql`
- `tests/backend/ForgePaymentChecks/Program.cs`
- `tests/backend/HavenContributionRules.Tests/HavenContributionRules.Tests.csproj`
- `tests/backend/HavenContributionRules.Tests/Program.cs`
- `tests/backend/HavenContributionRuntimeChecks/HavenContributionRuntimeChecks.csproj`
- `tests/backend/HavenContributionRuntimeChecks/Program.cs`
- `tests/backend/HavenPaymentChecks/HavenPaymentChecks.csproj`
- `tests/backend/HavenPaymentChecks/Program.cs`
- `tests/backend/HavenSponsorshipChecks/HavenSponsorshipChecks.csproj`
- `tests/backend/HavenSponsorshipChecks/Program.cs`
- `tests/frontend/haven-contributions-live.mjs`
- `tests/integration/haven-contributions-live.py`
- `tests/integration/haven_claims_rollback.sql`
- `workflow.md`

Generated next-env route paths were restored to their original development values; no intended dependency/configuration change. Existing tracked source changes are small additive shared hooks; full new feature modules are listed above.

Final rechecks after matching/message polish: frontend typecheck and lint passed (same four preexisting warnings), production build passed with 112 generated pages. Post-cleanup shared read-only checks again passed26, now correctly denying Studio need/matching participation for the demo account whose temporary organization was removed. Final health snapshots returned200 for web, API, API database and analytics. A later optional MCP privilege reinspection failed at transport level; earlier applied-schema/runtime RLS evidence and cleanup verification remain the recorded results.

Final authenticated entry smoke also passed after correcting an overly strict select-label test matcher: physical/sponsorship mechanism deep links, optional donor message and no automatic consent/writes. The earlier timeout in this supplementary smoke was a harness locator issue; a screenshot showed the correct physical form. No additional business fixtures or payment were created.


## Contributor workspace acceptance correction — 2026-12-19

### Root cause and corrected flow

The original matching producer linked sellers to `/dashboard/donations/matching` without a seller role, so the route mounted OrganizationShell and requested organization eligibility. Physical donation confirmation unconditionally navigated to `/dashboard/donations/claims`; donor activity also linked there. List/analytics queries combined all participant roles. These contracts were insufficient for a dual-role account, even though individual record ownership checks existed.

New contributor route adapters reuse the existing seller/FORGE layouts and ordinary account protection:

| Workspace | Route | Available sections |
|---|---|---|
| TROVE | `/dashboard/new-products/haven` | Matched HAVEN Needs, Physical Donations, Sponsored Purchases, Voluntary Financial Contributions, Contribution History, Support a Need |
| Professional RELAY | `/dashboard/reuse/haven` | Same sections, restricted to professional RELAY sources/activity |
| Community RELAY | `/account/reuse/listings/haven` | Matched HAVEN Needs, Physical Donations, Contribution History, Support a Need; no commercial or percentage controls |
| FORGE publisher | `/dashboard/tasks/publisher/haven` | Voluntary Financial Contributions, Contribution History, Support a Need; publisher policy only |
| FORGE solver | `/dashboard/tasks/solver/haven` | Same sections, solver policy only |
| Independent donor | `/account/donations/contributions` | Donor matching, physical activity, sponsorship/financial activity and support |
| Organization recipient | Existing `/dashboard/donations/contributions`, `/claims`, `/matching` | Incoming/recipient-only management across eligible source marketplaces |

Seller sidebars add **HAVEN Contributions → Manage Contributions**. Publisher/solver sidebars add **HAVEN Contributions → Voluntary Contributions**. Community My Listings adds HAVEN Contributions without professional onboarding. Tabs and contribution confirmation retain the marketplace home; public need links remain public references. Account-keyed boundaries and workspace/tab keys prevent retained private content across account/workspace changes.

### Server authorization, source classification and analytics

`HavenWorkspaceScope` accepts only `trove`, `reuse`, `community`, `forge_publisher`, `forge_solver`, `donor`, `organization` (or an omitted legacy participant view). These are cohort selectors, never identity claims. All requests still resolve the active authenticated account and run existing participant RLS. Current interfaces always send an explicit workspace.

- Claims: contributor is the authenticated source owner, with exact source mode; professional/community RELAY is resolved from the actual reuse listing, not a client label. FORGE gets no physical claims. Recipient reads additionally require the account's completed active owner membership in the associated eligible organization.
- Financial records: contributor-only, exact `trove_seller`/`reuse_seller`/FORGE role mechanism, or direct-money consent explicitly recording the workspace. New direct intents include workspace in the immutable preview/consent digest; historical unclassified direct money remains independent donor activity and is not guessed into commercial statistics. Preview rejects mismatched workspace percentage mechanisms and community financial requests. Existing authoritative percentage bounds and source-basis function remain unchanged.
- Source/options queries scope in SQL before bounded results. Donation sources must be owned; sponsorship selections remain eligible other-owner commercial products. Community cannot obtain sponsorship selections or commercial policy bases. Independent donors retain eligible commercial sponsorship selection.
- Sponsorships: exact commercial source marketplace plus authenticated sponsor, or organization recipient ownership. These remain sponsor/beneficiary records, not seller revenue or physical donations. Sellers fulfill sponsored sales through their existing commercial order workspace; no invented seller opt-in flag or parallel sponsorship/payment engine is added.
- List filters `sourceId` (UUID), `status`, and `mechanism` use bound SQL parameters in addition to ownership/workspace predicates. Invalid filters are rejected. Existing detail/history/mutation participant checks, consent, versions, holds and exact release remain in force.
- Claim/contribution analytics applies the same server predicates before sending observations to existing Python `/v1/haven/claim-analysis`. No new totals, financial bases or estimates are invented. Physical allocations, actual receipts, Sandbox confirmation and disbursement retain separate definitions. FORGE/TROVE/RELAY percentage observations cannot leak into another workspace's chart cohort.

### Notification destinations

New listing-match producers emit TROVE, professional RELAY or community contributor homes using actual source records. Native donor matches use My Contributions. Shared notification listing calls `HavenNotificationDestinations` after its existing recipient-only retrieval. A bounded, parameterized participant join resolves historical listing opportunities, native matches, claims, financial contributions and sponsorships to the appropriate marketplace contributor or organization recipient route. No stored notification is rewritten/deleted, and dedupe keys, fingerprints, mode, pagination, seen/read timestamps and acknowledgement semantics are unchanged. Independent sponsors without an active professional workspace in the source mode retain My Contributions destinations; organization recipient routing always takes priority. Unknown notification families retain existing sanitized links. This is the only shared backend hook; no shared payment producer/worker/adapter was changed.

### Changed source inventory

API: `HavenWorkspaceScope.cs`, `HavenNotificationDestinations.cs`, `NotificationEndpoints.cs`, `HavenMatchingEndpoints.cs`, `HavenMatchingService.cs`, `HavenNativeMatching.cs`, `HavenPhysicalContributionEndpoints.cs`, `HavenContributionHistory.cs`, `HavenFinancialEndpoints.cs`, `HavenSponsorshipEndpoints.cs`.

Web: new `contributor-workspace.tsx`/`.css`, `services/haven-workspace.ts`, five marketplace route adapters plus the existing independent contribution route, scoped contribution/claims/analytics/matching services and components, `haven-resources.tsx` donor links, seller/FORGE sidebars and community My Listings entry. PublicShell, shared authentication, seller onboarding/guards, inventory/payment implementations and all migrations are preserved.

Tests: `tests/integration/haven-contributor-readonly.py`, `tests/frontend/haven-contributor-workspaces.mjs`, `tests/backend/HavenWorkspaceChecks`.

### Executed verification and limits

- API isolated final build passed: zero warnings/errors. Frontend typecheck and production build passed (117 static pages). Lint: zero errors and the same four existing warnings outside this correction.
- Authenticated two-account read-only API matrix: **154 assertions passed**, including all contributor scopes, recipient-only lists, authoritative rates, anonymous rejection, invalid scopes, inaccessible/nonexistent details, existing matching notification routing and preservation of all six demonstration need IDs. Final port-5000 typed-filter/options/notification recheck: **19 passed**. Final source and exact notification destination/read-state checks: **24 passed**.
- Authenticated Chrome with existing business reads: all five marketplace contributor destinations, original sidebars, no Organization Studio shell, community physical-only options, distinct FORGE role policies and responsive 1440/768/390 layouts passed with no browser exceptions. Two automatic seller engagement refresh writes were intercepted; no real operational browser write or payment was made. Screenshots: ignored `.tmp/haven-contributor-*`. Initial attempts encountered unavailable local services and one test selector ambiguity; only the final passing run counts.
- New route/predicate/parameterized-filter and read-only PostgreSQL classification checks: **27 passed**, including dual-role outgoing/incoming separation against an existing eligible organization membership. Synthetic read-only observations test isolation rather than claiming genuine hosted contribution history exists for every workspace.
- Existing contribution policy suite: **60 assertions passed**. Existing restricted-runtime rollback suite passed partial approval, actual reviewer, exact holds/release, outsider isolation, unchanged receipt and immutable financial constraints; all SQL fixture rows rolled back. No provider was contacted by that suite.
- Python: **168 passed**, with existing Starlette/httpx and cache-permission warnings. Shared notification/navigation, FORGE role/navigation/notification and HAVEN navigation regressions passed.

No Git operation, migration, durable fixture, new Sandbox payment, refund or demonstration inventory edit was performed. New end-to-end sponsored/card payments were deliberately not initiated; existing contracts and rollback invariants were verified. BE-DON-09 remains later. Historical direct money has no reliable marketplace provenance and remains independent donor activity. Seller sponsored-sale eligibility continues to use existing commercial publication/checkout rules; no unapproved opt-in policy was invented.


Final service delivery: web3000, API5000 (final contributor build) and analytics8000 are left available for manual acceptance; temporary API5001 is stopped. Root/web/API database/analytics health returned HTTP200 during final acceptance. Existing Next startup security advisory and multiple-lockfile warning remain separate maintenance items; no dependency or Git change was attempted.


## 2026-12-19 — TROVE-specific HAVEN contribution refinement

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](../testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## 2026-12-19 — FORGE–HAVEN Task 3

FORGE Task 3 completes separate voluntary publisher/solver/direct monetary procedures, searchable needs, actual completed compensation references, detailed role histories, recipient privacy, contextual notification/payment returns and Python analytics. Reuses all approved contribution migrations and shared payment infrastructure. BE-DON-09/10 remain later. [Implementation, verification and manual acceptance](FORGE_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](../../docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](../../docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).
