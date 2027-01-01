# Original 96-point acceptance ledger

**Ledger A.** Independent of the 247-control security CSV (Ledger B). All 96 original numbered sections and their source requirements are retained below. Final local reconciliation is conservative; partial requirements remain open and are not production acceptance.

Original source: project-lead attachment `048f00c8-a967-4631-bb9f-d07ad8a27c16/Pasted text.txt`. Continuation: `5b08b644-dc9d-407f-a4fe-c0ba067b4b84/Pasted text.txt`. Date: 30 December 2026. Latest continuation: `01f40949-715c-4aec-aa7f-76a725277bec/Pasted text.txt`.

Password-policy clarification: on 29 December the lead reconfirmed **Keep the explicit 8-character minimum** in response to the continuation conflict. The proposed fifteen-character minimum is superseded for this project; other password/MFA/provider clauses still require independent acceptance.

A COMPLETE status requires every applicable subrequirement to be implemented and verified. A point with independent source work left remains PARTIAL even if another clause is externally blocked. Operational constraints are assessed as continuing obligations, not application features. Subrequirement IDs preserve source-line granularity, including governing constraints.

| Status | Number of assignment points |
|---|---:|
| COMPLETE AND VERIFIED | 23 |
| IMPLEMENTED BUT UNVERIFIED | 0 |
| PARTIALLY IMPLEMENTED | 71 |
| NOT IMPLEMENTED | 0 |
| BLOCKED — APPROVAL REQUIRED | 1 |
| BLOCKED — EXTERNAL DEPENDENCY | 1 |
| NOT APPLICABLE — JUSTIFIED | 0 |
| **Total** | **96** |

## Point index

| Point | Original requirement | Final acceptance status |
|---:|---|---|
| [1](#point-1) | Assignment context | COMPLETE AND VERIFIED |
| [2](#point-2) | Authoritative security specification | COMPLETE AND VERIFIED |
| [3](#point-3) | Mandatory preliminary documentation | COMPLETE AND VERIFIED |
| [4](#point-4) | Architectural constraints | COMPLETE AND VERIFIED |
| [5](#point-5) | Establish actual performance baselines | PARTIALLY IMPLEMENTED |
| [6](#point-6) | Separate development and production performance | PARTIALLY IMPLEMENTED |
| [7](#point-7) | Performance metrics | PARTIALLY IMPLEMENTED |
| [8](#point-8) | Performance targets | PARTIALLY IMPLEMENTED |
| [9](#point-9) | Security baseline matrix | COMPLETE AND VERIFIED |
| [10](#point-10) | Security prioritization | PARTIALLY IMPLEMENTED |
| [11](#point-11) | Optimize Next.js rendering architecture | PARTIALLY IMPLEMENTED |
| [12](#point-12) | Optimize JavaScript bundles | PARTIALLY IMPLEMENTED |
| [13](#point-13) | Eliminate unnecessary network requests | PARTIALLY IMPLEMENTED |
| [14](#point-14) | Eliminate request waterfalls | PARTIALLY IMPLEMENTED |
| [15](#point-15) | Optimize images throughout the website | PARTIALLY IMPLEMENTED |
| [16](#point-16) | Optimize perceived loading performance | PARTIALLY IMPLEMENTED |
| [17](#point-17) | Optimize React rendering | PARTIALLY IMPLEMENTED |
| [18](#point-18) | Preserve visual consistency | PARTIALLY IMPLEMENTED |
| [19](#point-19) | Complete database performance audit | PARTIALLY IMPLEMENTED |
| [20](#point-20) | Query execution plan analysis | PARTIALLY IMPLEMENTED |
| [21](#point-21) | Indexing strategy | PARTIALLY IMPLEMENTED |
| [22](#point-22) | Appropriate index selection | COMPLETE AND VERIFIED |
| [23](#point-23) | Migration approval gate | COMPLETE AND VERIFIED |
| [24](#point-24) | Optimize CRUD operations | PARTIALLY IMPLEMENTED |
| [25](#point-25) | Pagination and result limits | PARTIALLY IMPLEMENTED |
| [26](#point-26) | Optimize search and filtering | PARTIALLY IMPLEMENTED |
| [27](#point-27) | Connection pooling and database stability | PARTIALLY IMPLEMENTED |
| [28](#point-28) | Transaction and concurrency optimization | PARTIALLY IMPLEMENTED |
| [29](#point-29) | Caching architecture | COMPLETE AND VERIFIED |
| [30](#point-30) | Cache classification | COMPLETE AND VERIFIED |
| [31](#point-31) | Cache key design | COMPLETE AND VERIFIED |
| [32](#point-32) | Cache invalidation | PARTIALLY IMPLEMENTED |
| [33](#point-33) | Cache lifetime recommendations | COMPLETE AND VERIFIED |
| [34](#point-34) | Cache reliability | PARTIALLY IMPLEMENTED |
| [35](#point-35) | Cache verification | PARTIALLY IMPLEMENTED |
| [36](#point-36) | Existing account preservation — mandatory | PARTIALLY IMPLEMENTED |
| [37](#point-37) | Password policy | PARTIALLY IMPLEMENTED |
| [38](#point-38) | Backward-compatible password rollout | PARTIALLY IMPLEMENTED |
| [39](#point-39) | Password interface quality | COMPLETE AND VERIFIED |
| [40](#point-40) | Password storage | COMPLETE AND VERIFIED |
| [41](#point-41) | Login protection | PARTIALLY IMPLEMENTED |
| [42](#point-42) | CAPTCHA and bot protection | PARTIALLY IMPLEMENTED |
| [43](#point-43) | MFA implementation | PARTIALLY IMPLEMENTED |
| [44](#point-44) | Sensitive-action reauthentication | PARTIALLY IMPLEMENTED |
| [45](#point-45) | Secure session architecture | PARTIALLY IMPLEMENTED |
| [46](#point-46) | Cookie protection | PARTIALLY IMPLEMENTED |
| [47](#point-47) | CSRF protection | PARTIALLY IMPLEMENTED |
| [48](#point-48) | Session revocation and logout | PARTIALLY IMPLEMENTED |
| [49](#point-49) | JWT security | PARTIALLY IMPLEMENTED |
| [50](#point-50) | Complete endpoint inventory | PARTIALLY IMPLEMENTED |
| [51](#point-51) | Authorization and access control | PARTIALLY IMPLEMENTED |
| [52](#point-52) | Input validation | PARTIALLY IMPLEMENTED |
| [53](#point-53) | Injection prevention | PARTIALLY IMPLEMENTED |
| [54](#point-54) | Global and endpoint-specific rate limiting | PARTIALLY IMPLEMENTED |
| [55](#point-55) | Request and response protection | PARTIALLY IMPLEMENTED |
| [56](#point-56) | CORS | PARTIALLY IMPLEMENTED |
| [57](#point-57) | Content Security Policy | PARTIALLY IMPLEMENTED |
| [58](#point-58) | Additional security headers | PARTIALLY IMPLEMENTED |
| [59](#point-59) | HTTPS and transport security | PARTIALLY IMPLEMENTED |
| [60](#point-60) | Complete upload audit | PARTIALLY IMPLEMENTED |
| [61](#point-61) | Malware scanning | PARTIALLY IMPLEMENTED |
| [62](#point-62) | Malware-scanning deployment gate | BLOCKED — APPROVAL REQUIRED |
| [63](#point-63) | Storage security | PARTIALLY IMPLEMENTED |
| [64](#point-64) | Python analytics service security | COMPLETE AND VERIFIED |
| [65](#point-65) | Analytics performance optimization | PARTIALLY IMPLEMENTED |
| [66](#point-66) | Payment security | PARTIALLY IMPLEMENTED |
| [67](#point-67) | Least-privilege verification | PARTIALLY IMPLEMENTED |
| [68](#point-68) | Row-level security and database exposure | COMPLETE AND VERIFIED |
| [69](#point-69) | Secrets management | PARTIALLY IMPLEMENTED |
| [70](#point-70) | HTTP communication efficiency | PARTIALLY IMPLEMENTED |
| [71](#point-71) | Failure handling | PARTIALLY IMPLEMENTED |
| [72](#point-72) | Health checks | PARTIALLY IMPLEMENTED |
| [73](#point-73) | Structured logging | PARTIALLY IMPLEMENTED |
| [74](#point-74) | Security audit logging | PARTIALLY IMPLEMENTED |
| [75](#point-75) | Monitoring and alerting | PARTIALLY IMPLEMENTED |
| [76](#point-76) | Backup and recovery | BLOCKED — EXTERNAL DEPENDENCY |
| [77](#point-77) | Data retention | COMPLETE AND VERIFIED |
| [78](#point-78) | Dependency vulnerability audit | PARTIALLY IMPLEMENTED |
| [79](#point-79) | Automated security pipeline | COMPLETE AND VERIFIED |
| [80](#point-80) | Security testing | PARTIALLY IMPLEMENTED |
| [81](#point-81) | Existing account acceptance | PARTIALLY IMPLEMENTED |
| [82](#point-82) | New password policy tests | PARTIALLY IMPLEMENTED |
| [83](#point-83) | CRUD regression tests | PARTIALLY IMPLEMENTED |
| [84](#point-84) | Performance benchmark workload | PARTIALLY IMPLEMENTED |
| [85](#point-85) | Responsive and accessibility verification | PARTIALLY IMPLEMENTED |
| [86](#point-86) | Full build and test verification | PARTIALLY IMPLEMENTED |
| [87](#point-87) | Controlled execution order | PARTIALLY IMPLEMENTED |
| [88](#point-88) | Explicit approval requirements | COMPLETE AND VERIFIED |
| [89](#point-89) | Permanent operational restrictions | COMPLETE AND VERIFIED |
| [90](#point-90) | Required technical documentation | COMPLETE AND VERIFIED |
| [91](#point-91) | Before-and-after performance report | PARTIALLY IMPLEMENTED |
| [92](#point-92) | Final security compliance report | COMPLETE AND VERIFIED |
| [93](#point-93) | Final account compatibility report | PARTIALLY IMPLEMENTED |
| [94](#point-94) | Final handover format | COMPLETE AND VERIFIED |
| [95](#point-95) | Final service health | COMPLETE AND VERIFIED |
| [96](#point-96) | Final acceptance principles | PARTIALLY IMPLEMENTED |

<a id="point-1"></a>
## Point 1. Assignment context

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; scripts/Measure-ConflumixNonFunctional.cjs.
**Actual verification evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; docs/security/FINAL_SECURITY_VERIFICATION.md.

**Remaining implementation:** Maintain this constraint throughout continuation; reopen if subsequent evidence identifies a violation.
**Remaining verification:** Every unclosed clause below requires direct source/runtime/fixture evidence; previous navigation-only and shell-only measurements do not substitute for content/authorization/numerical acceptance.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

CONFLUMIX has reached its final functional development and academic evaluation preparation stage.

The four integrated marketplaces are:

- TROVE — New Product Marketplace.
- RELAY — Pre-Owned Marketplace.
- FORGE — Task & Skill Marketplace.
- HAVEN — Donation & Social Impact Marketplace.

The project already includes substantial marketplace functionality, shared infrastructure, persistent data, authentication, payment integration, Data Science analytics and showcase datasets.

However, the project lead has identified significant non-functional concerns:

- Slow initial website loading.
- Slow navigation between pages.
- Delayed marketplace content rendering.
- Potentially inefficient database queries.
- Opportunities for better CRUD performance.
- Insufficient or inconsistent caching.
- Potential indexing improvements.
- Incomplete security blueprint implementation.
- Incomplete security verification.
- Inconsistent operational reliability.
- Insufficient measurable performance evidence.

The project lead authorizes a comprehensive non-functional engineering and security-hardening assignment covering the entire CONFLUMIX ecosystem.

This assignment must improve the existing system without compromising its functional completeness, data integrity, existing accounts, marketplace architecture or academic demonstration readiness.

Do not introduce unrelated marketplace features.

### Individual subrequirements

- `1.01` — CONFLUMIX has reached its final functional development and academic evaluation preparation stage.
- `1.02` — The four integrated marketplaces are:
- `1.03` — TROVE — New Product Marketplace.
- `1.04` — RELAY — Pre-Owned Marketplace.
- `1.05` — FORGE — Task & Skill Marketplace.
- `1.06` — HAVEN — Donation & Social Impact Marketplace.
- `1.07` — The project already includes substantial marketplace functionality, shared infrastructure, persistent data, authentication, payment integration, Data Science analytics and showcase datasets.
- `1.08` — However, the project lead has identified significant non-functional concerns:
- `1.09` — Slow initial website loading.
- `1.10` — Slow navigation between pages.
- `1.11` — Delayed marketplace content rendering.
- `1.12` — Potentially inefficient database queries.
- `1.13` — Opportunities for better CRUD performance.
- `1.14` — Insufficient or inconsistent caching.
- `1.15` — Potential indexing improvements.
- `1.16` — Incomplete security blueprint implementation.
- `1.17` — Incomplete security verification.
- `1.18` — Inconsistent operational reliability.
- `1.19` — Insufficient measurable performance evidence.
- `1.20` — The project lead authorizes a comprehensive non-functional engineering and security-hardening assignment covering the entire CONFLUMIX ecosystem.
- `1.21` — This assignment must improve the existing system without compromising its functional completeness, data integrity, existing accounts, marketplace architecture or academic demonstration readiness.
- `1.22` — Do not introduce unrelated marketplace features.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-2"></a>
## Point 2. Authoritative security specification

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** FOR AGENT/Conflumix_Security.docx; scripts/Reconcile-NonFunctionalAcceptance.py.
**Actual verification evidence:** Independent XML extraction: 247 unique numbered IDs across 18 control prefixes; exact ID equality with the separate CSV asserted..

**Remaining implementation:** Maintain this constraint throughout continuation; reopen if subsequent evidence identifies a violation.
**Remaining verification:** Every unclosed clause below requires direct source/runtime/fixture evidence; previous navigation-only and shell-only measurements do not substitute for content/authorization/numerical acceptance.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

The primary security specification is:

F:\CONFLUMIX\FOR AGENT\Conflumix_Security.docx

Locate the actual authoritative document if its path has changed.

A previous read-only review reported 247 numbered security controls across 18 sections.

Independently verify that count and inspect the complete document.

Do not rely exclusively on the previous summary.

Read every security section and every numbered control.

The security specification includes frontend, backend, database, authentication, infrastructure, hosting, monitoring, operational, file-security and conditional AI-related requirements.

The assignment must reconcile the entire specification against the actual implementation.

Do not treat security as an ASP.NET backend-only responsibility.

### Individual subrequirements

- `2.01` — The primary security specification is:
- `2.02` — F:\CONFLUMIX\FOR AGENT\Conflumix_Security.docx
- `2.03` — Locate the actual authoritative document if its path has changed.
- `2.04` — A previous read-only review reported 247 numbered security controls across 18 sections.
- `2.05` — Independently verify that count and inspect the complete document.
- `2.06` — Do not rely exclusively on the previous summary.
- `2.07` — Read every security section and every numbered control.
- `2.08` — The security specification includes frontend, backend, database, authentication, infrastructure, hosting, monitoring, operational, file-security and conditional AI-related requirements.
- `2.09` — The assignment must reconcile the entire specification against the actual implementation.
- `2.10` — Do not treat security as an ASP.NET backend-only responsibility.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-3"></a>
## Point 3. Mandatory preliminary documentation

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; scripts/Measure-ConflumixNonFunctional.cjs.
**Actual verification evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; docs/security/FINAL_SECURITY_VERIFICATION.md.

**Remaining implementation:** Required project/nested framework/security/academic documents were read; existing working-tree changes preserved.
**Remaining verification:** No unresolved merge markers found in the final focused diff check; continued preservation remains mandatory.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Before changing anything, inspect:

- AGENTS.md
- structure.md
- context.md
- DEVELOPMENT.md
- PRD.md
- TRD.md
- UX_brief.md
- frontend-flow.md
- backend-flow.md
- workflow.md
- CONFLUMIX_SECURITY.md
- Conflumix_Security.docx
- docs/security/SECURITY_IMPLEMENTATION_TRACKER.md
- Database security and RLS documentation.
- Database indexing and performance documentation.
- Data Science implementation checklist.
- DSA implementation checklist.
- Marketplace intelligence integration contracts.
- Statistical methodology.
- Payment integration documentation.
- Deployment preparation documentation.
- Existing performance and security verification reports.
- Existing showcase and final acceptance reports.

Use the UI/UX Pro Max skill for any frontend loading-state, interaction, accessibility or visual changes.

Inspect the actual repository structure, branch, working tree and existing uncommitted changes.

Preserve all preexisting user modifications.

Check for unresolved merge conflicts.

Do not proceed with overlapping changes that could destroy existing work.

### Individual subrequirements

- `3.01` — Before changing anything, inspect:
- `3.02` — AGENTS.md
- `3.03` — structure.md
- `3.04` — context.md
- `3.05` — DEVELOPMENT.md
- `3.06` — PRD.md
- `3.07` — TRD.md
- `3.08` — UX_brief.md
- `3.09` — frontend-flow.md
- `3.10` — backend-flow.md
- `3.11` — workflow.md
- `3.12` — CONFLUMIX_SECURITY.md
- `3.13` — Conflumix_Security.docx
- `3.14` — docs/security/SECURITY_IMPLEMENTATION_TRACKER.md
- `3.15` — Database security and RLS documentation.
- `3.16` — Database indexing and performance documentation.
- `3.17` — Data Science implementation checklist.
- `3.18` — DSA implementation checklist.
- `3.19` — Marketplace intelligence integration contracts.
- `3.20` — Statistical methodology.
- `3.21` — Payment integration documentation.
- `3.22` — Deployment preparation documentation.
- `3.23` — Existing performance and security verification reports.
- `3.24` — Existing showcase and final acceptance reports.
- `3.25` — Use the UI/UX Pro Max skill for any frontend loading-state, interaction, accessibility or visual changes.
- `3.26` — Inspect the actual repository structure, branch, working tree and existing uncommitted changes.
- `3.27` — Preserve all preexisting user modifications.
- `3.28` — Check for unresolved merge conflicts.
- `3.29` — Do not proceed with overlapping changes that could destroy existing work.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-4"></a>
## Point 4. Architectural constraints

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; scripts/Measure-ConflumixNonFunctional.cjs.
**Actual verification evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; docs/security/FINAL_SECURITY_VERIFICATION.md.

**Remaining implementation:** Maintain this constraint throughout continuation; reopen if subsequent evidence identifies a violation.
**Remaining verification:** Every unclosed clause below requires direct source/runtime/fixture evidence; previous navigation-only and shell-only measurements do not substitute for content/authorization/numerical acceptance.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Preserve the established CONFLUMIX architecture:

- Next.js 16.
- React.
- TypeScript.
- Tailwind CSS.
- ASP.NET Core .NET 10 Web API.
- C#.
- Npgsql.
- PostgreSQL hosted through Supabase.
- Supabase Auth.
- Python.
- FastAPI.
- Pandas.
- NumPy.
- Existing frontend visualization library.
- Existing storage and payment integrations.

Preserve the modular-monolith architecture.

Do not introduce unnecessary microservices.

Do not introduce Redis, Elasticsearch, a message broker, an additional database or another paid infrastructure dependency merely because such technologies are commonly used in larger systems.

Prefer existing framework capabilities and appropriately bounded local caching.

Recommend additional infrastructure only when supported by measured evidence and separately approved.

The ASP.NET Core backend remains authoritative for business logic, authorization, validation and persistence.

The Python analytics service remains a descriptive analytical service.

Never expose protected business tables directly to the browser.

### Individual subrequirements

- `4.01` — Preserve the established CONFLUMIX architecture:
- `4.02` — Next.js 16.
- `4.03` — React.
- `4.04` — TypeScript.
- `4.05` — Tailwind CSS.
- `4.06` — ASP.NET Core .NET 10 Web API.
- `4.07` — C#.
- `4.08` — Npgsql.
- `4.09` — PostgreSQL hosted through Supabase.
- `4.10` — Supabase Auth.
- `4.11` — Python.
- `4.12` — FastAPI.
- `4.13` — Pandas.
- `4.14` — NumPy.
- `4.15` — Existing frontend visualization library.
- `4.16` — Existing storage and payment integrations.
- `4.17` — Preserve the modular-monolith architecture.
- `4.18` — Do not introduce unnecessary microservices.
- `4.19` — Do not introduce Redis, Elasticsearch, a message broker, an additional database or another paid infrastructure dependency merely because such technologies are commonly used in larger systems.
- `4.20` — Prefer existing framework capabilities and appropriately bounded local caching.
- `4.21` — Recommend additional infrastructure only when supported by measured evidence and separately approved.
- `4.22` — The ASP.NET Core backend remains authoritative for business logic, authorization, validation and persistence.
- `4.23` — The Python analytics service remains a descriptive analytical service.
- `4.24` — Never expose protected business tables directly to the browser.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-5"></a>
## Point 5. Establish actual performance baselines

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Entity-detail and all account/workspace baseline populations are not paired multi-sample before/after sets. Retain the existing 22 public and 20 authenticated observations; do not reconstruct missing historical measurements or count incomplete pages as successful loads.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Do not begin by randomly optimizing components.

First measure the existing system.

Inspect representative pages across:

### Public website

- Homepage.
- Marketplace landing pages.
- Product discovery.
- Resale discovery.
- Task discovery.
- HAVEN need discovery.
- Native resource discovery.
- Search results.
- Listing detail pages.

### Authenticated website

- Account dashboard.
- Profile.
- Saved items.
- Exchange activity.
- Notifications.
- TROVE Seller Center.
- RELAY Seller Center.
- Community RELAY management.
- FORGE Publisher workspace.
- FORGE Solver workspace.
- HAVEN Organization Studio.
- HAVEN contributor and resource management.

### Analytical interfaces

- Shared marketplace analytics.
- TROVE analytics.
- Professional RELAY analytics.
- Community RELAY analytics.
- FORGE Publisher analytics.
- FORGE Solver analytics.
- HAVEN organization analytics.
- Applicable individual entity analytical drill-downs.

Measure actual loading and response behavior.

### Individual subrequirements

- `5.01` — Do not begin by randomly optimizing components.
- `5.02` — First measure the existing system.
- `5.03` — Inspect representative pages across:
- `5.04` — Homepage.
- `5.05` — Marketplace landing pages.
- `5.06` — Product discovery.
- `5.07` — Resale discovery.
- `5.08` — Task discovery.
- `5.09` — HAVEN need discovery.
- `5.10` — Native resource discovery.
- `5.11` — Search results.
- `5.12` — Listing detail pages.
- `5.13` — Account dashboard.
- `5.14` — Profile.
- `5.15` — Saved items.
- `5.16` — Exchange activity.
- `5.17` — Notifications.
- `5.18` — TROVE Seller Center.
- `5.19` — RELAY Seller Center.
- `5.20` — Community RELAY management.
- `5.21` — FORGE Publisher workspace.
- `5.22` — FORGE Solver workspace.
- `5.23` — HAVEN Organization Studio.
- `5.24` — HAVEN contributor and resource management.
- `5.25` — Shared marketplace analytics.
- `5.26` — TROVE analytics.
- `5.27` — Professional RELAY analytics.
- `5.28` — Community RELAY analytics.
- `5.29` — FORGE Publisher analytics.
- `5.30` — FORGE Solver analytics.
- `5.31` — HAVEN organization analytics.
- `5.32` — Applicable individual entity analytical drill-downs.
- `5.33` — Measure actual loading and response behavior.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-6"></a>
## Point 6. Separate development and production performance

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Production navigation and cold/warm browser cache are measured separately. Startup samples are observational, not a controlled repeated cold-start distribution for every process; no development compilation result is a DB execution measurement.
**Remaining verification:** Scope and work class A in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

The application currently runs locally during development.

Next.js development-mode compilation can introduce substantial first-navigation delays that do not represent production performance.

Measure separately:

- Development server cold compilation.
- Development server warm navigation.
- Production build startup.
- Production server cold navigation.
- Production server warm navigation.
- Browser cold-cache loading.
- Browser warm-cache loading.
- Backend cold startup.
- Backend warm requests.
- Python analytics startup.
- Hosted database connection latency.

Do not claim that a development-mode compilation delay is a database problem.

Do not claim that production performance has improved based solely on warm development navigation.

Use a temporary production verification instance on an available local port if necessary.

Do not disrupt the established development environment.

### Individual subrequirements

- `6.01` — The application currently runs locally during development.
- `6.02` — Next.js development-mode compilation can introduce substantial first-navigation delays that do not represent production performance.
- `6.03` — Measure separately:
- `6.04` — Development server cold compilation.
- `6.05` — Development server warm navigation.
- `6.06` — Production build startup.
- `6.07` — Production server cold navigation.
- `6.08` — Production server warm navigation.
- `6.09` — Browser cold-cache loading.
- `6.10` — Browser warm-cache loading.
- `6.11` — Backend cold startup.
- `6.12` — Backend warm requests.
- `6.13` — Python analytics startup.
- `6.14` — Hosted database connection latency.
- `6.15` — Do not claim that a development-mode compilation delay is a database problem.
- `6.16` — Do not claim that production performance has improved based solely on warm development navigation.
- `6.17` — Use a temporary production verification instance on an available local port if necessary.
- `6.18` — Do not disrupt the established development environment.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-7"></a>
## Point 7. Performance metrics

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** One-event interaction and fixed-window blocking are laboratory proxies, not field INP/Lighthouse TBT. Broad paired CRUD p95, repeat startup distributions and field measurements remain unverified.
**Remaining verification:** Scope and work class A,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Record applicable metrics:

- Largest Contentful Paint.
- Interaction to Next Paint or clearly identified laboratory proxy.
- Cumulative Layout Shift.
- First Contentful Paint.
- Time to First Byte.
- Total Blocking Time.
- JavaScript bundle size.
- Number of network requests.
- Total transferred bytes.
- Image transfer size.
- Initial page rendering time.
- Time until primary content becomes usable.
- API response latency.
- Database query execution time.
- Database connection acquisition time.
- Python analytical processing time.
- Cache hit and miss rates.
- CPU usage.
- Memory usage.
- Error rate.
- Retry frequency.

Measure latency distributions where feasible:

- Minimum.
- Median.
- p95.
- Maximum.
- Sample count.

Do not report averages alone.

Use bounded workloads and avoid placing excessive load on the shared hosted database.

Record hardware, environment, network conditions, test population and test methodology.

### Individual subrequirements

- `7.01` — Record applicable metrics:
- `7.02` — Largest Contentful Paint.
- `7.03` — Interaction to Next Paint or clearly identified laboratory proxy.
- `7.04` — Cumulative Layout Shift.
- `7.05` — First Contentful Paint.
- `7.06` — Time to First Byte.
- `7.07` — Total Blocking Time.
- `7.08` — JavaScript bundle size.
- `7.09` — Number of network requests.
- `7.10` — Total transferred bytes.
- `7.11` — Image transfer size.
- `7.12` — Initial page rendering time.
- `7.13` — Time until primary content becomes usable.
- `7.14` — API response latency.
- `7.15` — Database query execution time.
- `7.16` — Database connection acquisition time.
- `7.17` — Python analytical processing time.
- `7.18` — Cache hit and miss rates.
- `7.19` — CPU usage.
- `7.20` — Memory usage.
- `7.21` — Error rate.
- `7.22` — Retry frequency.
- `7.23` — Measure latency distributions where feasible:
- `7.24` — Minimum.
- `7.25` — Median.
- `7.26` — p95.
- `7.27` — Maximum.
- `7.28` — Sample count.
- `7.29` — Do not report averages alone.
- `7.30` — Use bounded workloads and avoid placing excessive load on the shared hosted database.
- `7.31` — Record hardware, environment, network conditions, test population and test methodology.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-8"></a>
## Point 8. Performance targets

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Some analytical/read p95 and cold LCP observations miss the proposed targets. WAN/client round-trip floor, shared workers and incomplete observations must remain visible; hosted proximity/capacity is not authorized for alteration.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Use the following proposed targets as engineering objectives:

| Metric | Target |
|---|---|
| LCP | At most 2.5 seconds |
| INP | At most 200 milliseconds |
| CLS | At most 0.1 |
| Typical public read API p95 | At most 500 milliseconds where feasible |
| Typical CRUD API p95 | At most 800 milliseconds where feasible |
| Eligible cached read API p95 | At most 200 milliseconds where feasible |
| Typical analytical dashboard response | At most 2 seconds where feasible |
| Unbounded query results | Zero |
| Unnecessary duplicate requests | Zero identified unresolved cases |
| Cross-account cache leakage | Zero |

Do not falsify benchmark results to meet these targets.

Where external infrastructure prevents achievement, report the actual measured bottleneck.

### Individual subrequirements

- `8.01` — Use the following proposed targets as engineering objectives:
- `8.02` — Do not falsify benchmark results to meet these targets.
- `8.03` — Where external infrastructure prevents achievement, report the actual measured bottleneck.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-9"></a>
## Point 9. Security baseline matrix

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Create a control-by-control security compliance matrix.

For every numbered control in Conflumix_Security.docx, record:

- Control identifier.
- Document section.
- Requirement summary.
- Applicable system component.
- Applicability.
- Current implementation status.
- Current source evidence.
- Existing verification evidence.
- Identified gap.
- Proposed correction.
- Implementation priority.
- Required approval.
- Final implementation evidence.
- Final verification evidence.
- Remaining limitation.

Use the following statuses:

- IMPLEMENTED AND VERIFIED.
- IMPLEMENTED BUT NOT FULLY VERIFIED.
- PARTIALLY IMPLEMENTED.
- NOT IMPLEMENTED.
- NOT APPLICABLE — JUSTIFIED.
- BLOCKED — EXTERNAL OR APPROVAL DEPENDENCY.

Do not mark a control as implemented solely because a similar requirement exists elsewhere.

Do not mark overlapping controls as independently verified without evidence.

Do not treat conditional AI controls as applicable when no corresponding AI functionality exists.

### Individual subrequirements

- `9.01` — Create a control-by-control security compliance matrix.
- `9.02` — For every numbered control in Conflumix_Security.docx, record:
- `9.03` — Control identifier.
- `9.04` — Document section.
- `9.05` — Requirement summary.
- `9.06` — Applicable system component.
- `9.07` — Applicability.
- `9.08` — Current implementation status.
- `9.09` — Current source evidence.
- `9.10` — Existing verification evidence.
- `9.11` — Identified gap.
- `9.12` — Proposed correction.
- `9.13` — Implementation priority.
- `9.14` — Required approval.
- `9.15` — Final implementation evidence.
- `9.16` — Final verification evidence.
- `9.17` — Remaining limitation.
- `9.18` — Use the following statuses:
- `9.19` — IMPLEMENTED AND VERIFIED.
- `9.20` — IMPLEMENTED BUT NOT FULLY VERIFIED.
- `9.21` — PARTIALLY IMPLEMENTED.
- `9.22` — NOT IMPLEMENTED.
- `9.23` — NOT APPLICABLE — JUSTIFIED.
- `9.24` — BLOCKED — EXTERNAL OR APPROVAL DEPENDENCY.
- `9.25` — Do not mark a control as implemented solely because a similar requirement exists elsewhere.
- `9.26` — Do not mark overlapping controls as independently verified without evidence.
- `9.27` — Do not treat conditional AI controls as applicable when no corresponding AI functionality exists.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-10"></a>
## Point 10. Security prioritization

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Complete privileged-role and destructive-state security acceptance needs an approved isolated population. No confirmed P0 was left knowingly exploitable by a performance change; keep per-control findings separate from priority labels.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Prioritize security gaps according to actual risk.

### P0 — Critical

- Authentication bypass.
- Authorization bypass.
- Cross-account data exposure.
- Credential exposure.
- Payment manipulation.
- SQL injection.
- Arbitrary file execution.
- Unsafe session handling.
- Privilege escalation.

### P1 — High

- Incomplete security headers.
- Insecure sensitive-action handling.
- Incomplete rate limiting.
- Unsafe cache isolation.
- Insufficient upload protection.
- Incomplete session revocation.
- Applicable high-risk dependency vulnerabilities.

### P2 — Medium

- Monitoring deficiencies.
- Security automation gaps.
- Retention-policy gaps.
- Backup verification.
- Inconsistent audit logging.
- Additional defensive controls.

### P3 — Lower-risk improvements

- Documentation refinements.
- Operational evidence improvements.
- Conditional enhancements.

Do not allow performance work to postpone the correction of a confirmed critical vulnerability.

### Individual subrequirements

- `10.01` — Prioritize security gaps according to actual risk.
- `10.02` — Authentication bypass.
- `10.03` — Authorization bypass.
- `10.04` — Cross-account data exposure.
- `10.05` — Credential exposure.
- `10.06` — Payment manipulation.
- `10.07` — SQL injection.
- `10.08` — Arbitrary file execution.
- `10.09` — Unsafe session handling.
- `10.10` — Privilege escalation.
- `10.11` — Incomplete security headers.
- `10.12` — Insecure sensitive-action handling.
- `10.13` — Incomplete rate limiting.
- `10.14` — Unsafe cache isolation.
- `10.15` — Insufficient upload protection.
- `10.16` — Incomplete session revocation.
- `10.17` — Applicable high-risk dependency vulnerabilities.
- `10.18` — Monitoring deficiencies.
- `10.19` — Security automation gaps.
- `10.20` — Retention-policy gaps.
- `10.21` — Backup verification.
- `10.22` — Inconsistent audit logging.
- `10.23` — Additional defensive controls.
- `10.24` — Documentation refinements.
- `10.25` — Operational evidence improvements.
- `10.26` — Conditional enhancements.
- `10.27` — Do not allow performance work to postpone the correction of a confirmed critical vulnerability.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-11"></a>
## Point 11. Optimize Next.js rendering architecture

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Whole-site profiling outside the sampled public, workspace and analytical routes is not certified. The demonstrated homepage suspension, shared-profile round trips and full-category guard waterfall were corrected; interactive authoring remains client-rendered.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect the actual Server Component and Client Component boundaries.

Identify:

- Unnecessarily large client-side components.
- Pages that unnecessarily require client-side rendering.
- Repeated data-fetching logic.
- Excessive hydration.
- Large shared client bundles.
- Unnecessary global providers.
- Expensive initial component initialization.
- Components loading before they are needed.

Use Server Components where appropriate.

Preserve interactive components as Client Components where necessary.

Do not convert components indiscriminately.

Preserve Supabase authentication, cookie handling, authorization and existing route behavior.

### Individual subrequirements

- `11.01` — Inspect the actual Server Component and Client Component boundaries.
- `11.02` — Identify:
- `11.03` — Unnecessarily large client-side components.
- `11.04` — Pages that unnecessarily require client-side rendering.
- `11.05` — Repeated data-fetching logic.
- `11.06` — Excessive hydration.
- `11.07` — Large shared client bundles.
- `11.08` — Unnecessary global providers.
- `11.09` — Expensive initial component initialization.
- `11.10` — Components loading before they are needed.
- `11.11` — Use Server Components where appropriate.
- `11.12` — Preserve interactive components as Client Components where necessary.
- `11.13` — Do not convert components indiscriminately.
- `11.14` — Preserve Supabase authentication, cookie handling, authorization and existing route behavior.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-12"></a>
## Point 12. Optimize JavaScript bundles

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Initial-route transfer and dynamic HAVEN modules were measured; every optional bulk/import/authoring chunk has not received a separate browser execution profile. Do not delete required spreadsheet/chart libraries on static-size evidence alone.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Analyze the actual production bundle.

Identify:

- Large dependencies.
- Duplicate libraries.
- Unused imports.
- Unnecessary icon imports.
- Heavy analytical chart modules.
- Large form components.
- Large data-processing libraries loaded in the browser.
- Marketplace-specific code loaded on unrelated pages.

Apply appropriate:

- Route-level code splitting.
- Dynamic imports.
- Lazy loading.
- Tree shaking.
- Dependency deduplication.
- Removal of genuinely unused dependencies.

Do not remove dependencies required by existing functionality.

Load heavy chart components only when the corresponding analytical interface requires them.

Preserve appropriate loading states.

### Individual subrequirements

- `12.01` — Analyze the actual production bundle.
- `12.02` — Identify:
- `12.03` — Large dependencies.
- `12.04` — Duplicate libraries.
- `12.05` — Unused imports.
- `12.06` — Unnecessary icon imports.
- `12.07` — Heavy analytical chart modules.
- `12.08` — Large form components.
- `12.09` — Large data-processing libraries loaded in the browser.
- `12.10` — Marketplace-specific code loaded on unrelated pages.
- `12.11` — Apply appropriate:
- `12.12` — Route-level code splitting.
- `12.13` — Dynamic imports.
- `12.14` — Lazy loading.
- `12.15` — Tree shaking.
- `12.16` — Dependency deduplication.
- `12.17` — Removal of genuinely unused dependencies.
- `12.18` — Do not remove dependencies required by existing functionality.
- `12.19` — Load heavy chart components only when the corresponding analytical interface requires them.
- `12.20` — Preserve appropriate loading states.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-13"></a>
## Point 13. Eliminate unnecessary network requests

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** The new waterfall still contains separate provider identity and workspace reads after guarded-shell mount. Coalescing must not cache authorization or suppress fresh participation/ownership reads; verify remaining authoring/remount cases before further changes.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect browser network waterfalls.

Identify:

- Duplicate API requests.
- Repeated profile synchronization.
- Repeated authorization lookups.
- Repeated category requests.
- Repeated location requests.
- Repeated shop information requests.
- Unnecessary analytics refreshes.
- Repeated requests caused by component remounting.
- Incorrect effect dependencies.
- Excessive polling.
- Requests for inactive analytical sections.
- Requests continuing after navigation.

Implement appropriate:

- Request deduplication.
- Shared data-fetching logic.
- In-flight request reuse.
- Request cancellation.
- Stable effect dependencies.
- Debounced search.
- Bounded prefetching.
- Appropriate cache reuse.

Do not suppress legitimate requests required to obtain current business state.

### Individual subrequirements

- `13.01` — Inspect browser network waterfalls.
- `13.02` — Identify:
- `13.03` — Duplicate API requests.
- `13.04` — Repeated profile synchronization.
- `13.05` — Repeated authorization lookups.
- `13.06` — Repeated category requests.
- `13.07` — Repeated location requests.
- `13.08` — Repeated shop information requests.
- `13.09` — Unnecessary analytics refreshes.
- `13.10` — Repeated requests caused by component remounting.
- `13.11` — Incorrect effect dependencies.
- `13.12` — Excessive polling.
- `13.13` — Requests for inactive analytical sections.
- `13.14` — Requests continuing after navigation.
- `13.15` — Implement appropriate:
- `13.16` — Request deduplication.
- `13.17` — Shared data-fetching logic.
- `13.18` — In-flight request reuse.
- `13.19` — Request cancellation.
- `13.20` — Stable effect dependencies.
- `13.21` — Debounced search.
- `13.22` — Bounded prefetching.
- `13.23` — Appropriate cache reuse.
- `13.24` — Do not suppress legitimate requests required to obtain current business state.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-14"></a>
## Point 14. Eliminate request waterfalls

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Homepage duplication and the seller category prerequisite are corrected. Payment initialization/reporter paths retain existing connection contracts; an isolated financial fixture population is required before broad lease refactoring that could lose an ambiguously returned tracker.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect pages that perform multiple dependent API calls.

Where requests are independent, execute them with safe bounded concurrency.

Where appropriate, consolidate related read operations into efficient backend read models.

Avoid:

- Fetching account information repeatedly for each component.
- Fetching every listing detail individually to populate a listing grid.
- Fetching separate analytical metrics unnecessarily.
- Fetching every category attribute individually.
- Sequential requests that have no actual dependency.

Respect the hosted database connection budget.

Do not introduce uncontrolled Promise.all operations or excessive backend parallelism.

### Individual subrequirements

- `14.01` — Inspect pages that perform multiple dependent API calls.
- `14.02` — Where requests are independent, execute them with safe bounded concurrency.
- `14.03` — Where appropriate, consolidate related read operations into efficient backend read models.
- `14.04` — Avoid:
- `14.05` — Fetching account information repeatedly for each component.
- `14.06` — Fetching every listing detail individually to populate a listing grid.
- `14.07` — Fetching separate analytical metrics unnecessarily.
- `14.08` — Fetching every category attribute individually.
- `14.09` — Sequential requests that have no actual dependency.
- `14.10` — Respect the hosted database connection budget.
- `14.11` — Do not introduce uncontrolled Promise.all operations or excessive backend parallelism.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-15"></a>
## Point 15. Optimize images throughout the website

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Private-media thumbnail/transformation delivery is not migrated. It needs an approved private processing/storage boundary; no protected image is made public or put through shared optimization. Existing public image byte savings and fixed dimensions remain.
**Remaining verification:** Scope and work class R,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect:

- Homepage images.
- Marketplace cards.
- Product covers.
- Product galleries.
- Resale images.
- FORGE task visuals where supported.
- HAVEN resource images.
- Shop logos.
- Organization logos.
- Profile avatars.

Implement appropriate:

- Responsive image sizing.
- Correct image dimensions.
- Aspect-ratio preservation.
- Lazy loading below the fold.
- Priority loading for genuine LCP images.
- Optimized image formats.
- Appropriate compression.
- Efficient thumbnail delivery.
- Safe browser caching.
- Existing Next.js image optimization where compatible.

Do not expose private storage objects.

Do not cache expiring signed URLs beyond their valid lifetime.

Do not bypass image authorization.

Do not load full-resolution gallery images for small marketplace cards.

Preserve all existing showcase imagery and image references.

### Individual subrequirements

- `15.01` — Inspect:
- `15.02` — Homepage images.
- `15.03` — Marketplace cards.
- `15.04` — Product covers.
- `15.05` — Product galleries.
- `15.06` — Resale images.
- `15.07` — FORGE task visuals where supported.
- `15.08` — HAVEN resource images.
- `15.09` — Shop logos.
- `15.10` — Organization logos.
- `15.11` — Profile avatars.
- `15.12` — Implement appropriate:
- `15.13` — Responsive image sizing.
- `15.14` — Correct image dimensions.
- `15.15` — Aspect-ratio preservation.
- `15.16` — Lazy loading below the fold.
- `15.17` — Priority loading for genuine LCP images.
- `15.18` — Optimized image formats.
- `15.19` — Appropriate compression.
- `15.20` — Efficient thumbnail delivery.
- `15.21` — Safe browser caching.
- `15.22` — Existing Next.js image optimization where compatible.
- `15.23` — Do not expose private storage objects.
- `15.24` — Do not cache expiring signed URLs beyond their valid lifetime.
- `15.25` — Do not bypass image authorization.
- `15.26` — Do not load full-resolution gallery images for small marketplace cards.
- `15.27` — Preserve all existing showcase imagery and image references.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-16"></a>
## Point 16. Optimize perceived loading performance

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Sampled public/workspace loading and retry states pass. Full authoring autosave, lost-network and every entity empty/error branch are not visually certified; no failure is intentionally represented as zero activity.
**Remaining verification:** Scope and work class B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement consistent and meaningful loading states.

Use:

- Skeletons matching actual page layouts.
- Progressive content rendering.
- Appropriate Suspense boundaries.
- Loading states for analytical sections.
- Stable layout dimensions.
- Clear retry controls.
- Appropriate empty states.

Avoid:

- Full-page loading spinners for small operations.
- Blank pages while secondary data loads.
- Excessive skeleton animations.
- Layout shifts when images arrive.
- Blocking the entire page for an individual analytical request.

Primary marketplace content should become usable before secondary information where architecture permits.

Do not hide genuine failures behind indefinite loading indicators.

### Individual subrequirements

- `16.01` — Implement consistent and meaningful loading states.
- `16.02` — Use:
- `16.03` — Skeletons matching actual page layouts.
- `16.04` — Progressive content rendering.
- `16.05` — Appropriate Suspense boundaries.
- `16.06` — Loading states for analytical sections.
- `16.07` — Stable layout dimensions.
- `16.08` — Clear retry controls.
- `16.09` — Appropriate empty states.
- `16.10` — Avoid:
- `16.11` — Full-page loading spinners for small operations.
- `16.12` — Blank pages while secondary data loads.
- `16.13` — Excessive skeleton animations.
- `16.14` — Layout shifts when images arrive.
- `16.15` — Blocking the entire page for an individual analytical request.
- `16.16` — Primary marketplace content should become usable before secondary information where architecture permits.
- `16.17` — Do not hide genuine failures behind indefinite loading indicators.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-17"></a>
## Point 17. Optimize React rendering

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** No blanket memoization was added. The sampled main-thread/hydration evidence does not certify every authoring-list rerender; further changes require a demonstrated component cost, not a generic React rewrite.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect actual component behavior.

Identify:

- Unnecessary rerenders.
- Unstable object and function references.
- Expensive repeated calculations.
- Large lists rendered simultaneously.
- Incorrect state placement.
- Excessive context updates.

Apply memoization only where measured or reasonably demonstrated to be beneficial.

Use:

- React.memo where appropriate.
- useMemo for expensive stable calculations.
- useCallback where stable references provide actual benefit.
- Efficient list keys.
- Localized state.
- Pagination or virtualization for genuinely large lists.

Do not introduce blanket memoization throughout the application.

### Individual subrequirements

- `17.01` — Inspect actual component behavior.
- `17.02` — Identify:
- `17.03` — Unnecessary rerenders.
- `17.04` — Unstable object and function references.
- `17.05` — Expensive repeated calculations.
- `17.06` — Large lists rendered simultaneously.
- `17.07` — Incorrect state placement.
- `17.08` — Excessive context updates.
- `17.09` — Apply memoization only where measured or reasonably demonstrated to be beneficial.
- `17.10` — Use:
- `17.11` — React.memo where appropriate.
- `17.12` — useMemo for expensive stable calculations.
- `17.13` — useCallback where stable references provide actual benefit.
- `17.14` — Efficient list keys.
- `17.15` — Localized state.
- `17.16` — Pagination or virtualization for genuinely large lists.
- `17.17` — Do not introduce blanket memoization throughout the application.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-18"></a>
## Point 18. Preserve visual consistency

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md; apps/web/src/lib/account-metadata-reads.ts; apps/web/src/services/private-product-media.ts; apps/web/src/lib/security-headers.ts.
**Actual verification evidence:** continuation-production-baseline/measurements.json; continuation-production-accepted/measurements.json; continuation-csp-final/results.json; private-product-media8, identity9, metadata11 fixture assertions. External filenames are under the approved verification directory.

**Remaining implementation:** Ten real-role routes passed 50 width observations; sampled screenshots preserve branding/sidebar/icons. This is not exhaustive screenshot certification of every authoring, import, handover and theme state.
**Remaining verification:** Scope and work class B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Performance changes must not reintroduce the recent theme and sidebar regressions.

Preserve:

- Original light and dark theme behavior.
- Existing TROVE teal management sidebar styling.
- Consistent workspace branding.
- Actual shop and organization logos.
- Semantic navigation icons.
- Existing marketplace public branding.
- Existing chart palettes.
- Responsive behavior.

Verify the actual rendered website after optimization.

### Individual subrequirements

- `18.01` — Performance changes must not reintroduce the recent theme and sidebar regressions.
- `18.02` — Preserve:
- `18.03` — Original light and dark theme behavior.
- `18.04` — Existing TROVE teal management sidebar styling.
- `18.05` — Consistent workspace branding.
- `18.06` — Actual shop and organization logos.
- `18.07` — Semantic navigation icons.
- `18.08` — Existing marketplace public branding.
- `18.09` — Existing chart palettes.
- `18.10` — Responsive behavior.
- `18.11` — Verify the actual rendered website after optimization.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-19"></a>
## Point 19. Complete database performance audit

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** The restricted role cannot read installed statement-statistics or hosted migration-history data. A maintenance/dashboard owner can review bounded aggregate frequency/history; runtime grants must not be broadened.
**Remaining verification:** Scope and work class H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** Active approved Supabase management/database read-only connection; do not use owner credentials for application operations.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect the actual PostgreSQL schema and current indexes.

Treat migrations as authoritative.

Do not assume the older reference schema represents the current hosted database.

Inspect:

- Primary keys.
- Foreign keys.
- Unique constraints.
- Existing B-tree indexes.
- Existing composite indexes.
- Existing partial indexes.
- Existing expression indexes.
- Existing GIN or other specialized indexes.
- Existing views.
- Existing materialized views.
- Table statistics.
- Frequently executed queries.
- Existing query execution plans.

Use authorized read-only database inspection.

Do not use owner credentials for application operations.

Do not apply database changes during the audit.

### Individual subrequirements

- `19.01` — Inspect the actual PostgreSQL schema and current indexes.
- `19.02` — Treat migrations as authoritative.
- `19.03` — Do not assume the older reference schema represents the current hosted database.
- `19.04` — Inspect:
- `19.05` — Primary keys.
- `19.06` — Foreign keys.
- `19.07` — Unique constraints.
- `19.08` — Existing B-tree indexes.
- `19.09` — Existing composite indexes.
- `19.10` — Existing partial indexes.
- `19.11` — Existing expression indexes.
- `19.12` — Existing GIN or other specialized indexes.
- `19.13` — Existing views.
- `19.14` — Existing materialized views.
- `19.15` — Table statistics.
- `19.16` — Frequently executed queries.
- `19.17` — Existing query execution plans.
- `19.18` — Use authorized read-only database inspection.
- `19.19` — Do not use owner credentials for application operations.
- `19.20` — Do not apply database changes during the audit.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


**Continuation evidence update:** Live restricted audit: 130 app/ref tables, 420 indexes, 919 constraints and statistics. Remaining: complete representative plans across every mode and any inaccessible management metadata.

<a id="point-20"></a>
## Point 20. Query execution plan analysis

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** Four default read plans and the profile plan are retained. Complete frequent-query ranking and high-volume/state-specific plans require authorized statement aggregates and an isolated representative population; no write EXPLAIN ANALYZE was run.
**Remaining verification:** Scope and work class A,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** Active approved Supabase management/database read-only connection; do not use owner credentials for application operations.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Identify actual frequently executed and slow queries.

Use EXPLAIN and appropriately bounded EXPLAIN ANALYZE for safe read-only queries.

Inspect:

- Sequential scans.
- Index scans.
- Bitmap scans.
- Join strategies.
- Estimated versus actual row counts.
- Sorting operations.
- Rows removed by filters.
- Buffer usage where available.
- Query planning time.
- Query execution time.

Do not execute EXPLAIN ANALYZE against production write statements.

Do not run expensive unbounded diagnostics against the shared hosted database.

Use pg_stat_statements or other existing monitoring capabilities only where already available and authorized.

Do not enable extensions without approval.

### Individual subrequirements

- `20.01` — Identify actual frequently executed and slow queries.
- `20.02` — Use EXPLAIN and appropriately bounded EXPLAIN ANALYZE for safe read-only queries.
- `20.03` — Inspect:
- `20.04` — Sequential scans.
- `20.05` — Index scans.
- `20.06` — Bitmap scans.
- `20.07` — Join strategies.
- `20.08` — Estimated versus actual row counts.
- `20.09` — Sorting operations.
- `20.10` — Rows removed by filters.
- `20.11` — Buffer usage where available.
- `20.12` — Query planning time.
- `20.13` — Query execution time.
- `20.14` — Do not execute EXPLAIN ANALYZE against production write statements.
- `20.15` — Do not run expensive unbounded diagnostics against the shared hosted database.
- `20.16` — Use pg_stat_statements or other existing monitoring capabilities only where already available and authorized.
- `20.17` — Do not enable extensions without approval.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


**Continuation evidence update:** Exact default-filter TROVE analytical SQL was executed with EXPLAIN ANALYZE/BUFFERS under a three-second READ ONLY transaction: sampled execution 5.212 ms. Remaining: other query families and comparable repeated samples.

<a id="point-21"></a>
## Point 21. Indexing strategy

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** Current definitions cover shared and four-mode investigation areas. A whole-workload selectivity/frequency/write-cost census is not proven by the duplicate-index finding; no speculative index is authorized.
**Remaining verification:** Scope and work class A,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Design indexes based on actual query patterns.

Inspect potential indexing requirements for:

### Shared infrastructure

- User identifiers.
- Profile relationships.
- Seller authorization.
- Organization ownership.
- Notifications.
- Saved entities.
- Exchange activity.
- Geographic references.
- Engagement events.

### TROVE

- Shop ownership.
- Product publication status.
- Category filtering.
- Product attributes.
- Brand and model.
- Product variants.
- Inventory.
- Orders.
- Reviews.
- Product engagement.

### RELAY

- Listing ownership.
- Professional and community distinctions.
- Listing condition.
- Category.
- Location.
- Comparable-price attributes.
- Offers.
- Negotiation threads.
- Reservations.
- Listing status.

### FORGE

- Publisher ownership.
- Solver relationships.
- Task status.
- Task categories.
- Structured skills.
- Proposals.
- Assignment relationships.
- Workspaces.
- Completion timestamps.

### HAVEN

- Organization ownership.
- Resource need status.
- Resource categories.
- Resource attributes.
- Matching relationships.
- Contribution relationships.
- Allocation states.
- Fulfillment timestamps.

These are investigation areas, not instructions to create an index on every listed field.

### Individual subrequirements

- `21.01` — Design indexes based on actual query patterns.
- `21.02` — Inspect potential indexing requirements for:
- `21.03` — User identifiers.
- `21.04` — Profile relationships.
- `21.05` — Seller authorization.
- `21.06` — Organization ownership.
- `21.07` — Notifications.
- `21.08` — Saved entities.
- `21.09` — Exchange activity.
- `21.10` — Geographic references.
- `21.11` — Engagement events.
- `21.12` — Shop ownership.
- `21.13` — Product publication status.
- `21.14` — Category filtering.
- `21.15` — Product attributes.
- `21.16` — Brand and model.
- `21.17` — Product variants.
- `21.18` — Inventory.
- `21.19` — Orders.
- `21.20` — Reviews.
- `21.21` — Product engagement.
- `21.22` — Listing ownership.
- `21.23` — Professional and community distinctions.
- `21.24` — Listing condition.
- `21.25` — Category.
- `21.26` — Location.
- `21.27` — Comparable-price attributes.
- `21.28` — Offers.
- `21.29` — Negotiation threads.
- `21.30` — Reservations.
- `21.31` — Listing status.
- `21.32` — Publisher ownership.
- `21.33` — Solver relationships.
- `21.34` — Task status.
- `21.35` — Task categories.
- `21.36` — Structured skills.
- `21.37` — Proposals.
- `21.38` — Assignment relationships.
- `21.39` — Workspaces.
- `21.40` — Completion timestamps.
- `21.41` — Organization ownership.
- `21.42` — Resource need status.
- `21.43` — Resource categories.
- `21.44` — Resource attributes.
- `21.45` — Matching relationships.
- `21.46` — Contribution relationships.
- `21.47` — Allocation states.
- `21.48` — Fulfillment timestamps.
- `21.49` — These are investigation areas, not instructions to create an index on every listed field.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-22"></a>
## Point 22. Appropriate index selection

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_INDEX_SELECTION_REVIEW.md; PROMOTION_DUPLICATE_INDEX_FINAL_PROPOSAL.md.
**Actual verification evidence:** 420 live index definitions;4 retained SQL plans; restricted metadata/dependencies/selectivity; continuation2/readonly-final-preflight.json.

**Remaining implementation:** None within this point; separately scoped hosted/rollout controls remain open.
**Remaining verification:** None for the local/evaluation clauses accepted here; do not infer production or whole-blueprint certification.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Evaluate:

- B-tree indexes for equality, ranges and sorting.
- Composite indexes for frequent combined predicates.
- Partial indexes for frequently queried eligible subsets.
- Expression indexes for actual normalized search expressions.
- GIN indexes for supported structured or full-text search patterns where justified.
- Covering indexes where justified by actual read patterns.
- Appropriate foreign-key indexes.

Consider:

- Column selectivity.
- Predicate order.
- Composite index prefix behavior.
- Query sorting requirements.
- Existing overlapping indexes.
- Storage overhead.
- Insert overhead.
- Update overhead.
- Delete overhead.
- Maintenance cost.

Do not over-index the database.

Do not introduce duplicate indexes.

Do not assume every sequential scan is inefficient.

Small tables may be more efficiently scanned sequentially.

### Individual subrequirements

- `22.01` — Evaluate:
- `22.02` — B-tree indexes for equality, ranges and sorting.
- `22.03` — Composite indexes for frequent combined predicates.
- `22.04` — Partial indexes for frequently queried eligible subsets.
- `22.05` — Expression indexes for actual normalized search expressions.
- `22.06` — GIN indexes for supported structured or full-text search patterns where justified.
- `22.07` — Covering indexes where justified by actual read patterns.
- `22.08` — Appropriate foreign-key indexes.
- `22.09` — Consider:
- `22.10` — Column selectivity.
- `22.11` — Predicate order.
- `22.12` — Composite index prefix behavior.
- `22.13` — Query sorting requirements.
- `22.14` — Existing overlapping indexes.
- `22.15` — Storage overhead.
- `22.16` — Insert overhead.
- `22.17` — Update overhead.
- `22.18` — Delete overhead.
- `22.19` — Maintenance cost.
- `22.20` — Do not over-index the database.
- `22.21` — Do not introduce duplicate indexes.
- `22.22` — Do not assume every sequential scan is inefficient.
- `22.23` — Small tables may be more efficiently scanned sequentially.

**Subrequirement acceptance:** 22.01-22.23: documented evaluation of all listed index families, predicates/prefixes/selectivity/sorts and write/maintenance overhead; no speculative or duplicate index created. Separate DDL approval remains point23.


<a id="point-23"></a>
## Point 23. Migration approval gate

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Any proposed database index, constraint, function, view or schema modification must be represented as an appropriate versioned migration.

Before applying a migration, provide:

- Exact migration filename.
- Exact proposed SQL.
- Affected tables.
- Reason for the change.
- Existing query evidence.
- Expected benefit.
- Expected storage overhead.
- Potential write overhead.
- Locking implications.
- Transaction requirements.
- Verification procedure.
- Rollback strategy.

Do not apply migrations without explicit project-lead approval.

Do not replay previously applied migrations.

Do not reset the database.

Do not drop existing indexes without evidence and separate approval.

If concurrent index creation is appropriate, account for PostgreSQL transaction restrictions and the actual migration execution mechanism.

Continue unaffected frontend and backend optimizations while awaiting migration approval.

### Individual subrequirements

- `23.01` — Any proposed database index, constraint, function, view or schema modification must be represented as an appropriate versioned migration.
- `23.02` — Before applying a migration, provide:
- `23.03` — Exact migration filename.
- `23.04` — Exact proposed SQL.
- `23.05` — Affected tables.
- `23.06` — Reason for the change.
- `23.07` — Existing query evidence.
- `23.08` — Expected benefit.
- `23.09` — Expected storage overhead.
- `23.10` — Potential write overhead.
- `23.11` — Locking implications.
- `23.12` — Transaction requirements.
- `23.13` — Verification procedure.
- `23.14` — Rollback strategy.
- `23.15` — Do not apply migrations without explicit project-lead approval.
- `23.16` — Do not replay previously applied migrations.
- `23.17` — Do not reset the database.
- `23.18` — Do not drop existing indexes without evidence and separate approval.
- `23.19` — If concurrent index creation is appropriate, account for PostgreSQL transaction restrictions and the actual migration execution mechanism.
- `23.20` — Continue unaffected frontend and backend optimizations while awaiting migration approval.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-24"></a>
## Point 24. Optimize CRUD operations

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** Profile synchronization and category cross-product reads are corrected. Full create/update/delete and ambiguous-timeout concurrency acceptance across payments, allocations and fulfillment requires isolated fixtures, rather than modifying showcase history.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Audit Create, Read, Update and Delete operations throughout all four marketplaces.

### Create operations

- Validate requests before unnecessary database work.
- Avoid duplicate existence checks.
- Use efficient parameterized commands.
- Preserve idempotency.
- Use appropriate transaction boundaries.
- Batch related inserts where supported.

### Read operations

- Select only required fields.
- Avoid SELECT * where unnecessary.
- Eliminate N+1 query patterns.
- Use appropriate joins.
- Apply filtering at the database layer.
- Apply sorting at the database layer.
- Use bounded pagination.
- Use efficient read models.

### Update operations

- Update only intended fields.
- Avoid unnecessary full-record rewrites.
- Preserve ownership predicates.
- Preserve concurrency protections.
- Avoid repeated read-before-write operations where an atomic conditional update is more appropriate.
- Invalidate affected caches after successful commit.

### Delete operations

- Preserve established deletion and archival semantics.
- Preserve foreign-key integrity.
- Preserve transaction history.
- Avoid orphaned records.
- Avoid destructive bulk operations.
- Invalidate affected caches.

Do not change marketplace business semantics merely to reduce query counts.

### Individual subrequirements

- `24.01` — Audit Create, Read, Update and Delete operations throughout all four marketplaces.
- `24.02` — Validate requests before unnecessary database work.
- `24.03` — Avoid duplicate existence checks.
- `24.04` — Use efficient parameterized commands.
- `24.05` — Preserve idempotency.
- `24.06` — Use appropriate transaction boundaries.
- `24.07` — Batch related inserts where supported.
- `24.08` — Select only required fields.
- `24.09` — Avoid SELECT * where unnecessary.
- `24.10` — Eliminate N+1 query patterns.
- `24.11` — Use appropriate joins.
- `24.12` — Apply filtering at the database layer.
- `24.13` — Apply sorting at the database layer.
- `24.14` — Use bounded pagination.
- `24.15` — Use efficient read models.
- `24.16` — Update only intended fields.
- `24.17` — Avoid unnecessary full-record rewrites.
- `24.18` — Preserve ownership predicates.
- `24.19` — Preserve concurrency protections.
- `24.20` — Avoid repeated read-before-write operations where an atomic conditional update is more appropriate.
- `24.21` — Invalidate affected caches after successful commit.
- `24.22` — Preserve established deletion and archival semantics.
- `24.23` — Preserve foreign-key integrity.
- `24.24` — Preserve transaction history.
- `24.25` — Avoid orphaned records.
- `24.26` — Avoid destructive bulk operations.
- `24.27` — Invalidate affected caches.
- `24.28` — Do not change marketplace business semantics merely to reduce query counts.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-25"></a>
## Point 25. Pagination and result limits

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** Existing deterministic bounds/geographic pagination remain. Full continuation/race acceptance of every history/export/collection endpoint at large population is not certified by a default read sweep; do not silently truncate array contracts.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect every potentially large collection endpoint.

Implement appropriate bounded pagination.

Consider cursor or keyset pagination where actual access patterns and ordering justify it.

Preserve offset pagination where required by existing UI behavior and reasonable dataset sizes.

Ensure:

- Stable deterministic ordering.
- Validated page sizes.
- Maximum result limits.
- Correct filtering.
- Correct continuation behavior.
- No duplicate or skipped records under documented conditions.
- Appropriate empty states.

Do not load the complete standardized geographic dataset into the browser.

Do not load the entire typed attribute catalog when only category-specific attributes are required.

### Individual subrequirements

- `25.01` — Inspect every potentially large collection endpoint.
- `25.02` — Implement appropriate bounded pagination.
- `25.03` — Consider cursor or keyset pagination where actual access patterns and ordering justify it.
- `25.04` — Preserve offset pagination where required by existing UI behavior and reasonable dataset sizes.
- `25.05` — Ensure:
- `25.06` — Stable deterministic ordering.
- `25.07` — Validated page sizes.
- `25.08` — Maximum result limits.
- `25.09` — Correct filtering.
- `25.10` — Correct continuation behavior.
- `25.11` — No duplicate or skipped records under documented conditions.
- `25.12` — Appropriate empty states.
- `25.13` — Do not load the complete standardized geographic dataset into the browser.
- `25.14` — Do not load the entire typed attribute catalog when only category-specific attributes are required.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-26"></a>
## Point 26. Optimize search and filtering

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** Existing parameterized four-mode/geographic/attribute search and rule fixtures pass. All filter combinations on private/high-volume populations are not exhaustively accepted; no external search engine was introduced.
**Remaining verification:** Scope and work class A,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect existing search implementations.

Improve where necessary:

- Product search.
- Resale search.
- Task search.
- Resource search.
- Geographic search.
- Category filtering.
- Typed attribute filtering.
- Skill filtering.
- Price filtering.
- Condition filtering.

Use existing PostgreSQL capabilities and appropriate indexes.

Preserve:

- Parameterized SQL.
- Search input validation.
- Search result authorization.
- Correct category and attribute semantics.
- Existing marketplace distinctions.

Do not introduce Elasticsearch or another search service without demonstrated necessity and approval.

### Individual subrequirements

- `26.01` — Inspect existing search implementations.
- `26.02` — Improve where necessary:
- `26.03` — Product search.
- `26.04` — Resale search.
- `26.05` — Task search.
- `26.06` — Resource search.
- `26.07` — Geographic search.
- `26.08` — Category filtering.
- `26.09` — Typed attribute filtering.
- `26.10` — Skill filtering.
- `26.11` — Price filtering.
- `26.12` — Condition filtering.
- `26.13` — Use existing PostgreSQL capabilities and appropriate indexes.
- `26.14` — Preserve:
- `26.15` — Parameterized SQL.
- `26.16` — Search input validation.
- `26.17` — Search result authorization.
- `26.18` — Correct category and attribute semantics.
- `26.19` — Existing marketplace distinctions.
- `26.20` — Do not introduce Elasticsearch or another search service without demonstrated necessity and approval.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-27"></a>
## Point 27. Connection pooling and database stability

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** Max4/session5432/reset/disposal and all340 current pool-rental call sites are observed. Auth/category round trips are reduced. Payment-initiation/reconciliation lease changes need isolated financial outcome/reconnect acceptance; do not trade tracker persistence or idempotency for pool numbers.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

The project previously experienced Supavisor connection-pool pressure and intermittent hosted connectivity.

Inspect:

- Npgsql connection pool settings.
- Connection lifetime.
- Idle lifetime.
- Connection acquisition time.
- Command timeout.
- Transaction duration.
- Connection disposal.
- Startup concurrency.
- Analytical concurrency.
- Retry behavior.
- Existing session-pooler limits.

Preserve restricted database credentials and TLS.

Do not indiscriminately increase maximum pool size.

Do not switch to database owner credentials.

Do not disable certificate verification.

Ensure connections are released promptly.

Do not hold database connections open while performing unrelated Python computations or external network requests.

Use cancellation tokens appropriately.

Retry only genuinely retryable operations.

Never blindly retry a non-idempotent write after an ambiguous timeout.

### Individual subrequirements

- `27.01` — The project previously experienced Supavisor connection-pool pressure and intermittent hosted connectivity.
- `27.02` — Inspect:
- `27.03` — Npgsql connection pool settings.
- `27.04` — Connection lifetime.
- `27.05` — Idle lifetime.
- `27.06` — Connection acquisition time.
- `27.07` — Command timeout.
- `27.08` — Transaction duration.
- `27.09` — Connection disposal.
- `27.10` — Startup concurrency.
- `27.11` — Analytical concurrency.
- `27.12` — Retry behavior.
- `27.13` — Existing session-pooler limits.
- `27.14` — Preserve restricted database credentials and TLS.
- `27.15` — Do not indiscriminately increase maximum pool size.
- `27.16` — Do not switch to database owner credentials.
- `27.17` — Do not disable certificate verification.
- `27.18` — Ensure connections are released promptly.
- `27.19` — Do not hold database connections open while performing unrelated Python computations or external network requests.
- `27.20` — Use cancellation tokens appropriately.
- `27.21` — Retry only genuinely retryable operations.
- `27.22` — Never blindly retry a non-idempotent write after an ambiguous timeout.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-28"></a>
## Point 28. Transaction and concurrency optimization

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; media download and discovery/organization analytical handlers.
**Actual verification evidence:** continuation-four-mode-query-plans.json; continuation-provider-database-audit.json; continuation-catalog-followup.json; continuation-rollback-crud.json; continuation-media-pool-after.json. External filenames are under the approved verification directory.

**Remaining implementation:** Read-only external-I/O scopes and original locks/atomic rules are preserved. Full inventory/reservation/allocation/selection/payment races need an isolated mutation-capable population; genuine transactions were not used as stress fixtures.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect transaction boundaries.

Ensure:

- Transactions remain as short as reasonably possible.
- Atomic business operations remain atomic.
- External HTTP calls do not unnecessarily prolong database transactions.
- Inventory updates remain concurrency-safe.
- Reservations remain exclusive where required.
- Payment idempotency remains intact.
- HAVEN allocations remain quantity-safe.
- FORGE selection remains concurrency-safe.

Do not weaken isolation or remove locks solely to improve benchmark numbers.

Correctness has priority over marginal latency improvements.

### Individual subrequirements

- `28.01` — Inspect transaction boundaries.
- `28.02` — Ensure:
- `28.03` — Transactions remain as short as reasonably possible.
- `28.04` — Atomic business operations remain atomic.
- `28.05` — External HTTP calls do not unnecessarily prolong database transactions.
- `28.06` — Inventory updates remain concurrency-safe.
- `28.07` — Reservations remain exclusive where required.
- `28.08` — Payment idempotency remains intact.
- `28.09` — HAVEN allocations remain quantity-safe.
- `28.10` — FORGE selection remains concurrency-safe.
- `28.11` — Do not weaken isolation or remove locks solely to improve benchmark numbers.
- `28.12` — Correctness has priority over marginal latency improvements.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-29"></a>
## Point 29. Caching architecture

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/performance/CACHING_ARCHITECTURE.md; account-metadata-reads.ts; result_cache.py; AnalyticsContextHandler.cs.
**Actual verification evidence:** Python cache11 + computation equivalence4; live cache7; location, identity9, metadata11, private signing8 fixtures. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Design a documented multi-layer caching strategy using existing infrastructure.

Evaluate:

- Browser HTTP caching.
- Next.js caching mechanisms.
- Server-side request memoization.
- ASP.NET Core IMemoryCache.
- ASP.NET Core output caching where appropriate.
- Existing frontend data caches.
- Bounded Python analytical result caching where appropriate.

Use only the caching mechanisms compatible with the actual installed framework versions.

Do not introduce unnecessary infrastructure.

### Individual subrequirements

- `29.01` — Design a documented multi-layer caching strategy using existing infrastructure.
- `29.02` — Evaluate:
- `29.03` — Browser HTTP caching.
- `29.04` — Next.js caching mechanisms.
- `29.05` — Server-side request memoization.
- `29.06` — ASP.NET Core IMemoryCache.
- `29.07` — ASP.NET Core output caching where appropriate.
- `29.08` — Existing frontend data caches.
- `29.09` — Bounded Python analytical result caching where appropriate.
- `29.10` — Use only the caching mechanisms compatible with the actual installed framework versions.
- `29.11` — Do not introduce unnecessary infrastructure.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-30"></a>
## Point 30. Cache classification

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/performance/CACHING_ARCHITECTURE.md; account-metadata-reads.ts; result_cache.py; AnalyticsContextHandler.cs.
**Actual verification evidence:** Python cache11 + computation equivalence4; live cache7; location, identity9, metadata11, private signing8 fixtures. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Classify data before caching it.

### Suitable public or shared candidates

- Public category metadata.
- Standardized attribute definitions.
- Geographic reference lookups.
- Public marketplace configuration.
- Public shop metadata.
- Public listing discovery responses where safe.
- Public static assets.
- Appropriate public aggregate statistics.

### Private candidates requiring strict isolation

- Seller dashboards.
- Individual listing analytics.
- Organization analytics.
- Account preferences.
- Saved entities.
- Private analytical computations.

### Sensitive or authoritative state

Avoid shared response caching for:

- Authentication tokens.
- Password-related responses.
- Authorization decisions requiring immediate freshness.
- Payment state.
- Checkout state.
- Current inventory availability.
- Exclusive reservation state.
- Private messages.
- Sensitive personal information.
- Financial transaction details.
- Donation allocation state.

Where any private or sensitive information is cached internally, justify the necessity and enforce strict isolation, bounded lifetime and invalidation.

### Individual subrequirements

- `30.01` — Classify data before caching it.
- `30.02` — Public category metadata.
- `30.03` — Standardized attribute definitions.
- `30.04` — Geographic reference lookups.
- `30.05` — Public marketplace configuration.
- `30.06` — Public shop metadata.
- `30.07` — Public listing discovery responses where safe.
- `30.08` — Public static assets.
- `30.09` — Appropriate public aggregate statistics.
- `30.10` — Seller dashboards.
- `30.11` — Individual listing analytics.
- `30.12` — Organization analytics.
- `30.13` — Account preferences.
- `30.14` — Saved entities.
- `30.15` — Private analytical computations.
- `30.16` — Avoid shared response caching for:
- `30.17` — Authentication tokens.
- `30.18` — Password-related responses.
- `30.19` — Authorization decisions requiring immediate freshness.
- `30.20` — Payment state.
- `30.21` — Checkout state.
- `30.22` — Current inventory availability.
- `30.23` — Exclusive reservation state.
- `30.24` — Private messages.
- `30.25` — Sensitive personal information.
- `30.26` — Financial transaction details.
- `30.27` — Donation allocation state.
- `30.28` — Where any private or sensitive information is cached internally, justify the necessity and enforce strict isolation, bounded lifetime and invalidation.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-31"></a>
## Point 31. Cache key design

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/performance/CACHING_ARCHITECTURE.md; account-metadata-reads.ts; result_cache.py; AnalyticsContextHandler.cs.
**Actual verification evidence:** Python cache11 + computation equivalence4; live cache7; location, identity9, metadata11, private signing8 fixtures. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Cache keys must include all relevant dimensions.

Examples:

- Marketplace.
- Resource identifier.
- Authenticated user identifier.
- Shop identifier.
- Organization identifier.
- Role.
- Category.
- Search query.
- Filter values.
- Pagination cursor.
- Reporting period.
- Currency.
- Geographic scope.
- Data version.

Do not use raw passwords, JWTs, refresh tokens or sensitive personal information as cache keys.

Do not cache private responses using only a route URL.

Ensure equivalent normalized requests generate appropriate equivalent cache keys.

### Individual subrequirements

- `31.01` — Cache keys must include all relevant dimensions.
- `31.02` — Examples:
- `31.03` — Marketplace.
- `31.04` — Resource identifier.
- `31.05` — Authenticated user identifier.
- `31.06` — Shop identifier.
- `31.07` — Organization identifier.
- `31.08` — Role.
- `31.09` — Category.
- `31.10` — Search query.
- `31.11` — Filter values.
- `31.12` — Pagination cursor.
- `31.13` — Reporting period.
- `31.14` — Currency.
- `31.15` — Geographic scope.
- `31.16` — Data version.
- `31.17` — Do not use raw passwords, JWTs, refresh tokens or sensitive personal information as cache keys.
- `31.18` — Do not cache private responses using only a route URL.
- `31.19` — Ensure equivalent normalized requests generate appropriate equivalent cache keys.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-32"></a>
## Point 32. Cache invalidation

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/CACHING_ARCHITECTURE.md; account-metadata-reads.ts; result_cache.py; AnalyticsContextHandler.cs.
**Actual verification evidence:** Python cache11 + computation equivalence4; live cache7; location, identity9, metadata11, private signing8 fixtures. External filenames are under the approved verification directory.

**Remaining implementation:** Account generation/invalidation and full-input analytical keys are verified in isolated tests. Cross-mode mutation/visibility and concurrent commit/rollback acceptance for every existing public60s media cache needs isolated records; TTL is not immediate distributed invalidation.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement correct invalidation after successful business mutations.

Examples:

- Product creation invalidates relevant discovery and shop caches.
- Product editing invalidates product and applicable discovery caches.
- Product removal invalidates public visibility caches.
- Stock changes invalidate availability-dependent caches.
- Task changes invalidate applicable task discovery and analytics.
- Proposal changes invalidate relevant private analytical caches.
- Resource need changes invalidate matching and availability caches.
- Contribution allocation invalidates fulfillment-related caches.
- Profile changes invalidate relevant identity caches.

Perform invalidation after successful transaction commit.

Do not invalidate caches based on failed or rolled-back writes.

Account for concurrent reads and writes.

### Individual subrequirements

- `32.01` — Implement correct invalidation after successful business mutations.
- `32.02` — Examples:
- `32.03` — Product creation invalidates relevant discovery and shop caches.
- `32.04` — Product editing invalidates product and applicable discovery caches.
- `32.05` — Product removal invalidates public visibility caches.
- `32.06` — Stock changes invalidate availability-dependent caches.
- `32.07` — Task changes invalidate applicable task discovery and analytics.
- `32.08` — Proposal changes invalidate relevant private analytical caches.
- `32.09` — Resource need changes invalidate matching and availability caches.
- `32.10` — Contribution allocation invalidates fulfillment-related caches.
- `32.11` — Profile changes invalidate relevant identity caches.
- `32.12` — Perform invalidation after successful transaction commit.
- `32.13` — Do not invalidate caches based on failed or rolled-back writes.
- `32.14` — Account for concurrent reads and writes.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-33"></a>
## Point 33. Cache lifetime recommendations

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/performance/CACHING_ARCHITECTURE.md; account-metadata-reads.ts; result_cache.py; AnalyticsContextHandler.cs.
**Actual verification evidence:** Python cache11 + computation equivalence4; live cache7; location, identity9, metadata11, private signing8 fixtures. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Determine actual TTL values from business freshness requirements.

Potential starting points:

| Data category | Suggested initial TTL |
|---|---|
| Stable category and attribute metadata | 15–60 minutes |
| Geographic reference lookups | 15–60 minutes |
| Public shop metadata | 1–5 minutes |
| Public discovery results | 15–60 seconds |
| Public listing detail metadata | 15–60 seconds |
| Eligible analytical aggregates | 30–120 seconds |
| User-specific dashboard summaries | Short, strictly isolated and invalidated |
| Inventory, payments and reservations | Authoritative fresh reads for business decisions |

These are proposed starting points.

Do not apply identical TTL values to every data category.

Document final selected lifetimes.

### Individual subrequirements

- `33.01` — Determine actual TTL values from business freshness requirements.
- `33.02` — Potential starting points:
- `33.03` — These are proposed starting points.
- `33.04` — Do not apply identical TTL values to every data category.
- `33.05` — Document final selected lifetimes.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-34"></a>
## Point 34. Cache reliability

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/CACHING_ARCHITECTURE.md; account-metadata-reads.ts; result_cache.py; AnalyticsContextHandler.cs.
**Actual verification evidence:** Python cache11 + computation equivalence4; live cache7; location, identity9, metadata11, private signing8 fixtures. External filenames are under the approved verification directory.

**Remaining implementation:** Bounded/single-flight/account-key fixtures pass. Multi-instance coherence and immediate public-media visibility invalidation are not provided by process-local caches; no inventory, payment or permission decision was newly cached.
**Remaining verification:** Scope and work class A,R in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Prevent:

- Cache stampedes.
- Unbounded memory growth.
- Stale authorization decisions.
- Cross-account leakage.
- Cache poisoning.
- Stale inventory decisions.
- Stale payment decisions.
- Excessively large cache entries.
- Incorrect invalidation.
- Stale analytical results after mutations.

Implement bounded cache sizes.

Use appropriate single-flight or equivalent deduplication for expensive concurrent reads.

Document behavior when multiple API instances exist.

Do not claim an in-memory cache is automatically coherent across multiple deployed instances.

### Individual subrequirements

- `34.01` — Prevent:
- `34.02` — Cache stampedes.
- `34.03` — Unbounded memory growth.
- `34.04` — Stale authorization decisions.
- `34.05` — Cross-account leakage.
- `34.06` — Cache poisoning.
- `34.07` — Stale inventory decisions.
- `34.08` — Stale payment decisions.
- `34.09` — Excessively large cache entries.
- `34.10` — Incorrect invalidation.
- `34.11` — Stale analytical results after mutations.
- `34.12` — Implement bounded cache sizes.
- `34.13` — Use appropriate single-flight or equivalent deduplication for expensive concurrent reads.
- `34.14` — Document behavior when multiple API instances exist.
- `34.15` — Do not claim an in-memory cache is automatically coherent across multiple deployed instances.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-35"></a>
## Point 35. Cache verification

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/performance/CACHING_ARCHITECTURE.md; account-metadata-reads.ts; result_cache.py; AnalyticsContextHandler.cs.
**Actual verification evidence:** Python cache11 + computation equivalence4; live cache7; location, identity9, metadata11, private signing8 fixtures. External filenames are under the approved verification directory.

**Remaining implementation:** Cold/warm/hit/miss/expiry/account-switch/memory/restart fixtures exist. Real seller/organization role-change and all mutation-invalidation cases need a controlled isolated population; no genuine role was changed to test a cache.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Test:

- Cold-cache reads.
- Warm-cache reads.
- Cache hits.
- Cache misses.
- Cache expiration.
- Mutation-triggered invalidation.
- Account switching.
- Seller switching.
- Organization switching.
- Role changes.
- Logout.
- Concurrent requests.
- Memory limits.
- Service restart behavior.

Explicitly test that one account cannot receive another account's cached data.

A single cross-account cache disclosure is a critical failure.

### Individual subrequirements

- `35.01` — Test:
- `35.02` — Cold-cache reads.
- `35.03` — Warm-cache reads.
- `35.04` — Cache hits.
- `35.05` — Cache misses.
- `35.06` — Cache expiration.
- `35.07` — Mutation-triggered invalidation.
- `35.08` — Account switching.
- `35.09` — Seller switching.
- `35.10` — Organization switching.
- `35.11` — Role changes.
- `35.12` — Logout.
- `35.13` — Concurrent requests.
- `35.14` — Memory limits.
- `35.15` — Service restart behavior.
- `35.16` — Explicitly test that one account cannot receive another account's cached data.
- `35.17` — A single cross-account cache disclosure is a critical failure.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-36"></a>
## Point 36. Existing account preservation — mandatory

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Three approved existing credentials/role workspaces, normal refresh/local logout and same-browser switching are verified before/after local DPAPI adoption. Other unavailable identities and genuine Google/MFA/recovery acceptance remain separate; no account/password/identifier/role was replaced.
**Remaining verification:** Scope and work class B,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

The project lead explicitly requires that existing accounts remain accessible.

Preserve all previously working accounts, including:

- rehan1159ravian@gmail.com
- ravianzeeshan036@gmail.com
- skill.learn1603@gmail.com
- Existing FORGE publisher and solver accounts.
- Existing team and authorized demonstration accounts.
- Existing Google OAuth accounts.
- Existing email/password accounts.

Do not reset existing passwords.

Do not force password changes solely because a new password policy is introduced.

Do not delete accounts.

Do not recreate accounts.

Do not change existing account identifiers.

Do not modify password hashes directly.

Do not remove existing seller or organization authorization.

Do not invalidate all existing sessions as an unapproved migration strategy.

Preserve the approved reusable local authentication configuration used for authorized automated testing.

If a confirmed compromised account requires protective action, escalate it separately.

### Individual subrequirements

- `36.01` — The project lead explicitly requires that existing accounts remain accessible.
- `36.02` — Preserve all previously working accounts, including:
- `36.03` — rehan1159ravian@gmail.com
- `36.04` — ravianzeeshan036@gmail.com
- `36.05` — skill.learn1603@gmail.com
- `36.06` — Existing FORGE publisher and solver accounts.
- `36.07` — Existing team and authorized demonstration accounts.
- `36.08` — Existing Google OAuth accounts.
- `36.09` — Existing email/password accounts.
- `36.10` — Do not reset existing passwords.
- `36.11` — Do not force password changes solely because a new password policy is introduced.
- `36.12` — Do not delete accounts.
- `36.13` — Do not recreate accounts.
- `36.14` — Do not change existing account identifiers.
- `36.15` — Do not modify password hashes directly.
- `36.16` — Do not remove existing seller or organization authorization.
- `36.17` — Do not invalidate all existing sessions as an unapproved migration strategy.
- `36.18` — Preserve the approved reusable local authentication configuration used for authorized automated testing.
- `36.19` — If a confirmed compromised account requires protective action, escalate it separately.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-37"></a>
## Point 37. Password policy

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Approved8-code-point/72UTF8-byte UI/server boundaries are verified. Lead reports hosted minimum8; public Auth settings omit minimum/OTP/session configuration. Genuine new-password/recovery provider enforcement needs an approved isolated identity; leaked-password protection is unavailable on the current plan.
**Remaining verification:** Scope and work class H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement a modern password policy for:

- New account registration.
- Voluntary password changes.
- Password reset completion.
- Initial password creation where applicable.

Use current authoritative password-security guidance and actual Supabase Auth capabilities.

Proposed policy:

- Minimum 15 characters for password-only authentication.
- Minimum at least 8 characters where MFA is mandatory.
- Support at least 64 characters where the provider permits.
- Permit uppercase letters.
- Permit lowercase letters.
- Permit numbers.
- Permit special characters.
- Permit spaces and Unicode where supported.
- Reject common or compromised passwords where supported.
- Do not silently truncate passwords.
- Do not silently modify password input.
- Do not require arbitrary character-class combinations unless an applicable approved requirement specifically mandates them.
- Do not force periodic password changes without a security reason.

Reconcile any conflicting password requirements in the security document.

Document provider limitations, including any maximum byte-length restrictions.

Do not claim support for password lengths or characters that the authentication provider cannot safely process.

### Individual subrequirements

- `37.01` — Implement a modern password policy for:
- `37.02` — New account registration.
- `37.03` — Voluntary password changes.
- `37.04` — Password reset completion.
- `37.05` — Initial password creation where applicable.
- `37.06` — Use current authoritative password-security guidance and actual Supabase Auth capabilities.
- `37.07` — Proposed policy:
- `37.08` — Minimum 15 characters for password-only authentication.
- `37.09` — Minimum at least 8 characters where MFA is mandatory.
- `37.10` — Support at least 64 characters where the provider permits.
- `37.11` — Permit uppercase letters.
- `37.12` — Permit lowercase letters.
- `37.13` — Permit numbers.
- `37.14` — Permit special characters.
- `37.15` — Permit spaces and Unicode where supported.
- `37.16` — Reject common or compromised passwords where supported.
- `37.17` — Do not silently truncate passwords.
- `37.18` — Do not silently modify password input.
- `37.19` — Do not require arbitrary character-class combinations unless an applicable approved requirement specifically mandates them.
- `37.20` — Do not force periodic password changes without a security reason.
- `37.21` — Reconcile any conflicting password requirements in the security document.
- `37.22` — Document provider limitations, including any maximum byte-length restrictions.
- `37.23` — Do not claim support for password lengths or characters that the authentication provider cannot safely process.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-38"></a>
## Point 38. Backward-compatible password rollout

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Normal sign-in never applies prospective signup/reset validation; all3 exact existing credentials remain valid through encryption/retirement. Hosted weak/new-password and real recovery transitions remain isolated-identity acceptance, without resetting genuine accounts.
**Remaining verification:** Scope and work class H,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

The new password policy must apply prospectively.

Existing users with older passwords must remain able to authenticate through the existing normal sign-in workflow.

Do not apply signup password validation to existing login attempts.

Do not reject a correct existing password merely because it is shorter than the new minimum.

Before changing provider-level password settings:

- Inspect the exact Supabase Auth behavior.
- Determine whether the setting affects existing account sign-in.
- Determine whether it affects password changes.
- Determine whether it affects password reset.
- Determine whether it triggers session invalidation.
- Determine whether it affects automated demonstration authentication.

If backward compatibility cannot be established, stop that provider configuration change and request approval.

Do not experiment destructively against existing accounts.

### Individual subrequirements

- `38.01` — The new password policy must apply prospectively.
- `38.02` — Existing users with older passwords must remain able to authenticate through the existing normal sign-in workflow.
- `38.03` — Do not apply signup password validation to existing login attempts.
- `38.04` — Do not reject a correct existing password merely because it is shorter than the new minimum.
- `38.05` — Before changing provider-level password settings:
- `38.06` — Inspect the exact Supabase Auth behavior.
- `38.07` — Determine whether the setting affects existing account sign-in.
- `38.08` — Determine whether it affects password changes.
- `38.09` — Determine whether it affects password reset.
- `38.10` — Determine whether it triggers session invalidation.
- `38.11` — Determine whether it affects automated demonstration authentication.
- `38.12` — If backward compatibility cannot be established, stop that provider configuration change and request approval.
- `38.13` — Do not experiment destructively against existing accounts.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-39"></a>
## Point 39. Password interface quality

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** apps/web/src/components/auth/form-controls.tsx; lib/password-feedback.ts; registration/reset/security actions.
**Actual verification evidence:** continuation2/password-final/results.json:18 checks; account-security19; password-location36.

**Remaining implementation:** None within this point; separately scoped hosted/rollout controls remain open.
**Remaining verification:** None for the local/evaluation clauses accepted here; do not infer production or whole-blueprint certification.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Improve signup and password-change interfaces.

Provide:

- Clear password requirements.
- Password strength feedback.
- Show/hide password control.
- Password confirmation.
- Accessible error messages.
- Password manager compatibility.
- Correct autocomplete attributes.
- Paste support.
- Responsive presentation.
- Clear validation states.

Use a suitable strength-estimation approach.

Do not treat a decorative strength bar as the authoritative security policy.

Never transmit passwords to an unrelated third-party strength-checking service.

Do not log password values.

### Individual subrequirements

- `39.01` — Improve signup and password-change interfaces.
- `39.02` — Provide:
- `39.03` — Clear password requirements.
- `39.04` — Password strength feedback.
- `39.05` — Show/hide password control.
- `39.06` — Password confirmation.
- `39.07` — Accessible error messages.
- `39.08` — Password manager compatibility.
- `39.09` — Correct autocomplete attributes.
- `39.10` — Paste support.
- `39.11` — Responsive presentation.
- `39.12` — Clear validation states.
- `39.13` — Use a suitable strength-estimation approach.
- `39.14` — Do not treat a decorative strength bar as the authoritative security policy.
- `39.15` — Never transmit passwords to an unrelated third-party strength-checking service.
- `39.16` — Do not log password values.

**Subrequirement acceptance:** 39.01-39.16: consistent requirements, local advisory strength, show/hide, confirmation, accessible errors/states, paste/autocomplete/password-manager fields and5 responsive widths. No third-party strength request or password logging. Provider enforcement is independently open under37/38/82.


<a id="point-40"></a>
## Point 40. Password storage

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Supabase Auth remains responsible for password storage and hashing.

Do not implement a second application password database.

Do not store plaintext passwords in PostgreSQL business tables.

Do not store plaintext passwords in localStorage.

Do not store passwords in frontend configuration.

Do not implement custom password hashing unnecessarily.

Verify the provider's actual password-storage protections using authoritative documentation.

Do not claim that the application uses a particular hashing algorithm unless verified.

Preserve secure credential handling in local demonstration scripts.

### Individual subrequirements

- `40.01` — Supabase Auth remains responsible for password storage and hashing.
- `40.02` — Do not implement a second application password database.
- `40.03` — Do not store plaintext passwords in PostgreSQL business tables.
- `40.04` — Do not store plaintext passwords in localStorage.
- `40.05` — Do not store passwords in frontend configuration.
- `40.06` — Do not implement custom password hashing unnecessarily.
- `40.07` — Verify the provider's actual password-storage protections using authoritative documentation.
- `40.08` — Do not claim that the application uses a particular hashing algorithm unless verified.
- `40.09` — Preserve secure credential handling in local demonstration scripts.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-41"></a>
## Point 41. Login protection

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Generic failures and bounded local security actions exist. Actual provider login/reset/signup quotas, enumeration behavior and suspicious-event retention require dashboard/provider evidence; no competing password authority or permanent lockout was added.
**Remaining verification:** Scope and work class H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect and improve:

- Brute-force protection.
- Credential-stuffing resistance.
- Login request throttling.
- Password reset throttling.
- Registration throttling.
- Account enumeration resistance.
- Generic authentication failure messages.
- Suspicious authentication event logging.

Use existing Supabase Auth protections where available.

Do not create a conflicting second authentication authority.

Avoid permanent account lockouts that could be abused to deny service to legitimate users.

Ensure normal team authentication remains functional.

### Individual subrequirements

- `41.01` — Inspect and improve:
- `41.02` — Brute-force protection.
- `41.03` — Credential-stuffing resistance.
- `41.04` — Login request throttling.
- `41.05` — Password reset throttling.
- `41.06` — Registration throttling.
- `41.07` — Account enumeration resistance.
- `41.08` — Generic authentication failure messages.
- `41.09` — Suspicious authentication event logging.
- `41.10` — Use existing Supabase Auth protections where available.
- `41.11` — Do not create a conflicting second authentication authority.
- `41.12` — Avoid permanent account lockouts that could be abused to deny service to legitimate users.
- `41.13` — Ensure normal team authentication remains functional.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-42"></a>
## Point 42. CAPTCHA and bot protection

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** CAPTCHA/risk protection setup needs actual provider credentials/entitlement and an isolated acceptance configuration. No keys, paid provider or production test bypass were invented.
**Remaining verification:** Scope and work class H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Reconcile the security document's CAPTCHA requirements.

Inspect existing provider support for:

- CAPTCHA.
- Bot detection.
- Risk-based authentication protection.

Prefer targeted protection on abuse-prone public authentication operations.

Do not introduce CAPTCHA on every ordinary authenticated marketplace action.

Do not add a paid provider without approval.

Do not fabricate CAPTCHA keys.

If external configuration is required, provide the exact setup instructions and approval requirements.

Preserve existing automated testing through an appropriately isolated and authorized test configuration.

Never introduce a production CAPTCHA bypass.

### Individual subrequirements

- `42.01` — Reconcile the security document's CAPTCHA requirements.
- `42.02` — Inspect existing provider support for:
- `42.03` — CAPTCHA.
- `42.04` — Bot detection.
- `42.05` — Risk-based authentication protection.
- `42.06` — Prefer targeted protection on abuse-prone public authentication operations.
- `42.07` — Do not introduce CAPTCHA on every ordinary authenticated marketplace action.
- `42.08` — Do not add a paid provider without approval.
- `42.09` — Do not fabricate CAPTCHA keys.
- `42.10` — If external configuration is required, provide the exact setup instructions and approval requirements.
- `42.11` — Preserve existing automated testing through an appropriately isolated and authorized test configuration.
- `42.12` — Never introduce a production CAPTCHA bypass.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-43"></a>
## Point 43. MFA implementation

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Optional enrollment/QR/challenge/assurance/management/recovery guidance and server recent-AMR/conditionalAAL2 fixtures pass; actual3account factor inventories have0factors/AAL1. Real enrollment/AAL2/expired-reused-code/recovery acceptance requires an explicitly approved controlled identity; no genuine factor changed.
**Remaining verification:** Scope and work class B,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect actual Supabase Auth MFA capabilities.

Implement supported MFA enrollment and verification where compatible with the project architecture.

Prefer a controlled rollout:

- Optional MFA enrollment for existing ordinary accounts.
- Appropriate MFA support for sellers and organization owners.
- Stronger protection for privileged or administrative roles.
- Step-up authentication for sensitive actions where supported.

Include:

- Enrollment interface.
- Verification interface.
- Factor management.
- Appropriate recovery guidance.
- Error handling.
- Assurance-level validation where required.

Do not force all existing users to enroll immediately.

Do not make an existing administrator, seller or organization owner inaccessible.

Mandatory MFA enforcement requires a verified enrollment and recovery rollout.

Request lead approval before activating any enforcement that could lock existing accounts out.

Do not claim MFA is enforced when only enrollment is available.

### Individual subrequirements

- `43.01` — Inspect actual Supabase Auth MFA capabilities.
- `43.02` — Implement supported MFA enrollment and verification where compatible with the project architecture.
- `43.03` — Prefer a controlled rollout:
- `43.04` — Optional MFA enrollment for existing ordinary accounts.
- `43.05` — Appropriate MFA support for sellers and organization owners.
- `43.06` — Stronger protection for privileged or administrative roles.
- `43.07` — Step-up authentication for sensitive actions where supported.
- `43.08` — Include:
- `43.09` — Enrollment interface.
- `43.10` — Verification interface.
- `43.11` — Factor management.
- `43.12` — Appropriate recovery guidance.
- `43.13` — Error handling.
- `43.14` — Assurance-level validation where required.
- `43.15` — Do not force all existing users to enroll immediately.
- `43.16` — Do not make an existing administrator, seller or organization owner inaccessible.
- `43.17` — Mandatory MFA enforcement requires a verified enrollment and recovery rollout.
- `43.18` — Request lead approval before activating any enforcement that could lock existing accounts out.
- `43.19` — Do not claim MFA is enforced when only enrollment is available.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


**Continuation evidence update:** Optional TOTP enrollment/verification/factor management, server-validated recent-auth controls and recovery guidance are in source. Nineteen handler fixtures pass without genuine factor changes; provider end-to-end enrollment remains unverified.

<a id="point-44"></a>
## Point 44. Sensitive-action reauthentication

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Password/factor actions use recent provider authentication and assurance. Email/admin/financial step-up expansion needs a defined sensitive-route cohort and isolated authorization acceptance; routine listing edits must remain usable.
**Remaining verification:** Scope and work class B,R in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Identify genuinely sensitive actions.

Examples:

- Password changes.
- Email changes.
- MFA factor changes.
- Sensitive account settings.
- Privileged administrative operations.
- High-risk financial or identity operations where supported.

Implement appropriate recent-authentication or step-up verification.

Preserve normal low-risk marketplace browsing and routine CRUD operations.

Do not request a password again for every ordinary listing edit.

Use actual provider-supported mechanisms.

Do not implement an insecure custom password-verification endpoint.

### Individual subrequirements

- `44.01` — Identify genuinely sensitive actions.
- `44.02` — Examples:
- `44.03` — Password changes.
- `44.04` — Email changes.
- `44.05` — MFA factor changes.
- `44.06` — Sensitive account settings.
- `44.07` — Privileged administrative operations.
- `44.08` — High-risk financial or identity operations where supported.
- `44.09` — Implement appropriate recent-authentication or step-up verification.
- `44.10` — Preserve normal low-risk marketplace browsing and routine CRUD operations.
- `44.11` — Do not request a password again for every ordinary listing edit.
- `44.12` — Use actual provider-supported mechanisms.
- `44.13` — Do not implement an insecure custom password-verification endpoint.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


**Continuation evidence update:** Same-origin server security handler verifies Supabase identity/claims and recent AMR; fresh MFA required when enrolled. Nineteen fixtures cover stale/missing/foreign factors and CSRF. Ordinary CRUD authorization is unchanged. Full sensitive-operation inventory remains.

<a id="point-45"></a>
## Point 45. Secure session architecture

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** The isolated BFF now implements server-held sessions, PKCE, refresh ownership, CSRF and fixed-origin forwarding. Global consumer migration/durable distributed storage/HTTPS deployment are not approved; current working browser auth is preserved.
**Remaining verification:** Scope and work class R,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

The previous security review reported JavaScript-readable authentication cookies.

Inspect the current Next.js and Supabase SSR authentication architecture.

Determine:

- Which cookies contain authentication material.
- Which cookies are accessible to JavaScript.
- Which cookies are HttpOnly.
- Which cookies use Secure.
- SameSite configuration.
- Cookie scope.
- Session refresh behavior.
- Browser authentication dependencies.
- OAuth callback behavior.
- Existing API bearer-token flow.

Do not simply mark existing Supabase cookies HttpOnly if the current browser SDK requires access to them.

That could break authentication and session refresh.

Evaluate a supported server-managed session or Backend-for-Frontend architecture where necessary to satisfy the security blueprint.

The browser should not receive unnecessary access to refresh tokens or server-only credentials.

Preserve:

- Google OAuth.
- Email/password authentication.
- Existing sessions where compatible.
- Auth callback.
- Token refresh.
- ASP.NET JWT validation.
- Existing account synchronization.
- Existing authorized local testing workflows.

If satisfying the HttpOnly requirement requires a significant authentication architecture migration, prepare the proposed architecture and obtain lead approval before activating it.

### Individual subrequirements

- `45.01` — The previous security review reported JavaScript-readable authentication cookies.
- `45.02` — Inspect the current Next.js and Supabase SSR authentication architecture.
- `45.03` — Determine:
- `45.04` — Which cookies contain authentication material.
- `45.05` — Which cookies are accessible to JavaScript.
- `45.06` — Which cookies are HttpOnly.
- `45.07` — Which cookies use Secure.
- `45.08` — SameSite configuration.
- `45.09` — Cookie scope.
- `45.10` — Session refresh behavior.
- `45.11` — Browser authentication dependencies.
- `45.12` — OAuth callback behavior.
- `45.13` — Existing API bearer-token flow.
- `45.14` — Do not simply mark existing Supabase cookies HttpOnly if the current browser SDK requires access to them.
- `45.15` — That could break authentication and session refresh.
- `45.16` — Evaluate a supported server-managed session or Backend-for-Frontend architecture where necessary to satisfy the security blueprint.
- `45.17` — The browser should not receive unnecessary access to refresh tokens or server-only credentials.
- `45.18` — Preserve:
- `45.19` — Google OAuth.
- `45.20` — Email/password authentication.
- `45.21` — Existing sessions where compatible.
- `45.22` — Auth callback.
- `45.23` — Token refresh.
- `45.24` — ASP.NET JWT validation.
- `45.25` — Existing account synchronization.
- `45.26` — Existing authorized local testing workflows.
- `45.27` — If satisfying the HttpOnly requirement requires a significant authentication architecture migration, prepare the proposed architecture and obtain lead approval before activating it.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-46"></a>
## Point 46. Cookie protection

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Pilot cookies are opaque/HttpOnly/Lax; local HTTP is an explicit loopback exception. Current application SDK cookies cannot become HttpOnly until all bearer, refresh, media and upload consumers migrate and production Secure behavior is accepted.
**Remaining verification:** Scope and work class R,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

For applicable cookies, enforce appropriate:

- HttpOnly.
- Secure in HTTPS production.
- SameSite.
- Narrow domain scope.
- Narrow path scope where compatible.
- Appropriate expiration.
- Session rotation.

Do not enable a production-only Secure requirement in a way that breaks legitimate localhost development.

Do not weaken production cookie protections merely to support local testing.

Use environment-appropriate configuration.

### Individual subrequirements

- `46.01` — For applicable cookies, enforce appropriate:
- `46.02` — HttpOnly.
- `46.03` — Secure in HTTPS production.
- `46.04` — SameSite.
- `46.05` — Narrow domain scope.
- `46.06` — Narrow path scope where compatible.
- `46.07` — Appropriate expiration.
- `46.08` — Session rotation.
- `46.09` — Do not enable a production-only Secure requirement in a way that breaks legitimate localhost development.
- `46.10` — Do not weaken production cookie protections merely to support local testing.
- `46.11` — Use environment-appropriate configuration.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-47"></a>
## Point 47. CSRF protection

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Existing cookie-security actions and isolated BFF mutations reject foreign Origin/fetch metadata. A future global cookie transport needs the same checks on every migrated mutation, including upload/payment adapters; bearer-only API CORS is not CSRF enforcement.
**Remaining verification:** Scope and work class A,R in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

If introducing cookie-authenticated state-changing application endpoints, explicitly implement appropriate CSRF defenses.

Evaluate:

- Origin validation.
- SameSite cookie behavior.
- CSRF tokens where required.
- Fetch metadata where appropriate.
- Safe HTTP method semantics.

Do not rely solely on CORS as CSRF protection.

Preserve existing bearer-token security where applicable.

Test legitimate requests and rejected cross-origin mutation attempts.

### Individual subrequirements

- `47.01` — If introducing cookie-authenticated state-changing application endpoints, explicitly implement appropriate CSRF defenses.
- `47.02` — Evaluate:
- `47.03` — Origin validation.
- `47.04` — SameSite cookie behavior.
- `47.05` — CSRF tokens where required.
- `47.06` — Fetch metadata where appropriate.
- `47.07` — Safe HTTP method semantics.
- `47.08` — Do not rely solely on CORS as CSRF protection.
- `47.09` — Preserve existing bearer-token security where applicable.
- `47.10` — Test legitimate requests and rejected cross-origin mutation attempts.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-48"></a>
## Point 48. Session revocation and logout

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Current-session logout and isolated expiry/revocation/outage/other-device decisions pass. Immediate live JWT rejection awaits exact least-privilege SQL, provider-timeout review and an approved sensitive-route pilot; no global sessions were invalidated.
**Remaining verification:** Scope and work class R,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect existing logout and token revocation behavior.

Verify:

- Local logout.
- Provider session termination.
- Refresh-token invalidation.
- Access-token expiration.
- Revocation propagation.
- Account switching.
- Multi-tab behavior.
- Cached private-data removal.

Determine whether an already issued JWT remains valid until expiry.

Do not claim immediate API session revocation unless it is actually enforced.

Where the blueprint requires immediate revocation, evaluate a supported server-side revocation mechanism with appropriate bounded caching and security checks.

Do not perform a remote authentication-provider request for every API operation without evaluating the resulting latency and reliability impact.

Do not invalidate every existing session without approval.

### Individual subrequirements

- `48.01` — Inspect existing logout and token revocation behavior.
- `48.02` — Verify:
- `48.03` — Local logout.
- `48.04` — Provider session termination.
- `48.05` — Refresh-token invalidation.
- `48.06` — Access-token expiration.
- `48.07` — Revocation propagation.
- `48.08` — Account switching.
- `48.09` — Multi-tab behavior.
- `48.10` — Cached private-data removal.
- `48.11` — Determine whether an already issued JWT remains valid until expiry.
- `48.12` — Do not claim immediate API session revocation unless it is actually enforced.
- `48.13` — Where the blueprint requires immediate revocation, evaluate a supported server-side revocation mechanism with appropriate bounded caching and security checks.
- `48.14` — Do not perform a remote authentication-provider request for every API operation without evaluating the resulting latency and reliability impact.
- `48.15` — Do not invalidate every existing session without approval.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-49"></a>
## Point 49. JWT security

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md; SESSION_AND_TOKEN_SECURITY.md; BFF_AND_SESSION_MIGRATION_DESIGN.md; SupabaseJwtPolicy.cs; auth/security/route.ts.
**Actual verification evidence:** account-security-policy19; bff-session-prototype20; JWT14; continuation-security-final/results.json19; storage-auth-readonly15. External filenames are under the approved verification directory.

**Remaining implementation:** Fourteen actual JWT-policy fixtures include trusted key rotation, algorithms, issuer/audience/expiry/nbf/skew. A genuine hosted signing-key rotation was not initiated; preserve provider/framework refresh behavior and do not claim a production rotation drill.
**Remaining verification:** Scope and work class H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Verify complete JWT validation.

Include:

- Signature.
- Trusted issuer.
- Expected audience.
- Expiration.
- Not-before validation where applicable.
- Approved algorithms.
- Trusted signing keys.
- JWKS retrieval.
- Signing-key rotation.
- Appropriate clock skew.
- Valid user identifiers.

Reject malformed or unauthorized tokens.

Do not accept unsigned tokens.

Do not trust client-supplied role or ownership fields without authoritative verification.

Use safe bounded JWKS caching consistent with the authentication framework.

### Individual subrequirements

- `49.01` — Verify complete JWT validation.
- `49.02` — Include:
- `49.03` — Signature.
- `49.04` — Trusted issuer.
- `49.05` — Expected audience.
- `49.06` — Expiration.
- `49.07` — Not-before validation where applicable.
- `49.08` — Approved algorithms.
- `49.09` — Trusted signing keys.
- `49.10` — JWKS retrieval.
- `49.11` — Signing-key rotation.
- `49.12` — Appropriate clock skew.
- `49.13` — Valid user identifiers.
- `49.14` — Reject malformed or unauthorized tokens.
- `49.15` — Do not accept unsigned tokens.
- `49.16` — Do not trust client-supplied role or ownership fields without authoritative verification.
- `49.17` — Use safe bounded JWKS caching consistent with the authentication framework.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-50"></a>
## Point 50. Complete endpoint inventory

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Effective inventory now includes the two status reads, declared input shapes and body limits. Generic existing ownership/validation fields still require handler-level reconciliation before claiming every endpoint's authenticated security verification.
**Remaining verification:** Scope and work class A in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inventory every application API endpoint.

For each endpoint, record:

- HTTP method.
- Route.
- Marketplace.
- Authentication requirement.
- Authorization requirement.
- Ownership requirement.
- Input validation.
- Request-size limit.
- Rate-limit policy.
- Sensitive data classification.
- Database operation.
- Cache eligibility.
- Existing tests.
- Final security verification.

Include public, private, administrative, analytical, storage and payment endpoints.

Do not verify only the major marketplace workflows.

### Individual subrequirements

- `50.01` — Inventory every application API endpoint.
- `50.02` — For each endpoint, record:
- `50.03` — HTTP method.
- `50.04` — Route.
- `50.05` — Marketplace.
- `50.06` — Authentication requirement.
- `50.07` — Authorization requirement.
- `50.08` — Ownership requirement.
- `50.09` — Input validation.
- `50.10` — Request-size limit.
- `50.11` — Rate-limit policy.
- `50.12` — Sensitive data classification.
- `50.13` — Database operation.
- `50.14` — Cache eligibility.
- `50.15` — Existing tests.
- `50.16` — Final security verification.
- `50.17` — Include public, private, administrative, analytical, storage and payment endpoints.
- `50.18` — Do not verify only the major marketplace workflows.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-51"></a>
## Point 51. Authorization and access control

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Anonymous rejection and available owner/foreign-role reads are tested. Admin/contributor and every stateful IDOR/mass-assignment branch need an approved isolated multi-role population; metadata/hidden buttons are not authorization proof.
**Remaining verification:** Scope and work class A,B,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Verify complete server-side authorization.

Test:

- Anonymous access.
- Authenticated ordinary buyers.
- Authorized sellers.
- Unauthorized seller attempts.
- Community RELAY owners.
- FORGE publishers.
- FORGE solvers.
- HAVEN organization owners.
- Contributors.
- Administrators.
- Cross-account access.

Prevent:

- IDOR.
- Broken object-level authorization.
- Broken function-level authorization.
- Privilege escalation.
- Mass assignment.
- Unauthorized record modification.
- Unauthorized analytical access.

Do not rely on hidden buttons or frontend navigation restrictions as security controls.

### Individual subrequirements

- `51.01` — Verify complete server-side authorization.
- `51.02` — Test:
- `51.03` — Anonymous access.
- `51.04` — Authenticated ordinary buyers.
- `51.05` — Authorized sellers.
- `51.06` — Unauthorized seller attempts.
- `51.07` — Community RELAY owners.
- `51.08` — FORGE publishers.
- `51.09` — FORGE solvers.
- `51.10` — HAVEN organization owners.
- `51.11` — Contributors.
- `51.12` — Administrators.
- `51.13` — Cross-account access.
- `51.14` — Prevent:
- `51.15` — IDOR.
- `51.16` — Broken object-level authorization.
- `51.17` — Broken function-level authorization.
- `51.18` — Privilege escalation.
- `51.19` — Mass assignment.
- `51.20` — Unauthorized record modification.
- `51.21` — Unauthorized analytical access.
- `51.22` — Do not rely on hidden buttons or frontend navigation restrictions as security controls.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-52"></a>
## Point 52. Input validation

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Typed geography/price/quantity/skill/need and security-body fixtures pass; the new status read rejects all query filters. Whole-endpoint per-field malformed/payment-state acceptance remains incomplete outside isolated fixtures.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Audit all user-controlled input.

Include:

- Route parameters.
- Query parameters.
- JSON bodies.
- Form data.
- File metadata.
- Search terms.
- Geographic identifiers.
- Product attributes.
- Prices.
- Quantities.
- Dates.
- Currency values.
- Skill identifiers.
- Resource requirements.
- Payment references.

Validate types, ranges, lengths, formats and allowed values.

Preserve typed attribute validation.

Reject invalid input before expensive processing where appropriate.

Do not silently accept malformed values.

### Individual subrequirements

- `52.01` — Audit all user-controlled input.
- `52.02` — Include:
- `52.03` — Route parameters.
- `52.04` — Query parameters.
- `52.05` — JSON bodies.
- `52.06` — Form data.
- `52.07` — File metadata.
- `52.08` — Search terms.
- `52.09` — Geographic identifiers.
- `52.10` — Product attributes.
- `52.11` — Prices.
- `52.12` — Quantities.
- `52.13` — Dates.
- `52.14` — Currency values.
- `52.15` — Skill identifiers.
- `52.16` — Resource requirements.
- `52.17` — Payment references.
- `52.18` — Validate types, ranges, lengths, formats and allowed values.
- `52.19` — Preserve typed attribute validation.
- `52.20` — Reject invalid input before expensive processing where appropriate.
- `52.21` — Do not silently accept malformed values.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-53"></a>
## Point 53. Injection prevention

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Existing parameterized SQL, fixed sort identifiers, safe rendering/file rules and CSP remain. Full spreadsheet-formula, rich-text, path/SSRF and parser corpus coverage across every import/export/upload family requires isolated fixtures; no marketplace descriptions were rewritten.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Verify protection against:

- SQL injection.
- Cross-site scripting.
- Command injection.
- Path traversal.
- Unsafe dynamic query construction.
- Unsafe HTML rendering.
- Spreadsheet formula injection in exports.
- Unsafe file parsing.
- Server-side request forgery where applicable.

Use parameterized SQL.

Allowlist dynamic sorting and filtering identifiers.

Do not concatenate untrusted input into SQL commands.

Do not introduce unsafe HTML rendering for marketplace descriptions.

Preserve legitimate rich text only through an appropriately sanitized rendering pipeline.

### Individual subrequirements

- `53.01` — Verify protection against:
- `53.02` — SQL injection.
- `53.03` — Cross-site scripting.
- `53.04` — Command injection.
- `53.05` — Path traversal.
- `53.06` — Unsafe dynamic query construction.
- `53.07` — Unsafe HTML rendering.
- `53.08` — Spreadsheet formula injection in exports.
- `53.09` — Unsafe file parsing.
- `53.10` — Server-side request forgery where applicable.
- `53.11` — Use parameterized SQL.
- `53.12` — Allowlist dynamic sorting and filtering identifiers.
- `53.13` — Do not concatenate untrusted input into SQL commands.
- `53.14` — Do not introduce unsafe HTML rendering for marketplace descriptions.
- `53.15` — Preserve legitimate rich text only through an appropriately sanitized rendering pipeline.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-54"></a>
## Point 54. Global and endpoint-specific rate limiting

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Global/authenticated/analytical/workspace/security budgets are verified locally. Production trusted-proxy topology, provider Auth quotas and distributed multi-replica quotas are not configured by a per-process limiter; webhook reliability must remain separate.
**Remaining verification:** Scope and work class H,R in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect existing ASP.NET Core rate-limiting configuration.

Implement a reasonable baseline for applicable API traffic.

Use differentiated policies for:

- Public discovery.
- Search.
- Authentication-related operations.
- Password reset.
- File uploads.
- Analytical endpoints.
- Business mutations.
- Payment operations.
- Administrative operations.

Prefer authenticated identity-based partitioning where appropriate.

Use trusted proxy configuration for network-based partitioning.

Do not trust arbitrary forwarded IP headers.

Avoid blocking legitimate marketplace browsing or analytical dashboard loading.

Preserve provider webhook reliability.

Return appropriate HTTP 429 responses and retry information where supported.

Do not use a single overly restrictive rate limit for every endpoint.

### Individual subrequirements

- `54.01` — Inspect existing ASP.NET Core rate-limiting configuration.
- `54.02` — Implement a reasonable baseline for applicable API traffic.
- `54.03` — Use differentiated policies for:
- `54.04` — Public discovery.
- `54.05` — Search.
- `54.06` — Authentication-related operations.
- `54.07` — Password reset.
- `54.08` — File uploads.
- `54.09` — Analytical endpoints.
- `54.10` — Business mutations.
- `54.11` — Payment operations.
- `54.12` — Administrative operations.
- `54.13` — Prefer authenticated identity-based partitioning where appropriate.
- `54.14` — Use trusted proxy configuration for network-based partitioning.
- `54.15` — Do not trust arbitrary forwarded IP headers.
- `54.16` — Avoid blocking legitimate marketplace browsing or analytical dashboard loading.
- `54.17` — Preserve provider webhook reliability.
- `54.18` — Return appropriate HTTP 429 responses and retry information where supported.
- `54.19` — Do not use a single overly restrictive rate limit for every endpoint.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-55"></a>
## Point 55. Request and response protection

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Host8MiB/JSON32, family limits, generic Auth errors/cancellation and private response bounds remain. Full production fault/overexposure coverage for every legacy handler and provider response is not certified by a few safe errors.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Verify:

- Request body limits.
- Upload limits.
- JSON depth limits where applicable.
- Supported content types.
- Bounded query parameters.
- Safe error responses.
- Cancellation handling.
- Appropriate request timeouts.
- Safe response serialization.
- Prevention of excessive data exposure.

Do not expose:

- Stack traces in production.
- Connection strings.
- Database credentials.
- Internal secrets.
- Authentication tokens.
- Sensitive provider responses.
- Private internal identifiers unnecessarily.

Use appropriate structured error responses.

### Individual subrequirements

- `55.01` — Verify:
- `55.02` — Request body limits.
- `55.03` — Upload limits.
- `55.04` — JSON depth limits where applicable.
- `55.05` — Supported content types.
- `55.06` — Bounded query parameters.
- `55.07` — Safe error responses.
- `55.08` — Cancellation handling.
- `55.09` — Appropriate request timeouts.
- `55.10` — Safe response serialization.
- `55.11` — Prevention of excessive data exposure.
- `55.12` — Do not expose:
- `55.13` — Stack traces in production.
- `55.14` — Connection strings.
- `55.15` — Database credentials.
- `55.16` — Internal secrets.
- `55.17` — Authentication tokens.
- `55.18` — Sensitive provider responses.
- `55.19` — Private internal identifiers unnecessarily.
- `55.20` — Use appropriate structured error responses.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-56"></a>
## Point 56. CORS

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Exact configured HTTPS origins and localhost exceptions are source/fixture verified. Actual deployed-origin preflight/Google/payment browser acceptance requires final hosted URLs; no wildcard credentialed origin was introduced.
**Remaining verification:** Scope and work class H,B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Audit actual CORS policies.

Restrict allowed origins to authorized application origins.

Preserve required localhost development origins.

Do not combine wildcard origins with credentialed access.

Do not allow arbitrary production origins.

Verify allowed methods and headers.

Do not treat CORS as a substitute for authentication or authorization.

### Individual subrequirements

- `56.01` — Audit actual CORS policies.
- `56.02` — Restrict allowed origins to authorized application origins.
- `56.03` — Preserve required localhost development origins.
- `56.04` — Do not combine wildcard origins with credentialed access.
- `56.05` — Do not allow arbitrary production origins.
- `56.06` — Verify allowed methods and headers.
- `56.07` — Do not treat CORS as a substitute for authentication or authorization.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-57"></a>
## Point 57. Content Security Policy

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Enforced production nonce scripts pass sampled pages/client navigation. Interactive Google and genuine Sandbox-return browser coverage remain unperformed; dynamic HTML is private/no-store, with legitimate React chart styles separately qualified.
**Remaining verification:** Scope and work class B,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement a suitable Content Security Policy.

First inventory actual resource requirements:

- Application scripts.
- Next.js runtime.
- Styles.
- Images.
- Fonts.
- Supabase Auth.
- Supabase Storage.
- Existing API origin.
- Safepay integration.
- Existing OAuth flows.
- Charting components.
- Approved external resources.

Begin with a report-only policy where appropriate.

Inspect violations.

Then enforce a tested policy.

Use appropriate nonces, hashes or framework-compatible mechanisms where feasible.

Avoid unnecessarily broad wildcard permissions.

Do not break production builds, chart rendering, image delivery or OAuth.

Do not claim a strict CSP while leaving unjustified unsafe script execution enabled.

Account for any legitimate performance impact of dynamic nonce-based rendering.

### Individual subrequirements

- `57.01` — Implement a suitable Content Security Policy.
- `57.02` — First inventory actual resource requirements:
- `57.03` — Application scripts.
- `57.04` — Next.js runtime.
- `57.05` — Styles.
- `57.06` — Images.
- `57.07` — Fonts.
- `57.08` — Supabase Auth.
- `57.09` — Supabase Storage.
- `57.10` — Existing API origin.
- `57.11` — Safepay integration.
- `57.12` — Existing OAuth flows.
- `57.13` — Charting components.
- `57.14` — Approved external resources.
- `57.15` — Begin with a report-only policy where appropriate.
- `57.16` — Inspect violations.
- `57.17` — Then enforce a tested policy.
- `57.18` — Use appropriate nonces, hashes or framework-compatible mechanisms where feasible.
- `57.19` — Avoid unnecessarily broad wildcard permissions.
- `57.20` — Do not break production builds, chart rendering, image delivery or OAuth.
- `57.21` — Do not claim a strict CSP while leaving unjustified unsafe script execution enabled.
- `57.22` — Account for any legitimate performance impact of dynamic nonce-based rendering.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-58"></a>
## Point 58. Additional security headers

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Actual local production headers/framing are verified. Domain-owned HTTPS/HSTS and popup/payment compatibility at final hosting origins need hosted acceptance; no HSTS preload/includeSubDomains was enabled blindly.
**Remaining verification:** Scope and work class B,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement and verify appropriate:

- Strict-Transport-Security for verified HTTPS production.
- X-Content-Type-Options.
- Referrer-Policy.
- Permissions-Policy.
- CSP frame-ancestors.
- Clickjacking protection.
- Appropriate cross-origin isolation or resource policies where compatible.
- Cache-Control for sensitive responses.

Do not enable HSTS on inappropriate development hosts.

Do not enable preload or includeSubDomains without verifying domain ownership and HTTPS readiness.

Do not introduce cross-origin policies that break required authentication popups or payment flows.

Verify actual HTTP response headers.

### Individual subrequirements

- `58.01` — Implement and verify appropriate:
- `58.02` — Strict-Transport-Security for verified HTTPS production.
- `58.03` — X-Content-Type-Options.
- `58.04` — Referrer-Policy.
- `58.05` — Permissions-Policy.
- `58.06` — CSP frame-ancestors.
- `58.07` — Clickjacking protection.
- `58.08` — Appropriate cross-origin isolation or resource policies where compatible.
- `58.09` — Cache-Control for sensitive responses.
- `58.10` — Do not enable HSTS on inappropriate development hosts.
- `58.11` — Do not enable preload or includeSubDomains without verifying domain ownership and HTTPS readiness.
- `58.12` — Do not introduce cross-origin policies that break required authentication popups or payment flows.
- `58.13` — Verify actual HTTP response headers.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-59"></a>
## Point 59. HTTPS and transport security

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/API_ENDPOINT_INVENTORY.csv; ApiRequestProtection.cs; security-headers.ts; proxy.ts.
**Actual verification evidence:** 488 runtime endpoints; 431 protected-route anonymous401 checks; RequestProtection34; production CSP7 pages/client navigation and account security19. External filenames are under the approved verification directory.

**Remaining implementation:** Configuration 01 activates local VerifyFull with the verified official CA; chain/hostname positive and negative checks pass. Observed pooler-to-PostgreSQL ssl=false and hosted/frontend/API/Python deployment transport remain open; see docs/security/CONFIGURATION_01_DATABASE_TLS.md.
**Remaining verification:** Scope and work class H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Preserve:

- HTTPS production requirements.
- TLS database connections.
- Secure API-to-analytics communication in deployed environments.
- Appropriate certificate validation.
- Secure payment-provider communication.

Inspect actual deployment configuration.

Distinguish:

- Localhost development HTTP.
- Browser-to-frontend HTTPS.
- Frontend-to-API HTTPS.
- API-to-database TLS.
- Pooler-to-database transport.
- API-to-Python communication.

Do not claim that every network segment is encrypted without evidence.

Do not disable TLS validation to resolve connectivity issues.

### Individual subrequirements

- `59.01` — Preserve:
- `59.02` — HTTPS production requirements.
- `59.03` — TLS database connections.
- `59.04` — Secure API-to-analytics communication in deployed environments.
- `59.05` — Appropriate certificate validation.
- `59.06` — Secure payment-provider communication.
- `59.07` — Inspect actual deployment configuration.
- `59.08` — Distinguish:
- `59.09` — Localhost development HTTP.
- `59.10` — Browser-to-frontend HTTPS.
- `59.11` — Frontend-to-API HTTPS.
- `59.12` — API-to-database TLS.
- `59.13` — Pooler-to-database transport.
- `59.14` — API-to-Python communication.
- `59.15` — Do not claim that every network segment is encrypted without evidence.
- `59.16` — Do not disable TLS validation to resolve connectivity issues.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-60"></a>
## Point 60. Complete upload audit

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/FILE_AND_STORAGE_SECURITY.md; UploadMalwareScanner.cs; SellerDocumentVerifier.cs.
**Actual verification evidence:** UploadScanning17 emulator/protocol/limits; TaskExecution private Storage14; storage-auth-readonly15; media bytes unchanged. External filenames are under the approved verification directory.

**Remaining implementation:** Every known upload family is listed with actual ownership, MIME/signature/size/count differences. Real clean/rejected/oversize/dimension/private-release cases across all families require an installed engine and isolated objects; direct public shop uploads are not quarantined by association-only scans.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect all upload operations.

Include:

- Product images.
- Resale images.
- Shop logos.
- Organization logos.
- Profile avatars.
- FORGE attachments.
- HAVEN supporting documents.
- CSV imports.
- Other supported files.

Verify:

- Authentication.
- Ownership.
- Allowed extensions.
- Actual MIME type.
- File signatures.
- File size.
- File count.
- Image dimensions.
- Safe filenames.
- Storage paths.
- Content validation.
- Authorized delivery.

Do not trust client-provided MIME types alone.

### Individual subrequirements

- `60.01` — Inspect all upload operations.
- `60.02` — Include:
- `60.03` — Product images.
- `60.04` — Resale images.
- `60.05` — Shop logos.
- `60.06` — Organization logos.
- `60.07` — Profile avatars.
- `60.08` — FORGE attachments.
- `60.09` — HAVEN supporting documents.
- `60.10` — CSV imports.
- `60.11` — Other supported files.
- `60.12` — Verify:
- `60.13` — Authentication.
- `60.14` — Ownership.
- `60.15` — Allowed extensions.
- `60.16` — Actual MIME type.
- `60.17` — File signatures.
- `60.18` — File size.
- `60.19` — File count.
- `60.20` — Image dimensions.
- `60.21` — Safe filenames.
- `60.22` — Storage paths.
- `60.23` — Content validation.
- `60.24` — Authorized delivery.
- `60.25` — Do not trust client-provided MIME types alone.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-61"></a>
## Point 61. Malware scanning

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/FILE_AND_STORAGE_SECURITY.md; UploadMalwareScanner.cs; SellerDocumentVerifier.cs.
**Actual verification evidence:** UploadScanning17 emulator/protocol/limits; TaskExecution private Storage14; storage-auth-readonly15; media bytes unchanged. External filenames are under the approved verification directory.

**Remaining implementation:** Real clamd adapter and emulator failure tests exist; no engine/signature/EICAR result is fabricated. Actual maintained engine capacity, clean/EICAR/stale/outage tests and public-shop quarantine/release remain gated.
**Remaining verification:** Scope and work class H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

The previous security review explicitly identified malware scanning as unavailable.

Implement a defensible file-scanning architecture compatible with the project.

Evaluate:

- Existing hosting capabilities.
- Local scanner availability.
- ClamAV or another appropriate maintained scanner.
- Resource requirements.
- Scanner update requirements.
- Deployment constraints.
- Quarantine workflow.
- Scan timeout behavior.
- Scanner failure behavior.

Prefer an architecture that prevents unscanned high-risk uploads from being released as trusted files.

Where feasible:

1. Receive the authorized upload.
2. Validate file type and size.
3. Place the file in a restricted quarantine state.
4. Scan the file.
5. Release it only after a successful clean result.
6. Reject or quarantine suspicious files.
7. Record an appropriate security event.

Do not mark files as clean when the scanner is unavailable.

Do not implement a fake malware-scanning function that always returns success.

Do not upload private user files to public malware-analysis services without explicit authorization and appropriate privacy safeguards.

### Individual subrequirements

- `61.01` — The previous security review explicitly identified malware scanning as unavailable.
- `61.02` — Implement a defensible file-scanning architecture compatible with the project.
- `61.03` — Evaluate:
- `61.04` — Existing hosting capabilities.
- `61.05` — Local scanner availability.
- `61.06` — ClamAV or another appropriate maintained scanner.
- `61.07` — Resource requirements.
- `61.08` — Scanner update requirements.
- `61.09` — Deployment constraints.
- `61.10` — Quarantine workflow.
- `61.11` — Scan timeout behavior.
- `61.12` — Scanner failure behavior.
- `61.13` — Prefer an architecture that prevents unscanned high-risk uploads from being released as trusted files.
- `61.14` — Where feasible:
- `61.15` — 1. Receive the authorized upload.
- `61.16` — 2. Validate file type and size.
- `61.17` — 3. Place the file in a restricted quarantine state.
- `61.18` — 4. Scan the file.
- `61.19` — 5. Release it only after a successful clean result.
- `61.20` — 6. Reject or quarantine suspicious files.
- `61.21` — 7. Record an appropriate security event.
- `61.22` — Do not mark files as clean when the scanner is unavailable.
- `61.23` — Do not implement a fake malware-scanning function that always returns success.
- `61.24` — Do not upload private user files to public malware-analysis services without explicit authorization and appropriate privacy safeguards.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-62"></a>
## Point 62. Malware-scanning deployment gate

**Current implementation status:** BLOCKED — APPROVAL REQUIRED.
**Final acceptance status:** BLOCKED — APPROVAL REQUIRED.

**Actual source evidence:** docs/security/FILE_AND_STORAGE_SECURITY.md; UploadMalwareScanner.cs; SellerDocumentVerifier.cs.
**Actual verification evidence:** UploadScanning17 emulator/protocol/limits; TaskExecution private Storage14; storage-auth-readonly15; media bytes unchanged. External filenames are under the approved verification directory.

**Remaining implementation:** No actual ClamAV engine/signatures, genuine malware test, durable quarantine or complete direct shop-upload interception. Existing objects were not relabelled safe.
**Remaining verification:** No actual ClamAV engine/signatures, genuine malware test, durable quarantine or complete direct shop-upload interception. Existing objects were not relabelled safe.
**Approval / external dependencies:** Separate project-lead approval before infrastructure/provider/schema activation.

### Original requirement (verbatim)

If actual malware scanning requires:

- A new paid service.
- A separate infrastructure component.
- Additional deployment memory.
- New storage policies.
- A database migration.
- External provider credentials.

Prepare the implementation proposal and request approval.

Implement and test safely available parts without misrepresenting production readiness.

Preserve existing valid stored files.

Do not delete or quarantine all existing showcase assets automatically.

Use a harmless standard test artifact such as EICAR in an isolated authorized test environment where supported.

Never introduce real malware.

### Individual subrequirements

- `62.01` — If actual malware scanning requires:
- `62.02` — A new paid service.
- `62.03` — A separate infrastructure component.
- `62.04` — Additional deployment memory.
- `62.05` — New storage policies.
- `62.06` — A database migration.
- `62.07` — External provider credentials.
- `62.08` — Prepare the implementation proposal and request approval.
- `62.09` — Implement and test safely available parts without misrepresenting production readiness.
- `62.10` — Preserve existing valid stored files.
- `62.11` — Do not delete or quarantine all existing showcase assets automatically.
- `62.12` — Use a harmless standard test artifact such as EICAR in an isolated authorized test environment where supported.
- `62.13` — Never introduce real malware.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-63"></a>
## Point 63. Storage security

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/FILE_AND_STORAGE_SECURITY.md; UploadMalwareScanner.cs; SellerDocumentVerifier.cs.
**Actual verification evidence:** UploadScanning17 emulator/protocol/limits; TaskExecution private Storage14; storage-auth-readonly15; media bytes unchanged. External filenames are under the approved verification directory.

**Remaining implementation:** Live private Storage denial, owner reads/signing/expiry and BFF private document delivery pass. Genuine upload/delete/path replay and all-family release tests need isolated objects; current public shop assets remain intentionally public and unchanged.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Verify:

- Private storage where required.
- Correct storage object ownership.
- Authorized upload.
- Authorized download.
- Authorized deletion.
- Safe signed URL lifetime.
- Safe image proxy behavior.
- Prevention of path traversal.
- Prevention of unauthorized object enumeration.
- Appropriate content-disposition behavior.
- Safe public delivery of intentionally public assets.

Do not make protected buckets public to improve image-loading performance.

Do not expose storage service credentials to the browser.

### Individual subrequirements

- `63.01` — Verify:
- `63.02` — Private storage where required.
- `63.03` — Correct storage object ownership.
- `63.04` — Authorized upload.
- `63.05` — Authorized download.
- `63.06` — Authorized deletion.
- `63.07` — Safe signed URL lifetime.
- `63.08` — Safe image proxy behavior.
- `63.09` — Prevention of path traversal.
- `63.10` — Prevention of unauthorized object enumeration.
- `63.11` — Appropriate content-disposition behavior.
- `63.12` — Safe public delivery of intentionally public assets.
- `63.13` — Do not make protected buckets public to improve image-loading performance.
- `63.14` — Do not expose storage service credentials to the browser.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-64"></a>
## Point 64. Python analytics service security

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** services/analytics/src/access.py; main.py; result_cache.py; apps/api/AnalyticsContextHandler.cs.
**Actual verification evidence:** 415 Python tests including test_endpoint_access_inventory.py on every protected route/method; AnalyticsRuntime32; Deployment29.

**Remaining implementation:** None within this point; separately scoped hosted/rollout controls remain open.
**Remaining verification:** None for the local/evaluation clauses accepted here; do not infer production or whole-blueprint certification.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect every analytical endpoint.

Verify:

- Server-to-server authentication.
- Shared-key validation.
- Appropriate request limits.
- Input validation.
- Bounded data populations.
- Controlled concurrency.
- Request timeouts.
- Safe error handling.
- No unnecessary public exposure.
- No direct browser access to protected analytical operations.

Preserve actual Pandas and NumPy calculations.

Do not alter statistical definitions merely to improve performance.

Do not introduce AI functionality.

### Individual subrequirements

- `64.01` — Inspect every analytical endpoint.
- `64.02` — Verify:
- `64.03` — Server-to-server authentication.
- `64.04` — Shared-key validation.
- `64.05` — Appropriate request limits.
- `64.06` — Input validation.
- `64.07` — Bounded data populations.
- `64.08` — Controlled concurrency.
- `64.09` — Request timeouts.
- `64.10` — Safe error handling.
- `64.11` — No unnecessary public exposure.
- `64.12` — No direct browser access to protected analytical operations.
- `64.13` — Preserve actual Pandas and NumPy calculations.
- `64.14` — Do not alter statistical definitions merely to improve performance.
- `64.15` — Do not introduce AI functionality.

**Subrequirement acceptance:** 64.01-64.15: actual route inventory, wrong/missing-key rejection before parsing, production secret requirement, input/body/population/admission limits, trusted API origin/TLS/timeout and safe errors, numerical regression. No AI/statistical definition change. This is local implementation verification, not deployed configuration acceptance.


<a id="point-65"></a>
## Point 65. Analytics performance optimization

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/FINAL_SECURITY_VERIFICATION.md; AnalyticsContextHandler.cs; result_cache.py; database read-only audit.
**Actual verification evidence:** Python413; Deployment29; cache-live7; four-mode SQL/rollback fixtures; fake-provider HAVEN payment contracts. External filenames are under the approved verification directory.

**Remaining implementation:** 414 existing numerical/cache tests plus complete-route protection pass; computation definitions are unchanged. Broad real-population cold/warm distributions and every source-query/volatile-timestamp cache effect are not represented by the synthetic microbenchmark.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Measure actual analytical processing.

Inspect:

- Repeated DataFrame construction.
- Repeated aggregation.
- Inefficient loops.
- Repeated filtering.
- Excessive data transfer from ASP.NET.
- Unnecessary full-history requests.
- Repeated identical analytical calculations.

Use appropriate:

- Vectorized operations.
- Efficient Pandas grouping.
- Appropriate NumPy calculations.
- Efficient data types.
- SQL pre-aggregation where semantically equivalent.
- Bounded analytical populations.
- Reusable intermediate computations.
- Safe isolated analytical caching.

Preserve:

- Mean and median definitions.
- Quartile methodology.
- IQR.
- Standard deviation conventions.
- Correlation eligibility.
- Engagement attribution.
- Financial precision.
- Resource quantity reconciliation.

Verify before-and-after numerical equivalence.

Do not sacrifice analytical correctness for faster processing.

### Individual subrequirements

- `65.01` — Measure actual analytical processing.
- `65.02` — Inspect:
- `65.03` — Repeated DataFrame construction.
- `65.04` — Repeated aggregation.
- `65.05` — Inefficient loops.
- `65.06` — Repeated filtering.
- `65.07` — Excessive data transfer from ASP.NET.
- `65.08` — Unnecessary full-history requests.
- `65.09` — Repeated identical analytical calculations.
- `65.10` — Use appropriate:
- `65.11` — Vectorized operations.
- `65.12` — Efficient Pandas grouping.
- `65.13` — Appropriate NumPy calculations.
- `65.14` — Efficient data types.
- `65.15` — SQL pre-aggregation where semantically equivalent.
- `65.16` — Bounded analytical populations.
- `65.17` — Reusable intermediate computations.
- `65.18` — Safe isolated analytical caching.
- `65.19` — Preserve:
- `65.20` — Mean and median definitions.
- `65.21` — Quartile methodology.
- `65.22` — IQR.
- `65.23` — Standard deviation conventions.
- `65.24` — Correlation eligibility.
- `65.25` — Engagement attribution.
- `65.26` — Financial precision.
- `65.27` — Resource quantity reconciliation.
- `65.28` — Verify before-and-after numerical equivalence.
- `65.29` — Do not sacrifice analytical correctness for faster processing.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-66"></a>
## Point 66. Payment security

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/FINAL_SECURITY_VERIFICATION.md; AnalyticsContextHandler.cs; result_cache.py; database read-only audit.
**Actual verification evidence:** Python413; Deployment29; cache-live7; four-mode SQL/rollback fixtures; fake-provider HAVEN payment contracts. External filenames are under the approved verification directory.

**Remaining implementation:** Fake-provider payment contracts/policies pass; no real payment/refund was initiated. Full signature-origin/replay/idempotency/concurrent settlement and ambiguous setup-reconnect acceptance needs an isolated financial population, not genuine orders.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Audit existing Safepay integration.

Verify:

- Server-authoritative payment amounts.
- Payment ownership.
- Order relationships.
- Provider signature validation.
- Webhook authenticity.
- Replay protection.
- Idempotency.
- Duplicate callback handling.
- Transactional state updates.
- Appropriate payment-state transitions.
- Refund authorization where implemented.
- Secure provider credentials.

Preserve existing payment histories.

Do not fabricate provider-confirmed payments.

Do not initiate genuine payments or refunds without separate approval.

Do not change payment provider configuration without approval.

### Individual subrequirements

- `66.01` — Audit existing Safepay integration.
- `66.02` — Verify:
- `66.03` — Server-authoritative payment amounts.
- `66.04` — Payment ownership.
- `66.05` — Order relationships.
- `66.06` — Provider signature validation.
- `66.07` — Webhook authenticity.
- `66.08` — Replay protection.
- `66.09` — Idempotency.
- `66.10` — Duplicate callback handling.
- `66.11` — Transactional state updates.
- `66.12` — Appropriate payment-state transitions.
- `66.13` — Refund authorization where implemented.
- `66.14` — Secure provider credentials.
- `66.15` — Preserve existing payment histories.
- `66.16` — Do not fabricate provider-confirmed payments.
- `66.17` — Do not initiate genuine payments or refunds without separate approval.
- `66.18` — Do not change payment provider configuration without approval.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-67"></a>
## Point 67. Least-privilege verification

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/security/FINAL_SECURITY_VERIFICATION.md; AnalyticsContextHandler.cs; result_cache.py; database read-only audit.
**Actual verification evidence:** Python413; Deployment29; cache-live7; four-mode SQL/rollback fixtures; fake-provider HAVEN payment contracts. External filenames are under the approved verification directory.

**Remaining implementation:** Restricted login/memberships/schema/table/function/sequence/default grants were inspected. Privileged migration identity ownership and inaccessible provider-managed policy/catalog details require an authorized dashboard owner; runtime privilege broadening remains forbidden.
**Remaining verification:** Scope and work class H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** Active approved Supabase management/database read-only connection; do not use owner credentials for application operations.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect actual database roles and grants.

Preserve the established restricted application role architecture.

Verify:

- Runtime application role.
- Migration role.
- Analytical role where applicable.
- API login role.
- Table privileges.
- Schema privileges.
- Function privileges.
- Sequence privileges.
- Default privileges.
- Role memberships.

Do not grant database owner privileges to the application.

Do not grant unrestricted DDL access to runtime credentials.

Do not expose database credentials to the frontend or Python analytics service unnecessarily.

### Individual subrequirements

- `67.01` — Inspect actual database roles and grants.
- `67.02` — Preserve the established restricted application role architecture.
- `67.03` — Verify:
- `67.04` — Runtime application role.
- `67.05` — Migration role.
- `67.06` — Analytical role where applicable.
- `67.07` — API login role.
- `67.08` — Table privileges.
- `67.09` — Schema privileges.
- `67.10` — Function privileges.
- `67.11` — Sequence privileges.
- `67.12` — Default privileges.
- `67.13` — Role memberships.
- `67.14` — Do not grant database owner privileges to the application.
- `67.15` — Do not grant unrestricted DDL access to runtime credentials.
- `67.16` — Do not expose database credentials to the frontend or Python analytics service unnecessarily.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


**Continuation evidence update:** Live role memberships, object/default/schema/sequence/function privileges inspected with the restricted API login. Browser roles have neither app/ref usage nor protected app SELECT; runtime has no DDL/bypass/owner attributes. Migration/management metadata remains restricted.

<a id="point-68"></a>
## Point 68. Row-level security and database exposure

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md; grants/RLS/default ACL/catalog audit; protected Data API denial.
**Actual verification evidence:** Restricted metadata130 app/ref tables,50policies,29default ACL entries; continuation2/bff-live-status-final.json3 authenticated identities; anonymous app HEAD406.

**Remaining implementation:** None within this point; separately scoped hosted/rollout controls remain open.
**Remaining verification:** None for the local/evaluation clauses accepted here; do not infer production or whole-blueprint certification.
**Approval / external dependencies:** Active approved Supabase management/database read-only connection; do not use owner credentials for application operations.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Reconcile the actual RLS requirements from the security specification.

Verify that protected business tables are not directly accessible to unauthorized browser clients.

Inspect:

- RLS configuration.
- Applicable policies.
- Role-specific access.
- Public schema exposure.
- Supabase API exposure.
- Service-role boundaries.
- Restricted backend access.

Do not blindly enable or modify RLS policies without understanding their impact on the existing restricted backend role.

Do not create permissive policies to resolve authorization failures.

Any required policy migration needs lead approval.

### Individual subrequirements

- `68.01` — Reconcile the actual RLS requirements from the security specification.
- `68.02` — Verify that protected business tables are not directly accessible to unauthorized browser clients.
- `68.03` — Inspect:
- `68.04` — RLS configuration.
- `68.05` — Applicable policies.
- `68.06` — Role-specific access.
- `68.07` — Public schema exposure.
- `68.08` — Supabase API exposure.
- `68.09` — Service-role boundaries.
- `68.10` — Restricted backend access.
- `68.11` — Do not blindly enable or modify RLS policies without understanding their impact on the existing restricted backend role.
- `68.12` — Do not create permissive policies to resolve authorization failures.
- `68.13` — Any required policy migration needs lead approval.

**Subrequirement acceptance:** 68.01-68.13: actual role/schema/table/RLS/policy/public-object boundaries inspected; unauthorized app Data API access denied for anonymous and3 current identities; no privileged browser key, permissive policy or blind RLS change.90 backend-private legacy tables lack RLS: this remains a defense-in-depth gap in Word controls4.6/6.8, not evidence of public read access.


**Continuation evidence update:** Live table RLS flags, fifty policies and effective browser grants inspected. Ninety legacy app tables have RLS disabled but browser schema access and SELECT remain denied; no blind policy change made. Storage buckets require separate authorized metadata access.

<a id="point-69"></a>
## Point 69. Secrets management

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** Reusable community/professional/HAVEN credentials now use one external CurrentUserDPAPI store with owner/SYSTEM ACLs; genuine acceptance preceded retirement of two plaintext password fields. Node/Python/C# readers pass; bounded18file plaintext-copy scan finds0matches. Production/CI/whole-history secret management and wider deployment verification remain outside this local closure.
**Remaining verification:** Scope and work class R,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Audit secret handling across:

- Frontend environment variables.
- ASP.NET User Secrets.
- Production environment variables.
- Python service configuration.
- Supabase credentials.
- Safepay credentials.
- Analytics shared keys.
- Local demonstration credentials.
- CI configuration.
- Documentation.
- Git history where authorized.

Never display secret values.

Never commit secret files.

Never place server secrets in NEXT_PUBLIC variables.

Verify that only genuinely public configuration is exposed to the browser.

Use OS-protected credential storage or another appropriate approved mechanism for reusable local demonstration credentials.

Preserve working existing authentication while improving insecure storage where necessary.

If an actual secret exposure is discovered, report its scope and required rotation without displaying the secret.

Do not rotate credentials without coordinating the resulting application configuration changes.

### Individual subrequirements

- `69.01` — Audit secret handling across:
- `69.02` — Frontend environment variables.
- `69.03` — ASP.NET User Secrets.
- `69.04` — Production environment variables.
- `69.05` — Python service configuration.
- `69.06` — Supabase credentials.
- `69.07` — Safepay credentials.
- `69.08` — Analytics shared keys.
- `69.09` — Local demonstration credentials.
- `69.10` — CI configuration.
- `69.11` — Documentation.
- `69.12` — Git history where authorized.
- `69.13` — Never display secret values.
- `69.14` — Never commit secret files.
- `69.15` — Never place server secrets in NEXT_PUBLIC variables.
- `69.16` — Verify that only genuinely public configuration is exposed to the browser.
- `69.17` — Use OS-protected credential storage or another appropriate approved mechanism for reusable local demonstration credentials.
- `69.18` — Preserve working existing authentication while improving insecure storage where necessary.
- `69.19` — If an actual secret exposure is discovered, report its scope and required rotation without displaying the secret.
- `69.20` — Do not rotate credentials without coordinating the resulting application configuration changes.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-70"></a>
## Point 70. HTTP communication efficiency

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** Connection reuse, public-only compression and bounded HTTP clients remain; DB leases are released before selected Storage/Python work. Payment setup/return reconnect behavior requires isolated financial acceptance before further cross-cutting changes.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect:

- Browser-to-frontend requests.
- Browser or frontend-to-API requests.
- API-to-Python requests.
- API-to-database connections.
- Image delivery.
- Payment-provider communication.

Optimize:

- Connection reuse.
- Appropriate HTTP client lifetime.
- Keep-alive behavior.
- Response compression.
- Request payload size.
- Response payload size.
- Appropriate timeouts.
- Cancellation propagation.
- Bounded retries.

Do not introduce compression-related information leakage for sensitive responses.

Avoid unnecessary repeated TLS or network connection setup where supported.

### Individual subrequirements

- `70.01` — Inspect:
- `70.02` — Browser-to-frontend requests.
- `70.03` — Browser or frontend-to-API requests.
- `70.04` — API-to-Python requests.
- `70.05` — API-to-database connections.
- `70.06` — Image delivery.
- `70.07` — Payment-provider communication.
- `70.08` — Optimize:
- `70.09` — Connection reuse.
- `70.10` — Appropriate HTTP client lifetime.
- `70.11` — Keep-alive behavior.
- `70.12` — Response compression.
- `70.13` — Request payload size.
- `70.14` — Response payload size.
- `70.15` — Appropriate timeouts.
- `70.16` — Cancellation propagation.
- `70.17` — Bounded retries.
- `70.18` — Do not introduce compression-related information leakage for sensitive responses.
- `70.19` — Avoid unnecessary repeated TLS or network connection setup where supported.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-71"></a>
## Point 71. Failure handling

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** Known loading/error/no-data/service-failure states and bounded retries are preserved. Full form-state recovery under every provider/Storage/DB failure and ambiguous write outcome needs isolated fault injection without touching genuine outcomes.
**Remaining verification:** Scope and work class A,B,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement consistent handling for:

- Temporary database connectivity failure.
- Connection-pool exhaustion.
- Analytics service unavailability.
- Storage failure.
- Authentication expiration.
- Rate limiting.
- Network interruption.
- External provider timeout.

Provide meaningful frontend recovery states.

Use appropriate retry behavior.

Do not retry indefinitely.

Do not retry business writes without idempotency or confirmation of the original outcome.

Preserve user-entered form data where safe.

Do not display stale sensitive information after logout.

### Individual subrequirements

- `71.01` — Implement consistent handling for:
- `71.02` — Temporary database connectivity failure.
- `71.03` — Connection-pool exhaustion.
- `71.04` — Analytics service unavailability.
- `71.05` — Storage failure.
- `71.06` — Authentication expiration.
- `71.07` — Rate limiting.
- `71.08` — Network interruption.
- `71.09` — External provider timeout.
- `71.10` — Provide meaningful frontend recovery states.
- `71.11` — Use appropriate retry behavior.
- `71.12` — Do not retry indefinitely.
- `71.13` — Do not retry business writes without idempotency or confirmation of the original outcome.
- `71.14` — Preserve user-entered form data where safe.
- `71.15` — Do not display stale sensitive information after logout.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-72"></a>
## Point 72. Health checks

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** Established liveness, bounded DB readiness and analytical health work locally without secret details. Hosted sleep/wake/dependency routing and availability monitoring require actual host configuration; do not poll DB readiness as cheap liveness.
**Remaining verification:** Scope and work class H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect and improve existing health endpoints.

Distinguish:

- Liveness.
- Readiness.
- Database availability.
- Analytics service availability.
- Relevant dependency availability.

Health checks must not expose:

- Credentials.
- Connection strings.
- Internal secrets.
- Sensitive database details.
- Private user information.

Avoid excessively frequent database health checks that consume connection capacity.

Document expected behavior during partial dependency failure.

### Individual subrequirements

- `72.01` — Inspect and improve existing health endpoints.
- `72.02` — Distinguish:
- `72.03` — Liveness.
- `72.04` — Readiness.
- `72.05` — Database availability.
- `72.06` — Analytics service availability.
- `72.07` — Relevant dependency availability.
- `72.08` — Health checks must not expose:
- `72.09` — Credentials.
- `72.10` — Connection strings.
- `72.11` — Internal secrets.
- `72.12` — Sensitive database details.
- `72.13` — Private user information.
- `72.14` — Avoid excessively frequent database health checks that consume connection capacity.
- `72.15` — Document expected behavior during partial dependency failure.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-73"></a>
## Point 73. Structured logging

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** UTC/template/status/correlation/query/acquisition/resource logs and redacted Auth errors are implemented. Existing legacy emitters and hosted retention/access/aggregation need continued privacy review; no full payload/token logs are intentionally added.
**Remaining verification:** Scope and work class A,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement consistent structured logging.

Include appropriate:

- Request correlation identifiers.
- Endpoint.
- HTTP method.
- Response status.
- Request duration.
- Dependency duration.
- Error category.
- Relevant non-sensitive operation identifiers.

Do not log:

- Passwords.
- JWTs.
- Refresh tokens.
- Session cookies.
- Full payment credentials.
- Private file contents.
- Unnecessary personal information.

Preserve privacy and operational usefulness.

### Individual subrequirements

- `73.01` — Implement consistent structured logging.
- `73.02` — Include appropriate:
- `73.03` — Request correlation identifiers.
- `73.04` — Endpoint.
- `73.05` — HTTP method.
- `73.06` — Response status.
- `73.07` — Request duration.
- `73.08` — Dependency duration.
- `73.09` — Error category.
- `73.10` — Relevant non-sensitive operation identifiers.
- `73.11` — Do not log:
- `73.12` — Passwords.
- `73.13` — JWTs.
- `73.14` — Refresh tokens.
- `73.15` — Session cookies.
- `73.16` — Full payment credentials.
- `73.17` — Private file contents.
- `73.18` — Unnecessary personal information.
- `73.19` — Preserve privacy and operational usefulness.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-74"></a>
## Point 74. Security audit logging

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** Local rejection/security/scanner categories exist. Durable tamper-resistant audit retention, genuine factor/privileged-operation audit drills and centralized incident handling require an approved operator/destination and isolated identity.
**Remaining verification:** Scope and work class H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Record appropriate security-relevant events.

Examples:

- Failed authentication.
- Suspicious authentication activity.
- Authorization rejection.
- Privileged operations.
- Sensitive account changes.
- MFA changes.
- Repeated rate-limit violations.
- Rejected uploads.
- Malware detection.
- Payment signature failures.
- Suspicious access patterns.

Do not create an uncontrolled volume of security logs.

Do not expose security audit logs to ordinary users.

Preserve audit integrity.

### Individual subrequirements

- `74.01` — Record appropriate security-relevant events.
- `74.02` — Examples:
- `74.03` — Failed authentication.
- `74.04` — Suspicious authentication activity.
- `74.05` — Authorization rejection.
- `74.06` — Privileged operations.
- `74.07` — Sensitive account changes.
- `74.08` — MFA changes.
- `74.09` — Repeated rate-limit violations.
- `74.10` — Rejected uploads.
- `74.11` — Malware detection.
- `74.12` — Payment signature failures.
- `74.13` — Suspicious access patterns.
- `74.14` — Do not create an uncontrolled volume of security logs.
- `74.15` — Do not expose security audit logs to ordinary users.
- `74.16` — Preserve audit integrity.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-75"></a>
## Point 75. Monitoring and alerting

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** Request/error/query/acquisition/pool/source/cache/analytics/Auth/upload/health/resource visibility is local; the bounded reviewer sends nothing. External destination/credential and one alert/recovery receipt test require explicit send approval; central alerting is not claimed operational.
**Remaining verification:** Scope and work class H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect available monitoring capabilities.

Implement or configure appropriate monitoring for:

- API error rates.
- API latency.
- Database connection failures.
- Pool exhaustion.
- Analytics failures.
- Memory usage.
- CPU usage.
- Repeated authentication failures.
- Security anomalies.
- Upload failures.
- Service availability.

Use existing infrastructure where practical.

Do not introduce paid monitoring services without approval.

If external alert delivery requires configuration, document the exact required setup.

Do not claim centralized alerting is operational until an actual alert-delivery test succeeds.

### Individual subrequirements

- `75.01` — Inspect available monitoring capabilities.
- `75.02` — Implement or configure appropriate monitoring for:
- `75.03` — API error rates.
- `75.04` — API latency.
- `75.05` — Database connection failures.
- `75.06` — Pool exhaustion.
- `75.07` — Analytics failures.
- `75.08` — Memory usage.
- `75.09` — CPU usage.
- `75.10` — Repeated authentication failures.
- `75.11` — Security anomalies.
- `75.12` — Upload failures.
- `75.13` — Service availability.
- `75.14` — Use existing infrastructure where practical.
- `75.15` — Do not introduce paid monitoring services without approval.
- `75.16` — If external alert delivery requires configuration, document the exact required setup.
- `75.17` — Do not claim centralized alerting is operational until an actual alert-delivery test succeeds.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-76"></a>
## Point 76. Backup and recovery

**Current implementation status:** BLOCKED — EXTERNAL DEPENDENCY.
**Final acceptance status:** BLOCKED — EXTERNAL DEPENDENCY.

**Actual source evidence:** docs/security/CONFIGURATION_06_BACKUP_AND_RECOVERY.md; sanitized CONFIGURATION_06_CATALOG.json and CONFIGURATION_06_DEPENDENCIES.json; tests/backend/backup_recovery_synthetic.py.
**Actual verification evidence:** Configuration06 bounded read-only MCP inventory,83hosted/83local migration counts with5timestamp mismatches,8buckets/203objects/22339800declared bytes;11synthetic SQLite recovery invariants pass. No native PostgreSQL/Auth/Storage/encryption restore acceptance.

**Remaining implementation:** Exact external destination/encrypted staging/portable archive/key custody/export scope and compatible isolated target require lead approval; reviewed Storage copier and managed-schema restore selection remain tooling gates. CurrentUserDPAPI credentials are protected locally but are not portable disaster recovery.
**Remaining verification:** Actual plan/backup/PITR entitlement and usable restore points unknown; no genuine export or full PostgreSQL/Auth/object/config restoration. Five migration timestamp mappings require content review; proposed RPO/RTO unmeasured. Off-machine copy and key recovery unverified.
**Approval / external dependencies:** One consolidated Configuration06 lead procedure; no genuine backup until exact destination, encryption mechanism and scope approved. No active-project restore or paid activation.

### Original requirement (verbatim)

Inspect actual Supabase backup capabilities and current project entitlements.

Document:

- Available backup mechanism.
- Backup frequency.
- Retention period.
- Recovery procedure.
- Recovery Point Objective.
- Recovery Time Objective.
- Storage-object backup considerations.
- Migration recovery considerations.

Do not invent provider backup capabilities.

Do not restore a backup over the active shared database.

Perform restore verification only in a safe isolated environment with appropriate approval.

If no isolated restore environment is available, provide the exact limitation and required approval.

Do not mark backup recovery as verified solely because a backup exists.

### Individual subrequirements

- `76.01` — Inspect actual Supabase backup capabilities and current project entitlements.
- `76.02` — Document:
- `76.03` — Available backup mechanism.
- `76.04` — Backup frequency.
- `76.05` — Retention period.
- `76.06` — Recovery procedure.
- `76.07` — Recovery Point Objective.
- `76.08` — Recovery Time Objective.
- `76.09` — Storage-object backup considerations.
- `76.10` — Migration recovery considerations.
- `76.11` — Do not invent provider backup capabilities.
- `76.12` — Do not restore a backup over the active shared database.
- `76.13` — Perform restore verification only in a safe isolated environment with appropriate approval.
- `76.14` — If no isolated restore environment is available, provide the exact limitation and required approval.
- `76.15` — Do not mark backup recovery as verified solely because a backup exists.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-77"></a>
## Point 77. Data retention

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Reconcile the security blueprint's retention requirements.

Inspect retention needs for:

- Authentication-related records.
- Application logs.
- Security audit logs.
- Engagement events.
- Analytical data.
- Uploaded files.
- Removed listings.
- Transaction histories.
- Payment records.
- Donation histories.
- Temporary files.

Preserve required business history.

Do not automatically delete genuine records.

Prepare documented retention rules.

Any destructive retention operation, scheduled deletion or database migration requires explicit lead approval.

Test retention logic in isolated fixtures where possible.

### Individual subrequirements

- `77.01` — Reconcile the security blueprint's retention requirements.
- `77.02` — Inspect retention needs for:
- `77.03` — Authentication-related records.
- `77.04` — Application logs.
- `77.05` — Security audit logs.
- `77.06` — Engagement events.
- `77.07` — Analytical data.
- `77.08` — Uploaded files.
- `77.09` — Removed listings.
- `77.10` — Transaction histories.
- `77.11` — Payment records.
- `77.12` — Donation histories.
- `77.13` — Temporary files.
- `77.14` — Preserve required business history.
- `77.15` — Do not automatically delete genuine records.
- `77.16` — Prepare documented retention rules.
- `77.17` — Any destructive retention operation, scheduled deletion or database migration requires explicit lead approval.
- `77.18` — Test retention logic in isolated fixtures where possible.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-78"></a>
## Point 78. Dependency vulnerability audit

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** Root/web and isolated Python advisories were refreshed without forced upgrades. Web10moderate and Pillow advisory applicability/fix availability remain tracked; hosted/toolchain support and unavailable fixed releases cannot be certified by pip check.
**Remaining verification:** Scope and work class A,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Audit actual dependencies across:

- Root Node.js workspace.
- Next.js frontend.
- ASP.NET Core packages.
- Python analytics dependencies.
- Build and deployment tooling.

Use applicable existing audit tools.

Identify:

- Critical vulnerabilities.
- High-severity vulnerabilities.
- Moderate vulnerabilities.
- Vulnerable transitive dependencies.
- Unsupported dependencies.
- Unused dependencies.

Apply compatible security updates.

Do not blindly execute forced dependency upgrades.

Do not introduce major breaking changes without evaluating compatibility.

Run complete regression tests after updates.

Document remaining vulnerabilities and actual applicability.

### Individual subrequirements

- `78.01` — Audit actual dependencies across:
- `78.02` — Root Node.js workspace.
- `78.03` — Next.js frontend.
- `78.04` — ASP.NET Core packages.
- `78.05` — Python analytics dependencies.
- `78.06` — Build and deployment tooling.
- `78.07` — Use applicable existing audit tools.
- `78.08` — Identify:
- `78.09` — Critical vulnerabilities.
- `78.10` — High-severity vulnerabilities.
- `78.11` — Moderate vulnerabilities.
- `78.12` — Vulnerable transitive dependencies.
- `78.13` — Unsupported dependencies.
- `78.14` — Unused dependencies.
- `78.15` — Apply compatible security updates.
- `78.16` — Do not blindly execute forced dependency upgrades.
- `78.17` — Do not introduce major breaking changes without evaluating compatibility.
- `78.18` — Run complete regression tests after updates.
- `78.19` — Document remaining vulnerabilities and actual applicability.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-79"></a>
## Point 79. Automated security pipeline

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** OperationalTelemetry.cs; DatabasePoolTelemetry.cs; docs/security/MONITORING_BACKUP_AND_RETENTION.md; security-verification.yml.
**Actual verification evidence:** actual Npgsql meter tags; RequestProtection34; operational signals10; retention15; compiled secret guard323 files/6 candidates/0findings. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Prepare an appropriate automated security verification pipeline.

Evaluate existing GitHub Actions and CI configuration.

Include where feasible:

- Dependency auditing.
- Secret scanning.
- Static security analysis.
- Type checking.
- Backend security tests.
- Python security checks.
- Authorization tests.
- Build verification.
- Relevant migration checks.

Use reputable maintained tooling.

Use least-privilege workflow permissions.

Do not expose secrets to untrusted pull-request workflows.

Do not enable external paid scanning services without approval.

Codex may prepare workflow files but must not commit, push or modify remote repository settings.

### Individual subrequirements

- `79.01` — Prepare an appropriate automated security verification pipeline.
- `79.02` — Evaluate existing GitHub Actions and CI configuration.
- `79.03` — Include where feasible:
- `79.04` — Dependency auditing.
- `79.05` — Secret scanning.
- `79.06` — Static security analysis.
- `79.07` — Type checking.
- `79.08` — Backend security tests.
- `79.09` — Python security checks.
- `79.10` — Authorization tests.
- `79.11` — Build verification.
- `79.12` — Relevant migration checks.
- `79.13` — Use reputable maintained tooling.
- `79.14` — Use least-privilege workflow permissions.
- `79.15` — Do not expose secrets to untrusted pull-request workflows.
- `79.16` — Do not enable external paid scanning services without approval.
- `79.17` — Codex may prepare workflow files but must not commit, push or modify remote repository settings.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-80"></a>
## Point 80. Security testing

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** JWT, request, cache, BFF, private access, scanner protocol, payment-contract and rule suites pass. Admin/full branch-complete IDOR/parser/live scanner/factor/financial mutation testing needs isolated identities/data/engine; do not convert anonymous401 into full authorization acceptance.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Implement or extend automated tests for:

- Authentication.
- JWT validation.
- Expired tokens.
- Invalid tokens.
- Authorization.
- Cross-account access.
- Seller authorization.
- Organization authorization.
- FORGE participant authorization.
- SQL injection resistance.
- Invalid input.
- Mass assignment.
- Rate limiting.
- Request-size limits.
- File validation.
- Malware-scanning behavior.
- CSRF protection where applicable.
- Security headers.
- Cache isolation.
- Session behavior.
- Payment webhook validation.
- Idempotency.
- Secret exposure prevention.

Use bounded authorized test cases.

Do not conduct uncontrolled attacks against the shared hosted database or external providers.

### Individual subrequirements

- `80.01` — Implement or extend automated tests for:
- `80.02` — Authentication.
- `80.03` — JWT validation.
- `80.04` — Expired tokens.
- `80.05` — Invalid tokens.
- `80.06` — Authorization.
- `80.07` — Cross-account access.
- `80.08` — Seller authorization.
- `80.09` — Organization authorization.
- `80.10` — FORGE participant authorization.
- `80.11` — SQL injection resistance.
- `80.12` — Invalid input.
- `80.13` — Mass assignment.
- `80.14` — Rate limiting.
- `80.15` — Request-size limits.
- `80.16` — File validation.
- `80.17` — Malware-scanning behavior.
- `80.18` — CSRF protection where applicable.
- `80.19` — Security headers.
- `80.20` — Cache isolation.
- `80.21` — Session behavior.
- `80.22` — Payment webhook validation.
- `80.23` — Idempotency.
- `80.24` — Secret exposure prevention.
- `80.25` — Use bounded authorized test cases.
- `80.26` — Do not conduct uncontrolled attacks against the shared hosted database or external providers.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-81"></a>
## Point 81. Existing account acceptance

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Three existing identities, available seller/community/FORGE/HAVEN/contributor/shared roles, genuine normal SDK refresh/local logout and same-browser switching pass using encrypted configuration. Real Google consent/linking, unavailable identities and genuine factor/recovery transitions remain unverified.
**Remaining verification:** Scope and work class B,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Before and after authentication changes, verify all available previously working accounts.

Include:

- Email/password sign-in.
- Google OAuth where available.
- Account profile synchronization.
- Seller Center access.
- Community RELAY access.
- FORGE publisher access.
- FORGE solver access.
- HAVEN Organization Studio access.
- Existing reusable local testing authentication.
- Logout.
- Session refresh.
- Account switching.

Do not request existing passwords in chat.

Use the approved secure local credential mechanism.

If an existing account becomes inaccessible following a change, treat it as a critical regression.

Restore compatibility before proceeding.

### Individual subrequirements

- `81.01` — Before and after authentication changes, verify all available previously working accounts.
- `81.02` — Include:
- `81.03` — Email/password sign-in.
- `81.04` — Google OAuth where available.
- `81.05` — Account profile synchronization.
- `81.06` — Seller Center access.
- `81.07` — Community RELAY access.
- `81.08` — FORGE publisher access.
- `81.09` — FORGE solver access.
- `81.10` — HAVEN Organization Studio access.
- `81.11` — Existing reusable local testing authentication.
- `81.12` — Logout.
- `81.13` — Session refresh.
- `81.14` — Account switching.
- `81.15` — Do not request existing passwords in chat.
- `81.16` — Use the approved secure local credential mechanism.
- `81.17` — If an existing account becomes inaccessible following a change, treat it as a critical regression.
- `81.18` — Restore compatibility before proceeding.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-82"></a>
## Point 82. New password policy tests

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Seven/eight/Unicode/72byte/confirmation/manager/reset/voluntary-change UI/server fixtures pass without genuine password updates. Public provider issuance/settings evidence is distinct from actual new-password/recovery enforcement; controlled hosted identity acceptance remains pending.
**Remaining verification:** Scope and work class H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Use isolated test fixtures or an approved existing test environment.

Verify:

- Valid long password.
- Password below the new minimum.
- Common password rejection where supported.
- Password confirmation mismatch.
- Password manager compatibility.
- Supported spaces and characters.
- Supported maximum length.
- Password reset validation.
- Voluntary password-change validation.
- Existing legacy-password login compatibility.

Do not reset genuine team passwords for testing.

Do not create additional hosted accounts without approval.

### Individual subrequirements

- `82.01` — Use isolated test fixtures or an approved existing test environment.
- `82.02` — Verify:
- `82.03` — Valid long password.
- `82.04` — Password below the new minimum.
- `82.05` — Common password rejection where supported.
- `82.06` — Password confirmation mismatch.
- `82.07` — Password manager compatibility.
- `82.08` — Supported spaces and characters.
- `82.09` — Supported maximum length.
- `82.10` — Password reset validation.
- `82.11` — Voluntary password-change validation.
- `82.12` — Existing legacy-password login compatibility.
- `82.13` — Do not reset genuine team passwords for testing.
- `82.14` — Do not create additional hosted accounts without approval.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-83"></a>
## Point 83. CRUD regression tests

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Four-mode rule suites and prior rollback-only synthetic CRUD are retained; profile/category projections are read-only equal. Full CSV/stock/order/offer/reservation/proposal/allocation/fulfillment mutations require an approved isolated population; no showcase record is a disposable test.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Verify representative operations across:

### TROVE

- Product creation.
- Product editing.
- Product management.
- CSV import.
- Search.
- Filtering.
- Inventory.
- Existing order operations.

### RELAY

- Professional listing management.
- Community listing management.
- Search.
- Condition filtering.
- Offers.
- Reservations.
- Existing transaction operations.

### FORGE

- Task creation.
- Task editing.
- Skill filtering.
- Proposals.
- Selection.
- Workspaces.
- Completion-related operations.

### HAVEN

- Organization access.
- Need management.
- Resource management.
- Matching.
- Contributions.
- Allocation.
- Fulfillment-related operations.

Use isolated fixtures or existing authorized showcase records as appropriate.

Do not create unnecessary additional showcase records.

Do not initiate genuine payments.

### Individual subrequirements

- `83.01` — Verify representative operations across:
- `83.02` — Product creation.
- `83.03` — Product editing.
- `83.04` — Product management.
- `83.05` — CSV import.
- `83.06` — Search.
- `83.07` — Filtering.
- `83.08` — Inventory.
- `83.09` — Existing order operations.
- `83.10` — Professional listing management.
- `83.11` — Community listing management.
- `83.12` — Search.
- `83.13` — Condition filtering.
- `83.14` — Offers.
- `83.15` — Reservations.
- `83.16` — Existing transaction operations.
- `83.17` — Task creation.
- `83.18` — Task editing.
- `83.19` — Skill filtering.
- `83.20` — Proposals.
- `83.21` — Selection.
- `83.22` — Workspaces.
- `83.23` — Completion-related operations.
- `83.24` — Organization access.
- `83.25` — Need management.
- `83.26` — Resource management.
- `83.27` — Matching.
- `83.28` — Contributions.
- `83.29` — Allocation.
- `83.30` — Fulfillment-related operations.
- `83.31` — Use isolated fixtures or existing authorized showcase records as appropriate.
- `83.32` — Do not create unnecessary additional showcase records.
- `83.33` — Do not initiate genuine payments.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-84"></a>
## Point 84. Performance benchmark workload

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Bounded public cold/warm and real-role reads are recorded with genuine failures. Full paired per-route CRUD/dashboard p95 populations are not available; no unapproved concurrency or financial load was generated.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Use reproducible bounded workloads.

Measure representative:

- Public discovery reads.
- Search requests.
- Filtered listing requests.
- Individual listing reads.
- Account dashboard reads.
- Seller dashboard reads.
- Analytical dashboard requests.
- Geographic lookup requests.
- Category and attribute requests.
- Safe isolated CRUD operations.

Measure cold and warm behavior.

Use comparable test conditions before and after changes.

Do not compare a cold baseline against a warm optimized run and present it as a fair improvement.

Respect the established database connection budget.

Do not conduct unapproved high-concurrency load tests against Supabase.

Use isolated fixtures for heavier stress testing where available.

### Individual subrequirements

- `84.01` — Use reproducible bounded workloads.
- `84.02` — Measure representative:
- `84.03` — Public discovery reads.
- `84.04` — Search requests.
- `84.05` — Filtered listing requests.
- `84.06` — Individual listing reads.
- `84.07` — Account dashboard reads.
- `84.08` — Seller dashboard reads.
- `84.09` — Analytical dashboard requests.
- `84.10` — Geographic lookup requests.
- `84.11` — Category and attribute requests.
- `84.12` — Safe isolated CRUD operations.
- `84.13` — Measure cold and warm behavior.
- `84.14` — Use comparable test conditions before and after changes.
- `84.15` — Do not compare a cold baseline against a warm optimized run and present it as a fair improvement.
- `84.16` — Respect the established database connection budget.
- `84.17` — Do not conduct unapproved high-concurrency load tests against Supabase.
- `84.18` — Use isolated fixtures for heavier stress testing where available.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-85"></a>
## Point 85. Responsive and accessibility verification

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Available roles passed all50width checks, with sampled legible charts and analytical themes. Every authoring/import/handover/error/keyboard/contrast state is not exhaustively visually accepted; missing coverage is not inferred from source preservation.
**Remaining verification:** Scope and work class B in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Inspect actual pages at:

- 1920 pixels.
- 1440 pixels.
- 1024 pixels.
- 768 pixels.
- 390 pixels.

Verify:

- Loading states.
- Navigation.
- Form validation.
- Password controls.
- MFA interfaces.
- Error states.
- Keyboard navigation.
- Focus visibility.
- Accessible labels.
- Colour contrast.
- Image loading.
- Chart readability.
- Layout stability.
- Light and dark themes.

Do not introduce accessibility regressions during optimization.

### Individual subrequirements

- `85.01` — Inspect actual pages at:
- `85.02` — 1920 pixels.
- `85.03` — 1440 pixels.
- `85.04` — 1024 pixels.
- `85.05` — 768 pixels.
- `85.06` — 390 pixels.
- `85.07` — Verify:
- `85.08` — Loading states.
- `85.09` — Navigation.
- `85.10` — Form validation.
- `85.11` — Password controls.
- `85.12` — MFA interfaces.
- `85.13` — Error states.
- `85.14` — Keyboard navigation.
- `85.15` — Focus visibility.
- `85.16` — Accessible labels.
- `85.17` — Colour contrast.
- `85.18` — Image loading.
- `85.19` — Chart readability.
- `85.20` — Layout stability.
- `85.21` — Light and dark themes.
- `85.22` — Do not introduce accessibility regressions during optimization.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-86"></a>
## Point 86. Full build and test verification

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Actual builds, rule/HTTP/security/browser/Python checks are recorded. Hosted mutation/engine/restore/interactive identity suites remain unrun under their respective gates; warnings and failed/incomplete runs stay visible.
**Remaining verification:** Scope and work class A,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Run relevant actual project commands.

Include:

- ASP.NET Core build.
- Backend tests.
- Authorization tests.
- Persistence tests.
- Python analytical tests.
- Python security tests.
- TypeScript type checking.
- ESLint.
- Next.js production build.
- Existing frontend tests.
- Browser regression tests.
- Performance benchmarks.
- Dependency vulnerability audits.
- Security header verification.
- Cache isolation verification.

Record exact commands, actual test counts and actual results.

Do not invent test outcomes.

Distinguish preexisting failures and warnings from newly introduced issues.

### Individual subrequirements

- `86.01` — Run relevant actual project commands.
- `86.02` — Include:
- `86.03` — ASP.NET Core build.
- `86.04` — Backend tests.
- `86.05` — Authorization tests.
- `86.06` — Persistence tests.
- `86.07` — Python analytical tests.
- `86.08` — Python security tests.
- `86.09` — TypeScript type checking.
- `86.10` — ESLint.
- `86.11` — Next.js production build.
- `86.12` — Existing frontend tests.
- `86.13` — Browser regression tests.
- `86.14` — Performance benchmarks.
- `86.15` — Dependency vulnerability audits.
- `86.16` — Security header verification.
- `86.17` — Cache isolation verification.
- `86.18` — Record exact commands, actual test counts and actual results.
- `86.19` — Do not invent test outcomes.
- `86.20` — Distinguish preexisting failures and warnings from newly introduced issues.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-87"></a>
## Point 87. Controlled execution order

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Authorized baseline/security/performance/architecture work proceeded incrementally. Post-approval index/provider/BFF/revocation/engine/backup/deployment phases remain unexecuted; constraints do not authorize their activation.
**Remaining verification:** Scope and work class R,H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Execute this master assignment in the following phases.

### Phase 0 — Baseline and security reconciliation

- Complete performance baseline.
- Complete security-control inventory.
- Identify critical risks.
- Identify actual bottlenecks.
- Establish existing account compatibility baseline.

### Phase 1 — Immediate safe security corrections

- Critical authorization defects.
- Secret exposure prevention.
- Unsafe input handling.
- Safe request protection.
- Other confirmed critical implementation defects.

### Phase 2 — Frontend and network optimization

- Rendering.
- Bundles.
- Images.
- Request deduplication.
- Loading states.
- Network efficiency.

### Phase 3 — Backend, CRUD and caching optimization

- Query improvements.
- Efficient read models.
- Pagination.
- Connection handling.
- Cache isolation.
- Cache invalidation.

### Phase 4 — Database indexing proposals

- Execution-plan analysis.
- Index recommendations.
- Versioned migration preparation.
- Approval gate.
- Post-approval implementation and verification.

### Phase 5 — Authentication and password hardening

- Backward-compatible password policy.
- Login protection.
- MFA support.
- Sensitive-action reauthentication.
- Session architecture.
- Account compatibility verification.

### Phase 6 — Complete security hardening

- Security headers.
- Rate limiting.
- File protection.
- Malware scanning.
- Database security.
- Payment security.
- Analytics security.
- Monitoring and retention.

### Phase 7 — Automated security and performance verification

- Dependency audits.
- Security tests.
- CI configuration.
- Final benchmarks.
- Functional regression.

### Phase 8 — Final reconciliation and handover

- Control-by-control compliance matrix.
- Before-and-after measurements.
- Remaining limitations.
- Final readiness assessment.

Do not skip baseline measurement.

Do not perform high-risk changes without rollback and verification plans.

### Individual subrequirements

- `87.01` — Execute this master assignment in the following phases.
- `87.02` — Complete performance baseline.
- `87.03` — Complete security-control inventory.
- `87.04` — Identify critical risks.
- `87.05` — Identify actual bottlenecks.
- `87.06` — Establish existing account compatibility baseline.
- `87.07` — Critical authorization defects.
- `87.08` — Secret exposure prevention.
- `87.09` — Unsafe input handling.
- `87.10` — Safe request protection.
- `87.11` — Other confirmed critical implementation defects.
- `87.12` — Rendering.
- `87.13` — Bundles.
- `87.14` — Images.
- `87.15` — Request deduplication.
- `87.16` — Loading states.
- `87.17` — Network efficiency.
- `87.18` — Query improvements.
- `87.19` — Efficient read models.
- `87.20` — Pagination.
- `87.21` — Connection handling.
- `87.22` — Cache isolation.
- `87.23` — Cache invalidation.
- `87.24` — Execution-plan analysis.
- `87.25` — Index recommendations.
- `87.26` — Versioned migration preparation.
- `87.27` — Approval gate.
- `87.28` — Post-approval implementation and verification.
- `87.29` — Backward-compatible password policy.
- `87.30` — Login protection.
- `87.31` — MFA support.
- `87.32` — Sensitive-action reauthentication.
- `87.33` — Session architecture.
- `87.34` — Account compatibility verification.
- `87.35` — Security headers.
- `87.36` — Rate limiting.
- `87.37` — File protection.
- `87.38` — Malware scanning.
- `87.39` — Database security.
- `87.40` — Payment security.
- `87.41` — Analytics security.
- `87.42` — Monitoring and retention.
- `87.43` — Dependency audits.
- `87.44` — Security tests.
- `87.45` — CI configuration.
- `87.46` — Final benchmarks.
- `87.47` — Functional regression.
- `87.48` — Control-by-control compliance matrix.
- `87.49` — Before-and-after measurements.
- `87.50` — Remaining limitations.
- `87.51` — Final readiness assessment.
- `87.52` — Do not skip baseline measurement.
- `87.53` — Do not perform high-risk changes without rollback and verification plans.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-88"></a>
## Point 88. Explicit approval requirements

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

The following require separate project-lead approval:

- Applying database migrations.
- Creating or dropping indexes in the hosted database.
- Changing database privileges.
- Changing RLS policies.
- Changing production Supabase Auth configuration.
- Enforcing mandatory MFA on existing users.
- Authentication architecture migrations that could invalidate sessions.
- Global session revocation.
- Credential rotation.
- Creating additional hosted accounts.
- Adding paid infrastructure.
- Introducing new infrastructure services.
- Executing destructive retention operations.
- Restoring database backups.
- Production deployment.
- Genuine payments or refunds.

Prepare exact proposals for these operations.

Continue independent authorized work while awaiting approval.

Do not repeatedly request approval for routine non-destructive development and testing.

### Individual subrequirements

- `88.01` — The following require separate project-lead approval:
- `88.02` — Applying database migrations.
- `88.03` — Creating or dropping indexes in the hosted database.
- `88.04` — Changing database privileges.
- `88.05` — Changing RLS policies.
- `88.06` — Changing production Supabase Auth configuration.
- `88.07` — Enforcing mandatory MFA on existing users.
- `88.08` — Authentication architecture migrations that could invalidate sessions.
- `88.09` — Global session revocation.
- `88.10` — Credential rotation.
- `88.11` — Creating additional hosted accounts.
- `88.12` — Adding paid infrastructure.
- `88.13` — Introducing new infrastructure services.
- `88.14` — Executing destructive retention operations.
- `88.15` — Restoring database backups.
- `88.16` — Production deployment.
- `88.17` — Genuine payments or refunds.
- `88.18` — Prepare exact proposals for these operations.
- `88.19` — Continue independent authorized work while awaiting approval.
- `88.20` — Do not repeatedly request approval for routine non-destructive development and testing.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-89"></a>
## Point 89. Permanent operational restrictions

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** No further implementation for this bounded documentary/design obligation. Operational activation and unrelated feature gaps remain independently classified.
**Remaining verification:** Document/source and applicable fixtures reconciled; maintain this contract for subsequent changes.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Git remains strictly read-only for Codex.

Do not:

- Stage.
- Commit.
- Push.
- Pull.
- Fetch.
- Merge.
- Rebase.
- Reset.
- Stash.
- Switch branches.
- Checkout branches.
- Create branches.
- Create pull requests.
- Deploy.

Do not:

- Reset the database.
- Replay migrations.
- Modify genuine password hashes.
- Delete existing accounts.
- Expose credentials.
- Weaken authorization.
- Disable TLS.
- Fabricate performance evidence.
- Fabricate security compliance.
- Modify genuine payment history.
- Modify showcase datasets unnecessarily.
- Enable disabled lifecycle writes.
- Introduce unrelated marketplace features.

Preserve the eleven existing academic figures.

Preserve all existing genuine records and previously authorized showcase records.

### Individual subrequirements

- `89.01` — Git remains strictly read-only for Codex.
- `89.02` — Do not:
- `89.03` — Stage.
- `89.04` — Commit.
- `89.05` — Push.
- `89.06` — Pull.
- `89.07` — Fetch.
- `89.08` — Merge.
- `89.09` — Rebase.
- `89.10` — Reset.
- `89.11` — Stash.
- `89.12` — Switch branches.
- `89.13` — Checkout branches.
- `89.14` — Create branches.
- `89.15` — Create pull requests.
- `89.16` — Deploy.
- `89.17` — Do not:
- `89.18` — Reset the database.
- `89.19` — Replay migrations.
- `89.20` — Modify genuine password hashes.
- `89.21` — Delete existing accounts.
- `89.22` — Expose credentials.
- `89.23` — Weaken authorization.
- `89.24` — Disable TLS.
- `89.25` — Fabricate performance evidence.
- `89.26` — Fabricate security compliance.
- `89.27` — Modify genuine payment history.
- `89.28` — Modify showcase datasets unnecessarily.
- `89.29` — Enable disabled lifecycle writes.
- `89.30` — Introduce unrelated marketplace features.
- `89.31` — Preserve the eleven existing academic figures.
- `89.32` — Preserve all existing genuine records and previously authorized showcase records.

**Subrequirement acceptance:** All clauses for this bounded documentary/design or continuing-constraint point are supported by the cited evidence. Operational deployment is not implied.


<a id="point-90"></a>
## Point 90. Required technical documentation

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** All recommended technical reports exist and current source/flow/security/academic documents are synchronized; artifacts external and secret guards bounded. See NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md section R and continuation-final-service-health.json.

**Remaining implementation:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Remaining verification:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Create or update appropriate documentation under the existing repository structure.

Recommended deliverables:

docs/performance/PERFORMANCE_BASELINE.md

docs/performance/FRONTEND_PERFORMANCE_OPTIMIZATION.md

docs/performance/BACKEND_AND_CRUD_OPTIMIZATION.md

docs/performance/CACHING_ARCHITECTURE.md

docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md

docs/database/INDEXING_AND_PERFORMANCE.md

docs/security/SECURITY_IMPLEMENTATION_TRACKER.md

docs/security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv

docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md

docs/security/SESSION_AND_TOKEN_SECURITY.md

docs/security/FILE_AND_STORAGE_SECURITY.md

docs/security/MONITORING_BACKUP_AND_RETENTION.md

docs/security/FINAL_SECURITY_VERIFICATION.md

docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md

Reuse existing documents where they already serve these purposes.

Do not create unnecessary duplicate documentation.

Keep temporary benchmark artifacts, browser captures and generated test datasets outside the repository under:

F:\CONFLUMIX-DEMO\NON-FUNCTIONAL-VERIFICATION\

Never include secrets in reports.

### Individual subrequirements

- `90.01` — Create or update appropriate documentation under the existing repository structure.
- `90.02` — Recommended deliverables:
- `90.03` — docs/performance/PERFORMANCE_BASELINE.md
- `90.04` — docs/performance/FRONTEND_PERFORMANCE_OPTIMIZATION.md
- `90.05` — docs/performance/BACKEND_AND_CRUD_OPTIMIZATION.md
- `90.06` — docs/performance/CACHING_ARCHITECTURE.md
- `90.07` — docs/performance/FINAL_PERFORMANCE_BENCHMARKS.md
- `90.08` — docs/database/INDEXING_AND_PERFORMANCE.md
- `90.09` — docs/security/SECURITY_IMPLEMENTATION_TRACKER.md
- `90.10` — docs/security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv
- `90.11` — docs/security/AUTHENTICATION_AND_PASSWORD_SECURITY.md
- `90.12` — docs/security/SESSION_AND_TOKEN_SECURITY.md
- `90.13` — docs/security/FILE_AND_STORAGE_SECURITY.md
- `90.14` — docs/security/MONITORING_BACKUP_AND_RETENTION.md
- `90.15` — docs/security/FINAL_SECURITY_VERIFICATION.md
- `90.16` — docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md
- `90.17` — Reuse existing documents where they already serve these purposes.
- `90.18` — Do not create unnecessary duplicate documentation.
- `90.19` — Keep temporary benchmark artifacts, browser captures and generated test datasets outside the repository under:
- `90.20` — F:\CONFLUMIX-DEMO\NON-FUNCTIONAL-VERIFICATION\
- `90.21` — Never include secrets in reports.

**Subrequirement acceptance:** Reporting/lifecycle clauses completed with the cited executed evidence; no complete-feature or production-security certification implied.


<a id="point-91"></a>
## Point 91. Before-and-after performance report

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** All comparable samples, n, median/p95 and unfavorable observations must be retained. Missing historical detail/CRUD distributions cannot be reconstructed; incomplete-content paints must not be advertised as full-page speedups.
**Remaining verification:** Scope and work class A in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Provide actual measurements.

| Metric | Baseline | Optimized | Improvement | Environment |
|---|---:|---:|---:|---|
| Homepage loading | | | | |
| Marketplace discovery loading | | | | |
| Listing detail loading | | | | |
| Seller dashboard loading | | | | |
| Analytical dashboard loading | | | | |
| Public API median latency | | | | |
| Public API p95 latency | | | | |
| CRUD API p95 latency | | | | |
| Database query execution | | | | |
| Cache hit latency | | | | |
| JavaScript transfer size | | | | |
| Image transfer size | | | | |
| Request count | | | | |
| Memory consumption | | | | |

Include actual sample counts.

Report performance regressions as well as improvements.

Do not omit metrics merely because they failed to improve.

### Individual subrequirements

- `91.01` — Provide actual measurements.
- `91.02` — Include actual sample counts.
- `91.03` — Report performance regressions as well as improvements.
- `91.04` — Do not omit metrics merely because they failed to improve.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-92"></a>
## Point 92. Final security compliance report

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** The247-control CSV, exact Word-body verifier and final18-section table record every status, applicability, approval/external split and limitation; no100percent claim. See NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md section R and continuation-final-service-health.json.

**Remaining implementation:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Remaining verification:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Reconcile every actual numbered control from Conflumix_Security.docx.

Report:

- Total controls identified.
- Applicable controls.
- Non-applicable controls with justification.
- Implemented and verified controls.
- Implemented but unverified controls.
- Partially implemented controls.
- Unimplemented controls.
- Approval-dependent controls.
- External infrastructure-dependent controls.

Provide section-wise counts across all 18 sections.

Do not claim 100 percent compliance unless every applicable control is implemented and appropriately verified.

Do not classify an unavailable security service as operational.

Do not conceal remaining gaps.

### Individual subrequirements

- `92.01` — Reconcile every actual numbered control from Conflumix_Security.docx.
- `92.02` — Report:
- `92.03` — Total controls identified.
- `92.04` — Applicable controls.
- `92.05` — Non-applicable controls with justification.
- `92.06` — Implemented and verified controls.
- `92.07` — Implemented but unverified controls.
- `92.08` — Partially implemented controls.
- `92.09` — Unimplemented controls.
- `92.10` — Approval-dependent controls.
- `92.11` — External infrastructure-dependent controls.
- `92.12` — Provide section-wise counts across all 18 sections.
- `92.13` — Do not claim 100 percent compliance unless every applicable control is implemented and appropriately verified.
- `92.14` — Do not classify an unavailable security service as operational.
- `92.15` — Do not conceal remaining gaps.

**Subrequirement acceptance:** Reporting/lifecycle clauses completed with the cited executed evidence; no complete-feature or production-security certification implied.


<a id="point-93"></a>
## Point 93. Final account compatibility report

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Configurations04/05 current scoped evidence: docs/security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md; CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md. Historical checks below remain scoped: Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** Separate Configuration04/05 reports document exact existing-role/password compatibility, source/fixture/genuine verification, encryption/retirement and remaining Google/MFA/recovery limitations. Unavailable provider transitions are not reported accepted.
**Remaining verification:** Scope and work class B,H in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

Provide a separate report confirming:

- Previously working accounts identified.
- Accounts successfully verified before changes.
- Accounts successfully verified after changes.
- Google OAuth compatibility.
- Email/password compatibility.
- Legacy password compatibility.
- Existing seller authorization.
- Existing organization authorization.
- Existing FORGE roles.
- Existing local demonstration authentication.
- Remaining authentication blockers.

Do not include passwords or authentication tokens.

The project lead's existing accounts must remain accessible.

### Individual subrequirements

- `93.01` — Provide a separate report confirming:
- `93.02` — Previously working accounts identified.
- `93.03` — Accounts successfully verified before changes.
- `93.04` — Accounts successfully verified after changes.
- `93.05` — Google OAuth compatibility.
- `93.06` — Email/password compatibility.
- `93.07` — Legacy password compatibility.
- `93.08` — Existing seller authorization.
- `93.09` — Existing organization authorization.
- `93.10` — Existing FORGE roles.
- `93.11` — Existing local demonstration authentication.
- `93.12` — Remaining authentication blockers.
- `93.13` — Do not include passwords or authentication tokens.
- `93.14` — The project lead's existing accounts must remain accessible.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


<a id="point-94"></a>
## Point 94. Final handover format

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** The final A-S handover contains the requested A-P results, separate readiness verdicts, files, approvals, counts and failed/successful observations. See NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md section R and continuation-final-service-health.json.

**Remaining implementation:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Remaining verification:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Provide the final response using the following structure.

### A. Executive result

State the actual overall completion status.

### B. Baseline findings

Report the principal measured performance bottlenecks and security gaps.

### C. Frontend performance

Report actual changes and before-and-after measurements.

### D. Backend and CRUD performance

Report query improvements, request improvements, transaction efficiency and connection handling.

### E. Database indexing

Report existing indexes reviewed, proposed indexes, approved applied migrations and measured query improvements.

### F. Caching

Report cache layers, cache keys, TTL values, invalidation and isolation tests.

### G. Authentication and password security

Report new password policy, backward compatibility, MFA, reauthentication, session protection and revocation.

### H. Existing account preservation

Explicitly state whether previously working accounts remain accessible.

### I. Security blueprint compliance

Report every section's final compliance status and overall counts.

### J. File, storage and malware protection

Report actual scanning capability and verification status.

### K. Monitoring, backup and retention

Report actual implementation and operational verification.

### L. Automated verification

Report actual test counts, builds, dependency audits and security checks.

### M. Changed files

List modified files and their purposes.

### N. Pending approvals

List exact proposed migrations, provider configuration changes or infrastructure decisions awaiting approval.

### O. Remaining limitations

Disclose all unresolved defects, external dependencies and unverified requirements.

### P. Final readiness

Provide separate verdicts for:

- Frontend performance.
- Backend performance.
- Database efficiency.
- Authentication security.
- Application security.
- Database security.
- Network security.
- Analytical performance.
- Operational reliability.
- Software Engineering evaluation.
- Computer Networks evaluation.
- Data Science evaluation.
- Production readiness.

### Individual subrequirements

- `94.01` — Provide the final response using the following structure.
- `94.02` — State the actual overall completion status.
- `94.03` — Report the principal measured performance bottlenecks and security gaps.
- `94.04` — Report actual changes and before-and-after measurements.
- `94.05` — Report query improvements, request improvements, transaction efficiency and connection handling.
- `94.06` — Report existing indexes reviewed, proposed indexes, approved applied migrations and measured query improvements.
- `94.07` — Report cache layers, cache keys, TTL values, invalidation and isolation tests.
- `94.08` — Report new password policy, backward compatibility, MFA, reauthentication, session protection and revocation.
- `94.09` — Explicitly state whether previously working accounts remain accessible.
- `94.10` — Report every section's final compliance status and overall counts.
- `94.11` — Report actual scanning capability and verification status.
- `94.12` — Report actual implementation and operational verification.
- `94.13` — Report actual test counts, builds, dependency audits and security checks.
- `94.14` — List modified files and their purposes.
- `94.15` — List exact proposed migrations, provider configuration changes or infrastructure decisions awaiting approval.
- `94.16` — Disclose all unresolved defects, external dependencies and unverified requirements.
- `94.17` — Provide separate verdicts for:
- `94.18` — Frontend performance.
- `94.19` — Backend performance.
- `94.20` — Database efficiency.
- `94.21` — Authentication security.
- `94.22` — Application security.
- `94.23` — Database security.
- `94.24` — Network security.
- `94.25` — Analytical performance.
- `94.26` — Operational reliability.
- `94.27` — Software Engineering evaluation.
- `94.28` — Computer Networks evaluation.
- `94.29` — Data Science evaluation.
- `94.30` — Production readiness.

**Subrequirement acceptance:** Reporting/lifecycle clauses completed with the cited executed evidence; no complete-feature or production-security certification implied.


<a id="point-95"></a>
## Point 95. Final service health

**Current implementation status:** COMPLETE AND VERIFIED.
**Final acceptance status:** COMPLETE AND VERIFIED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Final snapshot2026-12-29T18:26:45Z: web3000/API5000/DBreadiness/Python8000 all200; temporary3100 verified stopped; no benchmark context left running. See NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md section R and continuation-final-service-health.json.

**Remaining implementation:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Remaining verification:** None for this bounded reporting/current-health obligation. Feature/operational gaps remain independently classified; current health is not future availability.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

### Original requirement (verbatim)

Leave the established normal CONFLUMIX development services running:

Frontend:
http://localhost:3000

ASP.NET Core API:
http://localhost:5000

Python analytics:
http://localhost:8000

Verify final service health and database connectivity.

Stop temporary verification instances when no longer needed.

Do not leave unnecessary background benchmark processes running.

Do not silently replace the normal development environment.

### Individual subrequirements

- `95.01` — Leave the established normal CONFLUMIX development services running:
- `95.02` — Frontend:
- `95.03` — http://localhost:3000
- `95.04` — ASP.NET Core API:
- `95.05` — http://localhost:5000
- `95.06` — Python analytics:
- `95.07` — http://localhost:8000
- `95.08` — Verify final service health and database connectivity.
- `95.09` — Stop temporary verification instances when no longer needed.
- `95.10` — Do not leave unnecessary background benchmark processes running.
- `95.11` — Do not silently replace the normal development environment.

**Subrequirement acceptance:** Reporting/lifecycle clauses completed with the cited executed evidence; no complete-feature or production-security certification implied.


<a id="point-96"></a>
## Point 96. Final acceptance principles

**Current implementation status:** PARTIALLY IMPLEMENTED.
**Final acceptance status:** PARTIALLY IMPLEMENTED.

**Actual source evidence:** docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; both independent ledgers; NON_FUNCTIONAL_PENDING_APPROVALS.md.
**Actual verification evidence:** Exact96 source requirement bodies and247 Word controls retained; build/lint/Python/browser/DB evidence listed in final handover. External filenames are under the approved verification directory.

**Remaining implementation:** The original assignment remains partially accepted. Measured gains and local source/test completion do not establish hosted provider enforcement, real AV, tested recovery, global BFF/revocation or production readiness.
**Remaining verification:** Scope and work class R,H,I in NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md; no implied acceptance of unexecuted clauses.
**Approval / external dependencies:** No approval required for routine source/test work. Any actual hosted/schema/session-invalidation/deployment gate remains separate.

**30 December evidence:** See NON_FUNCTIONAL_PARTIAL_POINT_REVIEW.md and the current A-M handover for exact continuation results; source/fixture/hosted/rollout evidence remain separate.

### Original requirement (verbatim)

The assignment is successful only when improvements are measurable, security controls are traceable, existing functionality remains intact and existing accounts remain accessible.

Do not optimize by weakening correctness.

Do not improve security by unnecessarily locking out existing users.

Do not improve caching by exposing private information.

Do not improve database reads by creating excessive indexes that damage write performance.

Do not improve frontend loading by hiding legitimate failures.

Do not claim complete security compliance without evidence.

Proceed autonomously within the approved scope.

Use controlled phases and preserve rollback capability.

Escalate only genuine approval-dependent decisions.

Complete the full non-functional engineering assignment and stop after the final verified handover.

### Individual subrequirements

- `96.01` — The assignment is successful only when improvements are measurable, security controls are traceable, existing functionality remains intact and existing accounts remain accessible.
- `96.02` — Do not optimize by weakening correctness.
- `96.03` — Do not improve security by unnecessarily locking out existing users.
- `96.04` — Do not improve caching by exposing private information.
- `96.05` — Do not improve database reads by creating excessive indexes that damage write performance.
- `96.06` — Do not improve frontend loading by hiding legitimate failures.
- `96.07` — Do not claim complete security compliance without evidence.
- `96.08` — Proceed autonomously within the approved scope.
- `96.09` — Use controlled phases and preserve rollback capability.
- `96.10` — Escalate only genuine approval-dependent decisions.
- `96.11` — Complete the full non-functional engineering assignment and stop after the final verified handover.

**Subrequirement acceptance:** Unclosed clauses remain unverified or incomplete; this entire point is not accepted. Add per-clause closure evidence as work proceeds.


## Configuration 01 evidence - 30 December 2026

Local User Secrets now use VerifyFull and the downloaded official CA after successful independent preflight. Positive chain/hostname and wrong-CA/wrong-name rejection passed before and after activation; restricted identity, runtime pool4/session5432 and non-TLS settings remain. Four-mode rollback-only SQL CRUD passed without residual rows. Detailed latency, actual account/service outcomes and separate backend ssl=false are in [Configuration 01](../security/CONFIGURATION_01_DATABASE_TLS.md). This updates transport clauses (including59.03/59.12/59.16), not whole-point completion. Hosted enforcement and other-machine/client validation remain open. Counts stay23complete/71partial/2blocked; original96 requirements are unchanged.


## Configuration 03 evidence - 30 December 2026

Fresh MCP and restricted VerifyFull indexing preflight PASS; candidate/retained definitions, dependencies, constraints and retained plan match. Removal is NOT EXECUTED: the lead request section6 requires prior approval of a safe standalone concurrent-DDL/history-reconciliation procedure, now concretely proposed. Point22 remains its prior selection/evaluation acceptance; totals23complete/71partial/2blocked unchanged. Lead-reported hosted auth decisions: min8, emailOTP600s, existing rate/session limits retained, TOTP enabled with genuine MFA acceptance pending, CAPTCHA deferred, leaked-password protection unavailable on current plan. These are not independently verified provider/factor tests. [Exact A-L handover and approval gate](../database/CONFIGURATION_03_INDEXING_HANDOVER.md).


## Configurations 04 and 05 - 30 December 2026

Index selection/evaluation complete; removal deferred by lead, both indexes/83history entries preserved. Local services restored through the established launcher with VerifyFull/pool4. Three existing DPAPI-backed accounts and ten browser workspace observations pass; exact evidence, hosted-vs-lead-reported settings, isolated tests, no-mutation limitations and one consolidated lead procedure are in [Configuration04](../security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md) and [Configuration05](../security/CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md). Local plaintext password fields are retired only after genuine acceptance; no provider/password/factor/Git/schema/payment/deployment change. Whole-point totals23complete/71partial/2blocked unchanged; original96bodies preserved.


## Configuration07 evidence — 30 December2026

Points45/48/51/68 receive additional scoped evidence, not completion: fresh read-only catalogue115app tables/25RLS/90without; no effective app/ref browser schema+table or column access; all167tables plus18application/analytics views classified. Actual ASP.NET/JWT revocation middleware passes207isolated assertions;18ADO protocol assertions do not prove PostgreSQL RLS/pooling. Exact v01 pilot/function/rollback/preflight SQL prepared outside automatic migrations. No compatible isolated PostgreSQL; real policy/function execution, installed overhead, consumer/writer/provider integration and hosted activation remain open. Existing live routes are unmarked and the guard defaults off. No genuine session invalidation. See [RLS report](../security/CONFIGURATION_07_ROW_LEVEL_SECURITY.md) and [revocation report](../security/CONFIGURATION_07_SESSION_REVOCATION.md). Original96bodies and totals23complete/71partial/2blocked unchanged; Configuration06 operational backup remains deferred.


## Configuration08 evidence — 31 December2026 PKT

Points45–48/51 and applicable CSRF/cookie/proxy/performance clauses receive scoped evidence only. Actual Next default-off HttpOnly BFF boundary implemented with isolated per-session Supabase SDK, CSRF, explicit upstream/method mappings, bounded buffered media, serialized refresh and canonical Host handling.110synthetic boundary assertions pass; real3account/marketplace/latency checks110of111pass, plus private-document supplement23of24pass. Both failures are the same pre-existing HAVEN matching freshness503. API Release/typecheck/lint(0errors/5existing warnings)/production build pass. Existing browser-token path remains active; no global HttpOnly acceptance or genuine Google/MFA/recovery/upload/logout claim. Matching error classification preserves exact120s gate; operational cycle/optimization approval remains. See [Configuration08](../security/CONFIGURATION_08_HTTPONLY_AND_BFF.md). Original96bodies and23complete/71partial/2blocked totals unchanged. Config07RLS/revocation inactive; Config06operational backup deferred.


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


### Configuration10 evidence — 31 December 2026

Points73/74/75/77 retain their original bodies and classifications. Added a sanitized framework/application console boundary, request correlation, bounded local alert thresholds/cooldown/recovery, and read-only grouped retention previews. Provider-wide audit/central delivery, retention activation and operational backup remain incomplete. See docs/security/MONITORING_BACKUP_AND_RETENTION.md#configuration10--31-december-2026; isolated tests and restricted aggregate observations are not whole-platform acceptance.


## Configuration11 individual reassessment — 1 January 2027

All96 IDs were reassessed against their original clauses and accumulated Configuration01–10 evidence. Source locations, applicable scope and individual outstanding clauses/approvals remain in each original point block; the table below assigns the fresh integrated evidence and its explicit limits to every point. No Ledger A status changed:23complete/71partial/2blocked. In particular, point77 was already complete as retention preparation; destructive retention and recovery were never implied. Broad performance/authentication/CRUD/security requirements remain partial despite passing sampled reads.

| Evidence group | Configuration11 verification / additional acceptance needed |
|---|---|
| process | Repository/history, original Word/ledger reconciliation and existing workflow/security documentation reviewed; no Git integration or deployment performed. |
| performance | Production build and bounded live/client observations reviewed with prior baselines; whole-site field metrics, paired CRUD distributions and deployed capacity remain unverified. |
| database | Restricted VerifyFull READ ONLY catalog:115 app tables,25 RLS tables,0 browser SELECT grants,859 validated constraints/332 foreign keys; current privileged migration/Storage/default-grant inventory unavailable. |
| cache | Python435 numerical/cache tests and frontend identity/metadata isolation regressions; genuine private GETs use private/no-store. Complete distributed/mutation/role-change coherence remains unverified. |
| identity | Three genuine DPAPI password identities and API/workspace reads passed; Config04 provider refresh/logout evidence retained. Interactive Google, genuine MFA/recovery and global revocation remain unverified/deferred. |
| boundary | JWT/request-protection/access-isolation and marketplace policy fixtures plus bounded live anonymous denials; exhaustive privileged/IDOR mutations and deployed HTTPS/CORS remain unverified. |
| uploads | UploadScanning55, private-media8 and existing Config09 evidence reviewed; real AV signatures/EICAR, durable quarantine and isolated full Storage mutation acceptance remain unavailable. |
| analytics | Complete Python435 tests cover all four modes, numerical equivalence, chart and cache boundaries; no new AI/ML integration, statistical formula or evaluator change. |
| payments | Safepay shared contract32 intercepted-provider assertions; no genuine payment/refund/webhook receipt or financial mutation acceptance repeated. |
| operations | Safe telemetry70 assertions, operational18 and Python monitoring fixtures; HAVEN19 matching+19 analytics GETs all200 over364.236s. External alert receipt, immutable audits and provider logs remain incomplete. |
| recovery | Config06 architecture/metadata/synthetic evidence reviewed; native encrypted export, approved destination and isolated restore/RPO/RTO remain deferred. |
| retention | Config10 category inventory, proposed review windows and pure read-only planner tested; no cleanup/deletion/archival schedule activated and no approved operational recovery established. |
| deployment | Production source build and Deployment29 configuration/scope assertions pass; no deployed HTTPS/header/secret acceptance, Docker runtime, hosting entitlement or provider-dashboard change was verified. |
| dependencies | Official npm/NuGet/PyPI and maintainer evidence rechecked:semver patched;9moderate npm findings and unpublished Pillow patch remain. Source/lock integrity does not certify all supply-chain/hosting permissions. |
| conditional | Descriptive Pandas/NumPy/Matplotlib service and application dependency/endpoint inventory inspected; no application AI/LLM/model feature. Conditional AI controls remain inapplicable. |
| integrated | Config11 integrated evidence in NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md; passing reads/fixtures do not establish unexecuted business mutations, full provider coverage or production readiness. |

| Point ID | Final classification | Evidence group |
|---:|---|---|
| 1 | COMPLETE AND VERIFIED | process |
| 2 | COMPLETE AND VERIFIED | process |
| 3 | COMPLETE AND VERIFIED | process |
| 4 | COMPLETE AND VERIFIED | process |
| 5 | PARTIALLY IMPLEMENTED | performance |
| 6 | PARTIALLY IMPLEMENTED | performance |
| 7 | PARTIALLY IMPLEMENTED | performance |
| 8 | PARTIALLY IMPLEMENTED | performance |
| 9 | COMPLETE AND VERIFIED | process |
| 10 | PARTIALLY IMPLEMENTED | performance |
| 11 | PARTIALLY IMPLEMENTED | performance |
| 12 | PARTIALLY IMPLEMENTED | performance |
| 13 | PARTIALLY IMPLEMENTED | performance |
| 14 | PARTIALLY IMPLEMENTED | performance |
| 15 | PARTIALLY IMPLEMENTED | performance |
| 16 | PARTIALLY IMPLEMENTED | performance |
| 17 | PARTIALLY IMPLEMENTED | performance |
| 18 | PARTIALLY IMPLEMENTED | performance |
| 19 | PARTIALLY IMPLEMENTED | database |
| 20 | PARTIALLY IMPLEMENTED | database |
| 21 | PARTIALLY IMPLEMENTED | database |
| 22 | COMPLETE AND VERIFIED | database |
| 23 | COMPLETE AND VERIFIED | database |
| 24 | PARTIALLY IMPLEMENTED | database |
| 25 | PARTIALLY IMPLEMENTED | database |
| 26 | PARTIALLY IMPLEMENTED | database |
| 27 | PARTIALLY IMPLEMENTED | database |
| 28 | PARTIALLY IMPLEMENTED | database |
| 29 | COMPLETE AND VERIFIED | cache |
| 30 | COMPLETE AND VERIFIED | cache |
| 31 | COMPLETE AND VERIFIED | cache |
| 32 | PARTIALLY IMPLEMENTED | cache |
| 33 | COMPLETE AND VERIFIED | cache |
| 34 | PARTIALLY IMPLEMENTED | cache |
| 35 | PARTIALLY IMPLEMENTED | cache |
| 36 | PARTIALLY IMPLEMENTED | identity |
| 37 | PARTIALLY IMPLEMENTED | identity |
| 38 | PARTIALLY IMPLEMENTED | identity |
| 39 | COMPLETE AND VERIFIED | identity |
| 40 | COMPLETE AND VERIFIED | identity |
| 41 | PARTIALLY IMPLEMENTED | identity |
| 42 | PARTIALLY IMPLEMENTED | identity |
| 43 | PARTIALLY IMPLEMENTED | identity |
| 44 | PARTIALLY IMPLEMENTED | identity |
| 45 | PARTIALLY IMPLEMENTED | identity |
| 46 | PARTIALLY IMPLEMENTED | identity |
| 47 | PARTIALLY IMPLEMENTED | identity |
| 48 | PARTIALLY IMPLEMENTED | identity |
| 49 | PARTIALLY IMPLEMENTED | identity |
| 50 | PARTIALLY IMPLEMENTED | boundary |
| 51 | PARTIALLY IMPLEMENTED | boundary |
| 52 | PARTIALLY IMPLEMENTED | boundary |
| 53 | PARTIALLY IMPLEMENTED | boundary |
| 54 | PARTIALLY IMPLEMENTED | boundary |
| 55 | PARTIALLY IMPLEMENTED | boundary |
| 56 | PARTIALLY IMPLEMENTED | boundary |
| 57 | PARTIALLY IMPLEMENTED | boundary |
| 58 | PARTIALLY IMPLEMENTED | boundary |
| 59 | PARTIALLY IMPLEMENTED | boundary |
| 60 | PARTIALLY IMPLEMENTED | uploads |
| 61 | PARTIALLY IMPLEMENTED | uploads |
| 62 | BLOCKED — APPROVAL REQUIRED | uploads |
| 63 | PARTIALLY IMPLEMENTED | uploads |
| 64 | COMPLETE AND VERIFIED | analytics |
| 65 | PARTIALLY IMPLEMENTED | analytics |
| 66 | PARTIALLY IMPLEMENTED | payments |
| 67 | PARTIALLY IMPLEMENTED | database |
| 68 | COMPLETE AND VERIFIED | database |
| 69 | PARTIALLY IMPLEMENTED | identity |
| 70 | PARTIALLY IMPLEMENTED | operations |
| 71 | PARTIALLY IMPLEMENTED | operations |
| 72 | PARTIALLY IMPLEMENTED | operations |
| 73 | PARTIALLY IMPLEMENTED | operations |
| 74 | PARTIALLY IMPLEMENTED | operations |
| 75 | PARTIALLY IMPLEMENTED | operations |
| 76 | BLOCKED — EXTERNAL DEPENDENCY | recovery |
| 77 | COMPLETE AND VERIFIED | retention |
| 78 | PARTIALLY IMPLEMENTED | dependencies |
| 79 | COMPLETE AND VERIFIED | process |
| 80 | PARTIALLY IMPLEMENTED | integrated |
| 81 | PARTIALLY IMPLEMENTED | identity |
| 82 | PARTIALLY IMPLEMENTED | identity |
| 83 | PARTIALLY IMPLEMENTED | integrated |
| 84 | PARTIALLY IMPLEMENTED | performance |
| 85 | PARTIALLY IMPLEMENTED | performance |
| 86 | PARTIALLY IMPLEMENTED | integrated |
| 87 | PARTIALLY IMPLEMENTED | process |
| 88 | COMPLETE AND VERIFIED | process |
| 89 | COMPLETE AND VERIFIED | process |
| 90 | COMPLETE AND VERIFIED | process |
| 91 | PARTIALLY IMPLEMENTED | performance |
| 92 | COMPLETE AND VERIFIED | process |
| 93 | PARTIALLY IMPLEMENTED | identity |
| 94 | COMPLETE AND VERIFIED | process |
| 95 | COMPLETE AND VERIFIED | operations |
| 96 | PARTIALLY IMPLEMENTED | integrated |

Reproducible commands, exact failures, marketplace coverage, manual gates and the separate247-control transition are recorded in [the integrated handover](NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration11-integrated-acceptance--1-january-2027). Original requirements, subrequirement IDs and historical results are unchanged.

## Configuration12 preservation checkpoint — 1 January2027

All96original requirement bodies remain exact and totals23complete/71partial/
2blocked remain unchanged. Live main retains these classifications but lost the
Configuration11evidence appendix; recover it through the lead-prepared integration
procedure. No new whole-point acceptance is inferred from58merged PRs or passing
builds. See the existing non-functional handover's Configuration12section.
