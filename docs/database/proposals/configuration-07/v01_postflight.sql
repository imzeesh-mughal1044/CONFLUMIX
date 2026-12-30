-- Read-only; run only AFTER independently approved isolated/hosted execution.
-- Hosted execution is NOT authorized by Configuration07.
BEGIN READ ONLY;
SET LOCAL statement_timeout='10s';
SELECT c.relname,c.relrowsecurity,c.relforcerowsecurity,pg_get_userbyid(c.relowner)
FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
WHERE (n.nspname='app' AND c.relname='user_setting') OR n.nspname='private_session_guard';
SELECT schemaname,tablename,policyname,roles,cmd,qual,with_check FROM pg_policies
WHERE (schemaname='app' AND tablename='user_setting') OR
      (schemaname='auth' AND tablename='sessions') OR schemaname='private_session_guard';
SELECT p.proname,p.prosecdef,p.proconfig,pg_get_userbyid(p.proowner),p.proacl
FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='private_session_guard';
SELECT r.rolname,r.rolsuper,r.rolbypassrls,r.rolcanlogin,r.rolcreaterole,r.rolcreatedb
FROM pg_roles r WHERE r.rolname IN ('conflumix_api_login','conflumix_app','conflumix_session_guard');
SELECT pg_get_userbyid(roleid) granted_role,pg_get_userbyid(member) member
FROM pg_auth_members WHERE roleid=(SELECT oid FROM pg_roles WHERE rolname='conflumix_session_guard');
-- Expected: no guard-role memberships; runtime/browser do NOT gain Auth columns.
SELECT r.rolname,has_any_column_privilege(r.oid,'auth.sessions','SELECT') auth_session_select,
       has_schema_privilege(r.oid,'private_session_guard','USAGE') guard_schema_usage,
       has_function_privilege(r.oid,'private_session_guard.active_session(uuid,uuid,timestamptz)','EXECUTE') guard_execute
FROM pg_roles r WHERE r.rolname IN ('anon','authenticated','conflumix_app','conflumix_api_login');
SELECT count(*) hosted_migration_count FROM supabase_migrations.schema_migrations;
SELECT indexname FROM pg_indexes WHERE schemaname='app' AND tablename='promotion';
COMMIT;
