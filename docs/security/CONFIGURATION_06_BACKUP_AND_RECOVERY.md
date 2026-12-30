# Configuration 06: backup, recovery and business continuity

30 December 2026. Preparation complete within authorized scope; operational recovery **not verified**. No genuine export, restoration, deletion, account mutation, migration/history repair, privilege expansion, installation, purchase, deployment or Git write occurred. The proposed BACKUPS directory was absent and has not been created. Configuration05 remains accepted within its local scope; genuine hosted MFA/Google/recovery acceptance remains separate.

## A. Capability assessment and entitlement

Supabase MCP is connected to `ddjwwkhvtcmuwkjjukbk`. Bounded read-only catalogue/aggregate queries succeeded. Available tools include SQL, migrations, tables, Storage configuration/buckets, extensions, functions and documentation. They provide **no subscription/billing inspection, backup listing/export or restore capability**. No Management API credential was sought or extracted. Current plan, automatic-backup enablement, actual retention, last usable backup, downloadable format, PITR status and recoverable window remain **unverified**. A free-tier deployment objective is not entitlement evidence.

Provider documentation checked30December: [daily backups](https://supabase.com/docs/guides/platform/backups) cover Pro/Team/Enterprise, with7/14/up-to30days respectively; Free projects are advised to maintain off-site logical exports. PITR is a paid-plan add-on, not an assumed free feature. Do not enable it. Database backups exclude Storage object bytes and custom-role passwords. These are documented capabilities, not assertions about this project's purchased features. Current hosted version17.12 falls within the provider's documented physical-backup generation versions, but this does not prove a retained or downloadable backup exists.

Supported native mechanisms are PostgreSQL `pg_dump` custom logical archives, `pg_restore`, `psql`, and separately `pg_dumpall --roles-only --no-role-passwords`; [PostgreSQL17 docs](https://www.postgresql.org/docs/17/app-pgdump.html). Supabase CLI is another provider-supported route but requires version/help inspection, compatible dependencies and approval before installation. It is not installed/on PATH here. Neither `pg_dump`, `pg_restore`, `psql`, Docker, age nor7z was found on PATH; the conventional Windows PostgreSQL installation directory is absent. Windows `tar.exe` is available. No infrastructure was installed.

## B. Sanitized recovery inventory

Full object names, kinds, owners, role flags, explicit table grants, default privileges, policy metadata, constraint validation flags, trigger names and all83 migration version/name entries: [catalogue JSON](evidence/CONFIGURATION_06_CATALOG.json). [Dependency JSON](evidence/CONFIGURATION_06_DEPENDENCIES.json) records schema grants, custom-role membership and managed-schema counts. These contain no rows, email addresses, object paths, policy predicates, function bodies, role password hashes or tokens. Estimated relation row counts are catalogue estimates, not exact backup comparison baselines. Query transactions were read-only with8–10second statement limits.

| Scope | Verified inventory |
|---|---|
| PostgreSQL |17.12; database size321,058,483bytes at inventory time; size is not predicted dump size |
| app |115tables,1view,1sequence,385indexes;858constraints,45functions,86noninternal triggers,32policies |
| ref |15tables,35indexes;61constraints,3functions,6noninternal triggers,5policies |
| auth |27tables,112indexes,1sequence;110constraints,4functions;7users and7identities, no identity contents read |
| storage |10tables,27indexes;26constraints,24functions,11noninternal triggers,13policies |
| Migration history |83entries; latest20261224172243_shared_marketplace_engagement;83local SQL files |
| Roles | Four custom roles retain no superuser/create-role/create-DB/bypass-RLS/replication capability; API login inherits conflumix_app; migration owner and provider roles remain separate |
| Encryption dependencies |supabase_vault0.3.2 installed, vault.secrets count0; no decrypted Vault view queried. Installed extension/version list retained |
| Shared accounts |8app users versus7Auth users; preserve existing mappings, do not force counts equal or create/delete accounts |

Module coverage: TROVE product/listing/stock/cart/order/status/return/shipment/promotion tables; RELAY listing/media/condition/offer/negotiation/reservation/transaction/handover/return records; FORGE task/skills/proposals/assignment/submissions/revisions/completion/attachments; HAVEN organization/needs/resources/matching/claims/allocations/sponsorship/financial contributions/handover/receipts/impact. Shared item/lifecycle, identity/profile/address/seller/store/verification, notifications/reviews/saved/activity/moderation, payments/attempts/provider events/idempotency, engagement and reference geography all appear in the named catalogue. Payment references and financial rows were not exported or initiated. Python computes from persisted sources; cache is disposable, source history is not.

| Bucket | Public | Object count | Declared bytes |
|---|---|---:|---:|
|forge-profile-media|false|4|241395|
|forge-task-attachments|false|33|5229932|
|haven-need-documents|false|0|0|
|haven-organization-documents|false|1|62942|
|haven-resource-media|false|20|1803577|
|product-media|false|135|12751182|
|seller-shop-media|true|4|1896654|
|seller-verification|false|6|354118|

Eight buckets,203metadata entries,22,339,800declared bytes. Counts do not prove byte availability or integrity; no actual object was downloaded. Preserve current bucket privacy,5MiB configured per-file limits and original policies; in particular product-media remains private behind server delivery. No blanket public-bucket change is permitted.

### Migration reconstruction gate

Equal counts do not establish matching histories. Five hosted timestamps differ from local names; complete versions/names are in the catalogue. Proposed same-purpose mappings require content/statement checksum review before any replay; names alone do not prove equivalent SQL:

| Hosted version | Local file version |
|---|---|
|20261206065757|20261206070000|
|20261210134324|20261210180000|
|20261212175130|20261212170000|
|20261212204039|20261213000000|
|20261212205136|20261213010000|

Preserve hosted history separately from the local source manifest. Do not repair/rename/replay on the active project. Migration-only reconstruction does not recover data, images, passwords or platform settings. Do not combine full schema restoration with blindly replaying all migrations. Both deferred promotion indexes remain present. Lifecycle writes remain disabled; no activation is part of recovery preparation.

## C. Seven-part recovery architecture

| Part | Approved future backup contents / recovery dependency |
|---|---|
|A PostgreSQL|Single consistent logical archive of explicitly approved schemas/data, sequences and definitions; separate reviewed roles/membership/grants with role passwords excluded. Retain owners/ACL metadata in archive, enforce reviewed restricted target grants on restore |
|B Supabase Auth|Separately approved sensitive auth schema/data scope preserving immutable user UUIDs, password-hash compatibility, identity links and required dependencies. Provider-managed base versions must match. Application profiles alone cannot recover Auth. Auth settings, OAuth client secret/callbacks, SMTP, JWT/signing configuration and external factors require independent secure configuration recovery. Do not assume sessions survive target issuer/key changes or that factor secrets are portable; controlled reauthentication/factor recovery must be proven without changing genuine accounts |
|C Storage|Bucket configuration/policies plus paginated object metadata AND actual bytes, per-object SHA256/size/content-type/cache metadata. Paths/owners stay inside encrypted material. Restore via supported server Storage APIs, never make private buckets public. Reconcile uploaded_asset/media/attachment references with newly restored object metadata; do not blindly import old storage.objects rows and then create conflicting API objects |
|D Migrations|Every local SQL file hash + current hosted83-entry history and approved reconciliation mapping; target-only reconstruction baseline and historical custom policies/triggers on managed schemas |
|E Source/configuration|Lead-controlled current working tree snapshot (dirty files included), dependency locks, build/start configuration, CA certificate/fingerprint and environment-variable NAMES. Separately approve encryption of actual server User Secrets, frontend local settings, analytics matching key, Safepay credentials/webhook configuration and provider secrets; never put them into source/manifests/logs. Existing Git commit alone omits current uncommitted work |
|F External assets|Explicit allowlist of F:\CONFLUMIX-DEMO source media/licensing manifests and operational scripts. No recursive browser-profile/cache/transcript export. Uploaded Supabase bytes and local originals are distinct; a laptop copy alone is not disaster recovery |
|G DPAPI|Existing same-owner/machine files can support local continuity, not cross-machine identity recovery. On a new Windows identity/machine, re-enter approved account passwords with the existing masked setup commands; recover passwords from lead's independent approved password manager, not the encrypted CLIXML alone |

[Provider migration cautions](https://supabase.com/docs/guides/platform/migrating-within-supabase/backup-restore) confirm that Storage bytes, Auth settings/API keys, extensions and integrations require additional handling. Vault encryption-root-key recovery is a separate sensitive dependency if encrypted content is introduced later; zero current Vault secrets is not a permanent guarantee. Never request/export root keys in this preparation phase.

## D. Proposed destination, encryption, integrity and retention

Propose `F:\CONFLUMIX-DEMO\BACKUPS\<UTC-yyyyMMddTHHmmssZ>-<source-version>\`, outside repository, with an owner/SYSTEM-only protected DACL using the existing `Set-ConflumixPrivateDacl` helper. This exact path, contents and mechanism require lead approval **before creation/export**. Reject repository descendants, junctions/reparse points and unexpected ACL grants. ACLs alone are not encryption.

Proposal: stage sensitive plaintext only on a verified encrypted BitLocker volume/container mapped below BACKUPS; package into a portable passphrase-encrypted **age** archive. [age official usage](https://github.com/FiloSottile/age) documents interactive passphrase encryption/decryption; [Microsoft BitLocker](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/) describes volume encryption. Neither installed age nor encrypted-volume availability is verified. Provisioning/installing/enabling these requires separate approval. If encrypted staging is unavailable, stop before export. No homemade encryption or CurrentUser-DPAPI-only disaster archive.

Keep the high-entropy archive passphrase and volume recovery key in an independently recoverable lead-approved password manager/offline custody, separate from archive/laptop; test recovery access with a synthetic archive first. Never put passphrases in arguments, shell history, environment logs, repository, manifest or chat. Restrict decrypted staging and operator terminal (no transcription). Encryption protects offline copies, not a compromised logged-in operator. Do not claim secure SSD erasure from ordinary deletion.

Inside encryption: relative path/size/SHA256 manifest; backup start/endUTC, schema scope, provider/server/client versions, source file hashes/dirty snapshot ID, hosted migration history, selected role/grant baseline, row totals and invariant totals at a consistent cut, Storage start/end manifests and configuration inventory. Outside encryption: opaque backup ID, UTC, archive size and SHA256 only. Anchor its digest in independent protected custody; a same-folder checksum alone does not prevent malicious replacement. Verify hashes and decryption before designating a backup usable.

Recommended retention, not activated:7daily copies plus2weekly copies and one pre-change/evaluation milestone; retain academic evidence through the lead-approved post-evaluation period. Never auto-delete genuine backups in this task. Maintain one encrypted offline/off-machine copy on already approved existing media. Same F: disk does not protect against machine/disk loss or ransomware. Initial planning reserve >=5GiB free for DB/object staging, archive, verification and isolated restoration, plus separately measured source/external-asset sizes; actual size/egress unknown. Roughly0.32GBdatabase +0.022GBdeclared objects is only a sizing input. No new storage purchase or cloud sync authorized. Local tools have no subscription fee; media capacity, local compute and provider egress limits still require confirmation. PITR/new hosted environments may incur costs and remain prohibited.

## E. Proposed RPO/RTO — unmeasured

| Scope | Proposed objective | Prerequisite |
|---|---|---|
|Normal academic demo|RPO<=24hours; RTO<=8working hours|Successful daily full logical/config/object backup, offline replication and proven isolated restore |
|Immediately before planned change/evaluation|RPO<=1hour at approved quiet-window cut; RTO<=4working hours|Fresh complete verified backup, available operator/environment/keys and rehearsed procedure |
|Complete machine loss|RPO<=24hours; RTO<=1–2working days|Off-machine copy, independent keys/passwords, replacement machine and permitted tooling |

RPO measures allowable lost committed work since the last complete recoverable cut, not since a job was scheduled. A failed/missing Storage copy invalidates a complete-cut claim. RTO includes diagnosis, approvals, infrastructure/configuration, database/objects, reauthentication and acceptance. Neither target is achieved/measured here; without a verified backup actual recoverable loss and time are unknown.

## F/H. One consolidated lead-action procedure

**Approval record:** approve destination above, encrypted staging + age mechanism/key custodian, named operator and maintenance identity, exact app/ref/auth/storage/history/role/config/external-file export scope, sensitive hashes/factors/documents handling, quiet window, retention/offline media/egress budget and a specific isolated target. Separately approve compatible PostgreSQL17 clients/age and any local Supabase runtime installation/resources. Do not use the restricted API login for full backup or reset a password to gain access. Current MCP connection is sufficient only for today's metadata assessment.

1. Dashboard owner records Billing/Subscription actual plan, Database → Backups scheduled/PITR pages, latest successful recoverableUTC, retention/format/download availability. Inspect only: do not press Restore, enable PITR, upgrade plans, change SSL enforcement or create a project. Record Auth/provider versions/settings and Storage privacy/limits via approved secure configuration inventory. No mandatory dashboard change is required by this proposal.
2. After approval, verify exact target paths/ACL/encrypted staging and independently recoverable key custody. Confirm source project/ref,17.12compatibility and `pg_dump --version`, `pg_restore --version`, `psql --version`, `pg_dumpall --help`, `age --help`, `tar --help`. Use official pinned, verified binaries. Supabase CLI alternative must first inspect installed `--help`; no guessed CLI dump flags are supplied here.
3. Obtain already approved maintenance host/username through Dashboard Connect. Prefer supported direct connection, or documented session5432 pooler for IPv4; no transaction6543 dump session. Use native masked password prompt, VerifyFull and approved CA. Preserve runtime pool4; backup uses one connection/no parallel jobs, coordinate total hosted connections with other developers. Client-to-pooler VerifyFull does not resolve the separate observed pooler/backend ssl=false segment.

The following is a **future operator template**, not executed. `$stage` must already be the approved empty encrypted staging directory outside the repository; `$backupHost`, `$backupUser`, `$approvedCa` come from the reviewed Connect panel/trust anchor. No password is assigned to a variable or argument. Check every exit status; stop on warnings indicating missing objects/permissions rather than broadening roles:

```powershell
$env:PGSSLMODE = 'verify-full'
$env:PGSSLROOTCERT = $approvedCa
$payload = Join-Path $stage 'payload'
# payload must already exist as an empty protected folder on encrypted staging.
pg_dump --host=$backupHost --port=5432 --username=$backupUser --dbname=postgres --password --format=custom --schema=app --schema=ref --schema=auth --schema=storage --schema=supabase_migrations --file="$payload\database.dump"
if ($LASTEXITCODE -ne 0) { throw 'Database export failed; preserve restricted diagnostics' }
pg_dumpall --host=$backupHost --port=5432 --username=$backupUser --database=postgres --password --roles-only --no-role-passwords --file="$payload\roles.sql"
if ($LASTEXITCODE -ne 0) { throw 'Role metadata export failed; do not expand privileges' }
pg_restore --list "$payload\database.dump" | Set-Content -LiteralPath "$payload\archive-toc.txt" -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw 'Archive inspection failed' }
```

`pg_dump` provides one database-consistent snapshot; roles, settings and Storage API are separate. Approve a write-free window before exact row/financial/source manifests, or implement an approved shared-snapshot export protocol and reconcile changing objects. Do not claim serial queries while writes continue give atomic cross-service backup. Full auth data is highly sensitive and must be explicitly approved; do not narrow export silently and call it complete. Owner/ACL metadata retained for review; custom-role passwords intentionally absent. This schema-scoped archive excludes other schemas such as Vault; the zero-secret observation must be rechecked before approving scope. Any new encrypted dependency requires a revised scope, not silent omission.

4. Approved server-side Storage operator uses the existing pinned Supabase SDK: paginate every bucket/prefix with `.storage.from(bucket).list(prefix,{limit:100,offset,...})`, recursively walk folders (list is not recursive), download each approved object using `.download(path)`, and record exact bytes/SHA256/metadata inside encrypted staging. Use original object-path manifest keys, not unsafe local paths; map to opaque local filenames. Do not print keys/signed URLs. Repeat metadata listing and reconcile changes/missing files. Existing code has no complete approved recovery copier; one must be reviewed/tested with synthetic nested pagination, permissions and resume before any genuine export. This is an explicit tooling gate, not an assertion that a SQL export covers objects.
5. Copy only approved current source/locks/config/external assets into the encrypted staging allowlist; no `.git`, browser profiles, node_modules, build outputs or general home-directory backup. Record immutable hashes of all83local migration files and the actual hosted history. Generate inside-stage SHA256 manifest excluding itself, using relative paths and file lengths. Bind all steps to one backup ID/cut and record mismatches as incomplete. Use the existing secure credential re-entry process for cross-machine recovery rather than decrypting/exporting passwords into this package. The preparation-only [verification JSON](evidence/CONFIGURATION_06_VERIFICATION.json) contains local migration hashes and both unmatched timestamp sets, not a genuine backup.

```powershell
# Preconditions: approved stage complete, manifests checked, output is a new path.
$manifestPath = Join-Path $payload 'sha256-manifest.json'
# Before enumeration, reject all reparse points in the approved payload tree.
$manifestRows = @(Get-ChildItem -LiteralPath $payload -File -Recurse | Where-Object FullName -ne $manifestPath | ForEach-Object {
    [pscustomobject]@{
        Path = $_.FullName.Substring($payload.Length).TrimStart('\')
        Bytes = $_.Length
        SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
    }
})
$manifestRows | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding utf8
tar -cf "$stage\payload.tar" -C "$stage\payload" .
if ($LASTEXITCODE -ne 0) { throw 'Packaging failed' }
age -p -o "$archivePath" "$stage\payload.tar"
if ($LASTEXITCODE -ne 0) { throw 'Encryption failed' }
Get-FileHash -Algorithm SHA256 -LiteralPath $archivePath
# Keep this digest in independent protected custody, not only beside the archive.
age -d -o "$verifyStage\payload.tar" "$archivePath"
if ($LASTEXITCODE -ne 0) { throw 'Decryption verification failed' }
tar -tf "$verifyStage\payload.tar"
```

`payload` contains database.dump, reviewed roles metadata, restricted manifests, object bytes and approved source/configuration. `$archivePath` is a new opaque .tar.age file under the approved backup folder; `$verifyStage` is a separate empty encrypted private staging directory. Validate archive entries against absolute paths, traversal, links and drive prefixes before extraction. After that review, into an already created empty encrypted `$verifyStage\payload` directory, run `tar -xf "$verifyStage\payload.tar" -C "$verifyStage\payload"` and check its exit code. Verify every inner hash and completeness, then make the encrypted off-machine copy and compare its hash. Secure staging retirement requires lead retention/storage handling; no automatic recursive delete is provided.

Expected operator evidence: all native commands exit0, no omitted-object or permissions warnings, archive TOC contains every approved schema/data dependency, all expected objects downloaded, start/end manifests reconcile, inner and copied-archive digests match, decrypt succeeds and isolated acceptance passes. A partial archive, successful checksum alone or successful SQL restore alone is not a complete usable backup.

6. **Isolated restoration prerequisites:** an explicitly approved empty compatible local Supabase stack/PostgreSQL17target, provider-managed auth/storage base versions, required extensions and reviewed custom roles. Plain PostgreSQL alone cannot prove Supabase Auth/Storage recovery. Use alternate isolated ports, no existing3000/5000/8000bindings, no live project linkage, no outgoing provider/payment/mail/webhook/job traffic. Keep lifecycle/background mutations disabled. Source and target project/database identities must be independently compared; reject `ddjwwkhvtcmuwkjjukbk`, source pooler endpoints and any non-loopback restore host. Review archived SQL as code; do not execute arbitrary role metadata or reset custom-role passwords on production.
7. Inspect TOC/schema and create a reviewed target-specific `restore.list`: include app/ref dependencies/data/sequences and appropriate managed Auth data/customizations; exclude provider base DDL already supplied by the compatible target. Handle Storage through API replay: exclude old managed object/bucket data that would conflict with API creation; retain it for reconciliation. Preserve original immutable user IDs/owners and configure a separate target-only restricted login through secure operator provisioning. Review grants/default privileges/policies/function search paths rather than importing provider roles wholesale. Trigger/FK restore ordering must be rehearsed; do not globally disable integrity and then declare success. There is no preapproved universal TOC or grant script for an unprovisioned target.

```powershell
# Target verified empty/isolated; reviewed roles/base schemas already established.
$restoreHost = '127.0.0.1'
$restorePort = 55432
$restoreDb = 'conflumix_recovery_isolated'
$env:PGSSLMODE = 'verify-full'
$env:PGSSLROOTCERT = $approvedIsolatedTargetCa
psql --host=$restoreHost --port=$restorePort --username=$restoreUser --dbname=$restoreDb --password --no-psqlrc --set=ON_ERROR_STOP=1 --command='SELECT current_database(), inet_server_addr(), inet_server_port();'
if ($LASTEXITCODE -ne 0) { throw 'Target identity check failed' }
# Operator confirms this is the approved target, never the source.
pg_restore --host=$restoreHost --port=$restorePort --username=$restoreUser --dbname=$restoreDb --password --single-transaction --exit-on-error --no-owner --no-acl --use-list="$verifyStage\restore.list" "$verifyStage\payload\database.dump"
if ($LASTEXITCODE -ne 0) { throw 'Isolated restore failed; do not proceed' }
psql --host=$restoreHost --port=$restorePort --username=$restoreUser --dbname=$restoreDb --password --no-psqlrc --single-transaction --set=ON_ERROR_STOP=1 --file="$verifyStage\reviewed-target-grants-and-policies.sql"
if ($LASTEXITCODE -ne 0) { throw 'Target security restoration failed' }
```

These variables/ports are a proposed target contract, not an existing service. Use target-specific trusted TLS settings; source PGSSLMODE/CA does not automatically trust local certificates. Provision loopback TLS with a trusted target CA or obtain explicit isolated transport approval before connection; do not weaken production TLS. No `--clean`, `--create`, active-project restore or unreviewed `roles.sql` execution. For migration-only reconstruction instead of archive schema restore, use an approved reviewed83-file order/mapping on a fresh compatible target and restore data once; do not execute both paths or any active history repair.
8. Restore approved bucket settings/policies and bytes via server `.upload(originalPath,bytes,{upsert:false,...})`, reconciling original owner/media UUID references under the approved mapping; retain direct private access denial. Match per-object size/hash, counts, missing/orphan references and Storage start/end cut. Do not overwrite an existing bucket's genuine objects.
9. Run the verification checklist below, record elapsed times and achieved recoverable cut. Only the lead may accept a real drill. If a step fails, quarantine that backup/target as failed, retain sanitized diagnostics and last good copy; live project remains untouched. Rollback consists of stopping only task-owned isolated services and retiring only explicitly approved isolated artifacts under approved retention. No cleanup command targets the shared project.

### Recovery acceptance checklist

| Area | Required evidence from the isolated target |
|---|---|
|Schema|Compare named tables/views/indexes/sequences/functions/triggers/policies/constraints; validate FKs/checks and sequence values beyond restored IDs; source estimates are insufficient |
|Migrations|Exact original hosted83history entries and reviewed local mapping/checksums; no fake repair entry; deferred indexes preserved |
|Data|Exact per-table count comparison to consistent backup-cut manifest, foreign-key/orphan scans and source snapshot totals |
|Identity/ownership|Immutable AuthUUID→app_user→profile/store/organization/record links, approved normal login on isolated target, anonymous/foreign-owner denial; no forced8-to7count equality |
|Money|Order-item totals, quantities, payment/attempt/event references/idempotency, contribution/sponsorship/allocation/handover sums/states match backup cut. No new transactions, payments, refunds or settlement |
|Storage|All approved objects/counts/path mappings/byte hashes, private-bucket denial, owner-authorized media and no signed-URL logging |
|Analytics|Same source cohort/window/parameters and denominator; compare Python descriptive outputs with documented numeric tolerance; fresh cache, genuine zero/error/insufficient-data distinctions |
|Application|Isolated web/API/database/analytics health, representative approved read-only four-mode flows, auth callback/issuer/CORS targets isolated; background egress blocked |
|Performance/recovery|Record backup age, bytes, download/decrypt/restore/object/config/acceptance durations and key availability; publish measured RPO/RTO only after all required components pass |

Cross-machine credential re-entry, using the **existing** masked procedure after source/configuration restoration and independent password retrieval:

```powershell
& .\scripts\Set-ConflumixDemoCredential.ps1 -Role community
& .\scripts\Set-ConflumixDemoCredential.ps1 -Role professional
& .\scripts\Set-ConflumixDemoCredential.ps1 -Role haven
```

This does not reset hosted passwords. Recreate local CurrentUserDPAPI/ownerACLs and verify identity/organization ownership through normal Supabase authentication; do not extract browser sessions. Independent provider dashboard/OAuth/SMTP/Safepay credentials are not recovered by these three account commands.

## G. Executed isolated verification

`python tests/backend/backup_recovery_synthetic.py`: **11/11 PASS**, standard-library SQLite in temporary directories/in-memory databases; no network or genuine data. Covers schema/count restoration, FKs and invalid-reference rejection, four-mode synthetic ownership, migration identity, financial totals/unique references, descriptive aggregation reproducibility, sequence continuity, archive/object SHA256, changed archive rejection, missing bytes and unsafe-path rejection. Temporary fixture files removed by TemporaryDirectory cleanup. This does **not** test native pg_dump/pg_restore, managed Auth, PostgreSQL RLS/roles, actual business formulas, encryption/decryption, off-machine custody or a full recovery drill.

Live checks are metadata/aggregates and health only. [Service evidence](evidence/CONFIGURATION_06_SERVICE_HEALTH.json),15:55:22UTC: web200/3061ms, APIhealth200/64ms, DBhealth200/231ms, analytics200/2260ms. Existing PIDs13396/6844/21024and ports3000/5000/8000preserved; no restart/new service. No broad marketplace testing repeated.

## Operational scenarios and current support

| Scenario | Status / procedure |
|---|---|
|Accidental record deletion|Blocked for proven recovery: preserve incident evidence, obtain verified pre-incident backup, restore isolated, reconcile references/financial effects, separately approve selective recovery; no direct production INSERT here |
|Failed migration|Partial readiness: preserve exact migration/source snapshot and failure boundary, inspect transactional outcome, rehearse prior schema/data in isolation; forward fix/rollback needs separate approval. Never remove history to hide failure |
|DB connectivity interruption|Partial: preserve VerifyFull/CA/pool4/session5432, inspect health/DNS/TLS/pool signals and operator status; never disable validation or expand roles. A backup does not fix a network outage |
|Lost application configuration|Partial: reconstruct names/defaults from source and securely recover approved secret values/CA; current local DPAPI rollback helps only same-user machine. No complete encrypted configuration archive yet |
|Storage object loss|Blocked for proven recovery: metadata alone insufficient; restore verified bytes/metadata into isolated buckets first, reconcile references, approve any live repair separately |
|Deployment failure|Partial: lead retains/redeploys approved known-good artifact/config after isolated build/health; Git/deployment operations belong to lead. Preserve source working-tree snapshot independently |
|Credential loss|Partial: same-user DPAPI reads work; new-user/machine uses independently recovered existing password + masked setup; provider/role-secret loss requires approved recovery, not automatic resets |
|Complete machine failure|Blocked for proven full recovery: independent encrypted off-machine source/config/DB/object copies, keys/password custody, tooling and measured drill are not yet established |

## I/J/K. Changes, compliance and remaining limitations

Changed files: this report, two sanitized catalogue/dependency JSON inventories, service-health JSON, synthetic test, `.gitignore` backup exclusion patterns, both compliance ledgers (evidence/limitations only), security tracker, pending approvals, lead-action guide section8, monitoring/recovery document, database migration plan, structure/frontend/backend flows, Data Science checklist, AGENTS and workflow. No production source/configuration changed.

Whole-point/control classifications remain unchanged: LedgerA **23complete /71partial /2blocked**; LedgerB **5verified /2unverified /174partial /35blocked /31N/A**. Point76 remains blocked pending entitlement/approved exports/isolated recovery evidence. Original96requirement bodies and247Word control bodies are preserved. Preparation/synthetic success is not operational recovery acceptance.

Remaining lead decisions are consolidated above: actual entitlement evidence; exact destination/encryption/key/export scope; maintenance client/identity and compatible isolated target; reviewed Storage copier and managed-schema TOC/security scripts; five migration mapping content checks; off-machine custody/retention and genuine end-to-end drill. No genuine backup exists as a result of this task. Existing restore points/backups are unknown, not claimed absent. No paid activation, genuine export or hosted changes were attempted.
