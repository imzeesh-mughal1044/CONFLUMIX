# Backward-compatible session boundary proposal — 29 December 2026

Status: isolated prototype verified; **not activated**. Existing browser authentication remains supported. Lead approval is required for activation, provider changes or session invalidation.

## Current dependencies

`lib/auth.ts` creates the browser Supabase SSR client, signs in with password/Google, reads access tokens for ASP.NET and refreshes cookie sessions. `proxy.ts`, `lib/supabase/request.ts` and `auth/callback/route.ts` refresh/exchange the same cookie format. Thirty-two service modules reference browser auth/session access; this is a source inventory, not thirty-two independently verified integrations. Examples include `task-api`, seller onboarding, TROVE checkout, RELAY offers/reservations, HAVEN organization/contribution/resource services and private media reads. `AccountSecurityControls` also uses supported MFA challenge/verification. Direct Storage uploads use the uploader's normal JWT and RLS.

Cookies remain JavaScript-readable because the browser SDK owns refresh and bearer forwarding. Adding HttpOnly to those cookies alone would break those consumers. [Supabase's SSR explanation](https://supabase.com/docs/guides/auth/server-side/advanced-guide) documents this dependency. This proposal moves refresh and forwarding together; it does not assert the current arrangement meets the blueprint's HttpOnly clause.

## Proposed complete boundary

| Flow | Server-managed behavior | Compatibility / verification |
|---|---|---|
| Email/password | Same-origin bounded POST; exact Origin/fetch metadata; supported `signInWithPassword`; server SSR cookie adapter only | Existing passwords unchanged; generic errors/provider limits; no returned tokens |
| Cookie storage | Separate opt-in cookie name, HttpOnly, HTTPS Secure, SameSite=Lax, Path=/; session-only unless remembered | Do not change or delete legacy cookies during pilot; no session-ID reuse between accounts |
| Refresh | Supported server SDK refresh in proxy/route; propagate every rotated cookie and no-store header; serialize same-session refresh within process | Test concurrent tabs/requests and refresh-token reuse handling; no raw token logs or cross-instance stale token cache |
| Google | Preserve PKCE, bounded internal `next`, provider state and existing `/auth/callback`; pilot callback writes pilot cookie only | Approved callback allowlist required before pilot OAuth acceptance; never accept caller-supplied external destinations |
| API | Fixed same-origin `/bff/api/*` adapter; verified `getUser`; server session bearer forwarded to configured HTTPS API | ASP.NET still validates JWT, ownership and lifecycle; no caller Authorization/Cookie forwarding; no redirects |
| CSRF | Exact Origin and Sec-Fetch-Site on all cookie mutations; JSON/multipart validation and size bounds; no GET mutations | SameSite is supplemental; CORS is not the CSRF control; production reverse-proxy host must be canonical |
| Private media | Same-origin participant-authorized BFF streaming; no-store; safe download name/MIME; abort downstream on disconnect | Do not introduce shared image optimization for private media; public media retains existing 60-second eligibility cache |
| Direct uploads | Replace direct browser Storage access with bounded server streaming after the existing ownership rules and optional scanner | Storage policies remain private; do not distribute privileged keys to browser; preserve media identity/references |
| MFA | Same provider enroll/challenge/verify/unenroll, server session cookies rotated after successful verification | Optional first; provider MFA/recovery acceptance and server assurance enforcement before mandatory rollout |
| Logout | CSRF-protected current-session local logout; clear pilot cookies, in-flight identity/profile state and private query caches | Other devices remain signed in; global logout is a separately approved explicit action |
| Test accounts | Existing external DPAPI/local credential readers submit ordinary pilot login form | No session export, copied cookies or JWT bypass; same immutable account/organization checks |

The isolated `tests/prototypes/bff-session-boundary.ts` implements the fixed-upstream forwarding, verified identity/session match, bounded mutation body, CSRF rejection, no-store response, redirect rejection, token/header filtering and cookie policy. `tests/frontend/bff-session-prototype.cjs` passed **20 fixture assertions**. It has no active route, hosted credentials or factor/account writes. It is not a full live OAuth/refresh migration acceptance.

## Session revocation

Local UI logout, provider refresh-token revocation, JWT expiry and immediate access-token rejection are different guarantees. Current API validation is offline: a previously issued valid JWT may remain accepted until expiry. Clearing browser state does not change that guarantee.

[Supabase's session guidance](https://supabase.com/docs/guides/auth/sessions) identifies the verified `session_id` claim and its corresponding `auth.sessions` row, while warning that row presence alone does not establish timeout validity. A future narrowly scoped server-owned session-validity function can check session existence, expiry/timeout policy and administrative revocation for sensitive operations. Do not grant the runtime role unrestricted Auth-table access. Proposed activation must review a least-privilege function/schema migration and measured provider/DB dependency cost together. Unknown/unavailable registry state fails closed on opted-in sensitive operations with 503; ordinary marketplace CRUD remains under the present approved policy until explicitly migrated.

The isolated prototype tests active/revoked/missing/expired/unavailable decisions. No global sessions were revoked and no immediate-revocation claim is made for the live API. A positive-decision cache would introduce a revocation window: start without it for sensitive operations; add only a documented, approved bound after measuring capacity. With four DB slots, avoid a new connection per nested component or private image; resolve identity once per request and release before analytical work.

## Rollout, costs and rollback

1. Baseline the approved email/password accounts, both FORGE roles, HAVEN ownership, Google callback, private media, checkout/return read surfaces and multi-tab refresh. Current browser acceptance is separately recorded; unconfigured Google/team identities remain unverified.
2. Introduce opt-in pilot routes/cookies on an isolated verification origin. No global cookie renaming, provider expiry reduction or blanket reauthentication. Run mocked unit tests plus approved pilot-account OAuth/refresh/MFA tests.
3. Migrate one typed service at a time behind its existing boundary; profile/eligibility remains fresh and server authorized. Replace browser token APIs only after every consumer is migrated. Avoid running both refresh owners for one pilot cookie.
4. Compare additional gateway hop/TTFB, memory/streaming, same-account concurrency, 401 recovery, upload/media and four-marketplace behavior. API connection pool remains four; BFF holds no DB pool and Python has zero DB connections.
5. Lead reviews evidence and approves a small opt-in cohort; publish recovery/support instructions before expansion. No purchase is assumed; added Vercel function/egress usage must be evaluated against the actual plan.
6. Roll back by disabling the pilot adapter/feature flag, restoring the prior typed transport and leaving legacy cookies/provider identities untouched. Pilot users can use normal sign-in. Do not globally revoke or reset accounts for rollback. Once old cookies are intentionally retired, rollback may require individual sign-in; that later irreversible step needs explicit approval.

## Continuation evidence - 30 December 2026

The authorized isolation is now executable in `tests/prototypes/bff-session-server.cjs` with the existing SDK adapter `bff-provider.cjs` and `scripts/Start-BffLaboratory.cjs --loopback-pilot`. A separate HttpOnly opaque cookie, in-memory per-session SDK vault, serialized refresh, CSRF, canonical host, fixed upstream, private buffered media and bounded owner-only upload adapters are implemented. A tiny pilot UI supports password and Google initiation; existing application routes/cookies are untouched.50 HTTP/provider fixtures pass; `continuation2/bff-live-status-final.json` records3 existing-account successes, actual concurrent pages, supported refresh, current-pilot logout, private HAVEN document reads and protected-schema Data API denial. Category status agrees with each authorized full configuration; wrong-mode access is rejected.

Google exchange and uploads are fixture-tested only: no real Google completion, factor change or Storage write was performed. Public shop uploads wait for private quarantine acceptance. The loopback cookie intentionally lacks Secure on local HTTP; production requires HTTPS/Secure. Vault state is memory-only and lost on restart; durable multi-instance storage/locking, streaming overhead and migration are rollout dependencies. No existing cookie/token was extracted, changed to HttpOnly or exported. Five real paired BFF reads include provider verification cost; they are not zero-overhead claims. Use the consolidated lead guide for the exact isolated UI/Google procedure and rollback.


## Configuration08 current implementation — 31 December2026 PKT

The laboratory now has actual Next route handlers under `/api/bff-pilot/*`, a server-only adapter and explicit pure boundary; the older unrestricted API-prefix Node laboratory is historical isolation, not a rollout allowlist. [Current A–O](CONFIGURATION_08_HTTPONLY_AND_BFF.md) supersedes its rollout preparation. New mappings are strict GET/HEADcohort plus fixture-only upload. Opaque HttpOnly/__HostHTTPSpolicy, synchronizer CSRF, canonical Host normalization and queue/expiry/bounds are tested; default-off normal path remains.110boundary fixtures, actual110/111 and private-document23/24; same existing matching503is sole live failure. No genuine logout/provider mutation. Process-memory vault and VERCELguard prevent claiming durable/multi-instance production acceptance; legacy tokens remain browser-readable until consumers migrate.
