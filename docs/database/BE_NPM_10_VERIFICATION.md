# BE-NPM-10 — TROVE seller analytics verification (2026-12-11)

## Scope and source

The seller dashboard (`/dashboard/new-products`) already uses the authenticated dashboard analysis endpoint for NPM-08. The TROVE insights route (`/insights/new-products`) shows the existing public persisted catalogue analysis and additionally requests seller-scoped persisted records through `GET /api/seller/trove/insights`; ASP.NET Core sends bounded, read-only source rows to FastAPI `POST /v1/trove/seller-insights`. Python/Pandas/NumPy calculate the descriptive response. The browser never calls FastAPI or private Supabase tables directly.

| Approved area | Source and calculation | UI | Status |
| --- | --- | --- | --- |
| NPM-08 seller dashboard | Existing `TroveAnalyticsEndpoints`, `seller_dashboard.py`; recorded completed-order value, quantity statistics, status and category charts | Seller Center overview | Implemented; previously tested |
| DS-02 catalogue and stock | `product_listing`, active `listing_variant`, standard or seller-custom category; current effective stock and exclusive lifecycle classification | Category bars, availability, price statistics | Implemented in new seller insight path |
| DS-02 orders | `sales_order`, `sales_order_item`; placement-week count, completed quantity, order status and completion/cancellation rates | Weekly line, category bars, status ring | Implemented in new seller insight path |
| DS-02 financial | `payment` matched to order state, amount and PKR currency; `trove_refund_resolution` states; exact Decimal arithmetic | Whole-store financial summary | Implemented; no profit claim |
| DS-02 feedback | Published TROVE reviews only, including star-only reviews; weighted by review count | Rating distribution and average | Implemented |
| NPM-15 return reasons | `return_request` with item category; request Pareto and category × reason counts | Reason bars and category/reason heatmap; separate seller returns page also has monthly trend | Implemented; requests do not imply physical return |
| Product insight | Seller-owned product filter checks ownership before extraction; order-item snapshot quantity and review ID links | Product selector, top completed units | Implemented, read-only |
| Promotion analysis | Existing authenticated promotion analysis path and `promotion_analytics.py` | Seller promotion workspace | Existing implementation; not duplicated |
| Public catalogue analytics | Existing `/api/analytics/trove/browse` over discoverable listings only | Public price distribution, availability by category and supply indicators | Implemented; distinct from seller-private results |
| Public marketplace-wide commercial analytics | No approved public aggregate authorization/extraction contract | No private sales, payment or return data shown publicly | Outstanding boundary |
| Engagement/conversion | Product views and cart-add events are not a historical, compatible cohort | No conversion graph | Outstanding instrumentation; no invented history |

## Definitions

- Order date filters use order placement date in `Asia/Karachi`; the database stores UTC timestamps. Reviews use their own creation dates. Inventory is current state and cannot be reconstructed for an earlier date without a stock ledger.
- Completed-order value = sum of order `total` in completed or post-completion return states. It is an order-value measure, not cash received.
- Gross collected = sum of `payment.amount_minor / 100` where the payment and order states agree on `sandbox_confirmed` or `offline_recorded`. Pending COD and Safepay attempts are excluded.
- Settled merchandise = sum of `subtotal − discount_total` for those settled orders. Cancelled-order value is the sum of cancelled order totals and is not labeled collected.
- Completed refunds = sum of refund resolution amounts in `provider_confirmed` or `offline_recorded`. Pending refunds are reported separately. Net collected = gross collected − completed refunds. Offline recording is not gateway verification.
- Completion rate = distinct completed-outcome orders / distinct orders; cancellation rate = distinct cancelled orders / distinct orders. Return rate = distinct completed-return orders in the completed-order cohort / distinct completed-outcome orders. A requested return is not a completed return.
- Listing availability = available published listings / (available published + sold-out listings). A published listing with effective stock zero is classified sold out. Draft/deactivated listings do not contribute to available units.
- Reserved units = quantities on current, unexpired pending Safepay orders whose inventory was not restored. Received return units include requests in `received` or `completed`; restocked units use the recorded seller disposition, and non-restocked units are the remainder.
- Average rating = sum of published eligible star ratings / count of those reviews. No product-level averages are averaged together.
- Standard deviation uses the population convention (`ddof=0`). Correlation requires at least three product observations; IQR outlier counts require at least eight. Correlation is descriptive and does not imply causation.

## Security, database and network

`TroveSellerInsightsEndpoints` resolves the seller's store from the validated bearer identity, checks product ownership, parameterizes every SQL filter, caps row counts, and reads all source tables in one repeatable-read, read-only transaction. A seller cannot pass a store ID. Dates, category, product UUID and status are validated. Results are forwarded only by the API to the configured internal analytics service; FastAPI has no database credential. The page fetches with `cache: no-store` and does not persist analytical records in browser storage. No migration or role grant was needed. Existing store/status and order/store indexes remain in use; the product query plan was checked read-only against the hosted database.

## Checks executed

- `dotnet build apps/api --no-restore -p:OutputPath=<workspace>/.tmp/be_npm10_build_live/ -v:q` — succeeded, zero warnings/errors. Separate output avoided the running executable lock.
- `npm run typecheck` — succeeded after the web changes.
- `npm run build` — production build completed successfully with the existing workspace-root lockfile warning; `/insights/new-products` was generated.
- The analytics virtual environment ran `python -m pytest tests -q -p no:cacheprovider`: 30 passed, with one dependency deprecation warning. Cases include empty data, incomplete drafts with null price/stock, settled and pending refunds, PKR/amount consistency, completed versus approved returns, duplicate IDs and FastAPI contract behavior.
- Supabase MCP reauthentication succeeded and identified project `ddjwwkhvtcmuwkjjukbk`; read-only SQL worked. Supabase JWKS HTTPS returned 200. The isolated corrected API returned 200 for `/health`, `/health/db` and authenticated `/api/auth/me`; the old API was replaced on port 5000 with the corrected build and again returned 200 for health and database checks.
- Authenticated seller insights on port 5000 returned `available`: 40 seller products (19 available published, 2 sold out, 14 drafts, 5 deactivated), 3 orders, 326 available units, and Rs 492,099 gross collected. Independent read-only hosted SQL matched 40 products, 3 orders, 326 units and 49,209,900 paid minor units. Draft, published and empty-period filters returned 200; unknown product returned 404; malformed date returned 400. The dashboard analysis and public browse analysis also returned 200. With analytics intentionally stopped, seller insights returned 503; the service was then restarted.
- Existing public browse analytics returned 200 with 21 eligible persisted product observations. Authenticated headless Chrome sign-in through `localhost:3000` reached the insights page and displayed private financial metrics; desktop and 390-pixel mobile views had no horizontal overflow. A `127.0.0.1` attempt was blocked by Next.js dev-origin protection; the configured `localhost` origin worked.
- No database state changed during this group's acceptance. The earlier product join/variant plan was checked with `EXPLAIN`; a new plan for every final extraction query was not captured.

## Limitations and follow-up acceptance

Cross-seller denial could not be exercised with a second seller because the hosted project currently has only one store with listings. Seller identity resolution, absence of a caller-supplied store ID, and unknown-product 404 were verified, but those do not substitute for a two-seller test. Public marketplace-wide commercial analytics, historical engagement/conversion, and historical inventory snapshots require approved data/authorization contracts or new event instrumentation; none is represented as existing data. No genuine payment, refund or webhook event was initiated for this analytics group.
