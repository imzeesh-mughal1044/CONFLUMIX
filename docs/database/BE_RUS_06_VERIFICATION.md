# BE-RUS-06 — professional RELAY reservation and purchase verification

## 2026-12-13 commercial checkout correction

The project lead clarified that professional RELAY purchases use the shared TROVE seller-delivery, COD and Safepay Sandbox workflow for both direct and accepted-offer prices. New professional publication requires a saved store shipping policy, delivery, and COD or Safepay. Direct reservations and professional offer acceptance also check commercial setup. Checkout validates delivery and the selected payment method on the server; local collection and cash at handover are no longer new professional checkout choices. Earlier local-collection tests below remain historical evidence of the prior behavior, not the current business rule. Existing reservations and agreed merchandise prices were retained.

The RELAY Seller Center already exposes Shipping & Fulfillment settings. Management now counts active or reserved listings missing delivery/payment options and offers an owner-authorized, version-checked repair action that changes only those listing options. The buyer detail shows when a professional listing is not commercially ready. LaptopZ had no saved shipping policy; the project lead authorized simple testing terms. Through the authenticated seller API, the demo store was set to seller-managed nationwide free delivery, one processing day and two to three transit days. Its held Lenovo listing was changed from pickup/no payment to delivery with COD and Safepay. The buyer's authenticated quote for the existing reservation returned eligible, both payment methods, the unchanged Rs 12,000 merchandise/total and no delivery charge. No order, Safepay attempt, payment or refund was initiated by this correction.

Final checks for this correction: API build passed with zero warnings/errors; frontend typecheck and production build passed; frontend lint passed with four existing warnings and zero errors; analytics tests passed (37 tests, two dependency/cache warnings); `git diff --check` passed. The authenticated read-only integration test `tests/integration/be_rus_professional_checkout_live.py` passed for direct and accepted-offer quotes, seller scope, and rejection of local collection/cash checkout. A Chrome browser check at 1440 px and 390 px passed for delivery presentation, COD/Safepay selection, enabled order action after entering an eligible address, and no horizontal overflow. The browser did not submit an order. The approved buyer account's orders were unchanged by the tests.

Date: 2026-12-13. Hosted project: `ddjwwkhvtcmuwkjjukbk`. This records observed source and bounded authenticated acceptance. Personal selling and its separate negotiation workflow remain available.

## Implemented boundary

- The shared cart stores TROVE and RELAY lines separately. RELAY cart insertion checks duplicate listing IDs and does not hold stock. TROVE checkout reads only TROVE lines; RELAY checkout handles one listing or accepted-offer reservation at a time.
- Buy Now creates an exclusive 24-hour reservation at the current asking price. Accepted professional offers continue at their accepted price. The buyer may renew a reservation once for another 24 hours; buyer cancellation and worker expiry release the listing. SQL row locks, conditional writes, version checks and an active-reservation uniqueness constraint protect concurrent actions.
- Seller-owned shipping policy and buyer address determine a server quote. Professional RELAY checkout requires delivery and offers configured COD or Safepay Sandbox. Checkout snapshots title, condition, quantity, price, address, delivery estimate and payment choice, decrements stock once, and records an idempotency key/digest. Selection or a COD order is not proof of collected payment.
- Shared payment records accept RELAY transaction scope. Safepay Sandbox initialization, signed event storage and reporter verification reuse the existing server infrastructure. No browser payment secret or direct private-table access was added.
- Buyer and seller order routes, cancellation, seller shipping milestones and buyer tracking are participant-scoped. Tracking is recorded milestone history, without a live carrier location feed. COD cash settlement requires a separate seller record of external collection.

## Hosted and live evidence

- Migration `20261213000000_be_rus_06_07_commercial_transactions.sql` was applied through Supabase MCP after inspection of hosted history, constraints, default privileges and Storage policies. Postflight found no new private table grants to browser roles; restricted API grants were present.
- Two approved accounts exercised cart duplicate rejection and TROVE isolation; direct hold, one renewal, stale second-renewal conflict, cancellation and a second hold; local cash checkout and same-key idempotent retry; seller/buyer order scope; sold stock and cart removal. A separate negotiated offer/counteroffer preserved the accepted amount through checkout, then buyer cancellation restored stock once.
- A temporary seller-delivery policy supported a third bounded COD order. The server quote, ordered shipping milestones and delivered/completed state passed; payment remained `not_collected`. Seller access to the buyer reservation was participant-scoped. No actual Safepay charge was initiated.
- The existing authenticated BE-RUS-05 checks and API database health passed. Three test listings, associated transactions, negotiation/reservation records, notifications, private media and the temporary shipping policy were removed. Hosted postflight found zero matching test listings/assets/policy rows. Existing demo accounts and listings were preserved.

## Limits

- No genuine Safepay payment, webhook delivery, refund, carrier update, high-contention last-unit race or production settlement was executed. Code paths and SQL constraints are present, but those live outcomes are unverified.
- A seller shipping policy is required for delivery checkout. The approved demo store had none during the earlier bounded test, whose temporary policy was removed. The current LaptopZ demo policy was subsequently saved through the genuine seller workflow for ongoing manual acceptance.
- Personal RELAY commerce beyond the earlier offer/reservation prototype is not included in this professional checkout slice.

See [BE-RUS-07](BE_RUS_07_VERIFICATION.md) for inspection, returns, reviews and analytical evidence.

## Final local service status

The project lead requested the latest services remain available for manual acceptance. At the end of the commercial checkout correction, Next.js responded on `localhost:3000` (listener PID 5984), API health and authenticated database-backed checkout responded on `127.0.0.1:5000` (PID 3308), and Python analytics health responded on `127.0.0.1:8000` (PID 14564). The API is configured to call port 8000. The earlier BE-RUS-06/07 bounded records were cleaned up; the original LaptopZ listing and its reservations remain for manual testing.
