-- ============================================================================
-- CONFLUMIX — Proposed PostgreSQL schema (review draft)
-- ============================================================================
-- Status: REVIEW DRAFT. Do not execute against Supabase or any shared database.
-- Target: PostgreSQL 15+ (Supabase-managed PostgreSQL), standard PostgreSQL
--         features only. This file is the single source of truth for the DDL
--         described in the companion documents under docs/database/.
--
-- Prerequisite: Supabase provides the managed `auth` schema and `auth.users`
-- table. `app.app_user.auth_user_id` references `auth.users(id)`. When running
-- this draft against a plain PostgreSQL instance for syntax review, create a
-- minimal local stub for auth.users first (see MIGRATION_PLAN.md), or omit the
-- single FK constraint in that isolated review environment.
--
-- Conventions
--   Schemas:        ref (reference/lookup), app (business), analytics (read models)
--   Tables:         singular snake_case (app.product_listing)
--   Primary keys:   uuid DEFAULT gen_random_uuid() unless a junction composite PK
--   Foreign keys:   fk_<table>_<ref>; business history uses RESTRICT/SET NULL
--   Unique:         uq_<table>_<cols>; Indexes: idx_<table>_<cols>
--   Checks:         ck_<table>_<rule>
--   Money:          numeric(14,2); currency char(3) default 'PKR'
--   Timestamps:     timestamptz, UTC, application/trigger maintained
--   Enumerations:   text + CHECK constraints (not PG ENUM) for migration ease
-- ============================================================================

BEGIN;

CREATE EXTENSION IF NOT EXISTS pgcrypto;
CREATE EXTENSION IF NOT EXISTS pg_trgm;

CREATE SCHEMA IF NOT EXISTS ref;
CREATE SCHEMA IF NOT EXISTS app;
CREATE SCHEMA IF NOT EXISTS analytics;

-- ============================================================================
-- SECTION 1 — REFERENCE / LOOKUP DATA
-- ============================================================================

CREATE TABLE ref.locality (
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

CREATE TABLE ref.role (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    key             text NOT NULL,
    name            text NOT NULL,
    description     text,
    is_system       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_role_key UNIQUE (key)
);
COMMENT ON TABLE ref.role IS 'Global platform roles only (platform_admin, moderator, support). Contextual marketplace capabilities are derived from participation/ownership, not global roles.';

CREATE TABLE ref.category (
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

CREATE TABLE ref.category_attribute_definition (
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

CREATE TABLE ref.skill (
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

CREATE TABLE ref.return_reason (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code            text NOT NULL,
    label           text NOT NULL,
    sort_order      integer NOT NULL DEFAULT 0,
    is_active       boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_return_reason_code UNIQUE (code)
);
COMMENT ON TABLE ref.return_reason IS 'Controlled TROVE return/purchase-failure reason vocabulary.';

CREATE TABLE ref.checklist_template_item (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    category_id     uuid NOT NULL REFERENCES ref.category(id) ON DELETE CASCADE,
    label           text NOT NULL,
    description     text,
    sort_order      integer NOT NULL DEFAULT 0,
    is_active       boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_checklist_cat_label UNIQUE (category_id, label)
);
COMMENT ON TABLE ref.checklist_template_item IS 'Category-based RELAY in-person inspection checklist templates (decision support, not a certificate).';

CREATE TABLE ref.notification_type (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code            text NOT NULL,
    label           text NOT NULL,
    default_in_app  boolean NOT NULL DEFAULT true,
    default_email   boolean NOT NULL DEFAULT false,
    CONSTRAINT uq_notification_type_code UNIQUE (code)
);
COMMENT ON TABLE ref.notification_type IS 'Controlled in-app notification event types.';

-- ============================================================================
-- SECTION 2 — SHARED IDENTITY AND ACCOUNT
-- ============================================================================

CREATE TABLE app.app_user (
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
CREATE UNIQUE INDEX uq_app_user_auth_user_id ON app.app_user (auth_user_id) WHERE auth_user_id IS NOT NULL;
CREATE INDEX idx_app_user_email_lower ON app.app_user (lower(email));
COMMENT ON TABLE app.app_user IS 'Internal CONFLUMIX identity mapped 1:1 to an immutable Supabase Auth user UUID. Email is a synchronized display/contact attribute, never the identity or FK target.';

CREATE TABLE app.uploaded_asset (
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

CREATE TABLE app.user_profile (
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

CREATE TABLE app.user_setting (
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

CREATE TABLE app.user_address (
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
CREATE UNIQUE INDEX uq_user_address_default ON app.user_address (user_id) WHERE is_default;

CREATE TABLE app.user_role (
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    role_id         uuid NOT NULL REFERENCES ref.role(id) ON DELETE RESTRICT,
    granted_by      uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    granted_at      timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (user_id, role_id)
);
COMMENT ON TABLE app.user_role IS 'Global administrative role assignment. Contextual buyer/seller/solver/donor capabilities are not stored here.';

CREATE TABLE app.user_status_history (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    reason          text,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    occurred_at     timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_user_status_hist_to CHECK (to_status IN ('pending','active','suspended','deleted'))
);
CREATE INDEX idx_user_status_hist_user ON app.user_status_history (user_id, occurred_at DESC);

CREATE TABLE app.notification (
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
CREATE INDEX idx_notification_recipient_created ON app.notification (recipient_user_id, created_at DESC);
CREATE INDEX idx_notification_unread ON app.notification (recipient_user_id) WHERE read_at IS NULL;
COMMENT ON TABLE app.notification IS 'In-app notification record. entity_type/entity_id is a documented polymorphic deep-link reference validated by the backend.';

CREATE TABLE app.notification_preference (
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    type_code       text NOT NULL REFERENCES ref.notification_type(code) ON DELETE CASCADE,
    in_app_enabled  boolean NOT NULL DEFAULT true,
    email_enabled   boolean NOT NULL DEFAULT false,
    PRIMARY KEY (user_id, type_code)
);

CREATE TABLE app.verification_request (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    subject_user_id     uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    organization_id     uuid,
    verification_type   text NOT NULL,
    status              text NOT NULL DEFAULT 'pending',
    submitted_at        timestamptz NOT NULL DEFAULT now(),
    reviewed_by         uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    reviewed_at         timestamptz,
    decision_reason     text,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_verif_type CHECK (verification_type IN ('seller_identity','business','organization')),
    CONSTRAINT ck_verif_status CHECK (status IN ('pending','under_review','approved','rejected','requires_changes','cancelled')),
    CONSTRAINT ck_verif_subject CHECK (subject_user_id IS NOT NULL OR organization_id IS NOT NULL)
);
CREATE INDEX idx_verif_status ON app.verification_request (status, submitted_at);
COMMENT ON TABLE app.verification_request IS 'Manual/simulated verification workflow. Never implies government or legal certification. organization_id FK is added after app.organization is created.';

CREATE TABLE app.verification_document (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    verification_request_id uuid NOT NULL REFERENCES app.verification_request(id) ON DELETE CASCADE,
    asset_id                uuid NOT NULL REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
    document_type           text NOT NULL,
    created_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_verif_doc UNIQUE (verification_request_id, asset_id)
);

-- ============================================================================
-- SECTION 3 — SELLER PARTICIPATION AND STORES
-- ============================================================================

CREATE TABLE app.seller_profile (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id                 uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    seller_type             text NOT NULL,
    legal_name              text,
    display_name            text NOT NULL,
    business_type           text,
    registration_reference  text,
    identity_status         text NOT NULL DEFAULT 'not_submitted',
    contact_email           text,
    contact_phone           text,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_seller_profile_user UNIQUE (user_id),
    CONSTRAINT ck_seller_type CHECK (seller_type IN ('individual','business')),
    CONSTRAINT ck_seller_business_type CHECK (business_type IS NULL OR business_type IN ('retailer','wholesaler','manufacturer','distributor','other')),
    CONSTRAINT ck_seller_identity_status CHECK (identity_status IN ('not_submitted','profile_complete','pending_review','accepted','requires_changes','rejected'))
);
COMMENT ON TABLE app.seller_profile IS 'One shared seller identity per user. A user may participate in TROVE and/or RELAY; business types are not required for every seller.';

CREATE TABLE app.seller_participation (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    seller_profile_id   uuid NOT NULL REFERENCES app.seller_profile(id) ON DELETE CASCADE,
    mode                text NOT NULL,
    status              text NOT NULL DEFAULT 'interested',
    verification_status text NOT NULL DEFAULT 'unverified',
    started_at          timestamptz,
    completed_at        timestamptz,
    reuse_interest_at   timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_seller_participation UNIQUE (seller_profile_id, mode),
    CONSTRAINT ck_seller_participation_mode CHECK (mode IN ('trove','reuse')),
    CONSTRAINT ck_seller_participation_status CHECK (status IN ('interested','onboarding','active','suspended','withdrawn')),
    CONSTRAINT ck_seller_participation_verif CHECK (verification_status IN ('unverified','basic_verified_citizen','local_business_verified','rejected'))
);
COMMENT ON TABLE app.seller_participation IS 'Separate per-mode onboarding/verification state. Both-mode intent is two rows (trove first per approved rule); intent and completion remain distinct.';

CREATE TABLE app.store (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    seller_profile_id   uuid NOT NULL REFERENCES app.seller_profile(id) ON DELETE RESTRICT,
    mode                text NOT NULL DEFAULT 'trove',
    name                text NOT NULL,
    slug                text NOT NULL,
    description         text,
    logo_asset_id       uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    banner_asset_id     uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    locality_id         uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    public_contact      text,
    store_address       text,
    delivery_options    text[] NOT NULL DEFAULT '{}',
    payment_method      text,
    return_policy       text,
    status              text NOT NULL DEFAULT 'draft',
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_store_mode CHECK (mode IN ('trove','reuse')),
    CONSTRAINT ck_store_status CHECK (status IN ('draft','active','suspended','closed')),
    CONSTRAINT uq_store_mode_slug UNIQUE (mode, slug)
);
CREATE UNIQUE INDEX uq_store_one_active_per_seller_mode
    ON app.store (seller_profile_id, mode)
    WHERE status IN ('draft','active','suspended');
COMMENT ON TABLE app.store IS 'Seller storefront. One non-closed store per seller per mode; TROVE sections are store-scoped and flat.';

CREATE TABLE app.shop_section (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    store_id        uuid NOT NULL REFERENCES app.store(id) ON DELETE CASCADE,
    name            text NOT NULL,
    sort_order      smallint NOT NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_shop_section_name CHECK (length(btrim(name)) BETWEEN 1 AND 50),
    CONSTRAINT ck_shop_section_order CHECK (sort_order BETWEEN 1 AND 30),
    CONSTRAINT uq_shop_section_order UNIQUE (store_id, sort_order)
);
CREATE UNIQUE INDEX uq_shop_section_name_lower ON app.shop_section (store_id, lower(name));
COMMENT ON TABLE app.shop_section IS 'Flat TROVE storefront sections. The CHECK + UNIQUE(sort_order 1..30) enforces the documented maximum of 30 sections per store without a trigger.';

-- ============================================================================
-- SECTION 4 — ORGANIZATIONS (HAVEN)
-- ============================================================================

CREATE TABLE app.organization (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name                    text NOT NULL,
    slug                    text NOT NULL,
    organization_type       text,
    description             text,
    registration_reference  text,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    contact_email           text,
    contact_phone           text,
    verification_status     text NOT NULL DEFAULT 'unverified',
    verified_by             uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    verified_at             timestamptz,
    created_by              uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_organization_slug UNIQUE (slug),
    CONSTRAINT ck_organization_type CHECK (organization_type IS NULL OR organization_type IN ('ngo','non_profit','community_center','welfare_shelter','other')),
    CONSTRAINT ck_organization_verif CHECK (verification_status IN ('unverified','pending','verified','rejected','suspended'))
);
COMMENT ON TABLE app.organization IS 'Eligible welfare/community organization. Verification is manual/simulated and never implies legal charity certification or government registration.';

ALTER TABLE app.verification_request
    ADD CONSTRAINT fk_verif_organization
    FOREIGN KEY (organization_id) REFERENCES app.organization(id) ON DELETE SET NULL;

CREATE TABLE app.organization_member (
    organization_id uuid NOT NULL REFERENCES app.organization(id) ON DELETE CASCADE,
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    role            text NOT NULL,
    status          text NOT NULL DEFAULT 'active',
    joined_at       timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (organization_id, user_id),
    CONSTRAINT ck_org_member_role CHECK (role IN ('owner','manager','representative','viewer')),
    CONSTRAINT ck_org_member_status CHECK (status IN ('invited','active','suspended','removed'))
);
CREATE UNIQUE INDEX uq_org_one_active_owner
    ON app.organization_member (organization_id)
    WHERE role = 'owner' AND status = 'active';
COMMENT ON TABLE app.organization_member IS 'Authorized organization representatives. Server authorization must resolve needs/claims through active membership.';

-- ============================================================================
-- SECTION 5 — CROSS-MODE ITEM IDENTITY
-- ============================================================================

CREATE TABLE app.item (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    owner_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    canonical_title text NOT NULL,
    origin_mode     text NOT NULL,
    current_mode    text NOT NULL,
    current_state   text NOT NULL DEFAULT 'active',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_item_origin_mode CHECK (origin_mode IN ('trove','reuse','haven')),
    CONSTRAINT ck_item_current_mode CHECK (current_mode IN ('trove','reuse','haven'))
);
COMMENT ON TABLE app.item IS 'Stable cross-mode item identity. Listings reference this row to preserve provenance across TROVE -> RELAY -> HAVEN transitions. FORGE tasks are not items.';

CREATE TABLE app.item_transition (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    item_id             uuid NOT NULL REFERENCES app.item(id) ON DELETE RESTRICT,
    sequence            integer NOT NULL,
    source_mode         text NOT NULL,
    source_type         text NOT NULL,
    source_id           uuid NOT NULL,
    target_mode         text NOT NULL,
    target_type         text NOT NULL,
    target_id           uuid,
    actor_user_id       uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    reason              text,
    provenance_snapshot jsonb NOT NULL DEFAULT '{}'::jsonb,
    status              text NOT NULL DEFAULT 'pending',
    confirmed_at        timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_item_transition_seq CHECK (sequence > 0),
    CONSTRAINT ck_item_transition_source_mode CHECK (source_mode IN ('trove','reuse')),
    CONSTRAINT ck_item_transition_target_mode CHECK (target_mode IN ('reuse','haven')),
    CONSTRAINT ck_item_transition_source_type CHECK (source_type IN ('product_listing','reuse_listing')),
    CONSTRAINT ck_item_transition_target_type CHECK (target_type IN ('reuse_listing','donation_resource')),
    CONSTRAINT ck_item_transition_status CHECK (status IN ('pending','confirmed','cancelled','failed')),
    CONSTRAINT ck_item_transition_modes_differ CHECK (source_mode <> target_mode),
    CONSTRAINT uq_item_transition_sequence UNIQUE (item_id, sequence)
);
CREATE UNIQUE INDEX uq_item_transition_open_source
    ON app.item_transition (source_type, source_id)
    WHERE status IN ('pending','confirmed');
CREATE INDEX idx_item_transition_item ON app.item_transition (item_id, sequence);
COMMENT ON TABLE app.item_transition IS 'Explicit cross-mode transition record. One open/confirmed outgoing transition per source record prevents duplicate active destinations.';

-- ============================================================================
-- SECTION 6 — TROVE (NEW PRODUCT MARKETPLACE)
-- ============================================================================

CREATE TABLE app.product_listing (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    store_id            uuid NOT NULL REFERENCES app.store(id) ON DELETE RESTRICT,
    seller_profile_id   uuid NOT NULL REFERENCES app.seller_profile(id) ON DELETE RESTRICT,
    item_id             uuid REFERENCES app.item(id) ON DELETE SET NULL,
    section_id          uuid REFERENCES app.shop_section(id) ON DELETE SET NULL,
    category_id         uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id         uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title               text NOT NULL,
    slug                text NOT NULL,
    description         text NOT NULL,
    price               numeric(14,2) NOT NULL,
    currency            char(3) NOT NULL DEFAULT 'PKR',
    sku                 text,
    stock_quantity      integer NOT NULL DEFAULT 0,
    attributes          jsonb NOT NULL DEFAULT '{}'::jsonb,
    delivery_terms      text,
    cancellation_terms  text,
    return_terms        text,
    status              text NOT NULL DEFAULT 'draft',
    published_at        timestamptz,
    version             integer NOT NULL DEFAULT 1,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_product_price CHECK (price >= 0),
    CONSTRAINT ck_product_stock CHECK (stock_quantity >= 0),
    CONSTRAINT ck_product_attributes_object CHECK (jsonb_typeof(attributes) = 'object'),
    CONSTRAINT ck_product_status CHECK (status IN ('draft','published','deactivated','archived','sold_out')),
    CONSTRAINT ck_product_version CHECK (version > 0),
    CONSTRAINT uq_product_store_slug UNIQUE (store_id, slug)
);
CREATE UNIQUE INDEX uq_product_store_sku ON app.product_listing (store_id, sku) WHERE sku IS NOT NULL;
CREATE INDEX idx_product_listing_store_status ON app.product_listing (store_id, status, updated_at DESC);
CREATE INDEX idx_product_listing_category_status ON app.product_listing (category_id, status);
CREATE INDEX idx_product_listing_locality_status ON app.product_listing (locality_id, status);
CREATE INDEX idx_product_listing_price ON app.product_listing (price) WHERE status = 'published';
CREATE INDEX idx_product_listing_title_trgm ON app.product_listing USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.product_listing IS 'TROVE new-product listing. Locality is deliberately denormalized from store for discovery query performance.';

CREATE TABLE app.product_media (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.product_listing(id) ON DELETE CASCADE,
    asset_id        uuid NOT NULL REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
    kind            text NOT NULL DEFAULT 'image',
    sort_order      integer NOT NULL DEFAULT 0,
    is_primary      boolean NOT NULL DEFAULT false,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_product_media_kind CHECK (kind IN ('image','video')),
    CONSTRAINT uq_product_media_asset UNIQUE (listing_id, asset_id)
);
CREATE UNIQUE INDEX uq_product_media_primary ON app.product_media (listing_id) WHERE is_primary;

CREATE TABLE app.listing_variant (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.product_listing(id) ON DELETE CASCADE,
    sku             text,
    label           text NOT NULL,
    price           numeric(14,2) NOT NULL,
    stock_quantity  integer NOT NULL DEFAULT 0,
    attributes      jsonb NOT NULL DEFAULT '{}'::jsonb,
    is_active       boolean NOT NULL DEFAULT true,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_variant_price CHECK (price >= 0),
    CONSTRAINT ck_variant_stock CHECK (stock_quantity >= 0),
    CONSTRAINT ck_variant_attributes_object CHECK (jsonb_typeof(attributes) = 'object')
);
CREATE UNIQUE INDEX uq_variant_listing_sku ON app.listing_variant (listing_id, sku) WHERE sku IS NOT NULL;

CREATE TABLE app.promotion (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    store_id        uuid NOT NULL REFERENCES app.store(id) ON DELETE CASCADE,
    name            text NOT NULL,
    discount_type   text NOT NULL,
    discount_value  numeric(14,2) NOT NULL,
    start_date      date NOT NULL,
    end_date        date NOT NULL,
    enabled         boolean NOT NULL DEFAULT true,
    created_by      uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_promotion_type CHECK (discount_type IN ('percentage','fixed')),
    CONSTRAINT ck_promotion_value CHECK (discount_value > 0),
    CONSTRAINT ck_promotion_percent CHECK (discount_type <> 'percentage' OR discount_value <= 100),
    CONSTRAINT ck_promotion_dates CHECK (end_date >= start_date)
);
-- Configuration03 (2026-12-30): no DROP executed. Hosted catalogue also has the
-- equivalent ix_promotion_store_schedule; both remain. See CONFIGURATION_03_INDEXING_HANDOVER.md.
CREATE INDEX idx_promotion_store_enabled ON app.promotion (store_id, enabled, start_date, end_date);

CREATE TABLE app.promotion_scope (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    promotion_id        uuid NOT NULL REFERENCES app.promotion(id) ON DELETE CASCADE,
    product_listing_id  uuid REFERENCES app.product_listing(id) ON DELETE CASCADE,
    category_id         uuid REFERENCES ref.category(id) ON DELETE CASCADE,
    CONSTRAINT ck_promotion_scope_one CHECK (num_nonnulls(product_listing_id, category_id) = 1)
);
CREATE UNIQUE INDEX uq_promotion_scope_product ON app.promotion_scope (promotion_id, product_listing_id) WHERE product_listing_id IS NOT NULL;
CREATE UNIQUE INDEX uq_promotion_scope_category ON app.promotion_scope (promotion_id, category_id) WHERE category_id IS NOT NULL;

CREATE TABLE app.cart (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    buyer_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    status          text NOT NULL DEFAULT 'active',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_cart_status CHECK (status IN ('active','converted','abandoned'))
);
CREATE UNIQUE INDEX uq_cart_active_buyer ON app.cart (buyer_user_id) WHERE status = 'active';

CREATE TABLE app.cart_item (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    cart_id             uuid NOT NULL REFERENCES app.cart(id) ON DELETE CASCADE,
    listing_id          uuid NOT NULL REFERENCES app.product_listing(id) ON DELETE RESTRICT,
    variant_id          uuid REFERENCES app.listing_variant(id) ON DELETE SET NULL,
    quantity            integer NOT NULL,
    unit_price_snapshot numeric(14,2) NOT NULL,
    added_at            timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_cart_item_qty CHECK (quantity > 0),
    CONSTRAINT ck_cart_item_price CHECK (unit_price_snapshot >= 0)
);
CREATE UNIQUE INDEX uq_cart_item_line ON app.cart_item (cart_id, listing_id, COALESCE(variant_id, '00000000-0000-0000-0000-000000000000'::uuid));

CREATE TABLE app.sales_order (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    reference               text NOT NULL,
    buyer_user_id           uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    seller_profile_id       uuid NOT NULL REFERENCES app.seller_profile(id) ON DELETE RESTRICT,
    store_id                uuid NOT NULL REFERENCES app.store(id) ON DELETE RESTRICT,
    status                  text NOT NULL DEFAULT 'pending',
    currency                char(3) NOT NULL DEFAULT 'PKR',
    subtotal                numeric(14,2) NOT NULL,
    discount_total          numeric(14,2) NOT NULL DEFAULT 0,
    total                   numeric(14,2) NOT NULL,
    payment_state           text NOT NULL DEFAULT 'not_collected',
    return_policy_snapshot  text,
    placed_at               timestamptz NOT NULL DEFAULT now(),
    completed_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_sales_order_reference UNIQUE (reference),
    CONSTRAINT ck_sales_order_status CHECK (status IN ('pending','confirmed','processing','completed','cancelled','return_requested','return_approved','return_rejected','returned')),
    CONSTRAINT ck_sales_order_payment CHECK (payment_state IN ('not_collected','demo_selection_only')),
    CONSTRAINT ck_sales_order_money CHECK (subtotal >= 0 AND discount_total >= 0 AND total >= 0),
    CONSTRAINT ck_sales_order_version CHECK (version > 0)
);
CREATE INDEX idx_sales_order_buyer ON app.sales_order (buyer_user_id, placed_at DESC);
CREATE INDEX idx_sales_order_seller ON app.sales_order (seller_profile_id, placed_at DESC);
CREATE INDEX idx_sales_order_store_status ON app.sales_order (store_id, status, placed_at DESC);
COMMENT ON TABLE app.sales_order IS 'TROVE demo-checkout order. Payment is simulated; no real payment/refund integration. Multi-seller checkout is not supported.';

CREATE TABLE app.sales_order_item (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id                uuid NOT NULL REFERENCES app.sales_order(id) ON DELETE CASCADE,
    listing_id              uuid REFERENCES app.product_listing(id) ON DELETE SET NULL,
    variant_id              uuid REFERENCES app.listing_variant(id) ON DELETE SET NULL,
    title_snapshot          text NOT NULL,
    sku_snapshot            text,
    category_name_snapshot  text,
    image_asset_id          uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    quantity                integer NOT NULL,
    unit_price              numeric(14,2) NOT NULL,
    original_unit_price     numeric(14,2),
    promotion_name          text,
    subtotal                numeric(14,2) NOT NULL,
    CONSTRAINT ck_order_item_qty CHECK (quantity > 0),
    CONSTRAINT ck_order_item_price CHECK (unit_price >= 0 AND subtotal >= 0),
    CONSTRAINT ck_order_item_subtotal CHECK (subtotal = unit_price * quantity)
);
COMMENT ON TABLE app.sales_order_item IS 'Immutable purchase-time snapshot. Historical totals/descriptions are never recalculated from current listings.';

CREATE TABLE app.sales_order_status_history (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id        uuid NOT NULL REFERENCES app.sales_order(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    actor_role      text NOT NULL,
    note            text,
    occurred_at     timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_order_hist_role CHECK (actor_role IN ('buyer','seller','system','admin'))
);
CREATE INDEX idx_order_hist_order ON app.sales_order_status_history (order_id, occurred_at);

CREATE TABLE app.order_cancellation (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id            uuid NOT NULL REFERENCES app.sales_order(id) ON DELETE CASCADE,
    actor_user_id       uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    actor_role          text NOT NULL,
    reason              text,
    inventory_restored  boolean NOT NULL DEFAULT false,
    cancelled_at        timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_order_cancellation UNIQUE (order_id),
    CONSTRAINT ck_order_cancel_role CHECK (actor_role IN ('buyer','seller','admin'))
);

CREATE TABLE app.return_request (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id            uuid NOT NULL REFERENCES app.sales_order(id) ON DELETE RESTRICT,
    order_item_id       uuid NOT NULL REFERENCES app.sales_order_item(id) ON DELETE RESTRICT,
    requested_by        uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    quantity            integer NOT NULL,
    reason_code         text NOT NULL REFERENCES ref.return_reason(code) ON DELETE RESTRICT,
    explanation         text,
    status              text NOT NULL DEFAULT 'requested',
    decided_by          uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    decision_reason     text,
    requested_at        timestamptz NOT NULL DEFAULT now(),
    decided_at          timestamptz,
    CONSTRAINT ck_return_qty CHECK (quantity > 0),
    CONSTRAINT ck_return_status CHECK (status IN ('requested','approved','rejected','completed','cancelled'))
);
CREATE INDEX idx_return_order ON app.return_request (order_id);
CREATE INDEX idx_return_status ON app.return_request (status, requested_at);

CREATE TABLE app.bulk_operation (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_user_id       uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    store_id            uuid REFERENCES app.store(id) ON DELETE RESTRICT,
    mode                text NOT NULL,
    operation_type      text NOT NULL,
    status              text NOT NULL DEFAULT 'prepared',
    parameters          jsonb NOT NULL DEFAULT '{}'::jsonb,
    preview_token       text,
    preview_expires_at  timestamptz,
    parent_operation_id uuid REFERENCES app.bulk_operation(id) ON DELETE SET NULL,
    executed_at         timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_bulk_mode CHECK (mode IN ('trove','reuse','haven')),
    CONSTRAINT ck_bulk_type CHECK (operation_type IN ('import','set_price','set_quantity','deactivate','archive','export','rollback')),
    CONSTRAINT ck_bulk_status CHECK (status IN ('prepared','preview_ready','executing','completed','partially_failed','failed','cancelled')),
    CONSTRAINT uq_bulk_preview_token UNIQUE (preview_token)
);
CREATE INDEX idx_bulk_actor_created ON app.bulk_operation (actor_user_id, created_at DESC);

CREATE TABLE app.bulk_operation_item (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    bulk_operation_id   uuid NOT NULL REFERENCES app.bulk_operation(id) ON DELETE CASCADE,
    entity_type         text NOT NULL,
    entity_id           uuid NOT NULL,
    before_values       jsonb,
    after_values        jsonb,
    before_version      integer,
    outcome             text NOT NULL DEFAULT 'pending',
    reason              text,
    created_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_bulk_item_entity CHECK (entity_type IN ('product_listing','reuse_listing','donation_resource')),
    CONSTRAINT ck_bulk_item_outcome CHECK (outcome IN ('pending','applied','skipped','failed','restored')),
    CONSTRAINT uq_bulk_item UNIQUE (bulk_operation_id, entity_type, entity_id)
);
COMMENT ON TABLE app.bulk_operation_item IS 'Per-record before/after snapshots and row versions. Rollback restores only when the captured after-value/version still matches current state.';

CREATE TABLE app.purchase_requirement (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    buyer_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    category_id     uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    label           text,
    requirements    jsonb NOT NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_purchase_req_array CHECK (jsonb_typeof(requirements) = 'array')
);
COMMENT ON TABLE app.purchase_requirement IS 'Optional saved buyer requirement sets for deterministic requirement checks and alternatives.';

-- ============================================================================
-- SECTION 7 — RELAY (PRE-OWNED MARKETPLACE)
-- ============================================================================

CREATE TABLE app.reuse_listing (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    seller_profile_id   uuid NOT NULL REFERENCES app.seller_profile(id) ON DELETE RESTRICT,
    item_id             uuid REFERENCES app.item(id) ON DELETE SET NULL,
    category_id         uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id         uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title               text NOT NULL,
    slug                text NOT NULL,
    description         text NOT NULL,
    asking_price        numeric(14,2) NOT NULL,
    currency            char(3) NOT NULL DEFAULT 'PKR',
    condition           text NOT NULL,
    classification      text NOT NULL,
    seller_type         text NOT NULL,
    status              text NOT NULL DEFAULT 'draft',
    availability        text NOT NULL DEFAULT 'available',
    brand               text,
    model               text,
    purchase_date       date,
    usage_duration      text,
    reason_for_selling  text,
    warranty_status     text,
    accessories         text[] NOT NULL DEFAULT '{}',
    defects             text[] NOT NULL DEFAULT '{}',
    attributes          jsonb NOT NULL DEFAULT '{}'::jsonb,
    seller_notes        text,
    quantity            integer NOT NULL DEFAULT 1,
    negotiable          boolean NOT NULL DEFAULT true,
    version             integer NOT NULL DEFAULT 1,
    published_at        timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_reuse_price CHECK (asking_price >= 0),
    CONSTRAINT ck_reuse_condition CHECK (condition IN ('new','like_new','good','fair','needs_repair','refurbished')),
    CONSTRAINT ck_reuse_classification CHECK (classification IN ('pre_owned','refurbished','surplus')),
    CONSTRAINT ck_reuse_seller_type CHECK (seller_type IN ('individual','local_business','refurbishment_shop','secondary_dealer','lot_importer','used_vehicle_property_dealer')),
    CONSTRAINT ck_reuse_status CHECK (status IN ('draft','active','reserved','sold','expired','removed','transitioned')),
    CONSTRAINT ck_reuse_availability CHECK (availability IN ('available','temporarily_unavailable','unavailable')),
    CONSTRAINT ck_reuse_attributes_object CHECK (jsonb_typeof(attributes) = 'object'),
    CONSTRAINT ck_reuse_quantity CHECK (quantity > 0),
    CONSTRAINT uq_reuse_seller_slug UNIQUE (seller_profile_id, slug)
);
CREATE INDEX idx_reuse_listing_status ON app.reuse_listing (status, published_at DESC);
CREATE INDEX idx_reuse_listing_category_status ON app.reuse_listing (category_id, status);
CREATE INDEX idx_reuse_listing_condition ON app.reuse_listing (condition);
CREATE INDEX idx_reuse_listing_locality ON app.reuse_listing (locality_id, status);
CREATE INDEX idx_reuse_listing_price ON app.reuse_listing (asking_price) WHERE status = 'active';
CREATE INDEX idx_reuse_listing_title_trgm ON app.reuse_listing USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.reuse_listing IS 'RELAY pre-owned listing. Condition, classification, seller type and availability are independent facts; status is the lifecycle state.';

CREATE TABLE app.reuse_media (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
    asset_id        uuid NOT NULL REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
    sort_order      integer NOT NULL DEFAULT 0,
    is_primary      boolean NOT NULL DEFAULT false,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_reuse_media_asset UNIQUE (listing_id, asset_id)
);
CREATE UNIQUE INDEX uq_reuse_media_primary ON app.reuse_media (listing_id) WHERE is_primary;

CREATE TABLE app.reuse_repair_disclosure (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
    event_date      date NOT NULL,
    component       text NOT NULL,
    repair_type     text NOT NULL,
    classification  text NOT NULL,
    notes           text,
    parts_warranty  text,
    created_by      uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_repair_classification CHECK (classification IN ('diy','third_party','authorized'))
);
CREATE INDEX idx_repair_listing_date ON app.reuse_repair_disclosure (listing_id, event_date);
COMMENT ON TABLE app.reuse_repair_disclosure IS 'Chronological seller disclosure, not verified proof of repair quality.';

CREATE TABLE app.reuse_price_history (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
    asking_price    numeric(14,2) NOT NULL,
    changed_at      timestamptz NOT NULL DEFAULT now(),
    source          text NOT NULL DEFAULT 'manual',
    changed_by      uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    CONSTRAINT ck_price_history_amount CHECK (asking_price >= 0),
    CONSTRAINT ck_price_history_source CHECK (source IN ('initial','manual','bulk','promotion'))
);
CREATE INDEX idx_price_history_listing ON app.reuse_price_history (listing_id, changed_at);

CREATE TABLE app.reuse_negotiation (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    buyer_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    seller_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    status          text NOT NULL DEFAULT 'open',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_negotiation_status CHECK (status IN ('open','accepted','rejected','withdrawn','expired','cancelled')),
    CONSTRAINT ck_negotiation_parties CHECK (buyer_user_id <> seller_user_id)
);
CREATE UNIQUE INDEX uq_negotiation_open_pair
    ON app.reuse_negotiation (listing_id, buyer_user_id)
    WHERE status = 'open';
COMMENT ON TABLE app.reuse_negotiation IS 'One negotiation thread per buyer/listing while open. Agreement is not purchase, reservation or handover.';

CREATE TABLE app.reuse_offer (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    negotiation_id  uuid NOT NULL REFERENCES app.reuse_negotiation(id) ON DELETE CASCADE,
    sequence        integer NOT NULL,
    actor_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    actor_role      text NOT NULL,
    kind            text NOT NULL,
    amount          numeric(14,2) NOT NULL,
    currency        char(3) NOT NULL DEFAULT 'PKR',
    message         text,
    status          text NOT NULL DEFAULT 'pending',
    created_at      timestamptz NOT NULL DEFAULT now(),
    responded_at    timestamptz,
    CONSTRAINT ck_offer_sequence CHECK (sequence > 0),
    CONSTRAINT ck_offer_actor_role CHECK (actor_role IN ('buyer','seller')),
    CONSTRAINT ck_offer_kind CHECK (kind IN ('offer','counteroffer')),
    CONSTRAINT ck_offer_amount CHECK (amount > 0),
    CONSTRAINT ck_offer_status CHECK (status IN ('pending','accepted','rejected','countered','withdrawn','expired')),
    CONSTRAINT uq_offer_sequence UNIQUE (negotiation_id, sequence)
);
CREATE UNIQUE INDEX uq_offer_one_pending
    ON app.reuse_offer (negotiation_id)
    WHERE status = 'pending';
CREATE INDEX idx_offer_negotiation ON app.reuse_offer (negotiation_id, sequence);

CREATE TABLE app.reuse_reservation (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    offer_id        uuid NOT NULL REFERENCES app.reuse_offer(id) ON DELETE RESTRICT,
    holder_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    seller_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    status          text NOT NULL DEFAULT 'active',
    expires_at      timestamptz NOT NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    released_at     timestamptz,
    release_reason  text,
    version         integer NOT NULL DEFAULT 1,
    CONSTRAINT uq_reservation_offer UNIQUE (offer_id),
    CONSTRAINT ck_reservation_status CHECK (status IN ('active','completed','expired','cancelled','released')),
    CONSTRAINT ck_reservation_expiry CHECK (expires_at > created_at),
    CONSTRAINT ck_reservation_version CHECK (version > 0)
);
CREATE UNIQUE INDEX uq_reservation_one_active_per_listing
    ON app.reuse_reservation (listing_id)
    WHERE status = 'active';
COMMENT ON TABLE app.reuse_reservation IS 'Auto-expiring reservation created atomically on offer acceptance. Partial unique index prevents conflicting active reservations.';

CREATE TABLE app.reuse_transaction (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    reference       text NOT NULL,
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    reservation_id  uuid REFERENCES app.reuse_reservation(id) ON DELETE RESTRICT,
    offer_id        uuid REFERENCES app.reuse_offer(id) ON DELETE RESTRICT,
    buyer_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    seller_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    agreed_price    numeric(14,2) NOT NULL,
    currency        char(3) NOT NULL DEFAULT 'PKR',
    status          text NOT NULL DEFAULT 'pending',
    payment_state   text NOT NULL DEFAULT 'not_collected',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    completed_at    timestamptz,
    CONSTRAINT uq_reuse_transaction_reference UNIQUE (reference),
    CONSTRAINT uq_reuse_transaction_reservation UNIQUE (reservation_id),
    CONSTRAINT uq_reuse_transaction_offer UNIQUE (offer_id),
    CONSTRAINT ck_reuse_transaction_status CHECK (status IN ('pending','agreed','purchased','handover_scheduled','completed','cancelled','failed')),
    CONSTRAINT ck_reuse_transaction_payment CHECK (payment_state IN ('not_collected','demo_selection_only')),
    CONSTRAINT ck_reuse_transaction_price CHECK (agreed_price >= 0)
);
CREATE INDEX idx_reuse_transaction_buyer ON app.reuse_transaction (buyer_user_id, created_at DESC);
CREATE INDEX idx_reuse_transaction_seller ON app.reuse_transaction (seller_user_id, created_at DESC);
COMMENT ON TABLE app.reuse_transaction IS 'Agreement/purchase record separate from negotiation, reservation and physical handover.';

CREATE TABLE app.reuse_inspection (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    transaction_id  uuid NOT NULL REFERENCES app.reuse_transaction(id) ON DELETE CASCADE,
    category_id     uuid REFERENCES ref.category(id) ON DELETE SET NULL,
    status          text NOT NULL DEFAULT 'pending',
    completed_at    timestamptz,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_reuse_inspection_transaction UNIQUE (transaction_id),
    CONSTRAINT ck_reuse_inspection_status CHECK (status IN ('pending','in_progress','completed','waived'))
);

CREATE TABLE app.reuse_inspection_item (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    inspection_id   uuid NOT NULL REFERENCES app.reuse_inspection(id) ON DELETE CASCADE,
    label           text NOT NULL,
    is_checked      boolean NOT NULL DEFAULT false,
    notes           text,
    sort_order      integer NOT NULL DEFAULT 0
);

CREATE TABLE app.reuse_handover (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    transaction_id          uuid NOT NULL REFERENCES app.reuse_transaction(id) ON DELETE CASCADE,
    method                  text NOT NULL,
    scheduled_window        text,
    location_guidance       text,
    status                  text NOT NULL DEFAULT 'pending_scheduling',
    buyer_confirmed_at      timestamptz,
    seller_confirmed_at     timestamptz,
    confirmation_code_hash  text,
    completed_at            timestamptz,
    issue_summary           text,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_reuse_handover_transaction UNIQUE (transaction_id),
    CONSTRAINT ck_reuse_handover_status CHECK (status IN ('pending_scheduling','time_proposed','time_confirmed','ready','awaiting_confirmation','completed','issue_reported','cancelled'))
);

CREATE TABLE app.reuse_handover_event (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    handover_id     uuid NOT NULL REFERENCES app.reuse_handover(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_reuse_handover_event ON app.reuse_handover_event (handover_id, occurred_at);

-- ============================================================================
-- SECTION 8 — FORGE (TASK AND SKILL MARKETPLACE)
-- ============================================================================

CREATE TABLE app.task (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    owner_user_id           uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    category_id             uuid REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title                   text NOT NULL,
    slug                    text NOT NULL,
    description             text NOT NULL,
    expected_outcome        text NOT NULL,
    expected_deliverable    text,
    requirements            text[] NOT NULL DEFAULT '{}',
    submission_expectation  text,
    budget_type             text NOT NULL,
    budget_amount           numeric(14,2),
    currency                char(3) NOT NULL DEFAULT 'PKR',
    deadline                timestamptz,
    duration                text,
    experience_level        text,
    arrangement             text NOT NULL DEFAULT 'remote',
    status                  text NOT NULL DEFAULT 'draft',
    published_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    closed_at               timestamptz,
    CONSTRAINT ck_task_budget_type CHECK (budget_type IN ('fixed','hourly')),
    CONSTRAINT ck_task_budget CHECK (budget_amount IS NULL OR budget_amount >= 0),
    CONSTRAINT ck_task_experience CHECK (experience_level IS NULL OR experience_level IN ('beginner','intermediate','expert')),
    CONSTRAINT ck_task_arrangement CHECK (arrangement IN ('remote','local','hybrid')),
    CONSTRAINT ck_task_status CHECK (status IN ('draft','published','receiving_proposals','under_review','solver_selected','in_progress','submitted','revision','completed','closed','cancelled','expired','disputed')),
    CONSTRAINT uq_task_owner_slug UNIQUE (owner_user_id, slug)
);
CREATE INDEX idx_task_status_published ON app.task (status, published_at DESC);
CREATE INDEX idx_task_category_status ON app.task (category_id, status);
CREATE INDEX idx_task_deadline ON app.task (deadline) WHERE status IN ('published','receiving_proposals','under_review','solver_selected','in_progress');
CREATE INDEX idx_task_title_trgm ON app.task USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.task IS 'Short-term FORGE task/problem. Selection is manual; no automatic matching or ranking.';

CREATE TABLE app.task_skill (
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
    skill_id        uuid NOT NULL REFERENCES ref.skill(id) ON DELETE RESTRICT,
    PRIMARY KEY (task_id, skill_id)
);

CREATE TABLE app.task_proposal (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id                 uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
    solver_user_id          uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    approach                text NOT NULL,
    experience              text,
    completion_date         date,
    proposed_compensation   numeric(14,2),
    currency                char(3) NOT NULL DEFAULT 'PKR',
    status                  text NOT NULL DEFAULT 'draft',
    submitted_at            timestamptz,
    withdrawn_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_proposal_status CHECK (status IN ('draft','pending','accepted','rejected','withdrawn','completed')),
    CONSTRAINT ck_proposal_compensation CHECK (proposed_compensation IS NULL OR proposed_compensation >= 0)
);
CREATE UNIQUE INDEX uq_proposal_open_solver_task
    ON app.task_proposal (task_id, solver_user_id)
    WHERE status IN ('pending','accepted');
CREATE INDEX idx_proposal_task_status ON app.task_proposal (task_id, status, submitted_at);
CREATE INDEX idx_proposal_solver ON app.task_proposal (solver_user_id, status);
COMMENT ON TABLE app.task_proposal IS 'Solver proposal. One open (pending/accepted) proposal per solver per task; drafts may coexist.';

CREATE TABLE app.task_assignment (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id             uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    proposal_id         uuid NOT NULL REFERENCES app.task_proposal(id) ON DELETE RESTRICT,
    owner_user_id       uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    solver_user_id      uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    agreed_compensation numeric(14,2),
    currency            char(3) NOT NULL DEFAULT 'PKR',
    status              text NOT NULL DEFAULT 'active',
    assigned_at         timestamptz NOT NULL DEFAULT now(),
    ended_at            timestamptz,
    CONSTRAINT uq_assignment_task UNIQUE (task_id),
    CONSTRAINT uq_assignment_proposal UNIQUE (proposal_id),
    CONSTRAINT ck_assignment_status CHECK (status IN ('active','completed','cancelled','disputed')),
    CONSTRAINT ck_assignment_compensation CHECK (agreed_compensation IS NULL OR agreed_compensation >= 0)
);
COMMENT ON TABLE app.task_assignment IS 'Explicit binding of exactly one manually selected proposal to a task.';

CREATE TABLE app.task_submission (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id                 uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    assignment_id           uuid NOT NULL REFERENCES app.task_assignment(id) ON DELETE RESTRICT,
    version                 integer NOT NULL,
    submitted_by            uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    message                 text NOT NULL,
    deliverable_description text NOT NULL,
    completion_notes        text,
    links                   text[] NOT NULL DEFAULT '{}',
    status                  text NOT NULL DEFAULT 'submitted',
    submitted_at            timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_submission_version CHECK (version > 0),
    CONSTRAINT ck_submission_status CHECK (status IN ('submitted','revision_requested','accepted','superseded')),
    CONSTRAINT uq_submission_task_version UNIQUE (task_id, version)
);

CREATE TABLE app.task_revision (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    submission_id   uuid NOT NULL REFERENCES app.task_submission(id) ON DELETE RESTRICT,
    requested_by    uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    instructions    text NOT NULL,
    requested_at    timestamptz NOT NULL DEFAULT now(),
    resolved_at     timestamptz
);
CREATE INDEX idx_task_revision_task ON app.task_revision (task_id, requested_at);

CREATE TABLE app.task_activity (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
    event_type      text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_task_activity_task ON app.task_activity (task_id, occurred_at);

CREATE TABLE app.task_completion (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id         uuid NOT NULL REFERENCES app.task(id) ON DELETE RESTRICT,
    assignment_id   uuid NOT NULL REFERENCES app.task_assignment(id) ON DELETE RESTRICT,
    confirmed_by    uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    outcome         text NOT NULL DEFAULT 'completed',
    completed_at    timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_task_completion_task UNIQUE (task_id),
    CONSTRAINT uq_task_completion_assignment UNIQUE (assignment_id),
    CONSTRAINT ck_task_completion_outcome CHECK (outcome IN ('completed','cancelled','disputed'))
);

-- ============================================================================
-- SECTION 9 — HAVEN (DONATION AND SOCIAL IMPACT MARKETPLACE)
-- ============================================================================

CREATE TABLE app.donation_resource (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    donor_user_id           uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    donor_organization_id   uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    item_id                 uuid REFERENCES app.item(id) ON DELETE SET NULL,
    category_id             uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title                   text NOT NULL,
    slug                    text NOT NULL,
    description             text NOT NULL,
    condition               text NOT NULL,
    total_quantity          numeric(12,3) NOT NULL,
    available_quantity      numeric(12,3) NOT NULL,
    unit                    text NOT NULL DEFAULT 'unit',
    donor_type              text NOT NULL,
    urgency                 text NOT NULL DEFAULT 'standard',
    is_surplus              boolean NOT NULL DEFAULT false,
    resale_locked           boolean NOT NULL DEFAULT false,
    availability            text NOT NULL DEFAULT 'available',
    handover_method         text,
    availability_window     text,
    handover_instructions   text,
    handling_constraints    text,
    attributes              jsonb NOT NULL DEFAULT '{}'::jsonb,
    status                  text NOT NULL DEFAULT 'draft',
    published_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_donation_condition CHECK (condition IN ('brand_new_surplus','like_new','good_functional','minor_repair_needed')),
    CONSTRAINT ck_donation_donor_type CHECK (donor_type IN ('individual','business','organization')),
    CONSTRAINT ck_donation_urgency CHECK (urgency IN ('priority','standard','none')),
    CONSTRAINT ck_donation_availability CHECK (availability IN ('available','limited','unavailable')),
    CONSTRAINT ck_donation_status CHECK (status IN ('draft','pending_review','active','claim_requested','reserved','handover_completed','archived','rejected','cancelled')),
    CONSTRAINT ck_donation_qty CHECK (total_quantity > 0 AND available_quantity >= 0 AND available_quantity <= total_quantity),
    CONSTRAINT ck_donation_attributes_object CHECK (jsonb_typeof(attributes) = 'object'),
    CONSTRAINT uq_donation_donor_slug UNIQUE (donor_user_id, slug)
);
CREATE INDEX idx_donation_resource_status ON app.donation_resource (status, published_at DESC);
CREATE INDEX idx_donation_resource_category ON app.donation_resource (category_id, status);
CREATE INDEX idx_donation_resource_locality ON app.donation_resource (locality_id, status);
CREATE INDEX idx_donation_resource_urgency ON app.donation_resource (urgency, status) WHERE status = 'active';
CREATE INDEX idx_donation_resource_title_trgm ON app.donation_resource USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.donation_resource IS 'HAVEN donation listing. Available quantity is authoritative for claim/allocation concurrency; status and availability are separate.';

CREATE TABLE app.donation_media (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id     uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE CASCADE,
    asset_id        uuid NOT NULL REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
    sort_order      integer NOT NULL DEFAULT 0,
    is_primary      boolean NOT NULL DEFAULT false,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_donation_media_asset UNIQUE (resource_id, asset_id)
);
CREATE UNIQUE INDEX uq_donation_media_primary ON app.donation_media (resource_id) WHERE is_primary;

CREATE TABLE app.donation_need (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    requester_user_id       uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    organization_id         uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    category_id             uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title                   text NOT NULL,
    description             text NOT NULL,
    intended_use            text NOT NULL,
    quantity_required       numeric(12,3) NOT NULL,
    quantity_fulfilled      numeric(12,3) NOT NULL DEFAULT 0,
    unit                    text NOT NULL,
    urgency                 text NOT NULL DEFAULT 'standard',
    needed_by               date,
    urgency_context         text,
    handover_requirement    text,
    handling_constraints    text,
    attributes              jsonb NOT NULL DEFAULT '{}'::jsonb,
    status                  text NOT NULL DEFAULT 'proposed',
    approved_by             uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    approved_at             timestamptz,
    published_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_need_urgency CHECK (urgency IN ('urgent','standard')),
    CONSTRAINT ck_need_status CHECK (status IN ('proposed','approved','matched','allocated','fulfilled','closed','rejected')),
    CONSTRAINT ck_need_qty CHECK (quantity_required > 0 AND quantity_fulfilled >= 0 AND quantity_fulfilled <= quantity_required),
    CONSTRAINT ck_need_attributes_object CHECK (jsonb_typeof(attributes) = 'object')
);
CREATE INDEX idx_donation_need_status ON app.donation_need (status, urgency, needed_by);
CREATE INDEX idx_donation_need_category ON app.donation_need (category_id, status);
CREATE INDEX idx_donation_need_locality ON app.donation_need (locality_id, status);
COMMENT ON TABLE app.donation_need IS 'HAVEN resource need. Proposed, approved, matched, allocated and fulfilled remain distinct states; approval never implies fulfilment.';

CREATE TABLE app.donation_claim (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id             uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
    claimant_user_id        uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    organization_id         uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    requested_quantity      numeric(12,3) NOT NULL,
    intended_use            text NOT NULL,
    supporting_information  text,
    handover_preference     text,
    handover_notes          text,
    status                  text NOT NULL DEFAULT 'pending',
    review_flag             text,
    decided_by              uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    decision_reason         text,
    decided_at              timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_claim_status CHECK (status IN ('pending','approved','rejected','withdrawn','cancelled','completed')),
    CONSTRAINT ck_claim_qty CHECK (requested_quantity > 0)
);
CREATE UNIQUE INDEX uq_claim_one_pending_per_user_resource
    ON app.donation_claim (resource_id, claimant_user_id)
    WHERE status = 'pending';
CREATE INDEX idx_claim_resource_status ON app.donation_claim (resource_id, status);
CREATE INDEX idx_claim_claimant ON app.donation_claim (claimant_user_id, status);
COMMENT ON TABLE app.donation_claim IS 'Receiver claim. One pending claim per user per resource prevents duplicate/conflicting submissions.';

CREATE TABLE app.donation_claim_event (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    claim_id        uuid NOT NULL REFERENCES app.donation_claim(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_claim_event_claim ON app.donation_claim_event (claim_id, occurred_at);

CREATE TABLE app.donation_allocation (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id     uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
    claim_id        uuid NOT NULL REFERENCES app.donation_claim(id) ON DELETE RESTRICT,
    need_id         uuid REFERENCES app.donation_need(id) ON DELETE SET NULL,
    quantity        numeric(12,3) NOT NULL,
    status          text NOT NULL DEFAULT 'reserved',
    allocated_by    uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    allocated_at    timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_allocation_qty CHECK (quantity > 0),
    CONSTRAINT ck_allocation_status CHECK (status IN ('reserved','handed_over','cancelled'))
);
CREATE INDEX idx_allocation_resource ON app.donation_allocation (resource_id, status);
CREATE INDEX idx_allocation_need ON app.donation_allocation (need_id, status);
COMMENT ON TABLE app.donation_allocation IS 'Partial/full quantity allocation. The backend must lock/conditionally update available_quantity in the same transaction.';

CREATE TABLE app.donation_match (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    need_id                 uuid NOT NULL REFERENCES app.donation_need(id) ON DELETE CASCADE,
    resource_id             uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE CASCADE,
    category_compatibility  text NOT NULL,
    quantity_coverage       text NOT NULL,
    locality_compatibility  text NOT NULL,
    handover_compatibility  text NOT NULL,
    potential_quantity      numeric(12,3),
    remaining_quantity      numeric(12,3),
    explanation             text NOT NULL,
    review_notes            jsonb NOT NULL DEFAULT '[]'::jsonb,
    created_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_match_category CHECK (category_compatibility IN ('compatible','requires_review','incompatible','unknown')),
    CONSTRAINT ck_match_quantity CHECK (quantity_coverage IN ('full','partial','insufficient')),
    CONSTRAINT ck_match_locality CHECK (locality_compatibility IN ('compatible','requires_review','incompatible','unknown')),
    CONSTRAINT ck_match_handover CHECK (handover_compatibility IN ('compatible','requires_review','incompatible','unknown')),
    CONSTRAINT uq_match_need_resource UNIQUE (need_id, resource_id)
);
COMMENT ON TABLE app.donation_match IS 'Optional persisted urgency/cause match suggestion with explanation. Deterministic rules only; never guarantees fulfilment.';

CREATE TABLE app.donation_handover (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id             uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
    claim_id                uuid NOT NULL REFERENCES app.donation_claim(id) ON DELETE RESTRICT,
    allocation_id           uuid REFERENCES app.donation_allocation(id) ON DELETE SET NULL,
    donor_user_id           uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    receiver_user_id        uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    organization_id         uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    quantity                numeric(12,3) NOT NULL,
    method                  text NOT NULL,
    location_guidance       text,
    availability_window     text,
    instructions            text,
    status                  text NOT NULL DEFAULT 'pending_scheduling',
    proposed_at             timestamptz,
    confirmed_at            timestamptz,
    confirmation_method     text NOT NULL DEFAULT 'none',
    confirmation_code_hash  text,
    completed_at            timestamptz,
    issue_summary           text,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_donation_handover_qty CHECK (quantity > 0),
    CONSTRAINT ck_donation_handover_status CHECK (status IN ('pending_scheduling','time_proposed','time_confirmed','ready','awaiting_confirmation','completed','issue_reported','cancelled')),
    CONSTRAINT ck_donation_handover_confirmation CHECK (confirmation_method IN ('none','code','qr'))
);
CREATE INDEX idx_donation_handover_status ON app.donation_handover (status, created_at);
COMMENT ON TABLE app.donation_handover IS 'Physical handover coordination and confirmation. Completion is distinct from approval/allocation.';

CREATE TABLE app.donation_handover_event (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    handover_id     uuid NOT NULL REFERENCES app.donation_handover(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_donation_handover_event ON app.donation_handover_event (handover_id, occurred_at);

CREATE TABLE app.donation_impact_record (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    handover_id     uuid NOT NULL REFERENCES app.donation_handover(id) ON DELETE CASCADE,
    recorded_by     uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    recorded_at     timestamptz NOT NULL DEFAULT now(),
    notes           text,
    CONSTRAINT uq_impact_handover UNIQUE (handover_id)
);

CREATE TABLE app.donation_impact_metric (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    impact_record_id    uuid NOT NULL REFERENCES app.donation_impact_record(id) ON DELETE CASCADE,
    metric_key          text NOT NULL,
    metric_kind         text NOT NULL,
    numeric_value       numeric(16,3) NOT NULL,
    unit                text NOT NULL,
    assumptions         text,
    CONSTRAINT ck_impact_kind CHECK (metric_kind IN ('recorded','estimated')),
    CONSTRAINT ck_impact_assumptions CHECK (metric_kind <> 'estimated' OR assumptions IS NOT NULL),
    CONSTRAINT uq_impact_metric UNIQUE (impact_record_id, metric_key)
);
COMMENT ON TABLE app.donation_impact_metric IS 'Recorded counts and estimates are explicitly separated; estimates require documented assumptions.';

-- ============================================================================
-- SECTION 10 — SHARED CROSS-DOMAIN RELATIONSHIPS
-- ============================================================================

CREATE TABLE app.saved_item (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id             uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    product_listing_id  uuid REFERENCES app.product_listing(id) ON DELETE CASCADE,
    reuse_listing_id    uuid REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
    saved_at            timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_saved_item_one CHECK (num_nonnulls(product_listing_id, reuse_listing_id) = 1)
);
CREATE UNIQUE INDEX uq_saved_product ON app.saved_item (user_id, product_listing_id) WHERE product_listing_id IS NOT NULL;
CREATE UNIQUE INDEX uq_saved_reuse ON app.saved_item (user_id, reuse_listing_id) WHERE reuse_listing_id IS NOT NULL;

CREATE TABLE app.review (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    author_user_id          uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    subject_user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    mode                    text NOT NULL,
    sales_order_id          uuid REFERENCES app.sales_order(id) ON DELETE SET NULL,
    reuse_transaction_id    uuid REFERENCES app.reuse_transaction(id) ON DELETE SET NULL,
    task_id                 uuid REFERENCES app.task(id) ON DELETE SET NULL,
    donation_handover_id    uuid REFERENCES app.donation_handover(id) ON DELETE SET NULL,
    rating                  smallint NOT NULL,
    comment                 text,
    status                  text NOT NULL DEFAULT 'pending',
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_review_mode CHECK (mode IN ('trove','reuse','forge','haven')),
    CONSTRAINT ck_review_rating CHECK (rating BETWEEN 1 AND 5),
    CONSTRAINT ck_review_status CHECK (status IN ('pending','published','hidden','removed')),
    CONSTRAINT ck_review_one_context CHECK (num_nonnulls(sales_order_id, reuse_transaction_id, task_id, donation_handover_id) = 1)
);
CREATE UNIQUE INDEX uq_review_author_context
    ON app.review (author_user_id, COALESCE(sales_order_id, reuse_transaction_id, task_id, donation_handover_id));
COMMENT ON TABLE app.review IS 'Shared review with per-mode context FK. Eligibility (completed interaction) is enforced by the backend per DEC-009.';

CREATE TABLE app.activity_record (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    action          text NOT NULL,
    entity_type     text NOT NULL,
    entity_id       uuid,
    before_state    jsonb,
    after_state     jsonb,
    reason          text,
    correlation_id  text,
    created_at      timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_activity_entity ON app.activity_record (entity_type, entity_id, created_at DESC);
CREATE INDEX idx_activity_actor ON app.activity_record (actor_user_id, created_at DESC);
CREATE INDEX idx_activity_created ON app.activity_record (created_at DESC);
COMMENT ON TABLE app.activity_record IS 'Append-only business audit journal. Distinct from ephemeral application logs; no UPDATE/DELETE grants to the application role.';

CREATE TABLE app.moderation_record (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    target_type         text NOT NULL,
    target_id           uuid NOT NULL,
    reporter_user_id    uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    reason              text NOT NULL,
    status              text NOT NULL DEFAULT 'open',
    moderator_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    decision            text,
    decision_notes      text,
    decided_at          timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_moderation_target CHECK (target_type IN ('user','product_listing','reuse_listing','task','donation_resource','donation_need','review','organization')),
    CONSTRAINT ck_moderation_status CHECK (status IN ('open','under_review','resolved','dismissed'))
);
CREATE INDEX idx_moderation_status ON app.moderation_record (status, created_at);
CREATE INDEX idx_moderation_target ON app.moderation_record (target_type, target_id);

CREATE TABLE app.idempotency_key (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    idempotency_key text NOT NULL,
    endpoint        text NOT NULL,
    request_hash    text,
    response_status integer,
    response_body   jsonb,
    created_at      timestamptz NOT NULL DEFAULT now(),
    expires_at      timestamptz,
    CONSTRAINT uq_idempotency_user_key UNIQUE (user_id, idempotency_key)
);
CREATE INDEX idx_idempotency_expiry ON app.idempotency_key (expires_at) WHERE expires_at IS NOT NULL;

-- ============================================================================
-- SECTION 11 — updated_at MAINTENANCE
-- ============================================================================

CREATE OR REPLACE FUNCTION app.set_updated_at()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at = now();
    RETURN NEW;
END;
$$;

DO $$
DECLARE
    t text;
    tables text[] := ARRAY[
        'ref.locality','ref.category','ref.category_attribute_definition','ref.skill',
        'app.app_user','app.uploaded_asset','app.user_profile','app.user_setting','app.user_address',
        'app.verification_request','app.seller_profile','app.seller_participation','app.store',
        'app.shop_section','app.organization','app.item',
        'app.product_listing','app.listing_variant','app.promotion','app.purchase_requirement',
        'app.cart','app.sales_order','app.reuse_listing','app.reuse_negotiation',
        'app.reuse_transaction','app.reuse_inspection','app.reuse_handover','app.task','app.task_proposal',
        'app.donation_resource','app.donation_need','app.donation_claim','app.donation_handover',
        'app.review','app.moderation_record','app.bulk_operation'
    ];
BEGIN
    FOREACH t IN ARRAY tables LOOP
        EXECUTE format(
            'CREATE TRIGGER %I BEFORE UPDATE ON %s FOR EACH ROW EXECUTE FUNCTION app.set_updated_at()',
            'trg_' || split_part(t, '.', 2) || '_updated_at',
            t
        );
    END LOOP;
END;
$$;

-- ============================================================================
-- SECTION 12 — REFERENCE SEED DATA (idempotent; extend in separate seed migrations)
-- ============================================================================

INSERT INTO ref.role (key, name, description) VALUES
    ('platform_admin', 'Platform Administrator', 'Privileged platform governance and moderation.'),
    ('moderator', 'Moderator', 'Listing and content moderation.'),
    ('support', 'Support', 'Read-mostly support access, no governance decisions.')
ON CONFLICT (key) DO NOTHING;

INSERT INTO ref.return_reason (code, label, sort_order) VALUES
    ('wrong_size', 'Wrong Size', 10),
    ('compatibility_problem', 'Compatibility Issue', 20),
    ('description_mismatch', 'Description Mismatch', 30),
    ('wrong_product', 'Wrong Product', 40),
    ('damaged_product', 'Damaged Product', 50),
    ('quality_issue', 'Quality Issue', 60),
    ('missing_feature', 'Missing Feature', 70),
    ('changed_mind', 'Changed Mind', 80),
    ('other', 'Other', 90)
ON CONFLICT (code) DO NOTHING;

INSERT INTO ref.notification_type (code, label) VALUES
    ('offer_received', 'Offer received'),
    ('offer_countered', 'Offer countered'),
    ('offer_accepted', 'Offer accepted'),
    ('reservation_expiring', 'Reservation expiring'),
    ('reservation_expired', 'Reservation expired'),
    ('claim_submitted', 'Claim submitted'),
    ('claim_approved', 'Claim approved'),
    ('claim_rejected', 'Claim rejected'),
    ('proposal_received', 'Proposal received'),
    ('proposal_selected', 'Proposal selected'),
    ('submission_received', 'Submission received'),
    ('revision_requested', 'Revision requested'),
    ('task_completed', 'Task completed'),
    ('bulk_operation_finished', 'Bulk operation finished'),
    ('return_status_changed', 'Return status changed'),
    ('moderation_decision', 'Moderation decision'),
    ('transition_completed', 'Cross-mode transition completed'),
    ('admin_alert', 'Administrative alert')
ON CONFLICT (code) DO NOTHING;

INSERT INTO ref.locality (name, slug, city) VALUES
    ('DHA Phase 6', 'dha-phase-6', 'Lahore'),
    ('Gulberg', 'gulberg', 'Lahore'),
    ('Johar Town', 'johar-town', 'Lahore'),
    ('Model Town', 'model-town', 'Lahore'),
    ('Wapda Town', 'wapda-town', 'Lahore')
ON CONFLICT (slug) DO NOTHING;

-- Representative category roots only. The authoritative full TROVE (23) and
-- RELAY (35) taxonomies must be seeded from the frontend taxonomy sources in a
-- dedicated reference-data migration. No fabricated business transactions.
INSERT INTO ref.category (mode, name, slug, sort_order) VALUES
    ('trove', 'Electronics', 'electronics', 10),
    ('trove', 'Furniture', 'furniture', 20),
    ('trove', 'Clothing', 'clothing', 30),
    ('reuse', 'Laptops', 'laptops', 10),
    ('reuse', 'Furniture', 'furniture', 20),
    ('reuse', 'Audio Equipment and Headphones', 'audio-equipment-headphones', 30),
    ('forge', 'Design', 'design', 10),
    ('forge', 'Writing', 'writing', 20),
    ('forge', 'Programming', 'programming', 30),
    ('forge', 'Data Analysis', 'data-analysis', 40),
    ('forge', 'Research', 'research', 50),
    ('forge', 'Office and Digital Support', 'office-digital-support', 60),
    ('haven', 'Education and Books', 'education-books', 10),
    ('haven', 'Clothing and Bedding', 'clothing-bedding', 20),
    ('haven', 'Food and Essential Supplies', 'food-essentials', 30),
    ('haven', 'Furniture and Home Items', 'furniture-home', 40),
    ('haven', 'Electronics and Laptops', 'electronics-laptops', 50),
    ('haven', 'Medical or Mobility Equipment', 'medical-mobility', 60),
    ('haven', 'Other Supported Resources', 'other-resources', 70)
ON CONFLICT (mode, slug) DO NOTHING;

INSERT INTO ref.skill (name, slug, group_name) VALUES
    ('Graphic Design', 'graphic-design', 'Design'),
    ('Copywriting', 'copywriting', 'Writing'),
    ('Web Development', 'web-development', 'Programming'),
    ('Data Cleaning', 'data-cleaning', 'Data Analysis'),
    ('Research', 'research', 'Research'),
    ('Data Entry', 'data-entry', 'Office and Digital Support')
ON CONFLICT (slug) DO NOTHING;

-- ============================================================================
-- SECTION 13 — ANALYTICS READ MODELS
-- ============================================================================

CREATE VIEW analytics.v_trove_listing_supply AS
SELECT
    pl.id AS listing_id,
    pl.store_id,
    pl.seller_profile_id,
    c.name AS category_name,
    l.name AS locality_name,
    pl.status,
    pl.price,
    pl.currency,
    pl.stock_quantity,
    pl.created_at,
    pl.published_at
FROM app.product_listing pl
JOIN ref.category c ON c.id = pl.category_id
LEFT JOIN ref.locality l ON l.id = pl.locality_id;

CREATE VIEW analytics.v_trove_order_activity AS
SELECT
    o.id AS order_id,
    o.reference,
    o.status,
    o.currency,
    o.subtotal,
    o.discount_total,
    o.total,
    o.placed_at,
    o.completed_at,
    oi.listing_id,
    oi.title_snapshot,
    oi.category_name_snapshot,
    oi.quantity,
    oi.unit_price,
    oi.subtotal AS line_subtotal,
    COALESCE(oi.original_unit_price, oi.unit_price) AS pre_promotion_unit_price
FROM app.sales_order o
JOIN app.sales_order_item oi ON oi.order_id = o.id;

CREATE VIEW analytics.v_trove_return_reasons AS
SELECT
    rr.id AS return_request_id,
    rr.order_id,
    oi.listing_id,
    oi.category_name_snapshot,
    rr.reason_code,
    rref.label AS reason_label,
    rr.quantity,
    rr.status,
    rr.requested_at,
    rr.decided_at
FROM app.return_request rr
JOIN app.sales_order_item oi ON oi.id = rr.order_item_id
JOIN ref.return_reason rref ON rref.code = rr.reason_code;

CREATE VIEW analytics.v_reuse_supply AS
SELECT
    rl.id AS listing_id,
    rl.seller_profile_id,
    c.name AS category_name,
    l.name AS locality_name,
    rl.condition,
    rl.classification,
    rl.seller_type,
    rl.status,
    rl.availability,
    rl.asking_price,
    rl.currency,
    rl.created_at,
    rl.published_at
FROM app.reuse_listing rl
JOIN ref.category c ON c.id = rl.category_id
LEFT JOIN ref.locality l ON l.id = rl.locality_id;

CREATE VIEW analytics.v_reuse_completed_transactions AS
SELECT
    rt.id AS transaction_id,
    rt.reference,
    rt.listing_id,
    c.name AS category_name,
    l.name AS locality_name,
    rl.condition,
    rl.classification,
    rl.seller_type,
    rt.agreed_price,
    rt.currency,
    rt.created_at,
    rt.completed_at,
    EXTRACT(EPOCH FROM (rt.completed_at - rl.published_at)) / 86400.0 AS days_listed
FROM app.reuse_transaction rt
JOIN app.reuse_listing rl ON rl.id = rt.listing_id
JOIN ref.category c ON c.id = rl.category_id
LEFT JOIN ref.locality l ON l.id = rl.locality_id
WHERE rt.status = 'completed';

CREATE VIEW analytics.v_reuse_offer_conversion AS
SELECT
    n.id AS negotiation_id,
    n.listing_id,
    n.status AS negotiation_status,
    n.created_at AS negotiation_started_at,
    COUNT(o.id) AS offer_count,
    MAX(o.amount) AS highest_offer_amount,
    MIN(o.created_at) AS first_offer_at,
    MAX(o.created_at) AS last_offer_at
FROM app.reuse_negotiation n
LEFT JOIN app.reuse_offer o ON o.negotiation_id = n.id
GROUP BY n.id;

CREATE VIEW analytics.v_forge_task_demand AS
SELECT
    t.id AS task_id,
    c.name AS category_name,
    l.name AS locality_name,
    t.status,
    t.budget_type,
    t.budget_amount,
    t.currency,
    t.deadline,
    t.created_at,
    t.published_at
FROM app.task t
LEFT JOIN ref.category c ON c.id = t.category_id
LEFT JOIN ref.locality l ON l.id = t.locality_id;

CREATE VIEW analytics.v_forge_skill_demand AS
SELECT
    s.id AS skill_id,
    s.name AS skill_name,
    s.group_name,
    COUNT(ts.task_id) AS task_count,
    COUNT(DISTINCT t.owner_user_id) AS distinct_owners
FROM ref.skill s
LEFT JOIN app.task_skill ts ON ts.skill_id = s.id
LEFT JOIN app.task t ON t.id = ts.task_id
GROUP BY s.id;

CREATE VIEW analytics.v_forge_proposal_outcomes AS
SELECT
    p.task_id,
    p.solver_user_id,
    p.status,
    p.proposed_compensation,
    p.currency,
    p.submitted_at,
    p.withdrawn_at,
    ta.status AS assignment_status,
    tc.outcome AS completion_outcome,
    tc.completed_at
FROM app.task_proposal p
LEFT JOIN app.task_assignment ta ON ta.proposal_id = p.id
LEFT JOIN app.task_completion tc ON tc.assignment_id = ta.id;

CREATE VIEW analytics.v_haven_resource_supply AS
SELECT
    dr.id AS resource_id,
    c.name AS category_name,
    l.name AS locality_name,
    dr.condition,
    dr.donor_type,
    dr.urgency,
    dr.status,
    dr.availability,
    dr.total_quantity,
    dr.available_quantity,
    dr.unit,
    dr.created_at,
    dr.published_at
FROM app.donation_resource dr
JOIN ref.category c ON c.id = dr.category_id
LEFT JOIN ref.locality l ON l.id = dr.locality_id;

CREATE VIEW analytics.v_haven_need_coverage AS
SELECT
    n.id AS need_id,
    c.name AS category_name,
    l.name AS locality_name,
    n.status,
    n.urgency,
    n.quantity_required,
    n.quantity_fulfilled,
    n.unit,
    n.needed_by,
    n.created_at,
    COALESCE(SUM(a.quantity) FILTER (WHERE a.status = 'reserved'), 0) AS reserved_quantity,
    COALESCE(SUM(a.quantity) FILTER (WHERE a.status = 'handed_over'), 0) AS handed_over_quantity
FROM app.donation_need n
JOIN ref.category c ON c.id = n.category_id
LEFT JOIN ref.locality l ON l.id = n.locality_id
LEFT JOIN app.donation_allocation a ON a.need_id = n.id
GROUP BY n.id, c.name, l.name;

CREATE VIEW analytics.v_haven_handover_activity AS
SELECT
    h.id AS handover_id,
    h.resource_id,
    h.claim_id,
    h.quantity,
    h.method,
    h.status,
    h.created_at,
    h.completed_at,
    EXTRACT(EPOCH FROM (h.completed_at - h.created_at)) / 3600.0 AS hours_to_completion
FROM app.donation_handover h;

CREATE VIEW analytics.v_item_lifecycle AS
SELECT
    i.id AS item_id,
    i.canonical_title,
    i.origin_mode,
    i.current_mode,
    i.current_state,
    t.sequence,
    t.source_mode,
    t.source_type,
    t.source_id,
    t.target_mode,
    t.target_type,
    t.target_id,
    t.status AS transition_status,
    t.confirmed_at,
    t.created_at AS transition_created_at
FROM app.item i
LEFT JOIN app.item_transition t ON t.item_id = i.id;

CREATE VIEW analytics.v_platform_activity_daily AS
SELECT
    date_trunc('day', created_at) AS activity_day,
    entity_type,
    action,
    COUNT(*) AS event_count,
    COUNT(DISTINCT actor_user_id) AS distinct_actors
FROM app.activity_record
GROUP BY 1, 2, 3;

-- Materialized views: refresh off the critical path; unique indexes permit
-- REFRESH MATERIALIZED VIEW CONCURRENTLY.
CREATE MATERIALIZED VIEW analytics.mv_trove_return_patterns AS
SELECT
    date_trunc('month', rr.requested_at) AS month,
    oi.category_name_snapshot AS category_name,
    oi.listing_id,
    rr.reason_code,
    COUNT(*) AS return_count,
    SUM(rr.quantity) AS returned_quantity
FROM app.return_request rr
JOIN app.sales_order_item oi ON oi.id = rr.order_item_id
GROUP BY 1, 2, 3, 4
WITH NO DATA;

CREATE UNIQUE INDEX uq_mv_trove_return_patterns
    ON analytics.mv_trove_return_patterns (month, category_name, listing_id, reason_code);

CREATE MATERIALIZED VIEW analytics.mv_reuse_price_benchmark_inputs AS
SELECT
    rt.id AS transaction_id,
    c.id AS category_id,
    c.name AS category_name,
    rl.condition,
    rt.agreed_price,
    rt.currency,
    rt.completed_at
FROM app.reuse_transaction rt
JOIN app.reuse_listing rl ON rl.id = rt.listing_id
JOIN ref.category c ON c.id = rl.category_id
WHERE rt.status = 'completed'
  AND rt.agreed_price > 0
WITH NO DATA;

CREATE UNIQUE INDEX uq_mv_reuse_benchmark_inputs
    ON analytics.mv_reuse_price_benchmark_inputs (transaction_id);

CREATE MATERIALIZED VIEW analytics.mv_haven_impact_summary AS
WITH handover_impact AS (
    SELECT
        ir.handover_id,
        SUM(CASE WHEN m.metric_kind = 'recorded' THEN m.numeric_value ELSE 0 END) AS recorded_total,
        SUM(CASE WHEN m.metric_kind = 'estimated' THEN m.numeric_value ELSE 0 END) AS estimated_total
    FROM app.donation_impact_record ir
    LEFT JOIN app.donation_impact_metric m ON m.impact_record_id = ir.id
    GROUP BY ir.handover_id
)
SELECT
    date_trunc('month', h.completed_at) AS month,
    c.name AS category_name,
    COUNT(DISTINCT h.id) AS completed_handovers,
    SUM(h.quantity) AS total_quantity_handed_over,
    COALESCE(SUM(hi.recorded_total), 0) AS recorded_metric_total,
    COALESCE(SUM(hi.estimated_total), 0) AS estimated_metric_total
FROM app.donation_handover h
JOIN app.donation_resource dr ON dr.id = h.resource_id
JOIN ref.category c ON c.id = dr.category_id
LEFT JOIN handover_impact hi ON hi.handover_id = h.id
WHERE h.status = 'completed'
GROUP BY 1, 2
WITH NO DATA;

CREATE UNIQUE INDEX uq_mv_haven_impact_summary
    ON analytics.mv_haven_impact_summary (month, category_name);

-- ============================================================================
-- SECTION 14 — OPTIONAL ROLE PROVISIONING (run by project owner, not a migration)
-- ============================================================================
-- Supabase manages several roles (anon, authenticated, service_role). Create
-- application-specific roles with the Supabase dashboard/CLI or the SQL below.
-- Never grant app schema access to anon/authenticated; the browser must not
-- access business tables directly.
--
-- CREATE ROLE conflumix_migrator LOGIN PASSWORD '<secret>' ;
-- CREATE ROLE conflumix_app      LOGIN PASSWORD '<secret>' ;
-- CREATE ROLE conflumix_analytics LOGIN PASSWORD '<secret>' ;
--
-- GRANT USAGE ON SCHEMA ref, app, analytics TO conflumix_app;
-- GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA ref, app TO conflumix_app;
-- GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA ref, app TO conflumix_app;
-- GRANT USAGE ON SCHEMA analytics TO conflumix_analytics;
-- GRANT SELECT ON ALL TABLES IN SCHEMA analytics TO conflumix_analytics;
-- GRANT SELECT ON ALL TABLES IN SCHEMA app, ref TO conflumix_analytics;
-- REVOKE ALL ON SCHEMA app, ref FROM PUBLIC;
-- REVOKE ALL ON ALL TABLES IN SCHEMA app, ref FROM anon, authenticated;

COMMIT;

-- ============================================================================
-- END OF DRAFT
-- ============================================================================
