-- Preserve read history; existing unread notifications remain unseen until presented.
ALTER TABLE app.notification ADD COLUMN seen_at timestamptz;
UPDATE app.notification SET seen_at = read_at WHERE read_at IS NOT NULL;
ALTER TABLE app.notification ADD CONSTRAINT notification_read_requires_seen
  CHECK (read_at IS NULL OR seen_at IS NOT NULL);
CREATE INDEX idx_notification_unseen ON app.notification(recipient_user_id) WHERE seen_at IS NULL;
COMMENT ON COLUMN app.notification.seen_at IS 'First server acknowledgement of a retrieved notification; independent of reading.';
-- No grants, default privileges, Storage policies or producer records changed.
