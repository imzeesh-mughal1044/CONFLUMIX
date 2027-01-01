-- PROPOSAL ONLY. First remove pilot traffic; owner-approved rollback only.
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL statement_timeout='30s';
DROP POLICY c07_user_setting_owner ON app.user_setting;
ALTER TABLE app.user_setting NO FORCE ROW LEVEL SECURITY;
ALTER TABLE app.user_setting DISABLE ROW LEVEL SECURITY;
-- Existing ACL/default privileges remain exactly as before; no data deletion.
COMMIT;
