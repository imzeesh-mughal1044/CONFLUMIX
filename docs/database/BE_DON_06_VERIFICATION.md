# BE-DON-06 — Resource Matching and Notifications

Date: 2026-12-18. Status: completed for the approved authoring refinement and BE-DON-06 scope; executed acceptance and cleanup evidence is recorded below. Do not infer an unlisted check passed.

## Authority and scope

The original `FOR AGENT/CONFLUMIX - Blueprints .docx`, including its backend paragraphs omitted from the earlier extraction, identifies **BE-DON-06 — Resource Matching and Notifications**: DON-11, DON-07 and USER-05; category/resource, quantity, cause/urgency/locality compatibility, explainable suggestions, notices and insufficient-match states. SRS §9.6, FR-HV-072–082, permits transparent predefined matching and shared notifications, not autonomous contributions. The lead's current authoring/matching request supplies the four-stage algorithm and exact weights, and overrides the historical DS document's no-automatic-matching boundary for business logic. Python analytics remains descriptive and never produces matching decisions.

BE-DON-02 is refined in place. Group 1 completion-based eligibility, private evidence, Studio, DON-07/DON-12 calculations and migration history remain. No mandatory authenticity review is introduced. Contribution/claim creation, purchases, donations, inventory transfers, reservations, allocation execution and physical handover remain BE-DON-07/08/09 dependencies.

Lead coordination: use AGENTS.md and repository handovers, as explicitly instructed in chat. Matching is isolated to HAVEN modules. Existing TROVE/RELAY/FORGE endpoint implementations and the shared notification producer are consumed, not rewritten. `Program.cs` only registers/maps the HAVEN worker/endpoints. No essential shared-infrastructure or payment change is required for Zeeshan's approval.

## Independent authoring

`marketplace_requirements` is nullable JSONB on the existing need. `trove` and `reuse` retain separate parent/category UUIDs, optional PKR estimate/cap, conditions and specification rules. No label-equality crosswalk is inferred. A legacy null record keeps its original attributes and can opt into marketplace requirements on edit; it is not silently rewritten. Legacy native donation-resource matching remains possible under its original category/unit rules.

The actual inspected taxonomy contains 140 active TROVE categories, including 117 children, and 35 active RELAY categories with **no configured children**. Searchable parent controls filter their own marketplace; child options depend on the selected parent. Changing a parent/child clears only that section's incompatible specifications. Temporarily deselecting a marketplace retains its values but excludes it from matching and financial scenarios. RELAY's empty child control is explicitly disabled; no artificial hierarchy is created.

Standard active inherited definitions and seller custom definitions actually used on eligible published listings are reused by UUID. Existing custom-category listings can resolve their public standard parent; no new custom taxonomy is invented. Nested custom categories without a standard parent are conservatively excluded pending an explicit mapping. Numerical values, exact/accepted values, mandatory requirements and optional preferences are independently stored. All attributes default to no restriction; seller-listing required flags do not force organizations to fill every attribute. The reporting resource category remains separate from the two sale-marketplace categories.

Estimated TROVE total = requested quantity × new estimate; estimated RELAY total = requested quantity × used estimate. These are alternatives for one shared requested quantity, never a sum and never a quantity split. Seven × 6,000 = PKR 42,000; seven × 3,500 = PKR 24,500. Only the optional explicit maximum price is an eligibility cap. Listing prices, including variant conservatism, are read from persisted seller records. Sponsored checkout remains later and must use the existing authoritative quote/checkout infrastructure, not these estimates.

## Deterministic algorithm

1. **Candidate filtering:** PostgreSQL reads each selected marketplace and the active descendant UUID set independently. TROVE requires published/dated PKR inventory, positive effective stock, active store, participation and seller account; variant stock replaces base stock. RELAY requires active/dated/available positive PKR inventory and an active personal owner or active professional participation/store; active reservations are excluded. Linked items must still be active in that marketplace. Self-owned listings are excluded. Inactive category references and inaccessible stock are excluded.
2. **Mandatory evidence:** exact definition UUIDs take priority. Minimum/maximum compare compatible normalized numerical dimensions; exact and accepted-values rules compare normalized values. A definite mandatory failure excludes the listing before ranking. Missing, ambiguous, incompatible-unit or contradictory evidence is unconfirmed. Explicitly labelled RAM/memory and storage/SSD/HDD quantities may be extracted from title/description; arbitrary model numbers, prices and unrelated capacities are never used. Conflicting structured values/text or unresolved variant attributes cannot prove mandatory eligibility. Unknown custom definitions also stay unconfirmed. Optional failures affect relevance, not mandatory eligibility.
3. **Text:** invariant case normalization, Unicode tokenization, punctuation/stop-word handling and a small controlled synonym dictionary (for example notebook/laptop in the already-filtered product context). Product terms must overlap title/description evidence; a brand/model-only title may use an explicit product term in the description, but a conflicting product noun or known accessory in the title prevents an unrelated desk, printer or bag from qualifying as the requested laptop. PostgreSQL `simple` full-text rank supplements description relevance. This is an explainable heuristic, not a semantic model or a guarantee; uncommon language and ambiguous product descriptions may need human clarification.
4. **Ranking:** `S = (.40A + .25T + .15D + .10Q + .10L) / applicable_weight_sum`.

Exact components:

- A = passed specified checks / all specified checks, excluding no-restriction controls; only the organization's selected requirements/preferences count. Unknown/failing specified checks contribute zero. A is not applicable when no checks were specified.
- T = unique normalized need-title token intersection with listing-title tokens / unique need-title token count.
- D = 0.8 × token coverage of need title+description in listing description+structured values + 0.2 × `fts/(0.1+fts)`, where `fts=ts_rank_cd(to_tsvector('simple', listing title+description), plainto_tsquery('simple', need title))`.
- Q = min(1, available listing quantity / current remaining need). One seller need not satisfy the whole need.
- L = 1 for the same reliable locality UUID, 0 for two different reliable UUIDs; not applicable if either is missing. Public community location labels are displayed but not guessed into UUID equivalence.
- A/L absent: remove their weights from the denominator. All remaining components stay within [0,1]. Persisted S is rounded to six decimal places. Eligible results precede unconfirmed results; ties use score descending, marketplace, listing UUID and need UUID. No estimated price component exists.

Normalized units include binary memory units B/KB/MB/GB/TB; compatible mass, volume, length, frequency, power and charge units. Missing/unsupported units are not guessed. Unlike dimensions cannot pass a numerical comparison. Sale stock supports explicit item/unit/piece aliases only; kg/sets/bags are not silently converted into item counts.

Native donated resources reuse `app.donation_match`, exact category/unit, actual active free quantity, account/organization eligibility, condition and product terms. Handover compatibility remains review-required. Marketplace-specific mandatory specifications with no authoritative native-resource mapping make a native suggestion unconfirmed and suppress its notification. Existing manual `review_notes` are preserved during reevaluation.

## Lifecycle, concurrency and notifications

A hosted ASP.NET background worker evaluates automatically at startup and each minute, including publication, relevant need/listing changes, availability and closures. POST refresh provides immediate explicit reevaluation. A transaction-level advisory lock prevents overlapping evaluators; a concurrent refresh returns 409 and can be retried. Each successful full evaluation and its notices commit atomically. Exceeding bounded datasets aborts the evaluation, rather than publishing truncated matching/analytics.

`haven_listing_opportunity` has one persistent row per exact need and marketplace listing, current active/eligible-or-unconfirmed state, score/evidence and seller decision. Stale rows deactivate rather than disappearing from history. The fingerprint normalizes meaningful need/product/specification values, ignores ordering/no-restriction controls and excludes estimates, stock quantity and generic version increments. A declined unchanged opportunity retains its decision, even across inactivity/reactivation, without repeated notices. A materially changed fingerprint resets the opportunity to undecided; the seller can review new evidence.

Only eligible owners receive the existing shared `NotificationEndpoints.Add` notice, mode `haven`, with exact opportunity ID and need/listing evidence. Persistent recipient/dedupe-key uniqueness prevents retry duplicates. Unconfirmed rows never send an eligibility notice. Interested and declined are opportunity preferences, not pledges or reservations. Old notices remain historical links; the current matching page hides inactive opportunities. Reevaluation is eventually consistent within the worker's minute interval; an immediate refresh is available. A missing or older-than-two-minute successful evaluation returns 503, not empty success. FastAPI failure likewise retains chart structures and reports unavailable.

Native donated-resource opportunities use the original exact need/resource uniqueness and the same shared notice producer, with a content fingerprint. They preserve human review notes and never execute allocation. Native donor choice/claim decisions remain the later claim workflow; this group does not invent contribution decisions on those records.

## Persistence, migrations and security

Applied additive migrations, with exact reviewed copies in `docs/database/migrations/` and canonical matching hosted versions:

- `20261218105503_haven_marketplace_requirements_matching`: nullable need JSON, bounded object constraint, allocation guard for requirement edits; private listing opportunity table, FKs/checks/unique/active indexes and runtime-only RLS; in-app HAVEN opportunity notice type.
- `20261218105846_haven_native_matching_lifecycle`: active/evaluated timestamp and active index on existing native `donation_match`; preserves original identities and review history.
- `20261218110230_haven_matching_evaluation_state`: private successful-evaluation timestamp, distinguishing unavailable/stale from zero matches.

Original Group 1 and Group 2 migrations are retained and not replayed. No default ACL, login membership, restricted-role broadening, browser business-table grant or Storage policy change. New table defaults are explicitly revoked before narrow runtime grants. Browser and direct analytics roles have no new business-table privileges. Opportunity RLS scopes participants; mutation requires server-owned matching context after explicit actor/operation checks. Need writes retain current ownership/completion/suspension/version and allocation constraints. HTTP requests cannot select another organization or write receipts, scores, seller IDs or evidence. No private organization documents, addresses or seller contacts are copied into opportunities or analytics.

The listing-opportunity table is separate because `donation_match.resource_id` is a mandatory FK to an actual donated resource. Sale inventory is never fabricated as a donation resource. A single state row is operational evaluation health, not a smoke-test record.

## API and pages

- Existing need create/edit/detail/options endpoints retain their contracts and add independent requirements/real attribute metadata.
- GET `/api/haven/matching?role=organization|seller&needId={optional}`: current authorized opportunities and native suggestions. Organization mode requires its completed active profile; seller mode requires an active account and returns only its own listing/resource opportunities.
- POST `/api/haven/matching/refresh`: authenticated bounded idempotent reevaluation; 409 if another evaluator holds the lock.
- POST `/api/haven/matching/{id}/decision`: seller-only interested/declined against the exact fingerprint; no donation operation.
- GET `/api/haven/matching/analytics?needId={optional}` → internal POST `/v1/haven/matching-analysis`: authorized persisted source → Python analysis.
- Manual UI: `/donations/needs/new`, `/dashboard/donations/needs/{id}/edit`, `/dashboard/donations/needs/{id}`, public `/donations/needs/{id}`, `/dashboard/donations/matching`, seller `/dashboard/donations/matching?role=seller`, original `/dashboard/donations` and `/dashboard/donations/profile`.

## Data Science and academic traceability

The full HAVEN section and actual DOCX tables were inspected, including DON-11 B.1, DON-12 B.2 and DON-07 B.5. Existing DON-07 completion/duration/progress and four Group 1 DON-12 charts plus Group 2 summaries are preserved. DON-12 unmatched retains its stricter reviewed native donated-resource meaning (now excluding inactive suggestions); DON-11 potential commercial matches are separately labelled, not donated supply. DON-11 now supplies all specified measures and visualizations from authorized persisted records:

- Actual donation supply and outstanding demand by compatible reporting category/unit; supply-demand gap, unmet percentage, supply coverage ratio and unmatched-need count.
- Separate potential TROVE/RELAY supply/coverage, eligible/unconfirmed listing counts, matching score distribution, specified-attribute evidence coverage, and independent estimated funding scenarios.
- Grouped supply-versus-demand bars (potential sale stock separately labelled), urgency-category heatmap, unmatched-needs bars, locality-category unmatched-need heatmap and compatible-unit locality supply-gap table, marketplace bars, score histogram, attribute coverage and urgency bars; analytical table with gap/coverage/unmet measures and funding scenario list.
- Stable need/resource/opportunity deduplication; underlying item stock pools counted once per compatible cohort. A pool relevant to several needs is not promised to each. Quantities and categories never become one cross-unit funding/donation total. Missing/invalid quantities are counted as data-quality limitations, not replaced with zero. Zero denominators return null. Missing locality cells are excluded. No predictive model, causal inference, donation-conversion or fulfilment claim is fabricated.

Conversion needs actual BE-DON-07 contributions; allocation and physically received quantities need their existing authoritative allocation/handover producers. These are explicit later dependencies, not fictitious matching conversions. Matching stock is never passed off as donated supply. This implements the applicable DON-11 DS requirements within BE-DON-06, without claiming later DON-02/DON-09/DS-05 pages complete.

DSA: C# hash sets/dictionaries for token coverage, hierarchy sets and definition membership; finite comparisons; expected O(token count + specified checks × candidate evidence) per candidate. SQL candidates are filtered by actual marketplace/category descendants, eligibility and stock. A complete bounded run is approximately O(needs × eligible category candidates × selected checks) plus DB query work; sorting results is O(matches log matches), query-plan dependent. Python Pandas grouping/deduplication and NumPy histograms are descriptive, expected linear/hash grouping work. Dataset caps: 1,000 active needs, 10,000 per selected candidate cohort/resource cohort and returned opportunity scope. Larger datasets fail unavailable and require pagination/work-queue design before increasing scope.

Database Systems: FK identities, narrow grants/RLS, JSON/check/unique constraints, atomic evaluation+notification transactions, allocation guards, active indexes and advisory concurrency. Software Engineering: approved group/page traceability, typed boundaries, testable pure rules, bounded integration fixtures and explicit dependencies. Networks: authenticated browser REST → ASP.NET → PostgreSQL/private Storage and internal FastAPI, existing timeout/error/rate controls; local HTTP is development only. Security: server-derived actors, current account/organization/seller restrictions, public metadata whitelist, no browser secrets, no automatic purchase/donation.

## Final evidence, inventory document and cleanup

Final run results, exact external Word path, changed-file inventory and service postflight follow below after acceptance completes.

### Executed verification — final source, 2026-12-18

| Check | Result and practical scope |
| --- | --- |
| ASP.NET Core | Final `dotnet build ... --no-restore --output .tmp/haven-matching-complete` passed, zero warnings/errors |
| Frontend | Typecheck, lint and production build passed; 106 static pages. Lint has four pre-existing warnings. Existing multiple-lockfile/root warning retained; no dependency/config rewrite |
| Python | **156 tests passed**, existing Starlette/httpx deprecation only on final run |
| Matching rules | **41 checks passed**: min/max/exact/accepted values, binary/compatible units, missing/contradictory/variant/array evidence, synonyms, model-only titles, accessory/unrelated rejection, partial quantity, exact weights, N/A renormalization, optional preferences, estimate versus cap, deterministic score and financial examples |
| Matching database | **12 restricted-runtime assertions passed, rolled back**: participant RLS, worker-only writes, no browser/analytics/delete grant, conservative native resource compatibility, no unconfirmed notice and stale incompatible units |
| Actual matching HTTP | **23 checks passed**: independent saved references, invalid cross-mode category/attribute rejection, owner isolation, 8+7 partial stock, failing/unrelated exclusion, unknown RAM, exact linked notice, repeat deduplication, seller-only decision/retained decline, no renotification, actual FastAPI estimates, independent editing and pause/reactivation |
| Listing/need lifecycle | **10 additional checks passed**: deactivation removes stale opportunity; restoration retains identity/interest/one notice; closure hides organization/seller opportunities while retaining historical detail/progress and zero receipts |
| Matching browser | **8 acceptance sections passed** on final served build: actual taxonomy/dependency/reset, 42,000/24,500 alternative estimates, saved/edited/refreshed controls, populated eligible/unconfirmed cards and numerical charts; authoring and matching at 1440/1024/768/390 with no document overflow. Screenshots inspected |
| Matching analytical states | Genuine zero-active-needs organization retains six chart structures/two heatmaps, without a service error. Actual stopped-FastAPI test retains six axes/two heatmaps with explicit unavailable, not false zero |
| Group 1 | 25 profile rules, 8 restricted-login RLS assertions and all **11 original populated SQL→FastAPI numerical assertions** passed. Original four-chart actual outage passed |
| Group 2 | 70 need rules, **15 restricted-login history/quantity/authorization/allocation assertions** and existing **62 live API/private-Storage checks** passed. Full original browser flow passed after adapting only independent-category controls and rate pacing: creation/publication/refresh/edit/private bytes/public metadata exclusion, six original management charts, three pages/four widths, no page errors |
| FORGE/shared | Existing execution/publisher/lifecycle/price rules, role navigation, controlled notification integration (including 22 store/bell cases), 360 navbar/context render cases, feedback/download/analytics contract regressions passed |
| Payments | Existing **11 explicit `--adapter-only` simulated transport checks passed**. No provider payment/refund, new payment subject or financial transfer was initiated |
| RELAY | Existing BE-RUS-10 browser smoke passed all four pages at 1920/1440/1024/768/390 on isolated retry. It verifies responsive page behavior, not every public-data result or full commerce |
| Final cross-platform reads | **18 post-cleanup authenticated/anonymous/health checks passed**: shared auth/notifications, TROVE/RELAY carts/orders, RELAY offers/reservations/owned listings, FORGE tasks/proposals, two anonymous notice denials and web/API/database/analytics health |
| Static/Git | No conflict markers; `git diff --check` passed; no staged files; generated `next-env.d.ts` restored. Git operations remained read-only |

Test-attempt qualifications: early overly exact selectors/optional-null expectations were corrected without weakening product assertions. An expected worker advisory-lock 409 receives bounded retry in the harness. Parallel suites hit the unchanged shared 60-request/minute policy; complete Group 2 and RELAY browser passes were rerun separately with pacing. The original numerical test assumes no other active needs on its test organization; two temporary browser needs were paused before rerunning its unchanged eleven assertions. No genuine profile or need was paused. Tests sharing fixture manifests must run sequentially; final cleanup reconciled all exact labelled rows, including browser retry fixtures.

Transient hosted PostgreSQL connection/SSL cancellation errors were observed on existing shared/public RELAY reads during acceptance, as well as rate-limit load failures. Final isolated responsive smoke and post-cleanup bounded reads/database health passed. These observations are retained as an operational limitation, not hidden by a claim of complete cross-marketplace end-to-end acceptance. No source marketplace connection/authentication policy was changed. An initial wrong-mode payment-test invocation failed before its database connection opened; only the explicit simulation-only mode was accepted and rerun. No payment test record or provider payment was created. NU1900 vulnerability-feed access warnings occurred on test-project builds; final API compile passed cleanly. No package version was changed.

### Hosted postflight and exact fixture cleanup

All six Group 1/2/matching migration versions are present in hosted history; the three new matching canonical files match their reviewed SQL. Original Group 1 migration is unchanged from HEAD; earlier uncommitted Group 2 migration files were preserved. Advisor still reports only the same three pre-existing items: promotion-function search_path, pg_trgm in public, leaked-password protection disabled. New private tables have zero grants to browser/direct analytics roles.

Exact random-labelled fixture prefix: `HAVEN G2 acceptance e4251f66c9`. The guarded cleanup took the same matching advisory lock and refused unexpected commerce, cart, review, saved-item, negotiation, reservation, transition, allocation, claim, handover, verification, media or external identity dependencies. Three exact private objects were deleted through server-only Storage and absence verified first. Then six temporary needs/history/document rows, their opportunities/two matching notices, five controlled listings and five items/attribute rows, and two temporary organization profiles/memberships/organizations were removed. The original accounts/credentials were retained.

Postflight: **0 needs, 0 need events/documents, 0 donated resources/native matches/listing opportunities/matching notices/need objects; 1 genuine organization profile, 40 original TROVE listings and 14 original RELAY listings**. The operational successful-evaluation state row is retained. A fresh read-only inventory after cleanup confirms every captured original listing value is identical to the pre-test snapshot; only the capture timestamp changed. No genuine listing/profile, payment record or original private-document bucket was modified by fixture cleanup.

### Real-listing Word reference

Created exactly outside this repository:

`F:\CONFLUMIX-DEMO\HAVEN_REAL_LISTING_MATCHING_TEST_REFERENCE.docx`

Fresh authorized read-only capture: `2026-12-18T12:01:05.505097Z`. Contains all **54** current existing listings in separate TROVE/RELAY sections, exact descriptions/identifiers/attributes/custom attributes/prices/quantities/statuses, configured hierarchy/definition summary, public locations, direct frontend URLs, exact matching formulas, conditional useful real-data cases and genuine coverage gaps. Twenty-three existing listings contain custom-attribute evidence; none uses a custom category in this capture. Inactive/sample-labelled records are identified as stored records and useful negative cases. No contacts, credentials or payment data are included; email/contact-pattern scan returned none in captured titles/descriptions.

The standard-library OOXML generator adds no dependency. ZIP integrity, all XML/relationship parts, and all 54 exact identifiers/titles/description lines passed validation. Size 41,185 bytes; SHA256 `c48e97f8acde03faa75de01c18f6d5100af2b3f400f1abe607bd869f4c13ed49`. The document is a manual reference, not proof of full eligibility or a repository artifact. No real listing was edited for it.

### Final status, limits and services

Approved BE-DON-02 refinements and **BE-DON-06** are complete for the stated scope. No remaining HAVEN implementation blocker. There is no AI/ML model or automated purchase/donation. Contribution conversion, allocation execution and physically received quantities remain dependent on their actual later records. Legacy needs need explicit marketplace requirements before commercial matching; no inferred cross-mode IDs. Unresolved nested custom-category mappings are conservatively excluded; actual snapshot contains no such listings. Minute reevaluation, two-minute stale-state rejection and documented dataset bounds remain practical semester-scale limits. General shared/provider/network reliability and full payment/fulfilment acceptance are not claimed by bounded regression.

All task-owned services were healthy in final post-cleanup verification. Task-owned listeners were web PID 13144/3000, API PID 14672/5000 and analytics PID 9240/8000. All were stopped through their own console sessions. Final TCP probes show **3000, 5000 and 8000 free**. No unrelated process was terminated. All source/document changes remain unstaged and uncommitted for lead review.

### Changed-file inventory and preserved work

Current-task implementation principally changes/adds HAVEN need/matching API and rules/source/worker/validation modules, HAVEN authoring/detail/matching/shell/service/CSS and the existing DON-11 adapter, Python matching analysis/DON-12 definition/source, three additive migrations and reviewed copies, matching/rule/security/live/browser/document-generation tests, and the synchronized documentation listed below. Original marketplace/payment endpoints are untouched. The full worktree inventory includes the already uncommitted Group 2 implementation preserved at task start; it must not be mistaken for discarded/recreated work.

- `AGENTS.md`
- `apps/api/HavenAnalyticsSource.cs`
- `apps/api/HavenMatchingEndpoints.cs`
- `apps/api/HavenMatchingRules.cs`
- `apps/api/HavenMatchingService.cs`
- `apps/api/HavenMatchingSource.cs`
- `apps/api/HavenNativeMatching.cs`
- `apps/api/HavenNeedEndpoints.cs`
- `apps/api/HavenNeedRules.cs`
- `apps/api/HavenOrganizationEndpoints.cs`
- `apps/api/HavenRequirementValidation.cs`
- `apps/api/Program.cs`
- `apps/web/src/app/dashboard/donations/matching/page.tsx`
- `apps/web/src/app/dashboard/donations/needs/[needId]/edit/page.tsx`
- `apps/web/src/app/dashboard/donations/needs/[needId]/page.tsx`
- `apps/web/src/app/dashboard/donations/needs/page.tsx`
- `apps/web/src/app/donations/needs/[needId]/page.tsx`
- `apps/web/src/app/donations/needs/new/page.tsx`
- `apps/web/src/app/donations/needs/page.tsx`
- `apps/web/src/components/donations/donation-landing.tsx`
- `apps/web/src/components/donations/haven-marketplace-requirements.tsx`
- `apps/web/src/components/donations/haven-matching.tsx`
- `apps/web/src/components/donations/haven-need-form.tsx`
- `apps/web/src/components/donations/haven-needs.css`
- `apps/web/src/components/donations/haven-needs.tsx`
- `apps/web/src/components/donations/organization-analytics.tsx`
- `apps/web/src/components/donations/organization-shell.tsx`
- `apps/web/src/components/donations/organization-studio.tsx`
- `apps/web/src/services/haven-matching.ts`
- `apps/web/src/services/haven-needs.ts`
- `apps/web/src/services/haven-organization.ts`
- `apps/web/src/services/shared-navigation.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/DEVELOPMENT.md`
- `docs/DSA_IMPLEMENTATION.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/ANALYTICS_DATA_DESIGN.md`
- `docs/database/BE_DON_02_VERIFICATION.md`
- `docs/database/BE_DON_06_VERIFICATION.md`
- `docs/database/ENTITY_INVENTORY.md`
- `docs/database/HAVEN_GROUP_02_PREFLIGHT.md`
- `docs/database/MIGRATION_PLAN.md`
- `docs/database/RELATIONSHIPS.md`
- `docs/database/SECURITY_AND_RLS.md`
- `docs/database/TABLE_SPECIFICATION.md`
- `docs/database/migrations/BE_DON_02_PUBLIC_ELIGIBILITY.sql`
- `docs/database/migrations/BE_DON_02_REVIEWED.sql`
- `docs/database/migrations/BE_DON_06_EVALUATION_STATE.sql`
- `docs/database/migrations/BE_DON_06_NATIVE_RESOURCES.sql`
- `docs/database/migrations/BE_DON_06_REVIEWED.sql`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/requirements/PRD.md`
- `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`
- `docs/structure.md`
- `services/analytics/src/haven.py`
- `services/analytics/src/haven_matching.py`
- `services/analytics/src/haven_needs.py`
- `services/analytics/src/main.py`
- `services/analytics/tests/test_haven_matching.py`
- `services/analytics/tests/test_haven_needs.py`
- `supabase/migrations/20261218080814_haven_need_publication_management.sql`
- `supabase/migrations/20261218082939_haven_need_public_eligibility.sql`
- `supabase/migrations/20261218105503_haven_marketplace_requirements_matching.sql`
- `supabase/migrations/20261218105846_haven_native_matching_lifecycle.sql`
- `supabase/migrations/20261218110230_haven_matching_evaluation_state.sql`
- `tests/backend/HavenNeedRules.Tests/DatabaseChecks.cs`
- `tests/backend/HavenNeedRules.Tests/HavenNeedRules.Tests.csproj`
- `tests/backend/HavenNeedRules.Tests/MatchingChecks.cs`
- `tests/backend/HavenNeedRules.Tests/MatchingDatabaseChecks.cs`
- `tests/backend/HavenNeedRules.Tests/Program.cs`
- `tests/backend/HavenNeedRules.Tests/StorageCleanup.cs`
- `tests/backend/HavenProfileRules.Tests/HavenAnalyticsDatabaseChecks.cs`
- `tests/backend/HavenProfileRules.Tests/HavenDatabaseChecks.cs`
- `tests/frontend/haven-matching-live.mjs`
- `tests/frontend/haven-matching-states.mjs`
- `tests/frontend/haven-needs-live.mjs`
- `tests/frontend/haven-needs-review.mjs`
- `tests/frontend/haven-needs-states.mjs`
- `tests/frontend/haven-organization-live.mjs`
- `tests/integration/haven-listing-reference.py`
- `tests/integration/haven-matching-boundaries.py`
- `tests/integration/haven-matching-live.py`
- `tests/integration/haven-needs-boundaries.py`
- `tests/integration/haven-needs-live.py`
- `tests/integration/haven-needs-progress.py`
- `tests/integration/haven-platform-readonly.py`
- `workflow.md`
