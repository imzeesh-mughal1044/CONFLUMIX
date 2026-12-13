# Shared Safepay Sandbox configuration verification

Recorded: 13 December 2026 (Asia/Karachi).

## Outcome and evidence boundary

**PASS: the existing shared Sandbox credentials and provider connectivity were successfully verified.** The existing provider adapter verified two previously confirmed Sandbox attempts without initiating a payment, refund, checkout session or credential regeneration.

This document records the immediately preceding configuration-verification task. Its HTTP results and service status describe that verification window, not a new test run or a guarantee of future service availability. It contains no credential values, tokens, payment/tracker identifiers, raw provider responses or raw verification logs.

References: [payment integration handover](CONFLUMIX_PAYMENTS_HANDOVER.md), [purchase verification](BE_NPM_08_VERIFICATION.md), [fulfillment refinement](BE_NPM_08_REFINEMENT.md), and [local development](../DEVELOPMENT.md).

## Configuration binding

The API project is `apps/api/Conflumix.Api.csproj`. Verification used the existing API assembly and the ASP.NET Core Development configuration builder with the API content root and application identity. Presence and winning-provider checks confirmed that the configured keys below resolve from the API project's existing .NET User Secrets, rather than a verification-specific credential configuration. Secret values were neither printed nor copied into this document.

| Configuration key | Verified result |
| --- | --- |
| `Safepay:Environment` | Present in User Secrets; Sandbox selected. |
| `Safepay:ApiKey` | Present in User Secrets; existing adapter merchant-key format validation passed. |
| `Safepay:SecretKey` | Present in User Secrets. |
| `Safepay:WebhookSecret` | Present in User Secrets; signing-secret configuration available. Its distinctness from other secret values was not compared. |
| `Safepay:ReturnBaseUrl` | Unset. Existing adapter default `http://localhost:3000` applies and passes its loopback-HTTP/HTTPS URL validation. |
| `ConnectionStrings:Conflumix` | Present in User Secrets; database connection succeeded. |
| `Supabase:Url`, `Supabase:JwtIssuer` | Present in User Secrets; expected CONFLUMIX project/issuer checks passed. |
| `Supabase:PublishableKey`, `Supabase:SecretKey` | Presence verified in User Secrets; values not disclosed. These presence checks do not independently certify every Supabase operation. |
| `Supabase:UseJwks` | Effective JWT configuration selects JWKS validation. |

`SafepaySandboxClient.IsConfigured` returned true. The checks model the existing Development configuration binding; they do not inspect the private configuration snapshot of an already-running process. The existing API was reused without restarting it.

Keep Safepay credentials and the webhook signing secret in API User Secrets or the deployment secret store. Never put them in `NEXT_PUBLIC_*`, tracked settings, URLs, documentation or logs. A deployed return destination must satisfy the adapter's HTTPS requirement; the loopback default is for local development.

## Actual verification results

| Check | Result and practical limit |
| --- | --- |
| API availability | Existing CONFLUMIX API was running; `GET /health` returned HTTP 200. No replacement service was started. |
| Database health | `GET /health/db` returned HTTP 200. A separate read-only connection confirmed the restricted API database role, rather than an owner connection. |
| Supabase project | Configured project URL matched `ddjwwkhvtcmuwkjjukbk`. |
| Supabase identity discovery | Expected issuer's OpenID discovery returned HTTP 200. |
| Supabase signing-key discovery | The discovery-advertised JWKS URL was checked to remain under the expected issuer and returned HTTP 200. |
| Authentication boundary | Anonymous `GET /api/auth/me` returned HTTP 401, as required. This does not prove successful authenticated profile synchronization or end-user sign-in. |
| Existing provider adapter | `SafepaySandboxClient.FetchAsync` successfully performed read-only reporter requests for two existing confirmed Sandbox attempts. No `StartAsync` or `ResumeAsync` call was made. |
| Tracker verification | Both provider tracker identities matched their saved attempts. Identifiers are intentionally omitted. |
| Monetary verification | Both provider amounts matched persisted PKR minor-unit amounts; currency matched PKR. Amount values are intentionally omitted. |
| Confirmation verification | Both reporter responses indicated the confirmed terminal state expected by the existing implementation. No payment/order state update was issued. |

Saved attempts were selected from existing confirmed Safepay Sandbox records associated with TROVE payments. Database reads ran in an explicitly read-only transaction that was rolled back. Provider results were compared in memory. The assessment issued no database writes and created no persistent test records or new provider events.

## Reusable services and contracts

| Source | Existing responsibility |
| --- | --- |
| `apps/api/SafepaySandboxClient.cs` | Sandbox tracker setup, hosted checkout URL construction and reporter lookup. Only reporter lookup was exercised in this verification. |
| `apps/api/TroveCheckoutEndpoints.cs` | Authenticated quote and checkout, authoritative totals, checkout idempotency and reservation. Not invoked to create an order during verification. |
| `apps/api/TroveOrderEndpoints.cs` | Buyer-scoped verification/resume and seller-scoped offline COD settlement. Mutating operations were not invoked. |
| `apps/api/SafepayWebhookEndpoints.cs` | Signed provider-event ingestion at `POST /api/payments/safepay/webhook`. |
| `apps/api/SafepayEventWorker.cs` | Persisted-event processing and provider reporter reconciliation; current processing is TROVE-specific. |
| `apps/web/src/services/trove-commerce-api.ts` | Existing authenticated commerce request boundary and payment/order response types. |
| `app.payment`, `app.payment_attempt`, `app.payment_provider_event` | Existing private payment, attempt and provider-event persistence. No duplicate payment infrastructure is needed. |

Existing buyer verification and resume routes are `POST /api/trove/orders/{orderId}/verify-safepay` and `POST /api/trove/orders/{orderId}/resume-safepay`. The verification route can persist state, so this assessment used the adapter's read-only reporter method instead. The provider adapter currently embeds TROVE order metadata and return destinations; reuse by another marketplace still requires approved domain-specific adaptation.

## Webhook configuration and verification boundary

The existing webhook implementation requires:

- Server-only `Safepay:WebhookSecret`, separate in purpose from the merchant API secret.
- `X-SFPY-SIGNATURE` validation using HMAC-SHA512 over the raw request body and constant-time comparison.
- Merchant-key validation, private event persistence and event-token deduplication.
- A reachable registered public HTTPS destination for the existing webhook route. Development Quick Tunnel hostnames are temporary.
- The documented Sandbox `payment.succeeded` and `payment.failed` subscriptions, version `2.0.0`.
- Reporter confirmation of tracker, currency and amount before business settlement; redirect parameters alone are not payment evidence.

The signing-secret presence and existing implementation were verified. The registered Safepay endpoint, current public reachability and saved subscription settings were not inspected or changed. No signed replay was sent. Hosted inspection found no saved provider-event rows in this verification window. Genuine provider-originated webhook delivery therefore remains unverified; successful reporter checks do not resolve that limitation.

Historical synthetic replay and provider-reporter acceptance are documented in the linked handover. They are not represented here as newly executed webhook tests.

## Remaining integration requirements

There is no demonstrated local Sandbox credential or reporter-connectivity blocker. Remaining boundaries are:

1. Genuine webhook delivery and stable public HTTPS reachability require separate verification without silently changing the registered endpoint.
2. Successful user sign-in, valid-session API authorization and profile synchronization were not replayed in this task.
3. FORGE payment timing, participant ownership, immutable settlement subject and cancellation/revision effects need approved domain contracts. Assignment agreement is not evidence of payment settlement.
4. HAVEN monetary contributions require approved contribution/partial-allocation accounting and donor/organization authorization. Physical handovers remain a separate workflow.
5. Hosted payment checks currently support TROVE order and RELAY transaction subjects, not FORGE assignments or HAVEN contributions. Any extension requires Zeeshan's coordination and a separately approved migration; none was applied here. Earlier TROVE-only wording in the original handover is historical.
6. Sandbox verification does not establish production payments, payouts, refunds or escrow capability.

## Preservation and service lifecycle

The existing frontend, API and analytics listeners on ports 3000, 5000 and 8000 were identified and preserved. API/database HTTP health was verified as above; frontend/analytics HTTP health was not independently exercised in this configuration task. No services were started, stopped or restarted.

No application code, configuration, credentials, database schema, registered webhook endpoint or database records were modified by the verification. No payment or refund was initiated. No Git operation was performed during that verification. Temporary diagnostic files and raw output are not included in this document or its handover inventory.
