-- CONFLUMIX migration 20261128000007: cross_mode_item
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Stable item identity and transition journal for TROVE -> RELAY/HAVEN and RELAY -> HAVEN.

CREATE TABLE IF NOT EXISTS app.item (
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

CREATE TABLE IF NOT EXISTS app.item_transition (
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
CREATE UNIQUE INDEX IF NOT EXISTS uq_item_transition_open_source
    ON app.item_transition (source_type, source_id)
    WHERE status IN ('pending','confirmed');
CREATE INDEX IF NOT EXISTS idx_item_transition_item ON app.item_transition (item_id, sequence);
COMMENT ON TABLE app.item_transition IS 'Explicit cross-mode transition record. One open/confirmed outgoing transition per source record prevents duplicate active destinations.';
