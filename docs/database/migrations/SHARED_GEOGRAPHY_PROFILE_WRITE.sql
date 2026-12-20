-- Approved location scope: the existing column-restricted HAVEN profile writer
-- needs UPDATE on the newly added nullable FK only. Existing owner RLS is retained.
SET LOCAL lock_timeout='10s';
DO $preflight$
BEGIN
 IF NOT EXISTS(SELECT 1 FROM pg_attribute WHERE attrelid='app.haven_organization_profile'::regclass AND attname='location_id' AND atttypid='uuid'::regtype AND NOT attnotnull AND NOT attisdropped)
 OR NOT EXISTS(SELECT 1 FROM pg_policies WHERE schemaname='app' AND tablename='haven_organization_profile' AND policyname='haven_profile_owner' AND qual LIKE '%app.haven_actor%' AND with_check LIKE '%app.haven_actor%')
 OR NOT EXISTS(SELECT 1 FROM pg_class WHERE oid='app.haven_organization_profile'::regclass AND relrowsecurity)
 THEN RAISE EXCEPTION 'HAVEN geographic profile dependency or owner policy changed';END IF;
 IF has_table_privilege('conflumix_app','app.haven_organization_profile','UPDATE') THEN RAISE EXCEPTION 'Unexpected broad profile UPDATE; investigate before applying';END IF;
END $preflight$;
GRANT UPDATE(location_id) ON app.haven_organization_profile TO conflumix_app;
DO $postflight$
BEGIN
 IF NOT has_column_privilege('conflumix_api_login','app.haven_organization_profile','location_id','UPDATE')
 OR has_table_privilege('anon','app.haven_organization_profile','SELECT')
 OR has_table_privilege('authenticated','app.haven_organization_profile','SELECT')
 THEN RAISE EXCEPTION 'Unexpected geographic profile access';END IF;
END $postflight$;
