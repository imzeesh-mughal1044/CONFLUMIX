# Non-functional lead actions

30 December 2026. Only approval, dashboard, identity or infrastructure actions that the agent cannot activate under the current instructions are listed here. Routine source edits, tests, the isolated BFF and read-only diagnostics do not require another permission request. No command in this guide has been run merely because it appears here. Never paste secret values into chat, command history, screenshots or repository files.

## 1. Indexing closed; removal deferred by the lead

Configuration04/05 explicitly defers duplicate promotion-index removal. Selection/evaluation is complete; preserve both indexes and all83 migration entries. **No execution/history-repair/client-installation approval is requested for this assignment.** The earlier proposed standalone procedure is historical and must not be executed automatically. Fresh task-entry MCP confirms420app/ref indexes and both definitions remain. [Recorded handover](../database/CONFIGURATION_03_INDEXING_HANDOVER.md).

## 2. Complete hosted SSL enforcement readiness (local CA adoption done)

**Completed Configuration 01:** the API's existing User Secrets now use VerifyFull with the lead-downloaded, independently verified Supabase Root2021 CA. Positive/negative Npgsql and TLS-stream tests pass; restricted identity, session5432, runtime max4/min0 and all non-TLS settings remain. Protected DPAPI rollback is outside Git. See [the exact evidence, performance and client inventory](../security/CONFIGURATION_01_DATABASE_TLS.md). Do not repeat the old approval request to adopt the local CA.

**Still open:** actual pooler-to-PostgreSQL sessions report `ssl=false`; local VerifyFull cannot fix this second segment. The lead reports Enforce SSL OFF. No dashboard change was made. Immediate hosted enforcement safety is **NO / not yet certified**, because CLI effective policy and offline/team/deployed native clients are unverified and shared-pooler connections will be disconnected.

**Dashboard:** project `ddjwwkhvtcmuwkjjukbk` -> Database -> Settings -> SSL configuration. Before enabling enforcement:

1. Inventory native clients on every team machine/host, including Supabase CLI, SQL GUI, maintenance scripts, scheduled jobs and future containers. Verify each through the established endpoint using TLS (prefer VerifyFull plus a protected readable official CA), existing restricted credentials and a harmless read. Never share/export a connection URL or expand the application role. Do not assume missing sslmode means verified compatibility.
2. Confirm the API host can read its CA after restart; a future container needs its own CA mount/path. Preserve the local four-connection budget and timeout settings.
3. Coordinate a brief reconnect window; Supabase documents that enabling the setting closes every shared-pooler connection. Verify reconnect/error handling before and after, without retrying financial mutations blindly.
4. In the approved window the lead enables hosted enforcement, then repeats `/health/db`, genuine account/read/analytics checks and read-only `SELECT ssl, version, cipher FROM pg_stat_ssl WHERE pid=pg_backend_pid()` through the pooler. Require backend `ssl=true` with a TLS protocol/cipher. Client chain/name checks must still pass.
5. If a client fails, diagnose its TLS/CA/hostname/reconnect policy without disabling certificate validation or changing roles. Coordinate any hosted rollback explicitly; no dashboard toggle is delegated by this guide.

**Local recovery:** `scripts/Set-ConflumixLocalTls.ps1 -Mode Rollback -BackupDirectory <existing-protected-directory>` restores only the exact pre-activation connection from CurrentUser DPAPI, then use the existing ownership-checked restart and health scripts. It refuses unrelated subsequent changes. No local recovery was needed after successful activation. Never print rollback contents. Provider HTTPS Auth/Storage/Data APIs are distinct from native DB clients; no Auth/password dashboard change is required for this configuration.

**Cost/data:** no plan upgrade, account change, migration, payment or genuine marketplace write. Official [SSL enforcement behavior](https://supabase.com/docs/guides/platform/ssl-enforcement) and [pooler/backend TLS explanation](https://supabase.com/kb/troubleshooting/pg_stat_ssl-shows-ssl-false-when-connecting-via-the-connection-pooler-59edc3) support this sequence. Native Require can satisfy encryption enforcement but does not authenticate the server; use strict validation for new configurations.

## 3. Hosted settings: verification only, no changes

Configuration04: lead-reviewed minimum8, emailOTP600seconds/8digits, secure email change, retained rates, accessJWT3600, refresh reuse10, compromised-refresh detection, TOTP/AAL1-duration protection, CAPTCHA deferred, leaked-password unavailable and email confirmation temporarily disabled. Independent public/provider checks confirm email auto-confirmation, email/Google provider availability and issued3600second tokens. Other values remain lead-reported because no Auth Management settings reader is exposed. Do not ask to reconfigure these values, activate CAPTCHA or purchase an upgrade.

Local prospective policy8Unicode code points/72UTF8 bytes and genuine existing-account refresh/logout are verified. Public settings do not expose the provider's password minimum, OTP or session policy. [Exact setting-by-setting evidence](../security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md#b-hosted-authentication-settings).

## 4. One consolidated controlled-identity and interactive-provider procedure

All independently executable local work is complete. Only genuine provider mutation/interactive acceptance remains. Review [the consolidated procedure](../security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md#km-one-consolidated-lead-action-procedure-and-readiness): select an approved isolated identity/environment and recovery operator; separately authorize its password-boundary/recovery and factor lifecycle tests; never mutate genuine team/demo passwords/factors. Exercise real provider7/8/Unicode/byte boundaries, recovery/link expiry, actual TOTP enrollment/QR/AAL2/wrong-expired-reused-code/recovery/removal, then approved interactive Google sign-in with an agreed linking outcome and no duplicate profile. Current hosted Google identity count is0; source/initiation/denied-callback acceptance does not establish a real Google account session.

No new account, password reset, factor change, callback/dashboard change or BFF activation is authorized by this guide. Preserve existing Google/Supabase callbacks and linking semantics; don't export QR secrets, OTPs, passwords, cookies or tokens. Existing three local demo credentials now work through the one CurrentUser DPAPI store; no repeated manual sign-in or plaintext restoration is required. [Credential evidence and masked recovery commands](../security/CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md).

## 5. Approve any BFF rollout separately from the completed loopback laboratory

Review [BFF_AND_SESSION_MIGRATION_DESIGN.md](../security/BFF_AND_SESSION_MIGRATION_DESIGN.md) and the isolated HTTP implementation/tests. The normal application imports none of the laboratory code. Three existing accounts passed independent pilot sign-in, HttpOnly JavaScript isolation, concurrent reads, normal provider refresh, authorized reads and local pilot logout; HAVEN ownership passed. Fixture tests cover Google handoff/callback, private media bytes, multipart forwarding, private owner Storage paths, CSRF and account switching. They are not genuine Google, upload or distributed/serverless acceptance.

**Prerequisites/action:** approve a stable HTTPS pilot origin, durable server-side session/PKCE storage and cross-instance refresh coordination; validate actual hosting body/time/memory limits and direct-upload migration; select an opt-in service cohort. The current laboratory is loopback HTTP with an opaque HttpOnly/Lax cookie and bounded process-memory sessions. It deliberately loses pilot login on process restart. It is not a production session store. Do not make existing SDK cookies HttpOnly, globally change cookie names or migrate all consumers before compatibility is proven. Public-shop upload awaits quarantine; the pilot private Storage adapter retains normal owner RLS and does not distribute a secret key.

**Verification:** paired gateway/upstream latency, production Secure cookies, refresh races across instances/tabs, Google PKCE, private images, every upload family, logout/switch, ordinary test credentials and all four workspace roles. **Rollback:** remove the opt-in transport and pilot-origin/session configuration; preserve legacy cookies/provider identities. **Accounts/cost:** no reset or global invalidation; users who explicitly entered the pilot may sign in again after its rollback. Function/egress/session-store costs must be checked; no purchase/deployment authorized.

## 6. Approve exact immediate-revocation SQL and sensitive-route cohort

**Prerequisite/action:** review [SESSION_REVOCATION_EXACT_PROPOSAL.md](../security/SESSION_REVOCATION_EXACT_PROPOSAL.md), including exact SQL/rollback, current provider timeout semantics and the dedicated NOLOGIN/NOBYPASSRLS role. Direct catalog access returned42501; the supported `pg_policies` view was readable and showed zero policies on `auth.sessions`. Repeat that check and confirm names/default grants/memberships before approval. The runtime role receives no direct Auth access. Do not install the proposal simply to test it against genuine users.

**Expected/verification:** on a separately approved isolated identity, a locally revoked current session is rejected on the next opted-in sensitive request, while another device survives; missing/expired IDs fail401 and authority outage fails503. Measure actual function plans, latency and pool rentals. The isolated61-assertion fixture and SELECT1 floor are not a live guard installation.

**Rollback:** disable future opted-in enforcement, then apply only the documented schema/function/role rollback through maintenance identity; never delete Auth sessions or use CASCADE. **Accounts/cost:** proposed DDL changes no account rows, but future activation changes which sensitive requests are accepted. It adds DB work to the existing four-slot budget, not a new pool; no paid infrastructure or global revocation authorized.

## 7. Approve real ClamAV capacity/installation and later upload enforcement

Read [the actual environment and quarantine plan](../security/QUARANTINE_AND_ENGINE_ACCEPTANCE_PLAN.md). No maintained engine was found in Windows/Ubuntu WSL. Current Windows memory headroom is insufficient for a3–4GiB engine alongside the services; WSL virtual free memory is not extra physical RAM. Confirm adequate physical headroom first. Do not terminate unrelated applications, install Docker or buy infrastructure automatically.

If WSL installation is separately approved after capacity planning, run in **Ubuntu** (not the application startup script):

```bash
sudo apt-get update
apt-cache policy clamav clamav-daemon
sudo apt-get install --no-install-recommends clamav clamav-daemon
sudo systemctl stop clamav-daemon clamav-freshclam
```

Confirm the offered engine is maintained using the [vendor documentation](https://docs.clamav.net/manual/Usage/Scanning.html). Before starting, configure `/etc/clamav/clamd.conf` with `TCPAddr 127.0.0.1`, `TCPSocket 3310`, `MaxThreads 1`, `MaxQueue 2`, `StreamMaxLength 5M`, `MaxFileSize 5M` and `AlertExceedsMax yes`; retain the package's private signature directory/user/log configuration and avoid duplicate conflicting directives. Keep FreshClam's signed official database sources; no disabling signature validation or stale-definition fallback.

```bash
sudo freshclam
sudo systemctl start clamav-daemon clamav-freshclam
clamdscan --version
ss -ltn 'sport = :3310'
```

On Windows, verify `Test-NetConnection 127.0.0.1 -Port 3310`. If WSL loopback forwarding is unavailable, do not widen the scanner bind address; use a separately approved native Windows vendor package or reviewed private transport. WSL remains optional and is not an application prerequisite.

**Verification:** actual clean/EICAR, freshness, stale/outage/timeout/oversize/empty/cancellation tests, loopback-only reachability, then every upload family and private quarantine/release/replay case. Use only approved isolated files/records/objects; no public scanner submission. Multipart and direct public-shop uploads must both be covered. Only after real acceptance and reviewed private-bucket/schema changes may a separate approval enable `MalwareScan:Enabled`.

**Rollback:** stop only the approved engine service and remove a future opt-in enforcement configuration; preserve quarantine evidence and all historical assets. Do not call unscanned files clean. **Accounts/cost:** credentials unaffected; enforcement can temporarily reject new uploads. Engine packages are free; memory/bandwidth/hosting capacity must be approved. No installation, EICAR execution, bucket change or enforcement occurred here.

## 8. Configuration06: approve exact backup/export and isolated recovery

Use the single consolidated procedure in [CONFIGURATION_06_BACKUP_AND_RECOVERY.md](../security/CONFIGURATION_06_BACKUP_AND_RECOVERY.md#fh-one-consolidated-lead-action-procedure). It supersedes the earlier broad export template here. Approval must name the proposed external BACKUPS destination, verified encrypted staging plus portable age archive, independent key custodian, exact database/Auth/Storage-byte/source/config/external-asset scope, maintenance client/identity, compatible isolated target and offline retention/egress budget. No genuine export or target provisioning has occurred.

Dashboard owner inspects actual subscription/Database Backups/PITR entitlement and usable timestamps without changing settings. MCP is connected but exposes no billing/backup/restore tool. Preparation verified83hosted and83local migrations with five timestamp mismatches (not repaired),8buckets/203objects/22339800declared bytes and11synthetic SQLite recovery invariants. The reviewed paginated Storage copier and target-specific managed-schema TOC/grants scripts remain prerequisites. Real PostgreSQL/Auth/Storage recovery, encryption portability, off-machine key custody and RPO/RTO are unverified. Do not enable paid features, restore over the active project, reset passwords or assume a database dump contains object bytes. No new credential re-entry is needed on the current machine.

## 9. Approve any retention executor

The current implementation is review-only, with no deletion executor. Read-only dry-run: marketplace engagement250, RELAY engagement8, notifications209, uploaded assets207; all are within the observed December2026 period and none older than90days. These are observations, not deletion eligibility. Preserve marketplace, financial, order, contribution, allocation, fulfillment and engagement history regardless of age during this assignment.

**Prerequisite/action:** approve exact table/object predicates, references, holds, academic-evidence period, encrypted backups and rollback before any future scheduler. Source dates/denominators must remain visible in Data Science reports; deleted observations must never become reported zero activity. Do not shorten the reporting period silently. **Verification:** a second count-only dry-run, reference/hold checks and isolated fixture restoration. **Rollback:** no current action needs rollback; an activated deletion would require a proven approved backup, so it cannot be enabled on a merely theoretical recovery claim. **Accounts/cost:** deletion could affect evidence/history; none is approved. No purchase required for planning.

## 10. Select and approve external alert delivery

Local UTC/redacted request, query/acquisition/pool, cache, analytics, health/resource and threshold/recovery records are available. The local reviewer sends no network notification. Choose an approved destination and owner; store its credential in the existing OS/host secret mechanism, outside the repository. Review a sanitized alert envelope containing rule, component, time window, counts and correlation reference only—no email, JWT/cookie, payment body, object URL or file content.

**Action/verification after explicit send approval:** deliver one clearly labelled isolated alert and one recovery notice, verify receipt, deduplication, quiet-period/rate bounds and receiver authorization, then enable only reviewed thresholds. Do not connect ordinary API users to private metrics or security logs. **Rollback:** disable the sender/destination configuration while retaining local observations. **Accounts/cost:** no account changes; notifications go to people/services only after approval. Confirm an existing free entitlement; no paid monitoring plan is authorized. No notification has been sent.


## Configuration07 — one consolidated activation decision

Preparation and independently executable tests are complete; no immediate hosted activation is recommended. Review [RLS report](../security/CONFIGURATION_07_ROW_LEVEL_SECURITY.md) and [revocation report](../security/CONFIGURATION_07_SESSION_REVOCATION.md), the167-table/18-view classification and all versioned files in docs/database/proposals/configuration-07.

1. Supply an approved compatible disposable PostgreSQL environment; no new paid service is required or authorized. Execute the exact isolated acceptance contract with synthetic rows/roles, not a production restore.
2. Require real SQL owner/foreign DML, missing-context, commit/rollback/cancel/reuse/concurrent-user and session-function acceptance, query plans and median/p95/poolmax4 measurements. Current207HTTP/18recording-ADO assertions are not those tests.
3. Review and integrate every user_setting consumer (including first-login/public preferences), narrowly privileged revocation writers and provider/logout/security-event semantics. Keep ordinary account switching local in scope. Do not introduce runtime Auth/table grants.
4. Account explicitly for Configuration06 deferred operational backup. Re-run read-only v01_preflight.sql and inspect defaults, policy/function/role names and current history. No automatic history repair or duplicate-index removal.
5. Approve exact CLI-registered SQL and a named pilot cohort only after the above. RLS and revocation proposals are independent transactions, with lock2s/statement30s. API marked-route flag is Security:SessionRevocation:Enabled; do not enable until the database authority and complete writer semantics are accepted. No normal route currently has the marker.
6. Read-only postflight and all existing-account/workflow acceptance; on failure disable pilot routes first and use the exact scoped rollback only after preserving committed denial evidence. Never delete provider sessions or business records as rollback.

No password, account, SSL enforcement, global BFF, CAPTCHA, financial, deployment or Git action is included. No current lead action is needed merely to keep existing local accounts usable; all outstanding gates are specific. Ledger totals unchanged. Stop at Configuration07.


## Configuration08 — consolidated pilot and matching decision

31 December2026 PKT. This is the current continuation; earlier “stop at Configuration07” wording applies to that completed assignment only. See [Configuration08 A–O](../security/CONFIGURATION_08_HTTPONLY_AND_BFF.md).

1. Review the exact GET/HEADcohort and static421-file token dependency inventory. Do not add HttpOnly to existing Supabase cookies or globally change typed transports. Normal BFF_PILOT_ENABLED remains unset/false.
2. Current isolated single-process Next adapter uses BFF_PILOT_ORIGIN, existing NEXT_PUBLIC_API_BASE_URL and Supabase publishable configuration. A future production cohort needs approved durable encrypted custody, distributed refresh/expiry/rate controls, HTTPS and measured free capacity; the current VERCEL=1guard rejects this memory-only implementation. No paid service is assumed or authorized.
3. Require controlled provider Google/registration/recovery/MFA/local-logout/required-refresh acceptance with an approved isolated identity. Supabase redirect candidate is the exact canonical `/api/bff-pilot/auth/callback`; preserve existing callbacks, query/state/PKCE binding and Google’s existing Supabase provider callback. Verify dashboard query matching and code/query-log redaction first. No dashboard change or genuine mutation occurred here.
4. Approve one typed read boundary first, preserve separate cookies/legacy sessions and one refresh owner. Accept private media, uploads/scanner/association, streaming/range/export/video limits and payment idempotency/redirect interfaces separately before widening mappings. Existing browser Storage remains untouched.
5. Compare cold/warm HTTPSmedian/p95, provider/refresh overhead, concurrency, memory/egress and failure isolation. Current loopback results are slower and not a production SLA. Keep VerifyFull/max4; BFF/Python add no DB pools.
6. Rollback current pilot by disabling its flag/stopping only its owned instance and discarding its memory, with no provider signOut or legacy cookie/session migration. Later typed transport/vault rollout needs reviewed retention/rollback; never global logout/reset.
7. For HAVENmatching, review [exact separate operational proposal](../security/CONFIGURATION_08_MATCHING_REEVALUATION_PROPOSAL.md). Ready schema/stale stamp is verified; no forced refresh. Any instrumented genuine cycle can update global matching/notifications and must account for deferred Config06backup. Do not move the stamp forward or widen120s to hide snapshot age.

No migration, role/RLS/revocation activation, provider setting, payment, export, deployment or Git operation is authorized by this continuation. Ledger totals unchanged. Stop at Configuration08.


## Configuration08A — 31 December2026 PKT

Configuration08A consumed exactly one approved owner refresh attempt:409, no retry. Coordinate the other evaluator owner and approve one additional bounded attempt only after isolated transactional equivalence and runtime coordination. Intermittent scheduled freshness503 remains; Configuration09/integration stabilization acceptance is not granted. Do not stop unrelated services, weaken120s freshness, change snapshot stamps, enlarge pool4, or assume a Configuration06 operational backup.

See [the A–L handover](CONFIGURATION_08A_HAVEN_MATCHING_STABILIZATION.md).


## Configuration08B — 31 December 2026 PKT

08B preparation complete; no additional refresh POST. To load coordination safely, approve one graceful restart of the task-owned shared launcher followed by independent launchers, or supply an independent API control path: current concurrently -k/shared console can stop web and analytics when API exits. After direct PID correlation and real scheduler pause, present a fresh gate and obtain separate approval for exactly one POST. Restore scheduling afterward and observe six minutes. Backup06 still deferred; no09.


### Configuration08B authorized independent-runtime continuation —31 December2026

The lead authorized graceful separation of the concurrently -k group. Web3000
PID23688 and analytics8000 PID19720 now survive API-only restart. A normal
scheduled API12988 cycle directly correlated PostgreSQL backend3981385 and lock
72006001/transaction05:38:08.221295Z; it committed in47.730s with227 commands.
Current API11704 logs one worker, scheduling explicitly paused. Read-only samples
over a full scheduler interval found no matching lock or stamp advance. All
general/DB health checks200 and approved HAVEN identity/ownership reads passed.
VerifyFull/session5432/pool4 retained. No refresh POST has been issued. Previous
orchestration-permission/unloaded-source blockers are superseded; explicit one-POST
approval and genuine isolated PostgreSQL equivalence remain outstanding. Snapshot
age grows beyond120s while paused, as designed; no freshness extension. See
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md for current evidence,
operational side effects and default-scheduler restoration. No acceptance totals
changed, Configuration06 backup still deferred, Configuration09 not started.


### Configuration08B final approved operational execution —31 December2026

Exactly one explicitly approved prepared-runner refresh POST returned200 in
87.979s; API11704/backend3984711 committed,229 measured client commands,
87.460s post-commit snapshot age and32.540s remaining freshness. No retry.
Protected counts, decisions, notification uniqueness and financial/sponsorship/
allocation canonical digests matched before, immediately after and after observation.

Normal scheduling is restored on independent API18936 (one worker/true);
web23688 and analytics19720 retained their identities; final general/DB health200.
The365.939s authenticated observation records all19 samples per endpoint:
matching13x200/6x503, analytics12x200/7x503; six worker cycles committed, recorded
acquisition failures/pool timeouts0. Overall PARTIAL; sustained120s freshness FAIL.
No semantics extension or clean-window resampling. Genuine isolated PostgreSQL
equivalence remains unverified; Configuration06 backup remains deferred.

Unexpected hosted history drift:83 before/immediately after POST,84 after the
window; new20261231060331 shared_account_theme_preference, actor unverified.
This agent performed no migration/DDL/history write; no repair attempted. Treat
environment isolation as PARTIAL and seek lead review. Exact current criteria,
all response samples, durations, metrics, digests and limitations:
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md. Previous waiting-
approval/paused-service notes are historical. No Git writes or Configuration09;
96/247 acceptance totals unchanged.


Configuration08B closure follow-up: lead acknowledges the additional migration; no migration acknowledgment blocks closure. Authorized execution/reporting complete for review. Measured freshness FAIL and overall PARTIAL remain unchanged. No additional POST or Configuration09.


### Configuration09 upload and resource security —31 December2026

Existing clamd adapter reused, still default-off. Multipart filename/type/content/
size admission now runs even without scanning; two active upload requests and two
direct-object verifications, no waiting queues, bounded deadlines and actual-byte
validation. WebP dimensions and CSV formula-prefix escaping strengthened.
Backend build0 warnings/errors; UploadScanning55 isolated (including real ASP.NET
buffer cleanup, fake engine/Storage); SharedAccount50; Python23; frontend typecheck
pass/lint0 errors5 unchanged-file warnings; live12/12 negative/read-only checks.
No genuine engine/EICAR or durable quarantine acceptance. No private files sent
externally. Seven buckets private, shop bucket public, hosted limits/policies
unchanged. Current machine8072MiB total/941MiB available; installation not safe
against cited engine guidance. See CONFIGURATION_09_HANDOVER.md,
CONFIGURATION_09_RESOURCE_CAPACITY.md and CONFIGURATION_09_MALWARE_SCANNING.md
under docs/security. No status promotion:96 totals23/71/2;247 totals5/2/174/35/31.
Full requirement bodies preserved. No evaluator/freshness changes or additional
refresh; backup/global security activations remain deferred. Stop at09.

## Configuration12 final disposition — 1 January2027

All58PRs are already merged. Do not merge old security/marketplace branches again.
Lead must save/review the current documentation,fetch and prepare a fresh main-based
reconciliation branch before source restoration. Restore lost observability and
accepted11/11Aevidence/10.1status; require actual repaired-tree CI. Pillow remains
an upstream release blocker; obtain original theme migration and privileged
read-only history from its owner. PostgreSQL installation is DEFERRED for memory,
not another current approval request. Existing backup/provider/TLS/global-control
deferrals remain. [Exact commands,order,recovery and gate owners](NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12--final-integration-and-release-gates--1-january-2027).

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
PARTIAL/production NOT READY. [Evidence and exact handover](NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12a--integration-repair-and-pillow-independent-rendering--1-january-2027).
