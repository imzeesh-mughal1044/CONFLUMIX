# CONFLUMIX Payments — integration handover for Faria

Updated 2026-12-10. This is an internal shared infrastructure contract, not a
payment workflow for RELAY, FORGE or HAVEN. No production payment, payout,
refund or escrow capability is enabled.

## Reusable foundation

`app.payment` records `mode`, `subject_type`, `subject_id`, payer, method,
state, PKR minor-unit amount and timestamps. `app.payment_attempt` associates
one Safepay Sandbox tracker, provider state and verification time with a
payment. `app.payment_provider_event` stores signed raw webhook evidence and
deduplicates `(provider, event_token)`. These tables are in private `app`; browser
roles cannot read them. The current database checks deliberately allow only
`mode='trove'`, `subject_type='trove_order'`, and TROVE methods. A reviewed,
versioned migration must extend those checks before another mode can write.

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

| Mode | Marketplace group must define before enabling payment |
| --- | --- |
| RELAY | Who may pay, at what reservation/inspection/handover stage, and how payment-on-handover and failed/expired attempts affect item availability. Keep negotiation, reservation, purchase and handover distinct. |
| FORGE | Which accepted proposal and owner/solver agreement authorizes an attempt; the approved completion or other settlement stage; cancellation/revision effects; and participant-only reads. Do not equate a proposal or assignment with completed paid work. |
| HAVEN | Which monetary need/contribution or sponsored purchase is payable, partial contribution accounting, donor/organization authorization and allocation; offline sponsored settlement. Non-monetary donations and seller-contribution percentages retain separate semantics. |

For each mode, add a domain transaction or contribution record first; bind its
immutable ID as the payment subject; validate participant roles and lifecycle
server-side; snapshot amount/currency; define idempotency and inventory or
allocation effects; then extend the payment table checks and API mapping.
Never call the TROVE order endpoints from another mode or copy their payment
tables. No cross-mode endpoint, charge or graph is implemented by this handover.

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
