-- PROPOSAL ONLY. Disable opted-in traffic/guard BEFORE rollback; never revoke
-- genuine provider sessions or delete Auth/business records as rollback.
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL statement_timeout='30s';
DROP FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz);
DROP POLICY c07_session_guard_subject ON auth.sessions;
-- These are ONLY the new approved private guard tables. Preserve any required
-- audit evidence securely before separate explicit approval of this rollback.
DROP TABLE private_session_guard.revoked_session;
DROP TABLE private_session_guard.account_cutoff;
REVOKE SELECT(id,user_id,not_after,created_at) ON auth.sessions FROM conflumix_session_guard;
REVOKE SELECT(id,auth_user_id,status) ON app.app_user FROM conflumix_session_guard;
REVOKE USAGE ON SCHEMA auth,app FROM conflumix_session_guard;
REVOKE USAGE ON SCHEMA private_session_guard FROM conflumix_app;
DROP SCHEMA private_session_guard;
DROP ROLE conflumix_session_guard;
-- No CASCADE: stop on unexpected dependencies, do not remove unrelated objects.
COMMIT;
