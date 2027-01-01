-- PROPOSAL ONLY. Not an applied/CLI-numbered migration. No live execution authorized.
-- Narrow pilot; migrate EVERY user_setting consumer (including first-login
-- provisioning and public contact preferences) before approving this activation.
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL statement_timeout='30s';
DO $preflight$
BEGIN
  IF current_setting('conflumix.reviewed_user_setting_pilot',true) IS DISTINCT FROM 'v01' THEN
    RAISE EXCEPTION 'Consumer integration and isolated PostgreSQL acceptance required';
  END IF;
  IF EXISTS(SELECT 1 FROM pg_class WHERE oid='app.user_setting'::regclass AND (relrowsecurity OR relforcerowsecurity))
     OR EXISTS(SELECT 1 FROM pg_policy WHERE polrelid='app.user_setting'::regclass) THEN
    RAISE EXCEPTION 'RLS baseline changed; re-audit instead of adopting unknown policies';
  END IF;
  IF EXISTS(SELECT 1 FROM pg_roles WHERE rolname='conflumix_api_login' AND (rolsuper OR rolbypassrls))
     OR pg_has_role('conflumix_api_login',(SELECT relowner FROM pg_class WHERE oid='app.user_setting'::regclass),'USAGE') THEN
    RAISE EXCEPTION 'Restricted runtime must not own or bypass pilot';
  END IF;
END;
$preflight$;
-- No browser grant, worker bypass, broad admin claim or auth.uid() assumption.
CREATE POLICY c07_user_setting_owner ON app.user_setting
  FOR ALL TO conflumix_app
  USING (user_id=nullif(current_setting('conflumix.actor_id',true),'')::uuid)
  WITH CHECK (user_id=nullif(current_setting('conflumix.actor_id',true),'')::uuid);
ALTER TABLE app.user_setting ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.user_setting FORCE ROW LEVEL SECURITY;
COMMIT;
