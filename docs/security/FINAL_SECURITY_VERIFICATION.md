# Final security verification — 29 December 2026

> **Historical report clarification,1January2027:** The dated29December test/count statements below are historical. Current accepted/local247totals are6verified/1unverified/174partial/35blocked/31N/A;96totals23/71/2. Main has documented integration regressions and Python audit failure. Current source-bound evidence and all release gates are in the existing non-functional handover's Configuration12section; no comprehensive security sign-off.

All 247 original Word control texts across 18 sections are retained in the [independent matrix](SECURITY_CONTROL_COMPLIANCE_MATRIX.csv). The original 96 assignment points are a separate [ledger](../testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md). A partial whole control does not mean its individual protections are absent. No overall security percentage, penetration-test certification or production sign-off is claimed.

## Whole-control counts

| Status | Controls |
|---|---:|
| PARTIALLY IMPLEMENTED | 174 |
| COMPLETE AND VERIFIED | 5 |
| NOT APPLICABLE — JUSTIFIED | 31 |
| BLOCKED — EXTERNAL DEPENDENCY | 31 |
| BLOCKED — APPROVAL REQUIRED | 4 |
| IMPLEMENTED BUT UNVERIFIED | 2 |

Applicable: 216; justified conditional-AI exclusions: 31. Zero NOT IMPLEMENTED classifications means all applicable source controls have some implementation or an explicit dependency; it does not mean complete coverage.

## Every source section

V=local whole-control verified;U=implemented but incomplete verification;P=partial;B=blocked;A=justified not applicable.

| Section | Total | V | U | P | B | A |
|---|---:|---:|---:|---:|---:|---:|
| 1. SECURE DEVELOPMENT & CODE HYGIENE | 10 | 1 | 0 | 9 | 0 | 0 |
| 2. INJECTION & INPUT SECURITY | 18 | 0 | 0 | 15 | 0 | 3 |
| 3. AUTHENTICATION & IDENTITY SECURITY | 21 | 1 | 0 | 20 | 0 | 0 |
| 4. AUTHORIZATION & ACCESS CONTROL | 12 | 0 | 0 | 12 | 0 | 0 |
| 5. API & BACKEND SECURITY | 16 | 0 | 0 | 16 | 0 | 0 |
| 6. DATABASE & DATA SECURITY | 17 | 0 | 0 | 14 | 3 | 0 |
| 7. FILE UPLOAD SECURITY | 9 | 0 | 0 | 9 | 0 | 0 |
| 8. FRONTEND SECURITY | 9 | 1 | 0 | 8 | 0 | 0 |
| 9. SECRETS & ENVIRONMENT VARIABLES | 9 | 0 | 0 | 9 | 0 | 0 |
| 10. AI FEATURE SECURITY | 15 | 0 | 1 | 0 | 0 | 14 |
| 11. ABUSE PROTECTION & DoS PREVENTION | 12 | 1 | 0 | 10 | 1 | 0 |
| 12. SECURE DEPLOYMENT & PRODUCTION CONFIGURATION | 15 | 0 | 0 | 1 | 14 | 0 |
| 13. AI & MACHINE LEARNING SECURITY | 14 | 0 | 0 | 0 | 0 | 14 |
| 14. LOGGING, MONITORING & INCIDENT DETECTION | 15 | 1 | 0 | 13 | 1 | 0 |
| 15. DEPENDENCY & SOFTWARE SUPPLY CHAIN SECURITY | 12 | 0 | 0 | 11 | 1 | 0 |
| 16. SECURE DEPLOYMENT & PRODUCTION CONFIGURATION | 15 | 0 | 1 | 1 | 13 | 0 |
| 17. PRIVACY & PERSONAL DATA PROTECTION | 10 | 0 | 0 | 10 | 0 | 0 |
| 18. SECURITY TESTING & FINAL AUDIT | 18 | 0 | 0 | 16 | 2 | 0 |

## Verified local changes

- Prospective8 Unicode-code-point minimum/72 UTF-8-byte maximum; existing login unchanged; advisory feedback/show-hide/autocomplete/focus; no plaintext app password database/custom hashing. Hosted minimum remains unexposed.
- Optional provider TOTP and recent-AMR account-security actions;19 policy fixtures and19genuine-identity browser checks. No real factor/password mutation was performed. Browser QR/challenge mutations are intercepted fixtures; provider identity/factor/AAL reads are genuine.
- Actual JWT policy14 tests: issuer,audience,lifetime,signature,algorithm and keyset rotation. Genuine existing-owner API access passed. LegacyHS256 configuration retained separately from ES256/RS256JWKS.
- Enforced production nonce/strict-dynamic script CSP, no unsafe script inline/eval;7publicpages,hydration and clientnavigation passed; authenticated security UI/frame checks passed. Existing React/chart style-inline allowance is documented.
- Runtime488 ASP.NET endpoint metadata;431 protected routes returned401 to unauthenticated requests. This does not prove every ownership/role/IDOR rule.
- Bounded request/rate/concurrency/body/JSON controls; safe public-only compression; actual Npgsql meter tags and route-template UTC telemetry.
- clamd adapter fail-closed/loopback/fresh-signature/size/deadline controls17simulatedprotocol tests. No installed engine, genuine malware/EICAR test or durable quarantine certification.
- PrivateStorage15liveAuth/owner/foreign/anonymous/expiry checks; four public-media proxy byte hashes unchanged after lease release.
- Four-mode restricted-role plans/catalog and rollback-only CRUD/foreign-owner/stale-version checks,0 residuals. Browser business-schema/table privileges denied.90 app tables still RLS-disabled behind those grants.
- Browser compiled-secret guard323files/6knownservercandidates/0findings; pattern scan separately bounded. Legacy seller credentials remain plaintext externally behind corrected owner/SYSTEM ACL; HAVEN uses existing DPAPI. No credentials exported.

## Provider/transport findings

Restricted role inspection works without the unavailable Supabase MCP.130tables,420 indexes,919 constraints,50 policies,29 defaultACL,7 roles and13Storage-policy metadata inspected. All8 buckets private except intentional seller-shop-media.0public/graphql_publicrelations and0 SECURITY DEFINERfunctions there. pg_stat_statements view42501, migrationhistory/directbucketcatalog42501 retained as denied coverage. Public Auth settings show email/Google enabled and mailer auto-confirm enabled; minimum/session/MFA settings not exposed.

Configured TLS Require encrypts the client connection, but a separate VerifyFull handshake failed. Certificate/hostname validation is not established. Pooler backend pg_stat_ssl=false describes another hop; it does not imply plaintext on the observed client hop. The [consolidated approvals](../testing/NON_FUNCTIONAL_PENDING_APPROVALS.md) specify CA/SSL follow-up.

## Dependency/static results

Root npm0advisories; web 10 moderate/0 high/critical; .NETno vulnerable packages. No unrelated downgrade/lockfile rewrite. Isolated pip-audit found Pillow13.0.0 low GHSA-rr9w-vmjp-9cg9; vendor13.1.0 fix was unavailable (PyPI404) at the observed check. Bandit 0 medium/high; pipcheck passed. These are dated observations, not permanent absence of advisories. Prepared SHA-pinned least-privilege CI was not remotely activated.

## Explicit remaining boundaries

Browser-managed Supabase cookies remain JavaScript-readable. The20 fixture BFF prototype is not routed/activated. No immediate API JWT revocation registry, mandatory MFA/admin step-up rollout, configured login CAPTCHA/lockout verification, live Google OAuth callback/real Safepay webhook acceptance, provider backup entitlement/isolated restore, deployed TLS/network allowlists, central alert delivery or destructive retention job was performed. Existing accounts/records, roles, transactions/contributions and private buckets were preserved. See the final [A–S handover](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md) for checks/readiness and exact pending decisions.


The [supplemental endpoint inventory](SUPPLEMENTAL_ENDPOINT_INVENTORY.csv) adds the three Next authentication route handlers,33 explicit Python routes and four framework documentation paths (GET/HEAD combined). These source-derived rows complement 488ASP.NET runtime endpoints; their methods/rate/validation/ownership/cache qualifications are separate from the 431 anonymous HTTP sweep. No claim that framework documentation is publicly accessible: only /health bypasses the configured Python shared-key middleware.


The final paced account run was not clean:16timing observations,8HTTP500/503 responses and1HAVEN navigation timeout occurred alongside Npgsql connection/read timeouts. Subsequent DB/TCP/HTTPS probes recovered. No credentials/roles/pool limit were changed; successful later reads do not close operational reliability. See the redacted external timeout review and final content acceptance in the handover.

## Current continuation verification - 30 December 2026

Ledger B remains5verified/2implemented-unverified/174partial/35blocked/31N/A. Ten evidence rows were refreshed without granting whole-control passes; all247 full original requirement bodies and18 sections match the Word document. Ledger A independently closes4 original points (22index evaluation,39password UI,64Python service protection,68database exposure inspection), becoming23complete/71partial/2blocked. The original eight-character override remains explicit without rewriting the original source text.

Current runtime:490 ASP.NET entries,433 protected anonymous401 tests pass; route metadata includes accepted/declaration shapes, actual body limits and JSONdepth32. This does not certify every ownership/lifecycle/input branch.3 real-account BFF cases verify normal identity, fresh same-mode store access, query400/wrong-mode403, private HAVEN document access and Data API denial.50 isolated BFF and61 isolated revocation assertions pass; no real OAuth/upload/factor/revocation mutation.415 Python tests include all protected analytical route/method missing/wrong-key rejection before invalid oversized body handling, existing numerical and bounded-input regressions. RequestProtection39, account-security19 and operational18 pass.

The compiled browser guard found0 configured-private-value occurrences across323 text assets/6 candidates before the final image-priority-only build; source pattern guard reviewed1415 files/0findings. Repeat on the final build is recorded in the A-M handover. Pattern/exact-known-value guards are not full history/secret-format certification. Root npm0, web10moderate/0high/critical; isolated Python audit still flags Pillow13.0.0 GHSA-rr9w-vmjp-9cg9/CVE-2026-137940. No fixed version was returned by that audit. Source has no ImageMath or untrusted TIFF handling; normal analytical plots use structured rows. This is applicability limitation, not permission to ignore the advisory or a proof against every dependency behavior. No forced unavailable upgrade was made.

Actual restricted VerifyFull succeeds with the official SupabaseCA in isolation; application configuration unchanged.90 backend-private tables without RLS remain a defense-in-depth gap despite browser denial. Real AV absent, recovery unperformed, global BFF/revocation unactivated and production/deployed checks unverified. Detailed lead-only gates are consolidated in NON_FUNCTIONAL_LEAD_ACTIONS.md; no generic permission is needed for routine source/testing.


Dependency source reconciliation (30 December): the [maintainer advisory](https://github.com/python-pillow/Pillow/security/advisories/GHSA-rr9w-vmjp-9cg9) labels the ImageMath issue low and names13.1.0; the [reviewed advisory database](https://github.com/advisories/GHSA-rr9w-vmjp-9cg9) labels it moderate and lists no patched release. Keep this disagreement explicit. Official [PyPI package metadata](https://pypi.org/pypi/Pillow/json) was checked for release availability rather than assuming the named fix is installable. No crash demonstration was executed. The application source does not invoke ImageMath or accept arbitrary TIFF images for analytics.

Official package-index check returned current13.0.0,13.1.0 absent,13.0.0 present. No dependency upgrade was attempted against an unavailable release.

The expanded final source guard includes SQL/CSV/XML/configuration/build files:1569text files,0pattern findings. This remains a worktree pattern guard, not arbitrary-secret/history certification.

Final production CSS/nonce acceptance:7pages/9public widths, bounded image priority and client navigation pass after actual toolbar text-line assertions exposed and corrected the preexisting RELAY wrapping defect. The failed6-page readability run is retained. Latest compiled guard323files/6private candidates/0findings. No global session or provider change.


## Configuration 01 superseding transport evidence - 30 December 2026

The earlier failed OS-trust handshake and later isolated-only pass are historical. Normal local User Secrets now use VerifyFull with the verified official CA, after20required preflight checks; post-activation20checks and actual restricted DB health pass. Wrong-CA/wrong-hostname rejection is verified. Pooler-to-PostgreSQL ssl=false remains observed; no hosted setting was changed, so full Encryption in Transit remains partial. Source, protected rollback, client inventory, account/CRUD acceptance and measured latency are in [Configuration01](CONFIGURATION_01_DATABASE_TLS.md). Whole-control counts remain5verified/2unverified/174partial/35blocked/31N/A.


## Configurations 04/05 local closure - 30 December 2026

Known reusable demo plaintext password fields are retired after encrypted roundtrip,3genuine SDK account/refresh/local-logout and10workspace observations. One existing HAVEN-derived CurrentUserDPAPI store, protected ACLs and18file0password-match scoped audit are verified; production/full-history secrets are not thereby certified. Actual normal-provider settings/issuance, isolated security fixtures and genuine/manual gaps are in [Configuration04](CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md) and [Configuration05](CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md). Index removal is now deferred; counts/statuses remain unchanged, no provider/schema/role/password/factor/Git/payment/deployment change.

### Configuration12A disposition — 1 January2027

This supersedes the earlier instruction to wait for a Pillow patch for this
application: the production and supported academic dependency chain now excludes
Pillow/Matplotlib/Seaborn through an authorized PNG-renderer replacement. Local
runtime/development/installed-environment audits return0/no known vulnerabilities;
actual repaired-branch Linux CI and post-merge main verification remain mandatory.
No audit exception or security status promotion was applied. Bandit’s unchanged
`-ll` gate passes; its all-severity report retains one lowB405 import warning in
academic SVG construction (Element/SubElement/tostring only, no XML parsing).
Web still has9moderate advisories,0high/critical. Original96=23/71/2 and
247=6/1/174/35/31; theme migration provenance,83/84history visibility, five timestamp
mappings, both promotion indexes, native recovery, isolated PostgreSQL and global
security activation boundaries remain unchanged. No hosted mutation/deployment.
Lead: review/stage only the explicit paths, create the reconciliation PR manually,
require all four jobs green, then verify actual merged main. Programme remains
PARTIAL/production NOT READY. [Evidence and exact handover](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12a--integration-repair-and-pillow-independent-rendering--1-january-2027).
