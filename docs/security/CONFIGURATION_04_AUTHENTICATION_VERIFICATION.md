# Configuration 04: authentication verification

30 December 2026 (Pakistan time). This report separates actual hosted observations, lead-reviewed settings, source/isolated tests and unavailable genuine-provider acceptance. No provider setting, password, factor, identity link, migration, role, payment or global session/BFF policy was changed.

## Indexing assignment closed as directed

Index selection/evaluation is complete. **Duplicate removal is deferred by the lead**, not an action awaiting execution in this assignment. Both `app.idx_promotion_store_enabled` and `app.ix_promotion_store_schedule` remain. Task-entry MCP verifies420app/ref indexes and all83 migration entries. No DDL, history repair or database client installation occurred. The earlier concurrent execution/reconciliation proposal is historical and is not authorization to proceed.

## A. Development restoration

All3000/5000/8000 listeners were absent before startup. The approved root `npm run dev` launcher was started once with hidden window and external ownership/log evidence. Existing API/analytics launch scripts and the restricted database connection were reused. Initial restoration health: web3000, API5000 `/health`, API5000 `/health/db`, analytics8000 `/health` all200. The first web request compiled; its15.8second timing is not a warm/production benchmark.

User Secrets retain Configuration01 VerifyFull and the protected external root CA. Runtime session5432, max pool4/min0, idle30/pruning5, reset-on-close, timeouts and restricted credentials are unchanged. No SSL enforcement switch was changed. The previous pooler/backend TLS limitation remains separate from successful certificate-verified client connectivity. Final listener health and ownership are recorded below.

## B. Hosted authentication settings

Authorized mechanisms used: public Supabase Auth `/auth/v1/settings`, genuine existing-account supported SDK authentication/user verification/refresh/local logout, read-only factor/assurance APIs, and aggregate-only MCP catalogue queries. This session exposes no Auth Management configuration reader; database SQL is not a supported substitute for reading the Auth service's private configuration. No server files, OAuth credentials or management tokens were extracted.

| Setting | Lead-reviewed value | Independent evidence |
|---|---|---|
| Minimum password | 8characters | **Lead-reported**; public settings omit this value. UI/Next security boundaries verified8Unicode code points; hosted new-password enforcement not tested on genuine accounts |
| Email OTP expiration | 600seconds | **Lead-reported**, not exposed by public settings |
| Email OTP length | 8digits | **Lead-reported**; no recovery/signup email sent |
| Secure email change | Enabled | **Lead-reported**; no genuine email changed |
| Auth rate limits | Existing values retained | **Lead-reported**; one real invalid-password rejection and isolated429 UI/local-limiter tests, no hosted exhaustion |
| Access-token expiration | 3600seconds | **Independently observed** from non-secret supported SDK issuance metadata for all3 accounts; no JWT/token exported |
| Refresh-token reuse interval | 10seconds | **Lead-reported**; no refresh-token extraction/replay experiment |
| Compromised refresh-token detection | Enabled | **Lead-reported**; normal SDK refresh passed, not proof of reuse-detection enforcement |
| TOTP MFA | Enabled | **Lead-reported setting**; actual factor lists readable, all3 configured accounts have zero TOTP factors/AAL1 |
| AAL1 session-duration protection | Enabled | **Lead-reported**; no verified-factor identity available for genuine AAL1/AAL2 expiry acceptance |
| CAPTCHA | Deferred | Explicit lead decision; no integration added |
| Leaked-password protection | Unavailable on plan | Lead-reported entitlement; no upgrade or unsupported rejection claim |
| Email confirmation | Temporarily disabled | **Independently observed** public `mailer_autoconfirm=true` |
| Email/password provider | Enabled | **Independently observed** public `external.email=true` and3 genuine sign-ins |
| Google provider | Enabled | **Independently observed** public `external.google=true`; successful Google callback remains separate |

Public settings return200 and omit password-minimum/OTP policy fields. Null/unavailable inspection is not failure of the lead's configuration and is not independent confirmation. Do not reconfigure values already supplied merely to obtain a test.

## C. Password acceptance

Shared `lib/validation.ts` enforces **8Unicode code points and at most72UTF-8 bytes**, without truncation or forced character classes. Registration, reset completion and voluntary security-change forms reuse it. Next `/auth/security` repeats new-password and confirmation validation before provider mutations and checks verified identity/claims, recent AMR and conditional AAL2. Supabase owns account password hashing; the separate approved local demo store is encrypted automation configuration, not a replacement account/password database.

Password recovery initiation is email-only; it does not create a password. Reset completion uses the shared validator. Its current browser boundary was exercised using an existing signed-in session with the update intercepted; **genuine recovery-email delivery, link expiry/single-use and hosted password change were not exercised**. No genuine password was reset or changed.

| Coverage | Executed result |
|---|---|
| Pure password/public-key/cache/header boundary fixtures | 36assertions PASS, including7/8 code points,4emoji, spaces/Unicode,72/73bytes,18/19emoji and no truncation |
| Actual registration/reset UI with provider writes intercepted | Serial run18checks PASS; seven rejected locally, eight reaches blocked boundary, mismatch rejected, visibility toggles, `autocomplete=new-password`, five registration widths, reset/change boundary |
| Voluntary change and optional security UI |24checks PASS; invalid input focus/ARIA, new-password autocomplete, eight-character intercepted change and security controls |
| Server security decision fixtures |19assertions PASS: minimum, confirmation, CSRF, body bound, verified identity, fresh AMR/conditional AAL2/factor ownership and bounded429 |
| Existing login compatibility | Three exact existing credentials sign in normally; source sign-in does not apply prospective creation/reset validation |
| Hosted new-password enforcement | **Not independently accepted**. Creating/changing a controlled identity requires the consolidated lead procedure below; no unsafe weak-password signup probe was sent |

PasswordField uses labels, aria-invalid/describedby, error feedback, accessible visibility controls and a polite strength-guidance status. Guidance is advisory and does not claim entropy or breached-password detection. Paste/password-manager support is preserved. An earlier browser attempt passed13registration checks then timed out; it remains in its original artifact. The subsequent serial18check run passed; the earlier timeout is not silently counted as a pass.

## D. Existing-account accessibility

The three established approved credential roles remain: community (TROVE seller, personal RELAY, FORGE publisher/solver, HAVEN contributor/shared buyer), professional (professional RELAY plus shared account functions), HAVEN (existing organization owner). No replacement account or new credential/password was created.

Before plaintext retirement, all3 DPAPI-backed identities passed genuine Supabase password authentication, `getUser`, normal `refreshSession`, local-only logout and post-logout unauthenticated state. One deliberately incorrect password was rejected with provider `invalid_credentials` (one attempt). Actual browser workspace acceptance passed10observations: TROVE dashboard, personal RELAY, both FORGE workspaces, saved items/notifications, professional RELAY dashboard/analytics and HAVEN Studio/resources. Authenticated Supabase identity matched the approved role on every observation.

The serial password test independently proves current-session logout preserves a second approved session. Additional same-browser switching, contributor/private-image/OAuth-boundary results are recorded below. The temporary test browser contexts are closed; no cookie/token/profile/session export is produced. Background application profile synchronization is ordinary authenticated application behavior, not user/account recreation.

Aggregate-only hosted catalogue observation:7Auth users,8app accounts, zero duplicate non-null Auth-ID mapping groups and **zero Google identities**. Counts describe the snapshot, not a before/after proof of every account field; no account-creation or linking request was initiated. Other identities without approved credentials are not impersonated or declared tested.

## E. Optional MFA

Source: `components/account/account-security-controls.tsx`, `services/account-security.ts`, `lib/account-security-handler.ts`, `lib/account-security-policy.ts`. Optional enrollment/QR presentation, six-digit TOTP challengeAndVerify, factor lists/removal, supported assurance refresh, recovery guidance and recent-auth sensitive actions exist. **Email OTP8digits and authenticator TOTP6digits are separate protocols.** No mandatory-MFA/global AAL2 policy was added.

Server security actions use verified `getUser`/`getClaims`, provider-owned factor inventory, same-origin/body bounds and per-account budgets. A verified enrolled factor requires fresh AAL2 for applicable security changes; foreign factor removal is rejected. Normal ASP.NET domain routes retain existing JWT/ownership policies rather than an invented global MFA requirement.

Genuine read-only provider factor/assurance calls pass for all3 accounts: zero factors, current/next AAL1. Browser security acceptance passed24checks with enrollment QR and incorrect/expired/reused-code responses supplied by fixtures; six challenge/verify requests were intercepted. No real enrollment, challenge, code reuse, factor removal, AAL2 transition or recovery was executed. A browser fixture's rejection is not proof of hosted TOTP replay/expiry enforcement. The consolidated procedure requires explicit controlled-identity authorization first.

## F. Google OAuth

Existing source initiation uses providerGoogle, PKCE and the bounded application `/auth/callback`; callback code exchange, existing profile synchronization/retry, safe internal redirects and categorized errors remain. Public settings independently say Google enabled. Actual initiation request shape and missing/denied callback behavior are tested with provider navigation intercepted; no callback code/token is exported and no account is linked.

The hosted catalogue has zero Google identities and none of the3 configured password identities has a Google identity. **Genuine Google consent, code exchange/session establishment, compatible account linking and Google-session refresh/logout are unverified.** Do not count provider-enabled or PKCE fixture success as a successful real Google login. The existing Supabase/Google callbacks and linking behavior were preserved; no dashboard change is needed or authorized by this task.

## Gâ€“J. Local credentials, regressions, changed files and totals

[Configuration05](CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md) records CurrentUser DPAPI migration, compatibility adapters, restricted ACLs, real acceptance and logical retirement of obsolete plaintext password fields. Node/Python/C# retrieve privately in memory from the one existing HAVEN-derived store. The bounded audit found no matching current passwords in18known reusable code/config files; it excludes encrypted files, browser data, dependencies and historic disk/backups.

Other executed regressions:14actual ASP.NET JWT-policy fixtures (signature/issuer/audience/expiry/not-before/rotation/skew);39request-protection/isolation/HTTP-header/telemetry fixtures;7live synthetic Python-cache checks including cross-scope isolation. No hosted rate limit was exhausted. The migrated C# notification harness compiled with0warnings/errors but was **not run**, because it performs unrelated notification writes. The new C# reader-only fixture retrieves3roles without business/auth mutation.40JavaScript credential-related files and27Python credential-related files parse; external Python edits compile. No application UI, authorization contract or analytics formula was changed; full marketplace/payment tests and production build were not repeated for test/local-tool-only changes.

Changed application-support source: shared credential module/read/masked-setup scripts, language adapters and credential-read expressions in existing test harnesses; new provider/browser/read-only credential tests; isolated MFA test expansion. External compatibility wrappers/toolkit are listed in Configuration05. Authoritative security/development/flow/index/ledger documentation is reconciled; all changes are uncommitted. Original96/247 requirement bodies remain; whole-point/control totals are unchanged: **23complete/71partial/2blocked**, **5verified/2unverified/174partial/35blocked/31N/A**. Closing a local credential gap does not certify production secrets or every authentication clause.

## Kâ€“M. One consolidated lead-action procedure and readiness

Only actions unavailable without isolated identity or interactive provider participation remain:

1. Select an existing explicitly approved **isolated** test environment/identity, its mailbox, recovery operator and permitted fixture lifecycle. If none exists, separately authorize provisioning; this assignment does not create/delete accounts. Do not use a genuine team/demo account as a disposable password/MFA fixture. Record non-secret provider settings through an authorized management reader or redacted dashboard evidence; do not share API keys, passwords, QR secrets, OTPs or sessions.
2. On that isolated scope, exercise provider new-password7/8/Unicode/72/73byte boundaries, confirmation, actual recovery delivery/expiry/single-use and voluntary change. Preserve current genuine passwords; do not perform these mutation tests on established accounts. Verify supported breached-password limitations honestly. Email OTP8/600settings remain unchanged.
3. After explicit factor-mutation approval for the controlled identity, enroll/scan QR privately, verify a fresh TOTP, confirm real AAL2/recent AMR, test wrong/expired/reused codes against provider behavior and a second tab, prove applicable sensitive-action denial at AAL1/stale AMR, verify normal factor removal and the approved loss-of-device recovery process. Never export QR/secret/codes, fabricate recovery codes, impose mandatory MFA or bypass a genuine factor. Stop and investigate any provider acceptance of a replay rather than assuming fixture behavior matches it.
4. For real Google acceptance, identify an approved existing Google account and explicitly approved linking outcome/isolated scope. With zero currently linked Google identities, successful consent may establish a provider identity; do not silently do that to a genuine account. Sign in interactively through the existing normal app, verify intended existing account/profile identity with no duplicate mapping, authorized workspace, normal refresh/current logout and safe denial. Preserve Google/Supabase callback settings. Do not supply Google credentials to scripts/chat and do not activate the BFF laboratory.

The local environment and approved password-account workflows are ready for continued academic evaluation after final health checks. **Full hosted authentication/MFA/Google/recovery acceptance and production security sign-off are not claimed.** No repeated password prompt is needed for existing automated demo roles. Index removal remains deferred. No unrelated configuration follows this handover.


## Final executed acceptance and service status

| Final evidence group | Actual result |
|---|---|
| Normal SDK password authentication/user/refresh/local logout |3/3 established accounts PASS; exact unchanged credentials |
| Existing normal role pages |10/10 observations PASS with verified identity |
| Same-browser identity switching/current logout |All3 roles PASS; no stale identity; normal API identity responses private/no-store |
| Additional HAVEN contributor history |Genuine community identity; financial, sponsorship and claim GETs all200/private-no-store; no domain writes |
| Browser/private-media/OAuth boundary group |31assertions PASS before the final rate-limit mock stage: normal owner/foreign/anonymous/private-image expiry, contributor access, safe callback errors and Google/PKCE initiation shape |
| Combined harness final mock stage |Initial rate-limit mock timed out. It omitted the full cross-origin/API-version response contract. This failed attempt is retained and is **not** reported as a fully passing combined run |
| Corrected isolated rate-limit cases |2/2 PASS for modern version/code and legacy error_code; CORS/exposed-header contract matches the browser SDK; zero hosted attempts. Short legacy-login fixture reaches the provider boundary without prospective minimum validation |
| Actual strength/recovery UI |7/7 PASS: rendered changing advisory feedback/ARIA, email-manager recovery, email-only recovery request and accessible invalid-email error; no recovery email/signup/password write |
| Password/new-security UI and server fixtures |18serial passwordUI,24optional-securityUI,19server-policy assertions PASS; no genuine update/enrollment |
| ASP.NET security fixtures |14JWT-policy and39request-protection assertions PASS; no hosted token forgery/replay or provider mutation |
| Analytical private cache |7bounded live synthetic checks PASS, including scope separation; no persisted business records |
| Final encrypted-role readers |Node/Python/C# retrieve all3roles; exact outside-repo protected ACLs and0unexpected grants; old password fields absent |
| Ledger integrity |96original requirements/247Word controls/18sections match; totals unchanged |

`authentication-acceptance-summary.json` reconciles separate groups without rewriting raw failed attempts. The early wrong-origin/API-proxy assumption in an initial harness was corrected to observe actual browser direct-API responses; it was a test assumption, not a global BFF rollout. Private image capabilities stayed in memory, were not saved or printed, and an expired read returned400. Provider/API/analytics configuration and all genuine passwords/factors remain unchanged.

Final aggregate MCP evidence:420app/ref indexes, both promotion indexes present,83migration entries,7Auth users/8app accounts,0Google identities and0duplicate non-null Auth-ID mapping groups. The transient optional MCP transport failure was followed by successful aggregate-only verification; no migration/history or account mutation was used to repair connectivity.

Final warm health: **30December2026 20:14:51PKT / 15:14:51UTC**, all200: web3000=2203.5ms, API5000/health=24.5ms, API5000/health/db=232.7ms, analytics8000/health=2108.8ms. Listeners remain webPID13396, APIPID6844, PythonPID21024 under the task-owned launcher13892. Normal services are deliberately left running for evaluation; finite test browsers/fixture hosts/processes have completed. No unrelated service was terminated.

The preceding health snapshot also returned200 but DB health took14970.4ms and web9499.4ms. Both observations remain recorded: warm success is not a claim of stable latency, production capacity or resolved connection-pressure tails. Pool limits were not raised. Final readiness is **local academic evaluation with existing approved password accounts and encrypted automation**, with genuine Google/MFA/recovery and non-public hosted-setting enforcement explicitly unaccepted. No production/full96/full247 sign-off.
