-- Applied through approved Supabase MCP migration. Do not replay.
BEGIN;
ALTER TABLE app.user_address ADD COLUMN archived_at timestamptz;
COMMENT ON COLUMN app.user_address.archived_at IS 'Saved-address removal only; historical order address snapshots are independent.';
ALTER TABLE app.user_address ADD CONSTRAINT ck_archived_address_not_default CHECK(archived_at IS NULL OR NOT is_default);
COMMIT;
