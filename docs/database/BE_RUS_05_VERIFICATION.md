# BE-RUS-05 — individual selling and RELAY negotiation verification

> Subsequent professional RELAY purchase, fulfillment, return and review work is recorded in [BE-RUS-06](BE_RUS_06_VERIFICATION.md) and [BE-RUS-07](BE_RUS_07_VERIFICATION.md). The later implementation supersedes the transaction limitations recorded below for professional items; personal commerce remains separately scoped.

Date: 2026-12-12. Project: `ddjwwkhvtcmuwkjjukbk`. This document records observed source and hosted behavior. Accepted offers are agreements and temporary holds, not completed sales, payments, inspection or handover.

## Implemented contract

- An active ordinary account can create and manage a personal RELAY item through `/api/account/reuse/listings`. Ownership is `owner_user_id`; professional records continue using `seller_profile_id`, active participation, store and category configuration. The hosted migration requires exactly one owner representation. Personal items have quantity one and use active parent RELAY categories and their required reference attributes.
- `/reuse/start-selling` offers personal or shop selling. Personal authoring and management are under `/account/reuse/listings`; professional Seller Center routes remain separate. Both use the existing media, listing and public discovery infrastructure. Personal listings may declare cash at handover, COD or Safepay as options; no payment is initiated.
- `/api/reuse/offers` stores one private buyer/listing thread while open. Submission, counter, acceptance, rejection and withdrawal use authenticated participants, server-derived ownership, ordered events, version checks and a listing row lock. Only the other party can respond to the latest pending proposal. Acceptance snapshots the accepted offer ID and amount, creates one exclusive active reservation and marks the listing reserved. The approved hold is 24 hours.
- A server worker checks expired reservations each minute, releases the listing, closes the negotiation as expired, records the expiry event and sends recipient-scoped persistent notifications. It does not create a purchase or payment.
- Professional seller analytics now sends authorized offer rows to Python. Python counts distinct submitted negotiations, accepted agreements and proposal amounts, with acceptance rate defined as ever accepted / submitted negotiations. It does not label an agreement as revenue or sale.

## Hosted schema and security

- Migration `20261212170000_be_rus_05_personal_selling_negotiation.sql` applied through Supabase MCP after checking hosted history, constraints, private grants and Storage policies. Hosted postflight found zero grants on the new event table to `anon`, `authenticated` or inherited application role.
- Existing professional listing records were preserved. Public discovery and detail accept active personal or eligible professional records only; private draft and deactivated records remain excluded. Personal display name follows public-profile consent, otherwise a generic label; no contact, residential address or identity document is returned.
- The API uses the existing Supabase JWT and restricted database login. No browser database privilege, second auth system, payment integration or public Storage bucket was added.

## Acceptance evidence

- API build passed with 0 warnings and 0 errors. Frontend typecheck and production build passed. Frontend lint passed with 0 errors and 4 existing warnings in unrelated files. Full Python analytics suite passed: 36 tests, 1 dependency deprecation warning. `git diff --check` passed.
- Two existing approved demo accounts were used without revealing credentials. Authenticated reads passed for personal categories, professional owned listings, public discovery, seller offer lists and Python analytics. A non-owner professional listing read returned 403/404; own-listing offer returned 400.
- A temporary personal draft was created, read, counted in management and removed. A second account could not read another account's personal draft. A published temporary personal item appeared through the public detail API with `sellerPathway=personal` and `sellerType=individual`.
- Two-account negotiation passed submit, seller counter, buyer rejection, ordered history, participant inboxes and stale version conflict. A separate accepted offer preserved the agreed PKR amount, created one active reservation and marked the personal listing reserved. The expiry worker returned the listing to active and changed the reservation and negotiation to expired with exactly one expiry event.
- Desktop 1280px and mobile 390px Chrome checks passed the selling choice, signed-in personal listing form, personal management, offer form and overflow assertions. Both approved accounts' private public-profile URLs returned 404 as required by their current privacy setting. The temporary database rows, notifications, private images and Storage objects were removed; hosted zero-count postflight confirmed cleanup.

## Remaining limits

- Fixed-price purchase intent and reservation cancellation belong to BE-RUS-06; RELAY payment, transaction, inspection, delivery, refunds, returns and reviews belong to later groups. A seller-declared payment option does not enable checkout.
- The persisted `/api/reuse/personal-sellers/{userId}` endpoint and `/users/[userId]` view expose a public name, bio, city/locality and up to 24 active personal items only when `public_profile_enabled` is true. Listing detail links the profile only with that consent. The positive consent case has not been live-tested; existing demo privacy settings were not changed.
- Pending offers have no approved expiry duration. They remain open until participant action or material listing change makes a response conflict. The system does not invent a deadline. Multiple-buyer racing acceptance, simultaneous browser sessions and long-running load testing were not executed; row locking and the unique active-reservation index are the source safeguards.
- Browser visual review covered the personal entry/form/management at two widths; professional Seller Center offer inbox and the full accepted-offer UI were not visually inspected with persisted records. No test record is retained to fabricate those states.

## Final local service status

The project lead previously requested services available for manual acceptance, so the latest web service remains on `localhost:3000` and the latest API on `127.0.0.1:5000` with `/health` and `/health/db` returning 200. An existing analytics process on `127.0.0.1:8000` was left untouched. The updated temporary Python analytics service runs on `127.0.0.1:8001`, and this API instance uses `Analytics__BaseUrl=http://127.0.0.1:8001`; both analytics health routes return 200. Port owners were identified through `netstat`. Final hosted counts were 13 original RELAY listings, zero personal test listings, zero negotiations and zero active reservations.
