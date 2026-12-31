# Immediate session rejection: isolated implementation and exact SQL proposal

30 December 2026. **No migration, provider setting or live API guard is activated.** JWT signature/issuer/audience/expiry validation remains mandatory. Local logout revokes its provider refresh session; an existing access token currently remains usable until expiry. The proposed sensitive-route guard adds a fresh, request-local authority check after JWT validation.

Read-only hosted metadata confirms `auth.sessions` has UUID `id/user_id`, timestamptz `created_at/not_after`, timestamp-without-time-zone `refreshed_at`, RLS enabled and FORCE RLS false. Direct `pg_policy` access returned42501, but the supported `pg_policies` view was readable and returned zero policies for this table. It received no Auth data grant. Before approving the SQL, repeat that inspection and review default privileges, role memberships and unused role/schema/policy names. No changes to existing Auth policies are proposed.

Use a dedicated NOLOGIN, NOBYPASSRLS owner with SELECT on only the three session columns required by the boolean function. Application/browser roles receive no Auth table or column access and no membership in the function-owner role. Its additional policy is limited to that owner and the function's transaction-local subject. Only the established backend role can execute the private function. Every SQL identifier is fixed; no dynamic SQL, role claim, user metadata or supplied database username becomes authority.

The API must supply `sub/session_id/exp` only from its already verified JWT. Validate UUIDs and expiry before opening a connection. The boolean function checks both subject and session identity, the provider's `not_after`, and JWT expiry using database time. No positive result is cached across requests. One request memo deduplicates repeated checks within the same request; it is discarded at response completion. A missing/revoked/expired session returns 401; unavailable authority returns 503 and never permissive fallback. Do not add an unrestricted Auth lookup or an extra DB pool.

The existing project's provider inactivity/timebox settings are not visible through the public settings endpoint. This function implements session existence plus explicit `not_after` and JWT expiry; it does **not** invent an inactivity policy from `refreshed_at`. Lead inspection must resolve any additional provider timeout semantics before global activation. Existing users are not forced into a new timeout policy. Ten sequential SELECT1 reads on one restricted connection measured median115.95ms, nearest-rank p95122.62ms; these quantify the WAN floor, not installed guard latency or production capacity. The isolated decision fixture and the actual database probe are separate evidence.

Exact proposed migration, for a separately approved maintenance identity only:

```sql
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL statement_timeout='30s';
CREATE ROLE conflumix_session_guard NOLOGIN NOSUPERUSER NOCREATEDB
  NOCREATEROLE NOINHERIT NOREPLICATION NOBYPASSRLS;
CREATE SCHEMA private_session_guard AUTHORIZATION conflumix_session_guard;
REVOKE ALL ON SCHEMA private_session_guard FROM PUBLIC, anon, authenticated;
GRANT USAGE ON SCHEMA auth TO conflumix_session_guard;
GRANT SELECT (id,user_id,not_after) ON auth.sessions TO conflumix_session_guard;
CREATE POLICY conflumix_session_guard_lookup ON auth.sessions
  FOR SELECT TO conflumix_session_guard
  USING (user_id = nullif(current_setting('conflumix.guard_subject',true),'')::uuid);
CREATE FUNCTION private_session_guard.active_session(
  p_subject uuid,p_session uuid,p_access_expires timestamptz)
RETURNS boolean LANGUAGE plpgsql SECURITY DEFINER
SET search_path=pg_catalog AS $function$
DECLARE prior text; allowed boolean;
BEGIN
  IF p_subject IS NULL OR p_session IS NULL OR p_access_expires IS NULL
     OR p_access_expires <= statement_timestamp() THEN RETURN false; END IF;
  prior := current_setting('conflumix.guard_subject',true);
  PERFORM set_config('conflumix.guard_subject',p_subject::text,true);
  SELECT EXISTS(SELECT 1 FROM auth.sessions s
    WHERE s.id=p_session AND s.user_id=p_subject
      AND (s.not_after IS NULL OR s.not_after>statement_timestamp())) INTO allowed;
  PERFORM set_config('conflumix.guard_subject',coalesce(prior,''),true);
  RETURN allowed;
EXCEPTION WHEN OTHERS THEN
  PERFORM set_config('conflumix.guard_subject',coalesce(prior,''),true);
  RAISE;
END;
$function$;
ALTER FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz)
  OWNER TO conflumix_session_guard;
REVOKE ALL ON FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz)
  FROM PUBLIC,anon,authenticated;
GRANT USAGE ON SCHEMA private_session_guard TO conflumix_app;
GRANT EXECUTE ON FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz)
  TO conflumix_app;
COMMIT;
```

The owner role must not be granted to runtime, browser, application user or other client roles. Inspect/revoke any unexpected inherited privileges before approval; do not use IF NOT EXISTS to adopt an unknown preexisting role. A boolean result reveals no session listing or credential data. The function intentionally uses the API's verified subject instead of `auth.uid()` because this restricted Npgsql connection does not impersonate a browser JWT/database role. That trust boundary must be retained in integration tests.

Rollback only after disabling any future opted-in guard, using the maintenance identity:

```sql
BEGIN;
SET LOCAL lock_timeout='2s';
DROP POLICY conflumix_session_guard_lookup ON auth.sessions;
DROP FUNCTION private_session_guard.active_session(uuid,uuid,timestamptz);
REVOKE SELECT (id,user_id,not_after) ON auth.sessions FROM conflumix_session_guard;
REVOKE USAGE ON SCHEMA auth FROM conflumix_session_guard;
DROP SCHEMA private_session_guard;
DROP ROLE conflumix_session_guard;
COMMIT;
```

Stop on unexpected dependencies; do not add CASCADE or remove Auth session rows. No account, refresh session or transaction row is changed by this proposed schema migration. The live isolated acceptance must use a separately approved pilot identity/session: verify owner, another device, local logout rejection on the next guarded request, other-device survival, token/session expiry, missing claims, wrong subject, unavailable database and retry recovery. Never globally sign out or revoke existing accounts for this test.

`tests/prototypes/session-revocation.cjs` and `tests/frontend/session-revocation.cjs` exercise the request-local adapter, expiry, missing/malformed identifiers, revocation, other-device separation, authority outage and bounded deadline. **61 assertions passed**; n=50 in-memory decisions are a computational fixture, not hosted guard latency. The read-only preflight measures ten sequential `SELECT 1` round trips as a network floor; actual function plans and latency require approved installation in an isolated environment.

Connection budget remains API4 + web0 + Python0 per replica. The guard leases and releases one existing pool connection before domain work, adding one rental/round trip per guarded request, with no nested lease and no mutation retry. Estimated occupied slots = guarded request rate × (measured guard lease seconds + existing business lease seconds). For example, a 100ms guard alone consumes roughly one slot at10 requests/s; this is a capacity model, not a throughput result. Keep headroom for workers, cap opted-in requests, and measure queue time before expanding scope. Images and ordinary low-risk reads are not globally guarded by this proposal. Multi-replica budgets multiply; an in-memory memo is not distributed revocation.


## Configuration07 supersession — 30 December2026

For new work use [Configuration07](CONFIGURATION_07_SESSION_REVOCATION.md) and v01 SQL under docs/database/proposals/configuration-07. That proposal adds persistent denial/account-cutoff and active-account checks, actual ASP.NET/JWT integration and explicit snapshot-admission semantics. The earlier session-existence-only SQL above is retained as historical evidence, not an alternative to apply alongside v01. No historical or v01 proposal is activated. No genuine session invalidated.
