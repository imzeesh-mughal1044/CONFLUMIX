# Safepay financial initialization root cause — 2026-12-21

## Confirmed failure and correction

The lead-approved real diagnostic request returned HTTP **500** in **1,156 ms** with this exact provider response:

```json
{"data":null,"status":{"errors":["unsupported meta key contribution_id"],"message":"fail"}}
```

This identifies a provider payload-contract defect, not a failure of the history button or a simulated UI assertion. The previous shared client sent `contribution_id`/`marketplace` for HAVEN, `assignment_id`/`marketplace` for FORGE and `order_id` for TROVE/RELAY. HAVEN's direct money, TROVE/RELAY voluntary percentages and FORGE publisher/solver monetary contributions all use the HAVEN payment-subject transport, so all were exposed to the same unsupported key.

`apps/api/SafepaySandboxClient.cs` now sends **only `metadata.source="hosted"` and `metadata.order_id=<subject UUID>`** for every marketplace. The provider reference is generic; actual marketplace, subject type, ownership, amount and tracker associations remain in the existing payment tables. No subject is converted into a merchandise order. The established mode-specific return URLs and tracker-based worker dispatch remain intact.

The first hypothesis was missing `metadata.source`, which is required by [Safepay's Express Checkout guide](https://safepay-docs.netlify.app/build-your-integration/express-checkout/). The live diagnostic disproved that as the sufficient fix: with `source` present, the provider explicitly rejected `contribution_id`. The final correction also removes all unsupported keys. Successful Phase B reporter metadata contains the supported `order_id` reference.

## Existing financial records — preserve, do not blindly retry

Account: **rehan1159ravian@gmail.com**. Recipient: **Khidmat-e-Khalq** (`skill.learn1603@gmail.com`). Need: **Infinix smartphone for education administration [HAVEN-DEMO-05]**, `8c7a4bfb-d3a1-4078-b636-26fcb7714e3d`. All amounts below are **PKR 100.00**.

| Reference / contribution UUID | Created Asia/Karachi | Existing payment UUID | Recorded setup failure |
|---|---|---|---|
| `6df39a11-7f3b-4da6-a8cf-9b0a786cf3ef` | 21 Dec 2026 03:06:48 | `e2f3c7ab-c303-4a62-8b4e-8554646b8aef` | `setup_http_500` |
| `9a597791-68e7-48b3-b318-faf3c791e85b` | 21 Dec 2026 02:00:23 | `140be7ea-337e-4347-9ca6-f32ca2302c78` | `setup_uncertain` |
| `82c09e8f-5291-46e8-8428-b9055f78d156` | 21 Dec 2026 01:51:58 | `ba2a5a0a-8435-41c9-b34b-f95d538a3c3d` | `setup_uncertain` |

All three have `reconciliation_required`, a single corresponding unresolved attempt, no saved tracker and no verification timestamp. None was reset, deleted or retried against the provider. The new record supplies direct historical evidence of HTTP 500; the earlier records retained no detailed response. The diagnostic confirms how the same old HAVEN metadata is rejected, but must not be represented as an individual provider verification of those older records.

**None of these existing contributions can currently be declared safe to resume.** No tracker is available for a reporter GET. The merchant dashboard/support must establish the outcome of the original requests; HTTP 500 alone is not proof that a provider left no partial session.

For the Safepay Sandbox dashboard/support, provide the full contribution/payment UUIDs above, PKR 100 / 10,000 minor units, currency PKR, account email, and request times in UTC: **20 Dec 2026 22:06:48**, **21:00:23**, **20:51:58**. Ask for any payment/tracker created by these setup requests, its exact outcome and merchant reference. A tracker may be associated only after authoritative reference/amount/currency verification; amount/time alone is insufficient. Do not send passwords, API keys, card details or tokens in chat.

## Successful sponsorship comparison

Phase B **A7609F56** (`a7609f56-7ddf-459f-80fc-6fc2c27175a7`) remains `sandbox_confirmed`. TROVE order `c6b7125c-19a8-4701-8023-3989a6172539`, payment `bf2fa263-0c6d-488b-ac0c-227977a4f563`: genuine read-only provider verification returned **TRACKER_ENDED / PKR 54,999.00**. Its provider metadata uses `order_id`. No payment, refund, inventory, address, fulfillment or sponsorship state was modified.

## Diagnostic authorization and evidence

The lead explicitly approved one diagnostic checkout session, stopping before card entry/payment. The first request used unique diagnostic reference `e74b0937-5fcc-4aa1-8586-c78b321bf640`, amount PKR 100, and returned the unsupported-key response above. No tracker or hosted URL was returned. Its sanitized response is retained separately from private session material.

The lead then explicitly approved one corrected diagnostic request using the same reference. With only `source` and `order_id`, the **real provider returned 201 for setup (878 ms), 200 for checkout authentication (375 ms), and 200 for the reporter GET (422 ms)**. A real hosted URL was generated on `sandbox.api.getsafepay.com`; the reporter returned **TRACKER_STARTED / 10,000 minor units / PKR**, with matching tracker. No card/charge call was made. This directly verifies the corrected provider initialization; it is not a simulated response. Diagnostic references must never be attached to the lead's existing contributions or used for a genuine contribution payment.

## Changed files and checks

- `apps/api/SafepaySandboxClient.cs`: supported provider metadata for all modes.
- `tests/backend/HavenSharedPaymentContractChecks/Program.cs`: requires `source`/`order_id`, checks subject identity and rejects unsupported metadata, while retaining isolated return contracts.
- Documentation: this report and dated handover entries.

API and transport test build passed with zero warnings/errors. **32 targeted shared transport/return checks passed**, all mocked; these are separate from the real HTTP 500 diagnostic evidence. The shared API fix was loaded through the approved bounded session-pool launcher. No frontend changes, comprehensive suite, migration, permission change or Git operation was performed. Existing workers still resolve subjects by persisted tracker associations, not by trusting browser return metadata.

Shared-module coordination for Faria: this is the exact handover scope authorized by the lead's request to fix initialization across HAVEN/TROVE/RELAY/FORGE. Only the provider metadata object changes; keys, merchant configuration, amount calculation, currency, endpoints, authentication, return URLs, webhook validation and database architecture are retained.


## Final targeted evidence

All three original contribution row snapshots match their pre-correction snapshots exactly. The real diagnostic is a separate unpaid provider-only session; no financial database row was created for it. The original successful sponsorship remains confirmed and its reporter still returns TRACKER_ENDED. The existing 25 authenticated ownership/scope/no-tracker guard checks passed after loading the fix. Final web/API/analytics/database health checks all returned HTTP 200. Services remain running on ports 3000/5000/8000.

The real hosted page returned HTTP 200 with title Safepay Checkout and visibly displayed Rs.100.00. No email, card details, Pay or Cancel action was entered/clicked. All non-read browser requests were blocked; the observed blocked writes were analytics requests. This verifies actual provider-hosted rendering rather than a mocked button.

The first frontend restoration was interrupted by the pre-existing Next.js security advisory; an unchanged retry restored it. No dependency upgrade or Git operation was performed.

Evidence: [provider rejection](evidence/haven-financial-metadata-20261221/diagnostic-results.json), [real corrected setup/authentication/reporter result](evidence/haven-financial-metadata-20261221/corrected-diagnostic-results.json), [real hosted page](evidence/haven-financial-metadata-20261221/hosted-checkout.png), [browser verification](evidence/haven-financial-metadata-20261221/browser-results.json), [preservation and health](evidence/haven-financial-metadata-20261221/preservation-health.json). Checkout authentication material is retained only in the private temporary diagnostic file and is excluded from published evidence.
