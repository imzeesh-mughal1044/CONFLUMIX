-- CONFLUMIX migration 20261128000003: identity_and_account
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Preserves auth_user_id as a nullable UNIQUE FK to auth.users with ON DELETE SET NULL.
-- Preserves ck_app_user_active_has_auth: deleting an auth identity for an active app account
-- is intentionally blocked until the account is suspended or deleted (soft state).

CREATE TABLE IF NOT EXISTS app.app_user (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    auth_user_id    uuid REFERENCES auth.users(id) ON DELETE SET NULL,
    email           text NOT NULL,
    status          text NOT NULL DEFAULT 'pending',
    last_seen_at    timestamptz,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_app_user_status CHECK (status IN ('pending','active','suspended','deleted')),
    CONSTRAINT ck_app_user_active_has_auth CHECK (status <> 'active' OR auth_user_id IS NOT NULL)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_app_user_auth_user_id ON app.app_user (auth_user_id) WHERE auth_user_id IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_app_user_email_lower ON app.app_user (lower(email));
COMMENT ON TABLE app.app_user IS 'Internal CONFLUMIX identity mapped 1:1 to an immutable Supabase Auth user UUID. Email is a synchronized display/contact attribute, never the identity or FK target.';

CREATE TABLE IF NOT EXISTS app.uploaded_asset (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    owner_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    purpose         text NOT NULL,
    bucket          text NOT NULL,
    object_path     text NOT NULL,
    original_filename text,
    mime_type       text NOT NULL,
    byte_size       bigint NOT NULL,
    visibility      text NOT NULL DEFAULT 'private',
    moderation_status text NOT NULL DEFAULT 'pending',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    deleted_at      timestamptz,
    CONSTRAINT ck_asset_purpose CHECK (purpose IN ('profile_avatar','store_logo','store_banner','product_image','product_video','reuse_image','donation_image','task_attachment','verification_document','other')),
    CONSTRAINT ck_asset_visibility CHECK (visibility IN ('public','private','restricted')),
    CONSTRAINT ck_asset_moderation CHECK (moderation_status IN ('pending','approved','rejected')),
    CONSTRAINT ck_asset_size CHECK (byte_size > 0),
    CONSTRAINT uq_asset_bucket_path UNIQUE (bucket, object_path)
);
COMMENT ON TABLE app.uploaded_asset IS 'Object-storage metadata only. Binary content lives in the storage provider; restricted identity documents must use private/restricted buckets.';

CREATE TABLE IF NOT EXISTS app.user_profile (
    user_id         uuid PRIMARY KEY REFERENCES app.app_user(id) ON DELETE CASCADE,
    full_name       text,
    display_name    text NOT NULL,
    bio             text,
    avatar_asset_id uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    locality_id     uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    phone           text,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_profile_display_name CHECK (length(btrim(display_name)) BETWEEN 1 AND 80)
);
COMMENT ON TABLE app.user_profile IS 'Public/private profile facts. Contact visibility is controlled by app.user_setting and server authorization.';

CREATE TABLE IF NOT EXISTS app.user_setting (
    user_id             uuid PRIMARY KEY REFERENCES app.app_user(id) ON DELETE CASCADE,
    public_profile_enabled boolean NOT NULL DEFAULT false,
    contact_visibility  text NOT NULL DEFAULT 'workflow_only',
    locale              text NOT NULL DEFAULT 'en',
    timezone            text NOT NULL DEFAULT 'Asia/Karachi',
    notification_in_app boolean NOT NULL DEFAULT true,
    notification_email  boolean NOT NULL DEFAULT false,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_user_setting_contact CHECK (contact_visibility IN ('private','workflow_only','public'))
);
COMMENT ON TABLE app.user_setting IS 'Per-account privacy, locale and default notification preferences.';

CREATE TABLE IF NOT EXISTS app.user_address (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    label           text,
    recipient_name  text,
    line1           text NOT NULL,
    line2           text,
    city            text,
    locality_id     uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    postal_code     text,
    country         text NOT NULL DEFAULT 'Pakistan',
    is_default      boolean NOT NULL DEFAULT false,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_user_address_default ON app.user_address (user_id) WHERE is_default;

CREATE TABLE IF NOT EXISTS app.user_role (
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    role_id         uuid NOT NULL REFERENCES ref.role(id) ON DELETE RESTRICT,
    granted_by      uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    granted_at      timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (user_id, role_id)
);
COMMENT ON TABLE app.user_role IS 'Global administrative role assignment. Contextual buyer/seller/solver/donor capabilities are not stored here.';

CREATE TABLE IF NOT EXISTS app.user_status_history (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    reason          text,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    occurred_at     timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_user_status_hist_to CHECK (to_status IN ('pending','active','suspended','deleted'))
);
CREATE INDEX IF NOT EXISTS idx_user_status_hist_user ON app.user_status_history (user_id, occurred_at DESC);

CREATE TABLE IF NOT EXISTS app.notification (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    recipient_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    type_code           text NOT NULL REFERENCES ref.notification_type(code) ON DELETE RESTRICT,
    title               text NOT NULL,
    body                text,
    entity_type         text,
    entity_id           uuid,
    deep_link           text,
    read_at             timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_notification_recipient_created ON app.notification (recipient_user_id, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_notification_unread ON app.notification (recipient_user_id) WHERE read_at IS NULL;
COMMENT ON TABLE app.notification IS 'In-app notification record. entity_type/entity_id is a documented polymorphic deep-link reference validated by the backend.';

CREATE TABLE IF NOT EXISTS app.notification_preference (
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    type_code       text NOT NULL REFERENCES ref.notification_type(code) ON DELETE CASCADE,
    in_app_enabled  boolean NOT NULL DEFAULT true,
    email_enabled   boolean NOT NULL DEFAULT false,
    PRIMARY KEY (user_id, type_code)
);
