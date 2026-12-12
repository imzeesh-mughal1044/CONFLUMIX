# Local Development Setup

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

Standalone analytics: `services/analytics/.venv/Scripts/python.exe -m uvicorn src.main:app --app-dir services/analytics --host 127.0.0.1 --port 8000`. Standalone API: `dotnet run --project apps/api/Conflumix.Api.csproj --urls http://localhost:5000` with Development environment set. Standalone web: `npm.cmd --prefix apps/web run dev`. Do not start duplicates when the unified command or existing teammate processes own these ports. Run Python tests from services/analytics (`.venv/Scripts/python.exe -m pytest`), not the repository root. Group verification/deployment limits: [06](database/BE_TSM_06_VERIFICATION.md), [07](database/BE_TSM_07_VERIFICATION.md), [08](database/BE_TSM_08_VERIFICATION.md).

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

## Environment variable ownership

| Variable | Scope | Safe in browser? | Purpose |
| --- | --- | --- | --- |
| `NEXT_PUBLIC_SUPABASE_URL` | Frontend | Yes | Public Supabase project URL. |
| `NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY` | Frontend | Yes | Public anon/publishable key. |
| `NEXT_PUBLIC_API_BASE_URL` | Frontend | Yes | Public API base URL when connected. |
| `ConnectionStrings__Conflumix` | API | No | PostgreSQL/Supabase connection string. |
| `Supabase__*` | API | No | JWT issuer/audience/URL for server-side validation. Set `Supabase__SecretKey` only in secure server-side development configuration when private product media must be proxied; never expose it as `NEXT_PUBLIC_*`. |
| `ANALYTICS_*`, `CONFLUMIX_API_BASE_URL` | Analytics | No | Service configuration. |
| `ANALYTICS_DATABASE_URL` | Analytics | No | Read-only analysis connection. |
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

- The API and analytics services are scaffolds only; no domain workflows are
  implemented yet.
- The frontend still stores many marketplace records in browser-local storage.
- Frontend browser tests under `tests/frontend` are legacy scripts that currently
  require Playwright and a locally installed Chrome path; they are not part of
  the standard startup path and will be migrated when auth flows move fully to
  Supabase SSR.
- No CI workflow is configured yet.
