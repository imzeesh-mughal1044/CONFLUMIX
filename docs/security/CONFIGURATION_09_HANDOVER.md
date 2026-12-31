# Configuration09 final handover

31 December2026. **Safe implementation and verification complete for lead review;
overall PARTIAL. Genuine application malware scanning and durable quarantine are
BLOCKED.** Configuration10 has not begun. No engine, definitions, Docker, paid
service, migration, hosted policy, payment or Git write was performed.

## Acceptance classification

| Criterion | Result | Evidence / limitation |
|---|---|---|
| Current integration state | PASS | Clean entry on feature/bff-and-haven-matching-stabilization,7b9db81;08–08B retained; no active local merge |
| Actual upload/storage audit | PASS for inspected pathways | Eight buckets,13 existing policies; route/family inventory in malware report |
| Multipart admission/size/filename/type checks | PASS scoped | Active even with scanner disabled; isolated and live negative checks |
| Structural raster and pixel bounds | PARTIAL | PNG/JPEG existing bounded parser, WebP dimension/chunk improvements; no full decoder or all-frame/codec equivalence |
| PDF/document safety | PARTIAL | Envelope validation and attachment delivery; no sanitization, embedded-object inspection or genuine engine |
| MP4 compatibility | PARTIAL | Existing community-only domain gate retained; bounded container identification, not decoding |
| CSV formula protection | PASS scoped | Leading-whitespace/LF regression fixed in TROVE export; six targeted cases; no claim covering every spreadsheet dialect |
| Browser XLSX decompression limits | PARTIAL | Existing compressed-size/row checks; inflated ZIP processing and cancellable parsing remain gaps |
| Scanner abstraction and verdict separation | PASS scoped | Existing clamd adapter reused;55 isolated checks including protocol emulator; Pending vocabulary is not persisted workflow |
| Genuine malware-engine acceptance | BLOCKED | ClamAV absent; Defender active only as host protection; no real-engine/EICAR approval/test |
| Private durable quarantine/release | BLOCKED | Requires reviewed state, Storage policy, retention and infrastructure approval |
| No silent bypass when scanning enabled | PASS scoped | Pending/failed/unavailable/not-scanned emulator results deny release; disabled uploads truthfully report not-scanned |
| Resource admission/deadlines | PASS scoped | Two multipart/two object-verification operations, zero queues; one engine operation; bounded bytes/deadlines |
| Temporary-buffer cleanup | PASS scoped | Real isolated ASP.NET success and malformed-request completion tests; crash/orphan cleanup not certified |
| Authorization/isolation | PARTIAL coverage | Live3 identities, anonymous denial, two existing FORGE-file cross-account denials; no exhaustive all-role/every-bucket test |
| Current hosting engine feasibility | BLOCKED |941MiB available; no demonstrated maintained engine within current deployment resources |
| Data/Storage preservation | PASS bounded | Bucket flags/limits,13 policies,84 migration entries and registered asset counts unchanged; no Storage mutations |
| Final services / TLS / pool | PASS | All four health checks200; VerifyFull,5432,pool4; matching worker count1/enabled |
| Requirement traceability | PASS | Original96/247 bodies and classifications preserved; no status promotions |

Snapshot comparisons do not establish byte-for-byte
integrity of every historical object; no such comprehensive claim is made.

## Existing controls and identified gaps

[Malware/file audit](CONFIGURATION_09_MALWARE_SCANNING.md) lists actual API routes,
browser direct uploads, buckets, ownership/lifecycle rules and format limits.
Existing strengths include JWT validation, record/participant authorization,
UUID storage keys, private supporting files,5MiB bucket limits, MIME allowlists,
bounded private downloads, nosniff and attachment disposition. PNG/JPEG profile
checks already included structural/pixel bounds; other paths were weaker.

The original adapter was genuinely a clamd protocol client, not an installed
engine. It remains default-off. Public shop objects can be downloaded before
API association; direct private uploads also bypass middleware. Association
scanning cannot provide complete quarantine/release. Default-off validation and
host Defender status never mean that a document was scanned clean.

## Changes and performance impact

1. Reused scanner via `IUploadMalwareScanner`; explicit Pending/Failed states,
   exact reply handling, fail-closed timeout/error behavior and empty-stream guard.
2. Bounded authenticated multipart admission, lower endpoint body limits, form
   metadata limits, filename/MIME/content checks before endpoint/DB work, default
   truthful not-scanned headers, cancellation and completion release.
3. Added shared bounded file/container checks and WebP dimension enforcement.
   Benign filenames and legitimate PNG/JPEG/WebP/PDF paths remain supported;
   animated profile restrictions stay distinct from attachments/media.
4. Direct-object verifier now reads/validates the actual complete bounded body
   even with known Content-Length. Two requests maximum, no queue,30s deadline;
   scanner work precedes database association transactions.
5. TROVE CSV export escapes whitespace-prefixed formula-like values and LF.

There is additional local validation CPU and bounded full-object network reading
where previously only a short signature was read. No genuine engine latency,
upload-throughput stress benchmark or production p95 is claimed. Validation still
uses bounded byte arrays and endpoint copies, so it is not zero-copy streaming.
The practical bounds and actual service-memory samples are in the
[capacity report](CONFIGURATION_09_RESOURCE_CAPACITY.md). No PostgreSQL connection
or transaction was introduced around scans; existing upload-write atomicity was
not casually weakened. HAVEN evaluator source, scoring and120s freshness semantics
are unchanged.08B sustained-freshness FAIL is not corrected by this task.

## Executed verification

| Check | Actual outcome |
|---|---|
| .NET API Release build | PASS,0 warnings/0 errors |
| UploadScanning.Tests |55 assertions PASS; mocked/protocol engine, fake Storage; real isolated ASP.NET buffering/cleanup |
| SharedAccount.Tests |50 assertions PASS, including existing photo/path/pool rules and six CSV cases; no database-write flags |
| Authenticated live checks |12/12 PASS; three approved DPAPI identities, anonymous401, invalid inputs400, valid synthetic PDF to nonexistent task404/not-scanned, two existing FORGE-file foreign-account404s |
| Analytics matching/cache pytest |23 PASS; unchanged analytical code |
| Frontend TypeScript | PASS, tsc --noEmit |
| Frontend lint | PASS with0 errors,5 warnings in unchanged files |
| Git diff whitespace | PASS |
| Ledger reconciliation |247 exact full bodies/status fields unchanged; original96-ledger content preserved before appended evidence |

Frontend lint warnings: account/reviews-page and donations/resource-preview ref
cleanup warnings; unused localities in product-browser/reuse-browser; unused
_state in listing-management. No frontend source/layout/CSS was edited. No visual
acceptance or frontend production build is claimed; this backend-focused task
used type/lint checks and avoided unnecessary build load on the measured host.

Commands used existing projects, local package cache and existing Python venv.
Initial isolated build failed because a new artifacts directory lacked restored
assets; restricted restore could not access the developer cache. Established
authorized developer context restored packages successfully without adding a
dependency. Fixture syntax/header/length issues were corrected before successful
final tests and runtime loading. No failed fixture result is represented as engine
acceptance. Genuine scanner timeout/EICAR efficacy and production containers are
unverified. Request success/failure temporary-buffer cleanup was tested on an
ephemeral loopback ASP.NET server; no real quarantine was claimed.

Live uploads were deliberately invalid or addressed a newly generated nonexistent
task. They could not attach to a genuine record; no valid upload targeted an
existing record. No existing media was deleted, relocated or retrospectively
quarantined. Registered assets remain200 across the inspected six used buckets;
all eight bucket definitions and13 policies remain unchanged, migration count84.
Existing HAVEN document metadata uses separate tables;200 is not a universal
count of every stored file. Auth login/profile reads can update normal account
activity; no account permissions/passwords or business records were rewritten.

## Evidence

Sanitized files under `docs/security/evidence/`:

- CONFIGURATION_09_CAPACITY.json — actual Windows/process/Defender metadata.
- CONFIGURATION_09_STORAGE_PREFLIGHT.json / STORAGE_FINAL.json — bucket/aggregate preservation.
- CONFIGURATION_09_LIVE.json — every scoped live assertion/status.
- CONFIGURATION_09_FINAL_HEALTH.json — final listeners, health, TLS metadata.
- CONFIGURATION_09_LEDGER_RECONCILIATION.json — full-body/status preservation.
- CONFIGURATION_09_VERIFICATION.json — final execution summary and limitations.
- CONFIGURATION_09_SECRET_SCAN.json — bounded added-file scan; not history certification.

Task logs, synthetic fixtures and minimal existing-file IDs stay in Git-ignored
`.tmp/config09-runtime`. No password, token, cookie, private file bytes, connection
string, credentials or signature database is committed by these edits. Runtime
logs and machine-specific certificate locations remain excluded.

## Changed files

Production: `apps/api/UploadFileRules.cs` (new), `UploadMalwareScanner.cs`,
`SellerDocumentVerifier.cs`, `ProfilePhotoRules.cs`, `Program.cs`,
`TroveTransferEndpoints.cs`.

Tests: `tests/backend/UploadScanning.Tests/Program.cs`, its `.csproj`,
`tests/backend/SharedAccount.Tests/Program.cs`.

Three requested09 documents and sanitized evidence were added. Structure,
frontend/backend flows, Data Science checklist, security tracker, file/Storage
and quarantine plans, pending/lead-action/verification notes,96 ledger and
workflow were updated. The247-control CSV has evidence/limitation updates for
2.13,7.1–7.9,11.4 only; requirement bodies and statuses are unchanged.

## Manual lead actions and cost gate

Do not install an engine on the measured low-headroom workload or enable
`MalwareScan:Enabled` merely to close a checklist. First approve suitable capacity
and an engine/deployment choice; then review the exact private-staging schema,
bucket policies, release identity, retention and immutable-object strategy.
Separately authorize genuine isolated clean/EICAR/stale/outage/deadline tests and
verify every direct-Storage and multipart pathway before mandatory activation.
Private files must not be submitted externally without explicit data-handling
approval. No paid resource has been selected or purchased.

The existing configuration names remain `MalwareScan:Enabled`, `Host`, `Port`,
`TimeoutSeconds`; defaults are disabled, loopback,3310 and10s. Raw remote clamd
TCP is not a supported secure provider. No new secrets or required env variables
were introduced. Render ephemeral storage/shared free hours and Vercel body limits
are discussed with current official sources in the capacity report. Present
Render/Vercel targets have no demonstrated zero-cost always-on scanner solution.

## Rollback and final services

Rollback is a coordinated **source-file edit** restoring the previous scanner,
Program registration/form configuration, verifier, photo dependency and CSV cell
implementation together, plus associated tests. Rebuild, then gracefully restart
only the identified API through the existing independent launcher. Do not remove
the helper while leaving source references behind. No database/bucket/data rollback
is required or authorized. Preserve default-off scanning, VerifyFull/pool4,
scheduled matching and all stored files. No Git operation was used for rollback.

Final06:36:46Z: web3000 PID23688, API5000 PID23468, analytics8000 PID19720;
web root, API health, DB health and analytics health all200. API logs one worker
with scheduled matching enabled. Only identified API consoles were restarted;
web and analytics retained their identities. The controller emitted its known
detached-console formatting error after graceful cancellation; listener release,
owned PID replacement and healthy independent siblings verified actual outcomes.

Original classifications remain **96:23 complete/71 partial/2 blocked**;
**247:5 verified/2 implemented-unverified/174 partial/35 blocked/31N/A**.
No full malware, quarantine, global BFF/RLS/revocation, backup or freshness
acceptance is fabricated. Configuration09 stops at this documented gate.
