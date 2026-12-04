-- CONFLUMIX migration 20261128000009: trove_orders
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Simulated TROVE orders, snapshots, status history, cancellation and returns.

CREATE TABLE IF NOT EXISTS app.sales_order (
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
CREATE INDEX IF NOT EXISTS idx_sales_order_buyer ON app.sales_order (buyer_user_id, placed_at DESC);
CREATE INDEX IF NOT EXISTS idx_sales_order_seller ON app.sales_order (seller_profile_id, placed_at DESC);
CREATE INDEX IF NOT EXISTS idx_sales_order_store_status ON app.sales_order (store_id, status, placed_at DESC);
COMMENT ON TABLE app.sales_order IS 'TROVE demo-checkout order. Payment is simulated; no real payment/refund integration. Multi-seller checkout is not supported.';

CREATE TABLE IF NOT EXISTS app.sales_order_item (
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

CREATE TABLE IF NOT EXISTS app.sales_order_status_history (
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
CREATE INDEX IF NOT EXISTS idx_order_hist_order ON app.sales_order_status_history (order_id, occurred_at);

CREATE TABLE IF NOT EXISTS app.order_cancellation (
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

CREATE TABLE IF NOT EXISTS app.return_request (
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
CREATE INDEX IF NOT EXISTS idx_return_order ON app.return_request (order_id);
CREATE INDEX IF NOT EXISTS idx_return_status ON app.return_request (status, requested_at);
