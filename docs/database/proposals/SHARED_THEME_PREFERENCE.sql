-- PROPOSAL ONLY. Lead approval required before moving into migration history or applying.
-- Existing app.user_setting owns per-account preferences. No new tables, grants or RLS.
BEGIN;
ALTER TABLE app.user_setting
    ADD COLUMN theme_preference text NOT NULL DEFAULT 'light'
    CONSTRAINT ck_user_setting_theme CHECK (theme_preference IN ('light','dark','system'));
COMMENT ON COLUMN app.user_setting.theme_preference IS
    'Shared appearance preference. System resolves on the viewing device.';
COMMIT;
