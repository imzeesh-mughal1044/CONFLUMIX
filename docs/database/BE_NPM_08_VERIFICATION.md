# BE-NPM-08 — Purchase and shared payment verification

Date: 2026-12-09, updated 2026-12-10. Branch: `feature/trove-purchase-payments`. Source changes
remain uncommitted under the project lead's permanent Git/GitHub policy.

## Implemented scope

- Authenticated TROVE cart item add/read/quantity/remove and current checkout
  quote. Browser prices are never accepted as authoritative.
- Single-store COD and Safepay Sandbox checkout. The API rechecks published
  status, active store/participation, owner, variant, stock and exclusive
  promotion price. It uses a serializable transaction, locks cart/listing rows,
  snapshots immutable order items, decrements stock and converts the cart.
  The buyer/checkout UUID unique index prevents duplicate orders; a request
  digest rejects reuse of that key with different method, amount, contact or
  delivery details. A concurrent duplicate reads the saved order after its
  uniqueness conflict.
- Private mode-aware `app.payment` and Safepay Sandbox attempt/event tables.
  Other marketplace modes have no enabled payment workflow.
- COD starts `not_collected`; only a seller with the owned store can mark
  manual fulfillment and record offline cash after completion.
- Safepay hosted checkout is initiated server-side; no card details enter the
  CONFLUMIX app. Browser returns only display persisted status. A buyer API
  endpoint and signed webhook worker independently query Safepay's reporter
  endpoint and validate tracker, amount in PKR minor units and currency.
- A due sandbox reservation releases stock only for provider terminal
  `TRACKER_CANCELLED` or `TRACKER_EXPIRED`. Uncertain outcomes retain stock
  and move to reconciliation; confirmed test payment and fulfillment remain
  separate. There is no real refund or seller payout integration.
- NPM-14 Python analysis cleans scoped order rows, computes descriptive
  statistics/status distribution and uses IQR with an eight-order threshold.
- Buyer and seller order lists use server-scoped search, status filters,
  deterministic date/ID ordering and bounded pages. The checkout quote
  advertises only currently configured payment methods.

## Hosted database

Applied migration: `20261209143919_be_npm_08_checkout_payments.sql` on Supabase
project `ddjwwkhvtcmuwkjjukbk`. Hosted migration history and local filename
match. Post-apply checks confirmed all three payment tables exist; `anon` has
no `app` schema usage; neither `anon` nor `authenticated` can SELECT
`app.payment`; `conflumix_api_login` can INSERT but cannot DELETE. Bounded
acceptance rows were inserted and then removed through guarded owner cleanup.

## Academic checkpoint

| Pillar | Concrete evidence | Remaining evidence |
| --- | --- | --- |
| Data Structures and Algorithms | Deterministic cart locking, indexed unique checkout key, state transition checks and bounded indexed order pages. Concurrent same-key checkout returned one order; repeated signed test event produced one row. | Larger cart latency benchmark was outside bounded acceptance. |
| Database Systems | Private payment schema, FK/check/unique constraints, conditional stock updates and serializable checkout transaction. Hosted grants and constraints were rechecked; bounded cleanup restored exact stock. | Genuine provider-event replay remains unverified. |
| Software Engineering | Typed API contracts, separate payment/fulfillment transitions, buyer/seller scope, COD lifecycle and documented failure states. | Direct authenticated visual browser pass remains. |
| Data Science | NPM-14 Python Pandas/NumPy cleaning/statistics, seller-scoped extraction from four persisted test orders and 20 passing service tests. No unapproved graph was added. | Direct visual statistics pass remains; test rows were cleaned. |
| Computer Networks | HTTPS provider reporter and tunnel, timeouts, bearer auth, HMAC and route-only proxy; public unsigned POST 401 and unrelated route 404. | Genuine provider-originated webhook delivery remains unobserved. |
| Security Blueprint | JWT/ownership checks, parameterized SQL, private tables, fail-closed signing secret, constant-time HMAC, provider tracker/amount/currency verification and no card collection. | Direct browser security review and provider-originated webhook remain. |

## Verification run

- `.NET 10` API build: passed, zero warnings/errors.
- `npm run typecheck`: passed.
- `npm run build`: passed; new cart, checkout and result routes were included.
- `npm run lint`: zero errors; existing warnings remain in unrelated modules.
- `services/analytics/.venv/Scripts/python.exe -m pytest tests -q` from
  `services/analytics`: 20 passed, two dependency/cache warnings.
- Hosted checkout/cart SQL `EXPLAIN` queries parsed successfully.
- Local unsigned POST to webhook with no configured signing secret: 503.
- Local unauthenticated cart, quote and order list: 401; API health: 200.
- Loopback webhook-only proxy returned 404 for `/health`.
- Safepay Sandbox passport token endpoint returned HTTP 200 with a token
  present using the locally configured server secret. Neither token nor secret
  was printed.

## Live Sandbox acceptance and remaining limit

The project lead registered a Cloudflare Quick Tunnel and configured the
genuine `Safepay:WebhookSecret`. Public GET `/health` and unrelated POST routes
return 404 through the route-only proxy; unsigned and invalid-signature
webhook POSTs return 401. The original Quick Tunnel hostname expired. The
registered endpoint was changed to the current route-only tunnel. A synthetic
event signed with the configured shared secret returned 200 twice and produced
one ignored database event. This proves signature verification, public route
isolation and duplicate event-token handling, but is not a provider-originated
webhook. Safepay Webhooks Log v2 was empty and no retry control was available;
no genuine signed event was observed during the live test.

The temporary buyer test found a pre-existing buyer-account blocker: valid
new Supabase users were created as `pending` and could not add to cart.
`ProfileStore` now activates an authenticated buyer account while preserving
`suspended` and `deleted`. An authenticated COD order was created, identical
checkout replay returned the same order, a changed request with the same key
returned 409, and buyer cancellation restored stock. The temporary test account
and order IDs were recorded in ignored `.tmp` state for bounded cleanup.

The first Safepay tracker setup returned HTTP 400 because the locally
configured `Safepay:ApiKey` had an invalid UUID component. The project lead
corrected the key without sharing it. A subsequent direct provider request
returned HTTP 201 with a tracker, and authenticated API checkout created a
Sandbox tracker and hosted checkout URL. The project lead completed one real
Sandbox test-card checkout. The provider reporter returned `TRACKER_ENDED`
for the exact tracker and PKR amount. The API persisted `sandbox_confirmed`
on the existing order, payment and attempt after correcting the reporter JSON
shape. Repeated verification left one payment, one attempt and one reserved
unit; no duplicate order or stock adjustment occurred. Buyer and seller order
reads both returned the same four test orders with proper participant scoping.
The result page now reads the order from the backend using its path UUID; the
legacy query parser tolerates Safepay's added `order_id` parameter. Both result
routes returned HTTP 200 after the stopped frontend was restarted. Separate
API/web processes were observed, but no evidence established that the API
restart terminated the frontend.

On 2026-12-10, the reconnected Supabase management tool confirmed exactly one
temporary buyer, four orders, four payments, two attempts and one synthetic
event. A guarded database-owner transaction deleted those records and restored
only the two still reserved test units. The exact temporary Supabase Auth user
was then deleted through the admin API. Readback found zero Auth/app users,
test orders and attempts. The Sandbox provider retains its external test
payment record. A genuine provider-originated webhook remains unverified;
provider reporter reconciliation was the authoritative paid-state path.

## Final acceptance audit (2026-12-10)

- **Webhook diagnosis:** Safepay's Express Checkout documentation specifies
  `payment.succeeded` and `payment.failed` version `2.0.0` events. Its sample
  uses `token`, `merchant_api_key`, `type` and `data.tracker`, matching the API
  parser. The project lead reported the endpoint was registered with both
  events, then changed its hostname after the original Quick Tunnel expired.
  Current public GET `/health` returns 404 and unsigned webhook POST returns
  401, proving current route isolation and API reachability. Safepay Webhooks
  Log v2 was empty; there is no provider event token or HTTP delivery record to
  establish whether the original hostname was down during capture, the saved
  subscription was inactive, or Sandbox did not generate the event. The project
  lead confirmed both subscriptions are saved as version `2.0.0`, ruling out a
  version mismatch. The cause cannot be conclusively identified from local
  evidence. No replacement payment
  was initiated.
- **Provider recovery and duplicate protection:** The buyer-scoped verification
  endpoint asks Safepay's reporter over server-side HTTPS and matches tracker,
  PKR amount and currency under an order row lock. The result page reads the
  saved order and polls this endpoint only while pending; URL parameters never
  settle. Repeated reporter verification of the paid order retained one payment,
  one attempt and one reserved unit. Webhook event tokens have a unique index;
  signed synthetic duplicate delivery wrote one event. Neither reporter nor
  webhook processing decrements stock on confirmation; checkout did that once.
- **Independent COD acceptance:** A separate temporary buyer placed one COD
  order. Same-key replay returned the same order; cash state began
  `not_collected`. Seller settlement before completion returned 409. The seller
  advanced `pending → confirmed → processing → completed`; stale repeats
  returned 409. Buyer detail still showed uncollected cash until seller recorded
  offline cash once. A second settlement returned 409. Buyer and seller lists
  included the persisted order and detail history had four fulfillment events.
  Guarded cleanup removed the exact order/payment/account and restored listing
  stock from 49 to 50; Auth/app/order/payment readback counts were zero.
- **Page responsibilities:** NPM-03 purchase actions use the authenticated cart
  API; NPM-14 buyer/seller order lists and seller detail use scoped persisted
  records and status controls; USER-07 includes saved TROVE orders, search,
  filter, sort and paging while separately labeling earlier browser-only
  records. API acceptance and frontend typecheck/build passed. An authenticated
  visual browser pass of all three pages was not performed, so visual acceptance
  is explicitly open.
- **Shared scope:** The private mode-aware payment, attempt and event schema is
  reusable with a reviewed constraint/method migration; only TROVE is enabled
  now. `CONFLUMIX_PAYMENTS_HANDOVER.md` defines Faria's integration boundary
  without implementing RELAY, FORGE or HAVEN payment workflows.

Manual pages: `http://127.0.0.1:3000/new-products/browse`,
`http://127.0.0.1:3000/new-products/cart`,
`http://127.0.0.1:3000/new-products/checkout`,
`http://127.0.0.1:3000/account/orders`, and
`http://127.0.0.1:3000/dashboard/new-products/orders` (sign in as an
appropriate buyer or seller). Product details are at
`http://127.0.0.1:3000/new-products/{productId}`; seller order details at
`http://127.0.0.1:3000/dashboard/new-products/orders/{orderId}` and checkout
results at `http://127.0.0.1:3000/new-products/checkout/result/{orderId}`.
The bounded test order IDs were deleted, so those old exact links now have no
saved order to display.

Final local service check: the prior Next.js listener on port 3000 stopped
responding while compiling `/new-products/cart`. Its command line was verified
as this workspace's dev server, then only that owned process tree was restarted.
The cart route returned HTTP 200 after restart. API and analytics health were
200; the route-only proxy/tunnel remained running.

## 2026-12-10 refinement acceptance (bounded COD; no new Safepay payment)

Hosted migration `20261210180000_be_npm_08_fulfillment_notifications.sql` applied successfully. Postflight showed shipping, shipment and event tables present; `conflumix_api_login` had SELECT/INSERT/UPDATE while `authenticated` had no direct SELECT on five private tables. A fresh API process returned 200 for authenticated shipping, city, stock-alert, notification, address, saved-product and actionable-order reads; anonymous private reads returned 401. Frontend shipping and tracking routes returned 200.

A temporary independent buyer and an explicitly temporary seller shipping policy exercised two COD orders against a real published one-unit listing. Saving and adding to cart kept stock at one. Missing province returned 400. The first COD order reserved stock to zero, same-key replay returned its existing order, buyer and seller tracking were scoped, and buyer cancellation restored the one unit; repeated cancellation returned 409. The second COD order reserved the unit again. Seller update bypass through the old status route returned 409. Shipment milestones confirmed, processing, dispatched, out for delivery and delivered persisted with a separate delay event and revised estimate; buyer tracking contained seven actual events, and the original estimate remained. Payment remained `not_collected` at delivery, then one offline settlement changed it to `offline_recorded`; repeat settlement returned 409. Notifications included order placement and revised estimate; marking one read reduced unread count. A temporary saved address and saved product were read back through recipient-scoped APIs. The first seller milestone initially returned HTTP 500 because `status` in an UPDATE FROM expression was ambiguous; it was fixed by qualifying `s.status` and `s.version`, rebuilt and retested successfully. No new Safepay payment was initiated.

Guarded cleanup removed exactly two test orders, shipments and payments, the temporary policy, app buyer and Auth buyer, and all test notifications/address/save/cart data. Postflight confirmed zero test orders, shipments, payments and app users, no policy for the demonstration shop, and listing stock restored to one. Two-buyer concurrent last-unit contention, authenticated responsive visual review and genuine Safepay webhook delivery are still unverified. No test rows remain.

### Two-buyer last-unit race (2026-12-10)
Two freshly created temporary buyer identities each added the same one-unit product to independent carts; stock remained one before checkout. Their COD placement requests ran concurrently. Exactly one returned HTTP 201 and the other HTTP 409, leaving stock zero. The losing buyer could not read winner tracking (404), and the winning buyer could not submit seller fulfillment (403/404). Winner cancellation restored stock to one. Guarded cleanup removed the one test order, shipment and payment, two app/Auth users, carts, notifications and temporary shipping policy. Hosted readback confirmed zero test rows and stock one. No digital payment was initiated.

### Final source and local service check (2026-12-10)
The latest API source built with zero warnings and errors (`dotnet build apps/api/Conflumix.Api.csproj --no-restore`). The frontend passed `npm run typecheck` and `npm run build`, including all 79 generated static pages. Full `npm run lint` reported zero errors and four warnings; the one warning in the new notifications page was corrected, and a focused ESLint rerun of that page passed. The other three warnings are in pre-existing unrelated files. The web build required temporarily stopping this task's dev listener to avoid contention; it was relaunched after build. The latest API build was relaunched with database network access. Authenticated shipping, notification and saved-product reads returned HTTP 200; the web shipping route returned HTTP 200. Port 3000 serves the web app and port 5000 serves the API. Ports 5001 and 8000 were not occupied at the final local check. Genuine Safepay webhook delivery and an authenticated responsive visual review remain unverified.
> 2026-12-11 update: buyer and seller pre-dispatch cancellation, seller order archival and separate paid-order refund obligations extend this prior purchase slice. The historical acceptance notes below remain unchanged; see [TROVE operational refinement](TROVE_OPERATIONAL_REFINEMENT.md) for current behavior and unverified paths.
