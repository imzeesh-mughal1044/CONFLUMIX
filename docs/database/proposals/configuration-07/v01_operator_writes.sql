-- PROPOSAL / PARAMETER CONTRACT ONLY. DO NOT EXECUTE against genuine accounts.
-- @parameters below are Npgsql named parameters, not executable psql literals.
-- Only a separately approved maintenance identity may execute these statements.
-- No application/browser direct write grants, routes or background executor.
-- Bind UUID subject/session from verified identity; never from untrusted target
-- fields. Current-session logout must compare BOTH to the verified JWT claims.
BEGIN;
SET LOCAL statement_timeout='2s';
INSERT INTO private_session_guard.revoked_session(subject,session_id,expires_at,reason)
VALUES(@subject,@session,@expires,'current_logout')
ON CONFLICT(subject,session_id) DO UPDATE
  SET expires_at=CASE WHEN private_session_guard.revoked_session.expires_at IS NULL OR excluded.expires_at IS NULL THEN NULL
    ELSE greatest(private_session_guard.revoked_session.expires_at,excluded.expires_at) END;
COMMIT;
-- Acknowledge local denial only AFTER COMMIT. Then request supported provider
-- signOut(scope:'local'). Provider failure does not erase the committed denial.
-- Return failure/clear local UX safely if denial cannot commit: do not claim
-- immediate server revocation. Do not log or persist either token.

-- Separate account-wide operator operation, NOT ordinary self-logout:
BEGIN;
SET LOCAL statement_timeout='2s';
INSERT INTO private_session_guard.account_cutoff(subject,revoked_before,reason)
VALUES(@subject,clock_timestamp(),@approved_reason)
ON CONFLICT(subject) DO UPDATE
 SET revoked_before=greatest(private_session_guard.account_cutoff.revoked_before,excluded.revoked_before),
     recorded_at=clock_timestamp(),reason=excluded.reason;
COMMIT;
-- Then supported global refresh-session revocation. Suspension additionally
-- uses the established app_user status operation with separate authorization.
-- Password-change / compromised-response integration requires approved real
-- provider semantics; no such event writer is silently installed here.
