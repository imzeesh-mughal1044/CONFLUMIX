-- CONFLUMIX migration 20261128000002: ref_tables
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Reference/lookup tables only. No RLS policies or public Data API grants are created.

CREATE TABLE IF NOT EXISTS ref.locality (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name            text NOT NULL,
    slug            text NOT NULL,
    city            text,
    region          text,
    country         text NOT NULL DEFAULT 'Pakistan',
    latitude        numeric(9,6),
    longitude       numeric(9,6),
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_locality_slug UNIQUE (slug),
    CONSTRAINT ck_locality_latitude  CHECK (latitude  IS NULL OR latitude  BETWEEN -90  AND 90),
    CONSTRAINT ck_locality_longitude CHECK (longitude IS NULL OR longitude BETWEEN -180 AND 180)
);
COMMENT ON TABLE ref.locality IS 'Shared local-discovery locality. Discovery is a platform capability, not a marketplace mode.';

CREATE TABLE IF NOT EXISTS ref.role (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    key             text NOT NULL,
    name            text NOT NULL,
    description     text,
    is_system       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_role_key UNIQUE (key)
);
COMMENT ON TABLE ref.role IS 'Global platform roles only (platform_admin, moderator, support). Contextual marketplace capabilities are derived from participation/ownership, not global roles.';

CREATE TABLE IF NOT EXISTS ref.category (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    mode            text NOT NULL,
    parent_id       uuid REFERENCES ref.category(id) ON DELETE RESTRICT,
    name            text NOT NULL,
    slug            text NOT NULL,
    description     text,
    sort_order      integer NOT NULL DEFAULT 0,
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_category_mode CHECK (mode IN ('trove','reuse','forge','haven')),
    CONSTRAINT ck_category_not_self_parent CHECK (parent_id IS NULL OR parent_id <> id),
    CONSTRAINT uq_category_mode_slug UNIQUE (mode, slug)
);
COMMENT ON TABLE ref.category IS 'Mode-scoped category taxonomy. TROVE/RELAY/HAVEN share structure but not records; FORGE task categories use mode=forge.';

CREATE TABLE IF NOT EXISTS ref.category_attribute_definition (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    category_id     uuid NOT NULL REFERENCES ref.category(id) ON DELETE CASCADE,
    key             text NOT NULL,
    label           text NOT NULL,
    data_type       text NOT NULL,
    unit            text,
    is_required     boolean NOT NULL DEFAULT false,
    allowed_values  jsonb,
    validation      jsonb,
    sort_order      integer NOT NULL DEFAULT 0,
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_cat_attr_type CHECK (data_type IN ('text','number','boolean','single_choice','multi_choice','date','dimension')),
    CONSTRAINT ck_cat_attr_allowed_array CHECK (allowed_values IS NULL OR jsonb_typeof(allowed_values) = 'array'),
    CONSTRAINT ck_cat_attr_choice_values CHECK (data_type NOT IN ('single_choice','multi_choice') OR allowed_values IS NOT NULL),
    CONSTRAINT uq_cat_attr_key UNIQUE (category_id, key)
);
COMMENT ON TABLE ref.category_attribute_definition IS 'Typed per-category attribute schema driving listing forms and deterministic requirement checks.';

CREATE TABLE IF NOT EXISTS ref.skill (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name            text NOT NULL,
    slug            text NOT NULL,
    group_name      text,
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_skill_slug UNIQUE (slug)
);
COMMENT ON TABLE ref.skill IS 'Descriptive FORGE skill vocabulary. Not a matching or ranking engine.';

CREATE TABLE IF NOT EXISTS ref.return_reason (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code            text NOT NULL,
    label           text NOT NULL,
    sort_order      integer NOT NULL DEFAULT 0,
    is_active       boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_return_reason_code UNIQUE (code)
);
COMMENT ON TABLE ref.return_reason IS 'Controlled TROVE return/purchase-failure reason vocabulary.';

CREATE TABLE IF NOT EXISTS ref.checklist_template_item (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    category_id     uuid NOT NULL REFERENCES ref.category(id) ON DELETE CASCADE,
    label           text NOT NULL,
    description     text,
    sort_order      integer NOT NULL DEFAULT 0,
    is_active       boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_checklist_cat_label UNIQUE (category_id, label)
);
COMMENT ON TABLE ref.checklist_template_item IS 'Category-based RELAY in-person inspection checklist templates (decision support, not a certificate).';

CREATE TABLE IF NOT EXISTS ref.notification_type (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code            text NOT NULL,
    label           text NOT NULL,
    default_in_app  boolean NOT NULL DEFAULT true,
    default_email   boolean NOT NULL DEFAULT false,
    CONSTRAINT uq_notification_type_code UNIQUE (code)
);
COMMENT ON TABLE ref.notification_type IS 'Controlled in-app notification event types.';
