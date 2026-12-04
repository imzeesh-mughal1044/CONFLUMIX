-- CONFLUMIX migration 20261128000011: relay_core
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- RELAY listings, media, repair disclosures and asking-price history.

CREATE TABLE IF NOT EXISTS app.reuse_listing (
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
CREATE INDEX IF NOT EXISTS idx_reuse_listing_status ON app.reuse_listing (status, published_at DESC);
CREATE INDEX IF NOT EXISTS idx_reuse_listing_category_status ON app.reuse_listing (category_id, status);
CREATE INDEX IF NOT EXISTS idx_reuse_listing_condition ON app.reuse_listing (condition);
CREATE INDEX IF NOT EXISTS idx_reuse_listing_locality ON app.reuse_listing (locality_id, status);
CREATE INDEX IF NOT EXISTS idx_reuse_listing_price ON app.reuse_listing (asking_price) WHERE status = 'active';
CREATE INDEX IF NOT EXISTS idx_reuse_listing_title_trgm ON app.reuse_listing USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.reuse_listing IS 'RELAY pre-owned listing. Condition, classification, seller type and availability are independent facts; status is the lifecycle state.';

CREATE TABLE IF NOT EXISTS app.reuse_media (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
    asset_id        uuid NOT NULL REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
    sort_order      integer NOT NULL DEFAULT 0,
    is_primary      boolean NOT NULL DEFAULT false,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_reuse_media_asset UNIQUE (listing_id, asset_id)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_reuse_media_primary ON app.reuse_media (listing_id) WHERE is_primary;

CREATE TABLE IF NOT EXISTS app.reuse_repair_disclosure (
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
CREATE INDEX IF NOT EXISTS idx_repair_listing_date ON app.reuse_repair_disclosure (listing_id, event_date);
COMMENT ON TABLE app.reuse_repair_disclosure IS 'Chronological seller disclosure, not verified proof of repair quality.';

CREATE TABLE IF NOT EXISTS app.reuse_price_history (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
    asking_price    numeric(14,2) NOT NULL,
    changed_at      timestamptz NOT NULL DEFAULT now(),
    source          text NOT NULL DEFAULT 'manual',
    changed_by      uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    CONSTRAINT ck_price_history_amount CHECK (asking_price >= 0),
    CONSTRAINT ck_price_history_source CHECK (source IN ('initial','manual','bulk','promotion'))
);
CREATE INDEX IF NOT EXISTS idx_price_history_listing ON app.reuse_price_history (listing_id, changed_at);
