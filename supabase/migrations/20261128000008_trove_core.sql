-- CONFLUMIX migration 20261128000008: trove_core
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- TROVE listings, media, variants, promotions and browser-local cart shape.

CREATE TABLE IF NOT EXISTS app.product_listing (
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
CREATE UNIQUE INDEX IF NOT EXISTS uq_product_store_sku ON app.product_listing (store_id, sku) WHERE sku IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_product_listing_store_status ON app.product_listing (store_id, status, updated_at DESC);
CREATE INDEX IF NOT EXISTS idx_product_listing_category_status ON app.product_listing (category_id, status);
CREATE INDEX IF NOT EXISTS idx_product_listing_locality_status ON app.product_listing (locality_id, status);
CREATE INDEX IF NOT EXISTS idx_product_listing_price ON app.product_listing (price) WHERE status = 'published';
CREATE INDEX IF NOT EXISTS idx_product_listing_title_trgm ON app.product_listing USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.product_listing IS 'TROVE new-product listing. Locality is deliberately denormalized from store for discovery query performance.';

CREATE TABLE IF NOT EXISTS app.product_media (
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
CREATE UNIQUE INDEX IF NOT EXISTS uq_product_media_primary ON app.product_media (listing_id) WHERE is_primary;

CREATE TABLE IF NOT EXISTS app.listing_variant (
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
CREATE UNIQUE INDEX IF NOT EXISTS uq_variant_listing_sku ON app.listing_variant (listing_id, sku) WHERE sku IS NOT NULL;

CREATE TABLE IF NOT EXISTS app.promotion (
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
CREATE INDEX IF NOT EXISTS idx_promotion_store_enabled ON app.promotion (store_id, enabled, start_date, end_date);

CREATE TABLE IF NOT EXISTS app.promotion_scope (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    promotion_id        uuid NOT NULL REFERENCES app.promotion(id) ON DELETE CASCADE,
    product_listing_id  uuid REFERENCES app.product_listing(id) ON DELETE CASCADE,
    category_id         uuid REFERENCES ref.category(id) ON DELETE CASCADE,
    CONSTRAINT ck_promotion_scope_one CHECK (num_nonnulls(product_listing_id, category_id) = 1)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_promotion_scope_product ON app.promotion_scope (promotion_id, product_listing_id) WHERE product_listing_id IS NOT NULL;
CREATE UNIQUE INDEX IF NOT EXISTS uq_promotion_scope_category ON app.promotion_scope (promotion_id, category_id) WHERE category_id IS NOT NULL;

CREATE TABLE IF NOT EXISTS app.cart (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    buyer_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    status          text NOT NULL DEFAULT 'active',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_cart_status CHECK (status IN ('active','converted','abandoned'))
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_cart_active_buyer ON app.cart (buyer_user_id) WHERE status = 'active';

CREATE TABLE IF NOT EXISTS app.cart_item (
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
CREATE UNIQUE INDEX IF NOT EXISTS uq_cart_item_line ON app.cart_item (cart_id, listing_id, COALESCE(variant_id, '00000000-0000-0000-0000-000000000000'::uuid));
