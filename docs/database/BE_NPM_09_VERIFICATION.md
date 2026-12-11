# BE-NPM-09 — TROVE post-purchase verification (2026-12-11)

## Scope and decisions

NPM-14, NPM-15 and USER-08 are integrated with the existing TROVE purchase, shipment, shared account, notification and payment records. A review requires the authenticated owner of a TROVE order item, `completed` order, `delivered` shipment, and COD `not_collected`/`offline_recorded` or Safepay Sandbox `sandbox_confirmed` payment state. A seller cannot review their own sale. One review per order item is allowed, including for a separate repeat purchase of the same product. The SRS and blueprints do not define an editing window, so editing/deletion is not exposed. Reviews are published on submission; only `published` records contribute to public counts, distribution and average. Moderation status can hide an existing review, but no seller-controlled moderation action is added.

The approved documents do not define a commercial return window, physical receipt confirmation, refund execution or restocking policy. The implemented resolution slice records a delivered buyer's one return request per order item, a controlled reason/quantity/explanation, and a seller's one approve/reject decision with required reason. Requests and approvals are **not** physical returns, refunds or inventory movements. No Safepay refund was initiated. Return/decision events and recipient notifications are committed with their business change. Future physical completion/refund requires a separate approved policy and verified financial integration.

## Contracts and access

| Method and route | Contract | Scope |
| --- | --- | --- |
| `GET /api/trove/products/{productId}/reviews` | `page` 1–10000, `pageSize` 1–30, `rating` 0–5, `sort` recent/highest/lowest; `{summary:{count,average,distribution},items,total,hasMore}` | Public published or sold-out product; published reviews only; masked reviewer unless public profile is enabled. |
| `GET /api/trove/reviews/opportunities` | Up to 100 order-item snapshots with eligibility code, quantity and existing rating/status. | Authenticated buyer's orders. |
| `GET /api/trove/reviews/mine` | Up to 100 authored reviews. | Authenticated author. |
| `POST /api/trove/orders/{orderId}/items/{itemId}/review` | `{rating:1..5,comment?:string<=2000}`; 201 created, 409 duplicate/ineligible, 400 invalid. | Authenticated eligible buyer; order row lock and unique order-item index. |
| `GET /api/seller/trove/reviews` | `page`, `rating`, `productId`; 25/page, stable date/ID order. | Backend-authorized owned TROVE store. |
| `GET /api/trove/returns/mine` | Up to 100 request snapshots with ordered append-only status history. | Authenticated buyer. |
| `POST /api/trove/returns/orders/{orderId}/items/{itemId}` | `{reasonCode,quantity,explanation?}`; 201 created, 409 duplicate/ineligible, 400 invalid. | Delivered buyer-owned purchased item; quantity capped at purchased quantity. |
| `GET /api/seller/trove/returns` | Up to 100 request snapshots with ordered append-only status history. | Backend-authorized owned TROVE store. |
| `POST /api/seller/trove/returns/{requestId}/decision` | `{decision:"approved"|"rejected",reason}`; 200 or 409. | Backend-authorized store owner; only `requested` may transition. |
| `GET /api/seller/trove/returns/analytics` | Optional `reason`, `from`, `to`; seller-scoped bounded extraction and Python analysis. | Backend-authorized owned TROVE store. |

API files: `apps/api/TroveReviewEndpoints.cs`, `TroveReturnEndpoints.cs`, `TroveAnalyticsEndpoints.cs`. Frontend: `/account/reviews?tab=pending|submitted|received|returns`, `/new-products/{productId}`, `/dashboard/new-products/reviews`, `/dashboard/new-products/returns`, and order-detail links. Browser clients use the existing authenticated API service and React escapes all user-supplied review text. Public responses omit email, phone, order/payment IDs and moderation history.

## Database and migration record

Applied in project `ddjwwkhvtcmuwkjjukbk` via Supabase MCP:

| Local migration | Hosted version | Purpose |
| --- | --- | --- |
| `20261210204228_be_npm_09_post_purchase.sql` | `20261210204228` | Extends shared `app.review` with order-item/product links, partial unique indexes, buyer/public/seller indexes; unique return per item; append-only return events and narrow grants. |
| `20261210204258_be_npm_09_notification_type.sql` | `20261210204258` | Registers persistent `trove_review_received` notification type. |
| `20261210205503_be_npm_09_review_lifecycle_fix.sql` | `20261210205503` | Keeps the historical order-item review when a listing is removed. |
| `20261210205731_be_npm_09_order_item_integrity.sql` | `20261210205731` | Composite foreign keys ensure a reviewed/returned item belongs to the referenced order. |

MCP initially assigned hosted versions earlier than the draft local filenames; the uncommitted local files were renamed to match hosted history. Do not reapply these SQL files. Existing shared review and return tables were reused; no new payment table or public business-table grant was added. Hosted read-only check found `app.review=0`, `app.return_request=0`, and `completed` TROVE orders `=0` at audit time. `conflumix_api_login` has review INSERT; browser `authenticated` has no review SELECT; `conflumix_analytics` has return SELECT only.

## Data Science and DSA

PostgreSQL filters seller-store/order/product relationships and uses unique indexes and row locking for duplicate and race prevention. A five-slot rating frequency array gives O(1) summary space and O(5) application aggregation after SQL `GROUP BY`; review page retrieval is SQL ordered/index-assisted and O(k) response storage for k returned rows, with actual DB cost plan dependent. Python `return_analysis.py` cleans reason/date/status, deduplicates IDs, computes frequencies, cumulative reason share, category-by-reason counts, monthly counts and category completed-return rates. `n` is the bounded return records and `c` the completed-order rows; Pandas grouping is approximately O(n+c) expected plus sorting/group ordering costs, with O(n+c) auxiliary tabular storage. No named hand-written sort or predictive model is claimed. Requests and approvals are not counted as physical returns. A completed-return rate uses distinct completed return orders **within the selected completed-order cohort** divided by distinct completed orders; date filters select completed dates for the denominator and request dates for the numerator, so interpret this as a filtered cohort comparison, not a longitudinal lifetime return probability. Extractions cap each source at 20,000 rows; totals beyond the cap are unavailable, not a full-store measure.

## Verification and limitations

API build, web typecheck/build, Python tests and lint outcomes are recorded in the dated implementation journal. Public read and anonymous 401 checks were exercised against the updated API. At the initial hosted check, no completed orders or feedback records existed. A distinct temporary buyer then placed one COD order, and the seller advanced its shipment through confirmed, processing, dispatched, out-for-delivery and delivered. Before delivery a review returned 409; the seller's self-review returned 409; an invalid rating returned 400. After delivery, two concurrent submissions produced exactly one review and one 409 duplicate. Buyer and seller reads, public published-only rating distribution, repeat 409, one return request, repeated request 409, seller approval and repeated decision 409 passed. Return analytics counted the request and zero physically completed returns. The order stayed COD `not_collected`; stock remained reserved exactly once after the approved request. The first dispatch attempt correctly returned 409 without courier evidence; the resumed test supplied a temporary courier reference.

Guarded owner cleanup matched the exact buyer/order/item/review/return IDs, order status, payment state and pre-cleanup stock before deleting the synthetic records and restoring the single reserved unit. The temporary Auth user was deleted separately. Hosted postflight found stock back at 60 and zero matching order, review, return, notification, app-user and Auth-user rows. No synthetic review remains public. Final public route checks returned 404 for an unknown product, 400 for invalid rating and 200 for a published product. This is bounded single-order evidence, not a throughput or broad browser acceptance test. Authenticated account-switch and responsive visual checks remain outstanding. BE-NPM-08's genuine Safepay webhook delivery remains unverified. No new Safepay payment/refund was initiated.

Final local service state: web `127.0.0.1:3000` PID 15004 and API `127.0.0.1:5000` PID 14972 returned HTTP 200; the task-started analytics service on port 8000 was stopped after testing, leaving that port free. The web listener had stopped during an earlier production build and was restored. The API was restarted from the normal `apps/api/bin/Debug/net10.0` development build. The exact PID values are session-specific. After adding return-event history to the API projection, the rebuilt seller return-list endpoint returned 200 with an empty list; a nonempty history response was not separately exercised after cleanup.

Manual routes: `http://127.0.0.1:3000/account/reviews?tab=pending`, `http://127.0.0.1:3000/dashboard/new-products/reviews`, `http://127.0.0.1:3000/dashboard/new-products/returns`, and `http://127.0.0.1:3000/new-products/{publishedProductId}`. For an eligible order, verify submission, refresh persistence, public distribution, store-scoped feedback, notification count, duplicate conflict and seller decision. Use two distinct authenticated accounts; do not promote a genuine order to delivered solely for testing.

Cross-marketplace handover: RELAY/FORGE/HAVEN may reuse `app.review` identity, status, rating and notification infrastructure, but each mode needs its own verified interaction FK, eligibility and actor rules. This group adds only TROVE order-item eligibility and return semantics.
> 2026-12-11 update: the project lead approved a configurable seven-calendar-day TROVE request window measured from confirmed delivery, plus physical receipt/disposition and refund obligation records. The historical BE-NPM-09 scope below describes the earlier slice. See [TROVE operational refinement](TROVE_OPERATIONAL_REFINEMENT.md) for current source and verification limits.
