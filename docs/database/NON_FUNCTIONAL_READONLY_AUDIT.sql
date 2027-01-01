-- PREPARED, NOT EXECUTED. Run against the approved project only, serially,
-- after inspecting current migration history and reserving a connection slot.
-- This is a diagnostic script, not a migration. No DDL, grants or row writes.
BEGIN READ ONLY;
SET LOCAL statement_timeout = '3s';
SET LOCAL lock_timeout = '500ms';

SELECT current_user, current_database();
SELECT ssl, version FROM pg_stat_ssl WHERE pid = pg_backend_pid();
SELECT rolname, rolsuper, rolcreatedb, rolcreaterole, rolreplication, rolbypassrls
FROM pg_roles WHERE rolname = current_user;

SELECT n.nspname AS schema_name, c.relname AS table_name,
       c.relrowsecurity, c.relforcerowsecurity,
       has_table_privilege(current_user, c.oid, 'SELECT') AS runtime_select,
       has_table_privilege(current_user, c.oid, 'INSERT') AS runtime_insert,
       has_table_privilege(current_user, c.oid, 'UPDATE') AS runtime_update,
       has_table_privilege(current_user, c.oid, 'DELETE') AS runtime_delete,
       has_table_privilege('anon', c.oid, 'SELECT') AS browser_anon_select,
       has_table_privilege('authenticated', c.oid, 'SELECT') AS browser_user_select
FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname IN ('app', 'ref') AND c.relkind IN ('r', 'p')
ORDER BY n.nspname, c.relname;

SELECT schemaname, tablename, indexname, indexdef
FROM pg_indexes WHERE schemaname IN ('app', 'ref')
ORDER BY schemaname, tablename, indexname;

SELECT n.nspname AS schema_name, p.proname,
       has_function_privilege('anon', p.oid, 'EXECUTE') AS browser_anon_execute,
       has_function_privilege('authenticated', p.oid, 'EXECUTE') AS browser_user_execute
FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace
WHERE n.nspname IN ('app', 'ref')
ORDER BY n.nspname, p.proname;

SELECT defaclrole::regrole, defaclnamespace::regnamespace, defaclobjtype, defaclacl
FROM pg_default_acl ORDER BY defaclrole, defaclnamespace, defaclobjtype;

SELECT schemaname, tablename, policyname, roles, cmd, qual, with_check
FROM pg_policies WHERE schemaname IN ('app', 'ref', 'storage')
ORDER BY schemaname, tablename, policyname;

SELECT id, public, file_size_limit, allowed_mime_types FROM storage.buckets ORDER BY id;

-- A small baseline slice only. This does not represent the entire discovery
-- query, prove current index usefulness at scale, or execute a write.
EXPLAIN (COSTS TRUE, FORMAT JSON)
SELECT p.id FROM app.product_listing p
WHERE p.status = 'published' AND p.published_at IS NOT NULL
ORDER BY p.published_at DESC, p.id LIMIT 12;

ROLLBACK;
