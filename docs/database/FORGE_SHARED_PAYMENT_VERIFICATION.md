# FORGE shared Safepay Sandbox payment verification

Implementation date: 2026-12-17. Current source and this dated supplement supersede historical “no payment is processed” descriptions for FORGE. Sandbox only; no escrow, wallet, refund, payout or production settlement.

## Findings and implementation

Faria's earlier payment configuration/code was absent from the integrated source and hosted schema. Existing assignment, compensation confirmation, deliverable acceptance and completion records were authoritative. No speculative merchandise order was introduced.

`ForgePaymentEndpoints.cs` adds domain-specific eligibility and payment reads/actions to the existing shared `SafepaySandboxClient`, `app.payment`, `app.payment_attempt`, raw signed webhook receiver, event worker and `NotificationEndpoints.Add`. TROVE/RELAY retain their existing endpoint families, inventory and fulfillment transitions. FORGE never creates a sales order, shipment or RELAY transaction. Community RELAY remains excluded.

## Eligibility and API

`GET /api/tasks/{taskId}/payment` is participant-only. It returns task/assignment reference, publisher/solver names, final agreed PKR compensation, backend eligibility and action capabilities, shared payment state, receipt reference/timestamps and the latest 50 attempt records. No email, card data, provider credentials or hosted passport is returned by the read.

`POST /api/tasks/{taskId}/payment/checkout` is publisher-only and bodyless. It rejects query/body overrides. An eligible assignment must match its task owner, accepted/completed proposal and solver; both task and assignment must be completed; the publisher must have recorded the completed outcome; an accepted submission must exist. Positive final persisted compensation in PKR, with exact minor units, supplies the amount. Initial budget and editable client values are never payable authority.

`POST /api/tasks/{taskId}/payment/verify` is participant-only and bodyless. It reads the shared provider reporter and returns the participant snapshot. A browser success/cancellation query is never payment evidence. No attempt means verification creates nothing.

`GET /api/tasks/analytics/payments?role=publisher|solver` sends only that actor's assignment/payment observations (maximum 10,000) to private FastAPI `/forge/payment-summary`. Python deduplicates assignment IDs, validates currency/numbers and reports completed agreed value separately from matching completed `sandbox_confirmed` values/counts. Pending, failed and unstarted payments never enter verified Sandbox totals. No solver earnings are claimed.

## Persistence and concurrency

Hosted migration `20261217173155_forge_shared_payments.sql`:

- Adds nullable restrictive assignment FKs to shared payment/attempt records; existing merchandise FKs remain.
- Extends mode/subject checks with explicit FORGE assignment identity and Safepay Sandbox method.
- Extends exactly-one-domain-subject checks and adds a composite attempt/payment assignment/amount/currency FK.
- Adds indexed assignment attempt history and one unresolved attempt per assignment (initializing, pending or reconciliation required).
- Adds an invoker trigger with fixed empty search path. FORGE insertion rechecks genuine completed acceptance, publisher and compensation; payment identity/amount becomes immutable.
- Adds three controlled shared notification types. No table grants, role membership or Storage policies were broadened. Postflight: anon/authenticated cannot select payment or attempt tables; restricted runtime cannot delete payments.

The API locks task/assignment before creating or reusing a payment. It commits an initializing attempt before provider HTTP; concurrent callers cannot start another tracker. Network calls do not hold DB locks. Setup ambiguity becomes reconciliation required and blocks blind retry; a process crash leaving initialization also blocks duplicates. A lost checkout-passport response can safely resume the same saved tracker. Stale/unknown provider states remain unresolved. Only provider-confirmed cancelled/expired/reversed/voided sessions permit retry. Local elapsed time and a failed individual card attempt do not prove the tracker cannot settle. Already verified payment cannot be initiated again.

Reporter reconciliation compares exact tracker, authoritative amount, PKR currency and current assignment eligibility inside locked persistence. Success confirms only shared payment/attempt rows, never task fulfillment again. Confirmed state is not downgraded by repeated/stale outcomes. Old-attempt contradictory settlement blocks reconciliation. Uncertain setup without a saved tracker requires maintainer/provider investigation; no unsafe automatic replacement is offered.

## Shared webhook and notifications

The one receiver remains `POST /api/payments/safepay/webhook`: raw bytes, bounded size, merchant match, HMAC-SHA512 and constant-time comparison, unique provider/event token. Worker dispatches FORGE assignment trackers through their domain reconciler before existing RELAY/TROVE handlers. A signed event alone cannot confirm payment; reporter verification is required.

Accepted completion transaction emits publisher `forge_payment_required`. Verified payment emits one `forge_payment_verified` notice for each participant; confirmed terminal unpaid session emits publisher `forge_payment_failed`. Explicit `mode=forge`, deterministic recipient/event keys and valid `/dashboard/tasks/work/{taskId}#payment` links reuse the shared bell/history. Existing seen/read distinction, account-wide cutoff-based Mark All as Read and cross-tab store are unchanged.

The restricted local proxy still exposes only the shared webhook POST through port 5001 to API port 5000; other paths/methods return 404. The previously registered `designs-legacy-convert-hits.trycloudflare.com` hostname returned NXDOMAIN on 2026-12-17. Replacement tunnel connectivity is recorded below when available. A genuine provider-originated FORGE payment webhook is not claimed by technical replay tests.

## UI, navigation and academic traceability

`task-payment-panel.tsx` lives in TSM-10 workroom and is available through existing TSM-07 posted-task history and TSM-08 proposal/work history; TSM-11 submission and TSM-12 execution history remain intact. It shows authoritative amount/parties/reference, pending/verified/terminal/reconciliation states, latest attempt history, timestamps and publisher-only checkout/resume actions. The completion dialog now explains actual post-acceptance Sandbox payment availability. Return URL `/dashboard/tasks/work/{taskId}?verifyPayment=1#payment` invokes server verification, then removes the marker. No standalone payment dashboard or navigation duplication was added.

Publisher/Solver Studio render the new Python payment summary using existing chart structure. The Data Science Enhancement source's applicable TSM-07/08/09 and DS-04 distinctions (budget, proposed and agreed compensation, actual completion, no invented earnings) remain; detailed public task/skill analyses and proposal compensation comparisons are unchanged. Payment summary is participant-scoped, not a new public revenue dataset. Loading, empty/zero and service failure are distinct.

DSA/DB evidence: bounded keyed subject/tracker retrieval, unique subject/event/attempt indices, explicit finite-state decisions, row locks and deterministic ordered attempt history; Python assignment deduplication and state grouping. No artificial solver ranking. SE evidence: explicit contract, preserved workflows, negative/positive and regression tests. Networks/security evidence: authenticated REST, shared HTTPS hosted checkout/reporter, raw signed asynchronous webhook boundary, private DB and scoped API→Python extraction. Large-cohort query-plan/performance evidence and genuine FORGE card/payment/webhook acceptance remain unavailable dependencies.

## Executed verification

- API build: zero errors/warnings. Frontend standalone typecheck, lint and production build passed; lint retains four unrelated pre-existing warnings. Production build generated 102 static pages plus dynamic routes.
- Python: **109 passed**, including separate unpaid/verified/mismatched/duplicate/empty payment datasets. Existing Starlette httpx deprecation/cache warnings do not represent failures.
- `ForgePaymentChecks`: stubbed reporter tested pending, cancelled, expired, reversed, amount/currency mismatch, exactly-once confirmation, both participant notices, repeat/stale outcomes and DB snapshot constraints. Actual shared receiver rejected invalid signature and deduplicated a signed synthetic replay. No provider charge was made.
- Adapter-only checks: existing TROVE/RELAY setup/return behavior retained; FORGE assignment metadata, exact minor-unit amount, correctly encoded task return and unapproved-mode rejection passed. Provider HTTP was simulated in-process.
- Isolated loopback concurrency host: eight overlapping checkout requests created exactly one simulated tracker/attempt; pending checkout reused it, reporter-confirmed terminal cancellation permitted one retry with retained history, and verified payment rejected further checkout. Initial diagnostic runs encountered hosted connection failures; the complete subsequent run passed. No real Safepay setup was invoked.
- Authenticated HTTP: both participants read their payment; solver initiation 403; body/query amount overrides 400; unrelated/missing assignment 404; already verified assignment 409; payment/attempt persistence after reauthentication; existing TROVE/RELAY order reads; participant Python gateway passed.
- Final `forge_payments.py --unstarted`: all 13 checks passed after technical cleanup, including eligible publisher/no payment and verification without creating an attempt. Some earlier reruns returned transient hosted-database 503; these are not counted as passes.
- A separate temporary genuine task/assignment workflow verified assigned-but-unsubmitted and cancelled checkout 409, plus both demo accounts' 404 on an existing third-party assignment. Guarded cleanup removed this task and its dependent technical records.
- Authenticated Chrome: both participants' technical verified state, amount/reference/history, full refresh, 390px mobile layout without horizontal overflow; zero page errors. Technical provider data was subsequently removed.
- Later unpaid-state browser reruns encountered request/login timeouts during intermittent hosted connectivity; these incomplete reruns are not counted as passes. The final unpaid HTTP checks passed independently. Status refresh suppresses overlapping polls and invalidates cancelled component requests.
- Shared regression: 140-route matrix audit, shared notification/navigation state tests, FORGE role/lifecycle/feedback/navigation/download acceptance contracts passed (including 360 shared navbar session/context cases).
- Hosted security advisor: only existing unrelated warnings for promotion trigger search path, public pg_trgm, and leaked-password protection. New trigger has fixed search path and no public execution grant. See [search-path guidance](https://supabase.com/docs/guides/database/database-linter?lint=0011_function_search_path_mutable), [extension guidance](https://supabase.com/docs/guides/database/database-linter?lint=0014_extension_in_public), [password guidance](https://supabase.com/docs/guides/auth/password-security#password-strength-and-leaked-password-protection).

Technical fixtures are identified by exact payment/attempt UUIDs and `track_technical_`/`evt_technical_` prefixes; they are not genuine provider transactions. Never use this report as evidence of successful FORGE provider-originated payment delivery.

## Manual acceptance record

Retained explicitly for project-lead acceptance:

- Task: **FORGE Sandbox acceptance — payment checklist review**.
- Task ID `76594c09-7e9a-40fb-ac44-d9ac8a151c7b`; assignment `f1113c55-f5ee-4173-baa4-101195d6df46`.
- Publisher: existing primary demo account, Muhammad Rehan; solver: existing independent RELAY demo account, Shahaan Ahmad. Credentials remain only in the approved external configuration.
- Final agreed compensation **PKR 100**. Created/published, proposed, manually selected, started, submitted, accepted/completed through genuine authenticated application endpoints; not direct SQL lifecycle fabrication.
- Demo profiles were completed through existing profile/photo APIs using the platform mark as a clearly synthetic demo avatar, existing account names/contact where present and test contact/city defaults where missing. They represent test accounts, not identity certification.
- Workroom: `http://localhost:3000/dashboard/tasks/work/76594c09-7e9a-40fb-ac44-d9ac8a151c7b#payment`. Accessible from Manage Tasks → completed task → View workroom; solver from My Proposals → completed assignment.

Latest lead instruction prohibits new payment initiation. The assignment remains eligible with no genuine payment session/charge created by this work. Lead signs in as publisher, opens the workroom, checks PKR 100, clicks **Pay with Safepay**, manually uses the Sandbox test card, then returns and checks provider-verified status. Verify the solver record, both shared notices, refresh/reauthentication and disabled repeat payment. Cancelled/pending outcomes must remain unpaid. Update the shared webhook destination to the active replacement URL first if testing genuine callbacks; return/reporter verification remains the recovery path.

No card details were collected/stored by CONFLUMIX. No Sandbox payment was submitted, no refund, real-money transaction, Git operation or deployment was performed.

## Webhook restoration and final limitations

On 2026-12-17 the existing restricted proxy was restarted on `127.0.0.1:5001`, forwarding only the exact shared webhook POST to `127.0.0.1:5000`. Local unsigned POST returned 401. `ForgePaymentChecks --webhook-only` reused the existing secret and passed invalid-signature rejection plus signed synthetic replay through the proxy; exactly one technical event persisted and was removed by its exact token/type/tracker. No provider was contacted by this replay.

Standard Cloudflare Quick Tunnel allocation eventually succeeded after outbound allocation timeouts. Latest complete allocated destination:

`https://varied-immediately-imagination-intervention.trycloudflare.com/api/payments/safepay/webhook`

The connector registered successfully. Initially this hostname returned NXDOMAIN through local, Google and Cloudflare DNS checks; propagation subsequently recovered. Final public HTTPS checks returned **404** for webhook GET and unrelated `/health`, and **401** for unsigned webhook POST, proving the restricted route reaches shared signature validation. This is the replacement destination for the lead to save in the Sandbox dashboard. Earlier diagnostic allocations were stopped. The previous registered `designs-legacy-convert-hits` hostname is dead. No dashboard setting was changed by the agent.

Automatic approval review rejected sending the credential-bearing signed synthetic payload through the public tunnel because it includes the configured merchant API key. That action was not executed or bypassed. Credential-free public routing/signature-rejection checks and the successful local proxy signed replay provide the safer connectivity verification. Public signed replay and genuine provider-originated FORGE callback acceptance are not claimed; the latter remains part of the lead's manual test.

Guarded hosted postflight found zero technical attempts/events, zero payments on the retained acceptance assignment, zero temporary ineligible tasks, exactly one retained required-payment notice, and zero notifications with read_at set but seen_at null. Runtime/browser privileges and private Storage remain unchanged. Web 3000, API 5000, analytics 8000 and restricted proxy 5001 remain available for manual acceptance; final health/status is also recorded in the workflow journal.
