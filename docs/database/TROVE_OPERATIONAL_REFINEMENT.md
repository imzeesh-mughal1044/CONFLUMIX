# TROVE operational refinement — 2026-12-11

## Implemented contracts

The 20261211062513 hosted migration adds private seller order archival, return receipt/disposition evidence, and refund-resolution obligations. The API runtime role has scoped SELECT/INSERT/UPDATE privileges; browser roles have none. A seller archive is a view preference: the buyer's order, payment, shipment, review and analytics records stay intact. Closed orders with an active return, unpaid COD collection, or unresolved refund cannot be archived.

The existing COD and verified Safepay cancellation routes now share one guarded transaction. Buyer or authorized store seller can cancel before dispatch with a reason. The API locks the order and shipment, records actor/reason/history, restores reserved stock once, and notifies the other participant. Pending Safepay attempts are not cancellable by this route because a later provider success could otherwise create an untracked paid order. A cancelled already-paid Sandbox order retains `sandbox_confirmed` payment evidence and creates a `pending_provider` refund obligation. No provider refund is initiated or reported as complete.

TROVE return requests are accepted until `shipment.delivered_at + Trove:ReturnWindowDays` (default seven days). The deadline is calculated from the UTC delivery instant; buyer views format it for Pakistan time. Timely requests remain valid after that deadline. The seller records an approval/rejection reason and optional return instructions. The buyer may enter a manual courier reference after approval. Seller receipt requires a restockable/damaged disposition. Receipt, inventory movement, history, and refund obligation are transactional; the approved-to-received transition makes stock restoration single-use. Damaged items restore zero. A received return completes only when no refund is outstanding. COD refunds can be manually recorded with method and reference after cash receipt; this is seller-reported offline evidence. Safepay refunds remain `pending_provider` pending a separately verified provider integration.

Product management uses owner-scoped `section` queries and a single aggregate counts query for All, Published, Drafts, Sold Out, Deactivated and Archived. Sold Out is derived from published/legacy sold-out status and zero stock, with no new persisted status. Never-published drafts can be deleted only with matching version and no order/review history; attached media assets are retired using the established media policy. Public discovery, catalogue and storefront responses aggregate published verified-purchase ratings through indexed review lookups. Store feedback averages individual ratings, not product averages. Unrated products display “No reviews yet.”

## Endpoints

| Method | Route | Effect |
| --- | --- | --- |
| POST | `/api/trove/orders/{id}/cancel` | Buyer cancellation before dispatch |
| POST | `/api/seller/trove/orders/{id}/cancel` | Seller cancellation before dispatch |
| POST | `/api/seller/trove/orders/{id}/archive` / `restore` | Seller-only archive view state |
| GET | `/api/seller/trove/orders/section-counts` | Owner-scoped persisted counts |
| POST | `/api/seller/trove/orders/{id}/refunds/{refundId}/record-offline` | Record actual offline COD refund |
| POST | `/api/trove/returns/{id}/tracking` | Buyer manual return courier reference |
| POST | `/api/seller/trove/returns/{id}/decision` / `receive` / `complete` | Seller return stages |
| GET | `/api/seller/trove/products/section-counts` | Owner-scoped product counts |
| DELETE | `/api/seller/trove/products/{id}?version={n}` | Delete eligible never-published draft |
| GET | `/api/stores/{id}/trove-rating` | Public weighted product feedback |

## Verification and limits

Hosted migration `20261211062513_trove_operational_refinement.sql` applied and new columns/tables verified via Supabase MCP. API build passed with zero warnings/errors; frontend lint passed with three existing warnings, typecheck and production build passed; analytics tests passed 23/23. Local API `/health` returned 200, discovery and product list returned rating summaries, and unauthenticated seller endpoints returned 401. Authenticated seller product/section, order/section, return, and buyer order reads returned 200.

Two guarded temporary COD acceptance runs passed. The first placed two orders: buyer and seller cancellation each restored one reserved unit, duplicate cancellation returned 409, unauthorized cancellation returned 404, and seller archive/restore persisted. The second delivered one COD order, displayed an open seven-day deadline, accepted one buyer return, saved seller approval and buyer manual tracking, recorded restockable physical receipt, restored stock once, rejected duplicate receipt, and completed the return. The first dispatch attempt used the wrong test-payload field (`trackingReference`); rerunning the same order with the API's `courierReference` succeeded. Guarded cleanup removed both temporary buyers, three orders, payments, returns, notifications, and Auth identities; hosted postflight found zero matching records and original stock 60. The two retained paid Sandbox orders were not modified.

The exact expired-window boundary, damaged return, paid COD offline refund recording, provider refund reconciliation, draft deletion, and authenticated responsive visual review have not been exercised end to end. Earlier BE-NPM-09 review submission and public readback were independently tested and cleaned up. No Safepay payment or refund was initiated. Genuine provider webhook delivery remains a prior BE-NPM-08 limitation.

Final local service check: ports 3000, 5000 and 8000 were free. The task-started API was gracefully stopped after acceptance; no frontend or analytics process was started for this final run.

Safepay's [official API reference](https://apidocs.getsafepay.com/) documents Sandbox refund transactions. The current integration does not have a verified provider refund execution/reconciliation contract, so the API intentionally leaves digital obligations pending. The existing one-return-request-per-order-item rule remains; partial requests cannot be repeated for the remainder. Manual courier references are seller/buyer-entered evidence, not live courier tracking. Archived orders remain in analytics and buyer history.

Manual review: sign in as an authorized TROVE seller and open `/dashboard/new-products/orders`, `/dashboard/new-products/products`, and `/dashboard/new-products/reviews`. Sign in as a separate buyer and open `/account/orders/{orderId}` and `/account/reviews?tab=pending`. Use a bounded COD order for cancellation/return checks; do not reuse the retained Sandbox orders or start a payment/refund without project-lead approval. Repeat each write request to check 409 or idempotent archive responses; verify stock, status history, notifications and buyer visibility from authenticated API reads. Recheck the seven-day boundary with a temporary delivered test order and clean up only those temporary test records.
