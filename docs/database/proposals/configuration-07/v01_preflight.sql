-- Read-only preflight. Repeat immediately before ANY separately approved action.
BEGIN READ ONLY;
SET LOCAL statement_timeout='10s';
SELECT current_database(),version(),clock_timestamp();
SELECT n.nspname,c.relname,c.relkind,pg_get_userbyid(c.relowner) owner,
       c.relrowsecurity,c.relforcerowsecurity,c.reloptions,c.relacl
FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
WHERE n.nspname IN ('app','ref','analytics','auth','storage') AND c.relkind IN ('r','p','v','m')
ORDER BY 1,2;
SELECT rolname,rolsuper,rolbypassrls,rolcreaterole,rolcreatedb,rolcanlogin,rolinherit
FROM pg_roles WHERE rolname IN ('conflumix_app','conflumix_api_login','conflumix_session_guard');
SELECT pg_get_userbyid(roleid) granted_role,pg_get_userbyid(member) member,admin_option
FROM pg_auth_members ORDER BY 1,2;
SELECT schemaname,tablename,policyname,roles,cmd,qual,with_check
FROM pg_policies WHERE schemaname IN ('app','ref','auth','storage') ORDER BY 1,2,3;
SELECT n.nspname,p.proname,pg_get_function_identity_arguments(p.oid),
       p.prosecdef,p.proconfig,p.proacl,pg_get_userbyid(p.proowner) owner,
       has_function_privilege('anon',p.oid,'EXECUTE') anon_execute,
       has_function_privilege('authenticated',p.oid,'EXECUTE') authenticated_execute
FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace
WHERE n.nspname IN ('app','ref','analytics') OR (p.prosecdef AND n.nspname IN ('public','auth','storage'))
ORDER BY 1,2;
SELECT pg_get_userbyid(d.defaclrole) owner,n.nspname,d.defaclobjtype,d.defaclacl
FROM pg_default_acl d LEFT JOIN pg_namespace n ON n.oid=d.defaclnamespace;
-- Effective column grants matter even when table-level SELECT is absent.
SELECT n.nspname,c.relname,r.rolname,
       has_schema_privilege(r.oid,n.oid,'USAGE') schema_usage,
       has_any_column_privilege(r.oid,c.oid,'SELECT') column_select,
       has_table_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE') table_any_dml
FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace CROSS JOIN pg_roles r
WHERE n.nspname IN ('app','ref','analytics') AND c.relkind IN ('r','p','v','m') AND r.rolname IN ('anon','authenticated');
SELECT to_regnamespace('private_session_guard') proposed_schema,
       EXISTS(SELECT 1 FROM pg_roles WHERE rolname='conflumix_session_guard') proposed_role;
SELECT count(*) hosted_migration_count FROM supabase_migrations.schema_migrations;
SELECT version,name FROM supabase_migrations.schema_migrations ORDER BY version;
SELECT indexname,indexdef FROM pg_indexes WHERE schemaname='app' AND tablename='promotion';
COMMIT;
