# Authentication and password policy — 29 December 2026

## Mandatory continuation

The lead reconfirmed the explicit8-character minimum on29 December; the continuation's proposed15-character minimum is superseded. The rule remains8 Unicode code points/72 UTF-8 bytes, without normalization, truncation or composition mandates. Login is unchanged. Local strength feedback is advisory and does not replace compromised-password enforcement.

`/auth/security` repeats prospective password/confirmation validation before provider writes. Nineteen isolated policy assertions and actual server short-password/CSRF checks are recorded separately. Registration still uses normal Supabase signup: inspect the hosted minimum before claiming universal provider enforcement. Public settings confirm Google/email and mailer autoconfirm enabled, not password/session/MFA policy. No provider setting changed. [Current session controls](SESSION_AND_TOKEN_SECURITY.md) distinguish optional functionality from mandatory enforcement.

Configured seller identities, verified claims and live owner API access passed after the JWT changes; both inspected accounts had recent timestamped AMR, AAL1 and no verified factors. This does not enroll MFA or reset passwords. Google interactive/team-account coverage remains separate.

The external TROVE credential `.env` had inherited local-user read permissions. Its DACL now allows the current Windows user/SYSTEM only. RELAY was already current-user-only; a Windows privilege error prevented adding a redundant SYSTEM entry, leaving its existing protection intact. Both accounts subsequently authenticated normally. Contents/passwords were unchanged. These legacy files remain plaintext at rest behind OS permissions; HAVEN uses its existing DPAPI-encrypted credential. Do not describe all accounts' files as encrypted. Prior ACL metadata is retained privately for rollback; no values were exported.

Earlier first-pass notes below are qualified by these implementation/provider boundaries.

**Approved minimum: 8 characters**, superseding the attachment's proposed fifteen-character minimum. The rule applies to registration, reset completion and voluntary password creation/change using the existing shared validator. Existing login only requires a supplied password and continues through normal Supabase authentication; it does not apply new-password minimum/maximum checks.

The minimum counts Unicode code points rather than JavaScript UTF-16 units, so four emoji do not satisfy eight characters. Spaces, Unicode and paste are permitted. No arbitrary uppercase/digit/symbol combination or periodic reset was introduced. The application does not trim, normalize, truncate, store or log password input.

New passwords are capped at **72 UTF-8 bytes**, matching the inspected Supabase Auth `checkPasswordStrength` source. This supports at least 64 ASCII characters, not an unrestricted claim of 64 arbitrary Unicode characters. An oversized value produces a visible error; no `maxlength` silently cuts pasted text. Provider runtime/version remains subject to hosted verification.

Supabase remains responsible for credential storage, hashing, email verification, reset tokens, refresh and OAuth. Its [password-security documentation](https://supabase.com/docs/guides/auth/password-security) describes bcrypt with generated salts, prospective policy behavior and plan-dependent leaked-password protection. The [current Auth source](https://github.com/supabase/auth/blob/master/internal/api/password.go) uses a UTF-8 byte maximum and rune-count minimum. Inspected 29 December 2026; no password hashes or genuine credentials were extracted to verify this.

## Hosted configuration gate

The actual project's minimum/character requirements, CAPTCHA, secure password-change policy, MFA and leaked-password entitlement were **not inspected through an active management connection**. Frontend validation does not prove provider enforcement. The lead-approved proposed change is Email provider minimum **8** in project `ddjwwkhvtcmuwkjjukbk`; retain existing identities, OAuth callbacks, sessions and authorization. Do not activate a production Auth change without the assignment's separate approval gate.

Before activation: record current settings without secrets; confirm prospective semantics with the actual provider version and SDK; verify available preexisting accounts before/after; exercise below/equal/above limits in an approved isolated environment. Do not create hosted test accounts, reset genuine passwords or revoke all sessions merely to test a policy. Roll back only the changed setting if compatibility regresses.

Current form boundaries are tested with provider signup/update calls intercepted **before network writes**. Those are frontend boundary tests, not evidence that the hosted provider rejects seven characters. Independent strength estimation, common/compromised-password enforcement, MFA enrollment/assurance and sensitive-action reauthentication remain incomplete; do not present a decorative strength bar as security enforcement.

See [session architecture](SESSION_AND_TOKEN_SECURITY.md) and [actual verification](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md).

## Continuation evidence - 30 December 2026

The latest production browser password run (`continuation2/password-final/results.json`) passed18 checks with zero actual signup/password updates. Prospective8 Unicode code points and72UTF8 bytes, confirmation, visibility, local advisory strength feedback, paste/autocomplete and responsive validation remain consistent. The current existing login does not reject an older password solely for prospective length. Genuine three-account identity/ownership, refresh and local-pilot logout passed in the separate BFF; optional MFA provider reads and19 intercepted security checks pass. No genuine factor, provider password policy or email-confirmation setting changed. Lead-only procedures are consolidated in NON_FUNCTIONAL_LEAD_ACTIONS.md.


## Configuration 04 verified boundaries - 30 December 2026

Current shared creation/reset/change policy remains8Unicode code points/72UTF8 bytes; recovery initiation is email-only and login does not apply prospective validation. Fresh serial browser18, isolated server19 and optional securityUI24checks pass without actual signup/password/factor writes. All3 existing credentials still authenticate/refresh/logout normally after DPAPI migration. Lead-reviewed password8/emailOTP600seconds/8digits and secure-change/session settings are reported, while public Auth confirms email-auto-confirm and provider flags; supported issuance metadata confirms3600second TTL. Genuine hosted new-password/recovery/MFA/Google acceptance remains separate. [Exact setting table, tests and one lead procedure](CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md).
