# Organization Studio analytics and interface correction — 20 December 2026

**Final status: UI corrections and bounded regression checks passed. Stable end-to-end analytics acceptance remains blocked: the latest database-health request returned HTTP 503 after earlier successful runs.**

**Connectivity follow-up:** the startup defect and provider session-limit root cause are documented in [the targeted stabilization report](DATABASE_CONNECTIVITY_STABILIZATION_20261220.md). The earlier claimed6543 override was not effective; historical results below describe that earlier session.

## Outcome and data availability

Khidmat-e-Khalq (`0eeb2164-2d24-44c5-a336-6a4f6e82ba28`, owner `skill.learn1603@gmail.com`) has an active owner membership and a completed, eligible profile. Authenticity remains `unverified`; completion and verification have not been conflated.

Authorized hosted reads found **zero physical claims, financial contribution records, sponsorships and receipts** across their respective tables. Consequently, absence of records on the two reported pages is genuine following the earlier exact-fixture cleanup. No pagination or organization-scoping change was needed to make nonexistent records appear. All six published demonstration needs and the permanent community laptop retain their prior complete-row fingerprints. [Preservation evidence](evidence/haven-studio-20261220/record-preservation.json).

## Root causes and corrections

1. **Unavailable Python process.** Port 8000 had no listener and direct requests were refused. Restoring the existing FastAPI application corrected actual authenticated claim analytics requests: HTTP 200, `state=zero_observations`, `claimCount=0`, null approval rate, empty distributions. A health endpoint alone was not used as proof.
2. **A separate database/runtime failure under load.** Subsequent `/health/db` requests returned 503 while the API login held 15 database sessions (10 idle, three active, two idle in transaction). The identified local API was restarted through a helper intended to apply a transaction-pool override. Later connectivity diagnosis proved its PowerShell serialization was defective: it actually retained session5432 and the original pooling settings. Database health and actual contribution analytics then returned 200. No hosted configuration, credentials, schema or application database service was changed. The existing grouped launcher stopped its web sibling during recovery; the frontend was restored separately. Later monitoring also observed an Npgsql transport reset (Windows socket 10054: the remote host forcibly closed the connection), including after the process-only recovery. Therefore, 15 sessions are observed context, not proof that pool size alone explains every failure. This intermittent shared database transport issue is not declared permanently fixed; deployment connection settings and transport diagnosis remain a shared infrastructure decision for the lead.
3. **Developer wording and weak presentation.** Claims had vertically stacked controls and uncontained analytical charts; Contributions lacked an organization-level summary and useful filtering. Both now use genuine-data KPI cards, compact desktop toolbars, responsive controls, distinct section/card hierarchy, readable statuses, chart containers and actionable empty states. Analytical errors use understandable wording and never substitute analytical zeroes for an unavailable response. Matching and Need insights receive the same wording correction; matching insight retry now reissues its existing read request.
4. **Missing Claims presentation gate.** The Claims route used OrganizationShell without OrganizationGate. It now uses the existing completion/eligibility gate before mounting content, as Contributions already does. Backend participant predicates and all independent donor/seller routes remain unchanged.
5. **Retry isolation.** Claim insights clear previous data on a new request; matching insights clear prior observations on a failed request. Failure screens retain chart context without presenting a successful empty analytical summary. Claim and contribution operational counts are separate successful record reads.

The actual architecture is **React/Next page → authenticated ASP.NET endpoint → scoped PostgreSQL reads → Python POST → analytical response**. Python receives API-authorized records; this correction does not add a direct Python database connection. The API analytical client already has a 12-second timeout; established organization/need/matching read helpers retain their deadlines. No timeout, permission or payment policy was weakened.

## Changed application files

All component paths below are under `apps/web/src/components/donations/` unless shown otherwise.

| File | Correction |
| --- | --- |
| `haven-studio-activity.css` (new) | Scoped cards, heading hierarchy, toolbars, chart frames and responsive typography. |
| `haven-claims.tsx` | Real request KPIs, horizontal filters, clear empty/filter-empty/loading/error states. |
| `haven-claim-analytics.tsx` | Friendly unavailable/retry presentation, distinct empty/loading states, readable status/mechanism labels. |
| `haven-contribution-activity.tsx` | Organization KPI cards, search/status/financial ordering, financial pagination, clearer empty and filtered-empty states. Existing contributor scope, consent and payment procedures retained. |
| `organization-analytics.tsx` | Friendly service-failure message. |
| `haven-impact-analytics.tsx` | Friendly service-failure message. |
| `organization-studio.tsx` | User-facing analytics introduction. |
| `haven-needs.tsx` | Friendly need summary/progress error messages and removal of developer-oriented explanatory text. |
| `haven-matching.tsx` | Friendly insights error, read-only retry and removal of stale observations after failure. |
| `apps/web/src/app/dashboard/donations/claims/page.tsx` | Existing OrganizationGate added inside the existing shell. |

No API business logic, SQL, migration, shared infrastructure source, payment contract, chart geometry, matching score or genuine business record changed. Documentation and retained screenshots accompany this report. Git was not invoked.

## Verification and limitations

| Check | Result |
| --- | --- |
| ASP.NET Core Release build | PASS: zero warnings/errors. |
| Python analytics | PASS: 191 tests; existing Starlette/httpx warning plus pytest-cache permission warning. |
| Frontend typecheck | PASS. |
| Full frontend lint | PASS: zero errors; four pre-existing unrelated warnings. Final changed-file lint also passes. |
| Production build | PASS: final webpack production build exits 0; all 119 pages generated. Isolated snapshot matches all 534 current frontend source files. |
| Authenticated contribution/marketplace/notification regressions | PASS: 159 assertions in the existing read-only suite, run with two-second pacing. The first unpaced attempt hit existing HTTP 429 limits; no limit was weakened. |
| Actual analytical pipeline | Bounded run PASS; final stability BLOCKED by recurring database-health HTTP 503. authenticated organization-workspace claims, financial and sponsorship reads return empty lists; claim analytics returns HTTP 200/zero observations. Direct populated Python input also returns expected approval/partial-approval/24-hour processing results without persistence. |
| Focused browser acceptance | PASS: 25 empty/populated/filter/retry/loading checks; 20 error/loading width checks; 32 Studio route/gate checks. Additional equivalent need/matching friendly-error and retry checks: 12 PASS. Total: 89 checks. |
| Record preservation | PASS: six needs published and unchanged; community listing unchanged; no new contribution, sponsorship, allocation or receipt created. |

Browser widths: **1920, 1440, 1024, 768 and 390**. Both affected pages were rendered in empty, populated, unavailable and loading states. Layouts had no document-level horizontal overflow and no recorded browser runtime errors. Other inspected Studio routes: Overview, Manage Needs, Matched Listings, Handover and Delivery, Analytics and History. Source and screenshot review preserved their established navigation, chart shapes and layouts. Their captured loading/access-error layouts are not represented as successful original-owner populated acceptance.

**Authentication boundary:** the original owner's password/session is not retained in approved local configuration. No reset, impersonation, organization registration or permission bypass was attempted. Original organization identity, eligibility, membership and record counts were verified with authorized hosted reads. Actual HTTP tests used existing approved contributor accounts. The final visual tests use explicitly controlled browser-only organization/data/response fixtures; they do not prove a genuine original-owner sign-in. Positive contribution presentations are controlled fixtures because the genuine dataset is empty. Real ordinary-account browser checks confirmed Claims and Contributions remain gated.

Local build output was isolated from the live frontend; source fingerprints must match the final application snapshot. [Sanitized pipeline results](evidence/haven-studio-20261220/pipeline-final.json), [final health monitoring](evidence/haven-studio-20261220/health-final.json), [focused browser results](evidence/haven-studio-20261220/after-browser.json), [error/loading layouts](evidence/haven-studio-20261220/states-browser.json), [Studio coverage](evidence/haven-studio-20261220/studio-browser.json) and [equivalent insight recovery](evidence/haven-studio-20261220/equivalent-browser.json) are retained beside the screenshots. Build/test logs remain under `.tmp/haven-studio-correction/`. No payments, migrations, permanent fixtures, fabricated physical receipts or Git operations occurred.

## Before and after screenshots

These screenshots are actual browser renders. Organization identity is a controlled gate response in an approved non-owner session; this is not claimed as original-owner authentication. Baseline shots include the actual loading/unstyled chart presentation encountered before correction. Populated shots are explicitly controlled, nonpersistent presentation fixtures.

| Surface | Before | After |
| --- | --- | --- |
| Claims, desktop | [Before](evidence/haven-studio-20261220/before-claims-1440.png) | [After](evidence/haven-studio-20261220/after-claims-1440.png) |
| Contributions, desktop | [Before](evidence/haven-studio-20261220/before-contributions-1440.png) | [After](evidence/haven-studio-20261220/after-contributions-1440.png) |
| Claims, phone | [Before](evidence/haven-studio-20261220/before-claims-390.png) | [After](evidence/haven-studio-20261220/after-claims-390.png) |
| Contributions, phone | [Before](evidence/haven-studio-20261220/before-contributions-390.png) | [After](evidence/haven-studio-20261220/after-contributions-390.png) |

[Unavailable insights](evidence/haven-studio-20261220/after-claims-error-390.png), [loading insights](evidence/haven-studio-20261220/after-contributions-loading-390.png), [controlled populated claims](evidence/haven-studio-20261220/after-populated-claims-1440.png), [controlled populated contributions](evidence/haven-studio-20261220/after-populated-contributions-1440.png).

## Remaining acceptance boundaries

- Original-owner authenticated browser sign-off requires the lead's existing session; original records and eligibility have been checked independently.
- The installed Next.js version displays an existing security-upgrade advisory. Its first web-start attempt stopped to display the notice; the unchanged retry continued normally. No warning was suppressed and no dependency upgrade or Git worktree was performed. Previously documented dependency/deployment security work remains separate from this targeted correction.
- Actual analytic requests passed after process-only recovery, but subsequent database health monitoring also recorded a transport reset/503. Three consecutive rounds returned HTTP 200 for web, API, database health and analytics, followed by another database-health HTTP 503 in the final request. A temporarily healthy response does not establish permanent recovery. Durable shared/deployment connection or transport changes need lead coordination and were not silently added here.
- Final service listeners and health: web 3000 (PID 17984), API 5000 (PID 19044), analytics 8000 (PID 8488); all listening. The latest database-health response is **HTTP 503**, after three successful monitoring rounds. Web and analytics remain running; database-backed workflows cannot be declared consistently healthy. [Latest observed health](evidence/haven-studio-20261220/health-latest.json).
