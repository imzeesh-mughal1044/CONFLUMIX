# Supabase CLI and Database Workflow

The Supabase CLI is a **development tool**, not an application runtime
requirement. Frontend, API, and analytics developers do not need it to run their
services. Only developers working on migrations need it.

## What is version-controlled

- [`config.jsonc`](config.jsonc) — portable project configuration (no secrets).
- [`migrations/`](migrations/) — reviewed SQL migrations.
- [`roles_and_grants.owner-only.sql`](roles_and_grants.owner-only.sql) — owner-run provisioning template, not a migration and not containing secrets.
- [`seed.sql`](seed.sql) — placeholder reference-data seed.
- [`../docs/database/`](../docs/database/) — schema design, decisions, and the
  migration plan.

## What stays machine-local

The CLI writes link and authentication state to `supabase/.temp/` and
`supabase/.branches/`. Those paths, plus `supabase/.env`, are ignored by Git.
Never commit access tokens, database passwords, or linked-project metadata.

## Install options

### Windows PowerShell (no WSL required)

The CLI is available as an npm package, and Node.js is already required for the
frontend. Use the current CLI without a global install:

```powershell
npx supabase@latest --version
npx supabase@latest login
```

You can also install it globally if you prefer:

```powershell
npm install --global supabase
supabase --version
```

For other official installation methods (including package managers), follow
<https://supabase.com/docs/guides/cli>.

### WSL / macOS / Linux

The same npm commands work. Install per the official guide if you prefer a
standalone binary. WSL is optional; nothing in the repository requires it.

## Link to the shared hosted project

Each developer authenticates and links on their own machine:

```powershell
cd <repository-root>
npx supabase@latest login
npx supabase@latest link --project-ref <project-ref>
```

The project reference is not a secret, but the resulting local link state is
machine-specific and ignored by Git.

## Migrations

```powershell
# Create an empty, timestamped migration file
npx supabase@latest migration new add_example_table

# Review the generated SQL, then apply to a disposable/local database first.
# Apply to the shared hosted project only after approval.
npx supabase@latest db push
```

Pulling remote schema changes:

```powershell
npx supabase@latest db pull
```

Local development (`supabase start`) requires Docker Desktop or Podman. It is
**optional**; the team uses the shared hosted Supabase project. Do not make
Docker a prerequisite for running the frontend, API, or analytics service.

## CLI version note

This repository's `config.jsonc` was generated with Supabase CLI v3.4.0, which
uses the JSONC configuration format. If a teammate uses an older CLI that
expects `config.toml`, upgrade the CLI rather than committing a second config
file. Check the installed version with `npx supabase@latest --version`.

## CI / automation

For non-interactive automation, provide the access token through a secret
environment variable (for example `SUPABASE_ACCESS_TOKEN`) and the database
password through `SUPABASE_DB_PASSWORD`. Never commit either value. No CI
workflow is configured yet.
