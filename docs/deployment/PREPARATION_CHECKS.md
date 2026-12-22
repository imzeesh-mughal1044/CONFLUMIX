# Deployment preparation checks — 21 December 2026

Baseline: integrated local `main`, commit `8cedeb1`, initially clean. Changes remain in the working tree for lead review. No Git write, deployment, migration, plan change, payment or demonstration-record modification occurred.

Final handover inspection: **22 December 2026**, after the session resumed. All check results below retain their original21 December evidence; no comprehensive suite was repeated. The generated Next development type paths were restored after the isolated build. The updated Next CLI also appended its standard upgrade-reminder block to `apps/web/AGENTS.md`; this generated change remains visible for lead review.

| Targeted check | Result |
| --- | --- |
| API isolated build | PASS, zero warnings/errors |
| Production configuration and named analytical HTTP client | PASS, 26 assertions: HTTPS, exact CORS, lifecycle disabled, session5432/TLS/restricted role settings, cap4, key isolation and refused redirects |
| Analytics access and health tests | PASS, five tests: correct/missing/wrong key, private docs, fail-closed production/native Render defaults, unchanged local development |
| Spreadsheet CSV/XLSX regression | PASS, 12 assertions using real workbook bytes, quoted CSV, validation and literal export |
| Frontend Vercel environment guards | PASS, seven assertions, including rejected localhost/missing configuration and secret-key prefix |
| Frontend TypeScript | PASS |
| Frontend lint | PASS, zero errors; five existing warnings |
| Frontend production build | PASS, Next.js16.5.3, exit0, all119 static pages; verification output isolated from the running development server |
| Hosted showcase persistence | PASS, 20 current record reads and nine image reads; no source image files opened. [Sanitized evidence](evidence/showcase-persistence.json) |
| npm audit, before → after remediation | 19 findings (1 critical / 3 high / 15 moderate) → 14 moderate, zero high/critical. Next.js/eslint-config-next updated together to 16.5.3; vulnerable `xlsx` removed; pinned unzipper0.12.5 and cross-spawn7.1.1 |
| NuGet advisory query | No vulnerable package entries returned by current API/transitive audit. Initial sandbox lookup failed; separate authorized network lookup completed. Deployment test restore retained a NU1900 lookup warning from its sandbox run; its rule assertions passed |
| Python runtime dependency closure | PyPI version vulnerability feed: zero reported vulnerable packages, zero lookup errors. Does not scan container OS/base-image vulnerabilities |
| Docker build | NOT RUN: Docker executable unavailable; no Linux runtime/container memory claim |
| Deployed URLs/CORS/OAuth/Sandbox callbacks | NOT RUN: deployment is not authorized by this preparation request; exact dashboard changes are in the guide |

## Dependency decisions and remaining advisories

Current npm residual findings affect `@typescript-eslint/*`, `typescript-eslint`, `semver`, `minimatch`, `archiver`, `archiver-utils`, `glob`, `zip-stream`, `uuid` and `exceljs`. These **14 moderate** findings are not represented as fixed. Audit suggests incompatible ExcelJS downgrades for some transitive chains; these were not applied. Website workbook handling uses the existing browser library; it does not expose archiver/CLI filesystem operations as a server upload endpoint. This bounds the known deployment exposure but does not constitute a blanket waiver for every dependency finding. Container/base-image and provider-side scanners remain launch gates.

The official fixed SheetJS tarball was refused by the package manager's remote-package policy. That policy was not disabled. TROVE now reuses the existing ExcelJS library for CSV/XLSX I/O; no new runtime library was added. The patched unzipper contains an optional S3 adapter. Next's documented `serverExternalPackages` configuration keeps ExcelJS's unused Node-only adapter out of server bundles; no unused AWS SDK was installed. Browser builds retain ExcelJS's browser entry. The first post-patch build exposed this issue; its failing result is superseded only after a successful final build.

## Persistence and laptop independence

The 20 primary records and nine persistent media references were re-read using the two existing approved accounts, the current API and hosted Supabase Storage. One TROVE listing remains an owner-only draft. The first bounded probe used the wrong FORGE detail route and received405; the corrected existing `/api/tasks/public/{identifier}` route completed the check. No record was created, deleted, rewritten or published.

No local source-photo folder, browser profile or Windows path was used to serve the image bytes. This proves current hosted persistence through the configured local gateway; it does **not** prove that Render can yet reach Supabase or that its final proxy origins are configured. Those checks require the final hosted URLs after the lead deploys.

## Scope and academic traceability

All existing marketplace and analytical pages retain their routes and computations. DSA/category/hierarchy/numeric filtering and descriptive Python calculations are unchanged; this group adds deployment configuration and access control, not new algorithms or fabricated data. Database constraints/RLS/runtime roles and existing financial/lifecycle rules remain unchanged. Security evidence: production URL/key/topology validation and secret separation. Computer Networks evidence: assigned0.0.0.0/PORT listeners, HTTPS service boundaries, exact CORS/OAuth/provider callback settings. Software Engineering evidence: reproducible Docker/configuration instructions and targeted regression checks. New hosted network, container resource and dashboard acceptance remain unavailable until deployment.

Selected safe logs and audit summaries are in `evidence/`; private scripts/configuration and credential values are excluded. No comprehensive marketplace suite was repeated. Current service health/ports must be recorded at completion; existing developer services are reused, not restarted.

Final service inspection: [service-health.json](evidence/service-health.json) records no listeners on3000/5000/8000 and failed local health requests. No temporary service was started or stopped by this preparation. Earlier successful source tests and hosted persistence reads are not a claim that local services are currently running. Actual hosted service checks remain pending deployment.
