# TROVE backend handover — BE-NPM-01 through BE-NPM-10

The current TROVE implementation has server-authorized seller onboarding, shop/category/listing management, published product discovery with private media delivery, promotions and import/export, persistent cart and single-store checkout, COD and Safepay Sandbox through shared payments, buyer/seller orders and fulfillment, saved addresses, notifications, review/return workflows, and descriptive analytics. Verify each workflow against its dated group record; a route alone is not proof of completed provider delivery or physical fulfillment.

## Read first

- [Payment contracts and other-mode extension boundary](CONFLUMIX_PAYMENTS_HANDOVER.md)
- [BE-NPM-08 payment acceptance and limitations](BE_NPM_08_VERIFICATION.md)
- [BE-NPM-09 post-purchase acceptance](BE_NPM_09_VERIFICATION.md)
- [BE-NPM-10 analytical definitions and checks](BE_NPM_10_VERIFICATION.md)
- [Development setup and service lifecycle](../DEVELOPMENT.md)

## Current boundaries

ASP.NET Core validates Supabase JWTs, resolves immutable account and seller/store ownership, performs transactional PostgreSQL mutations, and forwards authorized analytical source rows to private FastAPI. React calls only the API and renders results. PostgreSQL holds inventory, orders, payment/refund state, reviews and return records. Monetary analytical totals use settled payment records and exact Decimal arithmetic; order value is never labeled collected revenue.

The `GET /api/seller/trove/insights` contract is seller-private and read-only. Query parameters are optional `from`, `to` (`YYYY-MM-DD`, Pakistan calendar, maximum 731-day span), exact category name, seller-owned `productId` UUID, and listing `status`. The response has `status`, `definitions`, `counts`, `rates`, `finance`, `statistics`, `feedback`, `series` and `quality`. `finance` is null for category/product filters because a mixed-item order has no approved allocation formula. Empty observations and service failure are distinct. The API-to-Python endpoint is `POST /v1/trove/seller-insights`; clients must not call it directly.

## Outstanding evidence

Genuine provider-originated Safepay webhook delivery remains unverified; provider tracker recovery and synthetic signed webhook replay have separate evidence. BE-NPM-10 authenticated extraction, database totals, filters, service failure and responsive authenticated browser rendering passed on 2026-12-11. A two-seller denial test remains unavailable because the hosted project has one store with listings; unknown-product denial is verified. Historical product engagement, conversion and inventory trend claims need genuine instrumentation and compatible cohorts. Public marketplace-wide commercial DS-02 output needs an approved aggregate disclosure boundary. No machine learning or profit calculation is part of the implemented analytical scope.
