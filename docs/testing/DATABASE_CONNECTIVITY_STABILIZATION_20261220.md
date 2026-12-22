# Database connectivity stabilization — 20 December 2026

## Result

The confirmed session-pool exhaustion and defective development launcher are corrected locally. The approved **Supavisor session endpoint on port 5432** remains in use, with one bounded Npgsql data source and the same restricted runtime login. No permanent endpoint, stored connection string, hosted pool setting, database role or permission changed.

Final observation: **46/46 successful requests over 364.39 seconds**, including 26 database-health reads and 20 authenticated marketplace/profile/analytical reads. A separate six-thread simultaneous database-health test also passed 6/6; all final web/API/database/Python checks returned HTTP 200. The earlier initialization reset is retained below rather than hidden by retries.

## Confirmed root cause

1. **The supposed temporary override was never applied.** `DbConnectionStringBuilder` implements IDictionary. PowerShell property assignment `$builder.ConnectionString = ...` created a dictionary entry named `ConnectionString`; subsequently reading `.ConnectionString` returned the original string. Setting dictionary entries for port6543 and Pooling=false therefore did not change the string supplied to ASP.NET. A dummy-string regression reproduces this exactly.
2. **The effective original configuration used session5432 with Npgsql's default Maximum Pool Size=100.** Original non-secret settings were port5432, TLS Require, Pooling=true, Minimum Pool Size=0, idle lifetime300, connect timeout15, command timeout30, automatic preparation0 and connection reset enabled. The earlier manifest claiming6543/unpooled was inaccurate.
3. **Provider logs confirm session-budget exhaustion.** Supabase Supavisor recorded **337** error events containing `max clients reached in session mode - max clients are limited to pool_size: 15` between12:00 and13:50 UTC. These include client-handler and proxy DB-handler errors; a proxy “Auth error” prefix was not evidence of a bad application password. Errors extend through13:33 UTC in the retained timeline. This confirms connection rejection at the session pool, not missing tables, broken organization scoping or a Python database pool.
4. The API then surfaced real Npgsql read/socket failures (including Windows10054) as database-health503. The ineffective helper explains why repeatedly invoking the old “6543” recovery did not resolve the original configuration problem.

Evidence: [provider reason](evidence/database-connectivity-20261220/provider-limit-reason.json), [provider timeline](evidence/database-connectivity-20261220/provider-limit-timeline.json), [configured settings and endpoint comparison](evidence/database-connectivity-20261220/connection-probe.json).

An isolated startup-period read/reset503 was also observed after starting the corrected launcher, before the formal observation. It is not erased from the diagnostic history or claimed to be conclusively explained by pool exhaustion alone. Eight paced checks then passed, followed by the uninterrupted formal observation and final burst. Subsequent provider logs show **zero Supavisor error events and zero session-limit rejections** for13:40–13:53:30 UTC. This is bounded stabilization evidence, not a guarantee against future network/provider failure.

## Smallest correction and shared-owner coordination

Faria owns shared API infrastructure. The exact correction scope was recorded in this repository handover before editing: fix the local startup serialization, bound the client pool, preserve the original session topology and security, then wire the existing root developer command to that same launcher. The lead's requested targeted correction authorizes this work; no external message was sent and no shared-owner approval is invented. Changes remain for Faria/lead review before manual Git integration. No permanent architecture switch or deployment is applied.

| File | Change |
| --- | --- |
| `scripts/Conflumix.Database.psm1` | Use explicit `set_ConnectionString` / `get_ConnectionString` methods; preserve endpoint, TLS and credentials; construct bounded process settings and a sanitized manifest. |
| `scripts/Start-ConflumixApi.ps1` | Read existing application User Secrets, refuse an occupied API port, start only the API, restore inherited environment afterwards. Foreground mode preserves concurrently's lifetime handling; background mode hides its window. Diagnostic6543 requires explicit opt-in. |
| `package.json` | Only the API part of `npm run dev` now uses the corrected foreground launcher. Web/analytics commands and dependencies unchanged. |
| `tests/backend/DatabaseStartupChecks.ps1` | 13 deterministic assertions for the original bug, effective overrides, quoted passwords, retained TLS/role, reset and sanitized manifest; no network or credentials required. |

The ignored historical `.tmp/haven-autonomous/start-api-transaction-pool.ps1` now forwards to the canonical corrected **session** launcher. Its original content was retained in the diagnostic folder. Its historical filename is not proof of current transaction-mode use.

No ASP.NET domain endpoint, ProfileStore, authentication/authorization predicate, Python analytical implementation, frontend, payment logic, migration, dependency version or hosted setting changed. Relevant handovers and previous configuration claims were corrected.

## Effective settings and compatibility

Names only identify existing configuration; credentials are never printed or saved in evidence:

- Stored setting: `ConnectionStrings:Conflumix`, from the project's existing User Secrets. **Unmodified.**
- Child-process override: `ConnectionStrings__Conflumix`; `ASPNETCORE_ENVIRONMENT=Development`. Parent process environment is restored on launcher exit.
- Retained endpoint: configured session5432. `Pooling=true`, `Maximum Pool Size=4`, `Minimum Pool Size=0`, `Connection Idle Lifetime=30`, `Connection Pruning Interval=5`, `Max Auto Prepare=0`, `No Reset On Close=false`; application tag `CONFLUMIX.Api.Local`.
- TLS Require, original username/password, connect timeout15 and command timeout30 remain unchanged. The serialized effective string is never written to the manifest.

The API constructs exactly one singleton NpgsqlDataSource in Program.cs; ProfileStore and the marketplace endpoints reuse it. Source inspection found no parallel per-endpoint connection pools. Runtime socket checks confirmed connections on5432, never6543, with observed2–3 database sockets. Four is a **per-process** cap, including existing background workers.

The application uses explicit transactions and transaction-local `set_config(...,true)` actor/public flags, plus transaction-scoped advisory locks. No explicit `.Prepare()`/PrepareAsync use was found; automatic preparation remains0. Session mode preserves existing semantics. Reset-on-close remains enabled, protecting cross-request context; no security reset was disabled to gain performance.

**Python:** pinned requirements and source contain no psycopg/asyncpg/SQLAlchemy database client or database connection setup. ASP.NET reads authorized PostgreSQL rows and posts them to FastAPI. Python has no database pool to close or resize. Its existing service and numerical calculations remain unchanged.

**Disposal:** connections/readers/transactions use asynchronous disposal. Three read-only cancellation tests exercised the same cancelled-token rollback pattern seen in ProfileStore, then confirmed successful pooled reuse and cleared transaction-local context. Temporary older transactions in restricted-role observations cleared naturally; no persistent blocker was found, no session was killed and no shared ProfileStore rewrite was necessary. “Idle” backend counts alone are not a leak: Supavisor may retain pooled server connections independently of application sockets.

## Targeted verification

| Check | Result |
| --- | --- |
| Startup regression | PASS13 assertions; also verified the root command retains web/analytics commands and uses foreground bounded API startup. |
| Original session endpoint with a bounded diagnostic pool | PASS3/3 read-only transactions, restricted-role/non-superuser/non-bypass-RLS checks. |
| 6543 comparative probe | Bounded transaction pooling:2/3, one read failure. Unpooled transaction diagnostic:3/3. **Not adopted**; changing permanent topology is unnecessary and would require separate approval. |
| Session reuse / GSS comparison | PASS16/16 read-only operations. No production GSS setting was changed; the comparison did not justify one. |
| Cancelled transaction cleanup | PASS3/3: cancellation exercised, disposal recovered, context cleared and next checkout usable. |
| Initial paced database health | PASS8/8 after the recorded initialization503. |
| Formal observation | PASS46/46 over364.39seconds:26health +20authenticated reads; no hidden retries or service restart during observation. |
| Actual analytics | TROVE dashboard, professional RELAY listing analytics, FORGE task analytics, HAVEN claim insights and HAVEN impact each returned200 twice through the real API→Python pipeline. HAVEN genuinely empty states remain empty. |
| Concurrent pressure | Separate six-thread simultaneous health test PASS6/6; latency0.175–1.201seconds demonstrates successful queuing beyond the four-connection cap. |
| Final services | Web3000 PID17812, API5000 PID12096, analytics8000 PID8488; all listening. Web, API, DB health and analytics HTTP200. |
| Provider follow-up | Zero Supavisor errors/session-limit rejections in13:40–13:53:30 UTC. |

Authenticated reads used the two existing approved contributor accounts, without exposing credentials or retaining tokens. Endpoints covered TROVE owned products, professional RELAY listings, community RELAY personal listings, FORGE owned tasks, shared profile and the five Python-backed analytical endpoints. Existing access checks remain active. No checkout/payment/refund/provider verification endpoint, contribution submission, allocation, receipt creation or marketplace record mutation was requested. Normal authenticated profile synchronization remains the existing API behavior.

Formal health median0.121s, maximum2.076s. The slowest authenticated listing read was17.227s, so listing/query performance still deserves separate load review; this task does not claim to have optimized business queries. No comprehensive HAVEN acceptance suite, frontend build or full Python test suite was repeated because their source did not change.

Evidence: [formal requests](evidence/database-connectivity-20261220/targeted-observation.json), [concurrent/final health](evidence/database-connectivity-20261220/final-health.json), [startup assertions](evidence/database-connectivity-20261220/startup-checks.log), [cancellation](evidence/database-connectivity-20261220/cleanup-probe.log), [restricted-role observations](evidence/database-connectivity-20261220/db-observation.log), [provider follow-up](evidence/database-connectivity-20261220/provider-after.json).

## Local and deployment recommendation

For an ordinary future local start, use `npm run dev`; its API child now uses the bounded launcher. Do not start duplicates while the current listeners are healthy. For API-only startup after inspecting/stopping the appropriate owned process, use `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-ConflumixApi.ps1`. `-ValidateOnly` prints sanitized settings without opening a connection. `-MaximumPoolSize` is explicit and must respect the shared budget.

For deployment, retain the approved restricted login and session endpoint unless the lead approves another architecture. Set an explicit per-instance client pool and budget **sum of API instance maxima + other session clients + reserve ≤15**. Four is a verified local default, not permission to run arbitrary numbers of replicas. Keep minimum0, reset enabled and automatic preparation0; use short transactions and disposal. Do not enlarge hosted pool limits, alter roles, switch to owner/service-role DB credentials, or disable TLS/reset to conceal failures. Verify deployment CA/trust and final timeout/load behavior in that environment before genuine payment acceptance; do not blindly copy a localhost launcher.

Npgsql's documented default maximum is100 and reset-on-close protects connection state ([parameters](https://www.npgsql.org/doc/connection-string-parameters.html), [pool reset behavior](https://www.npgsql.org/doc/performance.html)). Supabase distinguishes session/transaction modes and shared-role connection budgets ([connection management](https://supabase.com/docs/guides/database/connection-management), [connection methods](https://supabase.com/docs/guides/database/connecting-to-postgres)). No pooler mode or package upgrade was made here.

## Remaining risks and acceptance boundary

- The corrected local path is stable over the measured interval; provider/network outages and other developers/replicas consuming the same15-client budget can still exhaust capacity. Capacity must be coordinated with Faria/shared owner.
- One initialization reset and the rejected6543 pooled comparison remain in the evidence. They do not justify claiming every historical reset has a single proven cause.
- Direct ad-hoc `dotnet run` still uses the stored string (which intentionally remains unchanged). Use the launcher or an explicitly approved equivalent environment configuration. Deployment configuration/budget requires lead approval; nothing was deployed.
- The existing Next.js security reminder appeared on first web startup; the unchanged retry continued. No dependency/security upgrade was included. Previously documented deployment security work remains separate.
- Genuine payments have not been initiated or tested by this task. This report establishes targeted local connectivity readiness, not payment/provider acceptance or whole-system production certification.

No Git operation, migration, reset, database owner connection, permission escalation or session termination was performed. All three services remain running for the lead.


## Academic deployment preparation checkpoint — 2026-12-22

Hosted plan preserves restricted session5432/TLS/reset-on-close cap4. Worst planned budget15 = hosted4 + rollout4 + one localAPI4 + reserve3; no extra clients fit. Python/Vercel addzero DB connections. Confirm actual capacity/coordinate tools before rollout. No quotas/roles/migrations changed. [Guide/evidence](../deployment/FINAL_DEPLOYMENT_GUIDE.md).
