-- BE-NPM-09 review notification type; return_status_changed already exists.
INSERT INTO ref.notification_type(code,label)
VALUES ('trove_review_received','TROVE product review received')
ON CONFLICT(code) DO NOTHING;
