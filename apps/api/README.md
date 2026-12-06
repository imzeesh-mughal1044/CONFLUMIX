# CONFLUMIX API (apps/api)

## Status

This API now provides the authentication boundary for the first backend slice:

- `GET /` — service identity.
- `GET /health` — process health check.
- `GET /health/db` — database connectivity check.
- `GET /api/auth/me` — validates a Supabase access token and idempotently ensures
  `app.app_user`, `app.user_profile`, and `app.user_setting` records.

It does not implement marketplace domain endpoints, server-side business rules,
payments, uploads, or production authorization for all frontend routes.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (the project targets
  `net10.0`).
- Supabase Auth configuration for JWT validation.
- A PostgreSQL connection string for a database login that inherits
  `conflumix_app`.

## Run from Windows PowerShell

```powershell
cd apps/api
dotnet restore
dotnet run
```

The default development URL is `http://localhost:5000`. Verify it with:

```powershell
Invoke-RestMethod http://localhost:5000/health
Invoke-RestMethod http://localhost:5000/health/db
```

Or from the repository root:

```powershell
dotnet run --project apps/api
```

## Configuration

ASP.NET Core reads standard configuration sources (environment variables,
`appsettings.json`, `appsettings.{Environment}.json`, user secrets). It does not
load `.env` files automatically.

- See [`.env.example`](.env.example) for the variable names.
- See [`appsettings.Development.example.json`](appsettings.Development.example.json)
  for the equivalent JSON shape.

Required server-side settings:

- `ConnectionStrings:Conflumix` — PostgreSQL connection string for the API login.
- `Supabase:JwtIssuer` or `Supabase:Url` — token issuer used for validation.
- `Supabase:JwtAudience` — expected audience, normally `authenticated`.
- `Supabase:UseJwks` — defaults to `true`; uses Supabase OIDC discovery/JWKS.
- `Supabase:JwtSecret` — required only when `UseJwks` is explicitly `false` for
  a project configured to issue HS256 tokens.
- `Cors:AllowedOrigins` — browser origins allowed to call the API.

Local secrets should go in `appsettings.Development.json` (ignored by Git) or
user secrets:

```powershell
cd apps/api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Conflumix" "<connection-string>"
dotnet user-secrets set "Supabase:JwtIssuer" "https://<project-ref>.supabase.co/auth/v1"
dotnet user-secrets set "Supabase:JwtAudience" "authenticated"
```

All connection strings and Supabase signing keys are **server-side only**. Never
expose them through `NEXT_PUBLIC_*` variables or browser code. Do not commit the
Supabase service-role key.

## Authentication flow

The browser obtains a Supabase Auth session through `@supabase/ssr`, then sends
`Authorization: Bearer <access_token>` to `GET /api/auth/me`. The API validates
the JWT against the configured issuer, audience, expiry, and signing keys, reads
the immutable `sub` claim, and resolves `app.app_user.auth_user_id`. Email is
synchronized as a display/contact attribute, never used as identity.

First successful profile synchronization creates the account with `pending`
status and inserts default profile/settings rows. It does not change account
status, assign seller/receiver roles, or imply approval.

## Smoke test

With the API running and a real Supabase access token available only in memory:

```powershell
$env:CONFLUMIX_TEST_TOKEN = "<access-token>"
.\tests\backend\auth-smoke.ps1
```

The script checks process health, missing-token `401`, invalid-token `401`, and
valid-token `200`. Supply tokens at runtime; do not commit them.

## Portability

Use Windows PowerShell, macOS, or Linux with the .NET 10 SDK. Do not add WSL-only
paths, shell scripts, or machine-specific configuration.
