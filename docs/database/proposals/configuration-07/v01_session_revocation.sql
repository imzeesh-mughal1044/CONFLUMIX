-- PROPOSAL ONLY: owner review, isolated PostgreSQL acceptance and explicit
-- hosted approval required. Runtime/browser get NO Auth or denial-table access.
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL statement_timeout='30s';
-- Deliberately no IF NOT EXISTS: fail on unexpected prior roles/objects.
CREATE ROLE conflumix_session_guard NOLOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE
  NOINHERIT NOREPLICATION NOBYPASSRLS;
CREATE SCHEMA private_session_guard AUTHORIZATION conflumix_session_guard;
REVOKE ALL ON SCHEMA private_session_guard FROM PUBLIC,anon,authenticated;
GRANT USAGE ON SCHEMA auth,app TO conflumix_session_guard;
GRANT SELECT(id,user_id,not_after,created_at) ON auth.sessions TO conflumix_session_guard;
GRANT SELECT(id,auth_user_id,status) ON app.app_user TO conflumix_session_guard;
CREATE POLICY c07_session_guard_subject ON auth.sessions FOR SELECT TO conflumix_session_guard
  USING(user_id=nullif(current_setting('conflumix.guard_subject',true),'')::uuid);

CREATE TABLE private_session_guard.revoked_session(
  subject uuid NOT NULL, session_id uuid NOT NULL, revoked_at timestamptz NOT NULL DEFAULT clock_timestamp(),
  expires_at timestamptz, reason text NOT NULL CHECK(reason IN
    ('current_logout','all_logout','account_suspension','password_change','compromised')),
  PRIMARY KEY(subject,session_id));
CREATE TABLE private_session_guard.account_cutoff(
  subject uuid PRIMARY KEY, revoked_before timestamptz NOT NULL,
  recorded_at timestamptz NOT NULL DEFAULT clock_timestamp(), reason text NOT NULL
    CHECK(reason IN ('all_logout','account_suspension','password_change','compromised')));
ALTER TABLE private_session_guard.revoked_session OWNER TO conflumix_session_guard;
ALTER TABLE private_session_guard.account_cutoff OWNER TO conflumix_session_guard;
REVOKE ALL ON ALL TABLES IN SCHEMA private_session_guard FROM PUBLIC,anon,authenticated,conflumix_app,conflumix_api_login;
-- Default-deny on accidental nonowner grants; NO FORCE on these owner-only
-- authority tables: the fixed definer must see records as their NOLOGIN owner.
ALTER TABLE private_session_guard.revoked_session ENABLE ROW LEVEL SECURITY;
ALTER TABLE private_session_guard.account_cutoff ENABLE ROW LEVEL SECURITY;

CREATE FUNCTION private_session_guard.active_session(p_subject uuid,p_session uuid,p_access_expires timestamptz)
RETURNS boolean LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog AS $function$
DECLARE prior text; allowed boolean;
BEGIN
  IF p_subject IS NULL OR p_session IS NULL OR p_access_expires IS NULL
    OR p_access_expires<=clock_timestamp() THEN RETURN false; END IF;
  prior:=current_setting('conflumix.guard_subject',true);
  PERFORM set_config('conflumix.guard_subject',p_subject::text,true);
  SELECT EXISTS(
    SELECT 1 FROM auth.sessions s
    JOIN app.app_user u ON u.auth_user_id=s.user_id AND u.status='active'
    WHERE s.id=p_session AND s.user_id=p_subject
      AND (s.not_after IS NULL OR s.not_after>clock_timestamp())
      -- Do not revive an existing provider session because a local denial's
      -- nominal expiry passed. Cleanup below requires provider absence too.
      AND NOT EXISTS(SELECT 1 FROM private_session_guard.revoked_session r
        WHERE r.subject=p_subject AND r.session_id=p_session)
      -- Session creation time, NOT refreshed JWT iat: refreshing an old session
      -- must never evade an account-wide cutoff.
      AND NOT EXISTS(SELECT 1 FROM private_session_guard.account_cutoff a
        WHERE a.subject=p_subject AND s.created_at<=a.revoked_before)
  ) INTO allowed;
  PERFORM set_config('conflumix.guard_subject',coalesce(prior,''),true);
  RETURN allowed AND p_access_expires>clock_timestamp();
EXCEPTION WHEN OTHERS THEN
  PERFORM set_config('conflumix.guard_subject',coalesce(prior,''),true);
  RAISE;
END;
$function$;
ALTER FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz) OWNER TO conflumix_session_guard;
REVOKE ALL ON FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz) FROM PUBLIC,anon,authenticated;
GRANT USAGE ON SCHEMA private_session_guard TO conflumix_app;
GRANT EXECUTE ON FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz) TO conflumix_app;
-- No membership in conflumix_session_guard is granted to anyone by this file.
COMMIT;

-- MAINTENANCE EXAMPLES ONLY, NOT EXECUTED/SCHEDULED:
-- Parameterized owner-approved writer inserts/upserts subject+session+reason;
-- current-session requests may only target their verified subject/session.
-- Account-wide cutoff changes require a separately verified privileged operator.
-- Cleanup, under that operator after a separate reviewed retention decision:
-- DELETE FROM private_session_guard.revoked_session r
-- WHERE r.expires_at IS NOT NULL AND r.expires_at<clock_timestamp()
--   AND r.revoked_at<clock_timestamp()-interval '1 day'
--   AND NOT EXISTS(SELECT 1 FROM auth.sessions s WHERE s.id=r.session_id AND s.user_id=r.subject);
-- Account cutoffs are not automatically deleted. No token/hash/PII payload log.
