-- CONFLUMIX migration 20261128000004: seller_and_stores
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- One seller profile per user; per-mode participation; flat store sections capped at 30.

CREATE TABLE IF NOT EXISTS app.seller_profile (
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

CREATE TABLE IF NOT EXISTS app.seller_participation (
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

CREATE TABLE IF NOT EXISTS app.store (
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
CREATE UNIQUE INDEX IF NOT EXISTS uq_store_one_active_per_seller_mode
    ON app.store (seller_profile_id, mode)
    WHERE status IN ('draft','active','suspended');
COMMENT ON TABLE app.store IS 'Seller storefront. One non-closed store per seller per mode; TROVE sections are store-scoped and flat.';

CREATE TABLE IF NOT EXISTS app.shop_section (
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
CREATE UNIQUE INDEX IF NOT EXISTS uq_shop_section_name_lower ON app.shop_section (store_id, lower(name));
COMMENT ON TABLE app.shop_section IS 'Flat TROVE storefront sections. The CHECK + UNIQUE(sort_order 1..30) enforces the documented maximum of 30 sections per store without a trigger.';
