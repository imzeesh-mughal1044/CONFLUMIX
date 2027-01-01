# Monitoring, recovery and retention — 29 December 2026

## Continuation evidence

The API now emits UTC JSON console records, safe route-template request/status/duration events, dependency failures and BCL request/security/active/duration/resource metrics. Global exception and OAuth callback logs exclude raw exception/provider text and concrete object paths. `DatabasePoolTelemetry` observes installed Npgsql10 gauges for the explicitly named `conflumix-api` pool without SQL or new connections, logging used/idle/max and process working-set/cumulative CPU every60s. Unobserved values stay null. [Installed metric conventions](https://www.npgsql.org/doc/diagnostics/metrics.html) and the pinned10.0.0 reporter source were checked; actual installed-metric fixtures verify tag compatibility. No public metrics endpoint was added.

Python logs UTC route-template/status/elapsed/process-CPU delta/error-category records and returns Server-Timing without payloads or headers. The CPU delta is process-wide, not isolated per-request attribution under concurrency. Seven telemetry fixtures verify privacy/error/status behavior. `scripts/Review-OperationalSignals.py` aggregates a bounded16MiB/10,000-record window and distinguishes missing activity, observed errors, latency and recovery; ten fixture assertions pass. It sends no notification. Central alert receipt remains unverified.

### Retention design and isolated implementation

Blueprint controls6.14,6.15 and17.7 are distinct from original assignment point77: a documented/tested planner does not establish operational deletion compliance. The pure `retention_review` function has no SQL/filesystem delete executor or scheduler. Fifteen fixture tests cover all proposed windows, references, holds, protected histories, invalid/future times and row bounds.

| Category | Location, owner and actual retention | Proposed review / cleanup dependencies (not activated) |
|---|---|---|
| Application logs | API/Python console and Next/hosting logs; operator-owned. Local manual captures have no application rotation; provider retention is unverified. | 7-day review proposal; approved capture/access/rotation and incident holds required. No file cleanup activated. |
| Security events | Sanitized application console plus provider Auth logs; platform/provider owner. Not a new persistent security-event store. | 30-day operational-log review proposal; persistent audit evidence is a different category and is not covered by this window. |
| Operational metrics and local alert history | BCL/process memory and Python observations; service/operator owner. Counters reset on restart; local alert history caps at 64 entries. | Process lifetime is current behavior; any persisted 7-day aggregate window needs an approved destination. No exporter/poller added. |
| Authentication/session metadata | Supabase Auth identities, factors and session/refresh metadata; provider/platform owner. Provider retention not verified. | Lead/provider policy required; no automatic account/session/factor deletion. |
| Persistent audit records | Private app event/status-history tables; platform/business owner. Retained, no cleanup job. Effective edit/delete permissions vary. | Separate integrity/incident/business policy required. Do not apply the operational security-log window or claim immutability. |
| Engagement events | app marketplace/reuse engagement tables; platform/Data Science owner. Persisted without a retention job. | 90-day review proposal; preserve academic periods, coverage denominators, references and protected source evidence. |
| Financial/payment/reconciliation records | Private payments, attempts and provider-event payloads; business/platform owner. Retained, no cleanup job. | No arbitrary deletion period. Lead must establish business/legal requirements and recovery before any proposal. |
| Temporary upload buffers | Request memory and ASP.NET request-owned temporary files; uploader/platform owner. Request disposal removes owned temporary streams; memory is released, not certified securely erased. | 1-day orphan review proposal only; confirm inactive/unreferenced status and holds. No genuine folder cleanup scheduled. |
| Quarantine-related records | Durable quarantine/real engine acceptance remains unimplemented; scanner default off. Private upload owner/platform would own future evidence. | No assumed retention or deletion permission; design and approval required before activation. |
| Storage objects and identity documents | Supabase buckets plus app uploaded_asset references; account/platform owner. Existing lifecycle controls remain, no retention cleanup job. | Necessity/reference/hold policy required. Removed listings do not authorize object deletion; inspect every reference and private-document purpose. |
| Backup artifacts | Protected external recovery preparation/metadata; lead owner. Configuration06 operational export/restore remains deferred. | Retention depends on an approved genuine backup/recovery strategy; no creation, movement or deletion authorized here. |
| Accounts and marketplace histories | Private domain tables and related files; account/business/platform owner. Retained, including removed-record history. | Separate necessity, relationships and hold policy; preserve transactions, contributions, ownership and lifecycle evidence. |
| Derived analytics/cache | Python process cache, capped at 32 entries/4MiB with 30-second TTL; service owner. Persistent matching/decision records remain domain data. | Proposed 7-day review applies only to demonstrably recomputable future snapshots with retained sources, not matching decisions or current database tables. |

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


## Configuration10 — 31 December 2026

The API's single SafeOperationalConsoleFormatter applies to application, framework and HttpClient output. It emits UTC/severity/service/component/event metadata, bounded approved scalar fields and exception type only; it never invokes the raw message/exception formatter. Unknown state, URLs, bodies, credentials and stack traces are withheld. Code-owned HAVEN cycle JSON (maximum 1MiB/4096 commands) and lease-source JSON (16KiB) retain their existing contracts. Safe constant Message markers preserve the existing Configuration08B log-reader contract; reviewed OperationalEvent codes identify selected startup and payment warnings without rendering arbitrary messages. Raw exceptions were removed from matching, reservation and Safepay catches. Invalid webhook signatures have a fixed event code; no signature/body is logged. This is not proof of every hosting platform's independent capture behavior.

API request references are bounded trace IDs or generated values, returned in X-Conflumix-Request-Id and explicitly forwarded to analytics after removing caller-supplied scope/reference headers. Python validates the 32-character hexadecimal reference or generates one, returns/logs it, and records service/component/severity with status, duration, cache observation/failure and process CPU delta. Dependency/Uvicorn/root handlers and captured library warnings use SafeLibraryFormatter: metadata and exception type only, without formatting messages, args or tracebacks. Startup failures before application import remain outside that boundary. Next development request URLs, Server Function arguments and browser-to-terminal forwarding are disabled using installed Next configuration; production platform logs still require owner review. Existing web authentication-callback and account-security logs now use UTC JSON service/component/severity metadata and bounded classifications/statuses. No browser telemetry exporter or public operational endpoint was added.

Existing API counters cover request/status/duration/security rejection and process resources; Npgsql observations cover pool and acquisition/client-command activity without extra monitoring queries. Neither command time nor process-wide CPU delta is database execution time or per-request CPU attribution. HAVEN reports preserve source, lock outcome, acquisition, transaction/command timings and snapshot age. Cancelled and failed cycles now have distinct observational outcomes; neither proves rollback or authorizes retry. A previously confirmed committed outcome is not overwritten by a later diagnostic failure. No score, SQL, eligibility, scheduler interval or 120-second contract changed.

### Local alert evaluation

Review-OperationalSignals.py remains the one bounded local reviewer: input at most16MiB/10000 records; fixed output dimensions and per-service request counts. Counts are service observations, not unique user actions. It recognizes 5xx/latency, auth/authorization/rate rejection patterns, upload/scanner failures, invalid webhook signatures, worker/payment failures, memory pressure and last-observed matching snapshot age. An event is an observed condition for review, not a confirmed attack. The latest observed committed timestamp determines age; this is not a new authoritative database read. Cancellations, failures and lock conflicts remain distinct.

Provisional defaults (not production SLOs): minimum_requests=20; error_rate=0.05; p95_ms=2000; security_rejections=5; upload_failures=3; scanner_failures=3; worker_failures=3; memory_bytes=536870912; cooldown_seconds=300. Matching staleness remains age>=120seconds (matching the existing strict SQL > comparison) and is not configurable here. Count thresholds are integral and capped at10000; cooldown is capped at86400seconds. Supply documented overrides with --thresholds <JSON-file> (maximum16KiB), or pass them to summarize/LocalAlertEvaluator. There are no destinations/secrets in that configuration.

LocalAlertEvaluator uses a lock, fixed condition keys, 64-event deque, severity, duplicate suppression, cooldown (including flapping reopenings), one recovery transition and guarded local sink failure classification. Empty/missing evidence cannot cause recovery. Sink exception text is withheld and failure does not trigger a retry storm. State is process-local: a one-shot CLI invocation is not unattended alerting, cross-restart deduplication or external delivery. The CLI sends nothing; a new process starts a new evaluation. No monitoring background service, extra port, external network sender or automated response was activated. Hosting sleep/maintenance must be interpreted by the operator. External destinations, durable central logging and delivery/receipt testing require separate lead approval.

### Read-only audit and retention inspection

One restricted session5432 diagnostic connection used VerifyFull, a repeatable-read READ ONLY transaction, 2.5-second statement/0.5-second lock limits and rollback. The established runtime launcher still caps the API pool at4. The final catalog/aggregate preview acquired in1621.66ms and completed in4318.43ms: these are client wall measurements, not server CPU or monitoring overhead. Thirteen selected tables were inspected; donation_handover_event SELECT was not granted. Runtime-visible counts include marketplace engagement250 (RLS active), reuse engagement8, notifications209, payments11, attempts8, provider events0, assets207 and settings8. All accessible sampled rows were newer than90days. RLS-active HAVEN event counts are visibility-limited and cannot certify absence or complete global audit history.

Existing event schemas/writes provide actor, action/status, resource and server time for many marketplace/admin/payment operations; system/provider events may use system attribution. This is not a uniform immutable security-audit system. Restricted UPDATE/DELETE was denied on inspected claim/need/resource/engagement event tables, but user_status_history allowed both and payment_provider_event allowed UPDATE. Owners/privileged operators and application authorization remain separate concerns. No grants, policies or audit schema were changed. Auth/Storage provider logs, dashboard retention and privileged global populations were not available through this runtime inventory; the Supabase MCP connector was unavailable for management-log review.

The pure retention_preview returns grouped counts, oldest/newest UTC dates and only supplied measured sizes, never record keys. Inputs cap at10000; unclassified kinds collapse to one dimension. References/holds/protected identities, audits, payments, marketplace histories, Storage, quarantine and backups remain retained. Relation sizes in the live inventory include indexes/shared pages and are not deletable-byte estimates; reclaimable storage is unknown. Uploaded assets have11 incoming foreign keys, payments3 and attempts1, in addition to object/business references. Proposed review candidates are never cleanup authorization. No deletion, archive movement or cleanup schedule was executed; backup/recovery remains deferred.

### Acceptance scope

Maps to original96 points73/74/75/77 and controls6.9/6.14/6.15,14.1–14.7,14.9–14.12,14.14,17.7 and18.15. Requirement bodies and all classifications are preserved: implementation/fixture evidence is not provider-wide operational acceptance. External notification receipt, global audit coverage/integrity, final retention approval, operational backup, hosting log policies and sustained freshness remain incomplete. Configuration09 Pillow and theme-migration blockers remain unchanged. This task stops before Configuration11.
