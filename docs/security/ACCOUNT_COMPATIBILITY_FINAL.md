# Existing-account compatibility - 29 December 2026

This report concerns approved existing identities, not newly created test accounts. No account password, factor, ownership, seller participation or organization eligibility was changed. No authentication cookie/token was extracted or saved.

| Existing configuration | Before-change evidence | After-change evidence | Boundary |
|---|---|---|---|
| Community / TROVE owner | Earlier baseline sign-in and workspace reads | Live Auth/Storage verification; genuine-owner API200 under new JWT policy; final browser workload | Also the ordinary-account RELAY and FORGE publisher/solver acceptance identity; no seller activation |
| Professional RELAY seller | Earlier baseline sign-in and seller reads | Live provider identity/API reads; final professional RELAY workload | Unenabled TROVE redirects to onboarding are expected and were not bypassed |
| HAVEN organization | Existing owner identity and organization profile accepted using established local configuration | Existing DPAPI credential reader and normal sign-in; final organization analytics/disclosure checks | Organization profile/ownership remain server-authoritative; verification status not changed |

Raw before/after and final scoped evidence is indexed in [the handover](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md), with final executed results in section R. A successful sign-in verifies that account's current approved credential, not every historical password ever used.

Email/password and existing local credential workflows remain supported. Prospective registration/reset/change minimum is eight Unicode code points with72UTF-8-byte maximum; sign-in does not apply that new-password length rule. There was no real password change/reset, new account, global revocation or provider settings change. Local-scope logout preserves a separate existing session; offline access JWTs may remain valid until expiry.

Google OAuth PKCE callback, safe internal return path, refresh/profile synchronization and current bearer-token architecture were preserved in source/build. **Interactive Google OAuth and deployed callback allowlists were not exercised**, so full Google compatibility remains unverified. No claim that source preservation alone is live OAuth acceptance.

The HAVEN encrypted local configuration remains reusable. Legacy TROVE credentials received an owner/SYSTEM ACL correction; RELAY retained owner-only protection. Those two legacy files remain plaintext behind OS ACL, not encrypted credential vaults. The external local credential files are not deployment/repository artifacts. No secret values appear in reports.

Optional MFA/recent-AMR account-security controls were verified with genuine provider identity/factor/AAL reads and intercepted mutation fixtures. No real factor enrollment or removal was performed. Current tested accounts remain AAL1 without verified factors; mandatory-MFA rollout/recovery and HttpOnly BFF activation require the separate documented decision. Pending provider/network requirements are not treated as missing local passwords or a reason for repeated manual sign-in.


Final executed outcome: all three existing role configurations passed genuine identity and authorized report reads. The10-observation content run had9passes and one HAVEN resource timeout; the separate resource-data recheck passed with actual HTTP200. The earlier paced run had8HTTP500/503 responses and one HAVEN navigation timeout, retained as failed acceptance. This proves scoped recovered access, not uninterrupted availability or live Google compatibility.

## Continuation evidence - 30 December 2026

The later `continuation2/bff-live-status-final.json` has3/3 existing-role passes with genuine normal password authentication, independent concurrent pages, provider refresh, local pilot logout and private business Data API denial. HAVEN identity/organization ownership and private document authorization passed; professional RELAY is still denied TROVE. Three initialized profile/seller projections and three saved category-selection sets exactly match the retained SQL projections under read-only transactions. Earlier failed runs remain historical evidence, not current failures hidden by deletion. The final password UI has18 passing checks with no real password update/signup. These results do not prove interactive Google, administrator identities, genuine MFA enrollment/recovery, upload writes or global BFF/revocation acceptance.
