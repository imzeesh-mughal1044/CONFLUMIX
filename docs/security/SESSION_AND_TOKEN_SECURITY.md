# Sessions and token boundaries — 29 December 2026

Current flow: browser Supabase SSR client → cookie session/PKCE → API bearer token → signature/issuer/audience/lifetime verification → immutable account and domain ownership checks. Cookies are JavaScript-readable because the current browser SDK maintains refresh; SameSite and HTTPS Secure handling remain environment-aware. This is **not HttpOnly compliance**. The [provider SSR guidance](https://supabase.com/docs/guides/auth/server-side/advanced-guide) explains these browser dependencies.

API validation now explicitly requires signed tokens and signing-key validation in addition to existing issuer/audience/lifetime checks. Existing HMAC algorithm allowlist and JWKS configuration remain; fresh rotation/algorithm-negative acceptance is not claimed from a successful normal login.

`signOutAccount` now requests Supabase **local** scope, matching the existing current-session settings UI. It clears local snapshots and emits the existing session event. It does not intentionally revoke the owner's other devices. Provider refresh revocation is distinct from immediate API access-token revocation: the API still verifies issued JWTs offline, so a valid issued token may remain usable until expiry. No immediate-revocation claim.

Auth/protected frontend responses receive private/no-store and no-referrer. Existing SSR refresh cache headers and callback propagation remain. The continuation adds explicit cookie-authenticated `/auth/security` POST actions with exact Origin/fetch-metadata checks, bounded JSON, verified identity/claims, factor ownership, recent-authentication policy, abuse budget and no-store responses. Marketplace writes retain ASP.NET bearer authorization. This is not activation of a full BFF migration.

## Continuation implementation and current limits

Optional TOTP enrollment/challenge/verification/factor management, assurance display, password-change controls and recovery guidance use the supported Supabase SDK. Server actions require recent verified timestamped AMR and fresh AAL2 where applicable;19 isolated assertions cover CSRF, eight-character enforcement, confirmation, body limits, recency, foreign factors, step-up and throttling. Browser provider-write fixtures are separately reported; no real factor or genuine password changed.

`SupabaseJwtPolicy` is the actual ASP.NET validation policy: JWKS allows ES256/RS256; the explicitly configured legacy path retains HS256. Fourteen ephemeral-key functional assertions cover signature, issuer, audience, expiry, not-before, unsigned/malformed rejection, algorithms, key-set rotation and one-minute clock skew. Live configured seller JWTs also pass the API. No provider key changed; live provider rotation/outage remains distinct from local fixtures. [Supported signing algorithms](https://supabase.com/docs/guides/auth/signing-keys).

Identity and allowlisted seller/organization metadata share simultaneous browser work only. Immutable-account keys,32 pending bound,20s metadata deadline, independent cancellation/clones and generation invalidation protect account switching. Logout/successful relevant mutations invalidate; server-runtime sharing is bypassed. Nine identity and eleven metadata fixture assertions pass. API authorization remains independent.

The [complete BFF/session migration design](BFF_AND_SESSION_MIGRATION_DESIGN.md) covers cookie attributes, refresh, Google/password flows, bearer forwarding, CSRF, media/uploads, local testing, costs, staged activation and rollback. Its isolated prototype passed20 assertions and has no active route. Current cookies remain JavaScript-readable. Local logout does not immediately revoke issued API JWTs. No global revocation, forced MFA or provider setting change occurred.

Direct provider APIs and unsupported email/administrative operations are not globally governed by the new application route. Hosted secure-change/MFA/recovery/session settings remain dashboard dependencies. Provider-wide enforcement/recovery acceptance is necessary before complete sensitive-action or HttpOnly claims. The earlier proposal below is superseded where this continuation records source/fixture completion.

## Proposed architecture gate — not activated

1. Inventory every browser Supabase call, direct API bearer call, PKCE callback and refresh dependency; capture account/OAuth compatibility first.
2. Introduce a supported server-managed auth/BFF boundary on an opt-in verification route/port. Server-side cookies carry the session, use HttpOnly/Secure/SameSite as appropriate, and never return refresh tokens to the browser. Do not simply mark current cookies HttpOnly.
3. Proxy domain requests server-side with bearer tokens and fixed allowlisted destinations. Preserve ASP.NET signature, ownership and lifecycle enforcement; a BFF is not an authorization substitute.
4. Protect cookie-authenticated mutations with Origin/fetch-metadata validation and reviewed CSRF protection. Do not rely on CORS alone.
5. Implement optional MFA enrollment, challenge, factor management and recovery acceptance using Supabase TOTP; wire login challenges before considering any server AAL policy. MFA enrollment alone is not enforcement. Provider settings and a safely tested recovery rollout are dependencies.
6. Implement supported recent-authentication for sensitive account actions. Evaluate provider-backed per-session checks on sensitive API operations; measure latency, outage behavior and bounded caching. No unrestricted auth-schema grants.
7. Verify existing email/password and Google OAuth accounts, refresh, multiple tabs, current-device logout, other-device preservation, account switching and cross-account cache isolation. Do not globally revoke sessions or change passwords for rollout.
8. Lead approves staged activation and a reversible switch back to the current boundary if compatibility fails. Keep old identities/history; retire the old flow only after acceptance.

This is a concrete design proposal, not operational MFA, reauthentication, immediate revocation or HttpOnly protection. Activation requires the assignment's explicit architecture/provider approval.

## Continuation evidence - 30 December 2026

Separate isolated BFF implementation and real existing-account compatibility are recorded in BFF_AND_SESSION_MIGRATION_DESIGN.md. `SESSION_REVOCATION_EXACT_PROPOSAL.md` now includes exact dedicated NOLOGIN/NOBYPASSRLS role/function/RLS SQL and rollback,61 isolated decisions and the measured restricted database round-trip floor. No migration, Auth data grant, global guard or session invalidation was activated. The live API still accepts correctly signed unexpired access JWTs after local refresh-session logout until expiry; do not claim immediate production revocation.


## Configuration 04 existing-session acceptance - 30 December 2026

Supported SDK genuine sign-in/getUser/refresh/local-only logout passes for all3 approved roles; issued token lifetime3600seconds observed without token export. Browser current logout preserves another approved session, same-browser identity switching/private no-store responses are verified in scoped evidence. Existing JWT policy14fixtures rejects expired/invalid tokens; this is not immediate revocation of a correctly signed unexpired JWT. Refresh reuse10/detection and AAL1-duration protections are lead-reported, not independently replay-tested. No global BFF/guard/session invalidation or genuine factor mutation. [Authentication report](CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md).


## Configuration07 isolated enforcement — 30 December2026

[Current proposal](CONFIGURATION_07_SESSION_REVOCATION.md) integrates actual JWT middleware with fresh bounded persistent authority, no positive cache and explicit in-flight boundary. Production-compatible SQL is prepared; no hosted execution and no normal route opt-in. Current-session/other-device/cutoff/restart/outage/concurrency pass in synthetic HTTP fixtures, not genuine PostgreSQL/provider revocation. Existing live access JWTs still rely on their normal expiry until a separately accepted rollout.


## Configuration08 boundary — 31 December2026 PKT

New separate Next pilot cookies are HttpOnly opaque handles; server SDK owns refresh/PKCE. Actual browser JavaScript cannot read the handle and no pilot token is put in local/session storage. Normal browser SDK cookies remain unchanged and readable as required by existing consumers. Current-session logout/second-device handling is synthetic-only; no genuine session invalidated. Config07immediate revocation remains disabled, so neither pilot cookie clearing nor this BFF implies immediate invalidation of already issued API JWTs. [Current report](CONFIGURATION_08_HTTPONLY_AND_BFF.md).
