# Database Migrations

**Status: static checks pass; fresh dry-run pending after the latest fixes;
remote application pending explicit approval.**

The versioned package contains migrations `20261128000001` through
`20261128000019`, derived from [`docs/database/schema.sql`](../../docs/database/schema.sql)
and [`docs/database/MIGRATION_PLAN.md`](../../docs/database/MIGRATION_PLAN.md).
It creates the `ref`, `app` and `analytics` schemas, all business tables, the
`updated_at` triggers, full frontend-derived TROVE/RELAY taxonomies, reference
seeds, analytics views and unpopulated materialized views.

`0020_roles_and_grants` is **intentionally not a versioned migration**. Role and
privilege provisioning is owner-only and lives in
[`../roles_and_grants.owner-only.sql`](../roles_and_grants.owner-only.sql). No
passwords, access tokens or service-role keys are committed. RLS is not enabled;
the browser must not access `app`, `ref` or `analytics` directly through the
Supabase Data API. ASP.NET Core remains the business authorization boundary.

Validation and application:

1. Run static checks and `supabase db push --dry-run --remote` (a scoped PAT
   without `database_write` can use the DB password instead).
2. Review the result and confirm a backup/restore path.
3. Apply to the hosted project only after explicit project-lead approval.

Never run `supabase db push --remote` without approval.
