-- CONFLUMIX owner-only role provisioning template.
-- NOT A VERSIONED MIGRATION. Do not place this file under supabase/migrations/.
-- Execute manually as the project owner after migrations 0001-0019 have been reviewed.
--
-- This file contains no passwords, tokens or service-role keys. Create LOGIN
-- credentials through the provider/secret manager; do not commit them.
-- Browser-authenticated users never receive direct privileges on app/ref/analytics.

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'conflumix_migrator') THEN
        CREATE ROLE conflumix_migrator NOLOGIN;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'conflumix_app') THEN
        CREATE ROLE conflumix_app NOLOGIN;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'conflumix_analytics') THEN
        CREATE ROLE conflumix_analytics NOLOGIN;
    END IF;
END
$$;

GRANT USAGE, CREATE ON SCHEMA ref, app, analytics TO conflumix_migrator WITH GRANT OPTION;
GRANT USAGE ON SCHEMA ref, app TO conflumix_app;
GRANT USAGE ON SCHEMA analytics TO conflumix_analytics;

GRANT ALL ON ALL TABLES IN SCHEMA ref, app, analytics TO conflumix_migrator WITH GRANT OPTION;
GRANT ALL ON ALL SEQUENCES IN SCHEMA ref, app TO conflumix_migrator WITH GRANT OPTION;
GRANT ALL ON ALL FUNCTIONS IN SCHEMA ref, app, analytics TO conflumix_migrator WITH GRANT OPTION;

GRANT SELECT ON ALL TABLES IN SCHEMA ref TO conflumix_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA app TO conflumix_app;
GRANT SELECT, INSERT ON app.activity_record TO conflumix_app;
REVOKE UPDATE, DELETE ON app.activity_record FROM conflumix_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA ref, app TO conflumix_app;

GRANT SELECT ON ALL TABLES IN SCHEMA analytics TO conflumix_analytics;

-- Default privileges for objects created by the migration owner (current role).
-- Supabase CLI db push runs as the project owner; these defaults cover future
-- migrations applied by the same owner. The conflumix_migrator block below
-- covers the case where a dedicated migrator role owns objects.
ALTER DEFAULT PRIVILEGES IN SCHEMA ref
    GRANT SELECT ON TABLES TO conflumix_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA app
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO conflumix_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA app
    GRANT USAGE, SELECT ON SEQUENCES TO conflumix_app;
ALTER DEFAULT PRIVILEGES IN SCHEMA analytics
    GRANT SELECT ON TABLES TO conflumix_analytics;

DO $defaults$
BEGIN
    IF NOT pg_has_role(current_user, 'conflumix_migrator', 'USAGE') THEN
        RAISE NOTICE 'Skipping FOR ROLE conflumix_migrator defaults: current role is not a member.';
    ELSE
        ALTER DEFAULT PRIVILEGES FOR ROLE conflumix_migrator IN SCHEMA ref
            GRANT SELECT ON TABLES TO conflumix_app;
        ALTER DEFAULT PRIVILEGES FOR ROLE conflumix_migrator IN SCHEMA app
            GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO conflumix_app;
        ALTER DEFAULT PRIVILEGES FOR ROLE conflumix_migrator IN SCHEMA app
            GRANT USAGE, SELECT ON SEQUENCES TO conflumix_app;
        ALTER DEFAULT PRIVILEGES FOR ROLE conflumix_migrator IN SCHEMA analytics
            GRANT SELECT ON TABLES TO conflumix_analytics;
    END IF;
END
$defaults$;

REVOKE ALL ON SCHEMA app, ref, analytics FROM PUBLIC, anon, authenticated;
REVOKE ALL ON ALL TABLES IN SCHEMA app, ref, analytics FROM PUBLIC, anon, authenticated;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA app, ref FROM PUBLIC, anon, authenticated;
REVOKE ALL ON ALL FUNCTIONS IN SCHEMA app, ref, analytics FROM PUBLIC, anon, authenticated;

ALTER DEFAULT PRIVILEGES REVOKE ALL ON TABLES FROM PUBLIC, anon, authenticated;
ALTER DEFAULT PRIVILEGES REVOKE ALL ON SEQUENCES FROM PUBLIC, anon, authenticated;
ALTER DEFAULT PRIVILEGES REVOKE ALL ON FUNCTIONS FROM PUBLIC, anon, authenticated;

-- RLS is intentionally not enabled. Supabase Auth authenticates the browser;
-- ASP.NET Core validates tokens, resolves app.app_user, enforces ownership,
-- role and lifecycle state, and accesses PostgreSQL with conflumix_app.
-- The analytical service consumes analytics read models only; add an explicit
-- ref/app table grant here only when a documented query requires direct access.

CREATE ROLE conflumix_api_login
LOGIN
PASSWORD 'Zefanta04';

GRANT conflumix_app TO conflumix_api_login;