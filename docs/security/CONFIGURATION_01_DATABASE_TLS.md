# Configuration 01: local database certificate verification

30 December 2026 (Pakistan time). This report supersedes earlier statements that the normal local API still uses Require. Scope is the authorized local TLS configuration; no Supabase dashboard setting, password, role, migration, Git state or deployment was changed.

## Certificate and activation

The downloaded certificate matches both the prior trusted certificate evidence and the certificate retrieved independently from the official HTTPS distribution endpoint. Certificate SHA-256 (DER): `807025AD50D4ED219D2C9C7D299C004F824EB00CF7F65AFEF607D07B72E6CAFA`.

| Field | Verified value |
|---|---|
| Subject and self-issued root issuer | CN=Supabase Root 2021 CA, O=Supabase Inc, L=New Castle, S=Delware, C=US |
| Valid from | 28 April 2021, 10:56:53 UTC |
| Expires | 26 April 2031, 10:56:53 UTC |
| CA constraint / custom-root chain | Valid / PASS |
| Private key | None |
| Actual pooler peer | `*.pooler.supabase.com`, Supabase Intermediate 2021 CA |
| Negotiated client transport | TLS 1.3; no certificate policy errors |

Both before and after activation, the independent restricted-login acceptance suite passed 20 checks. Native Npgsql VerifyFull and separate TLS-stream probes validate chain and hostname. An unrelated CA is rejected with an authentication/chain error; an intentionally wrong TLS TargetHost is rejected with a name mismatch. The real network endpoint remains unchanged. No always-true validation callback, OS trust-store installation or validation downgrade is used. Npgsql's existing default certificate-revocation policy is unchanged; these tests do not claim online revocation checking.

Before changing User Secrets, the exact previous connection string was encrypted with Windows CurrentUser DPAPI, round-trip checked, hashed and retained outside the repository under an owner/SYSTEM-only directory. No secret values were printed. The downloaded trust anchor and its parent security directories initially inherited broad modification rights; those three DACLs were restricted to the current owner and SYSTEM, with original descriptors saved beside the protected rollback material. The application service runs as the same owner and successfully reads the protected CA.

`scripts/Set-ConflumixLocalTls.ps1` accepts the approved certificate and rollback locations as parameters, never hardcodes the local certificate path into shared configuration, and preserves every non-TLS connection key and unrelated secret. Only SSL Mode and Root Certificate changed in the existing API User Secrets. A same-directory atomic replace preserves the User Secrets DACL and detects concurrent edits. Initial Windows PowerShell ACL/replace API failures occurred before replacing User Secrets; the corrected least-privilege writer was proven against a non-secret fixture before activation. The successful preflight report is required by the activation gate.

The established launcher was gracefully restarted after ownership/PID/start-time checks. It preserves VerifyFull and the certificate setting while retaining session pooler port 5432, restricted identity, runtime max pool 4/min 0, idle 30 seconds/pruning 5 seconds, reset-on-close, auto-prepare 0, timeout 15 seconds and command timeout 30 seconds. Multiplexing stays disabled. Raw User Secrets omit some pool keys, so raw Npgsql defaults shown by the diagnostic (max 100/idle 300/pruning 10) are **not the running API budget**. Those original keys/defaults were intentionally not rewritten. The sequential diagnostic uses max 1 and closes its connections.

## Two distinct network segments

**Client to shared session pooler: PASS, encrypted and certificate/hostname verified.**

**Shared pooler to PostgreSQL: FAIL for encryption in the observed connections.** Before and after local activation, `pg_stat_ssl` for the current backend reports `ssl=false`, with null protocol/cipher. Other visible same-runtime-role backend sessions also report false. PostgreSQL reports TLS capability on; the restricted role cannot inspect the optional minimum-protocol parameter (42501). No privilege was expanded to obtain it. This is an actual observation of the backend segment, not evidence that client VerifyFull failed.

Supabase documents that the pooler terminates incoming TLS and can fall back to an unencrypted backend connection while enforcement is off. Its hosted enforcement setting controls both shared-pooler segments. Enabling it disconnects all existing shared-pooler connections; this local change cannot activate it. The dashboard switch remains OFF as reported by the lead; no authenticated Management API or dashboard readback was available in this task.

**Safe to enable hosted enforcement now: NO, not yet certified.** The normal local API is ready to reconnect using VerifyFull, but CLI policy and offline/team/deployed clients remain unverified and a coordinated reconnect window is required. This is a sequencing dependency, not a recommendation to leave the backend segment unencrypted. The lead should complete the client checks in the action guide promptly, enable enforcement in that approved window, then repeat backend `pg_stat_ssl` and functional checks. Do not call end-to-end database transport verified until the backend reports encrypted.

## Client inventory and enforcement impact

| Client class | Evidence and expected impact |
|---|---|
| Normal ASP.NET API | VerifyFull accepted, restricted role retained; restarting established services reloads the protected local CA. Shared-pooler sessions will disconnect on hosted enforcement and must reconnect. |
| Repository native diagnostics/tests | 38 known source files inspected, plus 13 known ignored/external standalone tools (51 total). Most load existing User Secrets; explicit TLS modes found were VerifyFull. This is source inventory, not execution of every historical tool. |
| Supabase CLI | Ignored linked metadata exists; no explicit sslmode was found. Its effective client policy/reconnect behavior requires a separate approved read-only check before enforcement. No URL, credential or metadata contents exported. |
| Historical/ignored tools and archive copies | Not active services; externally supplied connection strings must be reviewed before future use. Archived merge trees are not counted as independent running clients. |
| Next.js / Supabase Auth and Storage | HTTPS clients, not native PostgreSQL clients. This database switch does not disable those HTTPS APIs. Real account access still requires runtime verification. |
| Python analytics | No native database driver import detected in application Python sources; accepts authorized structured inputs over the existing API-to-analytics channel. |
| Team machines, GUI clients, hosted jobs/containers | Unavailable from this laptop. Each native client must require TLS; clients using disable or depending on plaintext fallback can break. A future container needs its own readable CA mount/path. |

Point-in-time restricted-role activity is not a complete provider/team inventory. No native client was connected with SSL disabled as a test; no provider setting was toggled.

## Before/after performance

Same sequential helper, endpoint and restricted identity; milliseconds, median / nearest-rank p95. Five physical acquisitions and five bounded reads per mode; twenty pooled acquisitions and SELECT 1 queries. These small WAN-observed samples are not a causal or load-test estimate of certificate-verification cost.

| Measurement | Require before | VerifyFull after |
|---|---:|---:|
| Physical connection acquisition (n=5) | 877.714 / 1134.593 | 925.694 / 1208.065 |
| Pooled acquisition (n=20) | 0.027 / 0.034 | 0.053 / 0.153 |
| Warm SELECT 1 (n=20) | 114.852 / 119.213 | 115.351 / 127.165 |
| TROVE bounded read (n=5) | 115.539 / 118.877 | 115.396 / 180.294 |
| RELAY bounded read (n=5) | 114.801 / 117.919 | 115.174 / 164.726 |
| FORGE bounded read (n=5) | 114.852 / 117.598 | 114.692 / 148.685 |
| HAVEN bounded read (n=5) | 114.918 / 116.188 | 115.616 / 177.014 |

Physical median increased 47.980 ms (about 5.5%); warm-query median increased 0.499 ms. Tail measurements worsened: post SELECT 1 maximum was 608.967 ms, above its p95, and each mode had a slower first sample. No tail improvement or absence of overhead is claimed. Server EXPLAIN execution times were 0.051Ã¢â‚¬â€œ0.171 ms after activation (one plan per mode), distinct from client network latency. Post-activation samples overlapped development-service warmup. Sample size and scheduling/network variability prevent attributing all differences to TLS validation.

## Acceptance evidence and rollback

Raw sanitized evidence is outside the repository in the approved `NON-FUNCTIONAL-VERIFICATION/configuration-01` directory: `tls-before-corrected.json`, `tls-after.json`, `latency-comparison.json`, `database-client-inventory.json`, `rollback-crud.json`, account results and service health reports. The initial TLS report retains its optional-metadata permission failure; corrected required TLS checks passed before activation. Early restart health failures retain startup/first-compilation timing and are not silently replaced by later warm results.

Four-marketplace restricted SQL CRUD acceptance passed: create/read/update, stale-version and foreign-owner predicates, delete or logical withdrawal as appropriate, transaction rollback and no residual fixture rows. These were new unpublished UUID fixtures only. No existing business row, account, password, payment, contribution, schema, grant or migration was changed. SQL predicate tests do not certify all HTTP lifecycle/financial workflows.

Genuine existing-account browser acceptance finished with **10 observations, zero failures**, across three existing identities. Authenticated Supabase identity was checked for every route; no password, cookie or token was extracted/exported. The community account covers TROVE, personal RELAY and FORGE publisher/solver; the professional account covers shop RELAY; the approved HAVEN identity covers Organization Studio analytics and owned-resource access. The test closes its ephemeral browser contexts and blocks engagement/notification mutation requests. Existing private credential configuration was reused without manual sign-in.

| Authenticated surface | Result |
|---|---|
| TROVE product list and commercial intelligence | PASS; target API reads200; nine analytical figures |
| Personal RELAY analytical workspace | PASS; target API read200; four figures |
| FORGE publisher and solver analytics | PASS; both target reads200; three figures each |
| Saved items and notifications | PASS; authenticated settled page access (no separately asserted target API status) |
| Professional RELAY analytics | PASS; target API read200; four figures |
| HAVEN intelligence | PASS; target API read200; existing legacy disclosure also200 with four charts and no alerts |
| HAVEN owned resources | PASS; target API read200 |

These checks verify existing account accessibility and representative persisted reads/analytical service integration. They do not re-prove every numerical formula, admin identity, financial/fulfillment transition, responsive state or HTTP mutation. Four-mode SQL rollback CRUD is separately scoped above. No comprehensive marketplace test suite or unrelated requirement work was performed.

Final health at **29 December 2026 21:31:52 UTC / 30 December 02:31:52 PKT**: web3000, API5000 `/health`, API5000 `/health/db`, analytics8000 `/health` all HTTP200. Observed elapsed times:2252.7ms,16.8ms,128.1ms,2180.1ms respectively; these local HTTP/connection measurements are not server execution benchmarks. Owned listeners remain webPID21924, APIPID9200 and PythonPID25372, under replacement launcher19364. The initial startup/compile failures are retained in earlier health artifacts. No unrelated process was stopped; normal services remain available and the finite audit/browser processes have completed.

To roll back only this activation, pass the protected external rollback directory to `scripts/Set-ConflumixLocalTls.ps1 -Mode Rollback -BackupDirectory <protected-directory>`, then run the ownership-checked service restart and health checks. Rollback validates the encrypted backup hash and expected current connection, restores the exact previous string and preserves other secrets. It will refuse to overwrite an unrelated later change. The previous Require policy encrypts the first segment without authenticating its server; rollback is recovery, not equivalent security. The backup was decrypted/compared successfully; a live rollback was unnecessary because activated connectivity passed. Do not overwrite or move the original protected backup between Windows accounts.

## Trusted references

- [Supabase official CA distribution](https://supabase-downloads.s3-ap-southeast-1.amazonaws.com/prod/ssl/prod-ca-2021.crt), independently retrieved and compared.
- [Supabase Studio certificate URL metadata](https://raw.githubusercontent.com/supabase/supabase/master/apps/studio/hooks/custom-content/custom-content.json), prior certificate provenance.
- [SSL enforcement and shared-pooler reconnection behavior](https://supabase.com/docs/guides/platform/ssl-enforcement), current documentation reviewed.
- [Why pg_stat_ssl can report false through the pooler](https://supabase.com/kb/troubleshooting/pg_stat_ssl-shows-ssl-false-when-connecting-via-the-connection-pooler-59edc3), provider explanation of both segments.
- [Npgsql transport security](https://www.npgsql.org/doc/security.html), VerifyFull and Root Certificate semantics.


## Final configuration decision

| Requested outcome | Result |
|---|---|
| Certificate verification | PASS: official fingerprint, issuer, validity, chain and hostname; negative trust/name rejection |
| VerifyFull activation | PASS: existing User Secrets only; activated API database health succeeds |
| Existing account accessibility | PASS: three genuine identities covering all four marketplaces and both FORGE roles |
| Marketplace regression checks | PASS within scope: ten real authenticated pages/reads/analytics and four rollback-only SQL CRUD fixtures |
| Performance impact | Physical median +47.980ms; warm SELECT1 median +0.499ms; slower tails and warmup/WAN uncertainty documented |
| Pooler-to-database TLS | FAIL for observed encryption: ssl=false before/after; hosted setting unchanged |
| Safe to enable hosted enforcement now | NO: confirm CLI/offline/team/deployed clients and coordinate pooler disconnect/reconnect window first |

The96-point ledger,247-control matrix, security trackers and lead guide are updated without changing original requirement bodies or inflating whole-control acceptance. Ledger verification passes96/247/18; counts remain23complete/71partial/2blocked and5verified/2unverified/174partial/35blocked/31N/A. Configuration01 local activation is complete; the separate hosted-enforcement action is explicit and remains with the lead.
