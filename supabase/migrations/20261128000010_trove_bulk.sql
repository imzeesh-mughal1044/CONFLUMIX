-- CONFLUMIX migration 20261128000010: trove_bulk
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Bulk preview/execution history and saved buyer requirements.

CREATE TABLE IF NOT EXISTS app.bulk_operation (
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
CREATE INDEX IF NOT EXISTS idx_bulk_actor_created ON app.bulk_operation (actor_user_id, created_at DESC);

CREATE TABLE IF NOT EXISTS app.bulk_operation_item (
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

CREATE TABLE IF NOT EXISTS app.purchase_requirement (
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
