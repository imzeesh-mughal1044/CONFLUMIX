-- Lead-approved appearance migration; applied through Supabase MCP on 2026-12-31.
ALTER TABLE app.user_setting
    ADD COLUMN theme_preference text NOT NULL DEFAULT 'light'
    CONSTRAINT ck_user_setting_theme CHECK (theme_preference IN ('light','dark','system'));
COMMENT ON COLUMN app.user_setting.theme_preference IS
    'Shared appearance preference. System resolves on the viewing device.';
