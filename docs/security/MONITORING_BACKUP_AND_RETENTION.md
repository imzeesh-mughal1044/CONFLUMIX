# Monitoring, recovery and retention — 29 December 2026

## Continuation evidence

The API now emits UTC JSON console records, safe route-template request/status/duration events, dependency failures and BCL request/security/active/duration/resource metrics. Global exception and OAuth callback logs exclude raw exception/provider text and concrete object paths. `DatabasePoolTelemetry` observes installed Npgsql10 gauges for the explicitly named `conflumix-api` pool without SQL or new connections, logging used/idle/max and process working-set/cumulative CPU every60s. Unobserved values stay null. [Installed metric conventions](https://www.npgsql.org/doc/diagnostics/metrics.html) and the pinned10.0.0 reporter source were checked; actual installed-metric fixtures verify tag compatibility. No public metrics endpoint was added.

Python logs UTC route-template/status/elapsed/process-CPU delta/error-category records and returns Server-Timing without payloads or headers. The CPU delta is process-wide, not isolated per-request attribution under concurrency. Seven telemetry fixtures verify privacy/error/status behavior. `scripts/Review-OperationalSignals.py` aggregates a bounded16MiB/10,000-record window and distinguishes missing activity, observed errors, latency and recovery; ten fixture assertions pass. It sends no notification. Central alert receipt remains unverified.

### Retention design and isolated implementation

Blueprint controls6.14,6.15 and17.7 are distinct from original assignment point77: a documented/tested planner does not establish operational deletion compliance. The pure `retention_review` function has no SQL/filesystem delete executor or scheduler. Fifteen fixture tests cover all proposed windows, references, holds, protected histories, invalid/future times and row bounds.

| Data | Proposed review point | Rule / activation status |
|---|---|---|
| Auth identities, hashes, factors and refresh-session records | Provider/lead policy required | Provider-owned; no custom password store or automatic session/account deletion |
| Application logs |7days | Review only; approved destination/rotation/incident holds required |
| Security audit logs |30days | Review only; preserve incident/legal/business evidence and access restrictions |
| Engagement events |90days | Review only; never rewrite authoritative orders/contributions; update observed-coverage denominators after any approved retention |
| Derived analytical snapshots |7days | Recomputable only where source history remains; current process computation cache separately expires30s |
| Temporary files |1day | Review only; referenced/active files and holds retained; no genuine folder cleanup scheduled |
| Uploaded assets and identity documents | Separate necessity/reference/hold policy | Never delete an object merely because a listing was removed; check every reference and protected document purpose |
| Removed listings / tasks / needs / resources | Separate domain history policy | Preserve ownership, relationships, lifecycle and legal/business holds |
| Transaction, financial, payment, contribution and donation history | Separate approved business/legal policy | Always retained by this fixture planner, regardless of age |

Unknown types are retained; naive/future timestamps cannot trigger deletion. Even `approved=True` returns only `eligible_for_review`, never a delete command. Activation needs one reviewed proposal covering exact table/object predicates, references, audit history, backups, scheduler limits, rollback and any schema changes. No genuine record was deleted.

### Backup evidence and isolated exercise

The [current Supabase backup documentation](https://supabase.com/docs/guides/platform/backups) distinguishes paid daily-backup retention from the recommendation that Free projects maintain off-site exports; database backups exclude Storage object bytes. These platform facts do not establish this project's subscription or available restore points. An authorized dashboard owner must inspect Database → Backups and Billing/Subscription and record actual schedule, retention, latest recoverable timestamp, access/encryption and export mechanism. RPO and RTO remain unmeasured.

The proposed isolated exercise is specified in [pending approvals](../testing/NON_FUNCTIONAL_PENDING_APPROVALS.md): verify a different target identity, block workers/mail/payment egress, restore only an approved encrypted export and private object copies, reconcile ownership/reference/financial totals and object hashes, time restoration and clean up only that authorized target. No active-project restore, account reset, plan purchase or restore success is claimed.

The earlier proposal below remains historical context; this continuation supersedes its missing local-planner/telemetry status.

API structured request telemetry now records route template, method, status, duration and reference without request bodies, query strings, credentials or concrete object identifiers. Existing business/exception logs remain separate. `scripts/Test-ConflumixServiceHealth.ps1` provides an on-demand status/latency/listener report for web, API liveness, database readiness and Python. It starts no poller and sends no external messages.

No centralized security monitoring or alert destination has been configured or delivery-tested. A successful health check is not uptime, capacity, anomaly detection or an incident-response drill.

## Alert proposal

Lead selects existing hosting alert facilities and an approved destination. Monitor process availability, sustained 5xx/latency, database open/capacity failures, Python 503/413 rates, invalid signatures/uploads and rate rejections. Use bounded aggregation and no sensitive payloads. Test one controlled service-failure alert and recovery in isolation before claiming alerts operational. Do not add a paid service or send messages without authorization.

## Backup / restore proposal

Actual Supabase plan entitlements, backup schedule, encryption/access, retention and recoverable point have not been confirmed. Do not assume automated free-tier backups. Lead verifies dashboard capabilities and any existing protected export procedure. Database backup is separate from Storage object recovery and service configuration.

Prepare an encrypted, access-restricted database export plus private object manifest/object copies where authorized. Restore only to a separately approved isolated database and storage destination. Reconcile representative accounts, ownership, references, payments, contributions and objects without initiating external payments or messages. Measure actual RPO/RTO from the exercise; neither is currently verified. Never restore over the shared project. Costs, a new environment and restoration require separate approval.

## Retention proposal

Classify credentials/refresh sessions (provider-owned), personal profiles and identity documents, operational/security logs, engagement observations, analytical aggregates, temporary artifacts and transactional histories separately. The lead must approve exact retention periods and business/legal holds. Retain genuine payment, order, contribution and handover history; do not infer deletion permission from a removed listing.

Start with a read-only dry-run inventory of eligible records/object references and report counts without contents. Define cascade/reference behavior, audit evidence, backup implications and recovery before any scheduled deletion. No destructive retention job or migration was activated; no genuine records were deleted. Existing engagement coverage must be updated if retention is later introduced, rather than presenting deleted history as zero activity.

## Incident procedure for lead review

Record time, affected components and a sanitized reference; preserve relevant restricted evidence. Identify scope before changing credentials or accounts. Contain only the affected service/account with lead authorization, coordinate any rotation and dependent configuration, restore a verified safe version, and check access/data integrity. Document cause and corrective action. No incident drill or global account/session action was performed here.

## Continuation evidence - 30 December 2026

The local API now measures actual Npgsql10 operation duration, failed commands, connection acquisition, active lease source/duration, pool used/idle/pending/max/timeouts and process resources.340 current rental call sites across82 API files use OpenObservedConnectionAsync; tags contain fixed code identifiers only. Auth logging uses categories/SQLState, not raw exceptions. Python computation cache hit/miss/coalescing is visible; a cache-hit bypass can retain unmatched route classification. Local reviewer18 tests pass for cumulative timeout deltas, thresholds, recovery and redaction; no external delivery. Ten same-connection SELECT1 reads establish median115.95ms/p95122.62ms WAN floor.

Retention dry-run counts: engagement250, reuse engagement8, notification209, uploaded assets207; zero older than90days, all in the current December reporting month. Preserve Data Science periods and academic evidence. No deletion scheduler/export/restore was executed. Lead guide gives backup entitlement inspection, VerifyFull-first encrypted native DB export, separate Storage bytes and isolated restoration, requiring an approved destination before any export.


## Configuration06 backup/recovery preparation - 30 December 2026

Configuration06 now provides the authoritative seven-part recovery architecture, sanitized inventory, proposed RPO/RTO, operational scenarios and one consolidated operator procedure. Eight buckets/203metadata objects require separate22,339,800declared bytes; no byte download. Actual entitlement unknown,11synthetic tests pass, no native/full restore or encryption/off-machine drill. Earlier proposals are superseded within this scope.

See [Configuration06](CONFIGURATION_06_BACKUP_AND_RECOVERY.md).
