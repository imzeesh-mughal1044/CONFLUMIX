# Local Development Setup

## Database startup stabilization (20 December 2026)

On the next normal startup, `npm run dev` uses the bounded foreground API launcher. Reuse healthy listeners; do not start duplicates. API-only startup: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-ConflumixApi.ps1`; add `-ValidateOnly` for non-secret settings. The existing session5432 endpoint, restricted login and TLS are retained, with maximum4 connections, minimum0 and idle lifetime30s. User Secrets and hosted configuration are unchanged. Ad-hoc `dotnet run` bypasses this bound unless equivalent approved configuration is supplied. Coordinate all API instance budgets with Faria/lead before deployment. [Root cause and verification](testing/DATABASE_CONNECTIVITY_STABILIZATION_20261220.md).


## BE-DON-01 local acceptance (2026-12-18)

Migration `20261218054915_haven_organization_profiles` was explicitly approved and applied; do not replay the historical `BE_DON_01_PENDING.sql`. Use `tests/integration/haven-organization-live.py` only under an authorized bounded-data plan with guarded cleanup, followed by `tests/frontend/haven-organization-live.mjs`. Set `CONFLUMIX_DEMO_DIR` to the existing approved test configuration. `dotnet run --project tests/backend/HavenProfileRules.Tests -- --database` runs restricted-login checks against labelled fixtures; `--analytics-database` tests actual extraction/Python using rolled-back operational rows. Pre-migration tests are historical and intentionally expect absent schema. Keep FastAPI internal and follow port ownership/cleanup rules. [Full contract and manual URLs](database/BE_DON_01_VERIFICATION.md).

## BE-NPM-10 seller insights verification

With the API and analytics service healthy under the permanent port/ownership checkpoint below, a signed-in TROVE seller may open `/insights/new-products` and apply date, category, product and listing-status filters. The API route is `GET /api/seller/trove/insights`; the internal FastAPI route is `POST /v1/trove/seller-insights`. Anonymous calls to the API must return 401. Compare results with authorized persisted records and the definitions in [BE-NPM-10 verification](database/BE_NPM_10_VERIFICATION.md). Never expose private records by opening FastAPI publicly.

## Permanent Git and GitHub restriction

The project lead performs all Git operations that change repository state or communicate with remotes. Development agents may inspect local Git state read-only and edit files on the current branch, but must not stage, commit, push, pull, fetch, merge, rebase, reset, stash, switch branches, create/delete branches, modify history, manage pull requests, or deploy through any CLI, MCP, API, or other tool. Do not request elevated access around this rule. Leave implementation changes uncommitted for the project lead. This rule applies to every development group and does not revoke approved non-destructive Supabase migrations or sandbox tests.

## BE-NPM-07 public acceptance

After the API is running with its existing development user-secrets, run
`tests/integration/be_npm_07_public.ps1` from the repository root. It performs
read-only pagination, sorting, visibility and invalid-filter checks against the
configured hosted data. Public product image delivery additionally requires
`Supabase:SecretKey` in API .NET user-secrets; keep it server-only and never place
it in `NEXT_PUBLIC_*`. The script does not upload media or create records.

CONFLUMIX is a portable repository. **WSL is not a runtime requirement.** WSL may
be used by individual developers for OpenCode or Linux-based tooling, but every
service can be configured and run from Windows PowerShell with no WSL, Linux,
Bash, Docker, or local PostgreSQL installed.

The shared development database is **hosted Supabase**. GitHub distributes the
portable project. Application code must never depend on one developer's machine
paths or tooling.

## Prerequisites

| Component | Requirement | Notes |
| --- | --- | --- |
| Git | Any current version | Clone from GitHub. |
| Node.js | 20.9+ (Node 24 LTS recommended) | Required for the frontend and the optional Supabase CLI via `npx`. |
| .NET SDK | 10.0+ | The API targets `net10.0`. |
| Python | 3.11+ (3.14 used for the pinned manifest) | Analytics uses a local virtual environment. |
| Supabase CLI | Optional | Only needed for migrations; use `npx supabase@latest`. |
| Docker / Podman | Optional | Only for `supabase start` local emulation. |

## Unified development startup

FORGE execution/analytics (2026-12-11): use the existing API User Secrets in Development; no separate FORGE login is required. Supabase MCP connectivity/history preflight and deployment succeeded: `20261211084837_forge_proposal_notification_types.sql` and `20261211084847_forge_execution_attachment_links.sql` are recorded and verified hosted. Original unexecuted candidate filenames were renamed to match those generated hosted versions; do not replay the old filenames. Existing tasks, assignments, attachments and notifications were retained. Authenticated lifecycle/browser acceptance remains pending. Cross-participant private file delivery requires server-only `Supabase:SecretKey` using the existing private-media pattern; never expose it through NEXT_PUBLIC variables. Analytics remains loopback/internal.

From a free-port repository checkout after existing setup:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
npm.cmd run dev
```

For analytics dependency setup, use the service virtual environment rather than global Python:

```powershell
if (!(Test-Path services/analytics/.venv/Scripts/python.exe)) { python -m venv services/analytics/.venv }
services/analytics/.venv/Scripts/python.exe -m pip install -r services/analytics/requirements-dev.txt
services/analytics/.venv/Scripts/python.exe -m pip check
```

Standalone analytics: `npm.cmd run dev:analytics` (or `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-ConflumixAnalytics.ps1`). It loads the existing API Development `Analytics:ApiKey` from User Secrets, respecting `Analytics__ApiKey`, refuses a missing/short/mismatched key, binds loopback and restarts an unexpectedly exited worker with 1–15 second backoff. It never writes or prints credentials. Use `-ValidateOnly` for sanitized configuration checks; optional `-Reload` watches only analytical source. Standalone API: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-ConflumixApi.ps1` to preserve the approved pool budget. Standalone web: `npm.cmd --prefix apps/web run dev`. Do not start duplicates when the unified command or existing teammate processes own these ports. Run Python tests from services/analytics (`.venv/Scripts/python.exe -m pytest`), not the repository root. Group verification/deployment limits: [06](database/BE_TSM_06_VERIFICATION.md), [07](database/BE_TSM_07_VERIFICATION.md), [08](database/BE_TSM_08_VERIFICATION.md).

Before using any startup command, inspect listeners and process ownership for
ports 3000 (web), 5000 (API), and 8000 (analytics):

```powershell
Get-NetTCPConnection -State Listen -LocalPort 3000,5000,8000 -ErrorAction SilentlyContinue |
  Select-Object LocalPort, OwningProcess, @{Name='ProcessName';Expression={(Get-Process -Id $_.OwningProcess -ErrorAction SilentlyContinue).ProcessName}}
```

Check the existing CONFLUMIX services' health before starting anything. Reuse
healthy services where appropriate; do not start a second instance on an
occupied port. An occupied port alone does not establish that the listener is
CONFLUMIX: identify its owner before acting. Never stop unrelated processes or
services started by another developer. Track any temporary processes you start
for implementation or testing. When finished, gracefully stop only those
processes, unless the project lead explicitly asks to keep them running. Report
final service health/status and occupied ports. This lifecycle rule applies to
every CONFLUMIX backend development group, including integration tests.

After completing the one-time frontend, API and analytics environment setup
below, start all three services from the repository root:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'; npm.cmd run dev
```

This starts WEB on `http://localhost:3000`, API on
`http://localhost:5000`, and ANALYTICS on `http://127.0.0.1:8000`.
Stopping the command stops all three processes. Analytics is an internal
development service; do not expose it publicly without an approved service
authentication and network design.

Starting only the web/API does not start analytical computation. Check all three services, including `http://localhost:8000/health`, and the API's `/health/db` before diagnosing a report. An API `/health` 200 alone does not establish analytical readiness. Do not keep refreshing reports while a dependency is stopped. [26 December reliability correction, tests and remaining network limits](testing/ANALYTICS_RELIABILITY_20261226.md).

## 1. Clone the repository

```powershell
git clone <repository-url>
cd CONFLUMIX
```

## 2. Frontend (`apps/web`)

```powershell
cd apps/web
npm install
Copy-Item .env.example .env.local
```

Edit `.env.local` with your own Supabase project values:

```powershell
NEXT_PUBLIC_SUPABASE_URL=https://<project-ref>.supabase.co
NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY=<publishable-key>
```

These two values are **public browser configuration**, not secrets. Never put a
service-role key, database password, or connection string in a `NEXT_PUBLIC_*`
variable.

Start the development server:

```powershell
npm run dev
```

The frontend runs at <http://localhost:3000>. Other available commands:

```powershell
npm run lint
npm run typecheck
npm run build
```

`package.json` and `package-lock.json` are committed. Install with
`npm install` (or `npm ci` for a clean, lockfile-exact install) on Windows,
macOS, or Linux. No Linux-only packages are used.

## 3. ASP.NET Core API (`apps/api`)

The repository contains a minimal portability scaffold: `GET /` and
`GET /health`. Domain endpoints, database access, and Supabase JWT validation
are still planned work.

```powershell
cd apps/api
dotnet restore
dotnet run
```

Default URL: <http://localhost:5000>. Verify with:

```powershell
Invoke-RestMethod http://localhost:5000/health
```

Configuration is standard .NET configuration. Options:

- Copy `appsettings.Development.example.json` to
  `appsettings.Development.json` (ignored by Git), or
- Set PowerShell environment variables, or
- Use `dotnet user-secrets`.

See [`apps/api/.env.example`](../apps/api/.env.example) and
[`apps/api/README.md`](../apps/api/README.md). All connection strings and
Supabase server keys are server-side only.

## 4. Analytics service (`services/analytics`)

FastAPI supplies the FORGE browse and publisher chart calculations in addition
to health endpoints. Frontend, ASP.NET API and analytics are three separate
processes; keep all three running when testing charts.

Configure the API's local analytics URL once from the repository root:

```powershell
dotnet user-secrets set "Analytics:BaseUrl" "http://127.0.0.1:8000" --project apps/api/Conflumix.Api.csproj
```

For an already configured environment, start analytics in its own terminal:

```powershell
cd services/analytics
.\.venv\Scripts\python.exe -m uvicorn src.main:app --host 127.0.0.1 --port 8000
```

If charts report 503, verify `/health` on port 8000 and the API's
`Analytics:BaseUrl` before changing chart CSS or data. After restoring the
service, refresh the page or select **Retry analytics**. Local API user secrets
persist this URL across Development-mode API restarts; a temporary PowerShell
environment variable does not.

First-time dependency setup:

```powershell
cd services/analytics
if (!(Test-Path .venv/Scripts/python.exe)) { python -m venv .venv }
.venv/Scripts/python.exe -m pip install -r requirements.txt
.venv/Scripts/python.exe -m pip check
.venv/Scripts/python.exe -m uvicorn src.main:app --reload --host 127.0.0.1 --port 8000
```

Verify with:

```powershell
Invoke-RestMethod http://127.0.0.1:8000/health
```

Activation and execution-policy changes are unnecessary when invoking the
virtual environment's Python directly. Do not upgrade pip or libraries as a
routine setup step; use the existing pinned manifests after repository updates.

Development/test dependencies:

```powershell
.venv/Scripts/python.exe -m pip install -r requirements-dev.txt
.venv/Scripts/python.exe -m pytest
```

Runtime versions are pinned in `requirements.txt`; test-only versions are in
`requirements-dev.txt`. The `.venv/` directory is ignored by Git. No global
Python installation is assumed.

## 5. Supabase CLI (optional, migration work only)

Ordinary frontend, API, and analytics developers do **not** need the CLI. Each
developer who works on migrations installs and authenticates it independently.
Windows PowerShell can use the npm-delivered CLI without WSL:

```powershell
npx supabase@latest --version
npx supabase@latest login
npx supabase@latest link --project-ref <project-ref>
npx supabase@latest migration new <descriptive_name>
```

The linked-project and authentication metadata is written to `supabase/.temp/`
and is ignored by Git. SQL migrations and `supabase/config.jsonc` are
version-controlled. See [`supabase/README.md`](../supabase/README.md) and
[`docs/database/MIGRATION_PLAN.md`](database/MIGRATION_PLAN.md) before applying
anything to the shared hosted project. `supabase start` requires Docker but is
optional; the team uses hosted Supabase.

## Isolated PostgreSQL acceptance (Configuration11A)

Configuration12 disposition: isolated installation remains DEFERRED after the accepted resource assessment (stopped-services available RAM1.59–1.79GiB,below the required testing headroom). Do not install or repeat resource measurement under Configuration12. The preparation commands below are future gated procedures, not current authorization.

The ordinary application still uses hosted Supabase. PostgreSQL mutation acceptance
is separate: `SharedLifecycle.Tests` now requires `--isolated` and never reads API
User Secrets. Both PostgreSQL runners accept only the explicitly configured
`CONFLUMIX_ISOLATED_POSTGRES` process environment variable, literal loopback
`127.0.0.1:55432`, database `conflumix_11a_synthetic`, PostgreSQL major17 and the
restricted `conflumix_api_login` role. They verify the server address, role and
database comment `CONFLUMIX Configuration11A synthetic-only disposable database`
before mutation. Keep the isolated password outside Git/history; do not copy the
hosted connection or enable these tests against Supabase.

No suitable server exists on the inspected machine. Installation and isolated
schema/role provisioning require lead approval. Repository migrations depend on
managed Auth/Storage schemas, so plain PostgreSQL installation alone is not a
validated schema bootstrap. The synthetic fixture specification is
`tests/integration/haven_matching_isolated_fixtures.json`; it is **not an executable
SQL seed**. Full schema/seed and cross-version/concurrency acceptance remain pending.

Offline safety checks (no PostgreSQL required):

```powershell
dotnet run --project tests/backend/HavenMatching.Postgres.Tests -- --isolation-self-test
dotnet run --project tests/backend/SharedLifecycle.Tests -- --isolation-self-test
```

Only after approved provisioning, reviewed synthetic fixtures and secure process
configuration, run from the repository root:

```powershell
dotnet run --project tests/backend/HavenMatching.Postgres.Tests -- --preflight
dotnet run --project tests/backend/HavenMatching.Postgres.Tests -- --baseline-rollback
dotnet run --project tests/backend/SharedLifecycle.Tests -- --isolated
dotnet run --project tests/backend/SharedLifecycle.Tests -- --isolated --extended
```

The baseline runner invokes the actual evaluator without starting the API host or
provider workers, takes three REPEATABLE READ samples and verifies matching-state
rollback. It deliberately supports only small fixtures (256 rows per compared
table/4MiB serialized digest input), and is **not** a complete transactional
equivalence, commit, cancellation, financial-integrity or concurrency suite. The
extended lifecycle suite can commit isolated technical fixtures/fence revisions;
keep its cleanup and original failed evidence. Never run the old hosted rollback
command as a substitute. See the current
[Configuration11A gate](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration11a--1-january-2027).

## Environment variable ownership

### Safepay Sandbox webhook testing

The API receives Safepay events at `http://127.0.0.1:5000/api/payments/safepay/webhook`.
It returns HTTP 503 until `Safepay:WebhookSecret` is set in the API's .NET
user-secrets, then verifies `X-SFPY-SIGNATURE` as HMAC-SHA512 over the raw body.
Do not put this secret in a frontend environment variable or commit it.

For a temporary public HTTPS URL, use Cloudflare Quick Tunnel. On this
machine neither `cloudflared` nor `ngrok` was on PATH at the 2026-12-09 check.
Install `cloudflared` from Cloudflare's Windows download page, or use
`winget install -e --id Cloudflare.cloudflared` in a normal local terminal.
The optional proxy below exposes only the webhook POST route; all other paths
return 404. First inspect ports 3000, 5000, 8000 and confirm the API on 5000
is the intended healthy CONFLUMIX instance. In separate PowerShell terminals:

```powershell
python scripts/safepay_webhook_proxy.py
cloudflared tunnel --url http://127.0.0.1:5001
```

Copy the printed `https://<random>.trycloudflare.com` hostname. In Safepay
**Sandbox → Developer → Endpoints → Add an endpoint**, enter
`https://<random>.trycloudflare.com/api/payments/safepay/webhook`. Select the
version 2.0.0 `payment.succeeded` and `payment.failed` events. After endpoint
creation, open its details, reveal the genuine shared webhook secret, and set
it locally with
`dotnet user-secrets set "Safepay:WebhookSecret" (Read-Host "Safepay Sandbox webhook secret") --project apps/api`.
Do not paste it into chat. Restart
only an API process you own; ask the owner of an existing API process to
restart theirs. Quick Tunnel hostnames change on each launch, so update the
Sandbox endpoint if restarted. Stop only proxy/tunnel processes you launched
when testing ends. Do not enable Cloudflare email access for this URL: Safepay
cannot complete an interactive email challenge. The HMAC check is mandatory.

The proxy and tunnel are development aids, not production hosting. A webhook
event is acknowledged after signature verification and database persistence;
order settlement additionally requires provider-side tracker verification.

| Variable | Scope | Safe in browser? | Purpose |
| --- | --- | --- | --- |
| `NEXT_PUBLIC_SUPABASE_URL` | Frontend | Yes | Public Supabase project URL. |
| `NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY` | Frontend | Yes | Public anon/publishable key. |
| `NEXT_PUBLIC_API_BASE_URL` | Frontend | Yes | Public API base URL when connected. |
| `ConnectionStrings__Conflumix` | API | No | PostgreSQL/Supabase connection string. |
| `Supabase__*` | API | No | JWT issuer/audience/URL for server-side validation. Set `Supabase__SecretKey` only in secure server-side development configuration when private product media must be proxied; never expose it as `NEXT_PUBLIC_*`. |
| `ANALYTICS_*`, `CONFLUMIX_API_BASE_URL` | Analytics | No | Service configuration. |
| `ANALYTICS_DATABASE_URL` | Analytics | No | Read-only analysis connection. |
| `Safepay:ApiKey`, `Safepay:SecretKey`, `Safepay:Environment`, `Safepay:WebhookSecret` | API .NET user-secrets | No | Sandbox hosted checkout and signed webhook verification. `Environment` must select Sandbox (case insensitive); the webhook secret is distinct from the API secret. |
| `SUPABASE_ACCESS_TOKEN`, `SUPABASE_DB_PASSWORD` | CLI/CI | No | Migration automation secrets. |

Never commit a real `.env`, `.env.local`, `appsettings.Development.json`,
service-role key, password, or access token.

## Remember Me sessions

The Sign In form defaults to an unchecked **Remember me** option. Email/password
and Google sign-in use the same cookie preference. `apps/web/src/lib/supabase/session-persistence.ts`
defines the policy: selected sessions receive 30-day persistent auth cookies;
unselected sessions receive browser-session cookies without `Max-Age` or
`Expires`. Supabase still controls token expiry, refresh, and revocation, so
30 days is a cookie limit rather than a guaranteed sign-in period.

The browser client, request client (including Proxy and OAuth callback), and
server client apply the same policy whenever Supabase writes or refreshes auth
cookies. The separate `conflumix-remember-me` cookie contains only `yes` or
`no`; it is not an identity or permission source. Google carries this preference
through the existing OAuth redirect cookie, and the callback exchanges its
code as before. Sign out clears both the Supabase session and the preference.
PKCE verifier cookies remain session scoped. Supabase auth cookies remain
browser readable because the installed SSR client refreshes tokens in the
browser; they use `SameSite=Lax` and `Secure` on HTTPS.

For a live check, sign in once with the box checked and once unchecked. Inspect
the auth cookie attributes after sign-in and token refresh, reload and navigate
between modes, then sign out and confirm protected pages require login. Repeat
the selected case with Google. Test browser restart with session restoration
disabled: browsers that restore a previous session may also restore session
cookies, so closing a window is not a guaranteed logout.

## Portability rules

- Use relative paths from the repository root; never absolute machine paths.
- Do not add shell scripts as required startup steps; PowerShell commands are
  documented for every service.
- Do not install application dependencies into WSL-only environments.
- Do not require Docker, PostgreSQL, or Supabase CLI to run the app locally.
- Keep manifests and lockfiles committed: `package.json`, `package-lock.json`,
  `Conflumix.Api.csproj`, `requirements.txt`, `requirements-dev.txt`.
- Validate business rules and authorization server-side, not in browser state.
- Keep local secrets outside Git and rotate any credential that is committed.

## Known limitations

- The API and analytics services have TROVE domain slices. The local Safepay
  webhook secret and a temporary HTTPS tunnel are configured. One completed
  Sandbox test-card payment was confirmed by the provider reporter and persisted
  on its existing order. Signed synthetic webhook replay passed; a genuine
  provider-originated webhook has not been observed. Quick Tunnel hostnames
  expire and must be updated in Safepay Sandbox when regenerated.
- The frontend still stores many marketplace records in browser-local storage.
- Frontend browser tests under `tests/frontend` are legacy scripts that currently
  require Playwright and a locally installed Chrome path; they are not part of
  the standard startup path and will be migrated when auth flows move fully to
  Supabase SSR.
- No CI workflow is configured yet.

## BE-NPM-08 refinement manual pages (2026-12-10)
Use `http://127.0.0.1:3000/dashboard/new-products/shipping` to set genuine seller delivery terms before checkout, `http://127.0.0.1:3000/new-products/checkout` for buyer delivery review, `http://127.0.0.1:3000/account/notifications` for persisted updates, `http://127.0.0.1:3000/account/orders` for saved orders, and `/account/orders/{orderId}` for a buyer-owned tracking timeline. Test COD with an independent buyer account. Do not start a new Safepay payment without project-lead approval. Reuse healthy ports 3000/5000/8000, identify ownership before any restart, and stop only temporary services started for the current task. See [refinement details](database/BE_NPM_08_REFINEMENT.md).

## BE-NPM-09 post-purchase manual routes (2026-12-11)
Use `http://127.0.0.1:3000/account/reviews?tab=pending` for buyer-owned delivered purchase review and return actions, `http://127.0.0.1:3000/dashboard/new-products/reviews` for owned-store customer feedback and return decisions, `http://127.0.0.1:3000/dashboard/new-products/returns` for NPM-15 descriptive insights, and `/new-products/{publishedProductId}` for published-only product reviews. A completed, delivered order from a distinct buyer is required for positive submission. No Safepay payment or refund is needed. Check port owners before starting or restarting services and stop only temporary processes you started. See [BE-NPM-09 verification](database/BE_NPM_09_VERIFICATION.md).
### TROVE operational refinement

Set `Trove:ReturnWindowDays` on the ASP.NET API to override the approved seven-day return request window (accepted range 1–90). The API stores UTC delivery timestamps and calculates `delivered_at + configured days`; the web formats deadlines in `Asia/Karachi`. Do not place this setting or any server secret in a `NEXT_PUBLIC_*` variable. Use [operational verification](database/TROVE_OPERATIONAL_REFINEMENT.md) for endpoints, manual checks and limits. Follow the port ownership and temporary-service lifecycle rules above before integration testing.

## Approved FORGE recovery checkpoint - 13 December 2026

Recharts is declared/locked at 3.11.3. A missing local install was restored with the existing lockfile using `npm.cmd install --prefix apps/web --ignore-scripts --no-audit --no-fund`; manifests/lockfiles did not change. Offline restore lacked a cached transitive archive; no package versions were upgraded. Minimal PublicShell dependency/mobile-link restoration removes the prior homepage ReferenceError; normal public routes and production build now succeed.

New FORGE price-event source depends on three absent ref.notification_type codes. Proposed `20261213000000_forge_price_notification_types.sql` is not applied: user explicitly withheld migration deployment. Do not run blanket db push, substitute credentials/roles or restart the running 5000 API into the new reference-dependent build before approval/preflight/apply/postflight. The newer build was health/auth-gate tested temporarily on 5001, then stopped; existing web/API/analytics remain for normal work. Browser auth acceptance is still manual due missing sandboxPolicy. Full recovery/deployment/manual checklist in `database/FORGE_NOTIFICATION_INTEGRATION_20261213.md`.

### FORGE hosted activation — 15 December 2026 (supersedes deployment blockers)
Approved three-code migration deployed via MCP as 20261215171445_forge_price_notification_types; local SQL renamed to match hosted version, no remote-history rewrite. All codes/defaults verified. Historical 15 notifications remain unread and full-row fingerprint afc93d105616b109b1dc0f80dcba1a54 unchanged after deployment/rollback tests. Price persistence 12, producer 16, payload 25 and classification 42 checks pass; seven frontend suites and 86 Python tests pass. Updated web/API/analytics running on 3000/5000/8000 for manual acceptance; health/database health 200. Anonymous notification routes 401; public marketplace pages 200. Browser sandboxPolicy connection failure and unavailable dedicated FORGE sessions leave signed-in cross-account/read-state/visual acceptance manual. TROVE public script is partial due Windows PowerShell unsupported SkipHttpErrorCheck; discovery/categories and negative-price probes passed separately. No academic completion inferred from manual gaps; analytical source/computation unchanged. Full evidence, current migration path, service PIDs and exact acceptance URLs: [FORGE integration report](database/FORGE_NOTIFICATION_INTEGRATION_20261213.md), latest approved hosted activation section (resolve from repository root).


## BE-DON-02 resource needs (2026-12-18)

Lead-approved Group 2 implements DON-06/DON-07/DON-12 need publication/management under completion-based eligibility, with authenticity separate. Applied migrations `20261218080814` and `20261218082939` retain Group 1 and existing need IDs, add history/private attachments, runtime RLS/current public eligibility and quantity/lifecycle conservation. See [Group 2 contract and evidence](database/BE_DON_02_VERIFICATION.md).
Run `dotnet run --project tests/backend/HavenNeedRules.Tests`, `services/analytics/.venv/Scripts/python.exe -m pytest services/analytics/tests -q`, frontend typecheck/lint/build, and approved fixture/browser scripts listed in the verification report. Actual database checks require the labelled temporary organization manifest; never rerun fixture scripts without guarded cleanup. Existing port ownership/start/stop rules apply.


## HAVEN independent requirements and BE-DON-06 acceptance

Use normal API/web/analytics startup, checking ownership/health of ports 5000/3000/8000 first. The API registers the minute matching worker; no separate process is required. `/api/haven/matching/refresh` is an authenticated immediate refresh and may return 409 while an evaluation holds its advisory lock. Missing/stale evaluation returns 503.

Rules: `dotnet run --project tests/backend/HavenNeedRules.Tests -- --matching`. Restricted DB acceptance uses `--matching-database` with the exact labelled fixture manifest and rolls back. Run Python with `services/analytics/.venv/Scripts/python.exe -m pytest services/analytics/tests -q -p no:cacheprovider`. Controlled live/browser scripts are `haven-matching-live.py`, `haven-matching-boundaries.py` and `haven-matching-live.mjs`; see the verification report for their fixture prerequisites and cleanup. These are not seed or migration scripts. Payment regression for this group is explicitly `dotnet run --project tests/backend/ForgePaymentChecks -- --adapter-only`; default mode belongs to separate payment persistence acceptance.

The external Word reference is generated by `tests/integration/haven-listing-reference.py` from a sanitized authorized read-only snapshot, into the already existing external CONFLUMIX-DEMO directory. It contains no credentials and is not a repository artifact. [Verification](database/BE_DON_06_VERIFICATION.md).

Run HAVEN live/browser suites sequentially: they share exact cleanup manifests and the unchanged shared rate limit. Do not parallelize participant-write/browser suites.


## Shared account verification (2026-12-18)

On the current approved branch, run `dotnet run --project tests/backend/SharedAccount.Tests` for rule checks; add `-- --database` only with the existing approved server configuration/network access for read-only SQL planning, inline financial reconciliation and browser-role denial checks. No fixture INSERT or payment action is performed. Stop only task-owned API instances before rebuilding their Windows apphost, or use a separate output directory. Run `node tests/frontend/shared-account-render.cjs`; existing FORGE cumulative checks remain `node tests/frontend/forge-acceptance-regressions.cjs`. `tests/frontend/shared-account-visual.cjs` uses local ignored Playwright tooling under `tmp/shared-testing` and installed Chrome; run the render test first. Live anonymous/read-only checks: `services/analytics/.venv/Scripts/python.exe tests/integration/shared-account-readonly.py`. The approved demo directory is unavailable; do not substitute genuine users or claim authenticated acceptance. The address archive SQL is intentionally unapplied. [Routes, setup/acceptance boundaries and actual evidence](database/SHARED_ACCOUNT_VERIFICATION.md).


## HAVEN analytics/layout recovery (2026-12-19)

If HAVEN charts remain loading, check both API5000/health and analytics8000/health. Existing root npm run dev starts all three services when ports are free; never duplicate healthy listeners. Read errors now time out explicitly and offer retry/refresh; empty values are not an outage fallback. [Evidence and manual acceptance](testing/HAVEN_ANALYTICS_LAYOUT_RECOVERY_20261219.md).


## Shared account authenticated-defect corrections (2026-12-20)

Both approved migrations remain applied; no replay or new migration. Restricted-role lifecycle tests now pass47 assertions including8 competing-writer schedules, with verified fixture cleanup. Manual account failures exposed unauthorized direct handover-event SELECT in the shared read UNION; use the existing participant-scoped HAVEN reader, without changing grants or HAVEN functions. Actual acquisition errors were EMAXCONNSESSION at connection opening. API Database:MaxPoolSize now defaults8 (respects lower existing limits) against observed hosted15-session budget; specific capacity failures return503/Retry-After5, never zero data. Coordinate budgets across developer processes; no hosted quota increase. Read-model queries pass18 cases and Python returns real ready data. Scoped account CSS fixes marker-column text wrapping, controls, modal address confirmation and shared pagination;50 controlled screenshots now assert body/title width and card height. Not authenticated browser acceptance: photo/address persistence and lifecycle HTTP acceptance remain manual gates. Writes disabled; commit NOT READY. Full results/files/evidence: docs/testing/SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md. Original root concurrently -k links child lifetimes; do not restart one child without accounting for sibling cleanup, and do not duplicate current standalone listeners.


## HAVEN matching connection/chart recovery — 20 December 2026

Latest evidence: docs/testing/HAVEN_MATCHING_RECOVERY_20261220.md. Session-pool exhaustion and the Npgsql transaction-pool client-reset-batch incompatibility were reproduced separately. Current API uses the same restricted credentials through transaction pooling, cap4, prepared statements/multiplexing off and NoResetOnClose=true only in transaction mode. Actor settings remain transaction-local;8 pooled identity resets and31 rollback plus2 locking checks pass. No TLS/RLS/grant change or migration. Matching releases its DB lease before Python and uses existing matching-specific charts/scoped CSS with Retry. The lead manually confirms Matched Listings charts load. Remaining account/lifecycle authenticated acceptance stays pending; writes disabled.


## Shared/HAVEN content reconciliation - 2026-12-20

Both branch histories are preserved above. Later applied-migration evidence supersedes historical pending notes. Lifecycle mutations remain disabled; authenticated mutation acceptance is still pending. Current reconciliation and exact verification: [merge verification](testing/SHARED_HAVEN_MERGE_RESOLUTION_20261220.md).

## Final shared-platform demonstration checkpoint — 2026-12-21

Deployment templates are preparation only. Keep Database:UseTransactionPool=false with the approved session endpoint, cap4 and reset enabled; coordinate the shared15-session budget. Do not set CONFLUMIX_VERIFY_BUILD on a deployed frontend. Actual hosts/callbacks/quotas/private analytics and security-advisory correction still require acceptance. [Evidence](../deploy/README.md).


## Academic deployment preparation checkpoint — 2026-12-22

Local loopback development retained. Hosted API requires HTTPS/exact CORS/server-only analytics key and existing restricted session5432/TLS pool capped4; Python gets matching key only. Vercel Node24, Render assignedPORT, lifecycle disabled. See exact commands, hour/connection budgets and callback sources. [Guide/evidence](deployment/FINAL_DEPLOYMENT_GUIDE.md).


## FORGE Skill & Opportunity Intelligence — Prompt04 (25 December 2026)

FORGE intelligence needs no new dependency, migration or environment variable: reuse the existing API restricted connection/Analytics private key and Python ANALYTICS_API_KEY. Preserve pool4/session5432/TLS/reset behavior; new analytical source-reader cap2 returns503/Retry-After2 under overlap. Existing FORGE readers release DB before Python HTTP. Inspect ports/process ownership before any restart and reuse healthy services; leave3000/5000/8000 available for this lead acceptance. Source defaults for shared engagement remain disabled outside explicit existing environment activation. [Exact manual tests and service evidence](testing/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE_VERIFICATION.md).


## Configurations 04/05 encrypted local acceptance - 30 December 2026

Use the established root npm run dev launcher after inspecting3000/5000/8000 ownership. Existing VerifyFull/restricted session5432/pool4 retained. Approved demo passwords are no longer in the external .env/professional JSON: shared browser/Python/C# harnesses retrieve the existing HAVEN-derived CurrentUserDPAPI records. No password in argv/history/reports or browser cookie export. For future masked re-entry only use scripts/Set-ConflumixDemoCredential.ps1 -Role community|professional|haven as documented; no repeated setup is needed now. [Exact working configuration and recovery commands](security/CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md).

### Configuration12A chart environment — 1 January2027

Use the supported analytics manifests for both runtime and academic scripts; they
now use Pygal/resvg with a bundled DejaVu font and need no OS renderer. Prefer a
fresh virtual environment when replacing the former Matplotlib/Seaborn manifests:
pip installation alone leaves obsolete packages installed. The local approved
environment was checked after removal of Pillow/Matplotlib/Seaborn; pip check and
its complete installed-package audit passed. Independent analytics restart reused
the existing launcher/shared-key mechanism; web and API were preserved. No Python
runtime, database server, Docker or system service was installed. Preserve the
Config11A PostgreSQL resource deferral. See services/analytics/README.md and the
existing acceptance handover for exact tests and the still-pending Linux CI gate.
