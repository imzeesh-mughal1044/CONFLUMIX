# FORGE–HAVEN contribution refinement — 2026-12-19

## Scope and initial gaps

Task 3 completes independent publisher and solver financial support. BE-DON-09/10, physical receipt, actual disbursement and solver settlement remain outside this task. The preceding merge was finalized by the lead before implementation; initial inspection showed a clean feature branch and no merge in progress. Subsequent work uses file inspection/editing only, without Git operations.

Previously the generic contributor screen exposed financial primitives but lacked a suitable FORGE activity picker, role-specific procedures, searchable needs, compensation summary, detailed financial history and dedicated descriptive analytics. Recipient financial snapshots also needed to exclude private FORGE assignment/compensation information. Existing approved SQL already supplied both policies, completed-assignment eligibility, immutable financial records and the shared HAVEN payment subject; no migration is necessary or applied.

## Reused contracts and boundaries

- Existing FORGE Studio layout/sidebar and participant-authorized workroom, task completion and compensation payment panel.
- Existing HAVEN financial preview/digest/confirmation, private financial table, policy table, scoped history, cancellation and Safepay checkout/verification/reconciliation.
- Existing shared Safepay transport, signature/webhook receiver, worker, payment/attempt tables and trusted payment-return adapter. None of those engines or credentials changes.
- Existing notifications, deterministic recipient/dedupe keys, recipient-authorized historical destination resolution, shared authentication and account-change remount boundary.
- Existing public need discovery, categories/localities and organization eligibility. Keyword discovery now also searches the organization name through its existing parameterized search contract.
- Existing Python/FastAPI/Pandas/NumPy and FORGE chart component; the optional line-series legend property preserves every existing default.

No merchandise donation, stock allocation, sponsorship participation, artificial order, payout, wallet, escrow or task-to-product matching is introduced into FORGE. TROVE, professional/community RELAY and shared payment semantics remain independent.

## Routes and procedures

Frontend: `/dashboard/tasks/publisher/haven` and `/dashboard/tasks/solver/haven`, inside their existing studios. Sections are Overview, the applicable Publisher/Solver Contributions, Direct Monetary Contributions, Contribution History and Contribution Analytics. Existing workroom payment panels link an eligible actual participant to the correct role and assignment.

New authenticated reads:

- `GET /api/haven/forge/{publisher|solver}/activity`
- `GET /api/haven/forge/{publisher|solver}/analytics`

Fixed aliases reuse the existing contribution handlers:
`/api/haven/forge/{publisher|solver}/contributions`, with `financial/options`, `financial`, `financial/preview`, `financial/{id}`, and authorized `financial/{id}/{checkout|verify|cancel-intent}`. Existing general/TROVE/RELAY routes remain. Fixed aliases reject contradictory query/body workspaces and reject physical/sponsorship input. Domain validation independently verifies FORGE workspace/mechanism even through the general API.

Publisher procedure: select an owner-confirmed completed assignment, inspect authoritative compensation and task-payment state, search/select an eligible published need, choose 0 or 1–5% with at most two decimals (suggested 4%, initial value 0), review server summary, explicitly authorize an unpaid intent, then independently open existing Safepay checkout in history. Compensation is unchanged. PKR5,000 at 4% yields PKR200 support and PKR5,200 combined commitment across two separate payment subjects. Checkout shown here pays only PKR200.

Solver procedure: use the same independent sequence for an actual selected solver's completed assignment; suggested 3%, initial 0, permitted 1–5%. PKR5,000 at 3% yields PKR150 support. The reference is agreed compensation, not evidence of received income; there is no automatic deduction. Both procedures accept a genuine completed assignment without inventing settlement or changing its original payment.

Direct monetary procedure: choose a published need and a positive two-decimal PKR amount, inspect and explicitly confirm the server quote, then use the same separate checkout/history. Its immutable snapshot records the originating FORGE role; untagged historical donor money is not relabelled as FORGE activity. Direct money has no fabricated assignment/basis/percentage.

Need selection supports title/organization search, category hierarchy, locality and urgency, with genuine identity/verification information, selected need description and public detail link. Eligibility and the prohibition on self-recipient contributions are checked again at preview/confirmation and payment initiation. Category/search loading and service failures have recovery controls. Retry clears the old failure while reloading; analytical refresh also exposes its loading state.

## Financial, isolation and privacy guarantees

The approved SQL basis function requires both assignment and task completed, PKR compensation, actual owner/solver participation, and a completion confirmed by the assignment owner. Rejected/unselected proposals, incomplete work, another account's assignments and fabricated source IDs do not qualify. An actual historical assignment preserves participant history access if later profile edits make onboarding incomplete; otherwise the applicable complete FORGE profile is required.

Amounts use C# decimal/BIGINT minor units and half-away-from-zero rounding. A quote digest covers authoritative reference, need, role, rate/version, amount and terms. Changed unsaved financial details require a new authoritative preview and explicit confirmation. Zero can be previewed but cannot create a payable intent. The actor row lock and unique actor/request key serialize duplicate confirmation. Replaying a previously saved key/digest returns its original record; it does not amend that financial subject.

The shared HAVEN payment row/attempt gate prevents duplicate payable subjects and tracker setup. Redirect parameters never prove payment. Reporter amount/currency/tracker reconciliation remains authoritative, confirmed state cannot downgrade, and repeated verification does not duplicate notices. Failed/cancelled HAVEN support never changes task compensation or its payment. Charges unavailable from an authoritative provider quote are described as unrecorded, not fabricated.

Contributor retrieval combines participant RLS and explicit contributor/marketplace/role predicates, including role-tagged direct money. Organization retrieval retains only its own needs/incoming records. FORGE recipient projections remove source/assignment IDs, compensation basis, percentage, task object, private workroom path and contributor snapshot identifiers; recipients retain role, mechanism, genuine need/organization, contribution amount/status/dates. Existing digest/client-request data remain private. Financial support never reserves physical quantity or marks a need received.

Contributor payment/notification returns resolve to `/dashboard/tasks/{role}/haven?tab=history&contributionId={id}#contribution-{id}`. Recipient notices resolve to `/dashboard/donations/contributions`. Shared `/account/donations/contributions?verifyPayment={id}` first reads the participant-authorized record and resolves an allowlisted destination. Seen/read storage and older notifications are unchanged.

## DSA, database, networks and Data Science traceability

BE-DON-07/08 and DON-03/07/08/09/12 financial contribution requirements are combined with applicable FORGE TSM-07/08/09 references. DON-12/B2/B6 and DS-05 descriptive contribution/payment analysis reuse authorized persisted observations; no new physical impact/fulfillment metric or predictive model is claimed. Task/payment analytics retain their earlier definitions.

Role lookup joins existing indexed task ownership (`uq_task_owner_slug`) or proposal solver (`idx_proposal_solver`) to unique assignment task/proposal keys, while independently checking assignment participant and approved eligibility. Financial reads reuse the leading contributor key and recipient indexes; notices reuse recipient/time/mode and unique dedupe indexes. Index availability was inspected on hosted PostgreSQL; optimizer choice on a small dataset is not claimed as a performance benchmark. No index migration is needed.

Retrieval is bounded at 1,000 observations and fails honestly beyond that bound rather than silently truncating totals. SQL filtering precedes transfer; sorting is generally O(k log k), plan dependent. Browser history uses linear search/filter, stable date ordering and pages of ten within the authorized bounded cohort. Needs use existing server paging (24), parameterized ILIKE search and recursive category traversal. Python uses hash deduplication/set intersections (expected O(k)), Pandas UTC Monday-week aggregation, NumPy mean, and sorted categorical/time output. Work stays semester-sized.

Python reports confirmed Sandbox count/value, distinct supported needs, confirmed percentage mean/sample count, payment states, mechanism distribution, applicable role distribution and weekly confirmed PKR. Conversion is distinct currently eligible assignments with a confirmed role-percentage contribution divided by current eligible assignments; direct money is excluded. Missing denominator/percentage evidence is null, not fabricated zero. Role isolation deliberately means each studio shows only its current role. Confirmation time is the earliest persisted confirmed attempt verification time, falling back to the immutable confirmed record update time for historical records.

Authenticated browser → HTTPS-capable existing REST API → restricted PostgreSQL supplies private records to the server-only Python gateway; React renders the returned charts. Empty data retains axes/labels/text alternatives; failure/loading is explicitly distinguished from zero. No browser database grant, hosted schema, default privilege or Storage policy changes.

## UI/UX acceptance

The installed UI/UX Pro Max skill, its professional rules/form accessibility searches and `docs/UI/UX_brief.md` were used alongside existing FORGE and TROVE/RELAY contributor interfaces. The design retains official branding, existing teal/white/gray tokens, the established sidebar, 16px body/13px metadata, 44px controls, restrained borders/radii, labelled inputs, native modal focus/Escape, explicit unselected consent, responsive cards and visible keyboard focus. No dependency/design-system replacement.

Visual inspection found and corrected source encoding/garbled punctuation, analytical failure labels that could resemble zero evidence, missing filter-option recovery, stacked history filters and retry retaining stale error presentation. Scoped CSS keeps the existing global theme. Browser evidence lives under `.tmp/forge-haven/`; controlled visual states are labelled fixtures and never establish persisted payment/impact evidence. Real eligible activity and real financial previews are also checked.

## Verification

| Check | Result and scope |
|---|---|
| ASP.NET Core build | Passed, zero warnings/errors; final build includes historical recipient-role fallback. |
| Frontend typecheck | Passed. |
| Frontend lint | Passed with the same four existing warnings (account reviews, resource preview, seller dashboard, listing management); no new warnings. |
| Frontend production build | Passed, 118 pages. Existing workspace-lockfile warning remains. An installed Next security-upgrade nudge interrupted one earlier completed build; retry passed. No dependency upgrade or Git/worktree operation was performed. |
| Python analytics | 180 passed, including five new FORGE tests; existing Starlette/httpx deprecation and pytest-cache permission warnings remain. |
| Contribution policy | 63 assertions passed, including exact PKR5,000 publisher4%/solver3% examples and unchanged compensation. |
| Shared fake-provider contracts | 21 passed, all provider HTTP intercepted. |
| Workspace predicates/routes | 36 passed, including read-only PostgreSQL classification. |
| Shared account | 27 contract checks passed. The existing read-all notification integration executable was not run against genuine history: it explicitly acknowledges existing demo unread records, contrary to this task's preservation boundary. |
| FORGE lifecycle | Participant/lifecycle/safe-link matrix and feedback/storage boundaries passed. |
| TROVE/RELAY | All three restricted-runtime rollback suites passed: TROVE participation/physical/sponsored financial invariants; professional/community RELAY physical allocation/release; RELAY participation/history/consent. All those SQL fixtures rolled back. |
| Authenticated API | Initial two-account matrix passed all 32 checks, including actual completed compensation, Python gateway, role/marketplace/source tampering, monetary-only aliases and preserved orders/notifications. Later final-build repeat attempts hit intermittent hosted 503/TCP/authentication/read timeouts; these are not counted as successful reruns. Final-build actual activity and public organization-name discovery were also read successfully. |
| Persistence/concurrency | Bounded genuine handlers exercised four concurrent confirmations, four concurrent fake checkouts, single subject/attempt, exact amount, repeated reporter confirmation, downgrade/repayment rejection, mismatch reconciliation, direct intent cancellation and trusted role return. The scenario run reached its final readback before a hosted connection timeout. A separate recovered audit passed all four participant/single-attempt/notification/unchanged-task checks. A further clean full rerun was blocked in its first participant read before creating records; no uninterrupted full-suite pass is claimed. |
| Recipient/privacy/database guards | 29 checks passed: real recipient narrow projection, both role/cohort predicates versus TROVE/RELAY/donor, correct deduplicated contributor/recipient notice destinations, and rollback-only rejection of amount/basis/percentage/source/state mutation. Four read-only historical mechanism/workspace fallback examples also returned the correct publisher/solver role. |
| Frontend structural regressions | FORGE role/lifecycle/feedback, 360 shared-navbar cases, six Studio active/query contexts, shared navigation account-generation isolation and 22 notification consumer assertions passed using controlled fixtures. These do not substitute for browser/persistence acceptance. |
| Browser | Passed across authenticated role runs: publisher main 77 checks plus organization 9; solver full 85. The full visual matrix covered 150 responsive captures across 1920/1440/1024/768/390px with no overflow or runtime errors. Actual sign-in, authorized activity, real needs, quote previews and workroom links were exercised; populated financial/analytical/recipient and recovery states used explicitly controlled fixtures. Final older-history deep-link check passed 19 assertions across both actual accounts, adding ten responsive captures with no business writes. |
| Conflict/encoding inspection | No unresolved conflict markers across source/tests/docs. All new/changed implementation source is valid UTF-8; older unrelated Windows-encoded files were preserved. The edited DSA document was normalized without changing its text. No Git diff/staging operation was used. |

Temporary financial fixtures were recorded before confirmation, strictly identified by actor/request/source/need/amount and fake-provider tracker-prefix guards, and removed through exact approved MCP cleanup. Post-cleanup counts were zero financial intents, attempts and related notifications. All six published demo needs remained; the retained acceptance assignment still has agreed PKR100, completed status and no compensation payment. A later unsuccessful repeat failed before fixture creation. No genuine payment/refund/provider session was initiated, no task/need/listing was amended, and no migration or grant/policy change was performed.

The remaining integration risk is intermittent hosted database transport from the local runtime (Npgsql connection/authentication/read timeouts and resulting API 503). This also appears in existing shared profile/background-worker reads. Successful health probes do not establish uninterrupted availability. No shared connection/auth/payment infrastructure was changed to conceal that failure; any essential shared-source remediation must be coordinated with Faria. Genuine Sandbox card/webhook acceptance is intentionally deferred to the lead's final manual test.

## Changed file inventory

API: `HavenForgeEndpoints.cs` (new); `Program.cs`, `HavenPhysicalContributionEndpoints.cs`, `HavenScopedContributionFilter.cs`, `HavenFinancialEndpoints.cs`, `HavenContributionHistory.cs`, `HavenNotificationDestinations.cs`, `HavenNeedEndpoints.cs`.

Web: publisher/solver HAVEN page adapters; new `services/haven-forge.ts`, `donations/forge-haven-workspace.tsx`, `forge-haven-form.tsx`, `forge-haven.css`; existing `services/haven-contributions.ts`, `donations/haven-contribution-activity.tsx`, `tasks/forge-workspace.tsx`, `forge-count-chart.tsx`, `task-payment-panel.tsx`, `task-workroom-page.tsx`.

Analytics: new `src/haven_forge.py`, its registration in `src/main.py`, and `tests/test_haven_forge.py`. Acceptance: `tests/backend/HavenContributionRules.Tests/Program.cs` (exact solver example), `tests/backend/ForgeHavenChecks`, `ForgeHavenPrivacyChecks`, `tests/integration/haven-forge-readonly.py`, `tests/frontend/haven-forge-refinement.mjs`. Documentation: this report and linked structure/flow/security/DSA/Data Science/BE-DON-07/08/workflow updates. No existing migration is edited or replayed.

## Manual acceptance

1. Use the approved primary publisher and secondary solver accounts from existing secure local configuration. Open the corresponding FORGE Studio → HAVEN Contributions; organization registration is unnecessary.
2. Use retained task `76594c09-7e9a-40fb-ac44-d9ac8a151c7b`, assignment `f1113c55-f5ee-4173-baa4-101195d6df46`, owner-confirmed PKR100. Its original compensation payment remains unstarted. Alternatively use another genuinely eligible assignment owned by the signed-in role.
3. Search `[HAVEN-DEMO-01]` through `[HAVEN-DEMO-06]`, reusing the six needs in `F:/CONFLUMIX-DEMO/haven/HAVEN_TESTING_REFERENCE.md`; create no duplicate needs. Select the recipient and inspect its public details. The receiving organization is independent from both acceptance participants.
4. Review 0% (no intent/payment), then publisher4% or solver3%. Check PKR4/PKR3 respectively, unchanged PKR100 compensation, explicit consent and separate checkout. Verify direct PKR12.34 independently if desired.
5. Explicit intent confirmation is a real record. **Only the lead's later manual provider acceptance should submit a genuine Sandbox test-card transaction.** Automated tests use fake transport. Return to history and request authoritative verification; inspect its persisted amount, status and history. No redirect alone confirms payment or real payout.
6. Sign in as the receiving organization and inspect its incoming contributions. Confirm FORGE role/need/amount/status, no private task/assignment/compensation details, and unchanged physical need quantities.
7. Check both studios, unrelated TROVE/RELAY workspaces and notifications: only the appropriate actor/role records and destinations appear. Check analytics after a verified observation, distinguishing Sandbox confirmation from actual disbursement.

Limitations: combined compensation/support checkout, solver settlement, real charity payout, refunds beyond existing shared support, and physical receipt/impact are not implemented here. The existing bounded dataset limit and transient hosted connection/service failures are reported explicitly. Genuine provider/card/webhook acceptance remains the lead's separate final HAVEN manual test as requested.

## Final acceptance snapshot — 2026-12-19

Final source passed frontend typecheck, lint (zero errors, four pre-existing warnings) and production build (118 pages). Notification/payment-return links now prefilter the authorized FORGE history before pagination, so a referenced record older than the first ten entries is visible; same-tab record changes remount the history focus. The final two-account browser check passed all 19 assertions and screenshots were visually inspected at mobile and desktop widths. Browser checks attempted no business mutation or payment initiation. Earlier full responsive evidence remains under `.tmp/forge-haven/`; controlled visual fixtures are not persisted transactions.

Services remain available for manual acceptance: web port3000 PID17204, API port5000 PID12068 and analytics port8000 PID13896. Final frontend root, API health, API database health and analytics health probes all returned HTTP200. A final source/tests/docs marker scan found no unresolved merge markers. The earlier intermittent hosted transport failures still prevent claiming an uninterrupted clean full live integration rerun; successful final health checks do not erase that limitation. No migration, genuine payment, dependency change or Git write was performed.
