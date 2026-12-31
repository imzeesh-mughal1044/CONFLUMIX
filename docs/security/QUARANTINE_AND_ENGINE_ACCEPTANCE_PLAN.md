# Scanner environment and quarantine release design

30 December 2026. Installation, signature downloads, real EICAR acceptance and upload enforcement remain **not authorized / not performed**. Existing assets stay in their current buckets and retain their references. The current clamd adapter's17 protocol-emulator assertions are not malware-detection evidence.

Read-only inspection found Windows11 Pro10.0.26300, i5-8265U (4 cores /8 logical CPUs), about7.88GiB physical RAM. During a production build only264MiB was free. Free disk was approximately23.2GiB on C: and178.1GiB on F:. No `clamd`, `clamscan`, `freshclam` command or Windows ClamAV service was found. Ubuntu WSL2 exists (kernel6.18.58.1); none of those three commands was installed there either. Its virtual memory limit was3,857MiB with3,279MiB available at inspection, not additional physical host RAM. This does not establish safe capacity for an engine alongside the current services.

[ClamAV's resource guidance](https://docs.clamav.net/manual/Installing/Docker.html) specifies3GiB minimum /4GiB preferred and explains definition-reload memory peaks. The current concurrent workload lacks that physical headroom. Installation must wait for separately approved capacity/workload planning. A small512MiB hosting instance cannot be claimed suitable. No purchase or plan upgrade is proposed.

The existing adapter uses loopback INSTREAM, maximum5MiB, one scan at once,2–30s request timeout and24-hour maximum definition age. It never accepts unknown, stale, failed or unavailable as clean. The existing upload-family table in [FILE_AND_STORAGE_SECURITY.md](FILE_AND_STORAGE_SECURITY.md) remains authoritative: shared/FORGE photos, seller verification, TROVE/RELAY media, shop assets, FORGE support/deliverables, HAVEN organization/need documents and resource images, plus browser-parsed imports. Multipart interception and direct-to-Storage association are different paths. In particular, a public shop upload is already public before association; an association-only scanner cannot close that gap.

## Proposed new-upload boundary, no active schema/policy change

1. Authenticate and validate intended owner, record, operation, filename/type/signature/size/count before expensive work. Allocate a new opaque upload identity; never reuse an existing showcase path. New scan-required bytes enter a **private** quarantine bucket, not the public shop bucket. Direct upload RLS admits INSERT only to the verified uploader's immutable UUID prefix; no overwrite, listing or public read. Business association is absent while pending.
2. A private server worker claims the pending identity using a short compare-and-set lease. Release the DB transaction before Storage download or clamd. Bound bytes, declared/observed type, signature, content digest and object version. The normal verified owner or existing server-only Storage boundary supplies bytes; no key enters the browser or scan socket. Local clamd TCP has no authentication, so bind only127.0.0.1 and never create an inbound public firewall rule. Remote scanning needs a separately reviewed authenticated private transport.
3. Bind the result to exact content digest/version, engine version, definition version/time and scan time. `clean` is only an engine result, not legal verification or safe document rendering. Any object replacement, stale definition, interrupted scan or mismatched version invalidates release eligibility. Admission is one scan/process; multiple replicas require an explicit combined worker budget.
4. In a short transaction, compare the lease, content identity and intended business-record version. Release only a clean, unchanged object through the existing ownership and lifecycle rules. Public shop bytes may be copied to their intended public path **after** successful scanning, then associated idempotently. Storage copy and SQL commit are not atomic: record `releasing`, reconcile a clean orphan on retry, and never treat a missing association as permission to delete an existing asset. Private documents remain private after release.
5. States are `pending → scanning → clean → releasing → released`, `scanning → rejected`, and `scanning → unavailable`. Only expired leases may return to pending; timeout/outage cannot advance to clean. A released object cannot be overwritten or relabelled by a later task. The release idempotency key includes upload identity + digest + destination owner/record; state changes use expected version/lease predicates.
6. Rejected/unavailable files remain private and unassociated. Logs contain fixed operation/verdict/category/correlation fields only. No raw filename, content, document URL, token or detection sample is sent externally. Retention is a separate approved review; no automatic quarantine deletion or historical rescan/reclassification is enabled.

Persisted quarantine/release metadata and private bucket/RLS changes require a separately reviewed migration. Define owner IDs, intended-record references, immutable object version/digest, observed bytes/MIME, lease expiry, scan/definition metadata, state/version and release destination. Browser roles must not gain access to private business tables. Do not activate the public-shop adapter or general enforcement until every upload family has passed acceptance through this boundary.

## Real-engine acceptance after separate installation approval

Use only an isolated, lead-approved temporary folder and the vendor's harmless EICAR test artifact. Do not submit genuine identity documents or private files to a public scanning service. Verify actual `clamd VERSION`, maintained engine/version, definitions newer than24h, a clean file, EICAR rejection, scanner outage, stale definitions, oversize/empty/truncated input, deadline, cancellation and restart. Confirm loopback-only listening and no public access. Record verdict/status/byte count only, not file contents.

Then exercise each upload-family fixture: anonymous/foreign owner denied, allowed bytes accepted, MIME/extension/signature mismatch rejected, count/dimension bounds, pending bytes not publicly accessible, clean release, infected/unavailable never associated, retry/replay/changed-version protection and private download authorization. Use isolated records/objects only after their creation/cleanup is separately authorized. Preserve all existing assets. Compare multipart and direct Storage paths; imported CSV/JSON domain validation is not an antivirus scan of a persisted file.

Exact WSL installation and loopback configuration commands are consolidated in [NON_FUNCTIONAL_LEAD_ACTIONS.md](../testing/NON_FUNCTIONAL_LEAD_ACTIONS.md). They are instructions only; no package was installed and `MalwareScan:Enabled` remains false.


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
