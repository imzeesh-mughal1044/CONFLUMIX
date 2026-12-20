# CONFLUMIX Payments — integration handover for Faria

Updated 2026-12-17. This shared Sandbox contract now supports TROVE orders,
professional RELAY transactions and completed FORGE assignments. HAVEN monetary
contributions remain unimplemented. No production payment, payout, refund or
escrow capability is enabled. Historical dated notes below retain their original scope.

## Reusable foundation

`app.payment` records `mode`, `subject_type`, `subject_id`, payer, method,
state, PKR minor-unit amount and timestamps. `app.payment_attempt` associates
one Safepay Sandbox tracker, provider state and verification time with a
payment. `app.payment_provider_event` stores signed raw webhook evidence and
deduplicates `(provider, event_token)`. These tables are in private `app`; browser
roles cannot read them. Mode/subject checks distinguish TROVE orders, RELAY
transactions and FORGE assignments; each domain enforces its own eligibility.
Migration `20261217173155` adds FORGE assignment references, immutable amount
snapshots, a composite attempt FK and one unresolved-attempt uniqueness constraint.

`SafepaySandboxClient` in the ASP.NET API owns Sandbox tracker setup, hosted
checkout URL creation and server-side reporter verification. It accepts a
server-only `Safepay:ApiKey` (`sec_` plus UUID), `Safepay:SecretKey`,
`Safepay:Environment=sandbox` and `Safepay:ReturnBaseUrl`. The webhook route is
`POST /api/payments/safepay/webhook`; it also needs the separate
`Safepay:WebhookSecret`. Secrets belong in API user-secrets or the server secret
store, never `NEXT_PUBLIC_*`. Safepay Sandbox → Developers → Endpoints should
subscribe to `payment.succeeded` and `payment.failed` version `2.0.0` at the
public HTTPS webhook URL. Quick Tunnel hostnames are temporary; a persistent
endpoint is needed for reliable delivery.

The webhook verifies HMAC-SHA512 over the raw body, compares in constant time,
checks the merchant key and stores one event by provider token before returning
200. `SafepayEventWorker` subsequently asks the provider reporter for tracker,
PKR amount, currency and state before changing any payment. Buyer-triggered
reporter verification is a recovery path when a webhook is delayed. Redirect
parameters are display/navigation hints only. An order lock and conditional
state writes prevent repeated confirmation from adjusting stock again. The
checkout reservation itself decrements stock once; a terminal unpaid tracker
may restore it once.

## Marketplace ownership contract

| Mode | Domain ownership contract / current boundary |
| --- | --- |
| RELAY | Who may pay, at what reservation/inspection/handover stage, and how payment-on-handover and failed/expired attempts affect item availability. Keep negotiation, reservation, purchase and handover distinct. |
| FORGE | Implemented 2026-12-17: publisher-only initiation after accepted deliverable and completed assignment/task, exact final agreed PKR compensation, participant-only reads/history and shared reporter verification. Proposal/assignment/completion alone does not mean paid. |
| HAVEN | Which monetary need/contribution or sponsored purchase is payable, partial contribution accounting, donor/organization authorization and allocation; offline sponsored settlement. Non-monetary donations and seller-contribution percentages retain separate semantics. |

For each mode, add a domain transaction or contribution record first; bind its
immutable ID as the payment subject; validate participant roles and lifecycle
server-side; snapshot amount/currency; define idempotency and inventory or
allocation effects; then extend the payment table checks and API mapping.
Never call the TROVE order endpoints from another mode or copy their payment
tables. The later RELAY and FORGE groups implement their own domain endpoints
using this foundation; the original handover itself did not enable them.

## Verification boundary

One real Safepay Sandbox test-card checkout was confirmed through the provider
reporter and persisted once. The genuine provider webhook was not observed in
Safepay Webhooks Log v2, tunnel/proxy/API evidence or the private event table.
Synthetic signed replay verified only signature, routing and deduplication.
The lead confirmed both saved Sandbox payment event subscriptions use version
`2.0.0`. Before enabling another mode, verify genuine delivery with a stable
HTTPS URL and test that mode's own lifecycle.
Do not use another card or create a new payment without project-lead approval.

## 2026-12-10 fulfillment refinement handover
The shared mode-aware `app.payment` infrastructure is unchanged. TROVE adds private `app.store_shipping_policy`, order delivery snapshots, `app.shipment` and `app.shipment_event`, plus shared `app.notification` extensions. Other marketplaces may reuse the scoped notification API and payment concepts, but must define their own delivery or service-fulfillment contracts and avoid copying TROVE shipment rules. No RELAY, FORGE or HAVEN payment or fulfillment implementation is added here. See [refinement contract](BE_NPM_08_REFINEMENT.md).

## FORGE extension — 2026-12-17

Only the publisher of a completed accepted assignment initiates checkout for the
persisted final PKR compensation. Both participants can read history and request
server reporter verification. Shared adapter, configuration, raw signed receiver
and event worker remain the only Safepay infrastructure. No merchandise order,
stock change, escrow or solver payout is created. Pending/uncertain setup blocks
duplicate attempts; terminal unpaid sessions permit retry; verified payment
cannot be downgraded or initiated again. Completion and verification notifications
use the shared FORGE channel. See [FORGE verification](FORGE_SHARED_PAYMENT_VERIFICATION.md)
for APIs, applied migration, technical tests, retained PKR 100 acceptance task
and the current tunnel/provider acceptance limitations.

## 2026-12-19 — HAVEN Task 2 additive integration

The existing Safepay Sandbox adapter, signed receiver, attempt/event tables and worker now accept `haven_contribution` subjects. Exact contributor/amount/currency composite keys bind financial intents to shared payment evidence. Checkout commits initializing before external HTTP, resumes one attempt, and treats ambiguous setup as reconciliation-required. Reporter confirmation must match tracker, amount and PKR; confirmation cannot downgrade. Existing TROVE/RELAY/FORGE returns remain unchanged. HAVEN returns to `/account/donations/contributions?verifyPayment={id}`; return alone is not proof.

Sponsored TROVE/professional RELAY purchases retain existing commercial subjects, quote/order/reservation/stock/shipping/payment. Optional sponsorship context adds recipient-approved private delivery and one need hold, not another gateway/order or split settlement. Sponsors see city and redacted buyer responses; authorized sellers retain delivery details. Commercial cancellation releases only its own allocation without claiming a refund. Existing webhook destination and merchant dashboard configuration were not changed; no new tunnel was required or started.

Fake transport only: HAVEN17, sponsor confirmation/privacy5, cancellation/audit5, existing adapter-only10 passed. No genuine new Sandbox payment/refund or provider-origin webhook acceptance was performed. All technical fixtures were cleaned. [Full evidence and boundaries](BE_DON_07_08_VERIFICATION.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
