-- Applied via Supabase MCP 20261218082939; do not replay manually.
-- Current eligibility must be rechecked on every public read, without exposing profile rows.
BEGIN;
CREATE FUNCTION app.haven_public_organization_eligible(organization uuid) RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT EXISTS(SELECT 1 FROM app.haven_organization_profile p
 JOIN app.organization o ON o.id=p.organization_id AND o.created_by=p.owner_user_id
 JOIN app.organization_member m ON m.organization_id=o.id AND m.user_id=p.owner_user_id AND m.role='owner' AND m.status='active'
 JOIN app.app_user u ON u.id=p.owner_user_id AND u.status='active'
 WHERE p.organization_id=organization AND p.completed_at IS NOT NULL AND o.verification_status NOT IN ('suspended','rejected'));
$$;
REVOKE ALL ON FUNCTION app.haven_public_organization_eligible(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_public_organization_eligible(uuid) TO conflumix_app;
COMMENT ON FUNCTION app.haven_public_organization_eligible(uuid) IS 'Private boolean eligibility predicate for public need RLS. Deliberate definer boundary reads only eligibility, never returns profile fields or changes actor context; no browser execute grant.';
ALTER POLICY haven_need_public ON app.donation_need USING(
 current_setting('app.haven_public',true)='on' AND published_at IS NOT NULL
 AND status IN ('published','approved','matched','allocated')
 AND app.haven_public_organization_eligible(organization_id));
COMMIT;
