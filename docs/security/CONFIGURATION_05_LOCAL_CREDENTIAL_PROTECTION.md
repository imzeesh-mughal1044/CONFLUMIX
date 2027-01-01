# Configuration 05: encrypted reusable local demonstration credentials

30 December 2026 (Pakistan time). **DPAPI protection activated for community, professional and HAVEN roles.** No password, account, identifier, seller/organization ownership or normal Supabase authentication workflow changed. No browser cookie/token was extracted or exported.

## Established mechanism extended

Before this task, HAVEN used Windows `PSCredential` Export-Clixml/Import-Clixml in the external `haven/.credentials` directory. Community/TROVE and professional RELAY passwords were read from external `.env` and `relay/credentials.local.json`, protected only by ACLs. This task reused the **same HAVEN directory/credential format**, adding community/professional records; the original HAVEN record was not regenerated.

Shared implementation is now `scripts/Conflumix.LocalCredentials.psm1`. The old external HAVEN helper/setup filenames delegate to this implementation, so established commands keep working. This is one credential store, not a new password database or parallel authentication service. The normal application still authenticates to Supabase with the exact existing password.

| Property | Verified result |
|---|---|
| Secret protection | Windows CurrentUser DPAPI through PSCredential SecureString CLIXML |
| Storage | Outside the repository, under the established approved demo root's `haven/.credentials` |
| Scope | Same Windows user and machine; no encryption key/password in source/config |
| Files and directory | Inheritance protected; owner and SYSTEM only; zero unexpected Allow grants for all3files |
| Reader | Fails closed on unsupported OS, in-repository root, file link, malformed credential, decrypt failure or unexpected ACL grants |
| HAVEN identity | Existing approved organization credential retained; expected identity checked |
| Process arguments | Only script path and validated role; no password/token arguments |
| Decryption output | Requested-role private child pipe consumed in memory; no terminal/report/file export |
| Password mutations | Zero; same credentials verified before plaintext retirement |

PSCredential CLIXML encrypts the password/SecureString, not all username/XML metadata. File/directory ACLs also protect that metadata. This is not portable encryption and is not a claim of protection from malicious code already running as the same Windows account or SYSTEM. Windows-only enforcement prevents PowerShell's non-Windows plaintext serialization behavior. [Microsoft documents Windows DPAPI behavior](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/export-clixml?view=powershell-7.5).

## Safe migration and plaintext retirement

1. Existing passwords were read only into process memory; new community/professional PSCredentials were written inside the protected directory. Exact username/password roundtrip was verified without printing values. HAVEN's existing encrypted record remained.
2. Shared Node, existing external Python toolkit and a C# adapter were changed to request credentials from the same PowerShell implementation. No plaintext fallback was left. Existing public service URLs/publishable configuration remain readable separately.
3. All3 encrypted accounts passed genuine normal Supabase sign-in, verified user, normal refresh and current-session logout. Ten genuine browser workspace observations across all4marketplaces passed before retirement. No one was asked for a password in chat or repeatedly prompted through the browser.
4. Only after successful acceptance, the `DEMO_PASSWORD` field was removed from external `.env` and `relay/credentials.local.json`. Existing usernames/public configuration were retained; the professional JSON is now a non-secret role manifest. No old plaintext copy/backup/export was created.
5. After retirement, Node/Python/C# private retrieval, protected ACLs and same-browser existing account access were checked. Known reusable demo code/config was audited against current password values in private memory:18files, zero matches. This scoped scan excludes browser profiles/session databases, encrypted store, images/dependencies and historic disk/backups.

Retirement is logical current-file cleanup. No secure-erasure promise is made for SSD sectors, filesystem journals, preexisting backups or unrelated archives. No credential rotation was performed; the prior issue was local plaintext storage, not a demonstrated public compromise.

## Compatibility source and tested adapters

| Area | Change |
|---|---|
| `scripts/Conflumix.LocalCredentials.psm1` | One role/path/DPAPI/ACL implementation; existing HAVEN aliases preserved |
| `scripts/Read-ConflumixDemoCredential.ps1` | Private harness IPC; credentials never passed as argv or persisted by the reader |
| `scripts/Set-ConflumixDemoCredential.ps1` | Optional manual masked setup/replacement; does not create an account or change its password |
| `tests/local-demo-credentials.cjs` | Shared Node reader/public config adapter; central existing browser harness reuses it |
| Existing JS/Python acceptance scripts | Credential-read expressions only migrated; historical mutation/dataset/payment tests were not executed |
| `tests/LocalDemoCredentials.cs` | C# private pipe adapter, used by existing notification test; no credential output |
| `tests/backend/LocalCredentialChecks` | Three-role retrieval-only acceptance; no authentication or business mutation |
| Existing external `scripts/conflumix_demo.py` | Same API client/auth protocol; `load_env`/`load_demo_credentials` now retrieve DPAPI; HAVEN wrapper delegates |
| External HAVEN helper/setup/launcher and `haven_demo.py` | Compatibility delegates; removed reusable password-in-environment bridge; dataset command not executed |
| External RELAY `scripts/build_dataset.py` | Reads the same encrypted professional role; dataset command not executed |

Existing reusable readers were checked for compatibility before retiring plaintext. The JavaScript adapter preserves public Next.js configuration as well as external service metadata. An automated credential-read edit briefly matched the shared adapter itself; this was corrected before retirement. The final helper passes real private retrieval, not just parsing.

PowerShell compatibility issues were corrected without weakening encryption or ACLs: .NET ACL application uses the proper IO FileSystemAclExtensions fallback; native Windows PowerShell5 uses its own built-in security module explicitly because Node/Python may inherit PowerShell7's PSModulePath. The added read-time ACL guard initially exposed that missing-cmdlet issue; direct DPAPI remained intact, and three-role private Node retrieval passed after correction. No password re-entry, plaintext restoration, credential export or role/OS privilege expansion was used to recover.

## Evidence

External approved `NON-FUNCTIONAL-VERIFICATION/configuration-04-05` evidence:

- `provider-authentication.json`: three genuine identities, issued3600second TTL, normal refresh/local logout and one invalid-password rejection.
- `workspaces/results.json`: ten actual identity-verified workspace observations before plaintext retirement.
- `credential-retirement.json`: acceptance gate, two obsolete fields removed, zero passwords changed, zero plaintext backups.
- `credential-protection-final.json`: three-role decryption/ACL/outside-repository booleans; no username/password/ciphertext dump.
- `plaintext-scan.json`:18bounded reusable-code/config files, zero current-password matches. The first audit's permission review timed out before execution; its single retry completed successfully. This was not an unsafe-action finding.
- Reader-only C# fixture retrieves all3roles; migrated notification harness builds with0warnings/errors and is not executed. Node/Python retrieval succeeds privately; credential-related JS/Python syntax checks pass.
- [Configuration04](CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md) contains actual browser switching/logout/private-image results and the distinction between genuine and isolated Auth acceptance.

## Optional masked setup commands

Existing credentials already work; these commands are recovery/setup instructions **only if a future re-entry is necessary**. Run in the approved Windows user's own terminal:

```powershell
Set-Location F:\CONFLUMIX
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Set-ConflumixDemoCredential.ps1 -Role community
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Set-ConflumixDemoCredential.ps1 -Role professional
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Set-ConflumixDemoCredential.ps1 -Role haven
```

Community/professional prompts ask for the existing approved email and masked password; HAVEN keeps its known approved email. No password appears in command history or argv. Use only the role requiring re-entry. Existing `F:\CONFLUMIX-DEMO\haven\Set-HavenDemoCredential.ps1` remains a compatibility entry point. Do not run the private JSON reader interactively, redirect its decrypted stdout to files, copy credential XML between users/machines, or reintroduce `.env` passwords. If DPAPI is unavailable, stop and use masked setup under the approved user; do not create a replacement account.

No Git writes, migration/history repair, account deletion/password reset, mandatory MFA, provider setting, global invalidation/BFF activation, SSL enforcement, payment, deployment or plan upgrade occurred. Whole96/247 totals remain conservatively unchanged; the local credential-storage gap is closed within its verified scope.


## Credential-consumer file inventory

The following existing harnesses received credential-read adapter changes only; they were not run as a broad marketplace/mutation suite. Parse checks and the central adapter/real-account tests cover compatibility. Source before these edits already contained user work; no Git operation was performed.

### JavaScript role/config reader expressions

- `tests/frontend/analytics-reliability-live.cjs`
- `tests/frontend/be-rus-05-smoke.mjs`
- `tests/frontend/be-rus-06-07-smoke.mjs`
- `tests/frontend/be-rus-10-smoke.mjs`
- `tests/frontend/forge-payments-browser.mjs`
- `tests/frontend/haven-authoring-ui.mjs`
- `tests/frontend/haven-cleanup-acceptance.mjs`
- `tests/frontend/haven-contributions-live.mjs`
- `tests/frontend/haven-contributor-workspaces.mjs`
- `tests/frontend/haven-detail-ui.mjs`
- `tests/frontend/haven-donor-workspace-ui.mjs`
- `tests/frontend/haven-forge-refinement.mjs`
- `tests/frontend/haven-fulfillment-extra.mjs`
- `tests/frontend/haven-fulfillment.mjs`
- `tests/frontend/haven-management-ui.mjs`
- `tests/frontend/haven-matching-analytics-ui.mjs`
- `tests/frontend/haven-matching-live.mjs`
- `tests/frontend/haven-matching-states.mjs`
- `tests/frontend/haven-needs-live.mjs`
- `tests/frontend/haven-needs-review.mjs`
- `tests/frontend/haven-needs-states.mjs`
- `tests/frontend/haven-organization-live.mjs`
- `tests/frontend/haven-organization.mjs`
- `tests/frontend/haven-owner-intelligence-manual.cjs`
- `tests/frontend/haven-relay-refinement.mjs`
- `tests/frontend/haven-resource-layout.mjs`
- `tests/frontend/haven-resource-photo-ui.mjs`
- `tests/frontend/haven-resources.mjs`
- `tests/frontend/haven-studio-ui.mjs`
- `tests/frontend/haven-trove-refinement.mjs`
- `tests/frontend/intelligence-persistence-browser.cjs`
- `tests/frontend/notification-read-all-browser.mjs`
- `tests/frontend/shared-navigation-browser.mjs`
- `tests/frontend/trove-commercial-engagement.cjs`
- `tests/frontend/trove-commercial-live.cjs`
- `tests/frontend/trove-commercial-supplement.cjs`
- `tests/integration/storage-auth-readonly.cjs`

### Python role/config reader expressions

- `tests/backend/forge_intelligence_readonly.py`
- `tests/backend/forge_shared_regression.py`
- `tests/backend/haven_intelligence_readonly.py`
- `tests/backend/read_shared_intelligence.py`
- `tests/backend/relay_resale_readonly.py`
- `tests/integration/be_rus_05_live.py`
- `tests/integration/be_rus_05_negotiation_live.py`
- `tests/integration/be_rus_05_reservation_live.py`
- `tests/integration/be_rus_06_07_commercial_live.py`
- `tests/integration/be_rus_06_07_negotiated_delivery_live.py`
- `tests/integration/be_rus_06_shipping_probe.py`
- `tests/integration/be_rus_10_live.py`
- `tests/integration/be_rus_professional_checkout_live.py`
- `tests/integration/forge_payments.py`
- `tests/integration/haven-forge-readonly.py`
- `tests/integration/haven-fulfillment-live.py`
- `tests/integration/haven-matching-boundaries.py`
- `tests/integration/haven-matching-live.py`
- `tests/integration/haven-needs-boundaries.py`
- `tests/integration/haven-needs-live.py`
- `tests/integration/haven-needs-progress.py`
- `tests/integration/haven-ordinary-donor.py`
- `tests/integration/haven-organization-live.py`
- `tests/integration/haven-pre-migration.py`
- `tests/integration/haven-resources.py`
- `tests/integration/haven-studio-readonly.py`
- `tests/integration/shared_notifications.py`

Central/support changes are listed above, including the existing browser helper, external toolkit and C# notification reader. All credential XML remains outside this inventory/repository.
