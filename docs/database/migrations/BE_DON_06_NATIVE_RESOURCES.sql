BEGIN;
ALTER TABLE app.donation_match ADD COLUMN is_active boolean NOT NULL DEFAULT true;
ALTER TABLE app.donation_match ADD COLUMN evaluated_at timestamptz NOT NULL DEFAULT now();
CREATE INDEX haven_native_match_active ON app.donation_match(need_id,resource_id) WHERE is_active;
COMMENT ON COLUMN app.donation_match.is_active IS 'Current BE-DON-06 compatibility; stale rows retained as history, never allocation.';
COMMIT;
